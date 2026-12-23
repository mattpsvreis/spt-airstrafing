using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace AirStrafing;

[BepInPlugin("com.dark.airstrafing", "Air Strafing", "2.0.0")]
public sealed class Plugin : BasePlugin
{
	internal new static ManualLogSource Log;
	internal static Plugin Instance;

	internal static Player LocalPlayer;
	internal static MovementContext LocalMovementContext;
	internal static Vector3 LastWorldHorizontalVelocity;
	internal static Vector3 AirVelocity;

	private static Player _raidPlayer;

	public override void Load()
	{
		Log = base.Log;
		Instance = this;
		Settings.Bind(Config);

		new Patches.JumpEnterPatch().Enable();
		new Patches.JumpMovementPatch().Enable();

		AddComponent<AirStrafingComponent>();
		Log.LogInfo("Air Strafing 2.0.0 loaded");
	}

	internal static void Tick()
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

	internal static void DrawDebug()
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
		return mc?._player;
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

public class AirStrafingComponent : MonoBehaviour
{
	public AirStrafingComponent(IntPtr pointer) : base(pointer)
	{
	}

	private void Update()
	{
		Plugin.Tick();
	}

	private void OnGUI()
	{
		Plugin.DrawDebug();
	}
}
