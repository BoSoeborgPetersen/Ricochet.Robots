# Ricochet.Robots

A WinUI 3 version of the board game Ricochet Robots, for one player.

## Requirements

- Windows 10 version 1809 (build 17763) or later
- .NET 11 SDK
- Visual Studio 2026 with the WinUI application development workload

Open `src/Ricochet.Robots.slnx`, select the platform (x64, x86 or ARM64) and run `Ricochet.Robots (Package)`.

The game rules and view models are in `Ricochet.Robots.Core`, which does not depend on Windows. Test them with:

```
dotnet test src/Ricochet.Robots.Tests
```
