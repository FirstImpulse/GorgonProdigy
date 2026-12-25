# Gorgon Prodigy 1.6

Run **GorgonProdigy-v1.6.exe** on 64-bit Windows 10 or 11 with .NET Framework 4.8. The app runs from a single file and can sit beside your damage meter. Use windowed or borderless mode for the floating display.

Close the older tracker before launching v1.6. Your saved XP, stars, rate window and overlay preferences carry over.

## Skill levels

**Priest 110 [47]** means skill level 110 including bonus levels and Prodigy level 47. Only the Prodigy level is in brackets. The label appears beside the skill in all tracker tabs, compact view and both sections of the floating target display.

The regular level comes from the latest matching character sheet or a newer regular XP record. The tracker reads Prodigy levels from detailed XP log records for that character and server. It uses the reported level even when the log starts partway through your progress. A reported zero displays as **[0]**. A dash means the corresponding level is unknown.

For **[—]**, select the skill, enter your in-game Prodigy level and choose **Save level**. This leaves the XP balance and target unchanged. The tracker applies later token awards to that starting level and switches to the game’s reported level when available. Clear the manual field and save to remove it. If the regular level is missing, generate a fresh character sheet in the game.

## Track active buffs and other effects

Open **Settings → Buffs & effects** (also under the crosshair). Enable **Track buffs below the XP bars** and choose **Done**. This is optional and starts off. You can use either mode below or combine them.

- **Cast timers** start from English combat messages aimed at your character, including casts by other players. Supported effects are Adrenaline Wave, Armor Wave, Health Wave, Power Wave, Lend Grace, Unfettered, Toxic Flesh, Gallop, Canter and Coaxed. **Cast ≈ 13s** means the base duration suggests 13 seconds left. Early removals, interruptions and duration modifiers can make that estimate wrong. Recasts refresh it. Reopening the app replays recent casts.
- **Icon detection** also covers effects without a logged cast, including debuffs. Select **Mark buff icons** and drag a rectangle around your own visible effects, leaving room for more in those rows. Mark the actual icon strip, excluding other players, action bars and the target panel. Keep the XP bars outside it. Allow several seconds after returning to the game. Icons around 40 pixels across gave better results than small icons in testing.
- **Icon** means a visual match to a published icon. Each match needs two sightings. Two missed scans remove it and end an associated timer early. A timer shown next to an icon is still an estimate from the log. Without a matching cast, the tracker displays the icon without a countdown. A multiplier counts matching icons, which may differ from the number of stacks.
- **Shared** means several effects use that image. Click its row and choose a name from the list. The choice lasts until the icon disappears or tracking resets. **Automatic** restores the suggested label. A corresponding cast can help identify a shared icon. Unlock click-through with **Ctrl + Alt + P** to interact. Scroll to see more than four rows.
- **Icons paused** marks the last readings while the game is in the background. The tracker clears them after 20 seconds. Covered or scaled icons, overlays, animated effects and updates to the game can cause missed or incorrect matches. **No icons matched** doesn’t mean you have no buffs. The game’s effect pane is the best way to confirm them.

