using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace SnipLite {
    internal static class Frost {
        [StructLayout(LayoutKind.Sequential)]
        struct Accent { public int state,flags,color,animation; }
        [StructLayout(LayoutKind.Sequential)]
        struct Attribute { public int id; public IntPtr policy; public UIntPtr size; }
        [DllImport("user32.dll")]
        static extern bool SetWindowCompositionAttribute(IntPtr window,ref Attribute data);
        [DllImport("dwmapi.dll")]
        static extern int DwmIsCompositionEnabled(out bool enabled);

        internal static bool Allowed {
            get {
                if(App.cfg==null||!App.cfg.Frosted||SystemParameters.HighContrast||
                   SystemParameters.IsRemoteSession)return false;
                try {
                    return Convert.ToInt32(Registry.GetValue(
                        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                        "EnableTransparency",1))!=0;
                }catch{return false;}
            }
        }
        // Windows 10 composition is optional. Keep a solid surface whenever
        // the native accent API or desktop composition is unavailable.
        internal static bool Apply(Window w){
            var handle=new WindowInteropHelper(w).Handle;
            if(handle==IntPtr.Zero)return false;
            IntPtr ptr=IntPtr.Zero;
            try{
                bool dwm;
                if(DwmIsCompositionEnabled(out dwm)!=0||!dwm)return false;
                bool enabled=Allowed;
                var policy=new Accent{state=enabled?3:0};
                int n=Marshal.SizeOf(typeof(Accent));
                ptr=Marshal.AllocHGlobal(n);
                Marshal.StructureToPtr(policy,ptr,false);
                var data=new Attribute{id=19,policy=ptr,size=(UIntPtr)n};
                return SetWindowCompositionAttribute(handle,ref data)&&enabled;
            }catch(EntryPointNotFoundException){return false;}
            catch(DllNotFoundException){return false;}
            finally{if(ptr!=IntPtr.Zero)Marshal.FreeHGlobal(ptr);}
        }
    }
}
