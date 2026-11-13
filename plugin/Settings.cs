using BepInEx.Configuration;
using UnityEngine;

namespace SourceMovement;

internal static class Settings
{
	internal const string GroundSection = "1. Ground Movement";
	internal const string AirSection = "2. Air & Soft Bhop";
	internal const string FeelSection = "3. Feel";
	internal const string DebugSection = "4. Debug";

	internal static ConfigEntry<bool> EnableGroundModel;
	internal static ConfigEntry<float> Acceleration;
	internal static ConfigEntry<float> StoppingFriction;
	internal static ConfigEntry<bool> EnableAirControl;
	internal static ConfigEntry<float> AirAcceleration;
	internal static ConfigEntry<float> AirCap;
	internal static ConfigEntry<bool> SoftBhop;
	internal static ConfigEntry<float> SoftBhopLandFrictionScale;
	internal static ConfigEntry<float> SoftBhopLandWindow;
	internal static ConfigEntry<float> CoyoteTime;
	internal static ConfigEntry<float> JumpBuffer;
	internal static ConfigEntry<float> SlopeUngroundGrace;
	internal static ConfigEntry<float> MaxCoyoteFallSpeed;
	internal static ConfigEntry<float> MaxJumpLiftDelay;
	internal static ConfigEntry<float> MaxHorizontalSpeed;
	internal static ConfigEntry<float> InertiaScale;
	internal static ConfigEntry<float> StanceTransitionSpeed;
	internal static ConfigEntry<bool> SmoothWalkStop;
	internal static ConfigEntry<bool> SpeedDebug;

	internal static void Bind(ConfigFile config)
	{
		EnableGroundModel = config.Bind(
			GroundSection,
			"Responsive ground movement",
			true,
			"Source-style wishdir accel/friction for walking. Walk/run speed caps stay Tarkov.");

		Acceleration = config.Bind(
			GroundSection,
			"Acceleration",
			8f,
			new ConfigDescription("How quickly you reach wish speed. Higher is snappier.",
				new AcceptableValueRange<float>(1f, 30f)));

		StoppingFriction = config.Bind(
			GroundSection,
			"Stopping friction",
			6f,
			new ConfigDescription("How quickly you stop after releasing movement keys.",
				new AcceptableValueRange<float>(0.5f, 20f)));

		EnableAirControl = config.Bind(
			AirSection,
			"Source air control",
			true,
			"Mid-air strafe / direction change via AirAccelerate instead of Tarkov AIR_CONTROL lerps.");

		AirAcceleration = config.Bind(
			AirSection,
			"Air acceleration",
			12f,
			new ConfigDescription("Air wishdir acceleration strength.",
				new AcceptableValueRange<float>(1f, 40f)));

		AirCap = config.Bind(
			AirSection,
			"Air wish speed cap",
			0.45f,
			new ConfigDescription("Source airCap as a fraction of wish speed (direction change without rockets).",
				new AcceptableValueRange<float>(0.1f, 1f)));

		SoftBhop = config.Bind(
			AirSection,
			"Soft bunnyhop",
			true,
			"Preserve landing momentum, coyote jump, short low-friction land window. Speed clamped to Max Horizontal Speed.");

		SoftBhopLandFrictionScale = config.Bind(
			AirSection,
			"Soft bhop land friction scale",
			0.15f,
			new ConfigDescription("Ground friction multiplier during the soft-bhop land window (lower = more slide).",
				new AcceptableValueRange<float>(0.01f, 1f)));

		SoftBhopLandWindow = config.Bind(
			AirSection,
			"Soft bhop land window (s)",
			0.2f,
			new ConfigDescription("How long after landing friction stays reduced for soft bhop.",
				new AcceptableValueRange<float>(0.02f, 0.5f)));

		CoyoteTime = config.Bind(
			AirSection,
			"Coyote time (s)",
			0.2f,
			new ConfigDescription("Grace period after leaving ground (stairs/ramps) where jump still works.",
				new AcceptableValueRange<float>(0f, 0.4f)));

		JumpBuffer = config.Bind(
			AirSection,
			"Jump buffer (s)",
			0.14f,
			new ConfigDescription("If you press jump slightly early, it fires on landing.",
				new AcceptableValueRange<float>(0f, 0.3f)));

		SlopeUngroundGrace = config.Bind(
			AirSection,
			"Slope unground grace (s)",
			0.22f,
			new ConfigDescription("Treat brief freefall (stairs/ramps at speed) as still jumpable.",
				new AcceptableValueRange<float>(0.05f, 0.5f)));

		MaxCoyoteFallSpeed = config.Bind(
			AirSection,
			"Max coyote fall speed (m/s)",
			-4.5f,
			new ConfigDescription("Vertical velocity below this cancels coyote (must be negative).",
				new AcceptableValueRange<float>(-12f, -1f)));

		MaxJumpLiftDelay = config.Bind(
			AirSection,
			"Max jump lift delay (s)",
			0.02f,
			new ConfigDescription("Caps Tarkov's speed-based pre-jump delay so direction changes don't stall jumps.",
				new AcceptableValueRange<float>(0f, 0.2f)));

		MaxHorizontalSpeed = config.Bind(
			AirSection,
			"Max horizontal speed (m/s)",
			6.5f,
			new ConfigDescription("Hard clamp for soft bhop / air speed. Keeps Tarkov-ish sprint ceiling.",
				new AcceptableValueRange<float>(3f, 12f)));

		InertiaScale = config.Bind(
			FeelSection,
			"Inertia scale",
			0.55f,
			new ConfigDescription("Scales Tarkov WalkInertia / side-diagonal inertia. 1 = vanilla, 0 = none.",
				new AcceptableValueRange<float>(0.1f, 1f)));

		StanceTransitionSpeed = config.Bind(
			FeelSection,
			"Stance transition speed",
			1.75f,
			new ConfigDescription("Multiplier for crouch/stand/prone pose lerp speed.",
				new AcceptableValueRange<float>(1f, 4f)));

		SmoothWalkStop = config.Bind(
			FeelSection,
			"Smooth walk stop",
			true,
			"Avoids the jarring animator inert cut while Source friction is still decelerating.");

		SpeedDebug = config.Bind(
			DebugSection,
			"On-screen speed debug",
			true,
			"Shows horizontal speed (m/s) and grounded state in the top-left. Leave on while diagnosing feel.");
	}
}
