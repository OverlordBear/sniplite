using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SnipLite {
    sealed partial class Selection {
        Bitmap barSurface,toolsSurface;
        // Build once from the frozen desktop. Never blur the selection itself
        // or sample the live screen on pointer movement.
        Bitmap MakeSurface(Rectangle bounds){
            var surface=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppRgb);
            bool glass=Frost.Allowed;
            using(var g=Graphics.FromImage(surface)){
                if(glass){
                    int step=Math.Max(6,S(12));
                    using(var small=new Bitmap(Math.Max(2,bounds.Width/step),Math.Max(2,bounds.Height/step)))
                    using(var draw=Graphics.FromImage(small))
                    using(var wrap=new ImageAttributes()){
                        draw.InterpolationMode=InterpolationMode.HighQualityBilinear;
                        draw.DrawImage(frozen,new Rectangle(Point.Empty,small.Size),bounds,GraphicsUnit.Pixel);
                        wrap.SetWrapMode(WrapMode.TileFlipXY);
                        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        g.DrawImage(small,new Rectangle(Point.Empty,surface.Size),0,0,small.Width,small.Height,GraphicsUnit.Pixel,wrap);
                    }
                }
                var top=UI.dark?Color.FromArgb(42,44,48):Color.FromArgb(255,255,255);
                var bottom=UI.dark?Color.FromArgb(24,25,27):Color.FromArgb(237,240,243);
                using(var wash=new LinearGradientBrush(new Rectangle(Point.Empty,surface.Size),
                    Color.FromArgb(glass?218:255,top),Color.FromArgb(glass?197:255,bottom),88f))
                    g.FillRectangle(wash,0,0,surface.Width,surface.Height);
            }
            return surface;
        }
    }
}
