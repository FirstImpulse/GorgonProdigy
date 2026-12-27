using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    public sealed class WindowOption {
        public string Name;
        public int Alpha=95,Scale=100;
        public bool Visible,Pass;
        public double X=double.NaN,Y=double.NaN;
    }
    public sealed class WindowLayout {
        public string Name;
        public double X,Y,Width,TargetX=-1,TargetY=-1;
        public int Scale,Opacity,Rows;
        public bool Compact,Buffs;
        public List<WindowOption> Windows=new List<WindowOption>();
    }
    public sealed class AlertRule {
        public string Kind,Skill="";
        public int Threshold,Seconds=5,Color,Sound,Item;
        public bool Enabled=true;
    }
    public sealed class ShoppingList {
        public string Player;
        public int Recipe,Quantity=1;
        public List<int> Choices=new List<int>();
    }
    public sealed class FieldOptions {
        public List<string> StarPages=new List<string>();
        public List<AdventurePrefs> Adventures=new List<AdventurePrefs>();
        internal AdventurePrefs Adventure(string key){
            var a=Adventures.FirstOrDefault(x=>x.Player==key);
            if(a==null){a=new AdventurePrefs{Player=key};Adventures.Add(a);}
            return a;
        }
        public string LastSection="",CurrentLayout="";
        public List<WindowLayout> Layouts=new List<WindowLayout>();
        public bool Snap=true;
        public int ToolHeight=440;
        public double ToolWidth,OtherWidth,EditorWidth;
        public bool ResumeSection=true;
        public List<CraftProfile> Crafting=new List<CraftProfile>();
        internal CraftProfile Profile(string key){
            var profile=Crafting.FirstOrDefault(x=>x.Player==key);
            if(profile==null){profile=new CraftProfile{Player=key};Crafting.Add(profile);}
            return profile;
        }
        public List<WindowOption> Windows=new List<WindowOption>();
        public List<AlertRule> Rules=new List<AlertRule>();
        public List<ShoppingList> Shopping=new List<ShoppingList>();
        public int FadeSeconds=12,MinimumValue,DashboardRows=255,AreaSeconds=12;
        public bool OnlyWishlist,AutoArea=true;
        internal WindowOption Window(string name){
            var w=Windows.FirstOrDefault(x=>x.Name==name);
            if(w==null){w=new WindowOption{Name=name};Windows.Add(w);}
            return w;
        }
        internal void Normalize(){
            if(Layouts==null)Layouts=new List<WindowLayout>();
            Layouts.RemoveAll(l=>l==null || String.IsNullOrWhiteSpace(l.Name) || l.Windows==null ||
                l.Windows.Any(w=>w==null || String.IsNullOrEmpty(w.Name)) || !(l.Width>=326 && l.Width<=860));
            if(StarPages==null)StarPages=new List<string>();
            if(Adventures==null)Adventures=new List<AdventurePrefs>();
            Adventures.RemoveAll(x=>x==null || x.Player==null);
            foreach(var a in Adventures)a.Normalize();
            if(Crafting==null)Crafting=new List<CraftProfile>();
            ToolHeight=Settings.Clip(ToolHeight,180,950);
            if(!(ToolWidth>=326 && ToolWidth<=1100))ToolWidth=0;
            if(!(OtherWidth>=326 && OtherWidth<=1100))OtherWidth=0;
            if(!(EditorWidth>=326 && EditorWidth<=860))EditorWidth=0;
            Crafting.RemoveAll(x=>x==null || x.Player==null);
            foreach(var p in Crafting)p.Normalize();
            if(Windows==null)Windows=new List<WindowOption>();
            if(Shopping==null)Shopping=new List<ShoppingList>();
            if(Rules==null)Rules=new List<AlertRule>();
            Windows.RemoveAll(x=>x==null);
            foreach(var w in Windows){w.Alpha=Settings.Clip(w.Alpha,10,100);w.Scale=Settings.Clip(w.Scale,60,175);}
            Rules.RemoveAll(r=>r==null || r.Kind==null);
            foreach(var r in Rules){
                r.Color=Settings.Clip(r.Color,0,4);r.Sound=Settings.Clip(r.Sound,0,3);
                r.Seconds=Settings.Clip(r.Seconds,2,30);r.Skill=r.Skill??"";
            }
            Shopping.RemoveAll(x=>x==null || x.Choices==null);
            FadeSeconds=Settings.Clip(FadeSeconds,3,120);AreaSeconds=Settings.Clip(AreaSeconds,3,120);
        }
    }
}
