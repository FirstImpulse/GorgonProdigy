# Gorgon Prodigy

Gorgon Prodigy is an unofficial Windows overlay for **Project: Gorgon**. Track several skills at once, see how close they are to a Prodigy token, and check which combat skills need another ability use.

<p>
  <img src="docs/screenshots/Preview.png" alt="Prodigy XP bars, hourly rates and token estimates for four sample skills" width="422" align="top">
  <img src="docs/screenshots/CombatXP.png" alt="Combat XP window with four independent countdowns" width="306" align="top">
</p>

## Getting started

1. On 64-bit Windows 10 or 11, install .NET Framework 4.8 if needed. For the floating overlays, run the game in windowed or borderless mode.
2. Download the source using **Code → Download ZIP**, extract it, and open Windows PowerShell in the folder containing `build.ps1`.
3. Build the tracker and run its checks, then start the app.

```powershell
.\build.ps1 -Test
.\build\GorgonProdigy.exe
```

Enable English chat logging and XP status messages in the game. The tracker finds the default log folder automatically. If your balance is estimated, click a skill and choose **Sync XP** to enter its current value. Keep the daily logs so it can catch up after you close the app.

## While playing

- **Prodigy XP** shows the current level and the Prodigy level in brackets. Pin favorite skills and set a threshold for a separate column with red alerts.
- **Combat XP** counts down 60 seconds from the last recognized ability use for each skill. The XP column shows the last minute of logged gains. These timers estimate eligibility. A canceled or missing cast can affect the result.
- **Target XP** estimates XP per kill and kills to the next token from earlier fights. The optional name reader uses Windows English OCR.
- **Buffs** can use logged casts and optional icon matching. Shared icons and missing log entries limit recognition.

Drag the Combat XP title to reposition it. **Ctrl + Alt + P** toggles click-through. The gear menu reopens the Combat XP window.

## Data and privacy

The tracker reads local game logs and character reports. Optional screen readers process the marked game regions locally. Preferences and synced balances live in `%LOCALAPPDATA%\GorgonProdigy\settings.xml`. The screenshots above use sample data.

See the [player guide](Quick-start.md) for setup and troubleshooting, or [build notes](BUILD.md) for test options and implementation details. Tags `v1.0` through `v1.8` preserve the imported source snapshots.

## Credits

Game data comes from the [Project: Gorgon third-party tools catalog](https://cdn.projectgorgon.com/v494/data/index.html). Some portions copyright 2026 Elder Game, LLC. This project is independent of Elder Game, LLC.
