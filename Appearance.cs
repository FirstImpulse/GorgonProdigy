using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        bool gorgon,appearanceReady;
        static readonly FontFamily serif=new FontFamily("Georgia"),sans=new FontFamily("Segoe UI");
        static LinearGradientBrush Finish(params string[] colors){
            var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
            for(int i=0;i<colors.Length;i++)
                gradient.GradientStops.Add(new GradientStop(Ink(colors[i]).Color,(double)i/(colors.Length-1)));
            gradient.Freeze();return gradient;
        }
        static readonly Brush bronze=Finish("D4B382","84603E","63422B","AE885A"),
            gilded=Finish("F9DF91","E0B553","B58934","96662A"),
            oak=Finish("382C28","2A201E","241C1A"),
            leather=Finish("241C1A","16110F","231A18"),
            gemBed=Finish("171311","2F2421","43332B");
        Brush Surface(string key){return (Brush)win.Resources[key];}
        Brush HintInk{get{return Surface("HintInk");}}
        void Paint(string key,string warm,string classic){
            win.Resources[key]=Ink(gorgon?warm:classic);
        }
        void SetupAppearance(){
            On("ThemeGorgon",()=>ApplyAppearance(true));
            On("ThemeClassic",()=>ApplyAppearance(false));
            ApplyAppearance(prefs.GorgonTheme);
        }
        void ApplyAppearance(bool warm){
            if(appearanceReady && warm==gorgon)return;
            gorgon=warm;
            Paint("TextInk","F5EBD8","F2F3F7");
            Paint("SoftInk","E5D1B1","CDD6E5");
            Paint("HintInk","C8B59F","A7B4C8");
            Paint("Muted","BDA891","A3ADBF");
            Paint("Edge","594438","2B3342");
            Paint("Separator","705540","364257");
            Paint("RowEdge","584438","282F3D");
            Paint("ButtonBrush","503B31","2D394D");
            Paint("FieldBrush","191311","10141E");
            Paint("CardBrush","342723","1D2635");
            Paint("TrackBrush","180F0C","303A4B");
            Paint("OuterBrush","836549","47536A");
            Paint("HoverBrush","42322B","212938");
            Paint("TabBrush","211917","191F2B");
            Paint("ScrollInk","BD9057","8198B7");
            Paint("ScrollOver","E6BC7A","A7BFE1");
            Paint("ScrollDown","FFDB97","CDE1FF");
            Paint("ScrollGrip","634224","354861");
            var body=F<Border>("TrackerBody");
            body.Background=gorgon?oak:Ink("161C27");
            body.BorderBrush=gorgon?bronze:Ink("424C5C");
            body.CornerRadius=new CornerRadius(gorgon?1:12);
            Vis("BronzeTrim",gorgon);
            F<Border>("ExitPrompt").CornerRadius=body.CornerRadius;
            var title=F<Border>("Drag");
            title.Background=gorgon?leather:Ink("1B2230");
            title.CornerRadius=gorgon?new CornerRadius(0):new CornerRadius(11,11,0,0);
            title.BorderThickness=new Thickness(0,0,0,gorgon?1:0);
            title.BorderBrush=Surface("Separator");
            foreach(string id in new[]{"TitleText","Subtitle","ColumnTitle","RunName"}){
                Tx(id).FontFamily=gorgon?serif:sans;
                Tx(id).FontWeight=gorgon?FontWeights.Normal:FontWeights.SemiBold;
                Tx(id).Foreground=gorgon?gold:Surface("TextInk");
            }
            foreach(string id in new[]{"ThemeGorgon","ThemeClassic"}){
                bool selected=(id=="ThemeGorgon")==gorgon;
                Btn(id).Background=selected?gold:Surface("ButtonBrush");
                Btn(id).Foreground=selected?Ink("221814"):Surface("TextInk");
            }
            if(appearanceReady){
                FitTitle();
                Btn("TargetButton").Foreground=prefs.TargetEnabled?gold:HintInk;
                foreach(var bar in bars.Concat(sideBars))bar.SetAppearance();
                ApplyFloatingStyle(combatFrame);
                ApplyFloatingStyle(floatFrame);
                if(combatWin!=null)StyleCombat();
                floatKey=null;
                RefreshKeys();
                if(page==2)SelectPeriod(chosenPeriod);
            }
            appearanceReady=true;
        }
        void ApplyFloatingStyle(Border frame){
            if(frame==null)return;
            frame.Background=gorgon?oak:Ink("F3181E2A");
            frame.BorderBrush=gorgon?bronze:Ink("566377");
            frame.CornerRadius=new CornerRadius(gorgon?2:10);
        }
    }
}
