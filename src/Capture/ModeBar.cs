using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SnipLite {
    sealed partial class Selection {
        // This bar is painted over the frozen desktop, never into the exported bitmap.
        readonly string[] titles={"截图","录屏","区域","窗口","全屏",""};
        readonly int[] offsets={7,89,185,265,345,438};
        int hot=-1;
        Bitmap barBuffer;
        int paintedHot=-1;
        bool paintedVideo,paintedPick,paintedDark;
        void Highlight(int next){
            if(next==hot)return;
            int previous=hot;
            hot=next;
            if(previous>=0)Invalidate(Slot(previous));
            if(next>=0)Invalidate(Slot(next));
        }
        internal bool RequestWindow {get; private set;}
        Rectangle Bar {get{return new Rectangle((Width-S(483))/2,S(18),S(483),S(52));}}
        Rectangle Slot(int i){
            var b=Bar;
            return new Rectangle(b.X+S(offsets[i]),b.Y+S(7),S(i==5?38:78),S(38));
        }
        int HitMode(Point point){
            if(!Bar.Contains(point))return -1;
            for(int i=0;i<6;i++)if(Slot(i).Contains(point))return i;
            return -2;
        }
        void ChooseMode(int index){
            if(index<0)return;
            if(index==5){Close();return;}
            if(index==4){area=ClientRectangle;Selected();return;}
            if(index==3&&video){RequestWindow=true;Close();return;}
            if(index<2)video=index==1;
            pick=index==3;
            var old=area;area=Rectangle.Empty;
            if(!old.IsEmpty){Dirty(old);Dirty(LabelBounds(old));}
            Invalidate(Bar);
        }
        // The opaque bar owns its own small back buffer. The hover path never
        // presents the frozen screen between drawing the background and icons.
        void DrawBar(Graphics target,Rectangle clip){
            var b=Bar;
            bool rebuild=barBuffer==null||barBuffer.Size!=b.Size||paintedDark!=UI.dark;
            if(rebuild){
                if(barBuffer!=null)barBuffer.Dispose();
                barBuffer=new Bitmap(b.Width,b.Height,PixelFormat.Format32bppRgb);
            }
            if(rebuild||paintedHot!=hot||paintedVideo!=video||paintedPick!=pick){
                using(var g=Graphics.FromImage(barBuffer)){
                    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    if(rebuild){
                        g.Clear(UI.dark?Color.FromArgb(40,40,40):Color.FromArgb(250,250,250));
                        using(var rim=new Pen(UI.dark?Color.FromArgb(108,108,108):Color.FromArgb(160,160,160)))
                            g.DrawRectangle(rim,0,0,b.Width-1,b.Height-1);
                        using(var split=new Pen(UI.dark?Color.FromArgb(92,92,92):Color.FromArgb(209,209,209)))
                            foreach(int x in new[]{178,430})g.DrawLine(split,S(x),S(12),S(x),b.Height-S(12));
                    }
                    for(int i=0;i<titles.Length;i++){
                        if(rebuild||i==hot||i==paintedHot||(video!=paintedVideo&&i<2)||
                           (pick!=paintedPick&&(i==2||i==3)))DrawSlot(g,i);
                    }
                }
                paintedHot=hot;paintedVideo=video;paintedPick=pick;paintedDark=UI.dark;
            }
            var dest=Rectangle.Intersect(clip,b);
            var source=dest;source.Offset(-b.X,-b.Y);
            target.DrawImage(barBuffer,dest,source,GraphicsUnit.Pixel);
        }
        void DrawSlot(Graphics g,int i){
            var r=Slot(i);r.Offset(-Bar.X,-Bar.Y);
            bool dark=UI.dark,active=i==(video?1:0);
            int bg=active?(dark?242:34):hot==i?(dark?82:220):i==(pick?3:2)?(dark?62:235):(dark?40:250);
            var ink=active?(dark?Color.Black:Color.White):(dark?Color.White:Color.FromArgb(30,30,30));
            using(var brush=new SolidBrush(Color.FromArgb(bg,bg,bg)))g.FillRectangle(brush,r);
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(r.X+S(i==5?10:13),r.Y+S(10));
            g.ScaleTransform(scale,scale);
            using(var p=new Pen(ink,1.45f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                if(i==0){
                    g.DrawLines(p,new[]{new Point(2,5),new Point(5,5),new Point(7,2),new Point(11,2),new Point(13,5),new Point(17,5),new Point(17,15),new Point(1,15),new Point(1,5),new Point(2,5)});
                    g.DrawEllipse(p,6,7,6,6);
                }else if(i==1){
                    g.DrawRectangle(p,1,4,11,10);
                    g.DrawLines(p,new[]{new Point(12,8),new Point(17,5),new Point(17,13),new Point(12,10)});
                }else if(i==2){
                    for(int k=0;k<4;k++){
                        g.DrawLines(p,new[]{new Point(2,7),new Point(2,2),new Point(7,2)});
                        g.TranslateTransform(18,0);g.RotateTransform(90);
                    }
                    g.DrawLine(p,6,9,12,9);g.DrawLine(p,9,6,9,12);
                }else if(i==3){
                    g.DrawRectangle(p,1,2,16,14);
                    g.DrawLine(p,1,6,17,6);
                }else if(i==4){
                    g.DrawRectangle(p,1,2,16,11);
                    g.DrawLine(p,9,13,9,16);g.DrawLine(p,5,16,13,16);
                }else{
                    g.DrawLine(p,4,4,14,14);g.DrawLine(p,4,14,14,4);
                }
            }
            g.Restore(state);
            if(i!=5){
                using(var label=new SolidBrush(ink))
                using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
                    g.DrawString(titles[i],ui,label,new RectangleF(r.X+S(33),r.Y,S(37),r.Height),format);
                }
            }
        }
    }
}
