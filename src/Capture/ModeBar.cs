using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SnipLite {
    sealed partial class Selection {
        // This bar is painted over the frozen desktop, never into the exported bitmap.
        readonly string[] titles={"截图","录屏","区域","窗口","全屏",""};
        readonly int[] offsets={7,89,185,265,345,438};
        int hot=-1;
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
            Dirty(Bar);
        }
        void DrawBar(Graphics g){
            var b=Bar;
            bool dark=UI.dark;
            var text=dark?Color.FromArgb(242,242,245):Color.FromArgb(35,35,38);
            var surface=dark?Color.FromArgb(247,33,33,36):Color.FromArgb(247,248,248,250);
            for(int j=6;j>=1;j--){
                var shadow=b;shadow.Inflate(S(j),S(j));shadow.Offset(0,S(3));
                Fill(g,shadow,Color.FromArgb(4+(6-j)*2,0,0,0),S(36+j*2));
            }
            using(var path=Round(b,S(34)))
            using(var fill=new LinearGradientBrush(b,dark?Color.FromArgb(248,50,50,53):Color.FromArgb(252,255,255,255),surface,90f))
            using(var line=new Pen(Color.FromArgb(dark?62:235,255,255,255),Math.Max(1,scale*.8f))){
                g.FillPath(fill,path);g.DrawPath(line,path);
            }
            using(var split=new Pen(Color.FromArgb(45,text),Math.Max(1,scale*.75f))){
                foreach(int x in new[]{178,430})g.DrawLine(split,b.X+S(x),b.Top+S(14),b.X+S(x),b.Bottom-S(14));
            }
            for(int i=0;i<6;i++){
                var r=Slot(i);
                bool active=i==(video?1:0);
                var ink=active?(dark?Color.FromArgb(27,27,30):Color.White):text;
                if(active)Fill(g,r,text,S(23));
                else if(hot==i||i==(pick?3:2))Fill(g,r,Color.FromArgb(hot==i?35:20,text),S(22));
                var state=g.Save();
                g.TranslateTransform(r.X+S(i==5?10:13),r.Y+S(10));
                g.ScaleTransform(scale,scale);
                using(var p=new Pen(ink,1.45f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                    if(i==0){
                        g.DrawLines(p,new[]{new Point(2,5),new Point(5,5),new Point(7,2),new Point(11,2),new Point(13,5),new Point(17,5),new Point(17,15),new Point(1,15),new Point(1,5),new Point(2,5)});
                        g.DrawEllipse(p,6,7,6,6);
                    }else if(i==1){
                        using(var path=Round(new Rectangle(1,4,11,10),4))g.DrawPath(p,path);
                        g.DrawLines(p,new[]{new Point(12,8),new Point(17,5),new Point(17,13),new Point(12,10)});
                    }else if(i==2){
                        for(int k=0;k<4;k++){
                            g.DrawLines(p,new[]{new Point(2,7),new Point(2,2),new Point(7,2)});
                            g.TranslateTransform(18,0);g.RotateTransform(90);
                        }
                        g.DrawLine(p,6,9,12,9);g.DrawLine(p,9,6,9,12);
                    }else if(i==3){
                        using(var path=Round(new Rectangle(1,2,16,14),4))g.DrawPath(p,path);
                        g.DrawLine(p,1,6,17,6);
                    }else if(i==4){
                        using(var path=Round(new Rectangle(1,2,16,11),3))g.DrawPath(p,path);
                        g.DrawLine(p,9,13,9,16);g.DrawLine(p,5,16,13,16);
                    }else{
                        g.DrawLine(p,4,4,14,14);g.DrawLine(p,4,14,14,4);
                    }
                }
                g.Restore(state);
                if(i!=5)Center(g,titles[i],new Rectangle(r.X+S(33),r.Y,S(37),r.Height),ui,ink);
            }
        }
    }
}
