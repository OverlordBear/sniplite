using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D=System.Drawing;
using System.Threading.Tasks;
using System.Windows.Threading;
namespace SnipLite {
 sealed partial class Selection {
    void DrawTestWaves(D.Graphics g){
        // Fine lines across a broad colour boundary distinguish blur from tint.
        using(var sky=new D.Drawing2D.LinearGradientBrush(ClientRectangle,D.Color.FromArgb(20,54,115),D.Color.FromArgb(117,191,199),15f))
            g.FillRectangle(sky,ClientRectangle);
        using(var sun=new D.SolidBrush(D.Color.FromArgb(240,193,146)))
            g.FillRectangle(sun,Width/2,0,Width-Width/2,Height);
        g.SmoothingMode=D.Drawing2D.SmoothingMode.AntiAlias;
        using(var pen=new D.Pen(D.Color.FromArgb(185,255,255,255),2)){
            for(int i=-16;i<18;i++){
                int y=i*12;
                g.DrawBezier(pen,Width/2-800,y+180,Width/2-240,y-180,Width/2+40,y+420,Width/2+680,y-180);
            }
        }
    }
    void SaveBarPreview(string dir,string name){
        var r=Bar;r.Inflate(S(42),S(17));r.Height+=S(22);
        r=D.Rectangle.Intersect(ClientRectangle,r);
        using(var render=new D.Bitmap(Width,Height)){
            DrawToBitmap(render,ClientRectangle);
            using(var view=render.Clone(r,D.Imaging.PixelFormat.Format32bppRgb))
                view.Save(Path.Combine(dir,name+".png"),D.Imaging.ImageFormat.Png);
        }
    }
    void VerifyFrost(string dir){
        Refresh();
        var glass=barSurface;
        int w=glass.Width,y=glass.Height/2;
        int change=glass.GetPixel(w*3/4,y).R-glass.GetPixel(w/4,y).R;
        if(Frost.Allowed){
            if(change<35)throw new Exception("Glass obscures backdrop colour");
            int transition=glass.GetPixel(w/2+S(8),y).R-glass.GetPixel(w/2-S(8),y).R;
            if(transition<5||transition>change*0.75)throw new Exception("Expected a soft transition across the toolbar");
        }
        // Switching themes rebuilds the cached surface through DrawBar.
        UI.Theme(2);Refresh();
        SaveBarPreview(dir,"shot-dark");
        App.cfg.Frosted=false;UI.Theme(1);Refresh();
        SaveBarPreview(dir,"shot-opaque");
        if(Math.Abs(barSurface.GetPixel(w*3/4,y).R-barSurface.GetPixel(w/4,y).R)>2)
            throw new Exception("Opaque toolbar leaked backdrop");
        App.cfg.Frosted=true;UI.Theme(2);Refresh();UI.Theme(1);Refresh();
        File.AppendAllText(Path.Combine(dir,"check.txt"),"TOOLBAR FROST OK, backdrop red channel difference "+change+"\n");
    }
    void VerifyHover(string dir){
        Refresh();
        var buffer=barBuffer;var surface=barSurface;
        int before=frame.PaintCount;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<120;i++){
            int index=i%titles.Length;
            var r=Slot(index);
            OnMouseMove(new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.None,0,r.X+3,r.Y+3,0));
            Update();
            if(hot!=index||paintedHot!=index||barBuffer!=buffer||barSurface!=surface||frame.PaintCount!=before)
                throw new Exception("Unexpected desktop redraw or missed hover at "+index);
            int x=r.X-Bar.X,y=r.Y-Bar.Y;
            if(buffer.GetPixel(x,y)!=buffer.GetPixel(x+2,y+r.Height/2))
                throw new Exception("Non-rectangular highlight");
            if(i==1)buffer.Save(Path.Combine(dir,"hover.png"),D.Imaging.ImageFormat.Png);
        }
        OnMouseLeave(EventArgs.Empty);Update();
        if(paintedHot!=-1||frame.PaintCount!=before)throw new Exception("Mouse leave repainted desktop");
        watch.Stop();
        File.AppendAllText(Path.Combine(dir,"check.txt"),"HOVER OK 120 moves, 0 desktop redraws, "+watch.ElapsedMilliseconds+" ms total\n");
    }
 }
 static partial class App {
    static void CheckNotificationLinks(string dir){
        var png=Path.Combine(dir,"中文 & 空格 #1.png");
        var mp4=Path.Combine(dir,"另存目录","录屏 100%.mp4");
        var first=Alerts.Content(png);
        var second=Alerts.Content(mp4);
        foreach(var xml in new[]{first,second}){
            var toast=xml.DocumentElement;
            var action=(Windows.Data.Xml.Dom.XmlElement)xml.GetElementsByTagName("action")[0];
            string uri=toast.GetAttribute("launch");
            if(toast.GetAttribute("activationType")!="protocol"||action.GetAttribute("activationType")!="protocol"||
                uri!=action.GetAttribute("arguments")||CaptureLink.Resolve(uri)!=(xml==first?png:mp4))
                throw new Exception("Notification did not resolve to original file");
            if(CaptureLink.Resolve(uri.Substring(0,uri.Length-8))!=null||CaptureLink.Resolve("file:///"+png)!=null||
                CaptureLink.Resolve("sniplite-6f04454b:reveal/../../anything")!=null)
                throw new Exception("Bad notification URI accepted");
        }
    }
    static void Snapshot(Window window,string path){
        window.UpdateLayout();
        var image=new RenderTargetBitmap((int)(window.ActualWidth*1.5),(int)(window.ActualHeight*1.5),144,144,PixelFormats.Pbgra32);
        image.Render(window);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
        using(var f=File.Create(path))enc.Save(f);
    }
    static void Check(string dir){
        Application.Current.Dispatcher.BeginInvoke(new Action(async ()=>{
            var log=Path.Combine(dir,"check.txt");
            try {
                cfg=new Pref();UI.Theme(1);snipKey="Win + Shift + S";recKey="Win + Shift + R";
                home=UI.Win("SnipLite",Glass.HomeWidth);home.WindowStartupLocation=WindowStartupLocation.Manual;home.Left=-8000;home.Top=-8000;home.ShowInTaskbar=false;home.ShowActivated=false;
                DrawHome();home.Show();await Task.Delay(150);
                Snapshot(home,Path.Combine(dir,"home.png"));
                if(home.ActualWidth>421||home.ActualHeight>270)throw new Exception("Home layout too large");
                bool allowed=Frost.Allowed;
                cfg.Frosted=false;DrawHome();await Task.Delay(50);
                var background=((System.Windows.Controls.Border)home.Content).Background as LinearGradientBrush;
                if(Frost.Allowed||background==null||background.GradientStops[0].Color.A!=255)
                    throw new Exception("Opaque mode failed");
                cfg.Frosted=true;DrawHome();
                cfg.Folder=dir;cfg.PhotoFolder=Path.Combine(dir,"image-test");Settings();
                UI.Theme(2);video=true;DrawHome();await Task.Delay(120);
                Snapshot(home,Path.Combine(dir,"dark.png"));
                File.WriteAllText(log,"UI OK, FROST ALLOWED "+allowed+", OPAQUE FALLBACK OK\n");
                CheckNotificationLinks(dir);
                CaptureChecks.Stitch(dir);
                File.AppendAllText(log,"NOTIFICATION LINKS OK\n");
                using(var bmp=new D.Bitmap(900,350)){
                    using(var g=D.Graphics.FromImage(bmp))
                    using(var font=new D.Font("Microsoft YaHei UI",56,D.FontStyle.Regular,D.GraphicsUnit.Pixel)){
                        g.Clear(D.Color.White);g.DrawString("轻截 屏幕录制 12345",font,D.Brushes.Black,60,55);
                        g.FillRectangle(D.Brushes.Blue,320,214,91,53);
                        for(int i=1;i<=4;i++)new Mark{Tool=i,Ink=D.Color.Red,Text="文字",A=new D.Point(i*150,200),B=new D.Point(i*150+120,295)}.Paint(g,bmp,1.5f);
                    }
                    if(bmp.GetPixel(320,230).ToArgb()==D.Color.Blue.ToArgb() && bmp.GetPixel(318,230).ToArgb()!=D.Color.Blue.ToArgb()) throw new Exception("Mosaic check");
                    var bytes=Selection.Png(bmp);
                    if(!SaveImage(bmp,null)||!File.Exists(lastFile)||Path.GetDirectoryName(lastFile)!=cfg.PhotoFolder)throw new Exception("Image destination");
                    using(var source=new D.Bitmap(5,5))
                    using(var canvas=new D.Bitmap(5,5)){
                        using(var g=D.Graphics.FromImage(source))g.Clear(D.Color.FromArgb(200,200,200));
                        using(var frame=new Frame(source))
                        using(var g=D.Graphics.FromImage(canvas))frame.Paint(g,new D.Rectangle(0,0,5,5),new D.Rectangle(0,0,2,2));
                        var dim=canvas.GetPixel(3,3);
                        if(dim.R!=dim.B||dim.G!=dim.R||Math.Abs(dim.R-136)>1||canvas.GetPixel(1,1).R!=200)throw new Exception("Dim pixels");
                    }
                    File.AppendAllText(log,"PNG AND DIM OK\n");
                    File.WriteAllBytes(Path.Combine(dir,"marks.png"),bytes);
                    File.AppendAllText(log,"MARKS OK\n");
                    string value=await TextScan.Read(bytes);
                    File.AppendAllText(log,"OCR "+value+"\n");
                    if(!value.Replace(" ","").Contains("轻截屏幕录制12345"))throw new Exception("OCR failed");
                }
                if(File.Exists(Path.Combine(dir,"run-flow.test"))){
                    Pref.FileName=Path.Combine(dir,"testsettings.json");
                    cfg.Folder=dir;cfg.Speaker=cfg.Mic=cfg.Cursor=false;
                    UI.Theme(1);video=true;wasOpen=true;busy=true;
                    hwnd=new System.Windows.Interop.WindowInteropHelper(home).Handle;
                    var sc=System.Windows.Forms.Screen.PrimaryScreen;
                    using(var fake=new D.Bitmap(Path.Combine(dir,"marks.png"))){
                        var selection=new Selection(sc,false,false,false,fake);
                        selection.Finished=(a,h)=>{};
                        selection.Show();await Task.Delay(180);
                        selection.VerifySelection(dir);
                    }
                    File.AppendAllText(log,"SELECTION OK\n");
                    await CaptureChecks.Live(dir,sc);
                    foreach(int slot in new[]{3,4}){
                        using(var fake=new D.Bitmap(Path.Combine(dir,"marks.png"))){
                            var select=new Selection(sc,false,false,false,fake);
                            var complete=new TaskCompletionSource<D.Rectangle>();
                            select.Finished=(a,h)=>complete.TrySetResult(a);
                            select.Show();await Task.Delay(100);select.ClickMode(1);select.ClickMode(slot);
                            if(await Task.WhenAny(complete.Task,Task.Delay(1500))!=complete.Task||
                               select.RequestWindow!=(slot==3)||complete.Task.Result!=(slot==3?D.Rectangle.Empty:sc.Bounds))
                                throw new Exception("Recording mode selection "+slot);
                        }
                    }
                    File.AppendAllText(log,"MODE BAR OK\n");
                    var art=new System.Windows.Forms.Form{StartPosition=System.Windows.Forms.FormStartPosition.CenterScreen,FormBorderStyle=System.Windows.Forms.FormBorderStyle.None,ClientSize=new D.Size(960,540),ShowInTaskbar=false,BackColor=D.Color.MidnightBlue};
                    int x=0;
                    art.Paint+=(s,e)=>{
                        using(var font=new D.Font("Segoe UI",24))e.Graphics.DrawString("SnipLite     /     Recording test",font,D.Brushes.White,80,90);
                        e.Graphics.FillRectangle(D.Brushes.Turquoise,x,300,140,70);
                    };
                    var clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
                    clock.Tick+=(s,e)=>{x=(x+12)%820;art.Invalidate(new D.Rectangle(0,300,960,70));};
                    art.Show();clock.Start();await Task.Delay(220);
                    var guideTest=new BorderGuide(art.Bounds); guideTest.Show();
                    if(guideTest.Region.IsVisible(30,30)||!guideTest.Region.IsVisible(1,1))throw new Exception("Border");
                    guideTest.Close();
                    Prepare(sc,art.Bounds,art.Handle);
                    await Task.Delay(200);
                    Snapshot(bar,Path.Combine(dir,"ready.png"));
                    File.AppendAllText(log,"BAR EXCLUSION "+UI.SetWindowDisplayAffinity(new System.Windows.Interop.WindowInteropHelper(bar).Handle,0x11)+"\n");
                    Start(sc,art.Bounds,art.Handle);
                    for(int i=0;i<50&&!ready;i++)await Task.Delay(100);
                    if(!ready)throw new Exception("Ready timeout");
                    File.AppendAllText(log,"READY\n");
                    await Task.Delay(1050);
                    Snapshot(bar,Path.Combine(dir,"bar.png"));
                    Pause();await Task.Delay(670);Pause();
                    await Task.Delay(1030);Stop();
                    for(int i=0;i<80&&rec!=null;i++)await Task.Delay(100);
                    clock.Stop();art.Close();
                    if(rec!=null||!File.Exists(lastFile))throw new Exception("Finish timeout");
                    if(Path.GetDirectoryName(lastFile)!=cfg.Folder)throw new Exception("Recording destination");
                    if(Relocate(lastFile,null)!=lastFile||!File.Exists(lastFile))throw new Exception("Save canceled");
                    string copy=Path.Combine(dir,Guid.NewGuid()+".mp4");
                    var nextPath=Relocate(lastFile,copy);
                    lastFile=Relocate(nextPath,lastFile);
                    if(File.Exists(Path.Combine(dir,"toast.test")))File.AppendAllText(log,"TOAST "+Alerts.Show(lastFile)+"\n");
                    File.AppendAllText(log,"SAVED "+lastFile+" "+elapsed.Elapsed.TotalSeconds+"\n");
                }
                File.AppendAllText(log,"PASS\n");
            }catch(Exception ex){File.AppendAllText(log,ex.ToString()+"\n");}
            Application.Current.Shutdown();
        }));
    }
 }
}

