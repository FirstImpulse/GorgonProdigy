using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        sealed class ToolPage {
            internal string Title,Hint,Query="";
            internal Action Draw;
            internal int Index;
            internal double Scroll;
        }
        readonly Stack<ToolPage> pages=new Stack<ToolPage>();
        ToolPage tool;
        bool movingTool;
        readonly List<Func<bool>> numberChecks=new List<Func<bool>>();
        GearReport storage;
        int storageRead;
        string storageStatus;
        void SetupTools(){
            if(!prefs.Field.Windows.Any(w=>w.Name=="Loot goals")){
                var option=prefs.Field.Window("Loot goals");option.Scale=prefs.Scale;option.Alpha=prefs.CombatAlpha;
            }
            if(!prefs.Field.Windows.Any(w=>w.Name=="Target XP"))prefs.Field.Window("Target XP").Scale=prefs.Scale;
            On("OpenTools",()=>OpenTools());On("ToolsHome",()=>OpenTools());
            On("ClearTool",()=>{Box("ToolSearch").Clear();Box("ToolSearch").Focus();});
            Box("ToolSearch").TextChanged+=delegate{
                if(page!=10 || movingTool || tool==null)return;
                tool.Query=Box("ToolSearch").Text.Trim();tool.Index=0;DrawTool();
            };
        }
        void ResetTools(){
            storage=null;storageRead++;pages.Clear();tool=null;
            ResetFields();
            if(page==10)OpenTools();
        }
        void OpenTools(bool search=false){
            pages.Clear();tool=null;
            Panel(10);Navigate("Tools",ToolsHome);
            if(search){ItemSearch();Box("ToolSearch").Focus();}
            if(!testing && active!=null)ReadInventory();
        }
        async void ReadInventory(){
            if(feed==null || active==null)return;
            int id=++storageRead;string folder=feed.Folder;
            var player=active;
            storageStatus="Reading storage…";
            GearReport result=null;string error=null;
            try{result=await System.Threading.Tasks.Task.Run(()=>GearReport.Latest(folder,player));}
            catch(Exception){error="Couldn’t read storage. Try exporting the report again.";}
            if(id!=storageRead || closed || player!=active)return;
            storage=result;storageStatus=error;
            if(page==10 && tool!=null && inventoryPages.Contains(tool.Title)){
                if(tool.Title=="Compare gear")return;
                DrawTool(false);
            }
        }
        readonly string[] inventoryPages={"Item search","Equipment","Materials","Item details","Shopping lists","Choose material"};
        string StorageLabel {get{return storage==null?storageStatus??"Owned quantities unknown. Export a storage JSON report in the game’s VIP panel.":
            "Storage snapshot  ·  "+storage.At.ToString("MMM d, yyyy  HH:mm",US);}}
        void Navigate(string title,Action draw,string hint=null){
            if(tool!=null){
                tool.Scroll=F<ScrollViewer>("ToolScroll").VerticalOffset;pages.Push(tool);
            }
            ShowTool(new ToolPage{Title=title,Draw=draw,Hint=hint});
        }
        void ShowTool(ToolPage next){
            tool=next;movingTool=true;Box("ToolSearch").Text=tool.Query;movingTool=false;
            DrawTool();F<ScrollViewer>("ToolScroll").ScrollToVerticalOffset(tool.Scroll);
        }
        bool ToolBack(){
            if(pages.Count==0){tool=null;return false;}
            ShowTool(pages.Pop());return true;
        }
        void DrawTool(bool top=true){
            if(page!=10 || tool==null)return;
            Tx("Subtitle").Text=tool.Title;Vis("ToolsHome",pages.Count>0);
            Btn("Back").ToolTip=pages.Count==0?"Back to tracker":"Back to "+pages.Peek().Title;
            LootActions.Children.Clear();LootRows.Children.Clear();LootSummary.Children.Clear();Foot("");
            numberChecks.Clear();
            Vis("ToolSearchBar",tool.Hint!=null);
            Tx("ToolHint").Text=tool.Query==""?tool.Hint:"";
            if(top){F<ScrollViewer>("ToolScroll").ScrollToTop();F<ScrollViewer>("Secondary").ScrollToTop();}
            tool.Draw();
        }
        void Foot(string message){Tx("ToolNote").Text=message;}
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
            box.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;apply();}};
            var set=Chip(button,true,apply);DockPanel.SetDock(set,Dock.Right);row.Children.Add(set);
            DockPanel.SetDock(box,Dock.Right);row.Children.Add(box);
            var title=LootLine(label,13,Surface("TextInk"));title.VerticalAlignment=VerticalAlignment.Center;
            row.Children.Add(title);LootRows.Children.Add(row);
        }
        void ToolsHome(){
            var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            Action<string,string,Action> tile=(label,sub,action)=>{
                var block=new StackPanel();
                block.Children.Add(LootLine(label,14,gold,true));
                var detail=LootLine(sub,12,HintInk);detail.Margin=new Thickness(0,4,0,0);block.Children.Add(detail);
                var btn=new Button{Content=block,Background=Surface("CardBrush"),Margin=new Thickness(2),
                    Padding=new Thickness(10,9,8,10),HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Top};
                btn.Click+=delegate{action();};grid.Children.Add(btn);
            };
            LootAction("Item search",true,ItemSearch);LootAction("Recipes",false,RecipeSearch);
            LootAction("Wishlist",false,()=>{OpenLoot();LootHome(3);});
            tile("Farm planner","Find mobs and estimate time",Planner);
            tile("Area guide","Explore past visits",Areas);
            tile("Bestiary","Kills, XP and drops",Bestiary);
            tile("Trends","Records and routes",Trends);
            tile("Shopping lists","Check materials on hand",Shopping);
            tile("Equipment","Compare stored gear",Equipment);
            tile("Windows","Dashboard, ticker and more",WindowsPage);
            tile("Alerts","Create custom rules",AlertsPage);
            LootRows.Children.Add(grid);
            Foot("Item search   "+KeyLabel(bindings[13])+(prefs.Width<382?"\n":"      ·      ")+"Dashboard   "+KeyLabel(bindings[10]));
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
            goalRevision=-1;Remember();
        }
        static string ItemName(int id){string name=BaseName(id);return name==""?"Item #"+id:name;}
    }
}
