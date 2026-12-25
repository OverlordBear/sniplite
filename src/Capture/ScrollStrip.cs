using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnipLite {
    // Keep each finished section only once, plus one full viewport for matching.
    sealed class ScrollStrip : IDisposable {
        internal enum Change { First, Same, Added, Unmatched, Limit }
        readonly List<Bitmap> strips=new List<Bitmap>();
        Bitmap last;
        int[] samples;
        int start;
        internal int Height {get;private set;}
        internal int Count {get;private set;}
        const int Columns=112;
        internal static int[] Sample(Bitmap image,int[] scratch=null){
            var rect=new Rectangle(Point.Empty,image.Size);
            var rgb=scratch??new int[Columns*image.Height];
            var row=new int[image.Width];
            var bits=image.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try{
                for(int y=0;y<rect.Height;y++){
                    Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),row,0,row.Length);
                    for(int x=0;x<Columns;x++)
                        rgb[y*Columns+x]=row[(x+2)*row.Length/(Columns+4)]&0xFFFFFF;
                }
            }finally{image.UnlockBits(bits);}
            return rgb;
        }
        static bool Near(int a,int b){
            return a==b||(Math.Abs((a&255)-(b&255))<=9&&Math.Abs(((a>>8)&255)-((b>>8)&255))<=9
                &&Math.Abs((a>>16)-(b>>16))<=9);
        }
        internal static bool Similar(int[] a,int[] b){
            if(a==null||b==null||a.Length!=b.Length)return false;
            int budget=a.Length/1500;
            for(int i=0;i<a.Length;i++)if(!Near(a[i],b[i])&&--budget<0)return false;
            return true;
        }

        // Only pixels which changed at their original position vote. This
        // prevents fixed headers, sidebars and blank margins dominating the match.
        static int FindShift(int[] old,int[] next,int h,out int seam){
            const int probes=16;
            var offsets=new int[h*probes];
            var counts=new int[h];
            var rows=new List<int>();
            var changed=new int[Columns];
            for(int y=0;y<h;y++){
                int n=0;
                for(int j=y*Columns;j<(y+1)*Columns;j++)
                    if(!Near(old[j],next[j]))changed[n++]=j;
                if(n<2)continue;
                rows.Add(y);counts[y]=Math.Min(n,probes);
                for(int j=0;j<counts[y];j++)offsets[y*probes+j]=changed[j*n/counts[y]];
            }
            seam=0;
            if(rows.Count<10)return 0;
            int step=Math.Max(1,rows.Count/150);
            int best=0,second=0,shift=0;
            for(int d=1;d<=h*4/5;d++){
                int total=0,matched=0,first=-1,end=0;
                for(int k=0;k<rows.Count;k+=step){
                    int y=rows[k];if(y+d>=h)break;
                    int good=0;
                    for(int j=0;j<counts[y];j++){
                        int i=offsets[y*probes+j];
                        if(Near(next[i],old[i+d*Columns]))good++;
                    }
                    total++;
                    if(good*4<counts[y]*3)continue;
                    if(first<0)first=y;end=y;matched++;
                }
                if(matched<8||matched*10<total*7||end-first<Math.Max(12,h/18))continue;
                int score=matched*100/total+Math.Min(25,matched/4);
                if(score>best){
                    second=best;best=score;shift=d;seam=(first+end)/2;
                }else second=Math.Max(second,score);
            }
            // Repeated patterns can produce multiple equally plausible offsets.
            return best-second>=6?shift:0;
        }
        internal Change Add(Bitmap view,int[] current){
            if(last==null){
                last=(Bitmap)view.Clone();samples=(int[])current.Clone();Height=view.Height;Count=1;return Change.First;
            }
            if(last.Size!=view.Size)throw new ArgumentException("选区尺寸已改变");
            if(Similar(samples,current))return Change.Same;
            int seam;
            int shift=FindShift(samples,current,view.Height,out seam);
            if(shift==0)return Change.Unmatched;
            if(Height+shift>30000||(long)(Height+shift)*view.Width>48000000)return Change.Limit;
            seam=Math.Max(seam,start-shift);
            int keep=seam+shift-start;
            var replacement=(Bitmap)view.Clone();
            try{
                if(keep>0)strips.Add(last.Clone(new Rectangle(0,start,last.Width,keep),PixelFormat.Format32bppRgb));
            }catch{replacement.Dispose();throw;}
            last.Dispose();last=replacement;start=seam;samples=(int[])current.Clone();Height+=shift;Count++;
            return Change.Added;
        }
        internal Bitmap Render(){
            var image=new Bitmap(last.Width,Height,PixelFormat.Format32bppRgb);
            try{
                using(var g=Graphics.FromImage(image)){
                    int y=0;
                    foreach(var strip in strips){g.DrawImageUnscaled(strip,0,y);y+=strip.Height;}
                    g.DrawImage(last,0,y,new Rectangle(0,start,last.Width,last.Height-start),GraphicsUnit.Pixel);
                }
                return image;
            }catch{image.Dispose();throw;}
        }
        public void Dispose(){
            if(last!=null)last.Dispose();
            foreach(var strip in strips)strip.Dispose();
            strips.Clear();samples=null;
        }
    }
}
