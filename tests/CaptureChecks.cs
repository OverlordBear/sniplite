using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SnipLite {
    sealed partial class Selection {
        void Drag(int x,int y,int dx,int dy){
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,x,y,0));
            OnMouseMove(new MouseEventArgs(MouseButtons.Left,1,x+dx,y+dy,0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,x+dx,y+dy,0));
        }
        void VerifyAdjustment(string dir){
            var before=area;
            var mark=history[0].A;
            Command(1);
            Drag(330,295,12,24);
            if(area.X!=before.X+12||area.Y!=before.Y+24||history[0].A.X!=mark.X-12||history[0].A.Y!=mark.Y-24)
                throw new Exception("Move selection with annotation");
            Drag(area.Left,area.Top,-12,-24);
            if(area.Location!=before.Location||history[0].A!=mark)throw new Exception("NW grip");
            Drag(area.Right-1,area.Bottom-1,-12,-24);
            if(area!=before||edited.Size!=area.Size)throw new Exception("SE grip");
            Nudge(Keys.Left);Nudge(Keys.Shift|Keys.Down);Nudge(Keys.Control|Keys.Right);
            if(area!=new Rectangle(79,100,961,410))throw new Exception("Keyboard adjustment");
            Nudge(Keys.Right);Nudge(Keys.Shift|Keys.Up);Nudge(Keys.Control|Keys.Left);
            if(area!=before||history[0].A!=mark)throw new Exception("Restore selection");
            var r=Adjusted(area,MoveBox,-Width,-Height);
            if(r.Location!=Point.Empty||Adjusted(r,East|South,-Width,-Height).Size!=new Size(3,3))
                throw new Exception("Selection limits");
            using(var render=new Bitmap(Width,Height)){
                DrawToBitmap(render,ClientRectangle);
                using(var view=render.Clone(new Rectangle(0,0,Math.Min(Width,tools.Right+S(8)),tools.Bottom+S(10)),PixelFormat.Format32bppRgb))
                    view.Save(Path.Combine(dir,"adjust.png"),ImageFormat.Png);
            }
        }
        internal void VerifySnap(Button child){
            var r=child.RectangleToScreen(child.ClientRectangle);
            var p=PointToClient(new Point(r.Left+15,r.Top+10));
            PreviewSnap(p);
            if(!previewing||area!=RectangleToClient(r))throw new Exception("Native control snap "+area+" vs "+r);
            Drag(p.X,p.Y,0,0);
            if(!editing||area!=RectangleToClient(r))throw new Exception("Click snap");
            Reset();
            App.cfg.SmartSnap=false;PreviewSnap(p);App.cfg.SmartSnap=true;
            if(previewing||!area.IsEmpty)throw new Exception("Snap setting");
            Drag(50,170,420,290);
            var tile=Tile(13);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,tile.X+4,tile.Y+4,0));
            if(!RequestScroll||result!=new Rectangle(screen.Bounds.X+50,screen.Bounds.Y+170,420,290))throw new Exception("Scroll command");
        }
    }
    static class CaptureChecks {
        static Bitmap Page(){
            var image=new Bitmap(530,1800,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(image))
            using(var font=new Font("Segoe UI",17,GraphicsUnit.Pixel)){
                g.Clear(Color.White);
                for(int i=0;i<50;i++){
                    using(var ink=new SolidBrush(Color.FromArgb(28+i*3,78+i,133+i*2))){
                        g.FillRectangle(ink,13,i*36,25+i*7,5);
                        g.DrawString("SnipLite  /  "+i+"    "+new string((char)('A'+i%26),2+i%13),font,ink,15,i*36+7);
                    }
                }
            }
            return image;
        }
        static Bitmap View(Bitmap page,int offset,int h){
            var b=page.Clone(new Rectangle(0,offset,page.Width,h),PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(b)){
                g.FillRectangle(Brushes.SteelBlue,0,0,b.Width,29);
                g.FillRectangle(Brushes.MidnightBlue,0,h-22,b.Width,22);
            }
            return b;
        }
        static void CheckPixels(Bitmap page,Bitmap result,int height){
            if(result.Height!=height||result.Width!=page.Width)throw new Exception("Long image size "+result.Size);
            using(var expected=View(page,0,height)){
                for(int y=0;y<height;y++)for(int x=0;x<result.Width;x+=5)
                    if(expected.GetPixel(x,y)!=result.GetPixel(x,y))throw new Exception("Seam at "+x+","+y);
            }
        }
        internal static void Stitch(string dir){
            using(var page=Page())
            using(var strip=new ScrollStrip()){
                foreach(int delta in new[]{0,137,307,309,562,662,892}){
                    using(var shot=View(page,delta,480)){
                        var sample=ScrollStrip.Sample(shot);
                        var result=strip.Add(shot,sample);
                        if(strip.Height!=480+delta)throw new Exception("Scroll shift "+delta+" "+result+" "+strip.Height);
                        if(strip.Add(shot,sample)!=ScrollStrip.Change.Same)throw new Exception("Duplicate scroll frame");
                    }
                }
                foreach(int y in new[]{100,755}){
                    using(var missed=View(page,y,480))
                        if(strip.Add(missed,ScrollStrip.Sample(missed))!=ScrollStrip.Change.Unmatched)
                            throw new Exception("Accepted wrong direction or non-overlapping content");
                }
                using(var blank=new Bitmap(530,480))
                    if(strip.Add(blank,ScrollStrip.Sample(blank))!=ScrollStrip.Change.Unmatched)throw new Exception("Blank frame");
                using(var result=strip.Render())CheckPixels(page,result,1372);
            }
            using(var strip=new ScrollStrip())
            using(var repeats=new Bitmap(320,500)){
                using(var g=Graphics.FromImage(repeats)){
                    g.Clear(Color.White);
                    for(int y=0;y<500;y+=20)g.FillRectangle(Brushes.Black,0,y,320,8);
                }
                using(var a=repeats.Clone(new Rectangle(0,0,320,400),PixelFormat.Format32bppRgb))
                using(var b=repeats.Clone(new Rectangle(0,47,320,400),PixelFormat.Format32bppRgb)){
                    strip.Add(a,ScrollStrip.Sample(a));
                    if(strip.Add(b,ScrollStrip.Sample(b))!=ScrollStrip.Change.Unmatched)throw new Exception("Ambiguous repeat");
                }
            }
            File.AppendAllText(Path.Combine(dir,"check.txt"),"SCROLL SEAMS, DUPLICATES, FIXED BARS OK\n");
        }
        static Button FindButton(Control parent,string text){
            foreach(Control c in parent.Controls){
                if(c is Button&&c.Text==text)return (Button)c;
                var nested=FindButton(c,text);
                if(nested!=null)return nested;
            }
            return null;
        }
        static void PreviewAction(ScrollCapture capture,string command){
            bool clicked=false;
            using(var clock=new Timer{Interval=150}){
                clock.Tick+=(s,e)=>{
                    clock.Stop();
                    foreach(Form w in Application.OpenForms){
                        if(w.Text!="轻截 · 长截图预览")continue;
                        var b=FindButton(w,command);
                        if(b==null){w.Close();return;}
                        clicked=true;b.PerformClick();return;
                    }
                };
                clock.Start();
                FindButton(capture,"完成").PerformClick();
                if(!clicked)throw new Exception("Preview action "+command);
            }
        }
        internal static async Task Live(string dir,Screen sc){
            using(var page=Page())
            using(var art=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,
                Bounds=new Rectangle(sc.Bounds.X+85,sc.Bounds.Y+145,530,480),AutoScaleMode=AutoScaleMode.None})
            using(var child=new Button{Text="Control",Bounds=new Rectangle(45,58,245,68)}){
                int offset=0;
                art.Paint+=(s,e)=>{using(var v=View(page,offset,480))e.Graphics.DrawImageUnscaled(v,0,0);};
                art.Controls.Add(child);art.Show();await Task.Delay(120);
                using(var fake=new Bitmap(10,10)){
                    var snap=new Selection(sc,false,false,false,fake);
                    snap.Finished=(a,h)=>{};snap.Show();await Task.Delay(100);snap.VerifySnap(child);
                    var settings=new Selection(sc,false,false,false,fake);
                    settings.Finished=(a,h)=>{};settings.Show();settings.ClickMode(5);
                    if(!settings.RequestSettings||settings.RequestWindow||settings.RequestScroll)throw new Exception("Settings command");
                }
                child.Hide();art.Refresh();await Task.Delay(200);
                using(var capture=new ScrollCapture(art.Bounds)){
                    capture.Show();await Task.Delay(300);
                    foreach(int scroll in new[]{102,305,478}){
                        offset=scroll;art.Refresh();
                        for(int i=0;i<18&&capture.ImageHeight!=480+offset;i++)await Task.Delay(80);
                        if(capture.ImageHeight!=480+offset)throw new Exception("Live scroll at "+offset+" got "+capture.ImageHeight);
                    }
                    using(var image=capture.Result())CheckPixels(page,image,958);
                    using(var bar=new Bitmap(capture.Width,capture.Height)){
                        capture.DrawToBitmap(bar,capture.ClientRectangle);
                        bar.Save(Path.Combine(dir,"scroll-bar.png"),ImageFormat.Png);
                    }
                    PreviewAction(capture,"返回");
                    await Task.Delay(200);
                    var folder=Path.Combine(dir,"long");
                    string old=App.cfg.PhotoFolder;App.cfg.PhotoFolder=folder;
                    try{PreviewAction(capture,"保存");}finally{App.cfg.PhotoFolder=old;}
                    using(var png=new Bitmap(Directory.GetFiles(folder,"*.png")[0]))CheckPixels(page,png,958);
                    if(capture.Visible)throw new Exception("Capture still visible after export");
                }
                // Exercise the full-height path where the bar overlaps the target.
                offset=0;art.Refresh();await Task.Delay(120);
                using(var overlap=new ScrollCapture(art.Bounds)){
                    overlap.Location=art.Location;
                    overlap.Show();await Task.Delay(260);
                    using(var image=overlap.Result())CheckPixels(page,image,480);
                    overlap.Close();
                }
                art.Close();
            }
            File.AppendAllText(Path.Combine(dir,"check.txt"),"SNAP, ADJUST, SETTINGS, LIVE SCROLL OK\n");
        }
    }
}
