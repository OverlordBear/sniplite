using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace SnipLite {
    static partial class App {
        static void StartScroll(Rectangle area){
            try{
                DwmFlush();
                using(var guide=new BorderGuide(area))
                using(var strip=new ScrollCapture(area)){
                    guide.Show();
                    strip.ShowDialog();
                }
            }catch(Exception ex){Warn("长截图未完成。"+ex.GetBaseException().Message);}
            finally{Done();}
        }
    }

    sealed class ScrollCapture : Form {
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point pt);
        [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
        [DllImport("dwmapi.dll")]static extern int DwmFlush();
        readonly Timer timer=new Timer{Interval=155};
        readonly ScrollStrip strip=new ScrollStrip();
        readonly Rectangle region;
        readonly Point center;
        readonly IntPtr source;
        readonly Label status;
        readonly Button finish;
        readonly float scale;
        int[] pending,scratch;
        bool checkedFrame,unmatched,limit;
        Bitmap view;
        int S(int value){return (int)Math.Round(value*scale);}
        IntPtr Source(){return GetAncestor(WindowFromPoint(center),2);}
        internal ScrollCapture(Rectangle rect){
            region=rect;center=new Point(rect.Left+rect.Width/2,rect.Top+rect.Height/2);
            source=Source();
            var screen=Screen.FromPoint(center).Bounds;
            FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;
            Text="轻截 · 长截图";KeyPreview=true;
            Location=screen.Location;
            using(var g=CreateGraphics())scale=Math.Min(g.DpiX/96f,screen.Width/480f);
            Font=new Font("Microsoft YaHei UI",S(13),FontStyle.Regular,GraphicsUnit.Pixel);
            BackColor=UI.dark?Color.FromArgb(36,37,40):Color.FromArgb(246,247,249);
            ForeColor=UI.dark?Color.White:Color.FromArgb(35,35,37);
            ClientSize=new Size(S(446),S(46));
            int y=rect.Bottom+S(7);
            if(y+Height>screen.Bottom)y=rect.Top-Height-S(7);
            if(y<screen.Top)y=screen.Top+S(6);
            Location=new Point(Math.Max(screen.Left,Math.Min(screen.Right-Width,rect.Right-Width)),y);
            status=new Label{Bounds=new Rectangle(S(13),0,S(290),Height),TextAlign=ContentAlignment.MiddleLeft,Text="正在准备长截图…",AutoEllipsis=true};
            finish=ActionButton("完成",true);finish.Location=new Point(S(307),S(7));finish.Enabled=false;
            finish.Click+=(s,e)=>Preview();
            var cancel=ActionButton("取消",false);cancel.Location=new Point(S(374),S(7));
            cancel.Click+=(s,e)=>Close();
            Controls.AddRange(new Control[]{status,finish,cancel});
            timer.Tick+=(s,e)=>CaptureFrame(false);
            KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
        }
        Button ActionButton(string title,bool primary){
            var b=new Button{Text=title,FlatStyle=FlatStyle.Flat,Size=new Size(S(62),S(32)),
                UseVisualStyleBackColor=false,Cursor=Cursors.Hand,
                ForeColor=primary?BackColor:ForeColor,BackColor=primary?ForeColor:BackColor};
            b.FlatAppearance.BorderSize=0;
            return b;
        }
        protected override void OnShown(EventArgs e){
            base.OnShown(e);
            if(region.IntersectsWith(Bounds)&&!UI.SetWindowDisplayAffinity(Handle,0x11)){
                MessageBox.Show(this,"控制条无法避开选区，请在选区上方或下方留出空间。","长截图");Close();return;
            }
            DwmFlush();
            if(CaptureFrame(true))timer.Start();
        }
        #if DIAGNOSTICS
        internal int ImageHeight {get{return strip.Height;}}
        internal Bitmap Result(){return strip.Render();}
        #endif
        bool CaptureFrame(bool force){
            if(limit)return true;
            try{
                if(source==IntPtr.Zero||Source()!=source){
                    status.Text="已暂停 · 请恢复原窗口";pending=null;unmatched=true;return true;
                }
                if(view==null)view=new Bitmap(region.Width,region.Height,PixelFormat.Format32bppRgb);
                using(var g=Graphics.FromImage(view))g.CopyFromScreen(region.Location,Point.Empty,region.Size);
                var current=ScrollStrip.Sample(view,scratch);
                if(!force&&strip.Count>0){
                    if(!ScrollStrip.Similar(pending,current)){
                        scratch=pending;pending=current;checkedFrame=false;return true;
                    }
                    if(checkedFrame){scratch=current;return true;}
                }
                scratch=pending;pending=current;checkedFrame=true;
                var change=strip.Add(view,current);
                limit=change==ScrollStrip.Change.Limit;
                unmatched=change==ScrollStrip.Change.Unmatched;
                if(limit){timer.Stop();status.Text="已达到长度上限，请点完成";}
                else if(unmatched)status.Text="未拼接 · 请往回滚动一点再停下";
                else status.Text="向下滚动，稍停一下    "+strip.Count+" 段  ·  "+strip.Height+" px";
                finish.Enabled=strip.Count>0;
                return true;
            }catch(Exception ex){
                timer.Stop();MessageBox.Show(this,ex.Message,"长截图");Close();return false;
            }
        }
        void Preview(){
            timer.Stop();
            if(!CaptureFrame(true))return;
            try{
                using(var image=strip.Render())
                using(var dialog=new Form{Text="轻截 · 长截图预览",StartPosition=FormStartPosition.CenterParent,
                    TopMost=true,ShowInTaskbar=false,BackColor=BackColor,ForeColor=ForeColor,Font=Font,
                    AutoScaleMode=AutoScaleMode.None,KeyPreview=true,MinimumSize=new Size(S(362),S(230))}){
                    var desktop=Screen.FromPoint(center).WorkingArea;
                    dialog.ClientSize=new Size(Math.Min(S(780),desktop.Width*4/5),Math.Min(S(600),desktop.Height*3/4));
                    var actions=new Panel{Dock=DockStyle.Top,Height=S(52)};
                    var page=new Panel{TabStop=true,Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.FromArgb(95,96,99)};
                    var picture=new PictureBox{SizeMode=PictureBoxSizeMode.StretchImage,Image=image};
                    page.Controls.Add(picture);
                    var save=ActionButton("保存",true);
                    var copy=ActionButton("复制",false);
                    var back=ActionButton("返回",false);
                    var caption=new Label{AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Text=unmatched?
                        "仅预览已拼接部分":image.Width+" × "+image.Height+"  ·  "+strip.Count+" 段"};
                    actions.Controls.AddRange(new Control[]{caption,save,copy,back});
                    dialog.Controls.AddRange(new Control[]{page,actions});
                    Action layout=()=>{
                        int available=Math.Max(1,page.ClientSize.Width-SystemInformation.VerticalScrollBarWidth);
                        int width=Math.Min(available,image.Width);
                        picture.Size=new Size(width,Math.Max(1,(int)((long)image.Height*width/image.Width)));
                        picture.Left=(available-width)/2;
                        int right=actions.ClientSize.Width;
                        save.Location=new Point(right-S(73),S(10));copy.Location=new Point(right-S(142),S(10));back.Location=new Point(right-S(211),S(10));
                        caption.Bounds=new Rectangle(S(12),0,Math.Max(0,back.Left-S(14)),actions.Height);
                    };
                    dialog.Resize+=(s,e)=>layout();dialog.Shown+=(s,e)=>{layout();page.Focus();};
                    back.Click+=(s,e)=>dialog.Close();
                    Action<bool> export=toFile=>{
                        try{
                            if(toFile){if(!App.SaveImage(image,dialog))return;}
                            else Clipboard.SetImage(image);
                            dialog.DialogResult=DialogResult.OK;
                        }catch(Exception ex){MessageBox.Show(dialog,ex.Message,"长截图");}
                    };
                    copy.Click+=(s,e)=>export(false);save.Click+=(s,e)=>export(true);
                    dialog.KeyDown+=(s,e)=>{
                        if(e.KeyCode==Keys.Escape)dialog.Close();
                        if(e.Control&&e.KeyCode==Keys.S)export(true);
                        if(e.Control&&e.KeyCode==Keys.C)export(false);
                    };
                    if(dialog.ShowDialog(this)==DialogResult.OK){Close();return;}
                }
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"长截图");}
            if(!limit){DwmFlush();timer.Start();}
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                timer.Dispose();strip.Dispose();
                if(view!=null)view.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
