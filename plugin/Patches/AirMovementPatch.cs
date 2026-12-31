using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace AirStrafing.Patches;

public class JumpEnterPatch : ModulePatch
{
	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.Method(typeof(JumpPlayerState), nameof(JumpPlayerState.Enter));
	}

	[PatchPostfix]
	private static void SeedAirVelocity(JumpPlayerState __instance)
	{
		MovementContext mc = __instance.MovementContext;
		if (!Plugin.IsLocal(mc))
		{
			return;
		}

		var velocity = mc.Velocity;
		Vector3 live = new Vector3(velocity.x, 0f, velocity.z);
		Vector3 seed = live.sqrMagnitude > 0.05f
			? live
			: Vector3.zero;

		// Standing jump: no phantom horizontal from look / last move.
		if (seed.sqrMagnitude < 0.05f)
		{
			Plugin.AirVelocity = Vector3.zero;
			Plugin.LastWorldHorizontalVelocity = Vector3.zero;
			return;
		}

		Plugin.AirVelocity = seed;
		Plugin.LastWorldHorizontalVelocity = seed;

		float mag = seed.magnitude;
		__instance._initialMagnitude = mag;
		__instance._currentMagnitude = mag;
		__instance._initialNormalizedDirection = seed.normalized;
	}
}

public class JumpMovementPatch : ModulePatch
{
	protected override MethodBase GetTargetMethod()
	{
		return AccessTools.Method(typeof(JumpPlayerState), nameof(JumpPlayerState.ProcessJumpMovement));
	}

	[PatchPrefix]
	private static bool SourceAirControl(JumpPlayerState __instance, float deltaTime)
	{
		if (!Settings.EnableAirControl.Value)
		{
			return true;
		}

		MovementContext mc = __instance.MovementContext;
		if (!Plugin.IsLocal(mc))
		{
			return true;
		}

		try
		{
			Process(__instance, mc, deltaTime);
			return false;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError($"Air control failed, falling back to vanilla: {ex}");
			return true;
		}
	}

	private static void Process(JumpPlayerState jump, MovementContext mc, float deltaTime)
	{
		float stateTime = jump._stateTime;
		float liftDelay = jump._liftDelay;
		float elapsed = stateTime - liftDelay;
		jump._currentLiftforce = stateTime < liftDelay
			? Vector3.zero
			: jump._liftForce * jump._skilledBoost + Physics.gravity * elapsed;

		Vector3 wishDir = Vector3.zero;
		float wishSpeed = 0f;
		var direction = jump._moveDirection;
		if (!SourcePhysics.NearlyZero(direction))
		{
			Vector3 local = new Vector3(direction.x, 0f, direction.y).normalized;
			wishDir = mc.TransformVector(local);
			wishDir.y = 0f;
			if (wishDir.sqrMagnitude > 1e-6f)
			{
				wishDir.Normalize();
				wishSpeed = Mathf.Max(jump._initialMagnitude, 1f);
			}
		}

		Vector3 vel = Plugin.AirVelocity;
		vel.y = 0f;

		if (wishSpeed > 0f)
		{
			float airCap = wishSpeed * Settings.AirCap.Value;
			vel += SourcePhysics.AirAccelerate(
				vel,
				wishDir,
				wishSpeed,
				Settings.AirAcceleration.Value,
				airCap,
				deltaTime);
		}

		Plugin.AirVelocity = vel;
		Plugin.LastWorldHorizontalVelocity = vel;

		if (mc.TransformPosition.y < jump._potentialH)
		{
			var lift = jump._currentLiftforce;
			lift.y += (jump._potentialH - mc.TransformPosition.y) / deltaTime * 0.9f;
			jump._currentLiftforce = lift;
		}

		jump._currentMagnitude = vel.magnitude;
		if (vel.sqrMagnitude > 0.01f)
		{
			jump._initialNormalizedDirection = vel.normalized;
		}

		Vector3 motion = (vel + jump._currentLiftforce) * deltaTime;
		if (jump._jumpState == JumpPlayerState.EJumpState.Bumbped)
		{
			motion.y = Mathf.Min(motion.y, 0f);
		}

		float yBefore = mc.TransformPosition.y;
		jump._potentialH = mc.TransformPosition.y + jump._currentLiftforce.y * deltaTime;
		jump.LimitMotion(ref motion, deltaTime);
		mc.ApplyMotion(motion, deltaTime);

		if (mc.TransformPosition.y - yBefore < 0.001f || jump._currentLiftforce.y < 0f)
		{
			jump._timeDescending += deltaTime;
		}
	}
}
