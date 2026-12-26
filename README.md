# Ricochet.Robots

A WinUI 3 version of the board game Ricochet Robots, for one player.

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

Open `src/Ricochet.Robots.slnx`, select the platform (x64, x86 or ARM64) and run `Ricochet.Robots (Package)`.

The game rules and view models are in `Ricochet.Robots.Core`, which does not depend on Windows. Test them with:

```
dotnet test src/Ricochet.Robots.Tests
```
