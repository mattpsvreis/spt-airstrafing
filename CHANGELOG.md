# Changelog

## 2.1.0 - 2026-12-31

- Reuse movement direction, jump timing, velocity and local player references within each calculation.

## 2.0.0 — 2026-12-23

SPT 5.0 upgrade. This build is for SPT 5.0.x only (EFT 1.3.5 / Unity 6 / IL2CPP / BepInEx 6). It is not compatible with SPT 4.x. No new features were added.

- Ported the client plugin to SPT 5.0.
- Jump air-control patches follow the SPT 5.0 IL2CPP movement types.
- Plugin id `com.dark.airstrafing`.

## 1.2.1 — 2026-11-14

Last SPT 4.x release.

- Debug output is behind F12 options. Verbose bind logs and the on-screen speed readout stay off unless you turn them on.

## 1.2.0 — 2026-11-13

First release.

- Replaces Tarkov jump air control with Source Engine-style `AirAccelerate` strafing.
- Ground movement is unchanged.
- F12 options for air acceleration, wish-speed cap, and an on-screen speed readout.
