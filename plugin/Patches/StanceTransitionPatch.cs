using EFT;
using HarmonyLib;
using UnityEngine;

namespace SourceMovement.Patches;

public static class StanceTransitionPatch
{
	[HarmonyPatch(typeof(MovementContext), nameof(MovementContext.SmoothPoseLevel))]
	[HarmonyPrefix]
	private static void FasterPoseLerp(MovementContext __instance, ref float deltaTime)
	{
		if (!Plugin.IsLocal(__instance))
		{
			return;
		}

		float mult = Mathf.Max(1f, Settings.StanceTransitionSpeed.Value);
		deltaTime *= mult;

		// Also ease pose inertia so crouch/prone isn't sticky.
		if (__instance._currentPoseInertia > 0f)
		{
			__instance._currentPoseInertia *= Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(mult - 1f));
		}
	}
}

