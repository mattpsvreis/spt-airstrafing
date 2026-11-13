# SourceMovement (SPT 4.1.6)

Client BepInEx plugin that converts Tarkov **player** movement toward Source-engine feel while keeping Tarkov walk/run/crouch/prone **speed caps**.

## What it does (v1 — core feel)

- Source-style ground accel / friction (wishdir) for walking
- Mid-air strafe / direction change via `AirAccelerate`
- Soft bunnyhop: coyote jump, landing momentum, short low-friction land window
- Hard clamp on horizontal speed (default ~sprint) — no infinite speed stacking
- Softer Tarkov inertia (still present, less sticky)
- Snappier crouch / stand / prone transitions
- Less jarring walk-stop animator cut

Sprint is left mostly vanilla in v1.

## Install

1. Build (or copy `SourceMovement.dll`) into:
   `SPT/BepInEx/plugins/SourceMovement/SourceMovement.dll`
2. Launch SPT. Configure in F12 (Configuration Manager).

### Build

```bat
dotnet build plugin\SourceMovement.csproj -c Release -p:SPTPath=D:\SPT
```

The build copies the DLL into `D:\SPT\BepInEx\plugins\SourceMovement\` when that folder exists.

## Incompatible with

Do **not** run together with other mods that rewrite the same movement methods:

- **Aero.Movement** (ground / jump / inert patches overlap)
- **Classic Movement / Old Tarkov Movement** (state replacer / inertia removal)

## Notes

- Local player only; bots unchanged
- No Fika sync in v1
- Optional on-screen speed debug under F12 → Debug
