using System;
using System.Threading;
using System.Windows.Threading;
using System.Runtime.InteropServices;

namespace SnipLite {
    // RegisterHotKey cannot override the shell's capture chord. Keep the callback
    // on its own message loop so rendering and encoding never block typing.
    sealed class SnipShortcut : IDisposable {
        delegate IntPtr Filter(int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll", SetLastError=true)] static extern IntPtr SetWindowsHookEx(int id, Filter callback, IntPtr module, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr token);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr token,int code,IntPtr msg,IntPtr data);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")]static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")]static extern bool PostMessage(IntPtr target,uint msg,IntPtr w,IntPtr l);
        internal const int Trigger=0x8000+82;
        readonly IntPtr target;
        readonly Filter callback;
        readonly Thread thread;
        Dispatcher loop;
        IntPtr token;
        bool held;
        internal bool Active{get{return token!=IntPtr.Zero;}}
        static bool Down(int vk){return GetAsyncKeyState(vk)<0;}
        internal SnipShortcut(IntPtr handle){
            target=handle;
            callback=OnShortcut;
            using(var ready=new ManualResetEvent(false)){
                thread=new Thread(new ThreadStart(()=>{
                    loop=Dispatcher.CurrentDispatcher;
                    token=SetWindowsHookEx(13,callback,GetModuleHandle(null),0);
                    ready.Set();
                    if(token==IntPtr.Zero)return;
                    try{Dispatcher.Run();}
                    finally{UnhookWindowsHookEx(token);token=IntPtr.Zero;}
                }));
                thread.IsBackground=true;thread.Name="SnipLite shortcut";thread.Start();ready.WaitOne();
            }
        }
        static bool Exact(){return (Down(0x5B)||Down(0x5C))&&Down(0x10)&&!Down(0x11)&&!Down(0x12);}
        IntPtr OnShortcut(int code,IntPtr msg,IntPtr data){
            if(code==0 && Marshal.ReadInt32(data)==0x53){
                int kind=msg.ToInt32();
                if(kind==0x100||kind==0x104){
                    if(held)return new IntPtr(1);
                    if(Exact() && PostMessage(target,Trigger,IntPtr.Zero,IntPtr.Zero)){
                        held=true;return new IntPtr(1);
                    }
                }else if(held&&(kind==0x101||kind==0x105)){
                    held=false;return new IntPtr(1);
                }
            }
            return CallNextHookEx(IntPtr.Zero,code,msg,data);
        }
        public void Dispose(){
            if(Active){loop.BeginInvokeShutdown(DispatcherPriority.Send);thread.Join(1000);}
            GC.KeepAlive(callback);
        }
    }
}
