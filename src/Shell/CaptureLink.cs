using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace SnipLite {
    // A toast can outlive the UI process. Bind its destination to this Windows
    // user without keeping a second history of captures on disk.
    static class CaptureLink {
        const string Scheme="sniplite-6f04454b";
        const string Prefix=Scheme+":reveal/";
        static readonly byte[] purpose=Encoding.UTF8.GetBytes("SnipLite.Desktop.Capture/reveal/v1");

        internal static bool Registered(){
            using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Classes\"+Scheme+@"\shell\open\command")){
                string command="\""+typeof(CaptureLink).Assembly.Location+"\" --reveal \"%1\"";
                return key!=null && string.Equals(key.GetValue("") as string,command,StringComparison.OrdinalIgnoreCase);
            }
        }

        internal static string Create(string file){
            byte[] data=Encoding.UTF8.GetBytes(Path.GetFullPath(file));
            byte[] blob=ProtectedData.Protect(data,purpose,DataProtectionScope.CurrentUser);
            return Prefix+Convert.ToBase64String(blob).TrimEnd('=').Replace('+','-').Replace('/','_');
        }

        internal static string Resolve(string uri){
            if(string.IsNullOrEmpty(uri)||uri.Length>4096||!uri.StartsWith(Prefix,StringComparison.Ordinal))return null;
            try{
                string encoded=uri.Substring(Prefix.Length).Replace('-','+').Replace('_','/');
                byte[] blob=Convert.FromBase64String(encoded.PadRight((encoded.Length+3)/4*4,'='));
                string path=Encoding.UTF8.GetString(ProtectedData.Unprotect(blob,purpose,DataProtectionScope.CurrentUser));
                return Path.IsPathRooted(path)&&Path.GetFullPath(path)==path ? path : null;
            }catch(CryptographicException){return null;}
            catch(FormatException){return null;}
            catch(ArgumentException){return null;}
            catch(IOException){return null;}
        }

        [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr ILCreateFromPathW(string path);
        [DllImport("shell32.dll")]
        static extern int SHOpenFolderAndSelectItems(IntPtr pidl,uint count,IntPtr children,uint flags);

        internal static bool Reveal(string file){
            if(string.IsNullOrEmpty(file))return false;
            try{
                if(!File.Exists(file)){
                    string dir=Path.GetDirectoryName(file);
                    if(!Directory.Exists(dir))return false;
                    System.Diagnostics.Process.Start("explorer.exe","\""+dir+"\"");
                    return true;
                }
                IntPtr pidl=ILCreateFromPathW(file);
                if(pidl==IntPtr.Zero)return false;
                try{return SHOpenFolderAndSelectItems(pidl,0,IntPtr.Zero,0)>=0;}
                finally{Marshal.FreeCoTaskMem(pidl);}
            }catch(Exception){return false;}
        }
    }
}
