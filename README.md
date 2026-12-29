# AR Darts

A darts game for Android phones and tablets in augmented reality, built in Unity with C#, AR Foundation and ARCore. ARKit is set up for iOS, but the iOS build hasn't been tested.

## At a glance

```mermaid
flowchart LR
  F[Find a wall] --> P[Tap to place the board]
  P --> T[Flick to throw]
  T --> H[Dart sticks]
  H --> S[Score]
  S --> T
```

**To use it:** open the folder in Unity, choose **Tools > AR Darts > Build Android APK**, and install the file on an ARCore phone.

## How it plays
1. Move the phone slowly until a surface turns blue.
2. Tap a wall or clear surface to place the dartboard.
3. Aim at the board and flick upward on the screen to throw.
4. Darts stick where they land and are scored automatically. Three darts make a turn.
5. **Move board** takes the board away so you can place it again. **Reset** clears the score.

## Code
| File | What it does |
|---|---|
| `Assets/Scripts/ARDartsGameManager.cs` | AR surface placement, touch input, throwing, the score display and round reset |
| `Assets/Scripts/DartProjectile.cs` | Dart flight, alignment with its velocity, impact and sticking |
| `Assets/Scripts/DartboardLayout.cs` | The regulation board: scoring and colours. The board picture is painted from the scoring rules |
| `Assets/Scripts/DartboardScorer.cs` | Turns a hit position in the room into a position on the board |
| `Assets/Editor/ARDartsProjectBuilder.cs` | Builds the playable scene and prefabs from code, and adds menu items to rebuild the scene and the Android APK |

## Building
Open the folder in Unity Hub (the version is in `ProjectSettings/ProjectVersion.txt`) and let the packages resolve. If the scene is missing, run **Tools > AR Darts > Rebuild Playable Scene**. **Tools > AR Darts > Build Android APK** writes `Builds/ARDarts.apk`. It runs on ARCore-capable Android devices.

## First opening
Open the project in Unity 2020.3.49f1. The scene, prefabs and materials are rebuilt once by themselves; commit them afterwards. To build the app, choose **Tools > AR Darts > Build Android APK**.

## Tests
`sh Tests/run.sh` checks the scoring (303 checks) on Windows without Unity.

**Status:** the code compiles against the Unity 2020.3.49f1 libraries. The rebuilt scene and the app have not yet been run in Unity or on a phone.
