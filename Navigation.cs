using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        // The menu, feature search and tracker shortcuts share the same destinations.
        sealed class Destination {
            internal readonly string Id,Label,Icon,Description,ShortName,Keywords;
            internal readonly Action Open;
            internal readonly int Key;
            internal Destination(string id,string label,string icon,string description,string shortName,string keywords,Action action,int key=-1){
                Id=id;Label=label;Icon=icon;Description=description;ShortName=shortName;
                Keywords=keywords;Open=action;Key=key;
            }
        }
        sealed class MenuGroup {
            internal readonly string Title,Hint,Icon;
            internal readonly Brush Color;
            internal readonly Destination[] Links;
            internal Destination[] Related=new Destination[0];
            internal IEnumerable<Destination> All {get{return Links.Concat(Related);}}
            internal MenuGroup(string title,string hint,Brush color,string icon,params Destination[] links){
                Title=title;Hint=hint;Color=color;Icon=icon;Links=links;
            }
        }
        MenuGroup[] groups;
        Dictionary<string,Destination> destinations;
        readonly List<Destination> foundLinks=new List<Destination>();
        List<string> changingShortcuts;
        ToolPage parentTool;
        MenuGroup section;
        bool InMenu {get{return page==10 && tool!=null && tool.Draw==ToolsHome;}}
        const int shortcutLimit=3;
        void SetupNavigation(){
            groups=new[]{
                new MenuGroup("My XP","Sessions & goals",Ink("F4C263"),
                    "M2,17 H18 M3,14 V10 H5 V14 Z M9,14 V3 H11 V14 Z M15,14 V7 H17 V14 Z",
                    new Destination("session","Session totals","M2,18 H18 M3,14 V10 H5 V14 Z M9,14 V3 H11 V14 Z M15,14 V7 H17 V14 Z",
                        "See how much XP each skill earned.","Session","new session reset share chart levels start over",OpenSession,5),
                    new Destination("goals","Token goals","M4,18 V3 Q7,1 11,3 T17,3 V12 Q14,14 11,12 T4,12",
                        "Pick how many tokens you want.","Token goals","prodigy target",()=>FarmSection(0)),
                    new Destination("pace","XP per hour","M1,11 H5 L8,3 12,17 15,9 H19",
                        "See how fast you’re gaining XP.","XP rate","pace graph xp/h hourly",()=>FarmSection(1)),
                    new Destination("compare","Compare sessions","M2,6 H17 M13,2 L17,6 13,10 M18,14 H3 M7,10 L3,14 7,18",
                        "See which run earned more XP.","Compare","compare runs",()=>RunSection("Compare")),
                    new Destination("history","Daily history","M2,6 V11 H6 M2.5,10 A8,8 0 1 1 6,17 M10,6 V10 L13,12",
                        "Check your XP and tokens by day.","History","records",()=>RunSection("History")),
                    new Destination("wisdom","Combat Wisdom","M2,5 L6,16 14,16 18,5 13,9 10,2 7,9 Z",
                        "Track earnings and boss timers.","Wisdom","wisdom per hour bosses cooldown",WisdomPage),
                    new Destination("trends","Progress charts","M2,2 V18 H18 M5,13 L9,8 12,11 18,4 M13,4 H18 V9",
                        "See XP, loot and kills over time.","Charts","trends routes week month graphs",Trends)),
                new MenuGroup("Items","Storage & prices",Ink("76D4BD"),
                    "M2,6 L10,2 18,6 18,14 10,18 2,14 Z M2,6 L10,10 18,6 M10,10 V18 M6,4 L14,8",
                    new Destination("items","Find an item","M13,13 L18,18 M15,8.5 A6.5,6.5 0 1 1 2,8.5 A6.5,6.5 0 0 1 15,8.5",
                        "See where to get it and what it does.","Find item","item search catalog sources drops tooltip storage",ItemSearch,13),
                    new Destination("inventory","Inventory","M2,5 H18 V17 H2 Z M2,10 H18 M8,7 H12 M8,13 H12",
                        "Search your bags and other characters.","Inventory","vault duplicate materials",Inventory,16),
                    new Destination("wealth","Wallet","M2,4 H17 V17 H2 Z M18,9 H12 V13 H18 Z",
                        "See balances, gains, spending and sales.","Wallet","wealth money currency councils stolen recovered vendor stall",WalletPage),
                    new Destination("prices","Price book","M2,5 H11 L18,12 11,19 2,10 Z M6,8 H7",
                        "Record item prices and see past values.","Prices","market value history",PriceBook),
                    new Destination("profit","Crafting profit","M2,17 H18 M4,14 L9,8 12,11 18,3 M13,3 H18 V8",
                        "Compare costs and selling prices.","Profit","margin money",Profits),
                    new Destination("gear","Compare gear","M10,2 L17,5 V10 Q16,15 10,18 Q4,15 3,10 V5 Z M10,5 V14",
                        "Check two pieces of equipment.","Gear","weapons armor repairs enchantments durability",Equipment),
                    new Destination("recent","Recently viewed","M2,6 V11 H6 M2.5,10 A8,8 0 1 1 6,17 M10,6 V10 L13,12",
                        "Reopen an item or recipe.","Recent","history recent items crafting",RecentCrafts)),
                new MenuGroup("Crafting","Recipes & lists",Ink("EEC17C"),
                    "M2,4 L8,2 13,4 12,7 17,12 14,15 9,10 6,11 Z M5,13 L2,16 4,18 8,14 M11,18 H19",
                    new Destination("recipes","Find a recipe","M2,3 Q7,2 10,5 Q13,2 18,3 V16 Q13,15 10,18 Q7,15 2,16 Z M10,5 V18 M5,7 L7,7.5 M5,10 L7,10.5",
                        "See what you need to make an item.","Recipes","recipes crafting ingredients materials",RecipeSearch,15),
                    new Destination("xpplan","XP planner","M3,17 V12 H6 V17 Z M9,17 V8 H12 V17 Z M15,17 V3 H18 V17 Z",
                        "Pick a skill and plan your next level.","Plan XP","crafting optimizer xp per council",()=>PlanXP(Crafts.PlanSkill)),
                    new Destination("ready","What can I make?","M2,10 L7,15 18,4",
                        "See what your storage has enough for.","Can make","ready materials available",()=>Browse(new CraftFilter{Materials=1})),
                    new Destination("uses","Use an ingredient","M2,17 Q1,3 18,2 Q17,18 2,17 M2,17 L12,8",
                        "Pick an item to see what uses it.","Uses","ingredient reverse lookup",IngredientSearch),
                    new Destination("collection","My collection","M10,2 L13,7 18,8 14,12 15,18 10,15 5,18 6,12 2,8 7,7 Z",
                        "Review craft history and first crafts.","Collection","favorite favourite completion first time history",Collection),
                    new Destination("shopping","Shopping lists","M2,2 H4 L6,13 H16 L18,6 H5 M8,17 A1,1 0 1 1 6,17 A1,1 0 1 1 8,17 M16,17 A1,1 0 1 1 14,17 A1,1 0 1 1 16,17",
                        "Combine lists and check what’s missing.","Lists","inventory missing ingredients projects",Shopping),
                    new Destination("project","Crafting tracker","M2,2 H18 V18 H2 Z M5,7 L7,9 11,5 M5,14 H15",
                        "Keep your project on screen.","Craft tracker","floating window project",()=>WindowSettings(CraftWindow,-1))),
                new MenuGroup("Adventure","Quests & favor",Ink("82DEC8"),
                    "M10,1 L18,10 10,19 2,10 Z M13,6 L11,11 7,14 9,9 Z",
                    new Destination("zone","Zone assistant","M10,18 Q3,10 4,7 A6,6 0 1 1 16,7 Q17,10 10,18 Z M12,7 A2,2 0 1 1 8,7 A2,2 0 1 1 12,7",
                        "See what you can do here.","Zone","nearby local area activities",()=>ZonePage("")),
                    new Destination("journal","My quests","M3,4 H17 V18 H3 Z M7,4 V2 H13 V4 M6,9 H14 M6,13 H12",
                        "Find active quests, rewards and next steps.","My quests","journal completed chains prerequisites",()=>JournalPage("")),
                    new Destination("orders","Work orders","M2,6 L10,2 18,6 V15 L10,19 2,15 Z M2,6 L10,10 18,6 M10,10 V19",
                        "Check supplies, payouts and deliveries.","Orders","councils industry crafting profit",()=>OrdersPage("",false)),
                    new Destination("favor","NPC favor","M10,17 L3,10 C-2,3 6,0 10,6 C14,0 22,3 17,10 Z",
                        "See your friendships and gifts on hand.","Favor","npc relationships gifts",()=>FavorPage("",false)),
                    new Destination("timers","Vendors & hangouts","M17,11 A7,7 0 1 1 3,11 A7,7 0 1 1 17,11 M10,7 V11 L13,12 M8,1 H12",
                        "See reset times and set reminders.","Timers","vendor shop merchant hangout offline countdown",()=>TimerPage("",false)),
                    new Destination("progress","Character progress","M2,18 H18 M4,15 V10 H7 V15 M9,15 V6 H12 V15 M14,15 V2 H17 V15",
                        "Review milestones and unlocked titles.","Progress","completion dashboard achievements",CompletionPage),
                    new Destination("todo","To Do","M2,5 L4,7 8,2 M10,5 H18 M2,14 L4,16 8,11 M10,14 H18",
                        "Keep a checklist beside the game.","To Do","tasks pin notes checklist",TodoPage)),
                new MenuGroup("World Guide","NPCs & quests",Ink("87C9F2"),
                    "M2,4 L7,2 13,5 18,3 V16 L13,18 7,15 2,17 Z M7,2 V15 M13,5 V18",
                    new Destination("route","Plan a trip","M3,16 L7,4 13,16 17,4 M2,16 H5 M15,4 H19",
                        "Group tasks and supplies by stop.","Trip","journey travel trip route teleport shopping gifts deliveries",TripPage),
                    new Destination("universal","Search everything","M13,13 L18,18 M15,8 A7,7 0 1 1 1,8 A7,7 0 1 1 15,8",
                        "Find items, skills, NPCs and more.","Search","global universal catalog",()=>Universal("")),
                    new Destination("npcs","Find an NPC","M6,6 A4,4 0 1 1 14,6 A4,4 0 1 1 6,6 M3,18 Q3,11 10,11 Q17,11 17,18",
                        "Browse trainers, services and lessons.","NPCs","profession abilities village location",People),
                    new Destination("quests","Quests","M5,2 H16 V18 H5 Z M8,6 H13 M8,10 H13 M8,14 H11",
                        "Find objectives and rewards.","Quests","missions rewards",Quests),
                    new Destination("gifts","Find a gift","M2,7 H18 V11 H2 Z M4,11 V18 H16 V11 M10,7 V18 M10,7 Q1,4 6,2 Q9,1 10,7 Q11,1 14,2 Q19,4 10,7",
                        "See who likes an item.","Gifts","favor preference love",Gifts)),
                new MenuGroup("Loot","Drops & hunting",Ink("EFAC7B"),
                    "M2,10 V7 Q2,4 5,4 H15 Q18,4 18,7 V10 H12 M8,10 H2 V17 H18 V10 M8,8 H12 V13 H8 Z M5,4 V10 M15,4 V10",
                    new Destination("loot","Loot journal","M2,10 V7 Q2,4 5,4 H15 Q18,4 18,7 V10 H12 M8,10 H2 V17 H18 V10 M8,8 H12 V13 H8 Z M5,4 V10 M15,4 V10",
                        "See what you picked up and where.","Loot","items mobs monster drops receipts collected",()=>OpenLoot()),
                    new Destination("wishlist","Wishlist","M10,2 L12.6,7.3 18.5,8.2 14.2,12.4 15.2,18 10,15.2 4.8,18 5.8,12.4 1.5,8.2 7.4,7.3 Z",
                        "Track items you want to collect.","Wishlist","wish list item goals",()=>LootSection(3)),
                    new Destination("planner","Plan a hunt","M18,10 A8,8 0 1 1 2,10 A8,8 0 1 1 18,10 M6,14 L8.5,8.5 14,6 11.5,11.5 Z",
                        "Find enemies that drop what you need.","Plan a hunt","farm planner mobs monsters kills",Planner),
                    new Destination("rates","Compare loot","M2,10 L10,2 H18 V10 L10,18 Z M15,6 A1,1 0 1 1 13,6 A1,1 0 1 1 15,6",
                        "See which hunts paid the most.","Loot rates","loot rates value farming councils money",()=>LootSection(2)),
                    new Destination("areas","Places visited","M2,5 L7,2 13,5 18,2 V15 L13,18 7,15 2,18 Z M7,2 V15 M13,5 V18",
                        "See past fights and drops in each area.","Area guide","area guide zones locations",Areas),
                    new Destination("places","Compare places","M2,3 V17 H18 M6,14 V8 M11,14 V4 M16,14 V10",
                        "Compare two areas side by side.","Compare","areas loot farming XP kills per hour",ComparePlaces),
                    new Destination("ranking","Best places for XP","M3,3 H17 V8 Q16,12 10,13 Q4,12 3,8 Z M3,6 H1 Q1,10 5,10 M17,6 H19 Q19,10 15,10 M10,13 V17 M6,18 H14",
                        "Rank areas by XP or tokens earned.","Best areas","area rankings farming locations zones",()=>FarmSection(2))),
                new MenuGroup("Combat","Enemies & timers",Ink("FB978D"),
                    "M9,14 L17,6 18,2 14,3 6,11 M4,9 L11,16 M7,13 L3,17 M2,16 L4,18 M3,3 L6,4 8,6 M13,11 L17,15 M15,11 L11,15",
                    new Destination("target","Target XP","M17,10 A7,7 0 1 1 3,10 A7,7 0 1 1 17,10 M10,1 V6 M10,14 V19 M1,10 H6 M14,10 H19 M10,10 L10,10.3",
                        "See XP for the enemy you picked.","Target XP","monster mob selected kill estimate",OpenTargets),
                    new Destination("timer","Combat timer","M17,11 A7,7 0 1 1 3,11 A7,7 0 1 1 17,11 M10,7 V11 L13,12 M8,1 H12 M10,1 V4 M15,6 L17,4",
                        "See which skills can still earn XP.","Timer","active countdown combat xp window",()=>WindowSettings(actions[3],3)),
                    new Destination("buffs","Buffs & effects","M11,1 L3,12 H9 L8,19 17,8 H11 Z",
                        "See which effects are active.","Buffs","icon recognition",OpenBuffs),
                    new Destination("recap","Death recap","M3,11 A7,7 0 1 1 17,11 L14,14 V18 H6 V14 Z M6,9 H8 V11 H6 Z M12,9 H14 V11 H12 Z",
                        "Review the final hits and heals.","Deaths","death killer fatality damage history heals",DeathPage),
                    new Destination("beasts","Monster guide","M5,13 Q10,4 15,13 Q18,19 12,17 L10,16 8,17 Q2,19 5,13 Z M3,6 Q6,7 4,10 Q1,10 2,7 Z M17,6 Q14,7 16,10 Q19,10 18,7 Z M7,2 Q10,3 8,7 Q5,7 6,3 Z M13,2 Q10,3 12,7 Q15,7 14,3 Z",
                        "Look up monsters you’ve seen.","Monsters","bestiary mobs enemies drops",Bestiary),
                    new Destination("enemies","XP by enemy","M9,14 L17,6 18,2 14,3 6,11 M4,9 L11,16 M7,13 L3,17 M2,16 L4,18",
                        "Find the enemies that gave the most XP.","Enemy XP","mobs monsters kills rewards",()=>RunSection("Enemies")),
                    new Destination("loadouts","Pinned skill sets","M2,6 L10,2 18,6 10,10 Z M2,10 L10,14 18,10 M2,14 L10,18 18,14",
                        "Save groups of skills to show together.","Skill sets","loadouts profiles favorites",()=>FarmSection(3))),
                new MenuGroup("Windows","Pop-ups & alerts",Ink("89BDF4"),
                    "M2,3 H14 V6 M2,3 V13 H5 M7,8 H18 V17 H7 Z M8,11 H17 M3,6 H11",
                    new Destination("windows","All windows","M2,3 H14 V6 M2,3 V13 H5 M7,8 H18 V17 H7 Z M8,11 H17",
                        "Show, hide or resize floating windows.","Windows","overlays opacity scale loot goals click through",WindowsPage),
                    new Destination("layouts","Window layouts","M2,3 H18 V17 H2 Z M8,3 V17 M8,10 H18",
                        "Save positions and switch activities.","Layouts","snap reset align profile overlay presets",LayoutsPage,17),
                    new Destination("alerts","Create alerts","M3,14 L5,11 V8 A5,5 0 0 1 15,8 V11 L17,14 Z M8,17 Q10,19 12,17 M10,1 V3",
                        "Set up game and chat alerts.","Alerts","custom alerts notifications records",AlertsPage),
                    new Destination("dashboard","Dashboard","M2,3 H8 V9 H2 Z M12,3 H18 V6 H12 Z M2,13 H8 V17 H2 Z M12,10 H18 V17 H12 Z",
                        "Show XP, loot and goals together.","Dashboard","overlay farming hourly",()=>WindowSettings(actions[10],10)),
                    new Destination("ticker","Recent loot","M2,4 H4 V6 H2 Z M8,5 H18 M2,9 H4 V11 H2 Z M8,10 H15 M2,14 H4 V16 H2 Z M8,15 H18",
                        "Show items as you pick them up.","Loot feed","loot ticker overlay pickups",()=>WindowSettings(actions[11],11)),
                    new Destination("summary","Area summary","M10,18 Q3,10 4,7 A6,6 0 0 1 16,7 Q17,10 10,18 Z M12,7 A2,2 0 1 1 8,7 A2,2 0 1 1 12,7",
                        "Show a card when you enter an area.","Area info","overlay zone pop-up",()=>WindowSettings(actions[12],12)),
                    new Destination("reminders","Reminders","M17,11 A7,7 0 1 1 3,11 A7,7 0 1 1 17,11 M10,7 V11 H14 M5,2 L2,5 M15,2 L18,5",
                        "Get token and combat timer warnings.","Reminders","sounds notifications alerts",()=>OpenSettingsEditor(false))),
                new MenuGroup("Settings","Look & controls",Ink("C5ABE8"),
                    "M2,5 H6 M10,5 H18 M6,3 H10 V7 H6 Z M2,14 H11 M15,14 H18 M11,12 H15 V16 H11 Z",
                    new Destination("display","Appearance","M2,3 H18 V14 H2 Z M10,14 V18 M6,18 H14",
                        "Change colors, size and transparency.","Display","display theme ui scale opacity always on top",OpenOptions),
                    new Destination("tracking","XP tracking","M2,5 H6 M10,5 H18 M6,3 H10 V7 H6 Z M2,14 H11 M15,14 H18 M11,12 H15 V16 H11 Z",
                        "Choose which skills and rates to show.","Tracking","threshold recent rows percent",()=>OptionsSection("Tracking")),
                    new Destination("options","Session settings","M4,2 H16 M4,18 H16 M6,2 V6 L14,14 V18 M14,2 V6 L6,14 V18",
                        "Set daily goals and when to pause.","Sessions","session setup idle banners",()=>OptionsSection("Session")),
                    new Destination("keys","Keyboard shortcuts","M1,5 H19 V16 H1 Z M4,9 H5 M8,9 H9 M12,9 H13 M16,9 H16.1 M6,13 H14",
                        "Choose keys to open tools faster.","Hotkeys","hotkeys key bindings",()=>OpenSettingsEditor(true)),
                    new Destination("logs","Game logs","M4,2 H12 L16,6 V18 H4 Z M11,2 V7 H16 M7,11 H13 M7,14 H12",
                        "Find the folder with your game history.","Logs","chatlogs character sheet folder status",()=>OptionsSection("Logs")),
                    new Destination("diagnostics","Diagnostics","M2,10 H6 L9,3 12,17 15,10 H18 M2,19 H18",
                        "Check logs, reports and local backups.","Diagnostics","health status restore issues data",DiagnosticsPage),
                    new Destination("updates","Check for updates","M10,2 V13 L6,9 M10,13 L14,9 M2,13 V17 H18 V13",
                        "Look for a newer version of the app.","Updates","github download release",()=>OptionsSection("Updates")))
            };
            // Secondary pages stay next to the feature they extend, and can be searched or pinned directly.
            groups[1].Related=new[]{new Destination("account","Account inventory","M2,5 H18 V17 H2 Z M2,10 H18 M10,10 V17",
                "Find items on your other characters.","Account","alts transfer stacks storage duplicate capacity",AccountPage)};
            groups[2].Related=new[]{new Destination("made","Craft history","M2,10 A8,8 0 1 1 5,16 M10,5 V10 L14,12",
                "Review crafts, materials and XP.","Craft log","recipe usage history xp completion",CraftHistory)};
            groups[7].Related=new[]{new Destination("chat","Chat alerts","M2,3 H18 V14 H9 L4,18 V14 H2 Z M5,7 H15 M5,10 H11",
                "Watch for words, trade and groups.","Chat","keywords watchwords trade recruitment skill books",ChatPage)};
            destinations=groups.SelectMany(g=>g.All).ToDictionary(x=>x.Id);
            On("EditShortcuts",EditShortcuts);
            Box("ToolSearch").PreviewKeyDown+=MenuKey;
            RenderShortcuts();
        }
        void RunSection(string name){OpenSession();RunTab(name);}
        void LootSection(int index){OpenLoot(null,null,index);}
        void FarmSection(int index){OpenFarm();FarmTab(index);}
        void OptionsSection(string name){OpenOptions();SettingsTab(name);}
        bool directSettingsEditor;
        void OpenSettingsEditor(bool keys){
            OpenOptions();
            directSettingsEditor=true;
            if(keys)ShowHotkeys(true);
            else{SettingsTab("Session");ShowReminders(true);}
            Vis("HotkeyBack",false);Vis("AlertsBack",false);
        }
        bool inventoryRequested;
        bool AtMenuStart {get{return InMenu && section==null && tool.Query.Length==0;}}
        string MenuContext {get{return tool.Query.Length!=0?"Results":section!=null?section.Title:changingShortcuts!=null?"Shortcuts":"Menu";}}
        void NavigationBar(){
            Vis("PageNav",page!=0);
            Vis("PageHeading",!InMenu);
            Vis("ToolsHome",!InMenu);
            bool editingBar=InMenu && changingShortcuts!=null;
            Vis("ToTracker",!editingBar);
            Vis("Back",!AtMenuStart || editingBar);
            Vis("EditShortcuts",AtMenuStart || editingBar);
            Btn("EditShortcuts").Content=editingBar?"Done":"Edit shortcuts";
            Tx("MenuTitle").Text=InMenu?MenuContext:"";
            Tx("MenuTitle").TextAlignment=AtMenuStart && !editingBar?TextAlignment.Left:TextAlignment.Center;
            Tx("BackWord").Text=AtMenuStart && editingBar?"Cancel":"Back";
            LayoutWorkspace();
        }
        void JumpTo(bool menu){
            if(confirmingExit || choosing || installing)return;
            if(page==2 || returnToSettings){
                ShowReminders(false);ShowHotkeys(false);ApplyAppearance(prefs.GorgonTheme);
                if(floatWin!=null)floatWin.Opacity=prefs.TargetAlpha/100.0;
                if(combatWin!=null)combatWin.Opacity=prefs.CombatAlpha/100.0;
            }
            if(page==8)F<Image>("SharePreview").Source=null;
            editing=null;backToHistory=false;returnToSettings=false;
            if(menu){prefs.Field.LastSection="";OpenTools();Remember();}
            else{Panel(0);Refresh();}
        }
        bool MenuBack(){
            if(!InMenu)return false;
            if(tool.Query.Length>0){Box("ToolSearch").Clear();return true;}
            if(section!=null){
                var last=section;section=null;
                if(changingShortcuts==null && prefs.Field.LastSection!=""){prefs.Field.LastSection="";Remember();}
                DrawTool();
                var grid=(UniformGrid)LootRows.Children[0];
                int index=Array.IndexOf(groups,last);
                grid.Children[index].Focus();return true;
            }
            if(changingShortcuts==null)return false;
            changingShortcuts=null;DrawTool();return true;
        }
        void ClearMenu(){
            RememberBrowser();
            inventoryRequested=false;section=null;foundLinks.Clear();
            parentTool=null;changingShortcuts=null;pages.Clear();tool=null;
        }
        void LeavingTools(int index){
            if(page==9 && index!=9)RememberJournal();
            if(index==0){ClearMenu();return;}
            if(page!=10 || index==10 || tool==null)return;
            tool.Scroll=F<ScrollViewer>("ToolScroll").VerticalOffset;
            parentTool=tool;changingShortcuts=null;
        }
        string ReturnLabel {get{return parentTool==null?"Back to tracker":"Back to "+(parentTool.Draw==ToolsHome?MenuContext:parentTool.Title);}}
        bool ReturnToMenu(){
            if(parentTool==null || page==10)return false;
            var previous=parentTool;parentTool=null;
            Panel(10);ShowTool(previous);return true;
        }
        void MenuKey(object sender,KeyEventArgs e){
            if(!InMenu)return;
            if(e.Key!=Key.Enter)return;
            if(foundLinks.Count==1){e.Handled=true;ChooseLink(foundLinks[0]);}
            else if(foundLinks.Count==0 && firstGuideMatch!=null){e.Handled=true;OpenGuideMatch(firstGuideMatch);}
        }
        List<string> Shortcuts(){
            return (prefs.MenuShortcuts??Settings.DefaultShortcuts).Split(',').Where(destinations.ContainsKey)
                .Distinct().Take(shortcutLimit).ToList();
        }
        string LinkTip(Destination link){
            string key=link.Key<0 || bindings[link.Key]==0?"":"   ·   "+KeyLabel(bindings[link.Key]);
            return link.Label+key+"\n"+link.Description;
        }
        static FrameworkElement MenuIcon(string data,Brush ink,double size){
            var path=new Path{Data=Geometry.Parse(data),Stroke=ink,StrokeThickness=1.65,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=20,Height=20};
            return new Viewbox{Child=path,Height=size,Width=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};
        }
        void RenderShortcuts(){
            var bar=F<UniformGrid>("QuickBar");bar.Children.Clear();
            foreach(string id in Shortcuts()){
                var link=destinations[id];
                var row=new StackPanel{Orientation=Orientation.Horizontal};
                var icon=MenuIcon(link.Icon,gold,16);icon.Margin=new Thickness(0,0,6,0);
                var label=CardLabel(link.ShortName,13,Surface("TextInk"),true);
                label.SetResourceReference(TextBlock.ForegroundProperty,"TextInk");
                row.Children.Add(icon);row.Children.Add(label);
                var btn=new Button{Content=row,Tag=id,Height=32,Padding=new Thickness(2,3,2,3),
                    Margin=new Thickness(3,0,3,0),ToolTip=LinkTip(link)};
                btn.SetResourceReference(Control.BackgroundProperty,"CardBrush");
                AutomationProperties.SetName(btn,link.Label);
                btn.Click+=delegate{LaunchShortcut(link);};
                bar.Children.Add(btn);
            }
            Vis("QuickBar",bar.Children.Count>0);
            SizeShortcuts();
        }
        void SizeShortcuts(){
            var bar=F<UniformGrid>("QuickBar");
            foreach(Button btn in bar.Children){
                var row=(StackPanel)btn.Content;
                row.Children[0].Visibility=prefs.Width<385 && bar.Children.Count==3?Visibility.Collapsed:Visibility.Visible;
            }
        }
        void LaunchShortcut(Destination link){
            if(page!=0 || locked || confirmingExit)return;
            ClearMenu();
            OpenTask(link);
        }
        void OpenTask(Destination link){
            if(ResumeBrowser(link))return;
            openingGroup=groups.First(g=>g.All.Contains(link));
            try{link.Open();}finally{openingGroup=null;}
            if(page==10 && tool!=null && !InMenu){
                // Keep the same heading on return from a detail view.
                if(returnPages.Contains(link.Id)){
                    tool.Browser=link.Id;browsers[link.Id]=tool;
                }
                tool.Caption=link.Label;
                Tx("Subtitle").Text=tool.Caption;
            }
        }
        void SizeMenu(double available){
            El("ToolScroll").MaxHeight=InMenu?Math.Max(172,Math.Min(570,available-(changingShortcuts==null?210:304))):
                Math.Max(176,Math.Min(prefs.Field.ToolHeight,available-335));
        }
        void EditShortcuts(){
            if(!InMenu)return;
            if(changingShortcuts==null)changingShortcuts=Shortcuts();
            else{
                prefs.MenuShortcuts=String.Join(",",changingShortcuts);changingShortcuts=null;
                RenderShortcuts();Remember();
            }
            section=null;tool.Query="";ShowTool(tool);
        }
        void ChooseLink(Destination link){
            if(changingShortcuts==null){OpenTask(link);return;}
            if(!changingShortcuts.Remove(link.Id)){
                if(changingShortcuts.Count==shortcutLimit){
                    Foot("Remove a shortcut above to make room. Choose Done to save.");return;
                }
                changingShortcuts.Add(link.Id);
            }
            DrawTool(false);
        }
        void ShortcutEditor(){
            var row=new WrapPanel{Margin=new Thickness(0,0,0,7)};
            foreach(string id in changingShortcuts){
                var link=destinations[id];
                var btn=Chip(link.Label+"   ×",true,()=>ChooseLink(link));
                btn.ToolTip="Remove "+link.Label+" from tracker";
                row.Children.Add(btn);
            }
            LootSummary.Children.Add(row);
            LootAction("Reset",false,()=>{
                changingShortcuts=Settings.DefaultShortcuts.Split(',').ToList();DrawTool(false);
            });
            LootActions.Children.Add(CardLabel("   "+changingShortcuts.Count+" of 3 shortcuts",13,HintInk));
            Foot(changingShortcuts.Count==shortcutLimit?"Choose × to remove a shortcut before adding another.":"Pick a section, then choose a shortcut. Press Done to save.");
        }
        Button CategoryTile(MenuGroup group){
            var content=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
            bool large=PanelWidth>=railThreshold;
            content.Children.Add(MenuIcon(group.Icon,group.Color,large?29:25));
            var title=CardLabel(group.Title,large?16:14.5,Surface("TextInk"),true);
            title.HorizontalAlignment=HorizontalAlignment.Center;title.Margin=new Thickness(0,4,0,1);
            content.Children.Add(title);
            var hint=CardLabel(group.Hint,large?13:12.5,HintInk);
            hint.HorizontalAlignment=HorizontalAlignment.Center;if(PanelWidth>=405)content.Children.Add(hint);
            var button=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=content,Tag=group.Title,
                Background=Surface("CardBrush"),Margin=new Thickness(4),Padding=large?new Thickness(4,14,4,14):new Thickness(3,11,3,11)};
            AutomationProperties.SetName(button,group.Title+", "+group.Hint);
            button.Click+=delegate{ChooseSection(group);};
            return button;
        }
        Button TaskButton(MenuGroup group,Destination link){
            var row=new DockPanel();
            int position=changingShortcuts==null?-1:changingShortcuts.IndexOf(link.Id);
            var icon=MenuIcon(link.Icon,group.Color,22);icon.Margin=new Thickness(0,0,12,0);row.Children.Add(icon);
            var mark=changingShortcuts==null?MenuIcon("M7,3 L14,10 7,17",HintInk,16):
                CardLabel(position<0?"+":"✓ "+(position+1),16,gold,true);
            DockPanel.SetDock(mark,Dock.Right);mark.Margin=new Thickness(5,0,0,0);row.Children.Add(mark);
            var words=new StackPanel();
            words.Children.Add(CardLabel(link.Label,15,position<0?Surface("TextInk"):gold,true));
            var hint=CardLabel(link.Description,12.5,HintInk);
            hint.TextWrapping=TextWrapping.Wrap;hint.TextTrimming=TextTrimming.None;
            hint.Margin=new Thickness(0,1,0,0);words.Children.Add(hint);
            row.Children.Add(words);
            var btn=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=row,Tag=link.Id,
                Background=Surface(position<0?"CardBrush":"ButtonBrush"),Margin=new Thickness(0,0,0,5),
                Padding=new Thickness(11,8,9,8),ToolTip=LinkTip(link)};
            AutomationProperties.SetName(btn,link.Label+(position<0?"":", shortcut "+(position+1)));
            AutomationProperties.SetHelpText(btn,link.Description);
            btn.Click+=delegate{ChooseLink(link);};
            return btn;
        }
        void ToolsHome(){
            bool editingBar=changingShortcuts!=null;
            if(editingBar)ShortcutEditor();
            foundLinks.Clear();firstGuideMatch=null;
            if(AtMenuStart){
                Btn("Back").ToolTip=editingBar?"Cancel shortcut changes":"Back to tracker";
                var grid=new UniformGrid{Columns=3,Margin=new Thickness(-4,-4,-4,0)};
                foreach(var group in groups)grid.Children.Add(CategoryTile(group));
                LootRows.Children.Add(grid);
                if(!editingBar){
                    FavoritePages();
                    var resume=new CheckBox{Content="Reopen my last section",IsChecked=prefs.Field.ResumeSection,
                        Foreground=HintInk,Margin=new Thickness(2,7,0,0),FontSize=12};
                    resume.Click+=delegate{prefs.Field.ResumeSection=resume.IsChecked==true;Remember();};
                    LootRows.Children.Add(resume);
                }
                return;
            }
            bool searching=tool.Query.Length!=0;
            Btn("Back").ToolTip=searching?"Clear this search":"Back to all sections";
            var words=tool.Query.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            foreach(var group in groups){
                if(!searching && section!=group)continue;
                bool first=true;
                foreach(var link in (searching || editingBar?group.All:group.Links)){
                    if(searching){
                        string text=group.Title+" "+link.Label+" "+link.ShortName+" "+link.Description+" "+link.Keywords;
                        if(!words.All(word=>text.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0))continue;
                        if(first){
                            var name=CardLabel(group.Title,13.5,group.Color,true);
                            name.Margin=new Thickness(2,2,0,6);LootRows.Children.Add(name);
                        }
                    }
                    first=false;foundLinks.Add(link);
                    var task=TaskButton(group,link);
                    if(!editingBar){
                        var star=CraftStar(prefs.Field.StarPages,link.Id,link.Label);
                        var row=(DockPanel)task.Content;DockPanel.SetDock(star,Dock.Right);
                        star.Margin=new Thickness(3,0,0,0);
                        star.Click+=delegate(object sender,RoutedEventArgs e){e.Handled=true;};
                        row.Children.RemoveAt(1);row.Children.Insert(1,star);
                    }
                    LootRows.Children.Add(task);
                }
            }
            if(searching && !editingBar)GuideMatches();
            if(foundLinks.Count==0 && firstGuideMatch==null)LootMessage(editingBar?"No matching shortcuts.":"No results. Try a shorter name or a different spelling.");
            if(searching && foundLinks.Count==1 && !editingBar)Foot("Press Enter to open "+foundLinks[0].Label+".");
        }
    }
}
