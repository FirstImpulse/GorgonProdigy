# Gorgon Prodigy

[**Download Gorgon Prodigy v1.24 for Windows (EXE)**](https://github.com/FirstImpulse/GorgonProdigy/releases/download/v1.24/GorgonProdigy-v1.24.exe) · [Release notes and checksum](https://github.com/FirstImpulse/GorgonProdigy/releases/tag/v1.24)

Gorgon Prodigy is an unofficial overlay for **Project: Gorgon**. Track regular and Prodigy XP across multiple skills, estimate your next token, and see which mobs and areas yielded the most loot.

<p>
  <img src="docs/screenshots/Preview.png" alt="Prodigy XP bars, hourly rates and token estimates for four sample skills" width="422" align="top">
  <img src="docs/screenshots/SkillXP.png" alt="Skill XP tab with regular levels, XP per hour and login totals" width="422" align="top">
</p>

## Local preview · v1.25

The download above is the published v1.24 release. Build the preview from this branch using [BUILD.md](BUILD.md).

- **My XP → Combat Wisdom** tracks earnings and lets you set estimated boss timers. **Combat → Death recap** shows incoming hits and heals before a death.
- **Crafting → My collection → History** groups recipe uses and matching XP. Tracked projects count down as you craft.
- **Items → Wallet** separates transactions, balance snapshots and stall sales. **Inventory → Account** finds supplies on other characters and builds transfer checklists.
- **Adventure → My quests → Changes** follows quests and favor. **World Guide → Plan a trip** groups errands and supplies by destination.
- **Windows → Create alerts → Chat alerts** can watch trade, group recruitment and custom keywords. It starts off. Message history stays in memory.
- The tracker reuses local event history on startup. **Settings → Diagnostics** shows cache activity. Keep the daily game logs for recovery.

<p>
  <img src="docs/screenshots/Wisdom.png" alt="Combat Wisdom by enemy with a boss timer and daily graph" width="390" align="top">
  <img src="docs/screenshots/Trip.png" alt="A route with shopping, deliveries and quests grouped by zone" width="390" align="top">
</p>

See [the v1.25 guide](Quick-start.md#tracking-activity-in-v125) for setup, data requirements and estimates. Some tools need detailed log events or exported character and storage reports.

## Window layouts, XP estimates and farming in v1.24

Coming from v1.23? Open **Settings → Updates → Check now** and choose **Download & restart**. The [window layouts guide](Quick-start.md#window-layouts) covers the new presets and shortcuts.

- **Windows → Window layouts** saves a copy of your starting setup. Press **Ctrl + Alt + J** on the tracker to cycle through Combat, Crafting, Exploring and your own layouts. Hold **Shift** when moving a window to skip snapping.
- **Settings → XP tracking** can exclude long gaps for each skill. Hover over a Prodigy bar for the strength of its estimate. Target XP favors active skills and learns from up to eight recent awards for each skill.
- **Loot → Compare places** puts two areas side by side. Compare matched XP, estimated councils, kills and items per hour. Review the size of your sample and unusually long stretches without a pickup. Optionally use your price book for loot.
- **Adventure → Work orders** separates goods in your bags from goods in storage. Crafting reserves order goods by default. **Where to gather** groups shortages from recipes and saved orders by area.
- Return to a search where you left it, or use **Undo** within one minute of removing a goal, shopping list or task. **Settings → Diagnostics** shows the state of logs, reports and automatic local backups.

<p>
  <img src="docs/screenshots/Layouts.png" alt="Window layouts for combat, crafting and exploring" width="400" align="top">
  <img src="docs/screenshots/PlaceCompare.png" alt="Matched XP, loot, kills and items in two areas" width="400" align="top">
</p>

## Adventure and navigation in v1.23

The [feature menu](Quick-start.md#feature-menu) opens wider so you can move between sections from the sidebar. Switch to **Compact** to save screen space. Your XP tracker keeps its own size and position. Star a task for [quick access](docs/screenshots/Favorites.png) or search the menu for both tools and [game entries](docs/screenshots/MenuCatalog.png).

Open **Menu → Adventure** to plan your next stop. The [Adventure guide](Quick-start.md#adventure) explains how to enable the zone assistant, pin a quest, check work orders and see which gifts you have in storage.

- **My quests** shows your active and completed quests, unlocks, requirements and follow-ups.
- **Work orders** groups deliveries by place and recipient. Open an order to check missing goods, compare costs and save shopping lists.
- **NPC favor** shows progress and gift ideas. **Vendors & hangouts** has reset timers and optional reminders.
- **Character progress** opens six panels. Star pages for quick access and use **To Do** to keep a movable checklist.

<p>
  <img src="docs/screenshots/Adventure.png" alt="Adventure tools and page favorites" width="470" align="top">
  <img src="docs/screenshots/ZoneassistantCard.png" alt="Zone assistant for Serbule" width="300" align="top">
</p>

## World Guide and crafting in v1.22

This release adds [**World Guide**](Quick-start.md#world-guide), [**Crafting → XP planner**](Quick-start.md#planning-crafting-xp) and [**Items → Inventory**](Quick-start.md#inventory-and-prices).

- Search across skills, items, recipes, NPCs and quests. Select **How to learn** on a recipe to find sources.
- Compare XP per craft, XP per council and crafts to a target level. Estimates account for first crafts and declining repeat XP.
- Group inventory by location, check duplicate stacks, record personal prices and compare crafting margins.
- Under **Crafting → Shopping lists**, choose **Make or buy** to turn missing ingredients into shared batches. **Where to gather** groups shortages by location.

<p>
  <img src="docs/screenshots/CraftXP.png" alt="Planning Cooking levels with available materials" width="360" align="top">
  <img src="docs/screenshots/Inventory.png" alt="Inventory with stack counts, locations and project requirements" width="360" align="top">
</p>

## Crafting in v1.21

Choose [**Menu → Crafting**](Quick-start.md#crafting-and-equipment) to browse 5,152 recipes by skill, level, product or ingredient. Star recipes and skills, see your first crafts and check how many batches your materials cover.

<p>
  <img src="docs/screenshots/Recipes.png" alt="Cooking recipes sorted by missing ingredients" width="360" align="top">
  <img src="docs/screenshots/Collection.png" alt="Craft counts by skill for a sample character" width="360" align="top">
</p>

Choose **Track** on a recipe to keep its ingredients in view. For multiple recipes, use **Save list** on each, then **Shopping lists → Combine all → Track all**. The tracker uses the latest matching storage export. Refresh your report in the game after gathering or spending materials. Recipe search and list planning also work without an export.

<p>
  <img src="docs/screenshots/CraftTree.png" alt="Expanding butter into milk, salt and muslin" width="360" align="top">
  <img src="docs/screenshots/CraftTracker.png" alt="Floating tracker for four batches of turkey pot pie" width="266" align="top">
</p>

## Getting around

Choose the gold [**Menu**](Quick-start.md#feature-menu) button to see **My XP**, **Items**, **Crafting**, **Adventure**, **World Guide**, **Loot**, **Combat**, **Windows** and **Settings**. Use **Back** for the previous screen or **Tracker** for your XP bars.

**Loot**, **Plan a hunt** and **Session** sit below the skill bars. Use [**Edit shortcuts**](docs/screenshots/MenuShortcuts.png) to pick up to three favorites. Search all tasks from any section. Existing hotkeys still work.

Skills move from Skill XP to [**Prodigy XP → All**](Quick-start.md#choosing-an-xp-tab) when the tracker detects an unlock. Stars follow the skill. **Sync XP** marks a missing balance. Older regular XP stays in session history.

<p>
  <img src="docs/screenshots/Tools.png" alt="The nine menu sections" width="360" align="top">
  <img src="docs/screenshots/MenuCrafting.png" alt="Crafting menu including recipe search and shopping lists" width="360" align="top">
</p>

## Farming tools and overlays

Choose **Menu → Loot → Plan a hunt** to find sources for your wishlist. Open **Combat → Monster guide** for sightings and drops or **My XP → Progress charts** to compare routes. **Ctrl + Alt + I** searches the offline item catalog. Use **Items** to compare equipment or reopen recently viewed items and recipes. Under **Windows**, choose **All windows** to configure the overlays or **Create alerts** to set up notifications. **Ctrl + Alt + D** toggles the farming dashboard.

<p>
  <img src="docs/screenshots/Planner.png" alt="Farm planner with sample hunting locations" width="360" align="top">
  <img src="docs/screenshots/Trends.png" alt="Example session graphs for XP, loot value and kills per minute" width="360" align="top">
</p>

The tracker returns to its original position after you leave Settings. Session images include a separate total for verified mob loot. The first upgrade from a v1.18 loot archive keeps a local backup.

## Loot journal in v1.18

Open the [**Loot** journal](Quick-start.md#loot-journal) to search your pickups by mob or item, compare farming runs and set collection goals. Hover over an item for its icon, requirements, effects and value. Click it to keep the details open and see where you collected it.

<p>
  <img src="docs/screenshots/MobLoot.png" alt="Sample loot from one enemy with quantities and collection frequency" width="380" align="top">
  <img src="docs/screenshots/GearTip.png" alt="Saved gear tooltip with combat refresh, attributes, enchantments, augment and durability" width="380" align="top">
</p>

**Loot → Items → Saved gear** reads the latest matching JSON storage export on request. Hover over a copy to inspect its enchantments and hold **Shift** for more details. The date on the card tells you when the gear was exported. Pickup records only provide base item details.

Detailed pickups need the game's [VIP non-combat logging](https://wiki.projectgorgon.com/wiki/Game_updates/2026-11-16) and a matching combat record. The item catalog works offline. The local archive in `%LOCALAPPDATA%\GorgonProdigy\Loot` contains parsed loot and kill records. Some portions copyright 2026 Elder Game, LLC.

## Skill categories in v1.17

Choose [**Filter → Categories**](Quick-start.md#skill-categories) on either XP tab or in **Session → Skills**. Pick one or more of 11 categories, such as Gathering and Crafting. Each XP tab remembers its own selections. The session chart, totals and shared image count each matching skill once, even when categories overlap.

## Sorting and filtering

Use the compact [Sort and Filter menus](Quick-start.md#sorting-and-filtering-skills) on both XP tabs and in **Session → Skills**. Each XP tab remembers its own sort and filters. Press **Ctrl + F** to search the current view. Filtering a session updates its chart, totals and share image. Scrollbars now match the Gorgon and Classic themes.

## XP tracking and farming

**Prodigy XP** tracks progress toward tokens. [**Skill XP**](docs/screenshots/SkillXP.png) tracks regular leveling, including gathering, crafting and combat. Each tab has Recent, Pinned and All views. Open **Session → All XP** to combine both kinds of earnings or export a [session image](docs/screenshots/SessionCard.png).

Press [**Ctrl + Alt + F**](Quick-start.md#farming) for per-skill token goals, an XP/hour graph, area rankings and pin loadouts. Configure floating notifications and timer reminders under **Settings → Session**.

## Getting started

You’ll need 64-bit Windows 10 or 11 with .NET Framework 4.8. The download is a single, unsigned executable. Windows may show an unknown publisher warning.

1. Download **GorgonProdigy-v1.24.exe** using the link above. Save it in a folder you can write to. Close any previous version and double-click the new EXE. Your settings and synced XP carry over.
2. Run Project: Gorgon in windowed or borderless mode. Enable English chat logging and XP status messages. The tracker finds the default log folder automatically.
3. Regular gains appear automatically in **Skill XP**. If a Prodigy skill shows an estimate, click it, enter the XP shown in the game, and choose **Sync XP**. Keep your daily logs so the tracker can catch up after you close it.

## Updates

To update from **v1.23**, open **Settings → Updates → Check now** and choose **Download & restart**. The same steps work from v1.10.1 onward. In v1.10, **Check now** is on the main Settings page.

The tracker verifies the EXE, replaces it and reopens in the same folder. **Updating from v1.12 or earlier keeps the old filename.** Check **Settings → Updates** after restart to confirm v1.24. Updates installed by v1.12.1 or later rename the EXE to match the new version. If that name is taken, the tracker adds a number such as **(2)**. Shortcuts that point to the old name may need updating.

Check **Settings → Updates** for the installed version or to turn off startup checks. **Later** dismisses the notice until your next launch. Tracking works offline.

If you have v1.9 or earlier, download and run v1.24 once to enable one-click updates.

## While playing

- **Prodigy XP** shows the regular level followed by the Prodigy level in brackets. Pin your favorite skills and set a percentage threshold for a separate column with red alerts.
- **Skill XP** shows regular XP and hourly rates. Gold bars show known next-level progress. Green bars show each skill’s share of XP earned this login when a balance is unavailable.
- **Session** shows a [per-skill chart](docs/screenshots/Session.png) of earned XP, hourly rates and tokens. Use the arrows to review previous sessions.
- **Combat XP** gives each skill a 60-second timer from its last recognized ability use. The XP column shows gains over the last minute. Missing or canceled casts can affect the countdown.
- **Target XP** estimates XP per kill and kills to the next token from earlier fights. The optional name reader uses Windows English OCR.
- **Buffs** can use logged casts and optional icon matching. Shared icons and missing log entries limit recognition.

The title follows your active character. Under [**Settings → Display**](docs/screenshots/Display.png), adjust the opacity of the main tracker, Target XP and the combat timer independently. Drag the Combat XP title to move the window. Press **Ctrl + Alt + P** to toggle click-through.

## Tracking without VIP

Turn on **Chat Log** under **GUI** in Project Gorgon and log in again. Keep English XP status messages enabled. Check **Settings → Logs** in the tracker after earning XP. The regular or Prodigy message count should increase.

Open [**All → + Add skill**](docs/screenshots/AddSkill.png) to choose any of the 36 Prodigy skills. Enter your current bar and any missing levels, then choose **Sync and pin**. A character sheet is optional. Keep daily logs for catch-up, XP per hour, token estimates, alerts and session history.

With basic logs, the [Combat XP window](docs/screenshots/RecentXP.png) can show the last minute of gains. A countdown needs an ability record. New kill estimates and enemy totals need matching combat records. See [setup and limitations](Quick-start.md#tracking-without-vip).

## Interface controls

Choose **Gorgon** for bronze borders and gold progress bars or [**Classic**](docs/screenshots/Classic.png) for the blue theme. Press **Ctrl + Alt + M** for [compact bars](docs/screenshots/Compact.png). **Ctrl + Alt + G** hides or restores all tracker windows without stopping XP tracking. **Ctrl + Alt + X** hides just the main tracker.

Open [**Settings → Display → Hotkeys**](docs/screenshots/Hotkeys.png) to change shortcuts for the tracker, session panel, combat timer, target window and click-through. See the [full shortcut list](Quick-start.md#theme-and-hotkeys).

## Session tools

Choose **New session** to start fresh without logging out. Use the pencil to name a run. The main window asks before closing.

- [Compare](docs/screenshots/Compare.png) shows XP per hour and tokens side by side, including changes for each skill.
- [Enemies](docs/screenshots/Enemies.png) ranks matched kills by XP per kill, observed combat XP per minute or kill count. The panel shows sample counts and how much of your total XP was matched.
- [History](docs/screenshots/History.png) charts daily XP and tokens over 7 or 28 days. **Settings → Session** adds a daily goal, an optional five-minute idle cutoff and token alerts.

See the [quick start](Quick-start.md#session-totals) for the timing rules and controls.

## Data and privacy

The tracker reads local game logs and character reports. Optional screen readers process the marked game regions locally. An update check requests public release information from GitHub using the app name and version. Your game data stays on your PC. Preferences and synced balances live in `%LOCALAPPDATA%\GorgonProdigy\settings.xml`. The screenshots above use sample data.

See the [player guide](Quick-start.md) for setup and troubleshooting. To build from source or run the tests, follow the [build instructions](BUILD.md).

## Credits

Game data comes from the [Project: Gorgon third-party tools catalog](https://cdn.projectgorgon.com/v494/data/index.html). Some portions copyright 2026 Elder Game, LLC. This project is independent of Elder Game, LLC.
