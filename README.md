# AR Darts

A darts game for Android phones and tablets in augmented reality, built in Unity with C#, AR Foundation and ARCore. ARKit is set up for iOS, but the iOS build hasn't been tested.

## At a glance

```mermaid
flowchart LR
  F[Find a surface] --> P[Tap to place the board]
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
1. Open the folder in Unity 2020.3.49f1 and let the packages resolve.
2. The scene is ready to use. To rebuild it from code, choose **Tools > AR Darts > Rebuild Playable Scene**.
3. **Tools > AR Darts > Build Android APK** writes `Builds/ARDarts.apk`. It runs on ARCore-capable Android devices.

## Tests
`sh Tests/run.sh` checks the scoring (303 checks) on Windows without Unity.

**Status:** the scene runs in Unity 2020.3.49f1, where placing the board, throwing, scoring and reset were checked with simulated throws. The Android APK builds. It has not yet been tried on a phone.
