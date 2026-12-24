using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SnipLite {
 internal static class Bridge {
    internal const string Caption="SnipLite.Keys.6F04454B";
    internal const int Query=0x8000+90,Shutdown=Query+1,Rebind=Query+2;
    internal static readonly string[] Names={"未绑定","Win + Shift + S","Win + Shift + R","PrtSc","Ctrl + Alt + S","Ctrl + Alt + R","Ctrl + Alt + Shift + S","Ctrl + Alt + Shift + R"};
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr a,IntPtr b,uint flags,uint timeout,out IntPtr result);
    internal static int Send(int msg,int mode=0){
        var h=FindWindow(null,Caption);
        IntPtr result;
        if(h==IntPtr.Zero||SendMessageTimeout(h,msg,new IntPtr(mode),IntPtr.Zero,2,600,out result)==IntPtr.Zero)return 0;
        return result.ToInt32();
    }
    internal static string Location(string file){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file);}
    internal static Process Launch(string exe,string args){
        return Process.Start(new ProcessStartInfo(Location(exe),args){UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory});
    }
    internal static void Stop(){
        if(Send(Shutdown)==0)return;
        for(int i=0;i<40&&Send(Query)!=0;i++)System.Threading.Thread.Sleep(25);
    }
 }
}
