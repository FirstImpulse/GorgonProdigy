using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        sealed class ToolPage {
            internal string Title,Caption,Hint,Browser,Query="";
            internal Action Draw,Dismiss;
            internal MenuGroup Group;
            internal readonly HashSet<string> Folds=new HashSet<string>();
            internal int Index;
            internal double Scroll;
        }
        readonly Stack<ToolPage> pages=new Stack<ToolPage>();
        ToolPage tool;
        bool movingTool;
        readonly List<Func<bool>> numberChecks=new List<Func<bool>>();
        GearReport storage;
        int storageRead;
        int storageRevision;
        long nextStorageCheck;
        bool readingStorage;
        string storageStamp;
        string storageStatus;
        void SetupTools(){
            SetupNavigation();SetupWorkspace();
            if(!testing)System.Threading.Tasks.Task.Run(()=>Discovery.Data);
            if(!prefs.Field.Windows.Any(w=>w.Name=="Loot goals")){
                var option=prefs.Field.Window("Loot goals");option.Scale=prefs.Scale;option.Alpha=prefs.CombatAlpha;
            }
            if(!prefs.Field.Windows.Any(w=>w.Name=="Target XP"))prefs.Field.Window("Target XP").Scale=prefs.Scale;
            On("OpenTools",()=>OpenTools(false,true));
            On("ToolsHome",()=>JumpTo(true));
            On("ToTracker",()=>JumpTo(false));
            On("ClearTool",()=>{Box("ToolSearch").Clear();Box("ToolSearch").Focus();});
            Box("ToolSearch").TextChanged+=delegate{
                if(page!=10 || movingTool || tool==null)return;
                tool.Query=Box("ToolSearch").Text.Trim();tool.Index=0;DrawTool();
            };
        }
        void ResetTools(){
            storage=null;storageRead++;storageStatus=null;ClearMenu();browsers.Clear();journalViews.Clear();
            removals.Clear();ShowUndo();
            storageStamp=null;readingStorage=false;nextStorageCheck=0;storageRevision++;
            ResetFields();
            if(page==10)OpenTools();
        }
        void OpenTools(bool search=false,bool resume=false){
            ClearMenu();Panel(10);
            if(resume && prefs.Field.ResumeSection)section=groups.FirstOrDefault(x=>x.Title==prefs.Field.LastSection);
            Navigate("Menu",ToolsHome,"Search tools, items, recipes, NPCs…");
            if(search){ItemSearch();Box("ToolSearch").Focus();}
        }
        void ReadInventory(){ReadInventory(false);}
        async void ReadInventory(bool poll){
            if(feed==null || active==null)return;
            int id=++storageRead;string folder=feed.Folder;
            var player=active;
            readingStorage=true;
            if(!poll)storageStatus="Reading storage…";
            GearReport result=null;string error=null;
            string previous=storageStamp,stamp=null;
            try{result=await System.Threading.Tasks.Task.Run(()=>{
                stamp=GearReport.Stamp(folder,player);
                return poll && stamp==previous?null:GearReport.Latest(folder,player);
            });}
            catch(Exception){error="Couldn’t read storage. Try exporting the report again.";}
            if(id!=storageRead || closed || player!=active)return;
            readingStorage=false;
            if(poll && (error!=null || stamp==previous))return;
            storageStamp=error==null?stamp:null;
            storage=result;storageStatus=error;storageRevision++;
            if(page==10 && tool!=null && inventoryPages.Contains(tool.Title)){
                if(tool.Title=="Compare gear")return;
                if(numberChecks.Count>0 && F<ScrollViewer>("ToolScroll").IsKeyboardFocusWithin && !AcceptNumbers())return;
                DrawTool(false);
            }
        }
        readonly string[] inventoryPages={"Trip planner","Account inventory","Chat alerts","Diagnostics","Item search","Equipment","Materials","Item details","Shopping lists","Choose material",
            "Recipes","Use an ingredient","Combined list","Ingredient tree","Recently viewed",CraftWindow,
            "My quests","Work orders","Order details","NPC favor","Friendship","Zone assistant","To Do","Local supplies","NPC details",
            "Inventory","Find a gift","Gift ideas","Make or buy","Where to gather","XP planner"};
        string StorageLabel {get{return storage==null?storageStatus??"Owned quantities unknown. Export a storage JSON report in the game’s VIP panel.":
            StockAge;}}
        void Navigate(string title,Action draw,string hint=null){
            if(page!=10){ClearMenu();Panel(10);}
            if(tool!=null){
                tool.Scroll=F<ScrollViewer>("ToolScroll").VerticalOffset;pages.Push(tool);
            }
            ShowTool(new ToolPage{Title=title,Draw=draw,Hint=hint,Group=openingGroup??(tool!=null && !InMenu?tool.Group:section)});
        }
        void ShowTool(ToolPage next){
            tool=next;movingTool=true;Box("ToolSearch").Text=tool.Query;movingTool=false;
            if(!testing && active!=null && !inventoryRequested && inventoryPages.Contains(tool.Title)){
                inventoryRequested=true;ReadInventory();
            }
            DrawTool();F<ScrollViewer>("ToolScroll").ScrollToVerticalOffset(tool.Scroll);
            if(tool.Title=="Item search")Box("ToolSearch").Focus();
        }
        bool ToolBack(){
            if(MenuBack())return true;
            if(tool!=null && tool.Dismiss!=null){tool.Dismiss();return true;}
            RememberBrowser();
            if(pages.Count==0){tool=null;return false;}
            ShowTool(pages.Pop());return true;
        }
        void DrawTool(bool top=true){
            if(page!=10 || tool==null)return;
            Tx("Subtitle").Text=tool.Caption??tool.Title;NavigationBar();
            if(toolResize!=null)toolResize.Visibility=InMenu?Visibility.Collapsed:Visibility.Visible;
            Vis("ClearTool",tool.Query.Length>0);
            SizeMenu(SystemParameters.WorkArea.Height*100/prefs.Scale);
            Btn("Back").ToolTip=pages.Count==0?"Back to tracker":"Back to "+(pages.Peek().Caption??pages.Peek().Title);
            LootActions.Children.Clear();LootRows.Children.Clear();LootSummary.Children.Clear();Foot("");
            numberChecks.Clear();adventureClocks.Clear();
            Vis("ToolSearchBar",tool.Hint!=null);
            Tx("ToolHint").Text=tool.Query==""?tool.Hint:"";
            if(top){F<ScrollViewer>("ToolScroll").ScrollToTop();F<ScrollViewer>("Secondary").ScrollToTop();}
            tool.Draw();
        }
        void Foot(string message){Vis("ToolNote",!String.IsNullOrEmpty(message));Tx("ToolNote").Text=message;}
        bool MatchesTool(string text){
            return tool.Query.Length==0 || (text??"").IndexOf(tool.Query,StringComparison.OrdinalIgnoreCase)>=0;
        }
        void ToolList<T>(IEnumerable<T> rows,Action<T> render,string empty="No matches. Try another search."){
            int size=20;
            var items=rows.ToList();
            if(items.Count==0){LootMessage(empty);return;}
            tool.Index=Math.Min(tool.Index,(items.Count-1)/size);
            foreach(var item in items.Skip(tool.Index*size).Take(size))render(item);
            if(items.Count<=size)return;
            var nav=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
            if(tool.Index>0)nav.Children.Add(Chip("‹ Previous",false,()=>{tool.Index--;DrawTool();}));
            nav.Children.Add(CardLabel("  "+(tool.Index+1)+" / "+((items.Count+size-1)/size)+"   ",12,HintInk,true));
            if((tool.Index+1)*size<items.Count)nav.Children.Add(Chip("Next ›",false,()=>{tool.Index++;DrawTool();}));
            LootRows.Children.Add(nav);
        }
        void Section(string name){
            var header=LootLine(name,13,gold,true);header.Margin=new Thickness(1,8,0,5);LootRows.Children.Add(header);
        }
        void Detail(string text,Brush ink=null){
            var row=LootLine(text,12.5,ink??Surface("SoftInk"));row.Margin=new Thickness(1,1,0,5);LootRows.Children.Add(row);
        }
        bool AcceptNumbers(){return numberChecks.All(check=>check());}
        void ToolNumber(string label,int current,int min,int max,Action<int> accept,string button="Set",bool deferred=false){
            var row=new DockPanel{Margin=new Thickness(0,2,0,7)};
            var box=new TextBox{Text=current.ToString(),Width=83,MaxLength=9,Padding=new Thickness(5,3,5,3),Margin=new Thickness(6,1,6,1)};
            Func<bool> validate=()=>{
                int n;if(!int.TryParse(box.Text,out n) || n<min || n>max){
                    Foot("Enter a number from "+Num(min)+" to "+Num(max)+".");box.Focus();box.SelectAll();return false;
                }
                if(deferred)accept(n);
                return true;
            };
            if(deferred)numberChecks.Add(validate);
            Action apply=()=>{
                if(deferred){if(AcceptNumbers())DrawTool(false);}
                else if(validate())accept(int.Parse(box.Text));
            };
            if(button!=null){
                box.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;apply();}};
                var set=Chip(button,true,apply);DockPanel.SetDock(set,Dock.Right);row.Children.Add(set);
            }
            DockPanel.SetDock(box,Dock.Right);row.Children.Add(box);
            var title=LootLine(label,13,Surface("TextInk"));title.VerticalAlignment=VerticalAlignment.Center;
            row.Children.Add(title);LootRows.Children.Add(row);
        }
        bool HasPlayer(){
            if(active!=null)return true;
            LootMessage("Waiting for a character login in ChatLogs.");return false;
        }
        void Wish(int id,long amount){
            if(active==null || id<=0 || amount<=0)return;
            var goal=MyGoals().FirstOrDefault(x=>x.Type==id);
            if(goal==null){
                goal=new LootGoal{Player=active.Key,Type=id,Name=ItemName(id),After=active.Loot.Last};
                prefs.LootGoals.Add(goal);
            }
            goal.Amount=(int)Math.Min(int.MaxValue,Math.Max(goal.Amount,active.Loot.Count(goal)+amount));
            InvalidateGoals();goalRevision=-1;Remember();
        }
        static string ItemName(int id){string name=BaseName(id);return name==""?"Item #"+id:name;}
    }
}
