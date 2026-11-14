using System;
using Comfort.Common;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace SourceMovement.Patches;

public static class GroundMovementPatch
{
	[HarmonyPatch(typeof(MovePlayerState), nameof(MovePlayerState.UpdateMovementDirection))]
	[HarmonyPrefix]
	private static bool SourceGroundStep(MovePlayerState __instance, float deltaTime)
	{
		if (!Settings.EnableGroundModel.Value)
		{
			return true;
		}

		MovementContext mc = __instance.MovementContext;
		if (!Plugin.IsLocal(mc))
		{
			Plugin.GroundSkipNotLocal++;
			return true;
		}

		if (__instance is SprintPlayerState || mc.IsSprintEnabled || mc.IsInPronePose)
		{
			Plugin.GroundSkipSprint++;
			return true;
		}

		try
		{
			Step(__instance, mc, deltaTime);
			Plugin.GroundStepHits++;
			return false;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError($"Ground step failed, falling back to vanilla: {ex}");
			return true;
		}
	}

	[HarmonyPatch(typeof(MovePlayerState), nameof(MovePlayerState.Enter))]
	[HarmonyPostfix]
	private static void SeedAfterSprintOrBhop(MovePlayerState __instance)
	{
		if (!Settings.EnableGroundModel.Value || __instance is SprintPlayerState)
		{
			return;
		}

		MovementContext mc = __instance.MovementContext;
		if (!Plugin.IsLocal(mc) || mc.IsInPronePose)
		{
			return;
		}

		// Soft-bhop: seed unit velocity from last airborne world velocity on land.
		if (Settings.SoftBhop.Value && Time.time <= Plugin.SoftBhopLandUntil + 0.05f)
		{
			Vector2 seeded = Plugin.MetresToUnitVelocity(Plugin.LastWorldHorizontalVelocity, mc.PoseLevel);
			SourcePhysics.ClampHorizontal(ref seeded, Settings.MaxHorizontalSpeed.Value / Mathf.Max(Plugin.MetresPerUnit(mc.PoseLevel), 0.01f));
			__instance._speed = seeded;
			__instance._velocity = Vector2.zero;
			return;
		}

		// Carry sprint exit momentum into Source walk model (same idea as Aero).
		if (mc.PreviousState != null && mc.PreviousState.Name == EPlayerState.Sprint)
		{
			Vector3 velocity = mc.Velocity;
			float mpu = Plugin.MetresPerUnit(mc.PoseLevel) * Mathf.Max(Plugin.FloorRatio, 1f);
			Vector2 speed = Vector2.ClampMagnitude(new Vector2(velocity.x, velocity.z) / mpu, 2f);
			__instance._speed = speed;
			__instance._velocity = Vector2.zero;
		}
	}

	[HarmonyPatch(typeof(MovePlayerState), nameof(MovePlayerState.UpdatePosition))]
	[HarmonyPrefix]
	private static bool VelocityDrivenPosition(MovePlayerState __instance, float deltaTime)
	{
		if (!Settings.EnableGroundModel.Value)
		{
			return true;
		}

		MovementContext mc = __instance.MovementContext;
		if (Plugin.GroundModelFrame != Time.frameCount || !Plugin.IsLocal(mc) || deltaTime <= 0f || mc.IsInPronePose)
		{
			return true;
		}

		try
		{
			Vector3 animatorDelta = mc.PlayerAnimatorDeltaPosition;
			Vector3 motion = new Vector3(Plugin.LastUnitVelocity.x, 0f, Plugin.LastUnitVelocity.y)
				* (Plugin.FloorRatio * Plugin.MetresPerUnit(mc.PoseLevel) * deltaTime);
			motion.y = animatorDelta.y;
			__instance.ApplyMotion(ref motion, deltaTime);
			if (!mc.IsGrounded)
			{
				mc.PlayerAnimatorEnableFallingDown(true);
			}

			return false;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError($"Velocity position failed, falling back to vanilla: {ex}");
			return true;
		}
	}

