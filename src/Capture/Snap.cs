using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SnipLite {
    sealed partial class Selection {
        readonly Timer snapTimer=new Timer { Interval=100 };
        Point snapPoint;
        bool previewing;
        bool SmartEnabled {get{return !video&&!pick&&App.cfg.SmartSnap&&(ModifierKeys&Keys.Shift)==0;}}

        [DllImport("user32.dll")]static extern IntPtr ChildWindowFromPointEx(IntPtr parent,Point pt,uint flags);
        [DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr window,ref Point p);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr window,StringBuilder name,int count);
        [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);

        void InvalidatePreview(Rectangle r){
            if(pick)Dirty(r);
            else{
                // In automatic mode only the outline changes, never the interior.
                Dirty(new Rectangle(r.Left,r.Top,r.Width,1));
                Dirty(new Rectangle(r.Left,r.Bottom-1,r.Width,1));
                Dirty(new Rectangle(r.Left,r.Top,1,r.Height));
                Dirty(new Rectangle(r.Right-1,r.Top,1,r.Height));
            }
            Dirty(LabelBounds(r));
        }
        void ClearSnap(){
            snapTimer.Stop();
            if(!previewing)return;
            previewing=false;
            var old=area;area=Rectangle.Empty;InvalidatePreview(old);
        }
        void ScheduleSnap(Point p){
            snapTimer.Stop();
            if(Bar.Contains(p)||(!pick&&!SmartEnabled)){ClearSnap();return;}
            if(pick){PreviewSnap(p);return;}
            if(previewing&&!area.Contains(p))ClearSnap();
            snapPoint=p;snapTimer.Start();
        }
        void PreviewSnap(Point p){
            if(editing||dragging||working||!ClientRectangle.Contains(p)||Bar.Contains(p)||(!pick&&!SmartEnabled))return;
            var next=HitWindow(p,!pick);
            if(previewing&&area==next)return;
            ClearSnap();
            if(next.IsEmpty)return;
            area=next;previewing=true;InvalidatePreview(area);
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(!editing&&!dragging&&!pick&&e.KeyCode==Keys.ShiftKey)ClearSnap();
            base.OnKeyDown(e);
        }
        protected override void OnKeyUp(KeyEventArgs e){
            if(!editing&&!dragging&&!pick&&e.KeyCode==Keys.ShiftKey)ScheduleSnap(PointToClient(MousePosition));
            base.OnKeyUp(e);
        }
        // Start below our frozen overlay. ChildWindowFromPointEx uses native
        // client coordinates, including on monitors with negative origins.
        Rectangle HitWindow(Point p,bool controls){
            var pt=PointToScreen(p);
            for(IntPtr h=GetWindow(Handle,2);h!=IntPtr.Zero;h=GetWindow(h,2)){
                if(!IsWindowVisible(h)||IsIconic(h))continue;
                int cloaked;
                if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)continue;
                UI.R r;
                if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!UI.GetWindowRect(h,out r))continue;
                var rect=Rectangle.FromLTRB(r.L,r.T,r.Ri,r.B);
                if(!rect.Contains(pt))continue;
                var name=new StringBuilder(96);GetClassName(h,name,name.Capacity);
                if(name.ToString()=="Progman"||name.ToString()=="WorkerW")break;
                if(controls)rect=ControlBounds(h,pt,rect);
                rect.Offset(-Left,-Top);return Rectangle.Intersect(ClientRectangle,rect);
            }
            return controls?Rectangle.Empty:ClientRectangle;
        }
        internal Rectangle ControlBounds(IntPtr parent,Point pt,Rectangle bounds){
            for(int depth=0;depth<16;depth++){
                var client=pt;
                if(!ScreenToClient(parent,ref client))break;
                var child=ChildWindowFromPointEx(parent,client,5);
                UI.R r;
                if(child==IntPtr.Zero||child==parent||!UI.GetWindowRect(child,out r))break;
                var inside=Rectangle.Intersect(bounds,Rectangle.FromLTRB(r.L,r.T,r.Ri,r.B));
                if(!inside.Contains(pt)||inside.Width<S(12)||inside.Height<S(8))break;
                bounds=inside;parent=child;
            }
            return bounds;
        }
    }
}
