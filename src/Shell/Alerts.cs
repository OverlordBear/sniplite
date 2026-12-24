using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace SnipLite {
    static class Alerts {
        internal const string Id="SnipLite.Desktop.Capture";
        [StructLayout(LayoutKind.Sequential)]struct Key {public Guid id;public uint pid;}
        [StructLayout(LayoutKind.Explicit,Size=24)]struct Value {
            [FieldOffset(0)]public ushort type;
            [FieldOffset(8)]public IntPtr data;
        }
        [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore{
            void Count(out uint count);
            void GetAt(uint n,out Key k);
            void GetValue(ref Key key,out Value value);
            void SetValue(ref Key key,ref Value value);
            void Commit();
        }
        // Set the AUMID on the shortcut already created by NSIS.
        internal static bool Register(){
            var programs=File.Exists(Bridge.Location("SnipLite.Service.exe"))?Environment.SpecialFolder.CommonPrograms:Environment.SpecialFolder.Programs;
            string path=Path.Combine(Environment.GetFolderPath(programs),"轻截 SnipLite","轻截 SnipLite.lnk");
            if(!File.Exists(path))return false;
            object link=null;
            try{
                link=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
                var file=(IPersistFile)link;file.Load(path,2);
                var properties=(IPropertyStore)link;
                var key=new Key{id=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),pid=5};
                var val=new Value{type=31,data=Marshal.StringToCoTaskMemUni(Id)};
                try{properties.SetValue(ref key,ref val);}
                finally{Marshal.FreeCoTaskMem(val.data);}
                // Stub ToastActivatorCLSID keeps protocol-only toasts in Action Center.
                key.pid=26;
                val=new Value{type=72,data=Marshal.AllocCoTaskMem(16)};
                try{
                    Marshal.Copy(new Guid("6F04454B-C147-420D-AC2B-45FEAFDB3C59").ToByteArray(),0,val.data,16);
                    properties.SetValue(ref key,ref val);properties.Commit();file.Save(path,true);
                }
                finally{Marshal.FreeCoTaskMem(val.data);}
                return true;
            }catch{return false;}
            finally{if(link!=null)Marshal.FinalReleaseComObject(link);}
        }
        internal static XmlDocument Content(string file){
            string uri=CaptureLink.Create(file);
            var xml=new XmlDocument();
            xml.LoadXml("<toast activationType='protocol' launch='"+uri+"'>"+
                "<visual><binding template='ToastGeneric'><text/><text/><text placement='attribution'/></binding></visual>"+
                "<actions><action activationType='protocol' arguments='"+uri+"' content='打开文件位置'/></actions></toast>");
            var lines=xml.GetElementsByTagName("text");
            lines[0].InnerText=Path.GetExtension(file).ToLowerInvariant()==".mp4"?"录屏已保存":"截图已保存";
            lines[1].InnerText=Path.GetFileName(file);
            lines[2].InnerText=Path.GetDirectoryName(file);
            return xml;
        }
        internal static bool Show(string file){
            try{
                if(!CaptureLink.Registered())return false;
                var notifier=ToastNotificationManager.CreateToastNotifier(Id);
                try{if(notifier.Setting!=NotificationSetting.Enabled)return false;}catch(Exception ex){if(ex.HResult!=unchecked((int)0x80070490))throw;}
                notifier.Show(new ToastNotification(Content(file)));
                return true;
            }catch{return false;}
        }
        internal static void Clear(){try{ToastNotificationManager.History.Clear(Id);}catch{}}
    }
}

