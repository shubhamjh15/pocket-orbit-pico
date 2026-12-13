# Building Pocket Orbit for PICO

The simulation and missions are plain C# and are tested in CI. Only the APK needs Unity and the
PICO Emulator, so it is built on a laptop that already went through the official PICO Unity setup
(the same one used for Worldsmith: Unity 6 with Android Build Support, `pico-cli` and the
standalone PICO Emulator).

## One command, no Claude Code session needed

`tools/build-all.ps1` builds Pocket Orbit and Worldsmith with the installed Unity Editor, installs both on
the PICO Emulator with `pico-cli`, and with `-Release` publishes the Worldsmith APK as a GitHub release.
Start the PICO Emulator first, then in PowerShell, in your SpaceProgram folder:

```powershell
if (!(Test-Path pocket-orbit-pico)) { git clone https://github.com/shubhamjh15/pocket-orbit-pico } else { git -C pocket-orbit-pico pull }
powershell -ExecutionPolicy Bypass -File pocket-orbit-pico\tools\build-all.ps1
```

Add `-Release` to the second line to publish Worldsmith's APK too (needs the GitHub CLI signed in with
`gh auth login`). Build logs land next to each APK in `unity\Builds`. If the script can't find Unity,
pass `-Unity "C:\path\to\Unity.exe"`.

## One prompt for Claude Code on the laptop

The repo already holds the whole PICO OS 6 Unity project: packages, project settings, the PICO XR
loader settings, URP settings and the `PocketOrbit` scene with the XR Origin and the app wired up.
The laptop only has to open it, build it and test it.

```text
Clone https://github.com/shubhamjh15/pocket-orbit-pico into the SpaceProgram folder and open unity/
in the same Unity 6 version used for Worldsmith (Android Build Support installed).

1. Let Unity resolve packages and import. Fix any compile errors without changing behaviour, and
   run the EditMode tests in unity/Assets/PocketOrbit/Tests (all must pass).
2. Open Assets/Scenes/PocketOrbit.unity and check the PocketOrbit object has its xrOrigin and head
   set. Add "Sprites/Default" to Always Included Shaders if lines render magenta.
3. Build with:
   Unity -batchmode -quit -projectPath unity -buildTarget Android
         -executeMethod PocketOrbitBuild.BuildAndroid -outputPath Builds/PocketOrbit.apk
4. Install it on the PICO Emulator with pico-cli, launch it and use the emulator's hands (or the
   mouse) to throw a moon sideways past the planet. Check the path line appears while pinching and
   the moon orbits after release. Take a screenshot of an orbit.
5. Commit any fixes and push to main. Do not commit Library/, Temp/, Builds/ or the APK.
6. Tell me what worked and paste any errors.
```

## Running the tests without Unity

```bash
dotnet test tools/core-tests
```
