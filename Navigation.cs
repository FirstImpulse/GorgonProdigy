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
            internal readonly string Id,Label,Icon,Description;
            internal readonly Action Open;
            internal readonly int Key;
            internal Destination(string id,string label,string icon,string description,Action action,int key=-1){
                Id=id;Label=label;Icon=icon;Description=description;Open=action;Key=key;
            }
        }
        sealed class MenuGroup {
            internal readonly string Title,Hint,Icon;
            internal readonly Destination[] Links;
            internal MenuGroup(string title,string hint,string icon,params Destination[] links){
                Title=title;Hint=hint;Icon=icon;Links=links;
            }
        }
        MenuGroup[] groups;
        Dictionary<string,Destination> destinations;
        readonly List<Destination> foundLinks=new List<Destination>();
        List<string> changingShortcuts;
        ToolPage parentTool;
        int expandedGroup=0;
        bool InMenu {get{return page==10 && tool!=null && tool.Draw==ToolsHome;}}
        const int shortcutLimit=3;
        void SetupNavigation(){
            groups=new[]{
                new MenuGroup("XP & sessions","Totals, goals, pace and trends",
                    "M2,18 H18 M4,15 V11 M10,15 V7 M16,15 V3 M3,7 L8,3",
                    new Destination("session","Session totals","M2,18 H18 M3,14 V10 H5 V14 Z M9,14 V3 H11 V14 Z M15,14 V7 H17 V14 Z","Skill breakdown, tokens, new session and share card",OpenSession,5),
                    new Destination("goals","Token goals","M4,18 V3 Q7,1 11,3 T17,3 V12 Q14,14 11,12 T4,12","Set a Prodigy token target for each skill",()=>FarmSection(0)),
                    new Destination("pace","XP pace","M1,11 H5 L8,3 12,17 15,9 H19","Live XP per hour graph and previous runs",()=>FarmSection(1)),
                    new Destination("compare","Compare runs","M2,6 H17 M13,2 L17,6 13,10 M18,14 H3 M7,10 L3,14 7,18","Compare skills and XP across sessions",()=>RunSection("Compare")),
                    new Destination("history","Daily history","M2,6 V11 H6 M2.5,10 A8,8 0 1 1 6,17 M10,6 V10 L13,12","Daily XP and token records",()=>RunSection("History")),
                    new Destination("trends","Trends","M2,2 V18 H18 M5,13 L9,8 12,11 18,4 M13,4 H18 V9","XP, loot, kills and routes by day, week or month",Trends)),
                new MenuGroup("Items & crafting","Search, gear, recipes and materials",
                    "M2,6 L10,2 18,6 18,14 10,18 2,14 Z M2,6 L10,10 18,6 M10,10 V18 M6,4 L14,8",
                    new Destination("items","Item search","M13,13 L18,18 M15,8.5 A6.5,6.5 0 1 1 2,8.5 A6.5,6.5 0 0 1 15,8.5","Find items, sources, storage quantities and tooltips",ItemSearch,13),
                    new Destination("gear","Equipment","M10,2 L17,5 V10 Q16,15 10,18 Q4,15 3,10 V5 Z M10,5 V14","Compare armor, weapons, durability and enchantments",Equipment),
                    new Destination("recipes","Recipes","M2,3 Q7,2 10,5 Q13,2 18,3 V16 Q13,15 10,18 Q7,15 2,16 Z M10,5 V18 M5,7 L7,7.5 M5,10 L7,10.5","Crafting ingredients, yields and requirements",RecipeSearch),
                    new Destination("shopping","Shopping lists","M2,2 H4 L6,13 H16 L18,6 H5 M8,17 A1,1 0 1 1 6,17 A1,1 0 1 1 8,17 M16,17 A1,1 0 1 1 14,17 A1,1 0 1 1 16,17","Missing materials, inventories and shopping goals",Shopping)),
                new MenuGroup("Loot & farming","Drops, wishlist, hunting spots and rates",
                    "M2,10 V7 Q2,4 5,4 H15 Q18,4 18,7 V10 H12 M8,10 H2 V17 H18 V10 M8,8 H12 V13 H8 Z M5,4 V10 M15,4 V10",
                    new Destination("loot","Loot journal","M2,10 V7 Q2,4 5,4 H15 Q18,4 18,7 V10 H12 M8,10 H2 V17 H18 V10 M8,8 H12 V13 H8 Z M5,4 V10 M15,4 V10","View pickups by mob, item, area and date",()=>OpenLoot()),
                    new Destination("wishlist","Wishlist","M10,2 L12.6,7.3 18.5,8.2 14.2,12.4 15.2,18 10,15.2 4.8,18 5.8,12.4 1.5,8.2 7.4,7.3 Z","Set item collection goals and pickup alerts",()=>LootSection(3)),
                    new Destination("planner","Farm planner","M18,10 A8,8 0 1 1 2,10 A8,8 0 1 1 18,10 M6,14 L8.5,8.5 14,6 11.5,11.5 Z","Plan a hunt and estimate kills and time to finish",Planner),
                    new Destination("rates","Loot rates","M2,10 L10,2 H18 V10 L10,18 Z M15,6 A1,1 0 1 1 13,6 A1,1 0 1 1 15,6","Compare value per hour, councils and XP per kill",()=>LootSection(2)),
                    new Destination("areas","Area guide","M2,5 L7,2 13,5 18,2 V15 L13,18 7,15 2,18 Z M7,2 V15 M13,5 V18","Zone visits, enemies, drops and suggested skills",Areas),
                    new Destination("ranking","Area rankings","M3,3 H17 V8 Q16,12 10,13 Q4,12 3,8 Z M3,6 H1 Q1,10 5,10 M17,6 H19 Q19,10 15,10 M10,13 V17 M6,18 H14","Rank areas by XP or tokens",()=>FarmSection(2))),
                new MenuGroup("Combat","Enemies, timers, buffs and loadouts",
                    "M9,14 L17,6 18,2 14,3 6,11 M4,9 L11,16 M7,13 L3,17 M2,16 L4,18 M3,3 L6,4 8,6 M13,11 L17,15 M15,11 L11,15",
                    new Destination("beasts","Bestiary","M5,13 Q10,4 15,13 Q18,19 12,17 L10,16 8,17 Q2,19 5,13 Z M3,6 Q6,7 4,10 Q1,10 2,7 Z M17,6 Q14,7 16,10 Q19,10 18,7 Z M7,2 Q10,3 8,7 Q5,7 6,3 Z M13,2 Q10,3 12,7 Q15,7 14,3 Z","Monster sightings, fights, known drops and dry streaks",Bestiary),
                    new Destination("enemies","Enemy XP","M9,14 L17,6 18,2 14,3 6,11 M4,9 L11,16 M7,13 L3,17 M2,16 L4,18","Combat rewards, kills and XP per minute",()=>RunSection("Enemies")),
                    new Destination("target","Target XP","M17,10 A7,7 0 1 1 3,10 A7,7 0 1 1 17,10 M10,1 V6 M10,14 V19 M1,10 H6 M14,10 H19 M10,10 L10,10.3","Selected enemy reader, position and kill estimates",OpenTargets),
                    new Destination("timer","Combat timer","M17,11 A7,7 0 1 1 3,11 A7,7 0 1 1 17,11 M10,7 V11 L13,12 M8,1 H12 M10,1 V4 M15,6 L17,4","Combat XP window, active skills and expiry countdown",()=>WindowSettings(actions[3],3)),
                    new Destination("buffs","Buffs & effects","M11,1 L3,12 H9 L8,19 17,8 H11 Z","Active effects and optional icon recognition",OpenBuffs),
                    new Destination("loadouts","Loadouts","M2,6 L10,2 18,6 10,10 Z M2,10 L10,14 18,10 M2,14 L10,18 18,14","Create and switch sets of pinned skills",()=>FarmSection(3))),
                new MenuGroup("Overlays & alerts","Windows, notifications and reminders",
                    "M3,14 L5,11 V8 A5,5 0 0 1 15,8 V11 L17,14 Z M8,17 Q10,19 12,17 M10,1 V3",
                    new Destination("windows","All windows","M2,3 H14 V6 M2,3 V13 H5 M7,8 H18 V17 H7 Z M8,11 H17","Visibility, opacity, scale, loot goals and click-through",WindowsPage),
                    new Destination("alerts","Custom alerts","M3,14 L5,11 V8 A5,5 0 0 1 15,8 V11 L17,14 Z M8,17 Q10,19 12,17 M10,1 V3","Create notifications for items, XP, skills and records",AlertsPage),
                    new Destination("dashboard","Dashboard","M2,3 H8 V9 H2 Z M12,3 H18 V6 H12 Z M2,13 H8 V17 H2 Z M12,10 H18 V17 H12 Z","Farm session overlay, hourly rates and goals",()=>WindowSettings(actions[10],10)),
                    new Destination("ticker","Loot ticker","M2,4 H4 V6 H2 Z M8,5 H18 M2,9 H4 V11 H2 Z M8,10 H15 M2,14 H4 V16 H2 Z M8,15 H18","Recent pickups, icons and fade time",()=>WindowSettings(actions[11],11)),
                    new Destination("summary","Area summary","M10,18 Q3,10 4,7 A6,6 0 0 1 16,7 Q17,10 10,18 Z M12,7 A2,2 0 1 1 8,7 A2,2 0 1 1 12,7","Automatic zone entry notifications",()=>WindowSettings(actions[12],12)),
                    new Destination("reminders","Reminders","M17,11 A7,7 0 1 1 3,11 A7,7 0 1 1 17,11 M10,7 V11 H14 M5,2 L2,5 M15,2 L18,5","Token alerts, sounds and combat skill warnings",()=>{OpenOptions();SettingsTab("Session");ShowReminders(true);})),
                new MenuGroup("Settings","Appearance, tracking, keys and updates",
                    "M2,5 H6 M10,5 H18 M6,3 H10 V7 H6 Z M2,14 H11 M15,14 H18 M11,12 H15 V16 H11 Z",
                    new Destination("display","Display","M2,3 H18 V14 H2 Z M10,14 V18 M6,18 H14","Theme, UI scale, opacity and always on top",OpenOptions),
                    new Destination("tracking","Tracking","M2,5 H6 M10,5 H18 M6,3 H10 V7 H6 Z M2,14 H11 M15,14 H18 M11,12 H15 V16 H11 Z","XP thresholds, hourly rate, rows and recent skills",()=>OptionsSection("Tracking")),
                    new Destination("options","Session setup","M4,2 H16 M4,18 H16 M6,2 V6 L14,14 V18 M14,2 V6 L6,14 V18","Idle time, daily goals and token banners",()=>OptionsSection("Session")),
                    new Destination("keys","Hotkeys","M1,5 H19 V16 H1 Z M4,9 H5 M8,9 H9 M12,9 H13 M16,9 H16.1 M6,13 H14","Change global keyboard shortcuts",()=>{OpenOptions();ShowHotkeys(true);}),
                    new Destination("logs","Logs","M4,2 H12 L16,6 V18 H4 Z M11,2 V7 H16 M7,11 H13 M7,14 H12","ChatLogs folder, character sheet and status",()=>OptionsSection("Logs")),
                    new Destination("updates","Updates","M10,2 V13 L6,9 M10,13 L14,9 M2,13 V17 H18 V13","Check GitHub for a newer release",()=>OptionsSection("Updates")))
            };
            destinations=groups.SelectMany(g=>g.Links).ToDictionary(x=>x.Id);
            On("EditShortcuts",EditShortcuts);
            Box("ToolSearch").PreviewKeyDown+=MenuKey;
            RenderShortcuts();
        }
        void RunSection(string name){OpenSession();RunTab(name);}
        void LootSection(int index){OpenLoot();LootHome(index);}
        void FarmSection(int index){OpenFarm();FarmTab(index);}
        void OptionsSection(string name){OpenOptions();SettingsTab(name);}
        bool inventoryRequested;
        bool BackLeadsToMenu {get{
            return page==10?pages.Count==1 && pages.Peek().Draw==ToolsHome:
                parentTool!=null && parentTool.Draw==ToolsHome;
        }}
        void MenuLink(bool show){
            Vis("ToolsHome",show);
            if(!show)return;
            Btn("ToolsHome").Content=BackLeadsToMenu?"Tracker":"Menu";
            Btn("ToolsHome").ToolTip=BackLeadsToMenu?"Return directly to the XP tracker":"Browse all features";
        }
        void ClearMenu(){
            inventoryRequested=false;
            parentTool=null;changingShortcuts=null;pages.Clear();tool=null;
        }
        void LeavingTools(int index){
            if(index==0){ClearMenu();return;}
            if(page!=10 || index==10 || tool==null)return;
            tool.Scroll=F<ScrollViewer>("ToolScroll").VerticalOffset;
            parentTool=tool;changingShortcuts=null;
        }
        string ReturnLabel {get{return parentTool==null?"Back to tracker":"Back to "+parentTool.Title;}}
        bool ReturnToMenu(){
            if(parentTool==null || page==10)return false;
            var previous=parentTool;parentTool=null;
            Panel(10);ShowTool(previous);return true;
        }
        void MenuKey(object sender,KeyEventArgs e){
            if(!InMenu)return;
            if(e.Key==Key.Enter && foundLinks.Count==1){e.Handled=true;ChooseLink(foundLinks[0]);}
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
            if(data.Length==1)return new TextBlock{Text=data,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=size,
                FontWeight=FontWeights.Normal,Foreground=ink,VerticalAlignment=VerticalAlignment.Center};
            var path=new Path{Data=Geometry.Parse(data),Stroke=ink,StrokeThickness=1.65,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=20,Height=20};
            return new Viewbox{Child=path,Height=size,Width=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};
        }
        void RenderShortcuts(){
            var bar=F<StackPanel>("QuickBar");bar.Children.Clear();
            foreach(string id in Shortcuts()){
                var link=destinations[id];
                var btn=new Button{Style=(Style)win.FindResource("Icon"),Content=MenuIcon(link.Icon,gold,18),Tag=id,
                    Height=27,Width=29,ToolTip=LinkTip(link)};
                AutomationProperties.SetName(btn,link.Label);
                btn.Click+=delegate{LaunchShortcut(link);};
                bar.Children.Add(btn);
            }
        }
        void LaunchShortcut(Destination link){
            if(page!=0 || locked || confirmingExit)return;
            ClearMenu();
            link.Open();
        }
        void SizeMenu(double available){
            El("ToolScroll").MaxHeight=InMenu?Math.Max(172,Math.Min(570,available-(changingShortcuts==null?210:304))):
                Math.Max(176,Math.Min(440,available-335));
            foreach(Button btn in F<StackPanel>("QuickBar").Children)btn.Width=prefs.Width<370?26:prefs.Width<410?29:32;
        }
        void EditShortcuts(){
            if(!InMenu)return;
            if(changingShortcuts==null)changingShortcuts=Shortcuts();
            else{
                prefs.MenuShortcuts=String.Join(",",changingShortcuts);changingShortcuts=null;
                RenderShortcuts();Remember();
            }
            DrawTool(false);
        }
        void ChooseLink(Destination link){
            if(changingShortcuts==null){link.Open();return;}
            if(!changingShortcuts.Remove(link.Id)){
                if(changingShortcuts.Count==shortcutLimit){
                    Foot("Remove a shortcut above to make room. Choose Done to save.");return;
                }
                changingShortcuts.Add(link.Id);
            }
            DrawTool(false);
        }
        void ShortcutEditor(){
            var row=new WrapPanel();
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
            LootAction("Cancel",false,()=>{changingShortcuts=null;DrawTool(false);});
            Foot("Choose up to three shortcuts in the order you want them on the tracker.");
        }
        Button GroupHeader(MenuGroup group,int index,bool open){
            var line=new DockPanel{LastChildFill=true};
            var arrow=MenuIcon(open?"\uE70E":"\uE70D",open?gold:HintInk,11);
            DockPanel.SetDock(arrow,Dock.Right);line.Children.Add(arrow);
            var shape=new Path{Data=Geometry.Parse(group.Icon),Stroke=gold,StrokeThickness=1.5,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
                Width=21,Height=21,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,12,0)};
            line.Children.Add(shape);
            var text=new StackPanel();
            var title=CardLabel(group.Title,14,open?gold:Surface("TextInk"),true);
            title.FontFamily=gorgon?serif:sans;title.FontWeight=gorgon?FontWeights.Normal:FontWeights.SemiBold;
            text.Children.Add(title);
            if(!open){
                var description=CardLabel(group.Hint,11.8,HintInk);description.Margin=new Thickness(0,2,4,0);text.Children.Add(description);
            }
            line.Children.Add(text);
            var button=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=line,Tag=group.Title,
                Background=Surface(open?"ButtonBrush":"CardBrush"),Padding=new Thickness(9,7,12,7)};
            AutomationProperties.SetName(button,group.Title+(open?", expanded":", collapsed"));
            button.Click+=delegate{
                expandedGroup=open?-1:index;DrawTool(false);
                var next=LootRows.Children.OfType<StackPanel>().First(p=>(string)p.Tag==group.Title);
                var header=(Button)next.Children[0];header.Focus();next.UpdateLayout();next.BringIntoView();
            };
            return button;
        }
        Button MenuButton(Destination link){
            var row=new DockPanel();
            int position=changingShortcuts==null?-1:changingShortcuts.IndexOf(link.Id);
            var icon=MenuIcon(link.Icon,position<0?HintInk:gold,16);
            icon.Margin=new Thickness(0,0,7,0);row.Children.Add(icon);
            if(position>=0){
                var rank=CardLabel((position+1).ToString(),12,gold,true);
                DockPanel.SetDock(rank,Dock.Right);row.Children.Add(rank);
            }
            row.Children.Add(CardLabel(link.Label,12.5,position<0?Surface("TextInk"):gold,true));
            var btn=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=row,Tag=link.Id,Height=35,
                Background=Surface(position<0?"FieldBrush":"ButtonBrush"),Margin=new Thickness(2),Padding=new Thickness(8,4,5,4),
                ToolTip=LinkTip(link)};
            AutomationProperties.SetName(btn,link.Label+(position<0?"":", shortcut "+(position+1)));
            btn.Click+=delegate{ChooseLink(link);};
            return btn;
        }
        void ToolsHome(){
            bool editingBar=changingShortcuts!=null;
            Btn("EditShortcuts").Content=editingBar?"Done":"Edit shortcuts";
            if(editingBar){
                Tx("Subtitle").Text="Tracker shortcuts";Btn("Back").ToolTip="Cancel shortcut changes";ShortcutEditor();
            }
            var words=tool.Query.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            bool filtering=words.Length!=0;
            foundLinks.Clear();
            for(int i=0;i<groups.Length;i++){
                var group=groups[i];
                var matches=group.Links.Where(x=>words.All(word=>
                    (group.Title+" "+x.Label+" "+x.Description).IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
                if(matches.Count==0)continue;
                bool show=filtering || expandedGroup==i;
                var section=new StackPanel{Margin=new Thickness(0,0,0,5),Tag=group.Title};
                if(!filtering)section.Children.Add(GroupHeader(group,i,show));
                else{
                    var name=CardLabel(group.Title,13,gold,true);name.Margin=new Thickness(3,4,0,5);section.Children.Add(name);
                }
                if(show){
                    var grid=new UniformGrid{Columns=2,Margin=new Thickness(-2,1,-2,0)};
                    foreach(var link in matches){foundLinks.Add(link);grid.Children.Add(MenuButton(link));}
                    section.Children.Add(grid);
                }
                LootRows.Children.Add(section);
            }
            if(filtering && foundLinks.Count==0)LootMessage("No matching features. Try a shorter name or clear the search.");
            if(filtering && foundLinks.Count==1 && !editingBar)Foot("Press Enter to open "+foundLinks[0].Label+".");
        }
    }
}
