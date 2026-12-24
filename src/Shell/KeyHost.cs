using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyVersion("1.2.1.0")]
[assembly:AssemblyTitle("轻截 · 快捷键")]
namespace SnipLite {
 sealed class KeyHost: NativeWindow, IDisposable {
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr window,int id,uint mods,uint vk);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr window,int id);
    readonly int mode;
    int shot,video;
    SnipShortcut chord;
    readonly Stopwatch debounce=Stopwatch.StartNew();
    bool launched;
    int Bind(int id,uint mods,uint vk,int name){
        return RegisterHotKey(Handle,id,0x4000|mods,vk)?name:0;
    }
    KeyHost(int m){
        mode=m;
        CreateHandle(new CreateParams{Caption=Bridge.Caption,Style=0,ExStyle=0x80});
        if(m==1){
            shot=Bind(1,12,83,1);
            if(shot==0){chord=new SnipShortcut(Handle);if(chord.Active)shot=1;}
        }
        if(m==2)shot=Bind(1,0,44,3);
        if(shot==0&&m!=3)shot=Bind(1,3,83,4);
        if(shot==0&&m!=3)shot=Bind(1,7,83,6);
        if(m==1||m==2)video=Bind(2,12,82,2);
        if(video==0)video=Bind(2,3,82,5);
        if(video==0&&(m==0||m==3))video=Bind(2,12,82,2);
        if(video==0)video=Bind(2,7,82,7);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==Bridge.Query){m.Result=new IntPtr(((mode+1)<<8)|(shot<<4)|video);return;}
        if(m.Msg==Bridge.Shutdown){m.Result=new IntPtr(1);Application.ExitThread();return;}
        if(m.Msg==SnipShortcut.Trigger||m.Msg==0x312){
            if(launched&&debounce.ElapsedMilliseconds<400)return;
            debounce.Restart();launched=true;
            try{using(var p=Bridge.Launch("SnipLite.exe",m.Msg==0x312&&m.WParam.ToInt32()==2?"--record":"--shot")){}}
            catch(Exception e){MessageBox.Show(e.Message,"轻截");}
            return;
        }
        base.WndProc(ref m);
    }
    public void Dispose(){
        if(chord!=null)chord.Dispose();
        UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);DestroyHandle();
    }
    [STAThread] static void Main(string[] args){
        if(args.Length==1&&args[0]=="--stop"){Bridge.Stop();return;}
        int m;
        if(args.Length!=1||!int.TryParse(args[0],out m)||m<0||m>3)return;
        bool first;
        using(var guard=new Mutex(true,@"Local\SnipLite.Keys.6F04454B",out first)){
            if(!first)return;
            using(var host=new KeyHost(m))Application.Run();
        }
    }
 }
}
