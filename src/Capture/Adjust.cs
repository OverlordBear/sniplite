using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace SnipLite {
    sealed partial class Selection {
        const int West=1,East=2,North=4,South=8,MoveBox=16;
        int adjusting;
        Rectangle original;
        Point start;
        int HandleAt(Point pt){
            if(tools.Contains(pt))return 0;
            int grip=Math.Max(4,S(5));
            if(!Rectangle.Inflate(area,grip,grip).Contains(pt))return 0;
            int edge=0;
            if(pt.X<area.Left+grip||pt.X>=area.Right-grip)
                edge=pt.X<area.Left+area.Width/2?West:East;
            if(pt.Y<area.Top+grip||pt.Y>=area.Bottom-grip)
                edge|=pt.Y<area.Top+area.Height/2?North:South;
            return edge!=0?edge:tool==0?MoveBox:0;
        }
        Cursor AdjustCursor(int edge){
            switch(edge){
                case West:case East:return Cursors.SizeWE;
                case North:case South:return Cursors.SizeNS;
                case West|North:case East|South:return Cursors.SizeNWSE;
                case East|North:case West|South:return Cursors.SizeNESW;
                case MoveBox:return Cursors.SizeAll;
                default:return tool==3?Cursors.IBeam:Cursors.Cross;
            }
        }
        void DrawHandles(Graphics g){
            int size=Math.Max(5,S(6))|1;
            for(int y=0;y<=2;y++)for(int x=0;x<=2;x++){
                if(x==1&&y==1)continue;
                var box=new Rectangle(area.Left+(area.Width-1)*x/2-size/2,
                    area.Top+(area.Height-1)*y/2-size/2,size,size);
                g.FillRectangle(Brushes.White,box);g.DrawRectangle(Pens.DimGray,box);
            }
        }
        static int Clamp(int n,int lo,int hi){return Math.Max(lo,Math.Min(hi,n));}
        Rectangle Adjusted(Rectangle r,int edge,int dx,int dy){
            if(edge==MoveBox){
                r.X=Clamp(r.X+dx,0,Width-r.Width);r.Y=Clamp(r.Y+dy,0,Height-r.Height);
                return r;
            }
            return Rectangle.FromLTRB(
                (edge&West)!=0?Clamp(r.Left+dx,0,r.Right-3):r.Left,
                (edge&North)!=0?Clamp(r.Top+dy,0,r.Bottom-3):r.Top,
                (edge&East)!=0?Clamp(r.Right+dx,r.Left+3,Width):r.Right,
                (edge&South)!=0?Clamp(r.Bottom+dy,r.Top+3,Height):r.Bottom);
        }
        void StartAdjust(int handle,Point pt){
            adjusting=handle;original=area;start=pt;Capture=true;hover=-1;note="";
            DoubleBuffered=false;Invalidate();
        }
        void FinishAdjust(Rectangle before){
            adjusting=0;Capture=false;DoubleBuffered=true;
            if(area!=before){
                // Annotations (especially redactions) stay on their screen pixels.
                foreach(var m in history){
                    m.A.Offset(before.X-area.X,before.Y-area.Y);
                    m.B.Offset(before.X-area.X,before.Y-area.Y);
                }
                RebuildImage();
                PlaceTools();
            }
            Invalidate();
        }
        void RebuildImage(){
            var next=frozen.Clone(area,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(next))foreach(var m in history) m.Paint(g,next,markScale);
            if(edited!=null)edited.Dispose();
            edited=next;
        }
        bool Nudge(Keys key){
            int step=(key&Keys.Shift)!=0?10:1;
            int dx=0,dy=0;
            switch(key&Keys.KeyCode){
                case Keys.Up:dy=-step;break;
                case Keys.Down:dy=step;break;
                case Keys.Left:dx=-step;break;
                case Keys.Right:dx=step;break;
                default:return false;
            }
            var before=area;
            area=Adjusted(area,(key&Keys.Control)!=0?East|South:MoveBox,dx,dy);
            if(area!=before)FinishAdjust(before);
            return true;
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            base.OnMouseCaptureChanged(e);
            if(!Capture&&adjusting!=0&&!IsDisposed&&frozen!=null)FinishAdjust(original);
        }
    }
}
