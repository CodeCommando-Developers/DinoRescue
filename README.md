# Dino Rescue • Ashfall Valley

Run 1,200 metres to the cave before ash covers the valley. The trail crosses Fern Flats, Cinder Bluff and Lantern Hollow. You have five minutes. The parent runs automatically. A clear route takes four minutes, so a missed jump needn't end a run.

Jump over rocks, brambles, fallen logs and boulders. A collision slows you for two seconds and costs about 1.56 seconds of progress. Jump across a glowing nest to rescue its hatchling. Each rescued hatchling follows you to shelter. Reaching the cave on time wins, and bringing all three hatchlings unlocks the family ending.

## Run in Unity

1. Extract this archive to a writable location. In Unity Hub, add the **DinoRescue** folder that contains **Assets**, **Packages** and **ProjectSettings**.
2. Open the project with **Unity 6.3 LTS**. It targets **6000.3.14f1**. Wait for scripts and assets to finish importing.
3. Choose **Dino Rescue → Open Ashfall Valley** and press **Play**. The cameras, sound and artwork are created at runtime. Look in the Game view.
4. Choose **Dino Rescue → Check route** to simulate 15 combinations of jump timing and frame rate, plus a run with no jumps. The validator reports an obstacle or timing issue if the new route fails.

The scene is `Assets/Scenes/AshfallValley.unity`. The editor also selects this scene as the Play Mode start scene. The project uses the built-in render pipeline, a custom unlit sprite shader and the classic Unity Input Manager. Keep that input backend enabled.

## Controls

| Action | Keyboard | Pointer or touchscreen | Gamepad |
|---|---|---|---|
| Start, resume or play again | Enter or Space | Select the button | Primary button |
| Jump | Space, Up or W | Click or tap the trail | Primary button |
| Pause | P or Esc | Pause icon | Start |
| Restart while paused | R | Restart Run | — |
| Return to title after a run | Esc | Main Menu | Start |
| Sound | M | Speaker on title or pause screen | — |

Press once for each jump. Aim to take off when the obstacle is about one dinosaur length ahead. A late press just before landing is buffered for the next jump. The clock pauses when focus is lost. Best time, most hatchlings brought home and sound preference are saved locally.

## Export a Unity player

In Unity Hub, add the build support modules for the platforms you want. Switch to that platform in **File → Build Profiles** and let the import finish. Then use these project commands.

| Dino Rescue → Build | Output relative to this project |
|---|---|
| Windows 64-bit | `Builds/Windows/DinoRescue.exe` and the accompanying player files |
| Android test APK | `Builds/Android/DinoRescue.apk` |
| Android store bundle | `Builds/Android/DinoRescue.aab` |
| iOS Xcode project | `Builds/iOS/` |

Distribute the whole Windows output folder together. For Android, install the SDK, NDK and OpenJDK alongside the module. The project is configured for ARM64 and IL2CPP. Set your own upload keystore and alias in Android Publishing Settings for an AAB. For iOS, use Xcode on macOS to set the team, sign and archive the exported project.

Before public distribution, replace the placeholder company name and `com.ashfallvalley.dinorescue` identifiers in Player Settings. Review the icon sizes and version numbers for your targets. Use your own signing credentials and test on real devices. Store accounts, submissions, achievements, cloud saves and platform SDK integrations are outside this package.

## Edit the game

| File | Purpose |
|---|---|
| `Assets/Resources/Route.csv` | Hand-placed trail items in metres. Each row holds the type, centre, width and clearance height. |
| `Assets/Scripts/Core/Trail.cs` | Route validation, fixed 60 Hz simulation, jumps, collisions, pickups and time limit. |
| `Assets/Scripts/Core/GameSession.cs` | Input actions, pause, replay and records. |
| `Assets/Scripts/Core/TrailView.cs` | Layered scenery, animation, interface and cave. |
| `Assets/Scripts/Unity/TrailGame.cs` | Unity lifecycle, keyboard and touch input, safe area, rendering, sound and PlayerPrefs. |
| `Assets/Resources/Art/` | PNG sprite atlas and matching cell map. |
| `Assets/Resources/Audio/` | Six original sound effects. |
| `Assets/Editor/` | Scene, route test and build menu commands. |

Use the types `rock`, `log`, `thorns`, `boulders` and `nest`. Keep rows in increasing distance order. The parser expects three nests and at least seven metres between item centres. Keep centres at least 12 metres from either end, widths at most 1.5 m and heights at most 1.1 m. Run **Check route** after changing the file.

## Separate Windows playtest

`DesktopPlaytest/` contains the source for a standalone .NET 8 and SDL2 player outside Unity's Assets folder. It shares the C# simulation and drawing code, route, sounds and artwork. The playtest has its own input and rendering backend and its own save file. Unity builds do not require SDL2 or the .NET SDK.

To rebuild this alternate player from the project root with the .NET 8 SDK, run

```text
dotnet publish DesktopPlaytest/DinoRescue.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=true -p:TrimMode=link -o Builds/Playtest
```

After editing the PNG atlas, refresh the desktop copy with `python DesktopPlaytest/PackAtlas.py` using Python 3 and Pillow, then republish. Retain the third-party notices in distributions. The artwork includes rasterised lettering from Barlow Condensed, DM Mono and Space Grotesk.

## What was tested

The runtime and editor C# scripts compiled against the Unity 6000.3.14f1 assemblies. The simulation finished in 04:00 with all three rescues in each of 15 timing tests. With no jumps it timed out at 05:00, about 113 m short of the cave. A headless SDL2 test on Linux exercised real rendering, simulated keyboard, pointer and controller input, pause, retry, saving and both outcomes.

The Unity editor could not start its local licensing and build services in the build environment. The scene import, shader, Play Mode and native Unity exports still need verification in an activated editor. The separate Windows x64 playtest was cross-compiled and has not been launched on Windows. No mobile package was built or signed.
