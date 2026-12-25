using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace SnipLite {
    sealed class Mark {
        public int Tool;
        public Point A,B;
        public string Text;
        public Color Ink;
        public static Rectangle Rect(Point a,Point b){
            return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
        }
        public void Paint(Graphics g,Bitmap image,float scale){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var pen=new Pen(Ink,3*scale))
            using(var brush=new SolidBrush(Ink)){
                if(Tool==1){
                    if(A==B)return;
                    using(var arrow=new AdjustableArrowCap(4,5,true)){pen.CustomEndCap=arrow;g.DrawLine(pen,A,B);}
                }
                if(Tool==2){g.SmoothingMode=SmoothingMode.None;
                    var r=Rectangle.Intersect(Rect(A,B),new Rectangle(Point.Empty,image.Size));
                    int d=Math.Max(9,(int)(12*scale));
                    for(int y=r.Y;y<r.Bottom;y+=d)for(int x=r.X;x<r.Right;x+=d){
                        int w=Math.Min(d,r.Right-x),h=Math.Min(d,r.Bottom-y);
                        brush.Color=image.GetPixel(x+w/2,y+h/2);
                        g.FillRectangle(brush,x,y,w,h);
                    }
                }
                if(Tool==3){
                    using(var f=new Font("Microsoft YaHei UI",18*scale,FontStyle.Bold,GraphicsUnit.Pixel))
                        g.DrawString(Text,f,brush,A);
                }
                if(Tool==4)g.DrawRectangle(pen,Rect(A,B));
            }
        }
    }

    sealed partial class Selection : Form {
        readonly Screen screen;
        readonly bool full;
        bool video,pick;
        internal bool RequestScroll {get; private set;}
        Bitmap frozen,edited;
        Frame frame;
        Rectangle area,tools;
        Point anchor;
        bool dragging,editing,working;
        float scale,markScale;
        int tool,hover=-1,palette;
        Color[] colors={Color.FromArgb(242,61,76),Color.FromArgb(6,128,248),Color.FromArgb(255,194,23),Color.White,Color.Black};
        List<Mark> history=new List<Mark>();
        Mark live;
        TextBox input;
        Font ui,icons;
        public Action<Rectangle,IntPtr> Finished;
        Rectangle result;
        string note="";
        readonly string[] labels={"重选","箭头","马赛克","文字","方框","颜色","撤销","识字","贴图","保存","复制","关闭","录屏","长截图"};
        readonly string[] glyphs={"\uE7A8","\uE74A","\uE80A","\uE8D2","\uE739","","\uE7A7","\uE8C1","\uE718","\uE74E","\uE8C8","\uE8BB","\uE714","\uE74B"};
        [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int cmd);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
        [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out UI.R rect,int size);
        public Selection(Screen sc,bool movie,bool whole,bool window,Bitmap test=null){
            screen=sc;video=movie;full=whole;pick=window;
            AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            Bounds=sc.Bounds;DoubleBuffered=false;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);ShowInTaskbar=false;TopMost=true;KeyPreview=true;
            frozen=new Bitmap(sc.Bounds.Width,sc.Bounds.Height,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(frozen)){
                if(test==null)g.CopyFromScreen(sc.Bounds.Location,Point.Empty,sc.Bounds.Size);
                else {
                    #if DIAGNOSTICS
                    DrawTestWaves(g);
                    #endif
                    g.DrawImageUnscaled(test,100,Math.Max(100,Height/6));
                }
            }
            snapTimer.Tick+=(s,e)=>{snapTimer.Stop();PreviewSnap(snapPoint);};
            frame=new Frame(frozen);
            Cursor=Cursors.Cross;
        }
        #if DIAGNOSTICS
        internal void Benchmark(string dir){
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,110,135,0));
            var samples=new double[90];
            for(int k=-8;k<samples.Length;k++){
                var sw=System.Diagnostics.Stopwatch.StartNew();
                int step=Math.Abs(45-Math.Abs(k));
                OnMouseMove(new MouseEventArgs(MouseButtons.Left,1,Width*4/5-step*6,Height*3/4-step*4,0));
                Update();sw.Stop();
                if(k>=0)samples[k]=sw.Elapsed.TotalMilliseconds;
            }
            Array.Sort(samples);
            File.WriteAllText(Path.Combine(dir,"drag.txt"),string.Format("{0} x {1} n=90 median={2:F3}ms p95={3:F3}ms",Width,Height,samples[45],samples[85]));
            dragging=false;Capture=false;Reset();
        }

        internal void VerifySelection(string dir){
            if(video||pick)throw new Exception("Expected screenshot by default");
            ClearSnap();Refresh();
            VerifyFrost(dir);
            VerifyHover(dir);
            for(int i=0;i<2;i++){
                SaveBarPreview(dir,i==0?"shot-mode":"record-mode");
                ClickMode(1-i);
                if(video!=(i==0)||dragging||editing)throw new Exception("Mode switch");
            }
            ClickMode(3);
            if(!pick||video)throw new Exception("Window capture");
            ClickMode(2);
            Benchmark(dir);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,80,90,0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,1040,500,0));
            if(edited==null||edited.Width!=960||edited.Height!=410)throw new Exception("Selection bounds");
            Command(1);OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,330,295,0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,450,356,0));
            using(var render=new Bitmap(Width,Height)){
                DrawToBitmap(render,ClientRectangle);
                using(var view=render.Clone(tools,PixelFormat.Format32bppRgb))
                    view.Save(Path.Combine(dir,"toolbar.png"),ImageFormat.Png);
            }
            VerifyAdjustment(dir);
            Command(6);
            if(history.Count!=0)throw new Exception("Undo");
            var tile=Tile(12);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,tile.X+3,tile.Y+3,0));
            if(result!=new Rectangle(screen.Bounds.X+80,screen.Bounds.Y+90,960,410))throw new Exception("Transition");
        }
        internal void ClickMode(int i){
            var r=Slot(i);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,r.X+r.Width/2,r.Y+r.Height/2,0));
        }
        #endif
        // The shell can leave the previous application focused during a cold start.
        // Keep just the two selection commands available until the first click.
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
        [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
        bool pendingFocus;
        void ReleaseCommands(){
            if(!pendingFocus||!IsHandleCreated)return;
            pendingFocus=false;
            UnregisterHotKey(Handle,101);UnregisterHotKey(Handle,102);
        }
        protected override void OnActivated(EventArgs e){base.OnActivated(e);ReleaseCommands();}
        protected override void WndProc(ref Message msg){
            if(msg.Msg==0x312&&pendingFocus){
                int id=msg.WParam.ToInt32();
                if(id==101){Close();return;}
                if(id==102&&!editing&&!dragging){area=ClientRectangle;Selected();return;}
            }
            base.WndProc(ref msg);
        }
        protected override void OnLoad(EventArgs e){
            base.OnLoad(e);Bounds=screen.Bounds;
            using(var g=CreateGraphics()){
                markScale=Math.Min(g.DpiX/96f,ClientSize.Width/754f);
                scale=Math.Min(Math.Max(1f,g.DpiX/96f*.9f),ClientSize.Width/754f);
            }
            ui=new Font("Microsoft YaHei UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel);
            icons=new Font("Segoe MDL2 Assets",16*scale,GraphicsUnit.Pixel);
        }
        protected override void OnShown(EventArgs e){
            base.OnShown(e);Bounds=screen.Bounds;
            if(GetForegroundWindow()!=Handle){
                pendingFocus=true;
                RegisterHotKey(Handle,101,0x4000,27);
                RegisterHotKey(Handle,102,0x4002,65);
            }
            Invalidate();
            if(pick)PreviewSnap(PointToClient(MousePosition));
            else if(full){area=ClientRectangle;BeginInvoke(new Action(Selected));}
            else ScheduleSnap(PointToClient(MousePosition));
        }
        int S(int i){return (int)Math.Round(scale*i);}
        Point Local(Point p){return new Point(Math.Max(0,Math.Min(area.Width-1,p.X-area.X)),Math.Max(0,Math.Min(area.Height-1,p.Y-area.Y)));}
        protected override void OnPaintBackground(PaintEventArgs e){}
        static GraphicsPath Round(Rectangle r,int d){
            var p=new GraphicsPath();p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
        }
        static void Fill(Graphics g,Rectangle r,Color c,int d){
            using(var b=new SolidBrush(c))using(var path=Round(r,d))g.FillPath(b,path);
        }
        void Center(Graphics g,string s,Rectangle r,Font f,Color ink){
            TextRenderer.DrawText(g,s,f,r,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.PreserveGraphicsClipping);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;if(frozen==null)return;
            var clip=e.ClipRectangle;
            bool showBar=ui!=null&&!editing&&!dragging&&Bar.IntersectsWith(clip);
            if(showBar){
                DrawBar(g,clip);
                if(Bar.Contains(clip))return;
            }
            frame.Paint(g,clip,previewing&&!pick?Rectangle.Empty:area,showBar?Bar:Rectangle.Empty);
            if(ui==null)return;
            if(area.Width>0&&area.Height>0){
                if(showBar)g.ExcludeClip(Bar);
                var sourceArea=adjusting!=0?original:area;
                var dest=Rectangle.Intersect(Rectangle.Intersect(area,e.ClipRectangle),sourceArea);
                if(edited!=null&&dest.Width>0&&dest.Height>0){
                    var src=dest;src.Offset(-sourceArea.X,-sourceArea.Y);
                    g.DrawImage(edited,dest,src,GraphicsUnit.Pixel);
                }

                if(live!=null){
                    var st=g.Save();g.SetClip(area);g.TranslateTransform(area.X,area.Y);
                    if(live.Tool==2){using(var pen=new Pen(Color.White,2){DashStyle=DashStyle.Dash})g.DrawRectangle(pen,Mark.Rect(live.A,live.B));}
                    else live.Paint(g,edited,markScale);
                    g.Restore(st);
                }
                using(var pen=new Pen(Color.FromArgb(244,244,244),Math.Max(2,S(2))))g.DrawRectangle(pen,area.X,area.Y,area.Width-1,area.Height-1);
                var dim=LabelBounds(area);
                Fill(g,dim,Color.FromArgb(224,21,21,22),S(10));Center(g,area.Width+" × "+area.Height,dim,ui,Color.White);
            }
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(editing&&adjusting==0){
                DrawHandles(g);
                bool dark=UI.dark;
                var text=dark?Color.White:Color.FromArgb(34,34,36);
                Fill(g,new Rectangle(tools.X-1,tools.Y+1,tools.Width+2,tools.Height+S(2)),Color.FromArgb(48,0,8,23),S(18));
                using(var path=Round(tools,S(18)))
                using(var rim=new Pen(Color.FromArgb(dark?90:210,255,255,255),S(1))){
                    var state=g.Save();g.SetClip(path,CombineMode.Intersect);
                    g.DrawImageUnscaled(toolsSurface,tools.Location);g.Restore(state);
                    g.DrawPath(rim,path);
                }
                using(var split=new Pen(dark?Color.FromArgb(80,188,215,255):Color.FromArgb(55,73,101,138),1)){
                    foreach(int index in new[]{1,7,13,11}){
                        int x=Tile(index).X-S(1);g.DrawLine(split,x,tools.Y+S(14),x,tools.Bottom-S(14));
                    }
                }
                for(int i=0;i<labels.Length;i++){
                    var tile=Tile(i);
                    bool selected=(tool==i&&i!=0)||i==10;
                    if(i==12)Fill(g,tile,hover==i?Color.FromArgb(214,55,73):dark?Color.FromArgb(86,47,65):Color.FromArgb(245,240,241),S(12));
                    else if(selected||hover==i)Fill(g,tile,selected?(dark?Color.FromArgb(79,79,82):Color.FromArgb(38,38,41)):dark?Color.FromArgb(55,71,91):Color.White,S(12));
                    var fg=selected?Color.White:i==12?(hover==i?Color.White:dark?Color.FromArgb(255,166,180):Color.FromArgb(183,27,56)):text;
                    if(i==5){using(var b=new SolidBrush(colors[palette]))g.FillEllipse(b,tile.X+tile.Width/2-S(7),tile.Y+S(6),S(14),S(14));g.DrawEllipse(Pens.Gray,tile.X+tile.Width/2-S(7),tile.Y+S(6),S(14),S(14));}
                    else Center(g,glyphs[i],new Rectangle(tile.X,tile.Y+S(2),tile.Width,S(23)),icons,fg);
                    Center(g,labels[i],new Rectangle(tile.X,tile.Y+S(23),tile.Width,S(22)),ui,fg);
                }
                if(note!=""){
                    var msg=new Rectangle(tools.X,tools.Y>S(43)?tools.Y-S(38):tools.Bottom+4,tools.Width,S(33));
                    Fill(g,msg,Color.FromArgb(224,25,36,52),S(12));Center(g,note,msg,ui,Color.White);
                }
            }
        }
        Rectangle Tile(int i){return new Rectangle(tools.X+S(4)+(i==13?9:i==12?10:i>=9?i+2:i)*S(50),tools.Y+S(4),S(48),S(47));}
        int Which(Point p){if(editing&&tools.Contains(p))for(int i=0;i<labels.Length;i++)if(Tile(i).Contains(p))return i;return -1;}
        protected override void OnMouseDown(MouseEventArgs e){
            if(working)return;
            if(adjusting!=0||dragging)return;
            if(e.Button==MouseButtons.Right){if(editing)Reset();else Close();return;}
            if(e.Button!=MouseButtons.Left)return;
            if(!editing&&!dragging&&Bar.Contains(e.Location)){ChooseMode(HitMode(e.Location));return;}
            if(editing){
                CommitText();int i=Which(e.Location);if(i>=0){Command(i);return;}
                int handle=HandleAt(e.Location);
                if(handle==MoveBox&&e.Clicks>=2){Copy();return;}
                if(handle!=0){StartAdjust(handle,e.Location);return;}
                if(!area.Contains(e.Location)||tools.Contains(e.Location)||tool==0)return;
                anchor=Local(e.Location);
                if(tool==3){
                    input=new TextBox{Font=new Font("Microsoft YaHei UI",18*markScale,FontStyle.Bold,GraphicsUnit.Pixel),ForeColor=colors[palette],BackColor=palette==3?Color.Black:Color.White,BorderStyle=BorderStyle.FixedSingle,Width=Math.Min(S(280),Math.Max(50,area.Right-e.X)),Location=e.Location};
                    Controls.Add(input);input.Focus();return;
                }
                live=new Mark{A=anchor,B=anchor,Tool=tool,Ink=colors[palette]};
            }else if(pick){
                ClearSnap();area=HitWindow(e.Location,false);Selected();return;
            }else{
                ClearSnap();anchor=e.Location;area=new Rectangle(anchor,Size.Empty);
            }
            dragging=true;Capture=true;
            if(!editing){hot=-1;Invalidate(Bar);}
        }
        Rectangle LabelBounds(Rectangle r){
            return new Rectangle(Math.Min(Width-S(128),r.X),Math.Max(0,r.Top-S(32)),S(128),S(29));
        }
        void Dirty(Rectangle r){r.Inflate(S(3),S(3));Invalidate(r);}
        void MoveEdge(Rectangle a, Rectangle b){
            if(a==b)return;
            area=b;
            if(a.Width<=0||b.Width<=0||a.Height<=0||b.Height<=0||!a.IntersectsWith(b)){
                Dirty(a);Dirty(b);
            }else{
                int l=Math.Min(a.Left,b.Left),t=Math.Min(a.Top,b.Top),r=Math.Max(a.Right,b.Right),d=Math.Max(a.Bottom,b.Bottom);
                if(a.Left!=b.Left)Dirty(Rectangle.FromLTRB(l,t,Math.Max(a.Left,b.Left),d));
                if(a.Top!=b.Top)Dirty(Rectangle.FromLTRB(l,t,r,Math.Max(a.Top,b.Top)));
                if(a.Right!=b.Right)Dirty(Rectangle.FromLTRB(Math.Min(a.Right,b.Right),t,r,d));
                if(a.Bottom!=b.Bottom)Dirty(Rectangle.FromLTRB(l,Math.Min(a.Bottom,b.Bottom),r,d));
            }
            Dirty(LabelBounds(a));Dirty(LabelBounds(b));
        }

        protected override void OnMouseMove(MouseEventArgs e){
            if(working)return;
            if(adjusting!=0){
                MoveEdge(area,Adjusted(original,adjusting,e.X-start.X,e.Y-start.Y));return;
            }
            if(dragging){
                if(editing){
                    var old=Mark.Rect(anchor,live.B);live.B=Local(e.Location);
                    var r=Rectangle.Union(old,Mark.Rect(anchor,live.B));r.Offset(area.Location);
                    r.Inflate(S(24),S(24));Invalidate(r);
                }else MoveEdge(area,Mark.Rect(anchor,new Point(Math.Max(0,Math.Min(Width,e.X)),Math.Max(0,Math.Min(Height,e.Y)))));
            }else if(editing){
                int i=Which(e.Location);if(i!=hover){hover=i;Invalidate(tools);}
                Cursor=i>=0?Cursors.Hand:AdjustCursor(HandleAt(e.Location));
            }else{
                int next=HitMode(e.Location);
                Highlight(next);
                Cursor=hot>=0?Cursors.Hand:pick?Cursors.Default:Cursors.Cross;
                ScheduleSnap(e.Location);
            }
        }
        protected override void OnMouseLeave(EventArgs e){
            if(!editing&&!dragging){Highlight(-1);ClearSnap();}
            base.OnMouseLeave(e);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            if(adjusting!=0&&e.Button==MouseButtons.Left){
                OnMouseMove(e);FinishAdjust(original);return;
            }
            if(!dragging||e.Button!=MouseButtons.Left)return;
            OnMouseMove(e);Capture=false;dragging=false;
            if(editing){if(live!=null&&live.A!=live.B)Add(live);live=null;Invalidate();}
            else{
                if(SmartEnabled&&area.Width<S(4)&&area.Height<S(4))area=HitWindow(anchor,true);
                Selected();
            }
        }
        void Selected(){
            snapTimer.Stop();previewing=false;
            if(area.Width<(video?32:3)||area.Height<(video?32:3)){area=Rectangle.Empty;Invalidate();return;}
            if(video){result=area;result.Offset(Left,Top);Close();return;}
            DoubleBuffered=true;editing=true;edited=frozen.Clone(area,PixelFormat.Format32bppRgb);
            if(App.cfg.Quick){Copy();return;}
            PlaceTools();Invalidate();
        }
        void PlaceTools(){
            int width=S(50)*labels.Length+S(8),height=S(55);
            int top=area.Bottom+S(9);
            if(top+height+S(4)>Height)top=area.Top-height-S(9);
            if(top<0)top=Height-height-S(8);
            tools=new Rectangle(Math.Max(0,Math.Min(Width-width-S(4),area.Right-width)),top,width,height);
            if(toolsSurface!=null)toolsSurface.Dispose();
            toolsSurface=MakeSurface(tools);
        }
        void Add(Mark m){history.Add(m);using(var g=Graphics.FromImage(edited))m.Paint(g,edited,markScale);Invalidate();}
        void CommitText(){
            if(input==null)return;
            if(!string.IsNullOrWhiteSpace(input.Text))Add(new Mark{Tool=3,Text=input.Text,Ink=input.ForeColor,A=anchor});
            input.Dispose();input=null;Focus();
        }
        void Reset(){
            if(toolsSurface!=null){toolsSurface.Dispose();toolsSurface=null;}
            if(input!=null){input.Dispose();input=null;}
            if(edited!=null){edited.Dispose();edited=null;}
            DoubleBuffered=false;history.Clear();tool=0;hot=hover=-1;note="";editing=dragging=false;area=Rectangle.Empty;Invalidate();
        }
        void Copy(){try{Clipboard.SetImage(edited);Close();}catch(Exception ex){note=ex.Message;Invalidate();}}
        async void Command(int i){
            if(working)return;note="";
            try{
                switch(i){
                    case 0:Reset();break;
                    case 1:case 2:case 3:case 4:tool=tool==i?0:i;break;
                    case 5:palette=(palette+1)%colors.Length;break;
                    case 6:
                        if(history.Count>0){
                            history.RemoveAt(history.Count-1);RebuildImage();
                        }break;
                    case 7:
                        working=true;note="正在本机识别文字…";Refresh();
                        string text=await TextScan.Read(Png(edited));
                        if(IsDisposed)return;
                        working=false;note="";
                        if(string.IsNullOrWhiteSpace(text)){note="未识别出文字，请换一个选区。";break;}
                        bool copied=Review(text);if(copied){Close();return;}break;
                    case 8:
                        var pin=new Pin((Bitmap)edited.Clone(),PointToScreen(area.Location));
                        Close();pin.Show();return;
                    case 9:
                        if(App.SaveImage(edited,this))Close();return;
                    case 10:Copy();return;
                    case 11:Close();return;
                    case 13:
                        if(area.Width<100||area.Height<120){note="长截图选区至少需要 100 × 120 像素";break;}
                        if(history.Count!=0){note="长截图采集实时页面，请先撤销标注，避免误露隐私。";break;}
                        RequestScroll=true;result=area;result.Offset(Left,Top);Close();return;
                    case 12:
                        if(area.Width<32||area.Height<32){note="录屏区域至少需要 32 × 32 像素";break;}
                        if(history.Count>0&&MessageBox.Show(this,"切换后将录制实时画面，标注和马赛克不会保留。继续吗？","转为录屏",MessageBoxButtons.OKCancel,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                        result=area;result.Offset(Left,Top);Close();return;
                }
            }catch(Exception ex){working=false;note=ex.GetBaseException().Message;}
            if(!IsDisposed)Invalidate();
        }
        public static byte[] Png(Bitmap image){using(var ms=new MemoryStream()){image.Save(ms,ImageFormat.Png);return ms.ToArray();}}
        bool Review(string text){
            using(var w=new Form{Text="轻截  ·  识别文字",StartPosition=FormStartPosition.CenterParent,TopMost=true,Size=new Size(S(520),S(330)),Padding=new Padding(12),MinimizeBox=false}){
                var box=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Font=new Font("Microsoft YaHei UI",12),Text=text,Dock=DockStyle.Fill};
                var copy=new Button{Text="复制文字",Dock=DockStyle.Bottom,Height=S(38)};
                copy.Click+=(s,e)=>{if(box.Text.Length>0){Clipboard.SetText(box.Text);w.DialogResult=DialogResult.OK;}};
                w.Controls.Add(box);w.Controls.Add(copy);return w.ShowDialog(this)==DialogResult.OK;
            }
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(adjusting!=0){
                if(key==Keys.Escape){area=original;FinishAdjust(original);}
                return true;
            }
            if(key==Keys.Escape){if(input!=null){input.Dispose();input=null;Focus();}else Close();return true;}
            if(working||dragging)return true;
            if(input!=null){if(key==Keys.Enter){CommitText();return true;}return base.ProcessCmdKey(ref msg,key);}
            if(!editing&&key==(Keys.Control|Keys.A)){area=ClientRectangle;Selected();return true;}
            if(editing){
                if(Nudge(key))return true;
                if(key==(Keys.Control|Keys.Z)){Command(6);return true;}
                if(key==(Keys.Control|Keys.S)){Command(9);return true;}
                if(key==Keys.Enter||key==(Keys.Control|Keys.C)){Command(10);return true;}
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override void OnFormClosed(FormClosedEventArgs e){
            snapTimer.Dispose();ReleaseCommands();base.OnFormClosed(e);
            if(barBuffer!=null)barBuffer.Dispose();
            if(barSurface!=null)barSurface.Dispose();
            if(toolsSurface!=null)toolsSurface.Dispose();
            if(edited!=null)edited.Dispose();frame.Dispose();frozen.Dispose();frozen=null;
            if(ui!=null){ui.Dispose();icons.Dispose();}
            var done=Finished;var a=result;
            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(()=>done(a,IntPtr.Zero)));
        }
    }
    sealed class Pin:Form {
        public Pin(Bitmap image,Point loc){
            Shown+=(s,e)=>App.PinState(1);
            FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;TopMost=true;ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(loc,image.Size);BackgroundImage=image;BackgroundImageLayout=ImageLayout.None;
            var menu=new ContextMenuStrip();menu.Items.Add("复制",null,(s,e)=>Clipboard.SetImage(image));
            menu.Items.Add("保存 PNG",null,(s,e)=>{try{App.SaveImage(image,this);}catch(Exception ex){App.Warn(ex.Message);}});
            menu.Items.Add("关闭贴图",null,(s,e)=>Close());ContextMenuStrip=menu;
            Point delta=Point.Empty;
            MouseDown+=(s,e)=>delta=e.Location;
            MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left)Location=new Point(MousePosition.X-delta.X,MousePosition.Y-delta.Y);};
            DoubleClick+=(s,e)=>Close();KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
            FormClosed+=(s,e)=>{image.Dispose();menu.Dispose();App.PinState(-1);};
        }
    }
    static partial class App {
        internal static void SavedShot(string path){Notify("截图已保存   "+Path.GetFileName(path)+"   ·   点击定位文件",path);}
    }
}