	private static void Step(MovePlayerState s, MovementContext mc, float dt)
	{
		var inertia = Singleton<GlobalConfiguration>.Instance.Inertia;
		s.moveTime = 0f;
		s.prevDirection = SourcePhysics.NearlyZero(s.Direction) ? s.prevDirection : s.Direction;
		s.TransformDirection();

		s._targetSpeed = Mathf.Clamp(mc.ClampedSpeed, 0.01f, 1f);
		float crouchAccel = Mathf.Lerp(
			1f,
			inertia.CrouchSpeedAccelerationRange.Evaluate(mc.ClampedSpeed),
			EFTHardSettings.Instance.CrouchAccelerationWeightRange.Evaluate(1f - mc.PoseLevel));

		Vector2 wish = SourcePhysics.NearlyZero(s.Direction)
			? Vector2.zero
			: s.Direction.normalized * s._targetSpeed * s._speedAcceleration * crouchAccel;

		if (s.FirstZeroDirection)
		{
			s.TransitionCoef = mc.SmoothedCharacterMovementSpeed;
		}
		else if (s.FirstNonZeroDirection)
		{
			s.TransitionCoef = s._targetSpeed;
		}
		else if (!s._previousSpeed.Equals(s._targetSpeed))
		{
			s._lowerRange = Mathf.Max(0f, mc.ClampedSpeed - EFTHardSettings.Instance.MovementAccelerationRange.Evaluate(mc.WalkInertia));
			s.TransitionCoef = Mathf.Abs(s._targetSpeed - s._speed.magnitude);
		}

		s._previousSpeed = s._targetSpeed;

		float inertia01 = Mathf.Clamp01(mc.Inertia);
		float inertiaScale = Mathf.Lerp(1f, Settings.InertiaScale.Value, 1f); // config already absolute scale
		float accel = Settings.Acceleration.Value * Mathf.Lerp(1f, 0.55f, inertia01 * (1f - Mathf.Clamp01(inertiaScale)));
		float friction = Settings.StoppingFriction.Value * Mathf.Lerp(1f, 0.7f, inertia01);

		if (Settings.SoftBhop.Value && Time.time < Plugin.SoftBhopLandUntil)
		{
			friction *= Settings.SoftBhopLandFrictionScale.Value;
		}

		friction = Mathf.Min(friction, accel);

		Vector2 vel = s._speed;
		SourcePhysics.Friction(ref vel, SourcePhysics.StopSpeed, friction, dt);

		float wishSpeed = wish.magnitude;
		if (wishSpeed > 0f)
		{
			Vector2 wishDir = wish / wishSpeed;
			vel += SourcePhysics.Accelerate(vel, wishDir, wishSpeed, accel, dt);
		}

		if (wishSpeed > 0f)
		{
			Plugin.FloorRatio = s._lowerRange > wishSpeed ? s._lowerRange / wishSpeed : 1f;
		}

		float smoothed = vel.magnitude * Plugin.FloorRatio;
		s._speed = vel;
		s._velocity = Vector2.zero;

		if (!mc.IsSprintEnabled)
		{
			mc.SmoothedCharacterMovementSpeed = smoothed;
		}

		if (wishSpeed > 0.01f && !mc.IsInPronePose)
		{
			s.Direction = Vector2.ClampMagnitude(vel / Mathf.Max(wishSpeed, 0.01f), 1f);
		}

		Plugin.LastUnitVelocity = vel;
		Plugin.GroundModelFrame = Time.frameCount;

		float maxUnit = Settings.MaxHorizontalSpeed.Value / Mathf.Max(Plugin.MetresPerUnit(mc.PoseLevel), 0.01f);
		SourcePhysics.ClampHorizontal(ref Plugin.LastUnitVelocity, maxUnit);
		s._speed = Plugin.LastUnitVelocity;

		s.ProcessDirection(dt, 0f);

		if (SourcePhysics.NearlyZero(s.Direction))
		{
			s._timeWithoutInput += dt;
		}
		else
		{
			s._timeWithoutInput = 0f;
		}

		if (s._moveCalled)
		{
			s._timeWithOutExternalMoveCall = 0f;
		}
		else
		{
			s._timeWithOutExternalMoveCall += dt;
		}

		s._moveCalled = false;
		if (s._timeWithOutExternalMoveCall > MovePlayerState.MAX_WITHOUT_MOVE_CALL)
		{
			s.Direction = Vector2.zero;
		}
	}
}

