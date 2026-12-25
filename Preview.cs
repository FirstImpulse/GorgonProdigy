using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static byte[] Png(Visual visual,int w,int h) {
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bitmap));
            using(var s=new MemoryStream()){enc.Save(s);return s.ToArray();}
        }
        void Icon(string dir) {
            using(var output=new BinaryWriter(File.Create(Path.Combine(dir,"Prodigy.ico")))){
                int[] sizes={16,24,32,48,64,128,256};
                output.Write((short)0);output.Write((short)1);output.Write((short)sizes.Length);
                var images=new System.Collections.Generic.List<byte[]>();
                int offset=6+sizes.Length*16;
                foreach(int sz in sizes){
                    var drawn=new DrawingVisual();
                    using(var dc=drawn.RenderOpen()){
                        dc.DrawRoundedRectangle(Ink("1B2230"),null,new Rect(0,0,sz,sz),sz*.21,sz*.21);
                        dc.DrawRectangle(new VisualBrush(El("Logo")),null,new Rect(sz*.125,sz*.08,sz*.75,sz*.84));
                    }
                    var png=Png(drawn,sz,sz);images.Add(png);
                    output.Write((byte)sz);output.Write((byte)sz);output.Write((short)0);
                    output.Write((short)1);output.Write((short)32);output.Write(png.Length);output.Write(offset);
                    offset+=png.Length;
                }
                foreach(byte[] bytes in images)output.Write(bytes);
            }
        }
        void Shot(string dir,string name) {
            var root=El("Frame");
            for(int j=0;j<3;j++) {
                root.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                root.Arrange(new Rect(root.DesiredSize));root.UpdateLayout();
            }
            int w=(int)Math.Ceiling(root.DesiredSize.Width),h=(int)Math.Ceiling(root.DesiredSize.Height);
            File.WriteAllBytes(Path.Combine(dir,name+".png"),Png(root,w,h));
            Console.WriteLine(name+"  "+w+" x "+h);
        }
        public void Sample(string dir,bool real) {
            feed=new Reader(prefs);
            if(real)feed.Load();
            else {
                var data=feed.Data;
                data.Parse("*** Logged In As Scout. Server Sample.",1,"");
                foreach(var x in new[]{"Endurance","First Aid","Priest","Survival Instincts"})
                    data.Parse("[Status] You earned "+(x=="Endurance"?145000:43100625)+" Prodigy XP in "+x+".",data.Awards+2,"");
            }
            hotkey=true; Refresh();Shot(dir,"Preview");Icon(dir);
            OpenSkill(active.Skills.Values.First(s=>s.Name=="Priest"));Shot(dir,"edit");Back();
            OpenOptions();Shot(dir,"settings");Back();
            Compact();Shot(dir,"small");Compact();
            Choose(2);Shot(dir,"all");
            if(CanAdd()){OpenSheet();Shot(dir,"sheet");Back();}
            prefs.Width=326;Refresh();Shot(dir,"narrow");
            foreach(var sk in active.Select(0,4))sk.Pref.Pinned=true;
            Choose(1);Shot(dir,"pinned");
            prefs.Width=422;Choose(0);Refresh();
        }
    }
    static class Preview {
        [STAThread] public static void Main(string[] args){
            try {var app=new Application();var view=new Overlay(new Settings(),true);view.Sample(args[0],args.Length>1);app.Shutdown();}
            catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
        }
    }
}
