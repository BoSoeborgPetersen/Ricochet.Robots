# Glidebots in the Microsoft Store

What to fill in at [Partner Center](https://partner.microsoft.com/dashboard), in the order it asks.

## For each release

1. Raise the version in `src/Glidebots/Package.appxmanifest`, but keep its last number at 0. The name and publisher there are the ones from *Product identity*, and must stay the same.
2. Merge that into `main`, and download `store package` from the build on GitHub. It is a zip file with `Glidebots.msixbundle` in it.
3. Open Glidebots in Partner Center, start a submission, and upload the package.

## Pricing and availability

All markets, public, and **Free**.

## Properties

- **Category:** Games, Puzzle & trivia
- **Collects personal information:** No
- **Privacy policy:** https://github.com/BoSoeborgPetersen/Ricochet.Robots/blob/main/PRIVACY.md
- **Support:** https://github.com/BoSoeborgPetersen/Ricochet.Robots/issues
- **System requirements:** keyboard or mouse. Nothing else is needed.

## Age ratings

Choose the game category and answer No to everything: it has no violence, fear, language, gambling, purchases, ads, user content, communication between players, or sharing of location or personal information.

## Packages

Upload `Glidebots.msixbundle`. It is for Windows desktop, on x64 and ARM64.

## Store listing (English)

**Short description**

Slide the robots to their targets in as few moves as possible.

**Description**

Five robots, one board, and no brakes.

A robot in Glidebots slides until a wall or another robot stops it. Find the way to the glowing target in as few moves as you can. Sometimes that takes a little help, as any robot can be moved into place to stop another one.

Every game has 17 targets on a new random board, so no two games are the same. There is no time limit: the clock only runs for those who want to beat it.

Play with the mouse, or only with the keyboard. Take back a move, try a round again to do it in fewer moves, or skip a target and go on.

Free, without ads, purchases or accounts, and it works offline.

**Features**

- A new random board for every game
- 17 targets, with your best number of moves for each
- Undo, restart and skip whenever you want
- Play with the mouse or the keyboard
- No ads, no purchases, no account

**Search terms**

puzzle, robots, sliding, logic, brain teaser, board, offline

**Copyright and trademark info**

© 2023-2026 Bo Søborg Petersen

**Additional license terms**

https://github.com/BoSoeborgPetersen/Ricochet.Robots/blob/main/LICENSE.md

**Developed by**

Bo Søborg Petersen

**Pictures**

- `screenshots/`: all of them, in the order of their names
- `poster.png`: 2:3 poster art
- `box.png`: 1:1 box art

## Submission options

**Why the app needs runFullTrust**

> Glidebots is a desktop app made with WinUI 3 and the Windows App SDK. Such apps run as a full trust process, and need runFullTrust to start. The game does not read files, the registry or the network outside its own package.

**Notes for certification**

> No account or setup is needed. Press Start, click a robot and then an arrow. Skip goes to the next target.
