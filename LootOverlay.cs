using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        Window goalWindow;
        Border goalFrame;
        int goalRevision=-1;
        bool lastGoalTheme,targetInteractive;
        void SetTargetInput(bool enabled){
            if(floatWin==null || enabled==targetInteractive)return;
            var hwnd=new WindowInteropHelper(floatWin).Handle;
            if(hwnd==IntPtr.Zero)return;
            int style=GetStyle(hwnd,-20);
            PutStyle(hwnd,-20,enabled?style&~0x20:style|0x20);
            floatWin.IsHitTestVisible=targetInteractive=enabled;
        }
        void DrawTargetLoot(string mob){
            if(!prefs.TargetLoot || active==null || mob==null)return;
            var rows=active.Loot.Entries.Where(x=>x.Verified && x.Pickup && x.Mob.Equals(mob,StringComparison.OrdinalIgnoreCase)).ToList();
            if(rows.Count==0)return;
            string area=active.Hunt.Area;
            bool local=area.Length>0 && rows.Any(x=>x.Area==area);
            if(local)rows=rows.Where(x=>x.Area==area).ToList();
            var body=new StackPanel();
            body.Children.Add(new Border{Height=1,Background=Surface("Separator"),Margin=new Thickness(0,8,0,6)});
            var title=new DockPanel();
            var count=CardLabel(Num(rows.Select(x=>x.Source).Distinct().Count())+" looted",12,gold,true);
            DockPanel.SetDock(count,Dock.Right);title.Children.Add(count);
            title.Children.Add(CardLabel(mob+"  ·  "+(local?area:"All areas"),12,HintInk,true));body.Children.Add(title);
            foreach(var group in rows.GroupBy(x=>x.Type).OrderByDescending(g=>g.Select(x=>x.Source).Distinct().Count()).ThenByDescending(g=>g.Sum(x=>(long)x.Quantity)).Take(3)){
                var item=group.Last();
                var line=new DockPanel{Margin=new Thickness(0,4,0,0)};
                line.Children.Add(ItemArt(LootItem.Find(item.Type),21));
                RightCell(line,CardLabel("×"+Num(group.Sum(x=>(long)x.Quantity)),12.5,gold,true),56);
                line.Children.Add(CardLabel(item.Name,12.5,Surface("TextInk"),false));
                ItemTip(line,item.Type,item.Name,item.Flags);body.Children.Add(line);
            }
            var link=CardLabel("Hold Alt to inspect   ·   View loot history  ›",12,gold,true);
            link.Cursor=Cursors.Hand;link.Margin=new Thickness(0,6,0,0);
            link.MouseLeftButtonUp+=delegate{
                if(locked || confirmingExit || installing || (page!=0 && page!=9))return;
                if(win.WindowState==WindowState.Minimized)SetTrackerHidden(false);
                OpenLoot(rows[0].Mob);
                if(local){lootArea=area;DrawLoot(true);}
                win.Activate();
            };
            body.Children.Add(link);floatBody.Children.Add(body);
        }
        void HideLootGoals(){
            prefs.ShowLootGoals=false;goalWindow.Hide();Remember();
            if(page==9 && !goalEditing)DrawLoot(false);
        }
        void GoalLock(){
            if(goalWindow==null)return;
            var hwnd=new WindowInteropHelper(goalWindow).Handle;
            if(hwnd==IntPtr.Zero)return;
            int style=GetStyle(hwnd,-20)|0x08000080;
            bool pass=locked || prefs.Field.Window("Loot goals").Pass;
            PutStyle(hwnd,-20,pass?style|0x20:style&~0x20);goalFrame.IsHitTestVisible=!pass;
        }
        void PlaceGoals(){
            if(goalWindow==null || testing)return;
            var src=PresentationSource.FromVisual(win);if(src==null)return;
            var dpi=src.CompositionTarget.TransformToDevice;
            double x=IsCoordinate(prefs.LootLeft)?prefs.LootLeft:win.Left-268;
            double y=IsCoordinate(prefs.LootTop)?prefs.LootTop:win.Top+200;
            double w=Math.Max(250,goalWindow.ActualWidth),h=Math.Max(65,goalWindow.ActualHeight);
            var bounds=Forms.Screen.FromRectangle(new System.Drawing.Rectangle((int)(x*dpi.M11),(int)(y*dpi.M22),(int)(w*dpi.M11),(int)(h*dpi.M22))).WorkingArea;
            goalWindow.Left=Math.Max(bounds.Left/dpi.M11,Math.Min(x,bounds.Right/dpi.M11-w));
            goalWindow.Top=Math.Max(bounds.Top/dpi.M22,Math.Min(y,bounds.Bottom/dpi.M22-h));
        }
        void CreateGoalWindow(){
            goalFrame=new Border{Width=250,BorderThickness=new Thickness(1),Padding=new Thickness(10,5,10,10)};
            goalWindow=new Window{Title="Gorgon Loot Goals",Content=goalFrame,WindowStyle=WindowStyle.None,AllowsTransparency=true,
                Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual,
                SizeToContent=SizeToContent.WidthAndHeight,ShowInTaskbar=false,ShowActivated=false,FontFamily=sans};
            goalWindow.SourceInitialized+=delegate{GoalLock();};
            goalWindow.SizeChanged+=delegate{PlaceGoals();};
            goalWindow.Closing+=(sender,e)=>{if(!closed){e.Cancel=true;win.Dispatcher.BeginInvoke(new Action(HideLootGoals));}};
        }
        void DrawGoalWindow(){
            ApplyFloatingStyle(goalFrame);
            double scale=prefs.Field.Window("Loot goals").Scale/100.0;
            goalFrame.LayoutTransform=new ScaleTransform(scale,scale);
            var body=new StackPanel();
            var header=new DockPanel{Height=27};
            var close=new Button{Style=(Style)win.FindResource("Icon"),Content="\uE8BB",FontSize=11,Width=23,Height=23,Foreground=HintInk,
                ToolTip="Hide overlay · Reopen under Loot → Wishlist",Focusable=false};
            close.Click+=delegate{HideLootGoals();};DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
            var title=CardLabel("Loot goals",14,gold,true);title.FontFamily=gorgon?serif:sans;title.Cursor=Cursors.SizeAll;
            title.MouseLeftButtonDown+=delegate{
                if(!locked && Mouse.LeftButton==MouseButtonState.Pressed){
                    goalWindow.DragMove();SnapHost(goalWindow);prefs.LootLeft=goalWindow.Left;prefs.LootTop=goalWindow.Top;PlaceGoals();Remember();
                }
            };
            header.Children.Add(title);body.Children.Add(header);
            var list=new StackPanel();
            foreach(var goal in MyGoals()){
                var progress=GoalProgress(goal);
                var row=new DockPanel{Margin=new Thickness(0,6,0,0)};
                row.Children.Add(ItemArt(LootItem.Find(goal.Type),30));
                var desc=new StackPanel();
                var label=new DockPanel();
                var amount=CardLabel(Num(progress.Amount)+" / "+Num(goal.Amount),12,green,true);
                DockPanel.SetDock(amount,Dock.Right);label.Children.Add(amount);
                label.Children.Add(CardLabel(goal.Name,12.5,Surface("TextInk"),true));
                desc.Children.Add(label);
                desc.Children.Add(CardLabel(progress.Label,11,HintInk,false));
                var track=new Grid{Height=3,Margin=new Thickness(0,4,0,1),Background=Surface("TrackBrush")};
                double share=Math.Min(1,progress.Amount/(double)goal.Amount);
                track.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(share,GridUnitType.Star)});
                track.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-share,GridUnitType.Star)});
                track.Children.Add(new Border{Background=green});desc.Children.Add(track);
                row.Children.Add(desc);ItemTip(row,goal.Type,goal.Name);list.Children.Add(row);
            }
            var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=260};
            scroll.Resources=win.Resources;body.Children.Add(scroll);
            goalFrame.Child=body;goalRevision=feed.Data.LootRevision;lastGoalTheme=gorgon;
        }
        void UpdateGoalWindow(){
            if(allHidden || choosing || active==null || feed==null || !prefs.ShowLootGoals || !MyGoals().Any()){
                if(goalWindow!=null && goalWindow.IsVisible)goalWindow.Hide();
                return;
            }
            if(goalWindow==null)CreateGoalWindow();
            var option=prefs.Field.Window("Loot goals");
            goalWindow.Topmost=prefs.OnTop;goalWindow.Opacity=option.Alpha/100.0;
            if(goalRevision!=feed.Data.LootRevision || gorgon!=lastGoalTheme || goalFrame.LayoutTransform.Value.M11!=option.Scale/100.0)DrawGoalWindow();
            if(!goalWindow.IsVisible){PlaceGoals();goalWindow.Show();}
        }
    }
}
