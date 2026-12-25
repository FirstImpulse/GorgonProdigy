# Gorgon Prodigy

[**Download Gorgon Prodigy v1.9 for Windows (EXE)**](https://github.com/FirstImpulse/GorgonProdigy/releases/download/v1.9/GorgonProdigy-v1.9.exe) · [Release notes and checksum](https://github.com/FirstImpulse/GorgonProdigy/releases/tag/v1.9)

Gorgon Prodigy is an unofficial overlay for **Project: Gorgon**. Track several skills at once, see how close each one is to a Prodigy token, and check when to use another combat ability.

<p>
  <img src="docs/screenshots/Preview.png" alt="Prodigy XP bars, hourly rates and token estimates for four sample skills" width="422" align="top">
  <img src="docs/screenshots/CombatXP.png" alt="Combat XP window with four independent countdowns" width="306" align="top">
</p>

## Getting started

You’ll need 64-bit Windows 10 or 11 with .NET Framework 4.8. The download is a single, unsigned executable. Windows may show an unknown publisher warning.

1. Download the public release above or [build v1.10 from this source](BUILD.md). Close any previous version and double-click the new EXE. Your settings and synced XP carry over.
2. Run Project: Gorgon in windowed or borderless mode. Enable English chat logging and XP status messages. The tracker finds the default log folder automatically.
3. If a skill shows an estimate, click it, enter the XP shown in the game, and choose **Sync XP**. Keep your daily logs so the tracker can catch up after you close it.

## Updates

The tracker checks GitHub for a newer stable release at startup. In v1.9, **Download** opens the EXE in your browser. Close the old tracker and run the new file once to switch to v1.10.

Starting with v1.10, choose **Download & restart** to verify the new EXE, replace the current file and reopen the tracker. The filename stays the same so your shortcuts keep working. Keep the EXE in a folder you can write to. **Later** dismisses the notice until your next launch.

Open **Settings** to see the installed version, check manually, or turn off startup checks. Tracking works offline.

## While playing

- **Prodigy XP** shows the regular level followed by the Prodigy level in brackets. Pin your favorite skills and set a percentage threshold for a separate column with red alerts.
- **Combat XP** gives each skill a 60-second timer from its last recognized ability use. The XP column shows gains over the last minute. Missing or canceled casts can affect the countdown.
- **Target XP** estimates XP per kill and kills to the next token from earlier fights. The optional name reader uses Windows English OCR.
- **Buffs** can use logged casts and optional icon matching. Shared icons and missing log entries limit recognition.

Drag the Combat XP title to move the window. Press **Ctrl + Alt + P** to toggle click-through. Reopen the window from Settings.

## Data and privacy

The tracker reads local game logs and character reports. Optional screen readers process the marked game regions locally. An update check requests public release information from GitHub using the app name and version. Your game data stays on your PC. Preferences and synced balances live in `%LOCALAPPDATA%\GorgonProdigy\settings.xml`. The screenshots above use sample data.

See the [player guide](Quick-start.md) for setup and troubleshooting. To build from source or run the tests, follow the [build instructions](BUILD.md).

## Credits

Game data comes from the [Project: Gorgon third-party tools catalog](https://cdn.projectgorgon.com/v494/data/index.html). Some portions copyright 2026 Elder Game, LLC. This project is independent of Elder Game, LLC.
