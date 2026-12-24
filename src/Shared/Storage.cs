using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace SnipLite {
 static partial class App {
    internal static string PathFor(string ext){
        string folder=ext==".png"?cfg.PhotoFolder:cfg.Folder;
        Directory.CreateDirectory(folder);
        string name="SnipLite_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        string path=Path.Combine(folder,name+ext);
        for(int i=1;File.Exists(path);i++)path=Path.Combine(folder,name+"_"+i+ext);
        return path;
    }
    static string Ask(string suggested,bool movie,IWin32Window owner){
        using(var dlg=new SaveFileDialog{
            Title=movie?"录屏另存为（取消将保留原文件）":"截图另存为",
            Filter=movie?"MP4 视频 (*.mp4)|*.mp4":"PNG 图像 (*.png)|*.png",
            DefaultExt=movie?"mp4":"png",AddExtension=true,CheckPathExists=true,
            FileName=Path.GetFileName(suggested),InitialDirectory=Path.GetDirectoryName(suggested),
            RestoreDirectory=true,OverwritePrompt=true}){
            return dlg.ShowDialog(owner)==DialogResult.OK?dlg.FileName:null;
        }
    }
    static void Commit(string temp,string dest){
        if(File.Exists(dest))File.Replace(temp,dest,null);
        else File.Move(temp,dest);
    }
    internal static bool SaveImage(Bitmap bitmap,IWin32Window owner){
        string path=PathFor(".png");
        if(cfg.AskPicture)path=Ask(path,false,owner);
        if(path==null)return false;
        string tmp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid()+".tmp");
        try{
            bitmap.Save(tmp,ImageFormat.Png);
            Commit(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
        SavedShot(path);return true;
    }
    internal static string Relocate(string src,string dest){
        if(dest==null||string.Equals(Path.GetFullPath(src),Path.GetFullPath(dest),StringComparison.OrdinalIgnoreCase))return src;
        if(!File.Exists(dest)&&string.Equals(Path.GetPathRoot(src),Path.GetPathRoot(dest),StringComparison.OrdinalIgnoreCase)){
            File.Move(src,dest);return dest;
        }
        string temp=Path.Combine(Path.GetDirectoryName(dest),Guid.NewGuid()+".tmp");
        try{
            File.Copy(src,temp);
            Commit(temp,dest);
        }finally{if(File.Exists(temp))File.Delete(temp);}
        File.Delete(src);return dest;
    }
    static async System.Threading.Tasks.Task<string> SaveRecording(string src){
        if(!cfg.AskVideo)return src;
        try{
            var dest=Ask(src,true,new WindowOwner(new System.Windows.Interop.WindowInteropHelper(bar).Handle));
            return await System.Threading.Tasks.Task.Run(()=>Relocate(src,dest));
        }catch(Exception e){Warn("未能完成另存，原录屏保留在\n"+src+"\n"+e.Message);return src;}
    }
    class WindowOwner:IWin32Window{
        public IntPtr Handle{get;private set;}
        public WindowOwner(IntPtr handle){Handle=handle;}
    }
 }
}
