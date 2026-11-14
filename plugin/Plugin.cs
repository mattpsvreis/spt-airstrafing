using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using HarmonyLib;
using AirStrafing.Patches;
using UnityEngine;

namespace AirStrafing;

[BepInPlugin("com.dark.airstrafing", "Air Strafing", "1.2.1")]
public sealed class Plugin : BaseUnityPlugin
{
	internal static ManualLogSource Log;
	internal static Plugin Instance;

	internal static Player LocalPlayer;
	internal static MovementContext LocalMovementContext;
	internal static Vector3 LastWorldHorizontalVelocity;
	internal static Vector3 AirVelocity;

	private static FieldInfo _mcPlayerField;
	private Player _raidPlayer;

	private void Awake()
	{
		Log = Logger;
		Instance = this;
		Settings.Bind(Config);

		_mcPlayerField = AccessTools.Field(typeof(MovementContext), "_player");

		Harmony.CreateAndPatchAll(typeof(AirMovementPatch), "com.dark.airstrafing");

		if (Settings.VerboseLogs.Value)
		{
			var harmony = new Harmony("com.dark.airstrafing");
			int patched = 0;
			foreach (MethodBase original in harmony.GetPatchedMethods())
			{
				patched++;
				Log.LogInfo($"Patched: {original.DeclaringType?.Name}.{original.Name}");
			}

			Log.LogInfo($"Air Strafing 1.2.1 loaded — {patched} methods patched");
		}
		else
		{
			Log.LogInfo("Air Strafing 1.2.1 loaded");
		}
	}

	private void Update()
	{
		LocalPlayer = ResolveLocalPlayer();
		LocalMovementContext = LocalPlayer != null ? LocalPlayer.MovementContext : null;

		if (LocalMovementContext == null)
		{
			_raidPlayer = null;
			return;
		}

		if (LocalPlayer != _raidPlayer)
		{
			_raidPlayer = LocalPlayer;
			if (Settings.VerboseLogs.Value)
			{
				Log.LogInfo($"Bound to local player '{LocalPlayer.Profile?.Nickname}'");
			}
		}

		bool grounded = LocalMovementContext.IsGrounded;
		Vector3 flat = new Vector3(LocalPlayer.Velocity.x, 0f, LocalPlayer.Velocity.z);
		const float idleSqr = 0.04f;
		if (flat.sqrMagnitude > idleSqr)
		{
			LastWorldHorizontalVelocity = flat;
			if (!grounded)
			{
				AirVelocity = flat;
			}
		}
		else if (grounded)
		{
			LastWorldHorizontalVelocity = Vector3.zero;
			AirVelocity = Vector3.zero;
		}
	}

	private void OnGUI()
	{
		if (!Settings.SpeedDebug.Value || LocalMovementContext == null)
		{
			return;
		}

		float speed = new Vector2(LastWorldHorizontalVelocity.x, LastWorldHorizontalVelocity.z).magnitude;
		string state = LocalMovementContext.CurrentState?.GetType().Name ?? "?";
		bool grounded = LocalMovementContext.IsGrounded;
		GUI.Label(
			new Rect(12f, 12f, 560f, 40f),
			$"Air Strafing  spd={speed:F2} m/s  state={state}  grounded={grounded}");
	}

	private static Player ResolveLocalPlayer()
	{
		GameWorld world = Singleton<GameWorld>.Instance;
		if (world == null)
		{
			return null;
		}

		if (world.MainPlayer != null && world.MainPlayer.IsYourPlayer)
		{
			return world.MainPlayer;
		}

		var list = world.AllAlivePlayersList;
		if (list == null)
		{
			return null;
		}

		for (int i = 0; i < list.Count; i++)
		{
			Player p = list[i];
			if (p != null && p.IsYourPlayer)
			{
				return p;
			}
		}

		return null;
	}

	internal static Player GetPlayer(MovementContext mc)
	{
		if (mc == null || _mcPlayerField == null)
		{
			return null;
		}

		return _mcPlayerField.GetValue(mc) as Player;
	}

	internal static bool IsLocal(MovementContext mc)
	{
		if (mc == null)
		{
			return false;
		}

		Player player = GetPlayer(mc);
		if (player != null)
		{
			return player.IsYourPlayer;
		}

		return mc == LocalMovementContext && !mc.IsAI;
	}
}
