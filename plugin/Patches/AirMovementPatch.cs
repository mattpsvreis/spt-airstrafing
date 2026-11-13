using System;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace SourceMovement.Patches;

public static class AirMovementPatch
{
	[HarmonyPatch(typeof(JumpPlayerState), "Enter")]
	[HarmonyPostfix]
	private static void SeedAirVelocity(JumpPlayerState __instance)
	{
		MovementContext mc = __instance.MovementContext;
		if (!Plugin.IsLocal(mc))
		{
			return;
		}

		// Live horizontal speed at jump start (what Tarkov already baked into initials).
		Vector3 live = new Vector3(mc.Velocity.x, 0f, mc.Velocity.z);
		Vector3 tarkov = new Vector3(
			__instance._initialNormalizedDirection.x * __instance._initialMagnitude,
			0f,
			__instance._initialNormalizedDirection.z * __instance._initialMagnitude);

		// Only pull cached carry during the soft-bhop land window (real momentum).
		// Never reuse stale LastWorldHorizontalVelocity for a standing jump — that was
		// launching idle jumps in the last move/look direction.
		Vector3 seed;
		bool inBhopWindow = Settings.SoftBhop.Value && Time.time <= Plugin.SoftBhopLandUntil;
		if (inBhopWindow && Plugin.LastWorldHorizontalVelocity.sqrMagnitude > 0.05f)
		{
			seed = Plugin.LastWorldHorizontalVelocity;
		}
		else if (live.sqrMagnitude > 0.05f)
		{
			seed = live;
		}
		else if (tarkov.sqrMagnitude > 0.05f)
		{
			seed = tarkov;
		}
		else
		{
			seed = Vector3.zero;
		}

		SourcePhysics.ClampHorizontal(ref seed, Settings.MaxHorizontalSpeed.Value);
		Plugin.AirVelocity = seed;

		if (Settings.SoftBhop.Value && seed.sqrMagnitude > 0.05f)
		{
			float mag = seed.magnitude;
			__instance._initialMagnitude = mag;
			__instance._currentMagnitude = mag;
			__instance._initialNormalizedDirection = seed.normalized;
		}
		else
		{
			// True stationary jump: keep Tarkov's near-zero horizontal, no phantom direction.
			Plugin.AirVelocity = Vector3.zero;
			Plugin.LastWorldHorizontalVelocity = Vector3.zero;
		}
	}

	[HarmonyPatch(typeof(JumpPlayerState), "ProcessJumpMovement")]
	[HarmonyPrefix]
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
			Plugin.AirStepHits++;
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
		// Keep Tarkov's vertical lift / gravity arc.
		float elapsed = jump._stateTime - jump._liftDelay;
		jump._currentLiftforce = jump._stateTime < jump._liftDelay
			? Vector3.zero
			: jump._liftForce * jump._skilledBoost + Physics.gravity * elapsed;

		Vector3 wishDir = Vector3.zero;
		float wishSpeed = 0f;
		if (!SourcePhysics.NearlyZero(jump._moveDirection))
		{
			Vector3 local = new Vector3(jump._moveDirection.x, 0f, jump._moveDirection.y).normalized;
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
			vel += SourcePhysics.AirAccelerate(vel, wishDir, wishSpeed, Settings.AirAcceleration.Value, airCap, deltaTime);
		}

		SourcePhysics.ClampHorizontal(ref vel, Settings.MaxHorizontalSpeed.Value);
		Plugin.AirVelocity = vel;
		Plugin.LastWorldHorizontalVelocity = vel;

		if (mc.TransformPosition.y < jump._potentialH)
		{
			jump._currentLiftforce.y += (jump._potentialH - mc.TransformPosition.y) / deltaTime * 0.9f;
		}

		// Keep magnitude fields roughly in sync for landing / sprint-into-jump logic.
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
