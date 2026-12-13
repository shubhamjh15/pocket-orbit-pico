# Building Pocket Orbit for PICO

The simulation and missions are plain C# and are tested in CI. The PICO project settings, the scene
and the APK need Unity and the PICO Emulator, so they are made on a laptop that already went through
the official PICO Unity setup (the same one used for Worldsmith: Unity 6 with Android Build Support,
`pico-cli`, the PICO OS 6 Unity SDK and the standalone PICO Emulator).

## One prompt for Claude Code on the laptop

```text
Clone https://github.com/shubhamjh15/pocket-orbit-pico into the SpaceProgram folder.

Make unity/ a Unity 6 project in XR Mode the same way as Cup Toss: the official PICOXR template,
the PICO OS 6 SDK packages, XR Interaction Toolkit, Input System and XR Hands, passthrough on,
hands only. Keep everything already in unity/Assets/PocketOrbit exactly as it is.

1. Fix any compile errors without changing behaviour, and run the EditMode tests in
   unity/Assets/PocketOrbit/Tests (all must pass).
2. Create Assets/Scenes/PocketOrbit.unity: the XR Origin rig from the template with passthrough,
   a directional light, and an empty object named PocketOrbit with the PocketOrbitApp component.
   Assign the XR Origin to xrOrigin and the head camera to head. Make it the only scene in Build Settings.
   Add "Sprites/Default" to Always Included Shaders if lines render magenta.
3. Build the APK, install it on the emulator with pico-cli, launch it and use the emulator's hands
   (or the mouse) to throw a moon sideways past the planet. Check the path line appears while
   pinching and the moon orbits after release.
4. Commit ProjectSettings/, Packages/ (manifest and lock file) and the scene, and push to main.
   Do not commit Library/, Temp/, Builds/ or the APK.
5. Tell me what worked and paste any errors.
```

## Running the tests without Unity

```bash
dotnet test tools/core-tests
```
