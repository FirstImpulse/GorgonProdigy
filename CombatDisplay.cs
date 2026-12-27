using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms=System.Windows.Forms;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        const double CombatWidth=306;
        Window combatWin;
        Border combatFrame;
        StackPanel combatBody;
        TextBlock combatIdle,combatCount,combatXP,combatTitle;
        Border combatLine;
        Button combatClose;
        readonly List<CombatRow> combatRows=new List<CombatRow>();
        long combatSecond=-1;
        int combatRevision=-1;
        bool combatDragging;

        // Keep the controls alive between ticks, including the tooltip under the mouse.
        sealed class CombatRow {
            public readonly StackPanel Body=new StackPanel{Background=Brushes.Transparent,Margin=new Thickness(0,4,0,5)};
            readonly Path mark=new Path{Width=15,Height=15,Stretch=Stretch.Uniform,StrokeThickness=1.45,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Margin=new Thickness(0,0,7,0)};
            readonly TextBlock name=CardLabel("",12.5,Ink("EFF3FA"),true),level=CardLabel("",11,dim,false),
                xp=CardLabel("",12,green,true),seconds=CardLabel("",13,Brushes.White,true);
            readonly ScaleTransform scale=new ScaleTransform(1,1);
            readonly Border bed;
            readonly Border fill=new Border{CornerRadius=new CornerRadius(2)};
            static readonly Brush[] urgency=TimerColors();
            static Brush[] TimerColors(){
                var result=new Brush[61];
                for(int i=0;i<=60;i++){
                    double f=Math.Min(1,i/15d),g=Math.Min(1,Math.Max(0,i-15)/15d);
                    var brush=new SolidColorBrush(Color.FromRgb((byte)(255-142*g),(byte)(110+95*f+12*g),(byte)(100+71*g)));
                    brush.Freeze();result[i]=brush;
                }
                return result;
            }
            public CombatRow(){
                var line=new DockPanel{Height=19};
                RightCell(line,seconds,40);
                RightCell(line,xp,64);
                line.Children.Add(mark);
                var title=new DockPanel();
                level.Margin=new Thickness(4,0,0,0);DockPanel.SetDock(level,Dock.Right);
                title.Children.Add(level);title.Children.Add(name);
                line.Children.Add(title);Body.Children.Add(line);
                fill.RenderTransform=scale;
                bed=new Border{Height=3,CornerRadius=new CornerRadius(2),Background=Ink("344054"),
                    Margin=new Thickness(0,4,0,0),Child=fill};
                Body.Children.Add(bed);
            }
            public void StyleRow(Overlay host){
                name.FontFamily=host.gorgon?serif:sans;
                name.FontWeight=host.gorgon?FontWeights.Normal:FontWeights.SemiBold;
                name.FontSize=host.gorgon?13:12.5;
                name.Foreground=host.Surface("TextInk");level.Foreground=host.HintInk;
                bed.Background=host.Surface("TrackBrush");
                bed.CornerRadius=fill.CornerRadius=new CornerRadius(host.gorgon?0:2);
            }
            public void Show(CombatActivity row,long now,Character player) {
                if(name.Text!=row.Skill){
                    name.Text=row.Skill;
                    string rgb;mark.Data=Geometry.Parse(Symbol(row.Skill,out rgb));
                    mark.Stroke=Ink(rgb);
                }
                int remaining=row.Remaining(now);
                bool expired=remaining==0 && row.Used!=0;
                Body.Background=expired?Ink("45A53C24"):Brushes.Transparent;
                level.Text=player==null?"— [—]":player.Levels(row.Skill).Text;
                xp.Text=row.XP>0?"+"+Short(row.XP):"—";
                xp.Foreground=row.XP>0?green:faint;
                bed.Visibility=row.Used==0?Visibility.Collapsed:Visibility.Visible;
                seconds.FontSize=row.Used==0?11:13;
                seconds.Margin=new Thickness(row.Used==0?6:0,0,0,0);
                if(row.Used==0){
                    seconds.Text="XP only";seconds.Foreground=level.Foreground;
                    Body.ToolTip=row.Skill+"  "+level.Text+"\n"+Num(row.XP)+" XP in the last minute. No logged ability use for a timer.";
                    return;
                }
                seconds.Text=expired?"Ended":remaining+"s";
                if(expired)seconds.FontSize=11;
                seconds.Foreground=remaining<=30?urgency[remaining]:name.Foreground;
                fill.Background=urgency[remaining];
                scale.ScaleX=remaining/60d;
                string hint=row.Skill+"  "+level.Text+"\nLast use · "+row.Ability+" at "+
                    new DateTime(row.Used*TimeSpan.TicksPerSecond).ToString("HH:mm:ss")+
                    "\n"+Num(row.XP)+" XP logged for this skill in the last 60 seconds.";
                if(hint!=Body.ToolTip as string)Body.ToolTip=hint;
            }
        }
        void HideCombat(){
            prefs.ShowCombatClock=false;
            F<CheckBox>("ShowCombat").IsChecked=false;
            if(combatWin!=null)combatWin.Hide();
            Remember();
        }
        void CombatLock(){
            if(combatWin==null)return;
            var hwnd=new WindowInteropHelper(combatWin).Handle;
            if(hwnd==IntPtr.Zero)return;
            int style=GetStyle(hwnd,-20)|0x08000080; // tool window, no keyboard focus
            var option=prefs.Field.Window("Combat timer");
            bool pass=locked || option.Pass;
            PutStyle(hwnd,-20,pass?style|0x20:style&~0x20);
            combatFrame.IsHitTestVisible=!pass;
            combatFrame.LayoutTransform=new ScaleTransform(option.Scale/100.0,option.Scale/100.0);
        }
        void PlaceCombat(bool initial){
            if(testing || combatDragging)return;
            var src=PresentationSource.FromVisual(win);
            if(src==null)return;
            var dpi=src.CompositionTarget.TransformToDevice;
            double x=initial?prefs.CombatLeft:combatWin.Left,y=initial?prefs.CombatTop:combatWin.Top;
            double width=CombatWidth*prefs.Field.Window("Combat timer").Scale/100.0;
            if(!IsCoordinate(x) || !IsCoordinate(y)){
                var screen=Forms.Screen.FromHandle(handle).WorkingArea;
                x=win.Left-width-10;
                if(x<screen.Left/dpi.M11)x=win.Left+win.ActualWidth+10;
                y=win.Top;
            }
            double height=Math.Max(52,combatWin.ActualHeight);
            var area=Forms.Screen.FromRectangle(new System.Drawing.Rectangle((int)(x*dpi.M11),(int)(y*dpi.M22),
                (int)(width*dpi.M11),(int)(height*dpi.M22))).WorkingArea;
            combatWin.Left=Math.Max(area.Left/dpi.M11,Math.Min(x,area.Right/dpi.M11-width));
            combatWin.Top=Math.Max(area.Top/dpi.M22,Math.Min(y,area.Bottom/dpi.M22-height));
        }
        static bool IsCoordinate(double n){return !double.IsNaN(n) && Math.Abs(n)<100000;}
        void EnsureCombat(){
            if(combatWin!=null)return;
            var layout=new StackPanel();
            var header=new DockPanel{Height=29};
            combatClose=new Button{Style=(Style)win.FindResource("Icon"),Content="\uE8BB",FontSize=11,Width=24,Height=24,
                ToolTip="Hide Combat XP · Reopen in Settings",Focusable=false};
            combatClose.Click+=delegate{HideCombat();};
            DockPanel.SetDock(combatClose,Dock.Right);header.Children.Add(combatClose);
            var drag=new DockPanel{Background=Brushes.Transparent,Cursor=Cursors.SizeAll,
                ToolTip="Drag to move. Each skill lasts 60 seconds from its last logged ability use.\nXP shows actual gains over the last minute."};
            drag.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                if(locked || e.LeftButton!=MouseButtonState.Pressed)return;
                e.Handled=true;combatDragging=true;
                try{combatWin.DragMove();}finally{combatDragging=false;}
                SnapHost(combatWin);PlaceCombat(false);prefs.CombatLeft=combatWin.Left;prefs.CombatTop=combatWin.Top;Remember();
            };
            drag.Children.Add(new Path{Data=Geometry.Parse("M1,1 H2 M6,1 H7 M1,6 H2 M6,6 H7 M1,11 H2 M6,11 H7"),Stroke=faint,
                StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                Margin=new Thickness(1,0,11,0),VerticalAlignment=VerticalAlignment.Center});
            combatTitle=CardLabel("COMBAT XP",11.5,gold,true);drag.Children.Add(combatTitle);
            combatCount=CardLabel("",11,dim,true);combatCount.Margin=new Thickness(9,0,0,0);
            drag.Children.Add(combatCount);
            combatXP=CardLabel("XP · 60s",11,dim,true);combatXP.TextAlignment=TextAlignment.Right;
            combatXP.Margin=new Thickness(0,0,16,0);drag.Children.Add(combatXP);
            header.Children.Add(drag);layout.Children.Add(header);
            combatLine=new Border{Height=1,Margin=new Thickness(0,0,0,2)};
            layout.Children.Add(combatLine);
            combatIdle=CardLabel("",12,dim,false);combatIdle.Margin=new Thickness(0,4,0,3);layout.Children.Add(combatIdle);
            combatBody=new StackPanel();
            layout.Children.Add(new ScrollViewer{Content=combatBody,MaxHeight=280,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false});
            combatFrame=new Border{Child=layout,Width=CombatWidth,Padding=new Thickness(12,3,12,6),UseLayoutRounding=true,
                SnapsToDevicePixels=true,CornerRadius=new CornerRadius(10),Background=Ink("F3181E2A"),
                BorderBrush=Ink("566377"),BorderThickness=new Thickness(1)};
            TextOptions.SetTextFormattingMode(combatFrame,TextFormattingMode.Display);
            ApplyFloatingStyle(combatFrame);StyleCombat();
            combatWin=new Window{Title="Gorgon Combat XP",Content=combatFrame,Opacity=CombatOpacity,WindowStyle=WindowStyle.None,AllowsTransparency=true,
                Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual,
                SizeToContent=SizeToContent.WidthAndHeight,Topmost=prefs.OnTop,ShowInTaskbar=false,ShowActivated=false,FontFamily=new FontFamily("Segoe UI")};
            combatWin.SourceInitialized+=delegate{CombatLock();};
            combatWin.SizeChanged+=delegate{PlaceCombat(false);};
            combatWin.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){
                if(!closed){e.Cancel=true;win.Dispatcher.BeginInvoke(new Action(HideCombat));}
            };
        }
        void StyleCombat(){
            combatTitle.FontFamily=gorgon?serif:sans;
            combatTitle.Text=gorgon?"Combat XP":"COMBAT XP";
            combatTitle.FontSize=gorgon?14:11.5;
            combatTitle.FontWeight=gorgon?FontWeights.Normal:FontWeights.SemiBold;
            combatLine.Background=Surface("Separator");
            combatCount.Foreground=combatXP.Foreground=combatIdle.Foreground=HintInk;
            combatClose.Foreground=HintInk;
            foreach(var row in combatRows)row.StyleRow(this);
            combatSecond=-1;
        }
        void DrawCombat(List<CombatActivity> rows,long now,string idle){
            combatCount.Text=rows.Count>0?rows.Count+(rows.Exists(r=>r.Used==0 || r.Remaining(now)==0)?" recent":" active"):"";
            combatXP.Visibility=rows.Count>0?Visibility.Visible:Visibility.Collapsed;
            combatIdle.Visibility=rows.Count>0?Visibility.Collapsed:Visibility.Visible;
            combatIdle.Text=idle;
            while(combatRows.Count<rows.Count){
                var view=new CombatRow();view.StyleRow(this);combatRows.Add(view);combatBody.Children.Add(view.Body);
            }
            for(int i=0;i<combatRows.Count;i++){
                combatRows[i].Body.Visibility=i<rows.Count?Visibility.Visible:Visibility.Collapsed;
                if(i<rows.Count)combatRows[i].Show(rows[i],now,active);
            }
        }
        void TickCombat(){
            if(closed)return;
            if(allHidden || !prefs.ShowCombatClock || choosing){
                if(combatWin!=null && combatWin.IsVisible)combatWin.Hide();
                return;
            }
            EnsureCombat();
            long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            var ledger=feed==null?null:feed.Data;
            int revision=ledger==null?-1:ledger.Clock.Revision;
            if(combatWin.IsVisible && combatSecond==now && combatRevision==revision)return;
            combatSecond=now;combatRevision=revision;
            combatWin.Topmost=prefs.OnTop;
            string status=loading?"Reading chat logs…":feed==null || feed.Issue!=null?"Waiting for the chat log":
                !ledger.Online?"Waiting for login":ledger.HasCombat?"Use a combat ability to start a timer":"Waiting for skill XP or an ability";
            var rows=ledger==null?new List<CombatActivity>():ledger.Clock.Active(now,!ledger.HasCombat,s=>prefs.ShowExpired && ReminderClock.Watches(prefs,s));
            int cue=reminders.Check(prefs,rows,now);
            if(cue>0)Chime(cue==5);
            bool pulse=prefs.PulseTimer && rows.Exists(r=>r.Used>0 && r.Remaining(now)>0 && r.Remaining(now)<=5 && ReminderClock.Watches(prefs,r.Skill));
            if(pulse && now%2==1)combatFrame.BorderBrush=loss;
            else if(combatFrame.BorderBrush==loss)ApplyFloatingStyle(combatFrame);
            DrawCombat(rows,now,status);
            if(!combatWin.IsVisible){PlaceCombat(true);combatWin.Show();}
        }
    }
}
