# Gorgon Prodigy 1.25

Run **GorgonProdigy-v1.25.exe** on 64-bit Windows 10 or 11 with .NET Framework 4.8. The app runs from a single file and can sit beside your damage meter. Use windowed or borderless mode for the floating display.

Close the older tracker before launching v1.25. Your saved XP, stars, rate window and overlay preferences carry over. Keep the EXE in a folder where you can save files. Settings may shift temporarily to fit your screen. Returning to the tracker restores its original position if it still fits.

## Feature menu

Choose the gold [**Menu**](docs/screenshots/Tools.png) button beside your XP tabs. Pick a section, then choose a task. Each task has a short explanation.

| I want to… | Where to go |
| --- | --- |
| Follow Combat Wisdom or start a boss timer | **My XP → Combat Wisdom** |
| Review a death | **Combat → Death recap** |
| Review my crafts | **Crafting → My collection → History** |
| Check balances and stall sales | **Items → Wallet** |
| Find items on other characters | **Items → Inventory → Account** |
| Check quest and favor changes | **Adventure → My quests → Changes** |
| Make a route | **World Guide → Plan a trip** |
| Watch trade or group messages | **Windows → Create alerts → Chat alerts** |
| See the XP I earned today | **My XP → Daily history** |
| Search for an NPC or quest | [**World Guide → Search everything**](docs/screenshots/Universal.png) |
| See what's nearby or pin a quest | [**Adventure → Zone assistant**](#adventure) |
| Find duplicate stacks | [**Items → Inventory → Filter**](docs/screenshots/Inventory.png) |
| Plan crafting levels | [**Crafting → XP planner**](docs/screenshots/CraftXP.png) |
| Find out how to make an item | [**Crafting → Find a recipe**](docs/screenshots/MenuCrafting.png) |
| See what I picked up | **Loot → Loot journal** |
| Compare two hunting areas | [**Loot → Compare places**](docs/screenshots/PlaceCompare.png) |
| Save or recover window positions | [**Windows → Window layouts**](#window-layouts) |
| Check why data is missing | [**Settings → Diagnostics**](#files-and-troubleshooting) |
| Check which skills can earn XP | **Combat → Combat timer** |
| Show or hide a floating window | **Windows → All windows** |
| Change the size of the app | **Settings → Appearance** |

**Back** goes one step back. **Menu** takes you to all nine sections. **Tracker** goes straight to your XP bars. Choose **Save settings** before you leave Settings to keep your edits.

- **Switch sections** using the left sidebar. Choose [**Compact**](docs/screenshots/ToolsNarrow.png) for a smaller window or **Expand** to bring the sidebar back when space allows. Drag either side to adjust the width. On a tool page, drag the bottom edge to resize the results list. The tracker keeps its own width and position.
- **Keep favorites handy** by clicking the star beside a task. [Starred tasks](docs/screenshots/Favorites.png) appear above the nine sections. To start here every time, uncheck **Reopen my last section**.
- **Find something** with **Ctrl + F**. In the menu, try [**timer**](docs/screenshots/MenuSearch.png) for tools or [**butter**](docs/screenshots/MenuCatalog.png) for recipes and items. **Enter** opens a single matching tool, or the first catalog result when there are no matching tools. **×** or **Esc** clears the menu search. Inside a tool with a search box, **Ctrl + F** searches that page.

The buttons below your skills open **Loot**, **Plan a hunt** and **Session** with one click. To change them, open [**Menu → Edit shortcuts**](docs/screenshots/MenuShortcuts.png). Remove a shortcut with **×**, pick a section and select a new task. Choose up to three in order, then press **Done**. To hide the row, remove all three and press **Done**. **Reset** restores the defaults. The keyboard shortcuts stay the same.

Search and filter pages such as **Find a recipe**, **Inventory**, **Loot journal** and **Work orders** keep your query, filters and scroll position when you switch sections. The tracker clears this temporary history when you change characters or restart.

If you remove a goal, recipe list, order supply or task by mistake, choose **Undo** within a minute. Up to eight recent changes are available in reverse order. A newer entry with the same key takes priority.

### Plan a hunt

1. Press **Ctrl + Alt + I** to search by name, ID, category or skill. Hover for a card or select an item for recorded sources, catalog sources, recipes and storage locations.
2. Choose **Plan / wishlist**, enter how many more items you want, then select **Estimate**. **Add to wishlist** counts future verified mob receipts. Manage those goals under **Loot → Wishlist**.
3. Open [**Loot → Plan a hunt**](docs/screenshots/Planner.png) to compare areas for several goals. It ranks by number of goals covered, then by the time needed to finish the slowest of those goals. Pick an item to compare mobs by location, sample size, items per hour, kills needed, expected XP and estimated finish.

Estimates assume your observed pace continues. Small samples and shared kills can skew them. Missing times stay unknown. Only your own logged kills supply timed XP. Detailed pickup features require matching mob receipts as described in the [loot journal](#loot-journal).

### Review your results

- Choose [**Loot → Compare places**](docs/screenshots/PlaceCompare.png) after logging kills in two areas. Click either area name to change it. Hourly rates use the recorded fights in each area, including time between kills up to five minutes. A dash means no measurable time. Matched XP includes regular and Prodigy awards from your own kills. Compare the sample sizes alongside the rates.
- Under **Items → Price book**, switch **Loot: base** to **Loot: my prices** to value pickups with your latest saved prices. You can also switch from either loot comparison. This setting applies to past and future loot estimates, the ticker, value alerts, dashboard, graphs and session cards. Items without a saved price keep their catalog value. No-resell receipts always count as zero. Crafting has its own price switch.

- **Loot → Places visited** lists previous sessions, top mobs by total loot value, past pickups and wishlist sources. Save the leading skills from your best five-minute stretch as a pin loadout under **Combat → Pinned skill sets**. This leaves your active pins unchanged. The recommendation uses earned XP and cannot identify your equipped skill bars.
- [**Combat → Monster guide**](docs/screenshots/Beast.png) shows first and last sightings, locations, verified kills, looted corpses, recorded XP by skill, timed fights and dry streaks. The app keeps a .loot.v1 backup when it upgrades an existing archive. A nonfatal hit records a sighting without adding a kill. Older archive records lack per-skill XP and timing unless their chat logs are still available. A one-hit kill has no measurable duration.
- [**My XP → Progress charts**](docs/screenshots/Trends.png) shows combined XP, loot value and kills per minute by session, calendar day, Monday-based week or month. Hover over bars for values. Use **Refresh** for a current snapshot. **Routes** compares recent sessions with the latest one. XP charts rely on available daily logs. Archived loot can extend further back.
- **Session → Skills → Share** adds a separate line for all verified mob loot in the session. Skill filters apply to the XP breakdown. Shared cards omit character, server and session names.

### Adventure

Open [**Menu → Adventure**](docs/screenshots/Adventure.png). Use the star beside any menu task to put it in **Favorites** on the main menu. Stars on the favor page are for NPCs.

Use the latest character sheet and storage report for the same character and server. The bottom of each personal list shows report times. Export again after accepting quests, giving gifts or moving items. Missing reports leave the corresponding information unknown. You can still add your own tasks to **To Do** after the tracker identifies your character in the game logs.

- [**Zone assistant**](docs/screenshots/ZoneassistantCard.png) shows relevant quests, deliveries, gift recipients, vendor timers and missing supplies with known local sources. Pick a zone to plan a trip or use **My zone** to follow area messages. Click a row to open the filtered list. Choose **Window → On entry** to see this panel automatically. **Show now** previews it. The × hides the current visit. This panel shares its display time with Area summary.
- [**My quests**](docs/screenshots/Journal.png) searches quest names, objectives, NPCs, zones and rewards. Combine the status, zone, NPC and reward filters. A diamond marks a pin. Open a quest for reported status, prerequisites, next quests and rewards. **Pin to To Do** keeps it on your checklist. Catalog conditions can be incomplete.
- [**Work orders**](docs/screenshots/Orders.png) groups orders by delivery location and recipient. **Ready** shows what you can deliver from your bags. **In storage** means you have enough once you collect the remaining goods. **Missing** shows known shortages. Orders with unknown quantities stay under **Active**. **Add supplies to list** puts the requested goods in **Crafting → Shopping lists**. Open a guaranteed recipe to check ingredients, or add the missing batches directly. A saved larger quantity takes priority. Profit uses the full order's estimated material cost and your current pricing mode. Random outputs and extra fees can leave costs unknown.
- **Crafting → Shopping lists** reserves active work order goods before calculating recipe shortages. Expand **Reserved for active orders** to see which items are held. Switch off **Orders reserved** to allow the same items in crafting calculations. The tracker flags storage snapshots that are at least an hour old. Export again after moving items.
- [**Where to gather**](docs/screenshots/Stops24.png) groups needed materials from saved recipes and order supplies by NPC or quest area and by mob drops you recorded. A material can have several sources. Pick one source for each shortage. Guaranteed products from saved recipes count toward matching deliveries.
- [**NPC favor**](docs/screenshots/Favor.png) filters by area, rank, favorites or available gifts. Open a name for the reported weekly count, gifts in storage and known service or storage unlocks. Loved categories appear first. Item keywords suggest possible matches, so check restrictions in game. [Favor thresholds](https://wiki.projectgorgon.com/wiki/Favor#Relationship_levels) determine progress within the reported rank.
- [**Vendors & hangouts**](docs/screenshots/VendorTimes.png) shows spending and local reset times. A due timer is an estimate until a new report arrives. Expand **Reminders** to enable reset alerts, hangout completion estimates or a login reminder. The hangout clock uses [offline time](https://wiki.projectgorgon.com/wiki/Favor#Hanging_Out) after the report. It pauses on login and needs recorded logout messages. A missing logout or a changed activity can affect the estimate.
- [**Character progress**](docs/screenshots/Completion.png) links to quests, crafting, friendships, unlocked titles, skills and Prodigy milestones. Rings use only reported entries. Friendships use recognized NPCs with a known rank. Title and Prodigy counts have no assumed maximum.
- [**To Do**](docs/screenshots/ToDoCard.png) combines pinned quests, orders, NPCs, your current hangout, shopping lists and custom notes for this character. Use **↑** to move a task to the top, check a box to mark it done and **×** to remove it. Checkmarks are yours to control, independent of game progress.

The adventure windows and reminders start off. Use **Windows → All windows** to adjust visibility, scale, opacity and click-through. Drag the title to move a panel. Disable click-through to use its buttons.

### World Guide

Open the [World Guide menu](docs/screenshots/MenuWorld.png) to start with an NPC, quest, gift or catalog search.

Type at least two characters in the menu for up to four catalog suggestions. Choose **All catalog matches** for additional results, or open [**World Guide → Search everything**](docs/screenshots/Universal.png). Results cover items, recipes, NPCs, quests and skills. Choose a type to narrow the list. Right-click an item or recipe row for shortcuts such as pricing, gift suggestions, recipe sources or favorites.

- Select [**How to learn**](docs/screenshots/Learning.png) on a recipe to find trainers, books, quests, hangouts, NPC gifts and automatic skill rewards when listed. The v494 catalog has sources for 4,448 recipes. Missing data leaves the source unknown.
- **Find an NPC** accepts a name, area, service or skill. Open a [trainer](docs/screenshots/Trainer.png) and expand the headings for abilities, recipes, gift preferences and related quests. **Find a gift** starts from an item and lists [possible recipients](docs/screenshots/Gifts.png). These suggestions use item keywords. Check individual requirements and favor in game.
- **Quests** searches names, areas, NPCs and rewards. Select a [quest](docs/screenshots/Quest.png) for objectives and rewards. A matching character sheet adds personal quest status to quest details.

### Planning crafting XP

Open [**Crafting → XP planner**](docs/screenshots/CraftXP.png). Select **Skill**, then **Levels**. Enter the level you want to earn before bonus levels. **Apply** saves the target. If the tracker has no level, enter one manually. A manual start assumes zero XP toward the next level.

**Recommended** puts eligible recipes with enough materials for one craft first and ranks them by the next award. **Ready** checks materials for one craft. Use **Sort** to compare XP, XP per council or fewest crafts to your target. Select a recipe to see details. The count assumes you keep making that recipe, carry excess XP forward and unlock levels as needed.

The planner estimates [repeat XP drop-off](https://wiki.projectgorgon.com/wiki/Game_updates/2019-08-25#Recipe_XP_Drop-off) from each recipe’s level, rate and percentage. It uses a first award once for a reported count of zero and assumes repeat XP for unreported recipes. It uses the current bar from a matching character sheet when available, followed by the skill’s XP table. Buffs, bonuses, rounding and level caps can change actual results. Some recipes stop awarding XP before the goal.

### Inventory and prices

- [**Items → Inventory**](docs/screenshots/Inventory.png) uses the latest storage export. Filter by location, duplicate stacks or requirements from saved projects. Sort by name, quantity or value, or group by storage location. The total covers matching stacks with known prices. Duplicate counts apply across all locations.
- On an item, expand **Crafting**, **Your pickups**, **Catalog sources** or **Item card** when available. Use **Price** to set a price or **More → Who likes this?** to find gift recipients.
- In **Items → Price book**, select an item and enter its price in councils per unit. **Save price** switches to personal prices and keeps the [latest 50 entries](docs/screenshots/Prices.png) per item for this character. Use **Base prices** or **My prices** to switch between the two. Unpriced items use catalog values. These are local entries, with no live market connection.
- [**Items → Crafting profit**](docs/screenshots/Profits.png) compares estimated material cost against fixed outputs. Margin is profit divided by output value. Select a row to [review prices](docs/screenshots/Costs.png). The ranking excludes extra-currency recipes, variable outputs and unknown costs. Sales fees and actual demand can affect returns.

### Crafting and equipment

Open [**Menu → Crafting**](docs/screenshots/MenuCrafting.png). Recipe search works offline. To check your supplies, export a storage JSON report from the game's VIP panel. The tracker uses the newest matching character and server snapshot. It checks for a new file every five seconds while you browse recipes or track a project. Export again after gathering or spending materials.

- [**Find a recipe**](docs/screenshots/Recipes.png) searches by name, product, skill or ingredient. Open [**Filter**](docs/screenshots/RecipeFilter.png) to choose a crafting skill, minimum and maximum levels, stars, material availability or crafting history. **Within my skill level** includes level-zero recipes and those at or below your recorded level. Press **Apply** to remember the filters for this character. Use **Clear filters** to start over.
- **Sort** orders results by name, skill, level, missing units, owned units toward one craft or estimated crafting cost. Cost uses the base value of consumed ingredients, expected wear and the cheapest matching alternatives. It excludes extra fees and player prices. Unknown costs sort last.
- **What can I make?** checks ingredients for one craft. Check any skill requirements, fees, stations and special conditions in game. **Use an ingredient** lists recipes that accept a selected item. These searches leave your usual filters alone.
- [**My collection**](docs/screenshots/Collection.png) counts recipes with positive craft counts out of all catalog recipes with counts on your latest character sheet. **First crafts** shows only explicit zeroes. If a count is absent, the app leaves the recipe out of the percentage. It cannot tell whether an unreported recipe is learned. Star skills and recipes to find them quickly. **Items → Recently viewed** stores the last 24 different items and recipes together.
- [**Open a recipe**](docs/screenshots/CraftRecipe.png) to see how many crafts your supplies cover, up to 99,999. Enter the desired output and press **Set**. The calculator rounds up to whole batches. For random results, enter a number of crafts. Hover over ingredients for item cards. Select a group to choose one item or pool alternatives. Expand **XP and cost per craft** for more detail. **More** includes cost comparisons, storage refresh and saved list removal. Open the [**Ingredient tree**](docs/screenshots/CraftTree.png) and expand **+** for ways to make each ingredient. Branches show full requirements independently.
- **Save list** keeps quantities and ingredient choices per character. **Shopping lists → Combine all** [merges shared materials](docs/screenshots/Combined.png), counting reusable tools once and reserving fixed choices before interchangeable materials. The shopping list assumes full tool durability and maximum consumption for chance-based ingredients.
- **Filter → One away** finds recipes missing one type of ingredient, even if you need several units.
- Under **Shopping lists → Make or buy** [turn on breakdown](docs/screenshots/MakeBuy.png) to [combine raw materials](docs/screenshots/Combined22.png) after using existing stock. Choose **Buy or gather** for an ingredient you want to source directly, or choose a specific recipe. **Auto** starts with the lowest-level guaranteed recipe. Loops, uncertain yields, unresolved groups and very large branches stay on the list. Your choices apply to this character’s saved lists and the floating tracker. The original recipe view still shows its direct ingredients.
- **Where to gather** [groups shortages by location](docs/screenshots/Stops.png) using NPC and quest sources. An ingredient may appear in multiple places. You only need the listed quantity once.
- **Add missing to wishlist** raises each remaining goal to cover the shortage while keeping earlier progress. Choose specific items for missing groups first. Without an export, ownership stays unknown and **Add full list** on one recipe requests all materials.
- **Track** saves the recipe and opens the [floating tracker](docs/screenshots/CraftTracker.png). Use **Track all** on the combined list to follow everything. Each row shows reserved units and required units. The bar counts the share of all required units covered by the snapshot. Drag the title to move it. Use **Crafting → Crafting tracker** for opacity, size and click-through. Closing the overlay keeps your lists.
- [**Items → Compare gear**](docs/screenshots/CompareGear.png) finds gear across storage locations by skill, ability, slot or name. Use **Damaged** to find copies below full durability. Pick two pieces and compare stats, enchantments and augments. Green highlights bigger bonuses or lower costs. Check the full tooltips for conditional effects and missing details.

### Floating windows and alerts

- [**Windows → All windows**](docs/screenshots/Windows.png) groups floating windows by activity. Search by name or choose **Enabled only**. Click **On** or **Off** to toggle a window. Click its name to change scale, opacity or click-through. Drag a heading while unlocked. The [dashboard](docs/screenshots/Dashboard.png) combines regular and Prodigy XP and shows up to three wishlist goals. Select which rows to display. Start fresh with **Session → New session**.
- The **Loot ticker** groups matching consecutive receipts and fades them after a configurable delay. Set a minimum total loot value or limit it to the wishlist. Hover over a row for the item card.
- The **Area summary** appears briefly on live zone entry. Turn off **On entry** to show it only with its shortcut.
- **Windows → Create alerts** supports Prodigy progress, wishlist pickups, collection goals, valuable stacks, low session XP per hour, expiring skill timers, five-minute XP records and daily loot records. Open an item and choose **More → Create pickup alert** to track that specific pickup. Set a sound, color and duration, preview the rule and save. Alerts skip replayed history. Pace checks begin after one minute and threshold rules trigger on a crossing.

## Tracking activity in v1.25

[**Combat Wisdom**](docs/screenshots/Wisdom.png) shows this session’s total and hourly rate. Switch between enemies and zones, or select **Session** to see all recorded awards. Choose an enemy and set a timer in minutes. A new matching award restarts it. A notification appears when a running timer expires while the tracker is open. The timer is an estimate based on the interval you chose. It cannot confirm a respawn or reward eligibility.

[**Death recap**](docs/screenshots/Recap.png) lists fatal hits on your character. Select a death to see the last 10 to 30 seconds of incoming health and armor damage. The game sometimes logs a healing ability without the amount. Those casts appear separately. Damage types come from unambiguous matches in the game catalog.

[**Craft history**](docs/screenshots/Made.png) groups recorded recipe uses, including utility recipes. Choose a recipe to see XP, estimated materials and estimated profit at current prices. A completion count of one marks a first craft. A skill award is matched only within one second. Unmatched XP stays unknown. Save a list and choose **Track** or **Track all** to count down matching recipe uses, including those logged while the tracker was closed. Hiding the window leaves tracking active. Uncheck **Count crafts toward tracked lists** to pause. Completed lists appear under **Projects**.

[**Wallet**](docs/screenshots/Wallet.png) keeps explicit council receipts, spending, theft and recoveries separate from character report balances. The net figure can be incomplete. **Balances** shows currencies reported since you started this version. Check **Vendors** for reported spending and any available remaining budget. Open your own **Shop Logs** in game with detailed logging enabled, then select **Stall sales** and **All time**. Overlapping reports are matched by sale minute, item, quantity and total. For shops labeled with a shopkeeper’s name, the log must also show you managing the shop. Sales and collected money can happen at different times. Use **Record** only for payments missing from the log.

**My quests** and **NPC favor** use your latest character report plus later logged changes. **Changes** shows events by session or across all logs. Without a report, history starts with observed events and ranks can be unknown. A known favor rank can trigger an alert when new services become available. Check any additional requirements in the game. Quest and delivery pins in **To Do** are checked automatically on completion.

[**Chat alerts**](docs/screenshots/ChatAlerts.png) start off. Add words, choose trade or group matches, pick a sound and color, then select **Start watching**. **History** searches the last 500 observed messages from Trade, Global, Party, Guild, Nearby, Help and group channels. Switch between **Matches** and **All messages**. Whispers are excluded. Stopping, switching characters or closing the app clears the in-memory history. Your watchwords and preferences are saved locally.

[**Account inventory**](docs/screenshots/Account.png) uses the latest storage JSON export from each character on the current server. Export each character separately, then select **Refresh**. Reports may include shared storage. Check the owner, location and date before moving items. **Project supplies** finds shortages on alts. Select a stack and quantity to create a transfer checklist. The app never moves items. Fixed vault estimates use the catalog. Other free space requires a reported capacity.

[**Plan a trip**](docs/screenshots/Trip.png) combines active quests, deliveries, missing shopping items and visits to favorite or pinned NPCs. Mark your available teleports under **Teleports**. The planner suggests the nearest remaining stop by zone connections. It cannot check travel restrictions. Export storage again after gathering or moving items. Use the checkboxes for the current trip and **Reset checks** for another trip.

The [Combat Wisdom](docs/screenshots/WisdomCard.png) and [Trip planner](docs/screenshots/TripCard.png) windows start hidden. Use **Window** on either page to show the panel, set opacity and scale or enable click-through.

**Settings → Diagnostics** reports how many daily files were reused. The tracker caches local game events in `%LOCALAPPDATA%\GorgonProdigy\History`. It continues reading new lines, detects changed or missing files, and rebuilds invalid caches from available logs. Keep the original daily logs. After closing the app you can remove that cache folder to force a new scan.

## Loot journal

Open **Menu → Loot → Loot journal** or use the **Loot** shortcut. To record mob loot, enable chat logs, combat logging and [VIP non-combat logging](https://wiki.projectgorgon.com/wiki/Game_updates/2026-11-16) in the game. The journal replays available daily logs, including pickups made while the app was closed. You can browse the catalog under **Wishlist → Find item** without detailed receipt logs.

- **Mobs** lists your sources. Click a mob for its [item breakdown](docs/screenshots/MobLoot.png). **Items** works in reverse. Choose any item to see the mobs you collected it from, the latest pickup, average stack yield per looted mob and dry streaks.
- Open **Filters** to combine area, date and session. The number on the button shows how many filters are active. **×** clears the search and keeps those filters. **Reset** clears the filters and keeps your search. Pick **Session → Loot** to open the [selected session’s items](docs/screenshots/LootItems.png). A manual session reset starts a fresh loot view too. The full journal and wishlist keep their history.
- Hover over an item name or icon for a [tooltip](docs/screenshots/GearTip.png). Hold **Shift** to see extra details, including the base item ID and power tiers when available. Click the row in the journal to keep the card open and use **Show details**. The [v494 game data](https://cdn.projectgorgon.com/v494/data/index.html) supplies icons, descriptions, combat refresh, attributes, stack limits and base prices. Different versions of the same base item share a goal.
- Open [**Loot → Items → Saved gear**](docs/screenshots/SavedGear.png) to inspect equipment from your character’s latest JSON storage report. Export an item report from the game’s VIP panel and choose **Refresh** after changing equipment. Each copy has its own dated tooltip. Search by name, slot or rarity. The app reads the export from the Reports folder beside ChatLogs and keeps it separate from your pickup history.
- Saved gear shows available durability, craft points, maker, attunement, value and enchantments. For augmented equipment the last exported power is treated as the augment. The app derives requirements from the catalog and skill prerequisites of the exported enchantments. Older powers without a catalog entry show the name and tier. Individual crafting bonuses, current dyes and changes since export may be missing. Ordinary receipt tooltips show [base stats](docs/screenshots/BaseGearTip.png) because a pickup cannot uniquely identify a saved copy.
- On the [target card](docs/screenshots/TargetLoot.png), the three most frequently collected items appear for the current area when available. Hold **Alt** with the tracker unlocked on the dashboard or journal to hover over an item or click **View loot history**. Release Alt for normal click-through. Turn this section off under the crosshair.
- In [**Compare**](docs/screenshots/LootRates.png), choose mobs or areas. Rank them by value per hour, value per kill, XP per hour or total value. Estimates use catalog values by default and exclude unknown prices and no-resell receipts. Actual vendor offers can vary. Time includes travel between your kills in the same area and session. The first kill and gaps over five minutes use the observed fight duration. A dash means there was no measurable time. XP includes regular and Prodigy awards matched to your own kills.
- **Wishlist → Find item → Set goal** starts counting future verified pickups. Edit a goal to enable notifications, change its quantity, start over or remove it. **Show overlay** opens a [movable progress display](docs/screenshots/GoalOverlay.png). Drag its title to reposition it. Adjust its opacity under **Windows → All windows → Loot goals**.

Matching requires both a mob name and entity ID from a kill in the same area visit within ten minutes. Another player’s finishing blow counts when you collect from that corpse. **Other sources** keeps named receipts without a confirmed kill separate. Anonymous inventory additions are ignored.

Collection frequency counts looted mobs with the item divided by all mobs of that type you looted. The game omits items you leave behind, so the percentages describe your own pickups. Dry streaks count consecutive recorded kills without a pickup, including unlooted mobs. Kills since pickup count later kills of known sources. A first pickup establishes the first known source.

The sample label beside a pickup frequency uses the number of looted mobs. Fewer than 20 is a small sample, 20–99 is moderate and 100 or more is large. Area comparisons use recorded kills. After two or more kills that yielded the same item, the tracker can show the mean gap between such kills. **Above average** flags a longer dry streak. It does not predict what will drop next.

The local archive under `%LOCALAPPDATA%\GorgonProdigy\Loot` stores parsed kills and named pickups separately for each log folder, character and server. Closing the tracker saves pending records. Switching back to an older app can discard wishlist settings on its next save.

Some portions copyright 2026 Elder Game, LLC.

## Choosing an XP tab

**Prodigy XP** shows token progress, level and Prodigy rank, XP per hour and the next token estimate. Percentage alerts stay on this tab.

[**Skill XP**](docs/screenshots/SkillXP.png) shows ordinary XP earned in combat, gathering, crafting and other skills. Use **Recent** for the latest gains, **Pinned** for your stars and **All** to include skills with a known next-level balance even before they earn XP in your logs. A skill appears on only one tracker tab at a time. Earlier regular gains stay in session history when it moves to Prodigy XP.

A matching character sheet can move a supported skill to [**Prodigy XP → All**](docs/screenshots/Unlocked.png) before its first Prodigy award. The sheet must show a base level of at least 100 after subtracting bonus levels and explicitly report no next regular level. An actual Prodigy award, a recorded Prodigy rank or a manual sync also moves the skill. Stars carry over. If the balance is missing, select **Sync XP** and enter the number shown in game. Until you sync or earn XP, look in **All** or **Pinned**.

- A gold bar shows progress toward the next level from the character sheet plus later logged gains. Hover for exact values. After a level-up, the next report can supply the new target.
- A green bar shows the skill’s share of regular XP this login when the balance is unavailable. The number labeled **logged** covers the available daily files for this character and server.
- A session can start partway through a login. Check **Session → Skill XP** for totals since the last reset, or **Session → All XP** to combine both categories.

## Sorting and filtering skills

Use [**Sort**](docs/screenshots/Sort.png) and [**Filter**](docs/screenshots/SkillSort.png) beside the online indicator. On a narrow Prodigy tab, look for the up/down arrows and the funnel. Gold buttons show which options are active. Hover to see the current choices.

- In **Sort**, choose **Name**, **Latest gain**, **XP per hour**, **XP gained**, **Progress** or **Skill level**. Prodigy XP also offers **Prodigy level** and **Token ETA**. Select the same option again to reverse it. Unknown levels, progress and estimates stay at the bottom.
- **XP gained** uses the current login. **Progress** uses the percentage toward the next token or level. On [Skill XP](docs/screenshots/SkillSort.png), green bars show login share and have no known next-level percentage.
- Open **Filter** or press **Ctrl + F** with the tracker focused to search by part of a skill name. Choose **All** first to search every skill on that XP tab.
- Combine **This login** for skills that earned XP since login, **Active** for skills with a positive XP/hour rate, and **Has goal** or **Level bar** for skills with a token goal or a known next-level balance. The separate threshold alert column stays visible beside Pinned.
- Click outside or press **Esc** to close the menu and keep your choices. **Filter → Clear filters** clears the search and switches. **Sort → Default order** restores the original order. Each XP tab remembers its own sort and switches. Searches clear when you change characters or close the app.

## Skill categories

Open [**Filter → Categories**](docs/screenshots/Categories.png) on either XP tab or in [**Session → Skills**](docs/screenshots/SessionCategories.png). Select one or more groups, then choose **Done**. For example, choose Gathering and Crafting to follow both halves of a supply run.

- The menu lists categories found in the current view, plus any you already selected. Choose **All** on the dashboard to include skills outside Recent or Pinned. Counts beside the categories are taken before filters. The bottom count shows the result after all filters.
- A skill can belong to more than one group. Selecting Combat and Weapons counts Archery once. Search and the other switches narrow the combined selection.
- Use **‹ Filters** or **Esc** to return to the other filters. **All categories** removes only the category selection. **Clear filters** also clears the search and switches.
- Each XP tab saves its own categories. Session filters last until you reopen the session panel or switch characters. XP totals, charts and shared XP breakdowns include matching skills only. The loot line covers the whole session. Saved XP and session history stay intact.

The tracker groups skills from the v494 catalog by activity. Combat includes all Prodigy skills. Weapons, Magic, Animal forms and Support offer narrower combat groups. The other groups are Crafting, Gathering, Knowledge, Exploration, Social & arts, and Other. New or unrecognized skills appear under Other.

## Tracking without VIP

1. In Project Gorgon, enable **Chat Log** under **GUI** and keep English XP status messages enabled. [The April update moved chat logging to GUI](https://wiki.projectgorgon.com/wiki/Game_updates/2026-04-14). Log in again so the daily file identifies your character and server.
2. Open **Settings → Logs** in the tracker. Check the character and the counts for regular and Prodigy XP. Earn some XP and look for the matching count to increase. Regular skills appear automatically.
3. Choose [**All → + Add skill**](docs/screenshots/AddSkill.png), search for an unlocked skill and [enter the current bar](docs/screenshots/BasicEdit.png). Both levels are optional. Choose **Sync and pin**. For a skill already listed, select its row and choose **Sync XP**.
4. Keep your daily logs. The tracker can catch up on recorded XP and tokens while closed. If the message count stays at zero after a gain, check the log folder and XP messages. You can correct balances by hand. Gains missing from the log cannot be included in rates, history or session totals.

No membership selection is required. [Detailed XP records and character reports](https://wiki.projectgorgon.com/wiki/Game_updates/2026-11-16) can supply extra information when available. Enemy totals and new XP-per-kill samples need matching hits. Buff timers need supported casts. The tracker never assigns a plain XP message to an enemy just because its name is visible.

## Theme and hotkeys

The **Gorgon** theme uses dark brown panels, bronze borders and gold progress bars. For the original blue panels and multicolor bars, choose **Settings → Display → Classic**. Both themes cover the tracker, Combat XP timer and Target XP display. **Cancel** undoes the preview. **Save settings** keeps your choice.

The shortcuts work while the game has focus. They also work in other apps while the tracker is running.

| Default shortcut | Action |
| --- | --- |
| **Ctrl + Alt + G** | Hide all tracker windows or restore the previous layout. XP tracking continues. |
| **Ctrl + Alt + X** | Hide or restore just the main tracker. Keep the enabled floating windows available. |
| **Ctrl + Alt + C** | Toggle the Combat XP timer. |
| **Ctrl + Alt + T** | Toggle Target XP. Mark a name area in the crosshair menu for estimates before attacking. |
| **Ctrl + Alt + S** | Open Session or return to the skill bars. |
| **Ctrl + Alt + F** | Open Farm or return to the tracker. |
| **Ctrl + Alt + D** | Toggle the farming dashboard. |
| **Ctrl + Alt + J** | Cycle window layouts from the tracker or the layouts page. |
| **Ctrl + Alt + B** | Toggle the loot ticker. |
| **Ctrl + Alt + A** | Show or dismiss the current area summary. |
| **Ctrl + Alt + I** | Open item search or return to the tracker. |
| **Ctrl + Alt + R** | Open the recipe browser or return to the tracker. |
| **Ctrl + Alt + V** | Open inventory or return to the tracker. |
| **Ctrl + Alt + W** | Toggle the wishlist window. At least one goal is required. |
| **Ctrl + Alt + L** | Apply the next pin loadout from the tracker. |
| **Ctrl + Alt + Shift + L** | Apply the previous loadout. |
| **Ctrl + Alt + M** | Switch between compact and detailed skill bars. |
| **Ctrl + Alt + P** | Lock the tracker and combat timer for click-through, or unlock them. |

For a small overlay during combat, press **Ctrl + Alt + M**, then **Ctrl + Alt + P**. To clear the screen for a screenshot, press **Ctrl + Alt + G** twice, once before and once after. You can also restore the hidden tracker from the taskbar.

In **Settings → Display → Hotkeys**, click the shortcut you want to change. Press Ctrl or Alt with a letter or number, optionally with Shift. You can also use F1 through F11. **Backspace** or **Delete** disables a shortcut. **Esc** cancels key entry. Choose **Save settings** to apply changes or **Restore defaults** to return to the bindings above.

If another app has already registered a shortcut, the tracker flags it as unavailable. Change or disable that shortcut. Click-through requires an available unlock key. Close settings or skill editors to use the session, compact and floating window controls. The tracker starts unlocked and visible each time.

## Window layouts

Open [**Menu → Windows → Window layouts**](docs/screenshots/Layouts.png). **Original** captures your setup the first time you open layouts or use **Ctrl + Alt + J**. Click **Apply** on a layout, then choose **Tracker**. Each layout includes the main XP tracker.

| Layout | Floating windows |
| --- | --- |
| Combat | Target XP, Combat timer and Loot ticker |
| Crafting | Crafting tracker, [Inventory summary](docs/screenshots/StockCard.png) and [Crafting XP](docs/screenshots/PlannerCard.png) |
| Exploring | Zone assistant on entry, To Do, Vendor timers and Loot goals |

Choose a saved shopping list to track ingredients. The inventory card prioritizes project materials and shows reported quantities. Hover for locations. The XP card follows the skill and target in **Crafting → XP planner**. A manual starting level stays fixed at zero progress until you choose **Use character level** or switch skills. Recipe counts are estimates. A check mark means the materials for one craft are available.

**All windows** lets you set visibility, opacity, scale and click-through for individual windows. Drag a title near another window or a screen edge to align it. Hold **Shift** when releasing to skip snapping or choose **Snap off**. Position Target XP using the crosshair. Global click-through stays independent of layouts.

Choose **Save current here** to update a layout with the current windows and tracker settings. To keep both arrangements, enter a new name and choose **Save as**. **Reset positions** brings the windows back on screen and leaves saved layouts intact. Apply a layout again to restore its saved positions. The shortcut can be reassigned in **Settings → Keyboard shortcuts**.

## Farming

Press **Ctrl + Alt + F** to open the farming tabs. The menu also takes you straight to **Token goals** or **XP per hour** under **My XP**, **Best places for XP** under **Loot**, or **Pinned skill sets** under **Combat**.

- [**Goals**](docs/screenshots/Goals.png) counts new tokens for each selected skill across sessions. Choose a goal to change its target, start counting again or remove it. The estimate uses your current rate and progress toward the next token. The overall estimate assumes you keep training those skills together.
- [**Pace**](docs/screenshots/Pace.png) shows the latest 5, 15, 30 or 60 minutes of the current session. Each line shows the XP earned in the trailing minute at an hourly rate. The headline averages the selected window or the elapsed session if shorter. Select a skill to isolate it, then select it again to restore the others. Compare an earlier session’s final minutes using the dashed line. The personal best uses a full five-minute window across the available logs.
- [**Areas**](docs/screenshots/Areas.png) ranks areas by XP/hour or tokens/hour. Filter by skill to plan your next route. Rates include breaks and repeat visits. Visits need a logged area entry and a reliable end, or a current login. Short visits can give unusually high rates.
- **Loadouts** saves named sets of pins per character and server. Start with your current pins or pick skills from either XP tab. Applying a set replaces the stars and keeps your XP, balances and goals.

Under **Settings → Session → Floating alerts & combat reminders**, preview a corner notification. Choose its position, duration, opacity and sound. Skill goal notifications start enabled. You can also enable token and personal best notifications. Best alerts follow the active XP tab and appear at most once per minute.

Combat reminders can sound at 10 and 5 seconds, pulse the border during the last 5 seconds and highlight expired skills for 8 seconds. Choose specific skills or leave the list empty for all timers. XP-only rows have no countdown.

## Session totals

Choose **Menu → My XP → Session totals** or press **Ctrl + Alt + S**. Each game login starts a session. Changing zones, crossing midnight or restarting the tracker keeps it together. Choose **Prodigy XP**, **Skill XP** or **All XP** to filter the breakdown, comparisons, enemies and daily history. Pins do not limit these totals.

Choose **Share** on the Skills page to preview a [session image](docs/screenshots/SessionCard.png). Use **Copy image** to paste it into Discord or **Save PNG** to create a file. The preview captures the selected run and XP view at that moment, plus session-wide mob loot when available. It omits character, server and custom session names. Nothing is posted automatically.

To start another run without logging out, select **New session** next to **Live**. The tracker keeps the previous results in history and resets the timer, XP, token totals and chart. If the session is still empty, the button restarts its timer without adding a blank entry. Click **Latest** first if you’re viewing an older session.

Your skill balances, pins, combat timers and dashboard rates stay unchanged. The **Login** rate on the dashboard still covers your entire game login.

- The ring shows each skill’s share of XP in the selected view. Hover over a slice or skill row to highlight its match. Click a slice to scroll to that skill.
- The list shows XP earned, average XP per hour, tokens earned and percentage of the total. Open **Sort** and choose **XP earned**, **Tokens** or **Name**. Choose the selected sort again to reverse it.
- Open [**Filter**](docs/screenshots/SessionFilter.png) to search by name or show only pinned skills or skills that earned tokens. The chart, totals, percentages and shared image reflect matching skills. The rate uses the selected run’s duration. Saved history, comparisons and enemy totals stay intact. **Clear filters** restores the complete breakdown.
- Use the arrows beside the date to review up to 20 recent sessions for this character and server. **Latest** jumps back. The back arrow returns to your previous skill view.

Use the **pencil** beside the date to name any run, such as a dungeon or a skill combination. Choose **Save** or press Enter. Save a blank name to clear it. Esc discards an unfinished name.

Session rates include breaks by default. They stop at logout or when you start another session. If a new login appears without a recorded logout, the earlier session retains its XP and tokens but shows dashes for duration and rates. Keep your ChatLogs and tracker settings to restore session history after restarting. Only logged awards contribute to totals. Corrections, character reports and token spending have no effect.

### Compare two runs

Open **Session → Compare**. The top arrows select the run in green. The second pair chooses an earlier run in blue. The tracker starts with the previous run that earned XP when available. The two columns show XP per hour, total XP, tokens and duration. The percentage shows how much faster or slower the selected run was in XP per hour. Each skill gets the same comparison. **New** means only the selected run earned XP in that skill. A dash means the rate comparison is unavailable.

### Find productive enemies

Open **Session → Enemies**. Choose **XP / kill**, **XP / min** or **Kills** to sort. Enemies are grouped by name and area. The percentage at the top shows the share of all session XP matched to direct finishing blows. Hover over a row to see the exact XP and timed sample.

The tracker matches nearby combat skill awards to your finishing blow in the same log second. Other players’ finishing blows and ambiguous matches can leave XP unassigned. All logged XP still counts on the Skills tab. Target XP and screen reading can stay off.

XP per kill includes one-hit kills. XP per minute estimates combat pace using only matched fights with a distinct earlier hit. It divides those awards by the combined time from first hit to final blow for each enemy. A gap over 60 seconds between hits starts a fresh measurement. Travel, looting and time between fights are excluded. Overlapping fights can share time. Use **Compare** for the actual pace of the whole run.

### Daily goals and history

Open **Session → History** to switch between **7 days** and **28 days**. Choose the XP or token total to change the graph. Select any bar to see both numbers for that day. Dates follow your local game logs. A zero means the tracker found no gains for that day. Daily totals span sessions and use all available daily files, even when the runs have dropped out of the 20-session list.

Choose **Set goal** or **Edit goal** to set a daily token target. The same target applies to each character. Progress is separate by character and server and starts fresh at local midnight. Enter **0** to turn off the goal.

### Pauses and token alerts

Under **Settings → Session**, choose which options to enable. They start off.

- **Pause after 5 minutes of inactivity** freezes session time five minutes after your last logged enemy hit or XP gain in the selected view. The next hit or gain resumes it. This also recalculates past runs and comparisons. XP keeps counting, and the dashboard and combat clocks keep their usual behavior.
- **Show a banner** displays a new token on the tracker for six seconds. **Play the Windows notification sound** works independently. The tracker skips startup history and awards over 30 seconds old. Tokens in the same update share an alert.

## Getting updates

Starting with v1.9, the tracker checks [GitHub Releases](https://github.com/FirstImpulse/GorgonProdigy/releases/latest) once when you open it. If a newer stable version is available, a bar appears above the skill tabs.

1. Choose **Download & restart** to install the update. The tracker verifies the downloaded file against GitHub’s checksum and checks the app name and version.
2. The tracker saves your preferences and reopens in the same folder. Upgrading from v1.12 keeps the old filename. Updates installed by v1.12.1 or later rename the EXE to match the new version, such as **GorgonProdigy-v1.14.exe**. This also replaces custom filenames. Check **Settings → Updates** for the installed version and filename. Hover over the filename for the full path.
3. To wait, choose **Later**. You can still update or read the release notes from **Settings**.

If another file already uses that name, it stays untouched and the tracker adds a number, for example **GorgonProdigy-v1.12.1 (2).exe**. If Windows blocks the rename, the updated tracker still opens with its previous filename and shows a notice in **Settings → Updates**. Shortcuts pointing to an old filename may need to be updated or pinned again. Simply launching a file manually leaves its name alone.

If the new copy fails to initialize, the tracker tries to restore the previous EXE and stays open. Use **Retry update** after fixing a connection or file access problem. If automatic installation is unavailable, use **View release** or **Release notes** to download the new file manually, close the old tracker and run the new EXE.

**Settings → Updates → Check now** works even when startup checks are off. To disable automatic checks, clear **Check GitHub at startup** and choose **Save settings**. If you’re offline or GitHub is unavailable, tracking continues normally.

The check requests public release information from GitHub and identifies the app by name and version. Game logs, screenshots, character details and settings stay on your PC. The tracker only installs an update when you choose to do so.

## Settings

The title shows the character detected in the game logs, followed by **- Prodigy XP**. Narrow windows show the name above **Prodigy XP**. Hover over the title to see the full name.

Use the gear to open **Display**, **Tracking**, **Session**, **Logs** or **Updates**. You can change tabs before choosing **Save settings** or **Cancel**. The separate Target XP and Buffs & effects setup screens apply changes immediately.

### Window opacity

Open **Settings → Display → Window opacity** to adjust **Main tracker**, **Target XP** and **Combat timer** independently. Both floating windows start at 100% and can go as low as 10%. The main tracker keeps its 50% minimum.

The sliders preview changes as you move them. When Target XP is enabled and the game window is available, adjusting **Target XP** shows a five-second preview. Choose **Save settings** to keep your changes or **Cancel** to restore your saved values.

## Combat XP window

The small **Combat XP** window opens automatically. Timer bars change from green through amber to red as the 60-second window closes. The remaining seconds are always printed beside the bar. Drag its title to move it. The tracker remembers its position separately from the main window. **×** hides just this window. To bring it back, choose **Settings → Display → Show floating Combat XP window → Save settings**. **Ctrl + Alt + P** locks or unlocks both windows together. If you want only the timers on screen, minimize the main tracker.

- [**XP only**](docs/screenshots/RecentXP.png) shows recent gains when the tracker has no combat records for this login. It makes no prediction about eligibility for the next kill.
- Each skill gets **60 seconds** from its last recognized ability use. Another ability from that skill resets its countdown. The bar and seconds turn red for the last 10 seconds. The skill disappears at zero. No pin, XP threshold or sync is required.
- **XP · 60s** shows the regular and Prodigy XP logged for that skill over the last minute, from any source. A dash means no XP has been recorded in that interval. Hover over a row for the last ability, time and exact amount. XP awards alone never start or extend a timer.
- The timers estimate combat XP eligibility from your own English combat messages and recent ability records in the game's local `Player.log` next to `ChatLogs`. These records help catch support abilities and casts with no damage. A client-accepted attempt may still be canceled. Missing records, delayed hits and ambiguous ability names can affect timing. If `Player.log` is unavailable, recognized actions in the daily combat log still work.
- Reopening the tracker restores unexpired timers from recent log entries. Logging out or switching characters clears them. Buff scanning and target reading can stay off.

## Skill levels

**Priest 110 [47]** means skill level 110 including bonus levels and Prodigy level 47. Only the Prodigy level is in brackets. The label appears beside the skill in all tracker tabs, compact view, the Combat XP window and both sections of the floating target display.

The tracker reads level-up messages, regular levels from character reports and levels from detailed XP records for that character and server. A reported Prodigy level of zero displays as **[0]**. A dash means the corresponding level is unknown.

For a missing level, select the skill, enter the regular or Prodigy level and choose **Save levels**. This leaves the XP balance and target unchanged. The tracker applies later token awards to the starting Prodigy level and uses reported levels when available. Clear a manual field and save to remove its value.

## Track buffs from combat messages

Open **Settings → Tracking → Buffs & effects** and enable **Show combat log timers**. Leave the icon area empty, or uncheck **Use saved icon area**. The green **Combat log only** message means the tracker is not reading your buff icons. The target-name reader has independent settings.

A timer starts when a supported cast in the English combat log names your character as its recipient. The tracker applies the base duration for that ability and refreshes it on a recast. It can reconstruct recent casts when you open the app. It cannot verify that a buff is still active or list everything on your character.

- **Cast ≈ 13s** means an estimated 13 seconds remain. Duration modifiers, deaths, dispels and early consumption can change the time. Click **×** to dismiss an outdated timer. This hides it until another cast or a log reload. Unlock click-through with **Ctrl + Alt + P** first.
- **Tethered Soul** shows the maximum time left. Its protection can end as soon as a linked ally dies. **Healing Mist** tracks the longer health effect on non-golem casts. The tracker skips the instant golem heal with the same name.
- Other supported effects are Moment of Resolve, Haste Concoction, Adrenaline Wave, Armor Wave, Health Wave, Power Wave, Lend Grace, Unfettered, Toxic Flesh, Gallop, Canter, Coaxed, and the Extra Skin, Extra Heart and Extra Toes mutations. Mutations replace each other. Effects without a supported log message have no timer.
- The tracker shows up to four rows at a time. Scroll to see more.

### Optional icon matching

**Mark buff icons** enables experimental icon detection in addition to timers. Drag around your visible effect icons, leaving room for new icons. Keep other windows and action bars outside the box. Uncheck **Use saved icon area** to stop scanning without forgetting the box. **Clear icon area** removes the saved coordinates.

The [v494 catalog](https://cdn.projectgorgon.com/v494/data/index.html) contains 850 effect icons. More than half correspond to multiple names. **Choose effect** lets you label an ambiguous icon until it disappears. A matching cast can also supply a name. The tracker waits for three strong matches and drops an icon after three missed scans. A missed or mislabeled icon cannot cancel a combat timer.

The tracker checks the marked rectangle locally while the game is in front. It keeps thumbnails in memory and saves only settings and coordinates. **Icons paused** marks previous matches while the game is in the background. The tracker clears them after 20 seconds. Even a strong match can be wrong, and effects can be missed or include debuffs. Use the game's own effects pane to confirm your active buffs.

## Follow a selected enemy

1. Select an enemy in the game. Keep the game visible and open the **crosshair** in the tracker's title bar. If the tracker is locked, unlock it first with **Ctrl + Alt + P**.
2. Select **Mark enemy name** and drag a box around the name on the fixed target health panel. Use the name in the HUD, away from the moving name over the creature. Include room for longer names and keep health numbers, buff icons and other labels outside the box. **Esc** cancels.
3. Marking the box enables the display and saves its location. Choose **Done** and return focus to the game. Select a familiar enemy to see the estimate. Choose **Move display** and click where its upper-left corner should go if the default position covers your HUD. The panel lets clicks pass through to the game.
4. To stop, open the crosshair and uncheck **Show floating target XP**. **Clear name area** forgets the box. With the display enabled and no area marked, the panel can still use recent ability targets and direct hits. **Show preview** uses a recent enemy to test placement.

**Before the kill**, the tracker shows the median of up to eight matched awards per skill for that enemy and character. Active skills appear first in green. Switching skills for several kills preserves each skill’s recent awards. Regular and Prodigy awards are kept separate when a skill unlocks Prodigy. It prefers kills in the current area and falls back to all areas if needed. Each skill uses the kills where it earned XP. These are historical examples. Different active skills, groups and buffs can change your actual rewards. An unfamiliar enemy needs a matching direct kill before an estimate is available.

**Kills left** divides the remaining Prodigy XP for each skill by that enemy’s median XP for that skill and rounds up. With 1,001 XP remaining at 500 XP per kill, the tracker shows 3. The estimate assumes each future kill earns that skill a similar reward. **≤** marks an upper bound at that rate when only a minimum balance is known. **—** means regular XP, a missing balance or a conflict that needs a sync. A new token starts the calculation again with any XP carried over. Skills with no known reward from that enemy have no prediction.

**After the kill**, green values show the XP amounts logged per skill for seven seconds. The previous kill can appear under a newly selected enemy. Regular combat XP is labeled separately and never goes into your Prodigy bars. The award lines omit the enemy ID, so attribution uses nearby XP messages from the same second as your direct fatal hit. A missing or ambiguous match can show **Unmatched**. Party kills, pets and indirect damage may lack a named finishing hit and produce no award card. Their logged Prodigy gains still count toward the tracker.

**Keep panel visible between targets** is on by default. It replaces an empty panel with a short waiting message. Turn it off in the crosshair menu to hide the panel between fights. The reader can confirm a name immediately when two readings agree. It also combines readings across short gaps. It holds the last confirmed name for up to three seconds. The panel hides when you switch away from the game or minimize the tracker.

**Ability target** and **Last hit** are fallbacks when the name is unclear. They identify the enemy named by a recent ability attempt or a direct attack for up to eight seconds. An attempt can appear before damage, including during cooldown or out of range. These labels can refer to an earlier target if you have just switched. The ability fallback checks new UseAbility lines in the game's local Player.log next to ChatLogs, only while the display is active and the game is in front. It requires an exact enemy name from the character’s combat history. The tracker works without this file.

**If the panel stays idle**, open the crosshair and check the last reading. Choose **Restart reader** to retry without changing your saved box. If the game moved the target panel, choose **Mark name again** and include the entire name. A covered name area requires moving the overlapping window.

**If the name is missing or incorrect**, make sure the game is in front, the tracker is not minimized and the name area is unobstructed. Mark it again after moving the HUD or changing scale. The name reader uses Windows OCR locally on the selected rectangle. It can misread stylized text. Check that English OCR is installed in Windows language settings. The tracker saves your rectangle coordinates and does not save or upload screenshots. The floating display is off until you enable it.

## Automatically show skills near a token

**Auto-show starts at 90%.** Open **Settings → Tracking → Auto-show skills at** to enter a value from 0.1 to 99.9 percent, then select **Save settings**. Uncheck the option to return to the previous views. The percentage applies to all skills and characters.

- **Pinned** gets a separate column for every skill that meets the threshold. It appears automatically to the right and scrolls independently. Qualifying skills leave the main Pinned list, including starred ones. When the bar drops below the cutoff, starred skills return to Pinned. Your stars stay intact.
- **A red dot** beside a percentage means a new alert. Click the dot to acknowledge that skill. **Acknowledge all** in the column clears all current dots. The skill stays in the column with a gold diamond as long as it qualifies. Unlock click-through with **Ctrl + Alt + P** to use the buttons.
- **The 90%+ tab** shows the matching skills on their own. Its red dot stays on until all alerts have been acknowledged. If a skill already rolled over, look for its name under **Earlier alerts** in this tab. **Acknowledge all** here clears both current and earlier notices. Opening the tab alone leaves dots intact.
- Acknowledgments are saved per character and skill. Ordinary gains above the cutoff do not bring a dot back. A new crossing starts a new alert. Recent and All still show matches at the top.
- Each skill uses its own XP target. At 90%, the standard bar qualifies at 225,000,000 XP and Endurance at 225,000 XP. The comparison uses the underlying XP value. The displayed percentage rounds down to one decimal place. Skills marked **≈** use their estimated balance and **≥** skills use the minimum logged amount. Sync the skill to make the threshold exact.

## XP per hour and time to the next token

Each bar shows the skill’s Prodigy XP per hour and its estimated time to the next token. Both numbers stay visible in compact mode. In a narrow window, **ETA** means time until the next token. Hover over the row or click the skill for the full hourly rate.

Open **Settings → Tracking → XP per hour and token ETA** to choose **5 min**, **15 min** (default), **60 min**, or **Login**. Save settings to apply your selection to all skills. A shorter window responds faster to changes in your group or hunting spot. Login averages all time since the current login, including breaks by default.

Turn on [**Exclude idle time per skill**](docs/screenshots/Tracking.png) to count up to 60 seconds before the first gain, between gains and after the last gain within the selected period. This changes XP/hour on both tabs and time estimates for tokens. It leaves XP totals and session timing alone.

Hover over a Prodigy bar or open the skill to check the estimate. The tracker counts distinct seconds in which that skill earned XP. **Early estimate** means fewer than four such seconds or less than a minute between the first and last. **Established pace** needs at least 12 earning seconds spanning three minutes. Other active estimates show **Limited history**. **No recent gains** means the last gain was over a minute ago.

The tracker counts the Prodigy XP awarded to that skill in the selected time window. If you logged in more recently, it uses elapsed time since login. It can reconstruct the rate from the game log even when the tracker was closed. A manual XP sync or a new character sheet affects the remaining balance without counting as earned XP.

The estimate divides remaining XP by the current rate. It changes as your pace changes. A token award starts the next estimate with any XP that carried over. **≤** indicates the longest projected time at that pace when the starting balance is only a minimum. **—** indicates no recent gains or that you are logged out. Early estimates can fluctuate until you have several minutes of awards.

## Set up your bars

1. **Recent** starts with the four skills that earned Prodigy XP most recently. Auto-show matches appear first, followed by the other recent skills in alphabetical order.
2. Open **All** and click the star beside each skill you want. Switch to **Pinned** for starred skills and any auto-show matches. Pins and synced XP are saved separately for each character and server.
3. If a skill has no recorded gains yet, open **All → + Add skill**. Choose a skill with Prodigy unlocked, enter its current XP and select **Sync and pin**. Capped skills from a matching sheet appear first.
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
| Menu | Search all features or change the shortcuts below the skill bars |
| Gear | Configure the display, tracking, session timer, daily goal, token alerts, log folder and updates |
| Scroll wheel | Browse skills beyond the visible rows |
| Main window × | Choose **Close tracker** to exit, or **Cancel** to keep tracking. The × on the Combat XP timer only hides that timer. |
| Escape or back arrow | Leave settings or skill details without applying edits. When the exit prompt is open, Escape dismisses just the prompt. |

These are the default bindings. **Settings → Display → Hotkeys** shows your current assignments. Minimize sends the window to the taskbar. Closing exits.

## Files and troubleshooting

Open [**Menu → Settings → Diagnostics**](docs/screenshots/Diagnostics.png) to check the daily log, XP and combat messages, optional Player.log, character sheet, storage report and loot history. Choose **Refresh** after exporting new reports. **Open local data folder** shows the saved files on this PC.

Before the first overwrite each day, the tracker backs up existing settings and each changed loot archive. It keeps the last seven change days per file. Settings copies live in `%LOCALAPPDATA%\GorgonProdigy\Backups`. Loot copies live in `%LOCALAPPDATA%\GorgonProdigy\Loot\Backups`. Keep the game logs for XP replay. These backups contain saved data only.

To restore, close the tracker and keep a separate copy of the current file. Copy the desired backup into its parent data folder, removing the date and `.bak` suffix from the filename. For example, restore a settings backup as `settings.xml`. Reopen the tracker.

The app reads the game’s English daily Chat-YY-MM-DD.log files under `%USERPROFILE%\AppData\LocalLow\Elder Game\Project Gorgon\ChatLogs`. It reads the matching Character sheet in the adjacent Reports folder. Settings and manual balances are saved under `%LOCALAPPDATA%\GorgonProdigy\settings.xml`. The app works locally and never modifies game files or sends chat anywhere.

If the tracker is empty, enable chat logging and XP status messages, check the folder under **Settings → Logs** and log in again. For sheet updates, enable automatic character reports on area changes in the game's VIP settings. The app reads complete lines after the game writes them to disk. The green dot indicates that a login was found without a later logout. It can remain green after a game crash.

Keep your daily logs for automatic catch-up after restarting. If you delete or replace logs, play on another computer, or miss awards while logging is disabled, check each bar in the game and sync again. If a token conflicts with a synced balance, the tracker returns to an estimate for that skill.

Some portions copyright 2026 Elder Game, LLC. This unofficial tracker is independent of the game client.
