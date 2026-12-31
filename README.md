# Air Strafing

Air Strafing is a client-sided BepInEx plugin for SPT that adds **Source Engine-style mid-air strafing**.

This build is for SPT 5.0.

**New in 2.1.0** — Air movement reads velocity and jump timing fewer times per frame. Your existing movement settings still apply.

## Behaviour

- Replaces Tarkov jump air control with `AirAccelerate` wishdir strafe.
- Does not change movement in any other way.

## Configuration

F12 opens Configuration Manager.

- **Enable air strafing** — on by default. Turn it off to keep vanilla jump air control.
- **Air acceleration** — how strongly WASD pulls you in air. Default 12.
- **Air wish speed cap** — fraction of jump speed you can add toward wishdir. Default 0.45.
- **On-screen speed debug** and **Verbose logs** — off by default.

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
