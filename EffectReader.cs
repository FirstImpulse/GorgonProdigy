using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GorgonProdigy {
    internal sealed class IconMatch {
        public int Id,Count=1;
        public string[] Names;
        public double Score;
        public Rectangle Box;
    }
    // Only numerical descriptors and possible effect names are shipped. No pixels
    // of the user's game survive the scan. Integral images make cell costs constant.
    internal sealed class IconPixels {
        int stride;
        int[][] sums=new int[3][];
        public IconPixels(Bitmap bitmap) {
            int w=bitmap.Width,h=bitmap.Height;
            stride=w+1;
            for(int c=0;c<3;c++)sums[c]=new int[stride*(h+1)];
            var data=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{
                var row=new byte[4*w];
                for(int y=0;y<h;y++){
                    Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                    for(int c=0;c<3;c++){
                        var table=sums[c];
                        int total=0,k=(y+1)*stride+1;
                        for(int x=0;x<w;x++,k++){
                            total+=row[4*x+c];
                            table[k]=total+table[k-stride];
                        }
                    }
                }
            } finally{bitmap.UnlockBits(data);}
        }
        // Sample six columns and the top five rows of the interior. Skip the
        // bottom edge, where a stack number or time can obscure the artwork.
        public void Sample(int x,int y,int[] edge,byte[] rgb,int[] light){
            int i=0,p=0;
            for(int j=0;j<5;j++) {
                int a=(y+edge[j])*stride+x,b=(y+edge[j+1])*stride+x;
                for(int k=0;k<6;k++){
                    int left=edge[k],right=edge[k+1],area=(right-left)*(edge[j+1]-edge[j]),sum=0;
                    for(int c=0;c<3;c++){
                        var s=sums[c];
                        byte v=(byte)((s[b+right]-s[b+left]-s[a+right]+s[a+left])/area);
                        rgb[i++]=v;sum+=v;
                    }
                    light[p++]=sum;
                }
            }
        }
        public static int[] Edges(int size){return Enumerable.Range(1,7).Select(n=>(size*n+4)/8).ToArray();}
    }
    internal sealed class EffectReader {
        sealed class Template {
            public int Id,Visit;
            public string[] Names;
            public double[] Value;
            public double Energy;
        }
        const int Tables=5,Keys=1024;
        readonly List<Template> catalog=new List<Template>();
        readonly List<Template>[] index=new List<Template>[Keys*Tables];
        readonly int[] pairs=new int[Tables*20];
        readonly byte[] raw=new byte[90];
        readonly int[] light=new int[30];
        readonly double[] vector=new double[90];
        int visit;
        static double Normalize(byte[] rgb,double[] output){
            int sum=0;
            for(int j=0;j<90;j++)sum+=rgb[j];
            double mean=sum/90.0,norm=0;
            for(int j=0;j<90;j++){
                double val=rgb[j]-mean;
                norm+=val*val;output[j]=val;
            }
            if(norm<90*13*13)return 0;
            double factor=1/Math.Sqrt(norm);
            for(int j=0;j<90;j++)output[j]*=factor;
            return norm;
        }
        int Hash(int table) {
            int key=0,end=20*(table+1);
            for(int j=end-20;j<end;j+=2)key=(key<<1)+(light[pairs[j]]>light[pairs[j+1]]?1:0);
            return table*Keys+key;
        }
        public EffectReader(){
            var random=new Random(405);
            for(int t=0;t<Tables;t++){
                var order=Enumerable.Range(0,30).OrderBy(n=>random.Next()).ToArray();
                Array.Copy(order,0,pairs,t*20,20);
            }
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Effects.tsv"))
            using(var data=new StreamReader(stream)){
                string line;
                while((line=data.ReadLine())!=null){
                    var parts=line.Split('\t');
                    var icon=new Template{Id=Int32.Parse(parts[0]),Names=parts[1].Split('|'),Value=new double[90]};
                    var rgb=Convert.FromBase64String(parts[2]);
                    icon.Energy=Normalize(rgb,icon.Value);
                    if(icon.Energy==0)continue;
                    catalog.Add(icon);
                    for(int j=0;j<30;j++)light[j]=rgb[j*3]+rgb[j*3+1]+rgb[j*3+2];
                    for(int j=0;j<Tables;j++){
                        int code=Hash(j);
                        if(index[code]==null)index[code]=new List<Template>();
                        index[code].Add(icon);
                    }
                }
            }
        }
        void Search(IconPixels pixels,int width,int height,int size,List<IconMatch> hits){
            if(size<16 || size>width || size>height)return;
            var edge=IconPixels.Edges(size);
            int step=Math.Max(size<=24 && width*height<120000?1:2,size/13);
            for(int y=0;y<=height-size;y+=step)
                for(int x=0;x<=width-size;x+=step){
                    pixels.Sample(x,y,edge,raw,light);
                    double energy=Normalize(raw,vector);
                    if(energy==0)continue;
                    Template best=null;
                    double top=0;
                    visit++;
                    for(int j=0;j<Tables;j++){
                        var bucket=index[Hash(j)];
                        if(bucket==null)continue;
                        foreach(var t in bucket){
                            if(t.Visit==visit || energy<t.Energy*.18 || energy>t.Energy*2)continue;
                            t.Visit=visit;
                            double score=0;var v=t.Value;
                            for(int i=0;i<90;i++)score+=v[i]*vector[i];
                            if(score>top){top=score;best=t;}
                        }
                    }
                    if(top<.826 || hits.Count>=2048)continue;
                    // The coarse grid avoids testing every pixel. Refine promising
                    // locations before making a full comparison against all icons.
                    int bx=x,by=y;
                    if(top<.983){
                        int radius=step/2;
                        for(int dy=-radius;dy<=radius;dy++)
                            for(int dx=-radius;dx<=radius;dx++){
                                if((dx==0 && dy==0) || x+dx<0 || y+dy<0 || x+dx>width-size || y+dy>height-size)continue;
                                pixels.Sample(x+dx,y+dy,edge,raw,light);
                                if(Normalize(raw,vector)==0)continue;
                                double score=0;var v=best.Value;
                                for(int i=0;i<90;i++)score+=v[i]*vector[i];
                                if(score>top){top=score;bx=x+dx;by=y+dy;}
                            }
                    }
                    if(top<.936)continue;
                    hits.Add(new IconMatch{Id=best.Id,Names=best.Names,Score=top,Box=new Rectangle(bx,by,size,size)});
                }
        }
        // Scan a few plausible sizes per pass until the actual HUD scale is known.
        static readonly int[] Sizes={40,48,32,36,44,52,60,64,28,24,56,72,80,20,88,96,108,120};
        int cursor,learned,misses,refine;
        public List<IconMatch> Scan(Bitmap image){
            var hits=new List<IconMatch>();
            var pixels=new IconPixels(image);
            if(learned>0){
                Search(pixels,image.Width,image.Height,learned,hits);
                if(refine>0 && learned>=20 && learned<=120){
                    Search(pixels,image.Width,image.Height,learned+4,hits);
                    Search(pixels,image.Width,image.Height,learned-4,hits);
                    refine--;
                }
            }
            if(learned==0 || hits.Count==0 || misses>0){
                for(int i=0;i<3;i++){
                    int size=Sizes[cursor++%Sizes.Length];
                    if(size!=learned)Search(pixels,image.Width,image.Height,size,hits);
                }
            }
            var result=new List<IconMatch>();
            foreach(var m in hits.OrderByDescending(h=>h.Score)){
                if(result.Any(r=>r.Box.Width==m.Box.Width && Rectangle.Intersect(r.Box,m.Box).Width>m.Box.Width/2 &&
                    Rectangle.Intersect(r.Box,m.Box).Height>m.Box.Height/2))continue;
                pixels.Sample(m.Box.X,m.Box.Y,IconPixels.Edges(m.Box.Width),raw,light);
                Normalize(raw,vector);
                bool unique=true;
                foreach(var candidate in catalog){
                    if(candidate.Id==m.Id)continue;
                    double score=0;var v=candidate.Value;
                    for(int i=0;i<90;i++)score+=v[i]*vector[i];
                    if(score>m.Score-.022){unique=false;break;}
                }
                if(!unique)continue;
                result.Add(m);
                if(result.Count>=160)break;
            }
            // A common size across multiple icons is stronger evidence than an
            // accidental match to a detail inside larger artwork.
            if(result.Count==0){
                if(++misses>=2)learned=0;
                return result;
            }
            var bestGroup=result.GroupBy(m=>m.Box.Width).OrderByDescending(g=>g.Sum(h=>h.Score-.93)).First();
            if(learned==0)refine=2;
            learned=bestGroup.Key;
            result=bestGroup.Take(80).ToList();
            bool certain=result.Count(m=>m.Score>.978)>=2 || result.Any(m=>m.Score>.992);
            if(!certain){
                misses=1;
                result.RemoveAll(h=>h.Score<.974);
            } else misses=0;
            if(cursor%Sizes.Length==0 && result.Count>=1)misses=0;
            return result;
        }
    }
}