The tracker uses the [v494 third-party data](https://cdn.projectgorgon.com/v494/data/index.html) offline. The catalog describes effects, but it cannot report which ones are active on your character. The app reads only the HUD areas you mark while the game is in front. It keeps thumbnails in memory and stores just the area coordinates and settings. Choose **Clear icon area** to use cast timers alone, or turn buff tracking off to stop both.

## Follow a selected enemy

1. Select an enemy in the game. Keep the game visible and open the **crosshair** in the tracker's title bar. If the tracker is locked, unlock it first with **Ctrl + Alt + P**.
2. Select **Mark enemy name** and drag a box around the name on the fixed target health panel. Use the name in the HUD, away from the moving name over the creature. Include room for longer names and keep health numbers, buff icons and other labels outside the box. **Esc** cancels.
3. Marking the box enables the display and saves its location. Choose **Done** and return focus to the game. Select a familiar enemy to see the estimate. Choose **Move display** and click where its upper-left corner should go if the default position covers your HUD. The panel lets clicks pass through to the game.
4. To stop, open the crosshair and uncheck **Show floating target XP**. **Clear name area** forgets the box. With the display enabled and no area marked, the panel can still use recent ability targets and direct hits. **Show preview** uses a recent enemy to test placement.

**Before the kill**, the tracker shows per-skill medians from up to eight previous matched kills of the same enemy by this character. It prefers kills in the current area and falls back to all areas if needed. Each skill uses the kills where it earned XP. These are historical examples. Different active skills, groups and buffs can change your actual rewards. An unfamiliar enemy needs a matching direct kill before an estimate is available.

**Kills left** divides the remaining Prodigy XP for each skill by that enemy’s median XP for that skill and rounds up. With 1,001 XP remaining at 500 XP per kill, the tracker shows 3. The estimate assumes each future kill earns that skill a similar reward. **≤** marks an upper bound at that rate when only a minimum balance is known. **—** means regular XP, a missing balance or a conflict that needs a sync. A new token starts the calculation again with any XP carried over. Skills with no known reward from that enemy have no prediction.

**After the kill**, green values show the XP amounts logged per skill for seven seconds. The previous kill can appear under a newly selected enemy. Regular combat XP is labeled separately and never goes into your Prodigy bars. The award lines omit the enemy ID, so attribution uses nearby XP messages from the same second as your direct fatal hit. A missing or ambiguous match can show **Unmatched**. Party kills, pets and indirect damage may lack a named finishing hit and produce no award card. Their logged Prodigy gains still count toward the tracker.

**Keep panel visible between targets** is on by default. It replaces an empty panel with a short waiting message. Turn it off in the crosshair menu to hide the panel between fights. The reader can confirm a name immediately when two readings agree. It also combines readings across short gaps. It holds the last confirmed name for up to three seconds. The panel hides when you switch away from the game or minimize the tracker.

**Ability target** and **Last hit** are fallbacks when the name is unclear. They identify the enemy named by a recent ability attempt or a direct attack for up to eight seconds. An attempt can appear before damage, including during cooldown or out of range. These labels can refer to an earlier target if you have just switched. The ability fallback checks new UseAbility lines in the game's local Player.log next to ChatLogs, only while the display is active and the game is in front. It requires an exact enemy name from the character’s combat history. The tracker works without this file.

**If the panel stays idle**, open the crosshair and check the last reading. Choose **Restart reader** to retry without changing your saved box. If the game moved the target panel, choose **Mark name again** and include the entire name. A covered name area requires moving the overlapping window.

**If the name is missing or incorrect**, make sure the game is in front, the tracker is not minimized and the name area is unobstructed. Mark it again after moving the HUD or changing scale. The name reader uses Windows OCR locally on the selected rectangle. It can misread stylized text. Check that English OCR is installed in Windows language settings. The tracker saves your rectangle coordinates and does not save or upload screenshots. The floating display is off until you enable it.

## Automatically show skills near a token

**Auto-show starts at 90%.** Open **Settings → Auto-show skills at** to enter a value from 0.1 to 99.9 percent, then select **Save settings**. Uncheck the option to return to the previous views. The percentage applies to all skills and characters.

- **Pinned** gets a separate column for every skill that meets the threshold. It appears automatically to the right and scrolls independently. Qualifying skills leave the main Pinned list, including starred ones. When the bar drops below the cutoff, starred skills return to Pinned. Your stars stay intact.
- **A red dot** beside a percentage means a new alert. Click the dot to acknowledge that skill. **Acknowledge all** in the column clears all current dots. The skill stays in the column with a gold diamond as long as it qualifies. Unlock click-through with **Ctrl + Alt + P** to use the buttons.
- **The 90%+ tab** shows the matching skills on their own. Its red dot stays on until all alerts have been acknowledged. If a skill already rolled over, look for its name under **Earlier alerts** in this tab. **Acknowledge all** here clears both current and earlier notices. Opening the tab alone leaves dots intact.
- Acknowledgments are saved per character and skill. Ordinary gains above the cutoff do not bring a dot back. A new crossing starts a new alert. Recent and All still show matches at the top.
- Each skill uses its own XP target. At 90%, the standard bar qualifies at 225,000,000 XP and Endurance at 225,000 XP. The comparison uses the underlying XP value. The displayed percentage rounds down to one decimal place. Skills marked **≈** use their estimated balance and **≥** skills use the minimum logged amount. Sync the skill to make the threshold exact.

## XP per hour and time to the next token

Each bar shows the skill’s Prodigy XP per hour and its estimated time to the next token. Both numbers stay visible in compact mode. In a narrow window, **ETA** means time until the next token. Hover over the row or click the skill for the full hourly rate.

Open **Settings → XP per hour and token ETA** to choose **5 min**, **15 min** (default), **60 min**, or **Login**. Save settings to apply your selection to all skills. A shorter window responds faster to changes in your group or hunting spot. Login averages all time since the current login, including breaks.

The tracker counts the Prodigy XP awarded to that skill in the selected time window. If you logged in more recently, it uses elapsed time since login. It can reconstruct the rate from the game log even when the tracker was closed. A manual XP sync or a new character sheet affects the remaining balance without counting as earned XP.

The estimate divides remaining XP by the current rate. It changes as your pace changes. A token award starts the next estimate with any XP that carried over. **≤** indicates the longest projected time at that pace when the starting balance is only a minimum. **—** indicates no recent gains or that you are logged out. Early estimates can fluctuate until you have several minutes of awards.

## Set up your bars

1. **Recent** starts with the four skills that earned Prodigy XP most recently. Auto-show matches appear first, followed by the other recent skills in alphabetical order.
2. Open **All** and click the star beside each skill you want. Switch to **Pinned** for starred skills and any auto-show matches. Pins and synced XP are saved separately for each character and server.
3. If a skill has no recorded gains yet, open **All → + From sheet**. Choose a capped skill with Prodigy unlocked, enter its current XP and select **Sync and pin**. The sheet can list capped skills that do not support Prodigy. The button appears when a matching sheet has additional capped skills.
4. Each row shows current progress toward the next token. Select a row to see XP and tokens earned during this login, both levels when available, and the source of the balance. Hover for a quick breakdown.

## Get an accurate starting balance

The app rechecks the character report when it changes, including on zone changes. If a skill supplies a usable Prodigy balance, the app starts there and adds awards with later log timestamps. The game records whole seconds. A gain in the same second as the report is treated as included.

The current character report can show **0 / -1** for ordinary skill XP at the cap. This gives no Prodigy balance. In that case the tracker reconstructs progress from the available award and token history.

- **≈** means the value is an estimate. Click the row to see the possible range based on the available logs.
- **≥** marks a minimum. Earlier gains are unknown. The amount left is an upper bound.
- For an exact start, pause between fights until gains stop appearing, select a skill, enter the in-game **current Prodigy XP** toward the next token, and select **Sync XP**. Enter the current bar amount, excluding previous tokens. Repeat for each desired skill. The tracker adds subsequent awards automatically and carries extra XP into the next bar.
- **Use automatic tracking** removes that skill’s manual starting point and custom target. A manually added skill with no other data will disappear until it earns XP.

The [Project Gorgon wiki](https://wiki.projectgorgon.com/wiki/Prodigy_Potential) describes the usual 250,000,000 XP per token. Endurance defaults to 250,000 based on the token intervals observed in local logs. You can change the target when syncing a skill. The tracker counts earned tokens in the current login, regardless of spending.

## Overlay controls

| Control | What it does |
| --- | --- |
| Drag the title bar | Move the window |
| Drag its left or right edge | Change the width |
| Double-click the title or use the chevron | Switch between compact and detailed bars |
| Lock icon or **Ctrl + Alt + P** | Pass clicks through to the game. Use the shortcut again to unlock |
| Crosshair | Set up the selected enemy reader, position the XP panel or configure buffs |
| Gear | Configure buffs, opacity, scale, always-on-top, recent skill count, visible rows, and log folder |
| Scroll wheel | Browse skills beyond the visible rows |
| Escape or back arrow | Leave settings or skill details without applying edits |

If another app has the shortcut, click-through stays disabled. Minimize sends the window to the taskbar. Closing exits. The tracker starts unlocked.

## Files and troubleshooting

The app reads the game’s English daily Chat-YY-MM-DD.log files under `%USERPROFILE%\AppData\LocalLow\Elder Game\Project Gorgon\ChatLogs`. It reads the matching Character sheet in the adjacent Reports folder. Settings and manual balances are saved under `%LOCALAPPDATA%\GorgonProdigy\settings.xml`. The app works locally and never modifies game files or sends chat anywhere.

If the tracker is empty, enable chat logging and XP status messages, check the log folder in Settings and log in again. For sheet updates, enable automatic character reports on area changes in the game's VIP settings. The app reads complete lines after the game writes them to disk. The green dot indicates that a login was found without a later logout. It can remain green after a game crash.

Keep your daily logs for automatic catch-up after restarting. If you delete or replace logs, play on another computer, or miss awards while logging is disabled, check each bar in the game and sync again. If a token conflicts with a synced balance, the tracker returns to an estimate for that skill.

Some portions copyright 2026 Elder Game, LLC. This unofficial tracker is independent of the game client.
