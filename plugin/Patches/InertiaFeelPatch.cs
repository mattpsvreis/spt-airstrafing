using Comfort.Common;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace SourceMovement.Patches;

public static class InertiaFeelPatch
{
	[HarmonyPatch(typeof(MovementContext), nameof(MovementContext.WeightRelatedValuesUpdated))]
	[HarmonyPostfix]
	private static void SoftenWalkInertia(MovementContext __instance)
	{
		if (!Plugin.IsLocal(__instance))
		{
			return;
		}

		float scale = Mathf.Clamp(Settings.InertiaScale.Value, 0.1f, 1f);
		__instance.WalkInertia *= scale;
		__instance.SprintBrakeInertia *= scale;
		__instance.TiltInertia *= scale;
	}

	[HarmonyPatch(typeof(Physical), "OnWeightUpdated")]
	[HarmonyPostfix]
	private static void SoftenPhysicalInertia(Physical __instance)
	{
		if (__instance._player == null || !__instance._player.IsYourPlayer)
		{
			return;
		}

		float scale = Mathf.Clamp(Settings.InertiaScale.Value, 0.1f, 1f);
		PhysicalBase phys = __instance;
		phys.MoveSideInertia *= scale;
		phys.MoveDiagonalInertia *= scale;
	}

	internal static void Refresh()
	{
		try
		{
			GameWorld world = Singleton<GameWorld>.Instance;
			Player player = world?.MainPlayer;
			if (player?.Physical != null)
			{
				player.Physical.OnWeightUpdated();
			}

			player?.MovementContext?.WeightRelatedValuesUpdated();
		}
		catch
		{
			// Ignore during menu / teardown.
		}
	}
}

