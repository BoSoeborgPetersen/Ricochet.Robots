# Glidebots

A puzzle game for Windows with sliding robots, for one player. It is made with WinUI 3.

Slide the robots to their targets in as few moves as possible. A robot only stops at a wall or another robot, and has to turn at least once on the way.

| Key | |
| --- | --- |
| P, B, G, Y, R | Select the robot of that color |
| Arrow keys | Move the selected robot |
| Backspace | Undo the last move |
| Enter | Start, next round or new game |

## Requirements

- Windows 10 version 1809 (build 17763) or later
- .NET 11 SDK
- Visual Studio 2026 with the WinUI application development workload

Open `src/Glidebots.slnx`, select the platform (x64, x86 or ARM64) and run `Glidebots (Package)`.

The game rules and view models are in `Glidebots.Core`, which does not depend on Windows. Test them with:

```
dotnet test src/Glidebots.Tests
```

## Microsoft Store

Each build makes the package for the Store, tests it, and keeps it as `store package`. Raise the version in `Package.appxmanifest` for each release. The texts and pictures for the Store are in [store](store/listing.md), and the [privacy policy](PRIVACY.md) is what it links to.
