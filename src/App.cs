using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using F=System.Windows.Forms;
using D=System.Drawing;
using System.Reflection;
using Microsoft.Win32;

[assembly:AssemblyTitle("轻截 SnipLite")]
[assembly:AssemblyVersion("1.5.0.0")]
namespace SnipLite {
 static partial class App {
    internal static Pref cfg;
    static Window home;
    static bool video,busy,wasOpen,configuring,quitting,testing=false;
    static int pins;
    static string tip="",snipKey,recKey,lastFile;
    static IntPtr hwnd;
    [DllImport("dwmapi.dll")]static extern int DwmFlush();
    static System.Threading.Mutex mutex;
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr a,IntPtr b);
    static uint wake=RegisterWindowMessage("SnipLite.Show.6F04454B");
    const string StartupKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly bool Integrated=File.Exists(Bridge.Location("SnipLite.Service.exe"));
    static bool LoginEnabled(){
        if(Integrated)return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\SnipLite","ServiceSignIn",0)==1;
        using(var key=Registry.CurrentUser.OpenSubKey(StartupKey)){
            return key!=null&&key.GetValue("SnipLite.Keys")!=null;
        }
    }
    static void Login(bool enabled){
        if(Integrated){
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\SnipLite","ServiceSignIn",enabled?1:0);
            return;
        }
        using(var key=Registry.CurrentUser.CreateSubKey(StartupKey)){
            if(enabled&&cfg.Background&&cfg.Keys!=4)
                key.SetValue("SnipLite.Keys","\""+Bridge.Location("SnipLite.Agent.exe")+"\" "+cfg.Keys);
            else key.DeleteValue("SnipLite.Keys",false);
        }
    }
    [STAThread]static void Main(string[] args){
        string cmd=args.Length==0?"":args[0];
        if(cmd=="--agent-mode"){
            var pref=Pref.Load();
            Environment.ExitCode=100+(pref.Background?pref.Keys:4);return;
        }
        if(cmd=="--reveal"){
            Environment.ExitCode=args.Length==2&&CaptureLink.Reveal(CaptureLink.Resolve(args[1]))?0:1;
            return;
        }
        if(cmd=="--register-notifications"){Environment.ExitCode=Alerts.Register()?0:1;return;}
        if(cmd=="--remove-notifications"){Alerts.Clear();return;}
        if(cmd=="--end-session"){Bridge.Stop();PostMessage(new IntPtr(65535),wake,new IntPtr(4),IntPtr.Zero);return;}
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        System.Windows.Forms.Integration.WindowsFormsHost.EnableWindowsFormsInterop();
#if DIAGNOSTICS
        if(args.Length==2&&cmd=="--check"){testing=true;Check(args[1]);app.Run();return;}
#endif
        int op=cmd=="--shot"?1:cmd=="--record"?2:cmd=="--settings"?3:0;
        bool start;mutex=new System.Threading.Mutex(true,@"Local\SnipLite.6F04454B",out start);
        if(!start){PostMessage(new IntPtr(65535),wake,new IntPtr(op),IntPtr.Zero);return;}
        cfg=Pref.Load();UI.Theme(cfg.Theme);
        home=UI.Win("轻截 SnipLite",Glass.HomeWidth);
        home.Closing+=(s,e)=>{if(!quitting){e.Cancel=true;home.Dispatcher.BeginInvoke(new Action(HideHome));}};
        home.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)HideHome();};
        hwnd=new WindowInteropHelper(home).EnsureHandle();
        HwndSource.FromHwnd(hwnd).AddHook(Hook);
        app.Exit+=(s,e)=>{
            for(int i=3;i<=4;i++)UnregisterHotKey(hwnd,i);
            if(!cfg.Background)Bridge.Stop();
            mutex.ReleaseMutex();
        };
        app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;Warn(e.Exception.GetBaseException().Message);};
        Hotkeys();
        if(cmd=="--background"){if(!cfg.Background)Bridge.Stop();mutex.ReleaseMutex();return;}
        app.Dispatcher.BeginInvoke(new Action(()=>Dispatch(op)));
        app.Run();
    }
    static void Dispatch(int op){
        if(busy||configuring)return;
        if(op==4){if(pins==0)Quit();return;}
        if(op==1||op==2){Begin(op==2,true);return;}
        Open();if(op==3)Settings();
    }
    static IntPtr Hook(IntPtr h,int m,IntPtr w,IntPtr l,ref bool handled){
        if(m==wake){handled=true;int op=w.ToInt32();home.Dispatcher.BeginInvoke(new Action(()=>Dispatch(op)));}
        if(m==0x312){handled=true;if(w.ToInt32()==3)Pause();if(w.ToInt32()==4)Stop();}
        return IntPtr.Zero;
    }
    static void Hotkeys(){
        snipKey=recKey="未绑定";tip="";
        int status=Bridge.Send(Bridge.Query);
        if(status!=0&&cfg.Keys<4&&(status>>8)!=cfg.Keys+1&&Bridge.Send(Bridge.Rebind,cfg.Keys)!=0)
            status=Bridge.Send(Bridge.Query);
        if((status>>8)!=cfg.Keys+1){
            if(status!=0)Bridge.Stop();
            if(cfg.Keys==4)return;
            try{
                using(var proc=Bridge.Launch("SnipLite.Agent.exe",cfg.Keys.ToString())){
                    for(int i=0;i<60;i++){
                        status=Bridge.Send(Bridge.Query);
                        if(status!=0)break;
                        System.Threading.Thread.Sleep(20);
                    }
                }
            }catch(Exception ex){tip="快捷键未启动  "+ex.Message;return;}
        }
        int s=(status>>4)&15,r=status&15;
        if(s<8&&r<8){snipKey=Bridge.Names[s];recKey=Bridge.Names[r];}
        if((s==0&&cfg.Keys!=3)||r==0)tip="部分快捷键不可用，请从开始菜单启动。";
    }
    internal static void Warn(string msg){MessageBox.Show(msg,"轻截 SnipLite",MessageBoxButton.OK,MessageBoxImage.Information);}
    static void Open(){if(busy||configuring)return;DrawHome();home.Show();home.WindowState=WindowState.Normal;home.Activate();}
    static void HideHome(){if(busy||configuring)return;home.Hide();ExitWhenIdle();}
    internal static void PinState(int delta){pins+=delta;if(delta<0)ExitWhenIdle();}
    static void ExitWhenIdle(){
        if(testing||quitting)return;
        home.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{
            if(!home.IsVisible&&!busy&&!configuring&&pins==0&&!quitting)Quit();
        }));
    }
    static void Quit(){if(busy||configuring)return;quitting=true;Application.Current.Shutdown();}
    static void Folder(){
        try{var path=video?cfg.Folder:cfg.PhotoFolder;Directory.CreateDirectory(path);Process.Start("explorer.exe","\""+path+"\"");}
        catch(Exception ex){Warn(ex.Message);}
    }
    static void Reveal(string file){if(!CaptureLink.Reveal(file))Warn("无法定位文件，请检查保存目录是否仍然可用。");}
    static void Notify(string message,string path){
        lastFile=path;tip=message;
        if(cfg.NotifySaved&&!testing&&!Alerts.Show(path)){
            tip="系统通知不可用  ·  "+Path.GetFileName(path);
            if(!home.IsVisible&&!wasOpen)Fallback(path);
        }
    }
    static void Fallback(string path){
        var w=UI.Win("轻截",375,true);
        w.WindowStartupLocation=WindowStartupLocation.Manual;
        w.Left=SystemParameters.WorkArea.Right-390;w.Top=SystemParameters.WorkArea.Bottom-100;
        var open=UI.Btn("","定位",()=>{Reveal(path);w.Close();},2,56);
        var label=UI.T("已保存  "+Path.GetFileName(path),12);label.MaxWidth=265;
        UI.Set(w,UI.Ends(label,open),true);
        PinState(1);
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
        timer.Tick+=(s,e)=>w.Close();w.Closed+=(s,e)=>{timer.Stop();PinState(-1);};
        w.ShowActivated=false;w.Show();timer.Start();
    }
    static void Done(){busy=false;if(wasOpen)Open();else ExitWhenIdle();}

    static async void Begin(bool movie,bool forceRegion=false){
        if(busy||configuring)return; busy=true;video=movie; wasOpen=home.IsVisible&&home.WindowState!=WindowState.Minimized;
        tip="";lastFile=null;home.Hide();
        await Task.Yield();
        if(wasOpen)DwmFlush();
        try{
            var screen=F.Screen.FromPoint(F.Cursor.Position);
            if(!forceRegion&&movie&&cfg.Mode==2){PickWindow();return;}
            var select=new Selection(screen,movie,!forceRegion&&cfg.Mode!=0,!forceRegion&&cfg.Mode==2);
            select.Finished=(area,hw)=>{
                if(select.RequestSettings){busy=false;Open();Settings();}
                else if(select.RequestScroll){StartScroll(area);}
                else if(select.RequestWindow){video=true;PickWindow();}
                else if(area.Width>0){video=true;Prepare(screen,area,hw);}
                else Done();
            };
            select.Show();select.Activate();
        }catch(Exception ex){Done();Warn(ex.Message);}
    }
    static void PickWindow(){
        var w=UI.Win("选择窗口",458,true);w.ShowInTaskbar=true;
        var list=new ListBox{Height=290,DisplayMemberPath="Title",FontSize=14,Foreground=UI.Ink,Background=UI.Card,BorderBrush=UI.Line,Padding=new Thickness(5)};
        foreach(var win in ScreenRecorderLib.Recorder.GetWindows())if(!string.IsNullOrWhiteSpace(win.Title)&&win.Handle!=hwnd)list.Items.Add(win);
        var panel=UI.Col(list);panel.Margin=new Thickness(18,2,18,18);
        IntPtr target=IntPtr.Zero;
        Action choose=()=>{var win=list.SelectedItem as ScreenRecorderLib.RecordableWindow;if(win==null)return; target=win.Handle;w.Close();};
        var btn=UI.Btn("\uE8B2","选取窗口",choose,1);btn.Margin=new Thickness(0,14,0,0);panel.Children.Add(btn);
        UI.Set(w,UI.Col(UI.Title(w,"录制窗口",w.Close),panel));list.MouseDoubleClick+=(s,e)=>choose();
        w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();if(e.Key==Key.Enter)choose();};
        w.Closed+=(s,e)=>{
            if(target==IntPtr.Zero){Done();return;}
            UI.R r; if(!UI.GetWindowRect(target,out r)||r.L<-20000){Done();Warn("请先恢复要录制的窗口。");return;}
            Prepare(F.Screen.FromHandle(target),D.Rectangle.FromLTRB(r.L,r.T,r.Ri,r.B),target);
        };
        w.Show();w.Activate();
    }
 }
}

