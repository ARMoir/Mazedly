# Mazedly

**Get lost. Literally.**

A randomly generated, tilt-controlled ASCII maze game by Alex Moir, originally developed in 2020. The Tandy font returns, the GUID color generator returns, and the accelerometer finally gets a starring role. No game engine. Just C#, gravity, and a questionable number of global variables.

Tilt your phone to move the smiley face through a 16 × 10 maze. Collect all three § symbols to advance to a new maze and color scheme. Tilt farther to move faster; beat your personal best. The Invert menu reverses the controls.

[Download the latest Android APK](https://github.com/ARMoir/Mazedly/releases/latest/download/Mazedly.apk) — Android 6+ ARM64, authorized GitHub access required. CI test signing may require uninstalling a differently signed older version (losing local scores).

## The engineering department has discovered sensors

ASCIIPoker brought the Tandy font. BubbleWrap brought Excel-powered brute force. RandomBackground brought randomized colors. Mazedly combines the experiments with a three-axis accelerometer algorithm and fourteen painstakingly handwritten speed cases. Why use one equation when you can give every speed its own personal attention?

## Credits

The maze-generation algorithm was adapted from the C# example on [Rosetta Code — Maze generation](https://rosettacode.org/wiki/Maze_generation) (see its page history for contributors), which also appears in [this 2015 Stack Overflow question](https://stackoverflow.com/questions/31809510/). Alex recalls Rosetta Code as the source. The game, tilt controls, maze text rendering, random palette, timer and progression were built around it. The bundled PxPlus Tandy font is from the [Oldschool PC Font Pack](https://int10h.org/oldschool-pc-fonts/) by VileR. Third-party source and font retain their applicable license terms; verify historical revisions and terms before public redistribution.

## Restoration

- [pre-ai](https://github.com/ARMoir/Mazedly/tree/pre-ai): exact original commit from November 2020, including the original APK.
- master: unchanged original project and side-by-side .NET 10 Android port, version 2.0.11.3 (17).

The native port retains the original maze generator, Tandy font, complementary random colors and the original three-axis direction/speed mapping. It replaces Xamarin dependencies, uses the Android accelerometer with m/s² converted to g, clamps out-of-range speed values, pauses the sensor and game loop in the background, uses a single scheduled UI loop, fixes the high-score preference typo, validates movement and measures glyphs to fit the display. Actual tilt response and layout need device testing.

## Build

Use .NET 10.0.405, Android workload, Android SDK 36 and JDK 21. GitHub Actions builds, verifies and publishes rolling signed APK releases.

```sh
dotnet build Mazedly.Android/Mazedly.Android.csproj -c Release -t:SignAndroidPackage -r android-arm64
```

Moir Studios: the overnight success story several years in the making.

## Browser playground

[Standalone HTML game](docs/index.html): download and open in a browser or serve the docs folder. Play using arrow keys, WASD or held direction buttons. The browser version approximates the Tandy display with a monospace font and substitutes directional controls for the Android accelerometer. GitHub Pages is not configured. No external dependencies.

### 2.0.11.3 build fix

Remove redundant assignments to the read-only .NET Android TextView.IncludeFontPadding property. Both maze layers already disable font padding in the XML layout. No changes to game mechanics or the accelerometer algorithm. Device testing remains pending.
