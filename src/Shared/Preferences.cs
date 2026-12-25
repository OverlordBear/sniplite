using System;
using System.IO;
using System.Web.Script.Serialization;
namespace SnipLite {
 public class Pref {
    public bool Speaker=true, Mic=false, Cursor=true, Hardware=true, Quick=false, Background=true, NotifySaved=true, AskPicture=false, AskVideo=false;
    public bool Frosted=true, SmartSnap=true;
    public int Dim=32;
    public int Fps=60,Theme=0,Keys=1,Mode=0;
    public string PhotoFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"SnipLite");
    public string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"SnipLite");
    public Pref Copy(){return (Pref)MemberwiseClone();}
    internal static string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SnipLite","settings.json");
    public void Save(){
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        File.WriteAllText(FileName,new JavaScriptSerializer().Serialize(this));
    }
    public static Pref Load(){
        try{
            var v=new JavaScriptSerializer().Deserialize<Pref>(File.ReadAllText(FileName));
            if(v==null||v.Keys<0||v.Keys>4||v.Theme<0||v.Theme>2||v.Mode<0||v.Mode>2||(v.Fps!=60&&v.Fps!=30)||!Path.IsPathRooted(v.Folder))return new Pref();
            if(string.IsNullOrWhiteSpace(v.PhotoFolder)||!Path.IsPathRooted(v.PhotoFolder))v.PhotoFolder=new Pref().PhotoFolder;
            v.Dim=Math.Max(10,Math.Min(65,v.Dim));
            return v;
        }catch{return new Pref();}
    }
 }
}
