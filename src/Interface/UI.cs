using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Controls.Primitives;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace SnipLite {
 static class UI {
    internal static bool dark;
    internal static void Theme(int m) {
        dark = m==2 || (m==0 && (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0);
    }
    internal static SolidColorBrush B(string hex) {return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
    internal static SolidColorBrush Bg {get{return B(dark?"#1D1D1F":"#F6F6F7");}}
    internal static SolidColorBrush Card {get{return B(dark?"#29292C":"#FFFFFF");}}
    internal static SolidColorBrush Ink {get{return B(dark?"#F4F6FB":"#1D1D1F");}}
    internal static SolidColorBrush Muted {get{return B(dark?"#BDBDC2":"#636369");}}
    internal static SolidColorBrush Line {get{return B(dark?"#424245":"#DFDFE2");}}
    internal static SolidColorBrush Soft {get{return B(dark?"#424245":"#E9E9EC");}}
    internal static SolidColorBrush Blue {get{return B(dark?"#FAFAFA":"#161618");}}
    internal static SolidColorBrush Primary {get{return B("#262628");}}
    internal static StackPanel Row(params UIElement[] c){var p=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};foreach(var x in c)p.Children.Add(x);return p;}
    internal static StackPanel Col(params UIElement[] c){var p=new StackPanel();foreach(var x in c)p.Children.Add(x);return p;}
    internal static TextBlock T(string s,double size=14,Brush color=null,bool bold=false) {
        return new TextBlock{Text=s,Foreground=color??Ink,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    internal static TextBlock Icon(string s,double size=16,Brush color=null){
        var t=T(s,size,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;
    }
    internal static Border Box(UIElement c,Brush fill,int pad=0,int r=8, bool line=false){
        return new Border{Background=fill,CornerRadius=new CornerRadius(r),Padding=new Thickness(pad),Child=c,BorderBrush=Line,BorderThickness=new Thickness(line?1:0)};
    }
    internal static Grid Ends(FrameworkElement a, FrameworkElement b) {
        var g=new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        a.HorizontalAlignment=HorizontalAlignment.Left; Grid.SetColumn(b,1);g.Children.Add(a);g.Children.Add(b);return g;
    }
    internal static Button Btn(string glyph,string label,Action click,int style=0,double width=0,string tip=null) {
        var fg=style==1||style==3?Brushes.White:style==2?Blue:Ink;
        var panel=Row();
        if(glyph!="") {var i=Icon(glyph,16,fg); if(label!="")i.Margin=new Thickness(0,0,7,0);panel.Children.Add(i);}
        if(label!="")panel.Children.Add(T(label,14,fg,style!=0));
        var bg=style==1?Primary:style==2?Soft:style==3?B("#C83240"):Brushes.Transparent;
        var box=Box(panel,bg,0,16);panel.HorizontalAlignment=HorizontalAlignment.Center;
        box.Padding=new Thickness(width==0?12:0,0,width==0?12:0,0);
        var btn=new Button{Content=box,Cursor=Cursors.Hand,Height=36,ToolTip=tip,Margin=new Thickness(2,0,2,0),Focusable=false};
        if(width!=0)btn.Width=width;
        var template=new ControlTemplate(typeof(Button));template.VisualTree=new FrameworkElementFactory(typeof(ContentPresenter));btn.Template=template;
        btn.MouseEnter+=(s,e)=>{box.Background=style==1?B("#454549"):style==3?B("#A22130"):style==2?Line:Soft;};
        btn.MouseLeave+=(s,e)=>box.Background=bg;
        btn.Click+=(s,e)=>click();return btn;
    }
    internal static Border Rule(){return new Border{Height=1,Background=Line,Margin=new Thickness(0,9,0,9)};}
    internal static Window Win(string title,double width,bool floatBar=false){
        var w=new Window{Title=title,WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,Width=width,SizeToContent=width==0?SizeToContent.WidthAndHeight:SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=floatBar,ShowInTaskbar=!floatBar,FontFamily=new FontFamily("Microsoft YaHei UI"),UseLayoutRounding=true};
        if(width==0)w.Width=double.NaN;
        return w;
    }
    internal static void Drag(Window w,UIElement p){
        p.MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)w.DragMove();};
    }
    internal static void Set(Window w,UIElement content,bool bar=false){
        if(bar&&content is FrameworkElement)((FrameworkElement)content).LayoutTransform=new ScaleTransform(.92,.92);
        var b=Box(content,bar?Card:Bg,bar?5:0,9,true);
        b.Margin=new Thickness(10);b.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=14,ShadowDepth=3,Opacity=.22};
        if(!w.AllowsTransparency){b.Margin=new Thickness(0);b.Effect=null;b.CornerRadius=new CornerRadius(0);}
        w.Content=b;
    }
    internal static Grid Title(Window w,string text,Action close,bool main=false){
        var x=Btn("\uE8BB","",close,0,42,"关闭");x.Height=34;
        var a=Row();
        if(main)a.Children.Add(Btn("\uE921","",()=>w.WindowState=WindowState.Minimized,0,42,"最小化"));
        a.Children.Add(x);
        var icon=Icon("\uE713",16,Ink);icon.Margin=new Thickness(20,0,9,0);
        var g=Ends(Row(icon,T(text,13,Ink,true)),a);
        g.Height=47;g.Background=Brushes.Transparent;Drag(w,g);return g;
    }
    [DllImport("user32.dll")]internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")]internal static extern bool GetWindowRect(IntPtr h,out R bounds);
    [StructLayout(LayoutKind.Sequential)]internal struct R{public int L,T,Ri,B;}
    [DllImport("user32.dll")]internal static extern bool SetWindowDisplayAffinity(IntPtr hwnd,uint val);
    internal static void Place(Window w,System.Drawing.Rectangle screen,System.Drawing.Rectangle region,bool above) {
        var h=new WindowInteropHelper(w).Handle;R r;GetWindowRect(h,out r);int width=r.Ri-r.L,height=r.B-r.T;
        int x=region.Left+(region.Width-width)/2,y=above?region.Top-height:region.Bottom;
        if(y<screen.Top)y=region.Bottom;
        if(y+height>screen.Bottom)y=region.Top-height;
        if(y<screen.Top)y=above?screen.Top+10:screen.Bottom-height-10;
        SetWindowPos(h,new IntPtr(-1),Math.Max(screen.Left,Math.Min(x,screen.Right-width)),Math.Max(screen.Top,y),0,0,0x11);
    }
 }
}

