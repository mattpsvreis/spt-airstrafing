using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SourceMovement.Patches;
using UnityEngine;

namespace SourceMovement;

[BepInPlugin("com.dark.sourcemovement", "SourceMovement", "1.0.3")]
public sealed class Plugin : BaseUnityPlugin
{
	internal static ManualLogSource Log;
	internal static Plugin Instance;

	internal static Player LocalPlayer;
	internal static MovementContext LocalMovementContext;
	internal static float LastGroundedAt = -10f;
	internal static float SoftBhopLandUntil = -10f;
	internal static float JumpBufferUntil = -10f;
	internal static Vector3 LastWorldHorizontalVelocity;
	internal static Vector3 AirVelocity;
	internal static bool WasAirborne;
	internal static int GroundModelFrame = -1;
	internal static Vector2 LastUnitVelocity;
	internal static float FloorRatio = 1f;

	internal static int GroundStepHits;
	internal static int AirStepHits;
	internal static int GroundSkipNotLocal;
	internal static int GroundSkipSprint;

	private static FieldInfo _mcPlayerField;
	private float _diagAt;
	private Player _raidPlayer;

	private void Awake()
	{
		Log = Logger;
		Instance = this;
		Settings.Bind(Config);

		_mcPlayerField = AccessTools.Field(typeof(MovementContext), "_player");

		// Same registration style as Aero.Movement — PatchAll(assembly) can miss
		// method-only Harmony attributes depending on HarmonyX version.
		Harmony.CreateAndPatchAll(typeof(GroundMovementPatch), "com.dark.sourcemovement");
		Harmony.CreateAndPatchAll(typeof(AirMovementPatch), "com.dark.sourcemovement");
		Harmony.CreateAndPatchAll(typeof(SoftBhopPatch), "com.dark.sourcemovement");
		Harmony.CreateAndPatchAll(typeof(InertiaFeelPatch), "com.dark.sourcemovement");
		Harmony.CreateAndPatchAll(typeof(StanceTransitionPatch), "com.dark.sourcemovement");
		Harmony.CreateAndPatchAll(typeof(SmoothStopPatch), "com.dark.sourcemovement");

		var harmony = new Harmony("com.dark.sourcemovement");
		int patched = 0;
		foreach (MethodBase original in harmony.GetPatchedMethods())
		{
			patched++;
			Log.LogInfo($"Patched: {original.DeclaringType?.Name}.{original.Name}");
		}

		Log.LogInfo($"SourceMovement 1.0.3 loaded — {patched} methods patched");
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
			InertiaFeelPatch.Refresh();
			Log.LogInfo($"Bound to local player '{LocalPlayer.Profile?.Nickname}' MovementContext={(LocalMovementContext != null)}");
		}

		bool grounded = LocalMovementContext.IsGrounded;
		if (grounded)
		{
			LastGroundedAt = Time.time;
			if (WasAirborne)
			{
				SoftBhopLandUntil = Time.time + Settings.SoftBhopLandWindow.Value;
				WasAirborne = false;

				// Early jump press → fire on touchdown.
				if (Settings.SoftBhop.Value && Time.time <= JumpBufferUntil)
				{
					JumpBufferUntil = -10f;
					SoftBhopPatch.ClearFallPenalty(LocalMovementContext);
					LocalMovementContext.TryJump();
				}
			}
		}
		else
		{
			WasAirborne = true;
		}

		Vector3 vel = LocalPlayer.Velocity;
		Vector3 flat = new Vector3(vel.x, 0f, vel.z);
		const float idleSqr = 0.04f; // ~0.2 m/s — below this we are effectively still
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
			// Standing still must clear carry, or the next jump inherits the last move direction.
			LastWorldHorizontalVelocity = Vector3.zero;
			AirVelocity = Vector3.zero;
		}

		if (Time.time >= _diagAt)
		{
			_diagAt = Time.time + 2f;
			string state = LocalMovementContext.CurrentState?.GetType().Name ?? "null";
			Log.LogInfo(
				$"diag groundHits={GroundStepHits} airHits={AirStepHits} skipLocal={GroundSkipNotLocal} skipSprint={GroundSkipSprint} " +
				$"state={state} sprint={LocalMovementContext.IsSprintEnabled} grounded={grounded} spd={LastWorldHorizontalVelocity.magnitude:F2}");
			GroundStepHits = 0;
			AirStepHits = 0;
			GroundSkipNotLocal = 0;
			GroundSkipSprint = 0;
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
		GUI.Label(
			new Rect(12f, 12f, 640f, 72f),
			$"SourceMovement  spd={speed:F2} m/s  state={state}  sprint={LocalMovementContext.IsSprintEnabled}\n" +
			$"groundHits(2s window in log)  softLand={Time.time < SoftBhopLandUntil}");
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
		if (mc == null)
		{
			return null;
		}

		if (_mcPlayerField != null)
		{
			return _mcPlayerField.GetValue(mc) as Player;
		}

		return null;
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

		// Fallback if field layout changes
		return mc == LocalMovementContext && !mc.IsAI;
	}

	internal static float MetresPerUnit(float poseLevel)
	{
		return Mathf.Lerp(2.38f, 4.49f, Mathf.Clamp01(poseLevel));
	}

	internal static Vector2 MetresToUnitVelocity(Vector3 worldHoriz, float poseLevel)
	{
		float mpu = MetresPerUnit(poseLevel) * Mathf.Max(FloorRatio, 0.01f);
		return new Vector2(worldHoriz.x, worldHoriz.z) / mpu;
	}
}
