using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using F=System.Windows.Forms;

namespace SnipLite {
 static partial class App {
    static string[] modes={"矩形区域","整屏","指定窗口"};
    static string[] shortcuts={"与系统共存   ·   自动选择可用组合键","接管截图   ·   Win + Shift + S / R","PrtSc 截图   ·   Win + Shift + R 录屏","仅启用录屏快捷键","关闭启动快捷键"};
    static void Change(Action a){a();cfg.Save();DrawHome();}
    static void DrawHome(){
        var tabs=Glass.Group(Glass.Mode(3,"截图",!video,()=>{video=false;DrawHome();}),
            Glass.Mode(4,"录屏",video,()=>{video=true;DrawHome();}));
        tabs.Margin=new Thickness(0,5,0,13);
        var picker=Glass.Group(
            Glass.Mode(0,"矩形区域",cfg.Mode==0,()=>Change(()=>cfg.Mode=0)),
            Glass.Mode(1,"整屏",cfg.Mode==1,()=>Change(()=>cfg.Mode=1)),
            Glass.Mode(2,"指定窗口",cfg.Mode==2,()=>Change(()=>cfg.Mode=2)));
        var p=UI.Col(Glass.Top(home,Folder,Settings,HideHome),tabs,picker);
        if(video){
            var audio=UI.Row(
                UI.Btn(cfg.Speaker?"\uE767":"\uE74F","系统声音",()=>Change(()=>cfg.Speaker=!cfg.Speaker),cfg.Speaker?2:0,120,cfg.Speaker?"已开启，点击关闭":"已关闭，点击开启"),
                UI.Btn(cfg.Mic?"\uE720":"\uEC54","麦克风",()=>Change(()=>cfg.Mic=!cfg.Mic),cfg.Mic?2:0,105,cfg.Mic?"已开启":"已关闭"),
                UI.Btn("\uE916",cfg.Fps+" FPS",()=>Change(()=>cfg.Fps=cfg.Fps==60?30:60),0,110,"切换 30 / 60 FPS"));
            audio.Margin=new Thickness(0,10,0,0);audio.HorizontalAlignment=HorizontalAlignment.Center;p.Children.Add(audio);
        }
        var go=Glass.ActionButton(video?new[]{"选择录制区域","准备整屏录制","选择录制窗口"}[cfg.Mode]:new[]{"框选截图","截取整屏","截取窗口"}[cfg.Mode],()=>Begin(video));
        var keys=Glass.Key(video?recKey:snipKey);
        keys.ToolTip=video?"录屏快捷键":cfg.Keys==1?"直接打开矩形截图，可转录屏":"截图快捷键";
        var line=UI.Ends(keys,go);line.Margin=new Thickness(20,17,20,18);p.Children.Add(line);
        if(tip!=""){
            var t=UI.T(tip,12,UI.Blue);t.ToolTip=tip;t.Margin=new Thickness(20,-5,20,13);
            if(lastFile!=null){t.Cursor=Cursors.Hand;t.MouseLeftButtonDown+=(s,e)=>Reveal(lastFile);}
            p.Children.Add(t);
        }
        Glass.Surface(home,p);
    }
    static Grid Option(string label,string[] values,int selected,Action<int> set){
        var row=UI.Ends(UI.T(label),UI.Btn("",values[selected]+"   ▾",()=>{},2));
        var button=(Button)row.Children[1];
        var list=new ContextMenu{FontSize=14};
        for(int i=0;i<values.Length;i++){
            int index=i;var menu=new MenuItem{Header=values[i],IsChecked=i==selected};
            menu.Click+=(s,e)=>{set(index);foreach(MenuItem m in list.Items)m.IsChecked=m==menu;
                ((TextBlock)((StackPanel)((Border)button.Content).Child).Children[0]).Text=values[index]+"   ▾";};
            list.Items.Add(menu);
        }
        button.Click+=(s,e)=>{list.PlacementTarget=button;list.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;list.IsOpen=true;};
        row.Margin=new Thickness(0,3,0,3);return row;
    }
    static Grid Toggle(string label,bool value,Action<bool> set){
        var knob=UI.Box(null,Brushes.White,0,9);
        knob.Height=knob.Width=16;
        knob.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=3,ShadowDepth=1,Opacity=.20};
        var track=UI.Box(knob,UI.Line,2,11);track.Width=35;track.Height=20;
        var box=UI.Ends(UI.T(label,13),track);box.Background=Brushes.Transparent;
        box.Margin=new Thickness(0,4,0,4);box.Cursor=Cursors.Hand;box.Focusable=true;
        Action render=()=>{
            knob.HorizontalAlignment=value?HorizontalAlignment.Right:HorizontalAlignment.Left;
            track.Background=value?UI.B(UI.dark?"#CFCFD4":"#333336"):UI.B(UI.dark?"#535358":"#D6D6DB");
            knob.Background=UI.dark&&value?UI.B("#202022"):Brushes.White;
            box.ToolTip=value?"已开启":"已关闭";
        };
        Action change=()=>{value=!value;set(value);render();};
        box.MouseLeftButtonUp+=(o,e)=>{change();e.Handled=true;};
        box.KeyDown+=(o,e)=>{if(e.Key==Key.Space){change();e.Handled=true;}};
        render();return box;
    }
    static Grid DirectoryLine(string label,TextBox path){
        path.FontSize=13;path.Width=272;path.Padding=new Thickness(7,5,7,5);
        path.BorderBrush=UI.Line;path.Foreground=UI.Ink;path.Background=UI.Bg;path.VerticalContentAlignment=VerticalAlignment.Center;
        path.ToolTip="可直接输入完整路径";
        var btn=UI.Btn("","浏览",()=>{
            using(var dialog=new F.FolderBrowserDialog{SelectedPath=path.Text,Description="选择"+label+"保存目录"}){
                if(dialog.ShowDialog()==F.DialogResult.OK)path.Text=dialog.SelectedPath;
            }
        },2,60);
        var row=UI.Ends(UI.T(label),UI.Row(path,btn));row.Margin=new Thickness(0,3,0,3);return row;
    }
    static string ValidPath(string text){
        string path=Environment.ExpandEnvironmentVariables(text.Trim().Trim('"'));
        if(!Path.IsPathRooted(path)||Path.GetPathRoot(path).Length<3)throw new IOException("请填写完整的文件夹路径。");
        path=Path.GetFullPath(path);
        Directory.CreateDirectory(path);return path;
    }
    static void Settings(){
        if(busy||configuring)return;configuring=true;
        var next=cfg.Copy();
        var w=UI.Win("轻截设置",496);w.Owner=home;w.WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var photos=new TextBox{Text=next.PhotoFolder};var videos=new TextBox{Text=next.Folder};
        bool login=LoginEnabled();
        var dim=new Slider{Minimum=10,Maximum=65,Value=next.Dim,TickFrequency=1,IsSnapToTickEnabled=true,Width=190,VerticalAlignment=VerticalAlignment.Center};
        var amount=UI.T("  "+next.Dim+"%",13,UI.Muted);amount.Width=48;
        dim.ValueChanged+=(s,e)=>{next.Dim=(int)dim.Value;amount.Text="  "+next.Dim+"%";};
        var dimLine=UI.Ends(UI.T("选区外压暗程度"),UI.Row(dim,amount));dimLine.Margin=new Thickness(0,5,0,6);
        var options=UI.Col(UI.T("保存与通知",15,UI.Ink,true),
            DirectoryLine("截图",photos),
            Toggle("保存截图时选择文件名和位置",next.AskPicture,x=>next.AskPicture=x),
            DirectoryLine("录屏",videos),
            Toggle("录制结束后另存为，取消时保留原视频",next.AskVideo,x=>next.AskVideo=x),
            Toggle("文件保存后发送 Windows 通知",next.NotifySaved,x=>next.NotifySaved=x),
            UI.Rule(),UI.T("截图与录屏",15,UI.Ink,true),
            dimLine,Toggle("悬停吸附窗口和控件，按住 Shift 暂停",next.SmartSnap,x=>next.SmartSnap=x),
            Toggle("截图后直接复制，跳过标注工具栏",next.Quick,x=>next.Quick=x),
            Toggle("优先使用硬件编码",next.Hardware,x=>next.Hardware=x),
            Toggle("在视频中显示鼠标指针",next.Cursor,x=>next.Cursor=x),
            UI.Rule(),UI.T("快捷键与外观",15,UI.Ink,true),
            Option("快捷键",shortcuts,next.Keys,x=>next.Keys=x),
            Toggle("关闭窗口后保留快捷键，不显示托盘图标",next.Background,x=>next.Background=x),
            Toggle(Integrated?"由 Windows 服务在登录时启用快捷键":"登录 Windows 后启用快捷键",login,x=>login=x),
            UI.T("录制中   Ctrl + Alt + P 暂停 / 继续，Ctrl + Alt + Q 停止",12,UI.Muted),
            Toggle("磨砂玻璃效果",next.Frosted,x=>next.Frosted=x),
            Option("外观",new[]{"跟随系统","浅色","深色"},next.Theme,x=>next.Theme=x));
        var save=UI.Btn("","保存",()=>{
            try{
                if(login&&(!next.Background||next.Keys==4)){Warn("登录时启用快捷键需要同时启用后台快捷键和快捷键方案。");return;}
                next.PhotoFolder=ValidPath(photos.Text);next.Folder=ValidPath(videos.Text);
                next.Save();cfg=next;Login(login);
                UI.Theme(cfg.Theme);Hotkeys();lastFile=null;DrawHome();w.Close();
            }catch(Exception ex){Warn(ex.Message);}
        },1,85);
        var exit=UI.Btn("","完全退出",()=>{
            if(pins>0){Warn("请先关闭贴图。");return;}
            w.Close();Bridge.Stop();home.Dispatcher.BeginInvoke(new Action(Quit));
        },0,92,"退出程序并释放所有快捷键");
        var actions=UI.Ends(UI.Row(exit,UI.T(Integrated?"  1.5.0 · 服务版":"  1.5.0",12,UI.Muted)),UI.Row(UI.Btn("","取消",w.Close),save));
        actions.Margin=new Thickness(14,9,16,14);
        var body=UI.Box(options,Glass.Panel,13,8,true);body.Margin=new Thickness(13,0,13,0);
        var scroll=new ScrollViewer{Content=body,MaxHeight=Math.Max(220,SystemParameters.WorkArea.Height-136),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Glass.Surface(w,UI.Col(UI.Title(w,"设置",w.Close),scroll,actions));
        w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
        #if DIAGNOSTICS
        if(testing)w.Loaded+=(s,e)=>w.Dispatcher.BeginInvoke(new Action(()=>{
            Snapshot(w,Path.Combine(cfg.Folder,"settings.png"));w.Close();
        }));
#endif
        try{w.ShowDialog();}finally{configuring=false;}
    }
 }
}

