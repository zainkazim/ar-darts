# AR Darts

A darts game for Android phones and tablets in augmented reality, built in Unity with C#, AR Foundation and ARCore. ARKit support is included for iOS, but the iOS build hasn't been tested.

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
1. Move the phone slowly until AR tracking finds a surface.
2. Tap a wall or clear surface to place the dartboard.
3. Aim at the board and flick upward on the screen to throw.
4. Darts stick where they land and are scored automatically.

## Code
| File | What it does |
|---|---|
| `Assets/Scripts/ARDartsGameManager.cs` | AR surface placement, touch input, throwing, the score display and round reset |
| `Assets/Scripts/DartProjectile.cs` | Dart flight, alignment with its velocity, impact and sticking |
| `Assets/Scripts/DartboardScorer.cs` | Turns a hit position into a dartboard score (sectors, doubles, trebles, bull) |
| `Assets/Editor/ARDartsProjectBuilder.cs` | Builds the playable scene and prefabs from code, and adds menu items to rebuild the scene and the Android APK |

## Building
Open the folder in Unity Hub (the version is in `ProjectSettings/ProjectVersion.txt`) and let the packages resolve. If the scene is missing, run **Tools > AR Darts > Rebuild Playable Scene**. **Tools > AR Darts > Build Android APK** writes `Builds/ARDarts.apk`. It runs on ARCore-capable Android devices.
