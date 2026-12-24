using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Input;
using System.Threading.Tasks;
using ScreenRecorderLib;
using F=System.Windows.Forms;
using D=System.Drawing;

namespace SnipLite {
 static partial class App {
    static Window bar;
    static BorderGuide guide;
    // Only draw in the margin outside the captured pixels. Leave mouse input untouched.
    sealed class BorderGuide : F.Form {
        public BorderGuide(D.Rectangle area){
            FormBorderStyle=F.FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
            StartPosition=F.FormStartPosition.Manual;AutoScaleMode=F.AutoScaleMode.None;
            area.Inflate(2,2);Bounds=area;BackColor=D.Color.FromArgb(15,137,239);
            var ring=new D.Region(ClientRectangle);ring.Exclude(new D.Rectangle(2,2,Width-4,Height-4));Region=ring;
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override F.CreateParams CreateParams{get{
            var cp=base.CreateParams;cp.ExStyle|=0x08000000|0x20|0x80;return cp;
        }}
        protected override void WndProc(ref F.Message m){
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);
        }
    }
    static TextBlock timer;
    static Button pauseBtn,stopBtn;
    static Recorder rec;
    static bool finishing,ready,paused,discard;
    static string output;
    static Stopwatch elapsed=new Stopwatch();
    static DispatcherTimer tick;
    static void Prepare(F.Screen screen,D.Rectangle area,IntPtr window){
        bar=UI.Win("轻截 · 准备录制",0,true);
        bar.AllowsTransparency=false;bar.Background=UI.Card;
        bar.PreviewKeyDown+=(s,e)=>{if(rec==null&&e.Key==Key.Escape)bar.Close();};
        bar.Closing+=(s,e)=>{if(rec!=null){e.Cancel=true;Stop();}};
        bar.Closed+=(s,e)=>{if(guide!=null){guide.Close();guide=null;}bar=null;Done();};
        if(window==IntPtr.Zero&&area!=screen.Bounds){guide=new BorderGuide(area);guide.Show();}
        Action render=null;
        render=()=>{
            string size=window==IntPtr.Zero?(area.Width&~1)+" × "+(area.Height&~1):"窗口";
            var head=UI.T("  "+size+"   ·   "+cfg.Fps+" FPS   ",13,UI.Muted);
            var p=UI.Row(head,
                UI.Btn(cfg.Speaker?"\uE767":"\uE74F","",()=>{cfg.Speaker=!cfg.Speaker;render();},cfg.Speaker?2:0,38,"系统声音"+(cfg.Speaker?"已开启":"已关闭")),
                UI.Btn(cfg.Mic?"\uE720":"\uEC54","",()=>{cfg.Mic=!cfg.Mic;render();},cfg.Mic?2:0,38,"麦克风"+(cfg.Mic?"已开启":"已关闭")),
                UI.Btn("\uE768","开始录制",()=>Start(screen,area,window),1),
                UI.Btn("\uE8BB","",bar.Close,0,36,"取消"));
            UI.Drag(bar,head);UI.Set(bar,p,true);
        };
        render();bar.Show();bar.Activate();UI.Place(bar,screen.Bounds,area,true);
    }
    static void Start(F.Screen screen,D.Rectangle area,IntPtr window){
        if(rec!=null)return;
        try{
            cfg.Save();output=PathFor(".mp4");
            var crop=new D.Rectangle(area.X-screen.Bounds.X,area.Y-screen.Bounds.Y,area.Width,area.Height);
            if(window!=IntPtr.Zero)crop=D.Rectangle.Empty;
            finishing=ready=paused=discard=false;elapsed.Reset();
            var current=Engine.Create(screen.DeviceName,window,crop,cfg.Fps,cfg.Speaker,cfg.Mic,cfg.Cursor,cfg.Hardware,null,(long)area.Width*area.Height);
            rec=current;
            timer=UI.T("准备中",15,UI.Ink,true);timer.Width=89;timer.TextAlignment=TextAlignment.Center;
            timer.FontFamily=new System.Windows.Media.FontFamily("Consolas, Microsoft YaHei UI");
            UI.Drag(bar,timer);
            pauseBtn=UI.Btn("\uE769","",Pause,2,40,"暂停 / 继续");
            stopBtn=UI.Btn("\uE71A","停止",Stop,3,82,"保存并停止");
            pauseBtn.IsEnabled=stopBtn.IsEnabled=false;
            var drop=UI.Btn("\uE74D","",()=>{
                if(!ready||finishing)return;
                if(!paused)Pause();
                if(MessageBox.Show(bar,"放弃本次录制并删除这一段视频？","轻截",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                    discard=true;Stop();
                }
            },0,34,"放弃录制");
            UI.Set(bar,UI.Row(UI.T("  ●",16,UI.B("#DB3445")),timer,pauseBtn,stopBtn,drop),true);
            bar.UpdateLayout();UI.Place(bar,screen.Bounds,area,true);
            if(!UI.SetWindowDisplayAffinity(new WindowInteropHelper(bar).Handle,0x11)&&window==IntPtr.Zero && area.Contains(screen.Bounds)){
                if(MessageBox.Show(bar,"当前系统无法隐藏控制条，继续录制可能会包含控制条。","轻截",MessageBoxButton.OKCancel)!=MessageBoxResult.OK){
                    current.Dispose();rec=null;bar.Close();return;
                }
            }
            tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
            tick.Tick+=(s,e)=>{if(!paused&&ready&&!finishing)timer.Text=elapsed.Elapsed.ToString(@"hh\:mm\:ss");};
            current.OnStatusChanged+=(s,e)=>{
                if(e.Status==RecorderStatus.Recording)home.Dispatcher.BeginInvoke(new Action(()=>{
                    if(rec!=current||ready||finishing)return;
                    if(guide!=null)guide.BackColor=D.Color.FromArgb(223,55,67);ready=true;elapsed.Start();tick.Start();pauseBtn.IsEnabled=stopBtn.IsEnabled=true;
                    if(RegisterHotKey(hwnd,3,0x4003,80))pauseBtn.ToolTip="暂停 / 继续   Ctrl + Alt + P";
                    if(RegisterHotKey(hwnd,4,0x4003,81))stopBtn.ToolTip="停止   Ctrl + Alt + Q";
                }));
            };
            current.OnRecordingFailed+=(s,e)=>home.Dispatcher.BeginInvoke(new Action(()=>Finish(current,e.Error??"录制失败")));
            current.OnRecordingComplete+=(s,e)=>home.Dispatcher.BeginInvoke(new Action(()=>Finish(current,null)));
            current.Record(output);
        }catch(Exception ex){
            if(rec!=null)Finish(rec,ex.Message);
            else {bar.Close();Warn(ex.Message);}
        }
    }
    static void Pause(){
        if(rec==null||!ready||finishing)return;
        if(paused){rec.Resume();elapsed.Start();}else{rec.Pause();elapsed.Stop();timer.Text="已暂停";}
        paused=!paused;if(guide!=null)guide.BackColor=paused?D.Color.DarkOrange:D.Color.FromArgb(223,55,67);
        ((TextBlock)((StackPanel)((Border)pauseBtn.Content).Child).Children[0]).Text=paused?"\uE768":"\uE769";
    }
    static void Stop(){
        if(rec==null||finishing||!ready)return;
        finishing=true;elapsed.Stop();tick.Stop();timer.Text="保存中";
        pauseBtn.IsEnabled=stopBtn.IsEnabled=false;
        var current=rec;
        Task.Run(()=>{try{current.Stop();}catch(Exception ex){home.Dispatcher.BeginInvoke(new Action(()=>Finish(current,ex.Message)));}});
    }
    static async void Finish(Recorder current,string error){
        if(rec!=current)return;
        UnregisterHotKey(hwnd,3);UnregisterHotKey(hwnd,4);
        if(tick!=null){tick.Stop();tick=null;}elapsed.Stop();
        rec=null;current.Dispose();
        if(error==null&&(!File.Exists(output)||new FileInfo(output).Length==0))error="没有生成有效的视频。";
        if(error==null){
            if(discard){try{File.Delete(output);tip="本次录制已放弃";}catch{tip="视频未能删除，请检查保存目录。";}}
            else {
                if(cfg.AskVideo){if(guide!=null)guide.Hide();bar.Hide();}
                output=await SaveRecording(output);
                Notify("录屏已保存   "+Path.GetFileName(output)+"   ·   点击定位文件",output);
            }
        }
        bar.Close();
        if(error!=null)Warn("录制未完成。请检查保存目录、音频设备，或关闭硬件编码后重试。\n\n"+error);
    }
 }
}
