# Air Strafing

Air Strafing is a client-sided BepInEx plugin for SPT that adds **Source Engine-style mid-air strafing**.

## Behaviour

- Replaces Tarkov jump air control with `AirAccelerate` wishdir strafe.
- Does not change movement in any other way.

## Compatibility
- Fully compatible with Sage's Advanced Movement.
- **NOT** compatible with Aero's Movement.
- **NOT** compatible with Classic/Old Tarkov Movement.
- Other mods that also rewrite `JumpPlayerState.ProcessJumpMovement` may not be compatible either.

## Install

1. Download the provided release files for SPT 5.0.
2. Drop the files into your root SPT folder, this is where `SPT_Runtime` and `BepInEx` folders are located at.

## License

MIT