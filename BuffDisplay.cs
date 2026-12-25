using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Runtime.InteropServices;
using Bitmap=System.Drawing.Bitmap;
using PixelRect=System.Drawing.Rectangle;
namespace GorgonProdigy {
    public sealed partial class Overlay {
        sealed class SeenEffect {
            public IconMatch Match;
            public BitmapSource Picture;
            public int Hits,Missing;
            public string Choice;
        }
        readonly Dictionary<int,SeenEffect> icons=new Dictionary<int,SeenEffect>();
        const int ConfirmHits=3;
        readonly List<Action<long>> clocks=new List<Action<long>>();
        EffectReader iconReader;
        Character effectOwner;
        int effectSession=-1,iconGeneration;
        string effectArea,summary,rowsKey;
        long nextScan,lastScan;
        bool readingIcons;
        void SetupBuffs(){
            On("ConfigureBuffs",OpenBuffs);On("SettingsBuffs",OpenBuffs);
            On("BuffShortcut",OpenBuffs);On("BuffDone",Back);
            On("MarkBuffs",MarkBuffs);
            On("ForgetBuffs",()=>{
                prefs.BuffW=prefs.BuffH=0;ClearIcons();Remember();OpenBuffs();
                Tx("BuffMessage").Text="Area cleared. Cast timers can still run.";
            });
            F<CheckBox>("ScanBuffs").Click+=delegate{
                prefs.BuffIcons=F<CheckBox>("ScanBuffs").IsChecked==true;
                ClearIcons();Remember();BuffMode();
            };
            F<CheckBox>("BuffOn").Click+=delegate{
                prefs.BuffEnabled=F<CheckBox>("BuffOn").IsChecked==true;
                ClearIcons();Remember();Vis("BuffPanel",prefs.BuffEnabled);BuffMode();
            };
            Vis("BuffPanel",prefs.BuffEnabled);
        }
        void BuffMode(){
            Vis("ScanBuffs",prefs.HasBuffArea);
            F<CheckBox>("ScanBuffs").IsEnabled=prefs.BuffEnabled;
            F<CheckBox>("ScanBuffs").IsChecked=prefs.HasBuffArea && prefs.BuffIcons;
            Tx("BuffMode").Text=!prefs.BuffEnabled?"Buff tracking off":prefs.ScanBuffArea?
                "Combat log timers + experimental icons":"Combat log only   ·   No buff area captured";
        }
        void OpenBuffs(){
            editing=null;Panel(5);Tx("Subtitle").Text="Buffs & effects";
            F<CheckBox>("BuffOn").IsChecked=prefs.BuffEnabled;
            BuffMode();Tx("BuffMessage").Text="";
            Tx("BuffRegion").Text=prefs.HasBuffArea?"Icon area   ·   "+prefs.BuffW+" × "+prefs.BuffH+" px":"To try it, mark only your own effect icons.";
            Btn("MarkBuffs").Content=prefs.HasBuffArea?"Mark icons again":"Mark buff icons";
            Vis("ForgetBuffs",prefs.HasBuffArea);
        }
        void MarkBuffs(){
            var game=GameHud.Window;
            var client=GameHud.Bounds(game);
            if(client.IsEmpty){Tx("BuffMessage").Text="Open Project Gorgon in windowed or borderless mode first.";return;}
            choosing=true;
            try {
                ResetSight();win.Opacity=0;
                var box=Pick(game,client,false,true);
                if(box.IsEmpty){Tx("BuffMessage").Text="Selection cancelled.";return;}
                if(GameHud.Bounds(game)!=client || !client.Contains(box)){Tx("BuffMessage").Text="The game moved. Mark the icons again.";return;}
                if(box.Width<20 || box.Height<20 || box.Width>2000 || box.Height>1200 || box.Width*box.Height>480000 ||
                    box.Width*box.Height>client.Width*client.Height/2){
                    Tx("BuffMessage").Text="Mark a narrow strip around the icons (at least 20 px per side, up to 480,000 square pixels).";return;
                }
                prefs.BuffX=box.X-client.Left;prefs.BuffY=box.Y-client.Top;
                prefs.BuffW=box.Width;prefs.BuffH=box.Height;
                prefs.BuffGameW=client.Width;prefs.BuffGameH=client.Height;
                prefs.BuffEnabled=prefs.BuffIcons=true;ClearIcons();Remember();OpenBuffs();
                Tx("BuffMessage").Text="Saved. Select Done and return to the game.";
            } finally {win.Opacity=1;choosing=false;}
        }
        void ClearIcons(){
            iconGeneration++;icons.Clear();iconReader=null;
            rowsKey=null;summary=null;lastScan=nextScan=0;
            F<StackPanel>("EffectRows").Children.Clear();clocks.Clear();
        }
        static BitmapSource Thumbnail(Bitmap bitmap,PixelRect box) {
            var data=bitmap.LockBits(box,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try {
                int width=box.Width*4;
                var raw=new byte[width*box.Height];
                for(int y=0;y<box.Height;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),raw,width*y,width);
                var result=BitmapSource.Create(box.Width,box.Height,96,96,PixelFormats.Bgr32,null,raw,width);
                result.Freeze();return result;
            } finally{bitmap.UnlockBits(data);}
        }
        void MergeIcons(List<IconMatch> hits,Bitmap image,long now) {
            foreach(var entry in icons.Values)entry.Missing++;
            foreach(var group in hits.Where(m=>m.Score>=.965).GroupBy(m=>m.Id)){
                var hit=group.First();hit.Count=group.Count();
                SeenEffect entry;
                if(!icons.TryGetValue(hit.Id,out entry)){
                    icons[hit.Id]=entry=new SeenEffect{Picture=Thumbnail(image,hit.Box)};
                }
                entry.Match=hit;entry.Missing=0;entry.Hits++;
            }
            foreach(var pair in icons.ToList()){
                var entry=pair.Value;
                if(entry.Missing>0 && (entry.Hits<ConfirmHits || entry.Missing>=3)){
                    icons.Remove(pair.Key);
                }
            }
        }
        async void ScanIcons(IntPtr game,PixelRect region){
            if(readingIcons || region.IsEmpty || elapsed.ElapsedMilliseconds<nextScan)return;
            readingIcons=true;int gen=iconGeneration;
            try{
                var reader=iconReader;
                using(var image=await Task.Run(()=>GameHud.Capture(game,region))){
                    if(closed || gen!=iconGeneration || !GameHud.Active(game))return;
                    if(image==null){summary="Icon area covered";return;}
                    var hits=await Task.Run(()=>{
                        if(reader==null)reader=new EffectReader();
                        return reader.Scan(image);
                    });
                    if(closed || gen!=iconGeneration || !GameHud.Active(game) || GameHud.BuffArea(prefs,GameHud.Bounds(game))!=region)return;
                    iconReader=reader;lastScan=elapsed.ElapsedMilliseconds;summary=null;
                    MergeIcons(hits,image,DateTime.Now.Ticks/TimeSpan.TicksPerSecond);
                }
            } catch(Exception){
                if(gen==iconGeneration)summary="Check icon area";
            } finally{readingIcons=false;nextScan=elapsed.ElapsedMilliseconds+490;}
        }
        void TickBuffs(){
            if(closed || choosing || !prefs.BuffEnabled)return;
            Vis("BuffPanel",true);Vis("BuffShortcut",!locked);
            var owner=feed==null || !feed.Data.Online?null:active;
            int session=feed==null?-1:feed.Data.Session;
            string area=owner==null?null:owner.Hunt.Area;
            if(owner!=effectOwner || session!=effectSession || area!=effectArea){
                ClearIcons();effectOwner=owner;effectSession=session;effectArea=area;
            }
            long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            string state=owner==null?"Waiting for login":null;
            if(owner!=null && prefs.ScanBuffArea){
                IntPtr game=GameHud.Window;
                var region=GameHud.BuffArea(prefs,GameHud.Bounds(game));
                if(!GameHud.Active(game) || win.WindowState==WindowState.Minimized)state="Icons paused";
                else if(region.IsEmpty)state="Check icon area";
                else {
                    ScanIcons(game,region);
                    state=summary??(lastScan==0?"Looking for icons…":null);
                }
                if(icons.Count>0 && elapsed.ElapsedMilliseconds-lastScan>20000)ClearIcons();
            }
            DrawEffects(owner==null?new List<Cast>():owner.Effects.Active(now),now,state);
        }
        void DrawEffects(List<Cast> casts,long now,string state){
            // OCR and icon misses cannot cancel or hide a combat-log timer.
            var found=icons.Values.Where(e=>e.Hits>=ConfirmHits).OrderBy(e=>e.Match.Names[0]).ToList();
            var times=casts;
            var count=found.Sum(e=>e.Match.Count);
            string header=count>0?count+(count==1?" icon":" icons"):"";
            if(times.Count>0)header+=(count>0?"   ·   ":"")+times.Count+(times.Count==1?" cast timer":" cast timers");
            Tx("BuffSummary").Text=state??(header.Length>0?header:prefs.ScanBuffArea?"No icons matched":"Waiting for a supported cast");
            string key=String.Join("|",found.Select(e=>e.Match.Id+"/"+e.Match.Count+"/"+e.Choice))+";"+
                String.Join("|",times.Select(c=>c.Icon+"/"+c.Start+"/"+c.End))+";"+(state!=null);
            if(rowsKey!=key) {
                var rows=F<StackPanel>("EffectRows");rows.Children.Clear();clocks.Clear();
                foreach(var cast in times){
                    var item=found.FirstOrDefault(i=>i.Match.Id==cast.Icon && (i.Choice==null || i.Choice==cast.Name));
                    EffectRow(rows,item,cast,false);
                    if(item!=null)found.Remove(item);
                }
                foreach(var item in found)EffectRow(rows,item,null,state!=null);
                rowsKey=key;
            }
            foreach(var update in clocks)update(now);
        }
        void EffectRow(StackPanel rows,SeenEffect item,Cast cast,bool paused) {
            var row=new DockPanel{Height=30,Background=Brushes.Transparent};
            if(cast!=null){
                var dismiss=new Button{Content="×",Width=22,Height=24,Padding=new Thickness(0),FontSize=16,
                    Foreground=dim,ToolTip="Dismiss this timer until the next cast or log reload"};
                System.Windows.Automation.AutomationProperties.SetName(dismiss,"Dismiss "+cast.Name);
                dismiss.Click+=delegate{
                    if(locked || active==null)return;
                    active.Effects.Dismiss(cast);rowsKey=null;TickBuffs();
                };
                DockPanel.SetDock(dismiss,Dock.Right);row.Children.Add(dismiss);
            }
            var right=CardLabel("",11.5,dim,true);
            DockPanel.SetDock(right,Dock.Right);right.Margin=new Thickness(9,0,1,0);row.Children.Add(right);
            string name,origin;
            if(item==null){
                name=cast.Name;origin="Cast";
                var clock=CardLabel("◷",18,gold,false);clock.Width=30;row.Children.Add(clock);
            } else {
                var m=item.Match;
                var img=new Image{Source=item.Picture,Stretch=Stretch.Uniform,Width=23,Height=23,Margin=new Thickness(0,0,7,0)};
                row.Children.Add(img);
                bool shared=m.Names.Length>1;
                name=item.Choice??(cast!=null?cast.Name:shared?"Choose effect ("+m.Names.Length+")":m.Names[0]);
                if(m.Count>1)name+="  ×"+m.Count;
                origin=cast!=null?"Cast":paused?"Paused":item.Choice!=null?"Chosen":shared?"Shared":"Icon";
                if(shared){
                    name+="  ▾";row.Cursor=Cursors.Hand;
                    row.ToolTip="Shared icon. Click to choose a name while visible.\n"+String.Join(", ",m.Names.Take(6))+(m.Names.Length>6?"…":"");
                    row.MouseLeftButtonUp+=(o,e)=>{
                        if(locked)return;
                        e.Handled=true;
                        var menu=new ContextMenu{PlacementTarget=row,MaxHeight=340};
                        foreach(string option in new[]{"Automatic"}.Concat(m.Names)){
                            var choice=new MenuItem{Header=option};
                            choice.Click+=delegate{item.Choice=option=="Automatic"?null:option;rowsKey=null;};
                            menu.Items.Add(choice);
                        }
                        menu.IsOpen=true;
                    };
                }
            }
            right.Text=origin;
            right.Foreground=paused?dim:cast==null?green:gold;
            if(cast!=null)clocks.Add(t=>{
                string label=cast.Icon==3736?"Up to "+cast.Remaining(t):origin+"   ≈ "+cast.Remaining(t);
                if(right.Text!=label)right.Text=label;
            });
            var title=CardLabel(name,13,paused?dim:Ink("E1E8F3"),true);
            if(row.ToolTip==null)row.ToolTip=name+(cast!=null?"\nEstimated from a cast. May end early.":"\nMatched by icon.");
            if(cast!=null && cast.Note!=null)row.ToolTip=cast.Name+"\n"+cast.Note;
            row.Children.Add(title);rows.Children.Add(row);
        }
    }
}
