using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        const double railThreshold=606,wideDefault=690,railSize=151;
        MenuGroup openingGroup;
        bool WorkspacePage {get{return page==10 || page==9 || page==6 || page==7 || page==2;}}
        double WorkWidth {get{return SystemParameters.WorkArea.Width*100/Math.Max(80,prefs.Scale);}}
        double PanelWidth {get{
            if(page==0)return prefs.Width;
            double wanted=prefs.Field.ToolWidth>=326?prefs.Field.ToolWidth:Math.Max(wideDefault,prefs.Width);
            if(!WorkspacePage)wanted=Math.Min(prefs.Field.EditorWidth>=326?prefs.Field.EditorWidth:wanted,Math.Max(430,prefs.Width));
            return Math.Max(326,Math.Min(wanted,WorkWidth));
        }}
        bool ShowRail {get{return WorkspacePage && PanelWidth>=railThreshold && !(InMenu && section==null) &&
            !(InMenu && changingShortcuts!=null) && SystemParameters.WorkArea.Height*100/prefs.Scale>=560;}}
        double ContentWidth {get{return PanelWidth-(ShowRail?railSize:0);}}
        void SetPanelWidth(double requested){
            double next=Math.Max(326,Math.Min(WorkspacePage?1100:Math.Max(430,prefs.Width),requested));
            if(WorkspacePage)prefs.Field.ToolWidth=next;
            else prefs.Field.EditorWidth=next;
        }
        void FinishResize(double initial){
            if(WorkspacePage && (initial>=railThreshold)!=(PanelWidth>=railThreshold))prefs.Field.OtherWidth=initial;
            // Only redraw views with width-dependent controls. Keep unfinished form input.
            if(AtMenuStart || (page==10 && tool!=null && tool.Title=="Item details"))DrawTool(false);
            if(page==9 && !goalEditing)DrawLoot(false);
            win.UpdateLayout();KeepOnScreen();Remember();
        }
        void ToggleWorkspace(){
            if(!WorkspacePage || confirmingExit)return;
            double initial=PanelWidth;
            bool wide=initial>=railThreshold;
            double next=prefs.Field.OtherWidth;
            if(next<326 || (next>=railThreshold)==wide)next=wide?Math.Min(prefs.Width,520):wideDefault;
            SetPanelWidth(next);
            Layout();
            FinishResize(initial);
        }
        void SetupWorkspace(){
            On("WorkspaceSize",ToggleWorkspace);
            On("EmptyAction",()=>{
                if(locked || page!=0)return;
                if(active==null || feed==null || feed.Issue!=null)OptionsSection("Logs");
                else if(ListView.Filtered){ListView.ClearFilters();ApplyList(true);}
                else Choose(2);
            });
            Tx("NavTitle").SetBinding(TextBlock.TextProperty,new Binding("Text"){Source=Tx("Subtitle")});
            var stack=F<StackPanel>("SectionLinks");
            var heading=CardLabel("SECTIONS",11,HintInk,true);
            heading.Margin=new Thickness(10,2,0,10);
            heading.SetResourceReference(TextBlock.ForegroundProperty,"HintInk");
            stack.Children.Add(heading);
            foreach(var group in groups){
                var row=new DockPanel();
                var icon=MenuIcon(group.Icon,group.Color,18);
                icon.Margin=new Thickness(0,0,10,0);row.Children.Add(icon);
                var title=CardLabel(group.Title,13,Surface("TextInk"),true);
                title.SetResourceReference(TextBlock.ForegroundProperty,"TextInk");
                row.Children.Add(title);
                var btn=new Button{Content=row,Tag=group,ToolTip=group.Hint,Height=38,Padding=new Thickness(9,5,6,5),
                    Margin=new Thickness(0,0,0,2),Style=(Style)win.FindResource("MenuChoice")};
                AutomationProperties.SetName(btn,group.Title);
                btn.Click+=delegate{
                    if(choosing || confirmingExit || installing || capturing>=0)return;
                    JumpTo(true);ChooseSection(group);
                };
                stack.Children.Add(btn);
            }
        }
        MenuGroup CurrentGroup(){
            string name=null;
            switch(page){
                case 2:name="Settings";break;
                case 6:name="My XP";break;
                case 7:name=farmTab==3?"Combat":farmTab==2?"Loot":"My XP";break;
                case 9:name="Loot";break;
                case 10:
                    if(InMenu)return tool.Query==""?section:null;
                    if(tool!=null && tool.Group!=null)return tool.Group;
                    if(tool==null)break;
                    if(tool.Title=="Shopping lists" || tool.Title=="Materials" || tool.Title=="Recipes" || tool.Title=="Ingredient tree" ||
                        tool.Title=="Make or buy" || tool.Title=="Combined list" || tool.Title=="XP planner" || tool.Title=="My collection")name="Crafting";
                    else if(tool.Title=="Inventory" || tool.Title=="Item search" || tool.Title=="Item details" || tool.Title=="Price book" ||
                        tool.Title=="Equipment" || tool.Title=="Recently viewed" || tool.Title=="Crafting profit")name="Items";
                    else if(tool.Title=="NPC details" || tool.Title=="Quest details" || tool.Title=="Search everything" ||
                        tool.Title=="NPCs" || tool.Title=="How to learn" || tool.Title=="Who likes this?")name="World Guide";
                    else if(tool.Title=="Windows" || tool.Title=="Alerts")name="Windows";
                    else if(adventurePages.Contains(tool.Title))name="Adventure";
                    break;
            }
            return groups.FirstOrDefault(g=>g.Title==name);
        }
        void LayoutWorkspace(){
            if(groups==null)return;
            Vis("WorkspaceSize",WorkspacePage && WorkWidth>=railThreshold);
            Vis("SectionRail",ShowRail);
            bool inline=WorkspacePage && PanelWidth>=486 && !InMenu && page!=6;
            Vis("PageHeading",!InMenu && !inline);
            Vis("NavTitle",inline);Vis("MenuTitle",InMenu);
            if(!WorkspacePage)return;
            bool wide=PanelWidth>=railThreshold;
            Tx("WorkspaceWord").Text=wide?"Compact":"Expand";
            var resize=Btn("WorkspaceSize");
            resize.ToolTip=wide?"Use a narrower layout":"Open a larger workspace with section navigation";
            AutomationProperties.SetName(resize,(string)resize.ToolTip);
            if(!ShowRail)return;
            var current=CurrentGroup();
            foreach(var button in F<StackPanel>("SectionLinks").Children.OfType<Button>()){
                bool here=button.Tag==current;
                button.SetResourceReference(Button.BackgroundProperty,here?"ButtonBrush":"TabBrush");
                AutomationProperties.SetItemStatus(button,here?"Current section":"");
            }
        }
        bool WorkspaceSearchKey(KeyEventArgs e){
            if(locked)return false;
            var box=page==10 && tool!=null && tool.Hint!=null?Box("ToolSearch"):
                page==9 && El("LootSearch").IsVisible?Box("LootQuery"):null;
            if(box==null)return false;
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){
                box.Focus();box.SelectAll();return true;
            }
            if(e.Key==Key.Escape && box.Text.Length>0 && (InMenu || box.IsKeyboardFocused)){
                box.Clear();return true;
            }
            return false;
        }
        void ChooseSection(MenuGroup group){
            if(changingShortcuts==null){prefs.Field.LastSection=group.Title;Remember();}
            section=group;DrawTool();
            if(LootRows.Children.Count>0)LootRows.Children[0].Focus();
        }
        void MoreActions(params Tuple<string,Action>[] commands){
            Button button=null;
            button=Chip("More  ▾",false,()=>{
                var menu=button.ContextMenu;
                menu.PlacementTarget=button;
                menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
                menu.IsOpen=true;
            });
            var options=commands.Where(c=>c!=null).ToArray();
            RightMenu(button,options);
            button.ToolTip=String.Join("   ·   ",options.Select(c=>c.Item1));
            LootActions.Children.Add(button);
        }
        void FavoritePages(){
            var stars=prefs.Field.StarPages.Where(destinations.ContainsKey).Select(k=>destinations[k]).ToList();
            if(stars.Count==0)return;
            bool more=tool.Folds.Contains("Favorites");
            var bar=new WrapPanel{Margin=new Thickness(0,0,0,5)};
            int max=PanelWidth<480?2:4;
            foreach(var link in stars.Take(more?stars.Count:max)){
                var button=Chip("★  "+link.Label,true,()=>ChooseLink(link));
                button.ToolTip=LinkTip(link);bar.Children.Add(button);
            }
            if(stars.Count>max)bar.Children.Add(Chip(more?"Show less":"+"+(stars.Count-max)+" more",false,()=>{
                if(!tool.Folds.Remove("Favorites"))tool.Folds.Add("Favorites");
                DrawTool(false);
            }));
            var scroller=new ScrollViewer{Content=bar,MaxHeight=122,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            LootSummary.Children.Add(scroller);
        }
        SearchHit firstGuideMatch;
        void GuideMatches(){
            string query=tool.Query;
            if(query.Length<2)return;
            var hits=Lookup().OrderByDescending(h=>String.Equals(h.Title,query,StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(h=>h.Title.StartsWith(query,StringComparison.OrdinalIgnoreCase))
                .ThenBy(h=>h.Title.Length).Take(5).ToList();
            if(hits.Count==0)return;
            firstGuideMatch=hits[0];
            Section("Game catalog");
            foreach(var h in hits.Take(4))
                LootRow(h.Title,h.Kind,"",()=>OpenGuideMatch(h),h.Item);
            if(hits.Count>4)LootRows.Children.Add(Chip("All catalog matches  ›",false,()=>Universal(query)));
        }
        void OpenGuideMatch(SearchHit hit){
            openingGroup=groups.First(g=>g.Title==(hit.Kind=="Item"?"Items":hit.Kind=="Recipe"?"Crafting":"World Guide"));
            try{hit.Open();}finally{openingGroup=null;}
        }
    }
}
