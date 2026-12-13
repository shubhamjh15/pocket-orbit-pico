# Pocket Orbit

**Throw a moon by hand. Real gravity decides if it stays.**

Pocket Orbit puts a small planet over your real table in PICO passthrough. Pinch the air to pick up
a moon, flick your wrist and let go. While the moon is in your fingers, a line shows exactly where
it will fly, and a card tells you what you're about to make: *"Ellipse, 8.4 s a lap, closest 9 cm"*,
*"Crashes in 1.2 s"*, or *"Escapes. Too fast to keep"*.

It's orbital mechanics you learn with your hands. Too slow and the moon falls in. A gentle sideways
flick closes into a circle. A little faster stretches it into a long ellipse. Faster still and it's gone.

Built for the [Build with AI: PICO Space Program](https://pico-space-program.devpost.com/) (Unity track)
as a second, smaller app next to [Worldsmith](https://github.com/shubhamjh15/worldsmith-pico).

## Why it feels right

The planet's pull is tuned so that **a moon 25 cm out goes round in about six seconds**. That puts
circular speed at about 0.26 m/s and escape speed at about 0.37 m/s, which are exactly the speeds of
a relaxed flick of the wrist. So there is no hidden multiplier between your hand and the moon:
what your hand does is what the moon does.

- **Real N-body gravity.** Every moon pulls every other moon. Kick-drift-kick leapfrog on a fixed
  1/240 s step, which is symplectic, so a circle you throw stays a circle for as long as you watch.
- **The preview is the truth.** The path you see while aiming is computed by the same integrator, on
  a copy of the world, including the other moons. If the line says it misses the planet, it does.
- **Throws that go where your hand was going.** Release velocity is a least-squares fit over the
  last 0.1 s of hand positions, not the last two jittery frames.
- **Moons merge, crash and escape.** Collisions conserve momentum, impacts throw sparks, and a
  moon that leaves the escape sphere unbound is gone for good.

## Six missions

1. **First lap**: get any moon all the way round.
2. **Perfect circle**: an orbit with eccentricity under 0.1, for two laps.
3. **Close shave**: skim within 1.6 planet radii of the surface without touching it.
4. **Thread the ring**: fly a moon through a glowing ring hanging beside the planet.
5. **Crowded sky**: three moons, twenty seconds, no crashes.
6. **Escape velocity**: throw one hard enough that it never comes back.

Pinch the planet itself to clear the sky.

## Controls

| Hands (PICO) | Mouse (Editor or emulator) | What happens |
| --- | --- | --- |
| Pinch the air | Hold left button | Pick up a new moon at your fingertips |
| Move while pinching | Drag (scroll to lift or lower) | Aim; the path and the readout update live |
| Open your fingers | Release | Let it go at your hand's speed |
| Pinch the planet | Click the planet | Clear the sky |

## What's in the repo

```
unity/Assets/PocketOrbit/
  Core/        engine-free C#: the sim, orbital elements, prediction, throw tracking, missions
  Runtime/     Unity: hands (XR Hands on PICO's OpenXR runtime), views, sounds, the app
  Tests/       37 EditMode tests, also run in CI with plain .NET
tools/core-tests/   the CI test project
unity/Packages, ProjectSettings, Assets/XR, Assets/Resources
                    the PICO OS 6 Unity project: PICO Unity SDK (com.bytedance.pico.xr),
                    XR Hands, XR Interaction Toolkit, Input System, URP
unity/Assets/Scenes/PocketOrbit.unity   the passthrough scene (XR Origin + PocketOrbitApp)
unity/Assets/Editor/PocketOrbitBuild.cs reproducible APK build (arm64 headset + x86_64 emulator)
tools/build-all.ps1 one PowerShell command that builds and installs both PICO apps
docs/SETUP.md       building and testing the APK on a laptop
```

All sounds are synthesised in code at start-up and all visuals are built from primitives,
so there are no binary assets.

## Status

- Core physics and missions: done, 37 tests passing in CI.
- Unity runtime: written.
- PICO OS 6 project: in the repo. It uses the same PICO Unity SDK setup that runs Worldsmith in the
  PICO Emulator, with passthrough on and an Android id of `com.shubhamjh15.pocketorbit`.
- APK: not built yet. The build and the emulator test happen on a laptop with Unity
  (see [docs/SETUP.md](docs/SETUP.md)).

## Made with AI

Designed and written with Claude Code: the simulation, the tests, the Unity runtime and these docs.
The PICO CLI handles the PICO SDK setup and emulator runs on the laptop.

## License

MIT
