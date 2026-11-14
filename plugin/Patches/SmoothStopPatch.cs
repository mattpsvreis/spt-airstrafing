using EFT;
using HarmonyLib;

namespace SourceMovement.Patches;

public static class SmoothStopPatch
{
	[HarmonyPatch(typeof(MovementContext), nameof(MovementContext.PlayerAnimatorEnableInert))]
	[HarmonyPrefix]
	private static bool SoftenInertCut(MovementContext __instance, bool enabled)
	{
		if (enabled || !Settings.SmoothWalkStop.Value || !Settings.EnableGroundModel.Value)
		{
			return true;
		}

		if (!Plugin.IsLocal(__instance))
		{
			return true;
		}

		// While Source friction is still bleeding speed, skip the hard inert=false cut.
		if (__instance.CurrentState is MovePlayerState move && !(move is SprintPlayerState))
		{
			if (move._speed.sqrMagnitude > 0.0025f)
			{
				return false;
			}
		}

		return true;
	}
}

