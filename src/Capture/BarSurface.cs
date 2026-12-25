using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnipLite {
    sealed partial class Selection {
        Bitmap barSurface,toolsSurface;
        // A sliding box filter writes transposed rows so the same pass works
        // vertically. Three pairs approximate a Gaussian at the reduced scale.
        const int Radius=3,Passes=3;
        static void BlurRows(byte[] src,byte[] dest,int width,int height){
            const int count=2*Radius+1;
            for(int y=0;y<height;y++){
                for(int c=0;c<3;c++){
                    int start=4*y*width+c;
                    int sum=0;
                    for(int i=-Radius;i<=Radius;i++)
                        sum+=src[start+4*Math.Min(width-1,Math.Max(0,i))];
                    for(int x=0;x<width;x++){
                        dest[4*(x*height+y)+c]=(byte)((sum+Radius)/count);
                        sum+=src[start+4*Math.Min(width-1,x+Radius+1)]
                            -src[start+4*Math.Max(0,x-Radius)];
                    }
                }
            }
        }

        void Backdrop(Graphics target,Rectangle bounds){
            // Include nearby pixels so a window edge just outside the bar
            // softens into it. Only the small temporary image is modified.
            int step=Math.Max(2,S(4));
            int margin=step*(Radius*Passes+1);
            var sample=Rectangle.Inflate(bounds,margin,margin);
            sample.Intersect(new Rectangle(Point.Empty,frozen.Size));
            int w=Math.Max(1,sample.Width/step),h=Math.Max(1,sample.Height/step);
            using(var small=new Bitmap(w,h,PixelFormat.Format32bppRgb)){
                var rect=new Rectangle(0,0,w,h);
                using(var g=Graphics.FromImage(small)){
                    g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    g.DrawImage(frozen,rect,sample,GraphicsUnit.Pixel);
                }
                var data=small.LockBits(rect,ImageLockMode.ReadWrite,small.PixelFormat);
                try{
                    var pixels=new byte[w*h*4];
                    var temp=new byte[pixels.Length];
                    Marshal.Copy(data.Scan0,pixels,0,pixels.Length);
                    for(int i=0;i<Passes;i++){
                        BlurRows(pixels,temp,w,h);
                        BlurRows(temp,pixels,h,w);
                    }
                    Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
                }finally{small.UnlockBits(data);}
                sample.Offset(-bounds.X,-bounds.Y);
                target.InterpolationMode=InterpolationMode.HighQualityBicubic;
                target.PixelOffsetMode=PixelOffsetMode.Half;
                target.DrawImage(small,sample,rect,GraphicsUnit.Pixel);
            }
        }

        // Cache each surface once per selection. Hover reuses these pixels.
        Bitmap MakeSurface(Rectangle bounds){
            var surface=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppRgb);
            bool glass=Frost.Allowed;
            using(var g=Graphics.FromImage(surface)){
                if(glass)Backdrop(g,bounds);
                var top=UI.dark?Color.FromArgb(42,44,48):Color.FromArgb(255,255,255);
                var bottom=UI.dark?Color.FromArgb(24,25,27):Color.FromArgb(248,249,251);
                using(var wash=new LinearGradientBrush(new Rectangle(Point.Empty,surface.Size),
                    Color.FromArgb(glass?(UI.dark?183:174):255,top),Color.FromArgb(glass?(UI.dark?165:145):255,bottom),88f))
                    g.FillRectangle(wash,0,0,surface.Width,surface.Height);
            }
            return surface;
        }
    }
}
