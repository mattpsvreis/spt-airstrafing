using Comfort.Common;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace SourceMovement.Patches;

/// <summary>
/// Forgiving jumps (slopes/stairs), soft-bhop momentum, and removing Tarkov's
/// post-land speed lock / JumpLanding dead-zone that blocks rejump.
/// </summary>
public static class SoftBhopPatch
{
	[HarmonyPatch(typeof(IdlePlayerState), "Jump")]
	[HarmonyPrefix]
	private static bool ResponsiveIdleJump(IdlePlayerState __instance)
	{
		return !TryResponsiveJump(__instance.MovementContext, null);
	}

	[HarmonyPatch(typeof(MovePlayerState), "Jump")]
	[HarmonyPrefix]
	private static bool ResponsiveMoveJump(MovePlayerState __instance)
	{
		// Covers SprintPlayerState too (inherits MovePlayerState.Jump).
		return !TryResponsiveJump(__instance.MovementContext, __instance);
	}

	[HarmonyPatch(typeof(JumpLandingState), "Jump")]
	[HarmonyPrefix]
	private static bool ResponsiveLandingJump(JumpLandingState __instance)
	{
		// Vanilla JumpLandingState inherits an empty Jump() — that is the rejump delay.
		return !TryResponsiveJump(__instance.MovementContext, null, fromLanding: true);
	}

	[HarmonyPatch(typeof(MovementContext), "OnJumpEnd")]
	[HarmonyPostfix]
	private static void StripFallSpeedPenalty(MovementContext __instance)
	{
		if (!Settings.SoftBhop.Value || !Plugin.IsLocal(__instance))
		{
			return;
		}

		// Vanilla applies ESpeedLimit.Fall here and nukes carry speed after every jump.
		__instance.RemoveStateSpeedLimit(Player.ESpeedLimit.Fall);
		Plugin.SoftBhopLandUntil = Time.time + Settings.SoftBhopLandWindow.Value;
	}

	[HarmonyPatch(typeof(JumpLandingState), "Enter")]
	[HarmonyPostfix]
	private static void SeedLandingMomentum(JumpLandingState __instance)
	{
		if (!Settings.SoftBhop.Value || !Plugin.IsLocal(__instance.MovementContext))
		{
			return;
		}

		MovementContext mc = __instance.MovementContext;
		__instance.denyMovement = false;
		__instance.timeWithoutInput = 0f;
		__instance.allowedTimeWithoutInput = 999f;

		float carry = Plugin.LastWorldHorizontalVelocity.magnitude;
		if (carry > 0.2f)
		{
			float unit = Mathf.Clamp01(carry / Mathf.Max(Plugin.MetresPerUnit(mc.PoseLevel), 0.01f));
			if (unit > mc.SmoothedCharacterMovementSpeed)
			{
				mc.SmoothedCharacterMovementSpeed = unit;
			}
		}

		Plugin.SoftBhopLandUntil = Time.time + Settings.SoftBhopLandWindow.Value;

		// Jump pressed slightly early — fire on land.
		if (Time.time <= Plugin.JumpBufferUntil)
		{
			Plugin.JumpBufferUntil = -10f;
			ClearFallPenalty(mc);
			mc.TryJump();
		}
	}

	[HarmonyPatch(typeof(JumpLandingState), "ManualAnimatorMoveUpdate")]
	[HarmonyPrefix]
	private static void KeepLandingAlive(JumpLandingState __instance, float deltaTime)
	{
		if (!Settings.SoftBhop.Value || !Plugin.IsLocal(__instance.MovementContext))
		{
			return;
		}

		// Never enter the denyMovement / lerp-to-0.35 death spiral while soft-bhopping.
		__instance.denyMovement = false;
		__instance.timeWithoutInput = 0f;

		MovementContext mc = __instance.MovementContext;
		float carry = Plugin.LastWorldHorizontalVelocity.magnitude;
		if (carry > 0.2f)
		{
			float unit = Mathf.Clamp01(carry / Mathf.Max(Plugin.MetresPerUnit(mc.PoseLevel), 0.01f));
			mc.SmoothedCharacterMovementSpeed = Mathf.Max(mc.SmoothedCharacterMovementSpeed, unit);
		}
	}

	[HarmonyPatch(typeof(JumpPlayerState), "Enter")]
	[HarmonyPostfix]
	private static void SnappierJumpStart(JumpPlayerState __instance)
	{
		if (!Settings.SoftBhop.Value || !Plugin.IsLocal(__instance.MovementContext))
		{
			return;
		}

		// JUMP_DELAY_BY_SPEED makes fast approaches feel like the jump is "stuck" adapting.
		__instance._liftDelay = Mathf.Min(__instance._liftDelay, Settings.MaxJumpLiftDelay.Value);
		ClearFallPenalty(__instance.MovementContext);
	}

	/// <summary>
	/// Returns true if we handled the jump (caller should skip vanilla).
	/// </summary>
	private static bool TryResponsiveJump(MovementContext mc, MovePlayerState moveState, bool fromLanding = false)
	{
		if (!Settings.SoftBhop.Value || !Plugin.IsLocal(mc))
		{
			return false;
		}

		if (mc.PoseLevel <= 0.6f && !fromLanding)
		{
			return false; // let vanilla stand-up-from-crouch
		}

		try
		{
			if (mc.PlayerAnimator != null && mc.PlayerAnimator.GetIsVaulting())
			{
				return false;
			}
		}
		catch
		{
			// ignore
		}

		// Cancel Tarkov's reverse-direction moveTime lock so jump isn't waiting on turn adapt.
		if (moveState != null)
		{
			moveState.moveTime = 0f;
			moveState.nextDirection = Vector2.zero;
		}

		float coyote = Settings.CoyoteTime.Value;
		bool recentlyGrounded = Time.time - Plugin.LastGroundedAt <= coyote;
		bool briefFreefall = mc.FreefallTime < Settings.SlopeUngroundGrace.Value;
		bool allow = mc.IsGrounded || recentlyGrounded || briefFreefall || fromLanding;

		Player player = Plugin.GetPlayer(mc) ?? Singleton<GameWorld>.Instance?.MainPlayer;
		// Falling too hard — cancel coyote/slope grace (real falls, not stair chatter).
		if (allow && !mc.IsGrounded && !fromLanding && player != null
		    && player.Velocity.y < Settings.MaxCoyoteFallSpeed.Value)
		{
			allow = false;
		}

		if (!allow)
		{
			// Buffer: if we land soon, jump immediately.
			Plugin.JumpBufferUntil = Time.time + Settings.JumpBuffer.Value;
			return true; // swallow so vanilla doesn't ChangePose while airborne
		}

		ClearFallPenalty(mc);
		mc.TryJump();
		Plugin.JumpBufferUntil = -10f;
		return true;
	}

	internal static void ClearFallPenalty(MovementContext mc)
	{
		if (mc == null)
		{
			return;
		}

		mc.RemoveStateSpeedLimit(Player.ESpeedLimit.Fall);
	}
}
