using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnipLite {
    // Bitmap sources live only for the current frozen selection.
    sealed class Frame : IDisposable {
        [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")]static extern bool BitBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,int op);
        [DllImport("gdi32.dll")]static extern int SaveDC(IntPtr dc);
        [DllImport("gdi32.dll")]static extern bool RestoreDC(IntPtr dc,int state);
        [DllImport("gdi32.dll")]static extern int ExcludeClipRect(IntPtr dc,int left,int top,int right,int bottom);
        sealed class Surface:IDisposable{
            public IntPtr dc;
            IntPtr bitmap,old;
            public Surface(Bitmap source){
                dc=CreateCompatibleDC(IntPtr.Zero);
                bitmap=source.GetHbitmap();
                old=SelectObject(dc,bitmap);
                if(old==IntPtr.Zero){Dispose();throw new InvalidOperationException("无法分配选区绘图缓冲区");}
            }
            public void Dispose(){
                if(dc!=IntPtr.Zero){SelectObject(dc,old);DeleteObject(bitmap);DeleteDC(dc);dc=IntPtr.Zero;}
            }
        }
        Surface pixels,shade;
        #if DIAGNOSTICS
        internal int PaintCount;
        #endif
        internal Frame(Bitmap original){
            // Preserve native pixels and neutral blacks. Calculate the dim exposure only
            // once, applying exactly the same gain to red, green and blue.
            using(var dim=new Bitmap(original.Width,original.Height,PixelFormat.Format32bppRgb))
            using(var adjust=new ImageAttributes()){
                float gain=1f-App.cfg.Dim/100f;
                var curve=new ColorMatrix{Matrix00=gain,Matrix11=gain,Matrix22=gain};
                adjust.SetColorMatrix(curve);
                using(var g=Graphics.FromImage(dim)){
                    g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    g.DrawImage(original,new Rectangle(Point.Empty,original.Size),0,0,original.Width,original.Height,GraphicsUnit.Pixel,adjust);
                }
                shade=new Surface(dim);
            }
            try{pixels=new Surface(original);}catch{shade.Dispose();throw;}
        }
        static void Blit(IntPtr dest,Surface src,Rectangle r){
            if(r.Width>0&&r.Height>0)BitBlt(dest,r.X,r.Y,r.Width,r.Height,src.dc,r.X,r.Y,0x00CC0020);
        }
        internal void Paint(Graphics g,Rectangle bounds,Rectangle area,Rectangle cover=default(Rectangle)){
            #if DIAGNOSTICS
            PaintCount++;
            #endif
            var dc=g.GetHdc();
            int state=0;
            try{
                // GDI BitBlt bypasses the GDI+ clip. Keep the opaque toolbar
                // untouched even when window selection invalidates the desktop.
                if(!cover.IsEmpty){
                    state=SaveDC(dc);
                    if(state!=0)ExcludeClipRect(dc,cover.Left,cover.Top,cover.Right,cover.Bottom);
                }
                var r=Rectangle.Intersect(bounds,area);
                if(r.Width<=0||r.Height<=0){Blit(dc,shade,bounds);return;}
                Blit(dc,shade,Rectangle.FromLTRB(bounds.Left,bounds.Top,bounds.Right,r.Top));
                Blit(dc,shade,Rectangle.FromLTRB(bounds.Left,r.Bottom,bounds.Right,bounds.Bottom));
                Blit(dc,shade,Rectangle.FromLTRB(bounds.Left,r.Top,r.Left,r.Bottom));
                Blit(dc,shade,Rectangle.FromLTRB(r.Right,r.Top,bounds.Right,r.Bottom));
                Blit(dc,pixels,r);
            }finally{if(state!=0)RestoreDC(dc,state);g.ReleaseHdc(dc);}
        }
        public void Dispose(){pixels.Dispose();shade.Dispose();}
    }
}
