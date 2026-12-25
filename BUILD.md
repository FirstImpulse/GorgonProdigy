# Build Gorgon Prodigy 1.3

The application uses the x64 .NET Framework 4.8 C# compiler, WPF, Windows Forms and the system Windows Runtime metadata in System32\WinMetadata. The target reader uses Windows.Media.Ocr. Use Windows 10 or 11 with English OCR installed. No package restore or external service is required.

From PowerShell in this extracted directory, run ` .\build.ps1 -Test `. The compiler produces `build\GorgonProdigy.exe`. The preview program renders the app icon and the sample screens using synthetic data. Run ` .\build.ps1 -Test -Smoke ` to include the hidden, temporary window test. It uses throwaway files beneath the build directory and registers the shortcut briefly.

Use `-LocalLogs` to test the default Project Gorgon directory and render a preview with local data. Those extra checks assume an existing login, Prodigy gains, a matching sheet and Priest history. They read game files without changing them. The source archive contains no user reports or log lines. Do not distribute local preview images if you want to keep your character private.

- Model.cs handles daily files, complete lines, character identities, inferred ranges, manual checkpoints and per-skill rates.
- Sheet.cs reads the active character’s report and checks for a usable Prodigy balance.
- Overlay.xaml, Bars.cs and App.cs implement the overlay.
- Hunt.cs matches XP batches and learns per-skill estimates. It keeps up to eight matched kills per enemy, with distinct histories for each character, server and area.
- TargetVision.cs checks the foreground Unity window and reads the user-marked name area locally. TargetDisplay.cs implements the selection tool and click-through card. The smoke test uses synthetic names, never a live capture. To verify the real HUD, mark a target name in windowed mode and compare estimates to a familiar enemy's rewards.
- Checks.cs, Preview.cs and Smoke.cs are separate test programs. They are excluded from the shipping executable.

For each skill the initial possible XP interval is zero through target minus one. Each award shifts the interval by the credited XP. An award without a token keeps only values below the target. A token award keeps only values at or above the target, subtracting one target for the rollover. An unknown starting balance yields a range. Where a zero starting point fits the full history, the display uses that result. Otherwise it uses the midpoint of a narrow interval, or the lower bound for a broad interval. Missing events can invalidate this inference.

Manual values attach to the last processed award using daily file and byte position, log timestamp and grant amount. A skill seeded before any logged award starts with the entered amount. On a fresh scan the program reapplies the checkpoint and processes later awards once. Report timestamps are converted from UTC to local time, matching the game’s daily logs on the same machine.

The rolling rate sums the current login’s awards in the interval (now − window, now]. For a shorter login, or for the Login setting, it uses all gains since login and divides by elapsed login time with a floor of one second. Token ETA uses the unrounded rate. The app refreshes estimates when the log changes and once per second while idle. Both the XP rate and the ETA are suppressed after logout. The existing preferences file accepts the new RateMinutes field, with zero representing Login.

Auto-show defaults to 90 percent for new and upgraded installations. Settings store the percentage in tenths. The comparison uses integer multiplication on the XP balance and target so a displayed percentage cannot trigger the threshold early. ThresholdList keeps new matches first and merges them with the selected view without changing stars or the count of recent skills. The threshold tab uses only the matched list. The build produces GorgonProdigy.exe, distributed as GorgonProdigy-v1.3.exe so it can coexist with the older file.
