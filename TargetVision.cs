using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;

namespace GorgonProdigy {
    // Read a user-marked patch of the foreground game's HUD. Never capture the full
    // game, save pixels to a file or inspect the game's process or network traffic.
    internal static class GameHud {
        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect {public int Left,Top,Right,Bottom;}
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out NativeRect r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point point);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        public static IntPtr Window {
            get {
                var h=FindWindow("UnityWndClass","Project Gorgon");
                if(h==IntPtr.Zero)h=FindWindow("UnityWndClass","Project: Gorgon");
                return h;
            }
        }
        public static bool Active(IntPtr h){return h!=IntPtr.Zero && h==GetForegroundWindow();}
        public static Rectangle Bounds(IntPtr h) {
            NativeRect rect;var pt=Point.Empty;
            if(h==IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || !GetClientRect(h,out rect) || !ClientToScreen(h,ref pt))return Rectangle.Empty;
            return new Rectangle(pt.X,pt.Y,rect.Right,rect.Bottom);
        }
        public static Rectangle Region(Settings prefs,Rectangle client) {
            if(!prefs.HasNameArea || client.IsEmpty)return Rectangle.Empty;
            double sx=client.Width/(double)prefs.GameW,sy=client.Height/(double)prefs.GameH;
            var r=new Rectangle(client.X+(int)Math.Round(prefs.NameX*sx),client.Y+(int)Math.Round(prefs.NameY*sy),
                (int)Math.Round(prefs.NameW*sx),(int)Math.Round(prefs.NameH*sy));
            return r.Width>=24 && r.Height>=8 && r.Width<=1200 && r.Height<=220 && client.Contains(r)?r:Rectangle.Empty;
        }
        public static Rectangle BuffArea(Settings p,Rectangle client) {
            if(!p.HasBuffArea || client.IsEmpty)return Rectangle.Empty;
            double sx=client.Width/(double)p.BuffGameW,sy=client.Height/(double)p.BuffGameH;
            var r=new Rectangle(client.X+(int)Math.Round(p.BuffX*sx),client.Y+(int)Math.Round(p.BuffY*sy),
                (int)Math.Round(p.BuffW*sx),(int)Math.Round(p.BuffH*sy));
            return r.Width>=20 && r.Height>=20 && r.Width<=2000 && r.Height<=1200 && r.Width*r.Height<=480000 &&
                r.Width*r.Height<=client.Width*client.Height/2 && client.Contains(r)
                ?r:Rectangle.Empty;
        }
        public static Bitmap Capture(IntPtr game,Rectangle r) {
            if(!Active(game) || r.IsEmpty || !Bounds(game).Contains(r))return null;
            foreach(int x in new[]{r.Left+1,r.Left+r.Width/2,r.Right-2})
                foreach(int y in new[]{r.Top+1,r.Top+r.Height/2,r.Bottom-2})
                    if(WindowFromPoint(new Point(x,y))!=game)return null;
            var bitmap=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb);
            try {
                using(var g=Graphics.FromImage(bitmap))g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
                if(Active(game))return bitmap;
            } catch{bitmap.Dispose();throw;}
            bitmap.Dispose();return null;
        }
    }
    internal sealed class NameReader {
        OcrEngine engine;
        public async Task<string[]> Read(Bitmap image,bool alternate,bool isolate=false) {
            if(engine==null) {
                engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
                if(engine==null)engine=OcrEngine.TryCreateFromUserProfileLanguages();
                if(engine==null)throw new InvalidOperationException("Windows OCR language unavailable");
            }
            int scale=Math.Min(3,Math.Max(1,110/image.Height));
            int w=scale*image.Width+20,h=scale*image.Height+20;
            var pixels=new byte[w*h*4];
            using(var enlarged=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(enlarged)){
                    g.Clear(Color.Black);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image,new Rectangle(10,10,w-20,h-20),0,0,image.Width,image.Height,GraphicsUnit.Pixel);
                }
                var locked=enlarged.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{Marshal.Copy(locked.Scan0,pixels,0,pixels.Length);}finally{enlarged.UnlockBits(locked);}
            }
            // Bright text, including red names on a dark HUD, is easier to recognize
            // as dark ink on white. Try original colors on a miss for other themes.
            if(isolate)for(int i=0;i<pixels.Length;i+=4){
                // A third pass suppresses most background scenery and health bar
                // colors, retaining bright lettering and red/orange enemy names.
                int red=pixels[i+2],green=pixels[i+1],blue=pixels[i];
                int strength=Math.Max(Math.Min(red,Math.Min(green,blue))-157,
                    Math.Min(red-133,red-Math.Max(blue,green)-32));
                byte c=(byte)Math.Max(0,Math.Min(255,128-strength*6));
                pixels[i]=pixels[i+1]=pixels[i+2]=c;
            }
            else if(!alternate)for(int i=0;i<pixels.Length;i+=4){
                int v=Math.Max(pixels[i+2],Math.Max(pixels[i+1],pixels[i]));
                byte c=(byte)(255-Math.Max(0,Math.Min(255,(v-86)*2)));
                pixels[i]=pixels[i+1]=pixels[i+2]=c;
            }
            using(var writer=new Windows.Storage.Streams.DataWriter()){
                writer.WriteBytes(pixels);
                using(var raster=SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)) {
                    var op=engine.RecognizeAsync(raster);
                    try {
                        int tries=0;
                        while(op.Status==Windows.Foundation.AsyncStatus.Started) {
                            if(++tries>160){op.Cancel();throw new TimeoutException();}
                            await Task.Delay(12).ConfigureAwait(false);
                        }
                        OcrResult result=op.GetResults();
                        var lines=new List<string>();
                        foreach(var line in result.Lines)if(line.Text.Length>1)lines.Add(line.Text.Trim());
                        return lines.ToArray();
                    } finally {op.Close();}
                }
            }
        }
    }
}
