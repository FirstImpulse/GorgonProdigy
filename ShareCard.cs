using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        void SetupShare(){
            On("OpenShare",()=>{
                if(displayedLogin==null || displayedLogin.Count==0)return;
                var shot=RenderCard(displayedLogin,DateTime.Now);
                F<Image>("SharePreview").Source=shot;
                Tx("ShareStatus").Text="Snapshot of the selected session. Character, server and run names are omitted.";
                Tx("Subtitle").Text="Share session";Panel(8);Btn("Back").ToolTip="Return to session";
            });
            On("ShareCopy",()=>ExportCard(true));On("ShareSave",()=>ExportCard(false));
        }
        static byte[] EncodeCard(BitmapSource image){
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
            using(var ms=new MemoryStream()){encoder.Save(ms);return ms.ToArray();}
        }
        static DataObject ForClipboard(BitmapSource image,byte[] bytes){
            var data=new DataObject();
            data.SetImage(image);
            data.SetData("PNG",new MemoryStream(bytes));
            return data;
        }
        void ExportCard(bool copy){
            var image=F<Image>("SharePreview").Source as BitmapSource;
            if(image==null)return;
            var status=Tx("ShareStatus");
            try{
                var bytes=EncodeCard(image);
                if(copy){
                    Clipboard.SetDataObject(ForClipboard(image,bytes),true);
                    status.Text="Image copied. Paste it into Discord or another app.";
                }else{
                    var dialog=new SaveFileDialog{Filter="PNG image|*.png",DefaultExt=".png",FileName="Gorgon-Session-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",US)};
                    if(dialog.ShowDialog(win)==true){File.WriteAllBytes(dialog.FileName,bytes);status.Text="Saved "+Path.GetFileName(dialog.FileName);}
                }
            }catch(Exception ex){
                if(!(ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.ExternalException))throw;
                status.Text=copy?"Clipboard busy. Retry or save a PNG.":"Couldn’t save the image. Try another folder.";
            }
        }
        static void PrintCard(DrawingContext dc,string text,double x,double y,double width,double size,Brush ink,bool strong=false,bool right=false,bool center=false){
            var font=new Typeface(sans,FontStyles.Normal,strong?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
            var t=new FormattedText(text,US,FlowDirection.LeftToRight,font,size,ink,1.0);
            t.MaxTextWidth=width;t.MaxLineCount=1;t.Trimming=TextTrimming.CharacterEllipsis;
            t.TextAlignment=center?TextAlignment.Center:right?TextAlignment.Right:TextAlignment.Left;
            dc.DrawText(t,new Point(x,y));
        }
        BitmapSource RenderCard(LoginSummary run,DateTime stamp){
            var rows=run.Rows(SessionSort.XP);
            int height=456+rows.Count*58;
            var visual=new DrawingVisual();
            var colors=new HashSet<string>();
            var palette=new List<Brush>();
            var paper=Ink("F7ECD6");var muted=Ink("BFB1A3");
            var border=new Pen(Ink("866240"),2);
            long? duration=run.Seconds(stamp,prefs.PauseIdle);
            using(var dc=visual.RenderOpen()){
                dc.DrawRectangle(Ink("191413"),null,new Rect(0,0,960,height));
                dc.DrawRectangle(new LinearGradientBrush(Ink("33261F").Color,Ink("201B1A").Color,90),border,new Rect(11,11,938,height-22));
                dc.DrawLine(border,new Point(48,88),new Point(912,88));
                PrintCard(dc,"✦   GORGON PRODIGY",48,34,490,24,gold,true);
                PrintCard(dc,ScopeName.ToUpperInvariant()+"     /     SESSION",500,36,411,20,muted,true,true);
                dc.PushTransform(new TranslateTransform(49,112));dc.PushTransform(new ScaleTransform(1.67,1.67));
                double angle=0;
                foreach(var row in rows){
                    string rgb;Symbol(row.Name,out rgb);
                    Brush color=Ink(SliceColor(rgb,colors));palette.Add(color);
                    double sweep=2*Math.PI*row.XP/run.XP;
                    dc.DrawGeometry(color,null,SessionSlice(angle,sweep,rows.Count==1));
                    angle+=sweep;
                }
                dc.Pop();dc.Pop();
                PrintCard(dc,rows.Count.ToString(US),109,187,120,42,paper,true,false,true);
                PrintCard(dc,rows.Count==1?"skill":"skills",109,244,120,20,muted,false,false,true);
                PrintCard(dc,Num(run.XP)+" XP",324,134,580,44,paper,true);
                PrintCard(dc,SessionPace(run.XP,duration),328,201,560,28,green,true);
                PrintCard(dc,(duration.HasValue?SessionDuration(duration.Value):"Unknown duration")+
                    (scope==1?"":"     ·     "+TokenCount(run.Tokens)),328,256,575,26,gold);
                PrintCard(dc,prefs.PauseIdle?"Idle time excluded":"Full session",328,302,550,18,muted);
                PrintCard(dc,"SKILL",50,375,246,18,muted,true);
                PrintCard(dc,"EARNED XP",327,375,245,18,muted,true,true);
                PrintCard(dc,"SHARE",605,375,114,18,muted,true,true);
                PrintCard(dc,scope==1?"XP / HOUR":"TOKENS",734,375,174,18,muted,true,true);
                for(int i=0;i<rows.Count;i++){
                    var r=rows[i];int y=414+i*58;
                    dc.DrawRectangle(i%2==0?Ink("253D3028"):Ink("1AFFFFFF"),null,new Rect(36,y-6,888,55));
                    dc.DrawEllipse(palette[i],null,new Point(62,y+21),8,8);
                    PrintCard(dc,r.Name,84,y+4,270,24,paper,true);
                    PrintCard(dc,Num(r.XP),353,y+4,219,23,paper,true,true);
                    PrintCard(dc,ShareText(r.XP,run.XP),584,y+5,135,22,palette[i],true,true);
                    PrintCard(dc,scope==1?(duration>0?Short((long)LoginSummary.Hourly(r.XP,duration.Value)):"—"):Num(r.Tokens),746,y+5,162,22,scope==1?green:gold,true,true);
                }
            }
            var bitmap=new RenderTargetBitmap(960,height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);bitmap.Freeze();return bitmap;
        }
    }
}
