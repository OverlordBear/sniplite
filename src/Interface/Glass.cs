using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace SnipLite {
 static class Glass {
    static bool Night{get{return UI.dark;}}
    static Color C(string s){return (Color)ColorConverter.ConvertFromString(s);}
    static Brush Blend(string a,string b,double angle=90){
        return new LinearGradientBrush(C(a),C(b),angle);
    }
    internal const int HomeWidth=420;
    internal static Brush Panel{get{return UI.B(Night?"#52202124":"#72FFFFFF");}}
    static Border Lens(UIElement item,int radius,bool active=false){
        Brush fill=active?(Night?Blend("#DC52545A","#C43C3D42"):Blend("#FEFFFFFF","#D9FFFFFF")):
            (Night?Blend("#5507080B","#350D0E11"):Blend("#1A454952","#10454952"));
        var b=UI.Box(item,fill,0,radius,true);
        b.BorderBrush=active?Blend(Night?"#50FFFFFF":"#F8FFFFFF",Night?"#18FFFFFF":"#80FFFFFF"):
            UI.B(Night?"#14FFFFFF":"#10000000");
        return b;
    }
    internal static void Surface(Window w,UIElement panel){
        var shell=UI.Box(panel,UI.Bg,0,0,true);
        shell.BorderBrush=Blend(Night?"#75FFFFFF":"#F6FFFFFF",Night?"#20FFFFFF":"#70666A72",60);
        Action material=()=>{
            if(w.Content!=shell)return;
            bool blur=Frost.Apply(w);
            shell.Background=blur?(Night?Blend("#CA25272B","#DC151619",64):Blend("#DBFAFBFC","#C8E8EBEF",67)):
                (Night?Blend("#292A2D","#18191B"):Blend("#FAFBFC","#ECEFF2"));
        };
        w.Content=shell;
        if(w.IsLoaded)material();
        else shell.Loaded+=(s,e)=>material();
    }
    static FrameworkElement Symbol(string geometry,Brush ink,double size) {
        var canvas=new Canvas{Width=24,Height=24};
        var p=new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Stroke=ink,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeThickness=1.8};
        canvas.Children.Add(p);
        return new Viewbox{Child=canvas,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
    }
    static readonly string[] paths={
        "M3 9 V5 Q3 3 5 3 H9 M15 3 H19 Q21 3 21 5 V9 M21 15 V19 Q21 21 19 21 H15 M9 21 H5 Q3 21 3 19 V15 M8 12 H16 M12 8 V16",
        "M4 4 H20 Q22 4 22 6 V16 Q22 18 20 18 H4 Q2 18 2 16 V6 Q2 4 4 4 Z M12 18 V21 M8 21 H16",
        "M5 4 H19 Q22 4 22 7 V17 Q22 20 19 20 H5 Q2 20 2 17 V7 Q2 4 5 4 Z M2 9 H22 M6 6.5 H6.5 M9 6.5 H9.5",
        "M2 8 Q2 6.5 4 6.5 H7 L9 3.5 H15 L17 6.5 H20 Q22 6.5 22 8.5 V18 Q22 20 20 20 H4 Q2 20 2 18 Z M16 13 A4 4 0 1 1 8 13 A4 4 0 1 1 16 13",
        "M4 5 H13 Q16 5 16 8 V16 Q16 19 13 19 H4 Q2 19 2 16 V8 Q2 5 4 5 Z M16 10 L22 6 V18 L16 14",
        "M2 7 Q2 5 4 5 H9 L11.5 8 H20 Q22 8 22 10 V18 Q22 20 20 20 H4 Q2 20 2 18 Z M2 10 H21"
    };
    static Button Click(Border b,Action act,string tip){
        var template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};
        var btn=new Button{Content=b,Template=template,ToolTip=tip,Cursor=Cursors.Hand,Focusable=false};
        var fill=b.Background;
        btn.MouseEnter+=(s,e)=>{b.Background=Night?UI.B("#664E4E50"):UI.B("#C7FFFFFF");};
        btn.MouseLeave+=(s,e)=>b.Background=fill;
        btn.Click+=(s,e)=>act();return btn;
    }
    internal static Button Mode(int i,string name,bool selected,Action click){
        bool tab=i>=3;
        Brush color=selected?UI.Blue:UI.Ink;
        var icon=Symbol(paths[i],color,tab?17:21);
        var label=UI.T(name,tab?14:13,color,selected);
        label.HorizontalAlignment=HorizontalAlignment.Center;
        label.Margin=tab?new Thickness(8,0,0,0):new Thickness(0,5,0,0);
        var inner=tab?UI.Row(icon,label):UI.Col(icon,label);
        inner.VerticalAlignment=VerticalAlignment.Center;inner.HorizontalAlignment=HorizontalAlignment.Center;
        var cell=selected?Lens(inner,tab?7:8,true):UI.Box(inner,Brushes.Transparent,0,8);
        cell.Width=tab?96:123;cell.Height=tab?32:64;
        return Click(cell,click,name);
    }
    internal static Border Group(params UIElement[] children){
        var b=Lens(UI.Row(children),10);b.Padding=new Thickness(3);
        b.HorizontalAlignment=HorizontalAlignment.Center;return b;
    }
    internal static Button ActionButton(string name,Action click){
        var text=UI.T(name,14,Night?UI.B("#161618"):Brushes.White,true);
        text.HorizontalAlignment=HorizontalAlignment.Center;
        var b=UI.Box(text,Night?UI.B("#EFEFF0"):UI.B("#202022"),0,8,true);
        b.BorderBrush=Brushes.Transparent;b.Width=144;b.Height=38;
        var btn=Click(b,click,name);
        btn.MouseEnter+=(s,e)=>b.Background=Night?UI.B("#D3D3D5"):UI.B("#3C3C40");
        return btn;
    }
    internal static FrameworkElement Key(string name){
        var keys=UI.Row();
        foreach(var token in name.Split('+')){
            if(keys.Children.Count>0)keys.Children.Add(UI.T("  +  ",12,UI.Muted));
            var key=UI.T(token.Trim(),12,UI.Ink,true);key.HorizontalAlignment=HorizontalAlignment.Center;
            var cap=UI.Box(key,Panel,0,4,true);cap.Padding=new Thickness(6,3,6,3);cap.MinWidth=25;
            cap.BorderBrush=UI.B(Night?"#3BFFFFFF":"#27000000");
            keys.Children.Add(cap);
        }
        return keys;
    }
    internal static Grid Top(Window w,Action folder,Action settings,Action close){
        var dot=UI.Box(Symbol(paths[0],Night?UI.B("#202124"):Brushes.White,18),UI.Ink,0,6);
        dot.Width=26;dot.Height=26;
        var title=UI.T("轻截",15,UI.Ink,true);title.Margin=new Thickness(9,0,7,0);
        var folderBox=UI.Box(Symbol(paths[5],UI.Ink,19),Brushes.Transparent,0,18);folderBox.Width=36;folderBox.Height=36;
        var buttons=UI.Row(Click(folderBox,folder,"打开保存目录"),UI.Btn("\uE713","",settings,0,36,"设置"),
            new Border{Height=16,Width=1,Background=Night?UI.B("#45FFFFFF"):UI.B("#30344C74"),Margin=new Thickness(8,0,8,0)},
            UI.Btn("\uE921","",()=>w.WindowState=WindowState.Minimized,0,32,"最小化"),UI.Btn("\uE8BB","",close,0,32,"关闭"));
        var g=UI.Ends(UI.Row(dot,title,UI.T("SnipLite",12,UI.Muted)),buttons);
        g.Margin=new Thickness(20,8,10,0);g.Background=Brushes.Transparent;UI.Drag(w,g);return g;
    }
 }
}
