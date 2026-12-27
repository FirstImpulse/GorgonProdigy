using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using PixelRect=System.Drawing.Rectangle;
using PixelPoint=System.Drawing.Point;
using Forms=System.Windows.Forms;
using Cross=System.Windows.Shapes.Path;
namespace GorgonProdigy {
    public sealed partial class Overlay {
        Window floatWin;
        Border floatFrame;
        StackPanel floatBody;
        string floatKey;
        NameReader vision=new NameReader();
        Hunt visionBook;
        readonly TargetLock sight=new TargetLock();
        static readonly System.Diagnostics.Stopwatch elapsed=System.Diagnostics.Stopwatch.StartNew();
        string statusText;
        readonly AbilityFeed abilities=new AbilityFeed();
        readonly ScanGate scans=new ScanGate();
        string idleReason,lastGoodName;
        int missedFrames;
        int visionSession=-1;
        const int CardWidth=378;
        bool alternate;
        bool choosing,editingOptions;
        DateTime previewUntil=DateTime.MinValue,readRetry=DateTime.MinValue;
        DateTime opacityPreviewUntil=DateTime.MinValue;
        string lastArea;
        const int AwardSeconds=7;
        void SetupTargets(){
            On("TargetButton",()=>{if(page==4)Back();else OpenTargets();});
            On("TargetDone",Back);
            On("RestartReader",()=>{
                ResetSight();scans.Restart();vision=new NameReader();
                UpdateTargetOptions();
                Tx("TargetMessage").Text="Reader restarted. Return to the game and select an enemy.";
            });
            On("MarkRegion",()=>SelectOnGame(false));
            On("PlaceCard",()=>SelectOnGame(true));
            On("PreviewCard",()=>{
                if(GameHud.Bounds(GameHud.Window).IsEmpty){Tx("TargetMessage").Text="Open Project Gorgon in a window or borderless mode.";return;}
                previewUntil=DateTime.UtcNow.AddSeconds(7);
                Tx("TargetMessage").Text="Showing a seven-second preview in the game window.";
                TickTarget();
            });
            On("ForgetRegion",()=>{
                prefs.NameW=prefs.NameH=0;ResetSight();Remember();OpenTargets();
                Tx("TargetMessage").Text="Name area cleared. Only combat hits and kills can appear.";
            });
            F<CheckBox>("TargetOn").Click+=delegate{
                if(editingOptions)return;
                prefs.TargetEnabled=F<CheckBox>("TargetOn").IsChecked==true;
                ResetSight();Remember();UpdateTargetOptions();
            };
            F<CheckBox>("KeepTarget").Click+=delegate{
                if(editingOptions)return;
                prefs.KeepTargetVisible=F<CheckBox>("KeepTarget").IsChecked==true;Remember();
            };
            Btn("TargetButton").Foreground=prefs.TargetEnabled?gold:HintInk;
        }
        void ResetSight(){
            sight.Clear();alternate=false;statusText=floatKey=null;
            if(scans.Cancel())vision=new NameReader();
            idleReason=lastGoodName=null;missedFrames=0;abilities.Clear();
            previewUntil=DateTime.MinValue;readRetry=DateTime.MinValue;
            if(floatWin!=null)floatWin.Hide();
        }
        void OpenTargets(){
            editing=null;Panel(4);Tx("Subtitle").Text="Target XP";
            Tx("TargetMessage").Text="";
            UpdateTargetOptions();
        }
        void UpdateTargetOptions(){
            editingOptions=true;F<CheckBox>("TargetOn").IsChecked=prefs.TargetEnabled;
            F<CheckBox>("TargetLoot").IsChecked=prefs.TargetLoot;
            F<CheckBox>("KeepTarget").IsChecked=prefs.KeepTargetVisible;editingOptions=false;
            Btn("TargetButton").Foreground=prefs.TargetEnabled?gold:HintInk;
            Tx("RegionInfo").Text=prefs.HasNameArea?"Name area   ·   "+prefs.NameW+" × "+prefs.NameH+" px":"No name area selected";
            Tx("VisionStatus").Text=!prefs.TargetEnabled?"Mark a name to enable the display.":!prefs.HasNameArea?
                "Using game logs. Mark a name for estimates before attacking.":statusText??"Ready. Return to the game and select an enemy.";
            Btn("MarkRegion").Content=prefs.HasNameArea?"Mark name again":"Mark enemy name";
            Vis("ForgetRegion",prefs.HasNameArea);
            Vis("RestartReader",prefs.TargetEnabled && prefs.HasNameArea);
        }
        void SelectOnGame(bool place){
            var game=GameHud.Window;
            var bounds=GameHud.Bounds(game);
            if(bounds.IsEmpty){
                Tx("TargetMessage").Text="Open Project Gorgon in windowed or borderless mode first.";
                return;
            }
            choosing=true;
            ResetSight();
            try {
                win.Opacity=0;
                PixelRect box=Pick(game,bounds,place);
                if(box.IsEmpty){Tx("TargetMessage").Text="Selection cancelled.";return;}
                if(GameHud.Bounds(game)!=bounds){Tx("TargetMessage").Text="The game window moved. Please select again.";return;}
                if(!place && (box.Width<24 || box.Height<8 || box.Width>1200 || box.Height>220)){
                    Tx("TargetMessage").Text="Draw a small rectangle around the name text only (24–1,200 by 8–220 pixels).";
                    return;
                }
                if(prefs.GameW>0 && prefs.GameH>0 && (prefs.GameW!=bounds.Width || prefs.GameH!=bounds.Height)){
                    if(place && prefs.HasNameArea){
                        var r=GameHud.Region(prefs,bounds);
                        prefs.NameX=r.X-bounds.X;prefs.NameY=r.Y-bounds.Y;prefs.NameW=r.Width;prefs.NameH=r.Height;
                    }
                    if(!place && prefs.CardX>=0){
                        prefs.CardX=(int)(prefs.CardX*(double)bounds.Width/prefs.GameW);
                        prefs.CardY=(int)(prefs.CardY*(double)bounds.Height/prefs.GameH);
                    }
                }
                prefs.GameW=bounds.Width;prefs.GameH=bounds.Height;
                if(place){
                    prefs.CardX=box.Left-bounds.Left;prefs.CardY=box.Top-bounds.Top;
                } else {
                    prefs.NameX=box.Left-bounds.Left;prefs.NameY=box.Top-bounds.Top;
                    prefs.NameW=box.Width;prefs.NameH=box.Height;
                }
                prefs.TargetEnabled=true;
                Remember();UpdateTargetOptions();
                Tx("TargetMessage").Text=place?"Position saved.":"Name area saved. Select an enemy in the game.";
                previewUntil=DateTime.UtcNow.AddSeconds(3);
            } finally {choosing=false;win.Opacity=1;}
        }
        PixelRect Pick(IntPtr game,PixelRect bounds,bool place,bool buffs=false) {
            var device=PresentationSource.FromVisual(win).CompositionTarget.TransformToDevice;
            double sx=device.M11,sy=device.M22;
            var scene=new Canvas {Background=new SolidColorBrush(Color.FromArgb(42,5,10,18)),Cursor=Cursors.Cross};
            var picker=new Window {Owner=win,Topmost=true,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,
                WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
                Left=bounds.Left/sx,Top=bounds.Top/sy,Width=bounds.Width/sx,Height=bounds.Height/sy,Content=scene};
            var help=new Border{Background=Ink("161D29"),BorderBrush=gold,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(9),
                Padding=new Thickness(17,12,17,12),IsHitTestVisible=false,
                Child=new TextBlock{FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=gold,Text=place?
                    "Click to position the XP display    ·    Esc to cancel":buffs?"Drag around your own buff icons    ·    Esc to cancel":"Drag around the enemy name in the target HUD    ·    Esc to cancel"}};
            var rect=new Border{BorderBrush=gold,BorderThickness=new Thickness(2),Background=new SolidColorBrush(Color.FromArgb(30,255,212,120)),IsHitTestVisible=false,Visibility=Visibility.Collapsed};
            if(place)rect.Child=new TextBlock{Text="Target XP",Foreground=gold,Background=Ink("171E29"),FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Padding=new Thickness(12)};
            scene.Children.Add(help);scene.Children.Add(rect);
            PixelPoint start=PixelPoint.Empty;
            PixelRect result=PixelRect.Empty;
            bool drawing=false;
            Action move=()=>{
                var pt=Forms.Cursor.Position;
                pt.X=Math.Max(bounds.Left,Math.Min(bounds.Right-1,pt.X));
                pt.Y=Math.Max(bounds.Top,Math.Min(bounds.Bottom-1,pt.Y));
                Canvas.SetTop(help,pt.Y>bounds.Bottom-120*sy?18:picker.Height-76);
                if(!drawing && !place)return;
                if(place) {
                    int w=(int)(CardWidth*sx*prefs.Scale/100),h=(int)(166*sy*prefs.Scale/100);
                    result=new PixelRect(Math.Max(bounds.Left,Math.Min(bounds.Right-w,pt.X)),Math.Max(bounds.Top,Math.Min(bounds.Bottom-h,pt.Y)),w,h);
                } else result=PixelRect.FromLTRB(Math.Min(start.X,pt.X),Math.Min(start.Y,pt.Y),Math.Max(start.X,pt.X),Math.Max(start.Y,pt.Y));
                Canvas.SetLeft(rect,(result.Left-bounds.Left)/sx);Canvas.SetTop(rect,(result.Top-bounds.Top)/sy);
                rect.Width=result.Width/sx;rect.Height=result.Height/sy;rect.Visibility=Visibility.Visible;
            };
            picker.Loaded+=delegate{picker.Activate();picker.Focus();help.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));Canvas.SetLeft(help,Math.Max(2,(picker.Width-help.DesiredSize.Width)/2));move();};
            picker.KeyDown+=(o,e)=>{if(e.Key==Key.Escape)picker.DialogResult=false;};
            scene.MouseRightButtonDown+=delegate{picker.DialogResult=false;};
            scene.MouseLeftButtonDown+=delegate{start=Forms.Cursor.Position;drawing=true;scene.CaptureMouse();move();};
            scene.MouseMove+=delegate{move();};
            scene.MouseLeftButtonUp+=delegate{
                if(!drawing)return;
                move();scene.ReleaseMouseCapture();picker.DialogResult=!result.IsEmpty;
            };
            return picker.ShowDialog()==true?result:PixelRect.Empty;
        }
        bool StillReading(int id,IntPtr game,Hunt hunt,PixelRect region){
            return !closed && scans.Valid(id) && hunt==visionBook && GameHud.Active(game) &&
                GameHud.Region(prefs,GameHud.Bounds(game))==region;
        }
        async void ReadSelection(IntPtr game,PixelRect region,Hunt hunt){
            if(DateTime.UtcNow<readRetry)return;
            bool stalled;
            int scan=scans.Begin(elapsed.ElapsedMilliseconds,out stalled);
            if(stalled){
                idleReason="Name reader retrying…";
                statusText="A slow name scan timed out. Retrying automatically.";
                if(scan!=0)vision=new NameReader();
            }
            if(scan==0)return;
            var reader=vision;
            try {
                bool mode=alternate;
                using(var image=await Task.Run(()=>GameHud.Capture(game,region))){
                    if(!StillReading(scan,game,hunt,region))return;
                    if(image==null){
                        sight.Observe(null,false,elapsed.ElapsedMilliseconds);
                        idleReason="Target name area covered";
                        statusText="Name area covered. Keep the target name visible.";return;
                    }
                    var lines=await Task.Run(()=>reader.Read(image,mode));
                    if(!StillReading(scan,game,hunt,region))return;
                    var first=hunt.ReadName(lines);
                    long ms=elapsed.ElapsedMilliseconds;
                    string prior=sight.At(ms),hint=abilities.Recent(hunt,ms);
                    string second=null,third=null;
                    if(first==null || first!=prior || Hunt.Fragment(first,hint)){
                        var fallback=await Task.Run(()=>reader.Read(image,!mode));
                        if(!StillReading(scan,game,hunt,region))return;
                        second=hunt.ReadName(fallback);
                        lines=lines.Concat(fallback).ToArray();
                        if(second!=null && (first==null || Hunt.Fragment(first,second)))alternate=!mode;
                        if(first==null && second==null){
                            var isolated=await Task.Run(()=>reader.Read(image,false,true));
                            if(!StillReading(scan,game,hunt,region))return;
                            third=hunt.ReadName(isolated);
                            lines=lines.Concat(isolated).ToArray();
                        }
                    }
                    var best=Hunt.ChooseName(first,second,prior,hint)??third;
                    bool agreement=best!=null && first==second && first!=null;
                    Recognized(hunt,lines,best,agreement,hint);
                }
            } catch(Exception ex) {
                if(scans.Valid(scan)){
                    vision=new NameReader();
                    sight.Observe(null,false,elapsed.ElapsedMilliseconds);
                    readRetry=DateTime.UtcNow.AddSeconds(1);
                    idleReason="Name reader retrying…";
                    statusText="Check Windows English OCR and the marked area. "+ex.GetBaseException().Message;
                }
            } finally {scans.Finish(scan);}
        }
        void Recognized(Hunt hunt,string[] lines,string best=null,bool agreement=false,string hint=null) {
            string found=best??hunt.ReadName(lines),unknown=null;
            long ms=elapsed.ElapsedMilliseconds;
            string prior=sight.At(ms);
            if(found==null)foreach(var raw in lines) {
                string cleaned=Hunt.CleanName(raw);
                if(cleaned.Length>=3 && cleaned.Length<=45 && Regex.IsMatch(cleaned,@"^[\p{L}][\p{L} '\-’]+$") &&
                    !String.Equals(cleaned,active.Name,StringComparison.OrdinalIgnoreCase)){unknown=cleaned;break;}
            }
            string name=found??unknown;
            // A clipped suffix can be a real, different enemy. Never switch on
            // that fragment while the full name is still independently supported.
            if(Hunt.Fragment(name,hint) || (!agreement && Hunt.Fragment(name,prior)))name=null;
            sight.Observe(name,found!=null,ms,agreement);
            string selected=sight.At(ms);
            if(selected!=null){
                lastGoodName=selected;
                statusText="Last name read    "+selected;idleReason=null;missedFrames=0;
            } else {
                missedFrames=lines.Length==0?Math.Max(-8,Math.Min(0,missedFrames)-1):Math.Min(9,Math.Max(0,missedFrames)+1);
                if(missedFrames==9)idleReason="Name unclear · check crosshair";
                else if(missedFrames==-8 || idleReason!="Name unclear · check crosshair")idleReason=null;
                statusText="Scanning for a name. Check the marked area if the enemy is visible."+
                    (lastGoodName==null?"":" Last read: "+lastGoodName);
            }
        }
        void TickTarget() {
            if(closed || choosing)return;
            if(allHidden){
                if(floatWin!=null && floatWin.IsVisible)floatWin.Hide();
                return;
            }
            try {RenderTarget();}
            catch(Exception ex) {
                statusText="Target display paused. "+ex.GetBaseException().Message;
                if(floatWin!=null)floatWin.Hide();
            }
        }
        void RenderTarget(){
            bool demo=DateTime.UtcNow<previewUntil ||
                (page==2 && prefs.TargetEnabled && DateTime.UtcNow<opacityPreviewUntil);
            if(!prefs.TargetEnabled && !demo) {
                if(floatWin!=null && floatWin.IsVisible)floatWin.Hide();
                return;
            }
            var game=GameHud.Window;
            var client=GameHud.Bounds(game);
            bool live=GameHud.Active(game);
            var book=active==null?null:active.Hunt;
            int session=feed==null?-1:feed.Data.Session;
            if(book!=visionBook || session!=visionSession || (book!=null && lastArea!=book.Area)){
                visionSession=session;
                DateTime endPreview=previewUntil;
                visionBook=book;lastArea=book==null?"":book.Area;ResetSight();
                if(demo)previewUntil=endPreview;
            }
            if(page==4)UpdateTargetOptions();
            if(client.IsEmpty || !demo && (!prefs.TargetEnabled || !live || book==null || !feed.Data.Online || feed.Issue!=null ||
               (win.WindowState==WindowState.Minimized && !trackerOnlyHidden))){
                if(floatWin!=null && floatWin.IsVisible)floatWin.Hide();
                sight.Clear();abilities.Clear();
                if(scans.Cancel())vision=new NameReader();
                return;
            }
            var region=GameHud.Region(prefs,client);
            string shown=null,source="SELECTED TARGET";
            Kill kill=null;
            long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            if(demo){
                source="PREVIEW";
                shown=book!=null && book.LastKill!=null?book.LastKill.Enemy:"Target XP";
            } else {
                long ms=elapsed.ElapsedMilliseconds;
                abilities.Poll(feed.Folder,book,active.Name,DateTime.UtcNow,ms);
                if(!region.IsEmpty){
                    ReadSelection(game,region,book);
                    shown=sight.At(ms);
                } else if(prefs.HasNameArea){
                    statusText="Name area outside the game. Mark the name again.";
                    idleReason="Re-mark the enemy name";
                }
                kill=book.LastKill;
                if(kill!=null && !Fresh(kill,now,AwardSeconds))kill=null;
                var hint=abilities.Recent(book,ms);
                string hit=book.LastHit!=null && Fresh(book.LastHit,now,8)?book.LastHit.Enemy:null;
                if(hint!=null && (shown==null || !book.KnownEnemy(shown) || !sight.Fresh(ms) || Hunt.Fragment(shown,hint))){
                    shown=hint;source="ABILITY TARGET";
                } else if(hit!=null && (shown==null || !book.KnownEnemy(shown) || Hunt.Fragment(shown,hit))){
                    shown=hit;source="LAST HIT";
                }
            }
            if(shown==null && kill==null && !prefs.KeepTargetVisible){
                if(floatWin!=null && floatWin.IsVisible)floatWin.Hide();
                return;
            }
            string key=source+"|"+shown+"|"+(kill==null?"":kill.Id+"/"+kill.Stamp)+"|"+(book==null?0:book.Recorded)+"|"+prefs.Scale;
            var eligible=feed==null?new string[0]:feed.Data.Clock.Eligible(now).ToArray();
            key+="|"+String.Join(",",eligible);
            if(shown==null && kill==null)key+="|"+idleReason;
            if(NeedsCombatLog)key+="|no-hits";
            if(prefs.TargetLoot && active!=null)key+="|loot"+active.Loot.Last;
            EnsureCard();
            SetTargetInput(prefs.TargetLoot && !locked && !prefs.Field.Window("Target XP").Pass && !confirmingExit && (page==0 || page==9) &&
                (System.Windows.Forms.Control.ModifierKeys&~System.Windows.Forms.Keys.Shift)==System.Windows.Forms.Keys.Alt);
            if(key!=floatKey){
                var prediction=shown==null?null:book==null?new Prediction{Name=shown}:book.Estimate(shown,eligible);
                DrawCard(prediction,source,kill);
                floatKey=key;
            }
            foreach(var update in killLabels)update();
            foreach(var update in levelLabels)update();
            var device=PresentationSource.FromVisual(win).CompositionTarget.TransformToDevice;
            double scale=prefs.Field.Window("Target XP").Scale/100.0;
            var previous=floatFrame.LayoutTransform as ScaleTransform;
            if(previous==null || previous.ScaleX!=scale)floatFrame.LayoutTransform=new ScaleTransform(scale,scale);
            floatFrame.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            double sx=device.M11,sy=device.M22;
            int width=(int)Math.Ceiling(floatFrame.DesiredSize.Width*sx),height=(int)Math.Ceiling(floatFrame.DesiredSize.Height*sy);
            var pos=CardPosition(client,region,width,height);
            if(!floatWin.IsVisible || Math.Abs(floatWin.Left-pos.X/sx)>.01)floatWin.Left=pos.X/sx;
            if(!floatWin.IsVisible || Math.Abs(floatWin.Top-pos.Y/sy)>.01)floatWin.Top=pos.Y/sy;
            if(!floatWin.IsVisible)floatWin.Show();
        }
        static bool Fresh(Kill k,long now,int seconds){
            long delta=now-Skill.TimeCode(k.Stamp);return delta>=0 && delta<seconds;
        }
        PixelPoint CardPosition(PixelRect client,PixelRect r,int w,int h) {
            int x=client.Right-w-30,y=client.Top+client.Height/4;
            if(!r.IsEmpty){
                x=r.Right+16;y=r.Top;
                if(x+w>client.Right-8)x=r.Left-w-16;
                if(x<client.Left+8){x=r.Left;y=r.Bottom+18;}
            }
            if(prefs.CardX>=0 && prefs.CardY>=0 && prefs.GameW>0 && prefs.GameH>0) {
                x=client.Left+(int)(prefs.CardX*(double)client.Width/prefs.GameW);
                y=client.Top+(int)(prefs.CardY*(double)client.Height/prefs.GameH);
            }
            x=Math.Max(client.Left+5,Math.Min(client.Right-w-5,x));y=Math.Max(client.Top+5,Math.Min(client.Bottom-h-5,y));
            if(!r.IsEmpty && new PixelRect(x,y,w,h).IntersectsWith(r)){
                if(r.Bottom+h+16<client.Bottom)y=r.Bottom+12;
                else if(r.Top-h-12>client.Top)y=r.Top-h-12;
                else x=r.Left-w-12>client.Left?r.Left-w-12:r.Right+12;
            }
            var strip=prefs.ScanBuffArea?GameHud.BuffArea(prefs,client):PixelRect.Empty;
            if(!strip.IsEmpty && new PixelRect(x,y,w,h).IntersectsWith(strip)){
                foreach(var next in new[]{new PixelPoint(x,strip.Bottom+12),new PixelPoint(x,strip.Top-h-12),
                    new PixelPoint(strip.Left-w-12,y),new PixelPoint(strip.Right+12,y)}){
                    var box=new PixelRect(next.X,next.Y,w,h);
                    if(client.Contains(box) && !box.IntersectsWith(r))return next;
                }
            }
            return new PixelPoint(x,y);
        }
        void EnsureCard(){
            if(floatWin!=null)return;
            floatBody=new StackPanel();
            floatFrame=new Border {Background=Ink("F3181E2A"),BorderBrush=Ink("566377"),BorderThickness=new Thickness(1),
                Padding=new Thickness(14,10,14,11),CornerRadius=new CornerRadius(10),Width=CardWidth,Child=floatBody,UseLayoutRounding=true};
            floatWin=new Window {Title="Gorgon Target XP",Content=floatFrame,Opacity=TargetOpacity,WindowStyle=WindowStyle.None,AllowsTransparency=true,
                Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual,
                SizeToContent=SizeToContent.WidthAndHeight,Topmost=true,ShowInTaskbar=false,ShowActivated=false,IsHitTestVisible=false,FontFamily=new FontFamily("Segoe UI")};
            ApplyFloatingStyle(floatFrame);
            TextOptions.SetTextFormattingMode(floatFrame,TextFormattingMode.Display);
            floatWin.SourceInitialized+=delegate{
                var hwnd=new WindowInteropHelper(floatWin).Handle;
                PutStyle(hwnd,-20,GetStyle(hwnd,-20)|0x080000A0);
            };
        }
        static TextBlock CardLabel(string text,double size,Brush color,bool bold=false) {
            return new TextBlock{Text=text,Foreground=color,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
        }
        readonly List<Action> killLabels=new List<Action>();
        readonly List<Action> levelLabels=new List<Action>();
        bool NeedsCombatLog {get{return feed!=null && feed.Data.LoginAwards>0 && !feed.Data.HasCombat;}}
        void DrawCard(Prediction estimate,string source,Kill kill){
            killLabels.Clear();
            levelLabels.Clear();
            floatBody=new StackPanel();
            if(estimate==null && kill==null) {
                var idle=new DockPanel();
                var flag=CardLabel("TARGET XP",11,gold,true);
                flag.Margin=new Thickness(0,0,18,0);idle.Children.Add(flag);
                idle.Children.Add(CardLabel(idleReason??(prefs.HasNameArea?"Waiting for a target…":NeedsCombatLog?"Kill estimates need combat logs.":"Waiting for an attack…"),13,HintInk,false));
                floatBody.Children.Add(idle);
            }
            if(estimate!=null) {
                string hint=estimate.Samples==0?"No kill history":estimate.Samples+(estimate.Samples==1?" kill":" kills")+
                    (String.IsNullOrEmpty(estimate.Area)?" · all areas":" · "+estimate.Area);
                DrawPart(source,estimate.Name,estimate.Gains,hint,false);
            }
            if(kill!=null){
                if(estimate!=null)floatBody.Children.Add(new Border{Height=1,Background=Surface("Separator"),Margin=new Thickness(0,9,0,9)});
                DrawPart("LAST KILL",kill.Enemy,kill.Gains,"",true);
            }
            DrawTargetLoot(estimate!=null?estimate.Name:kill==null?null:kill.Enemy);
            floatFrame.Child=floatBody;
        }
        static void RightCell(DockPanel row,TextBlock cell,double width) {
            cell.Width=width;cell.TextAlignment=TextAlignment.Right;
            DockPanel.SetDock(cell,Dock.Right);row.Children.Add(cell);
        }
        void DrawPart(string source,string enemy,List<Reward> rewards,string hint,bool actual){
            var accent=actual?green:gold;
            var header=new DockPanel{Margin=new Thickness(0,0,0,3)};
            var text=CardLabel(actual?(rewards.Count==0?"UNMATCHED":"XP AWARDED"):(rewards.Count==0?"NO HISTORY":"ESTIMATE"),10.5,accent,true);
            DockPanel.SetDock(text,Dock.Right);header.Children.Add(text);
            var icon=new Cross{Stroke=accent,StrokeThickness=1.4,Data=Geometry.Parse(actual?"M1,6 L4,9 11,2":"M6,1 A5,5 0 1 1 5.99,1 M6,0 V4 M6,8 V12 M0,6 H4 M8,6 H12"),Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
            header.Children.Add(icon);header.Children.Add(CardLabel(source,10.5,HintInk,true));
            floatBody.Children.Add(header);
            var title=CardLabel(enemy,16.5,gorgon?gold:Ink("F4F6FB"),!gorgon);title.Margin=new Thickness(0,0,0,5);
            if(gorgon)title.FontFamily=serif;
            floatBody.Children.Add(title);
            if(rewards.Count==0){
                var msg=CardLabel(actual?"No clear XP match in the combat log.":NeedsCombatLog?"Kill estimates need combat logs.":"Waiting for a matching direct kill.",12,HintInk,false);
                floatBody.Children.Add(msg);return;
            }
            var typical=actual && active!=null?active.Hunt.Estimate(enemy).Gains:rewards;
            var columns=new DockPanel{Height=18};
            RightCell(columns,CardLabel("Kills left",11,HintInk,true),67);
            RightCell(columns,CardLabel(actual?"XP earned":"XP / kill",11,HintInk,true),94);
            columns.Children.Add(CardLabel("Skill",11,HintInk,true));floatBody.Children.Add(columns);
            var current=new HashSet<string>(feed==null?new string[0]:feed.Data.Clock.Eligible(SecondsAt(DateTime.Now)),StringComparer.OrdinalIgnoreCase);
            foreach(var reward in rewards.OrderByDescending(g=>current.Contains(g.Skill)).ThenByDescending(g=>g.XP)){
                var row=new DockPanel{Height=22};
                string rgb;Symbol(reward.Skill,out rgb);
                var value=CardLabel((actual?"+":"≈ ")+Num(reward.XP),13.5,actual?green:Surface("TextInk"),true);
                var count=CardLabel("—",13.5,gold,true);
                RightCell(row,count,67);RightCell(row,value,94);
                var basis=typical.FirstOrDefault(r=>r.Skill==reward.Skill && r.Prodigy && reward.Prodigy);
                if(basis!=null){
                    Action update=()=>{
                        var left=basis.KillsLeft(active);
                        string label=left.HasValue?(active.Skills[basis.Skill].Minimum?"≤ ":"")+Num(left.Value):"—";
                        if(count.Text!=label)count.Text=label;
                    };
                    killLabels.Add(update);update();
                }
                row.Children.Add(new Border {Background=Ink(rgb),Width=4,Height=12,CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,8,0)});
                var labelRow=new Grid{HorizontalAlignment=HorizontalAlignment.Left};
                labelRow.ColumnDefinitions.Add(new ColumnDefinition());
                labelRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
                bool live=current.Contains(reward.Skill);
                var name=CardLabel(reward.Skill,12.5,live?green:Surface("SoftInk"),live);
                if(!actual)row.ToolTip=reward.Skill+"   ·   Median of "+reward.Samples+" matched kills"+(live?"   ·   Active":"");
                var rank=CardLabel("",11.5,HintInk,true);
                rank.Margin=new Thickness(6,0,0,0);
                Grid.SetColumn(rank,1);labelRow.Children.Add(name);labelRow.Children.Add(rank);row.Children.Add(labelRow);
                Action updateRank=()=>{
                    var shown=active==null?"— [—]":active.Levels(reward.Skill).Text;
                    if(!reward.Prodigy && rewards.Any(r=>r.Prodigy))shown+=" · reg";
                    if(rank.Text!=shown)rank.Text=shown;
                };
                levelLabels.Add(updateRank);updateRank();
                floatBody.Children.Add(row);
            }
            string units=rewards.All(g=>g.Prodigy)?"Prodigy XP":rewards.Any(g=>g.Prodigy)?"Prodigy + regular XP":"Regular XP";
            var note=CardLabel(rewards.Any(g=>g.Prodigy)?"Est. kills to next token   ·   "+(actual?"After this kill":hint):units+"  ·  "+(actual?"Matched by log time":hint),11.5,HintInk,false);
            note.Margin=new Thickness(0,5,0,0);floatBody.Children.Add(note);
        }
    }
}
