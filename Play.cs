using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

internal sealed class View:FrameworkElement {
    public Action<D> Draw;
    protected override void OnRender(D d){if(Draw!=null)Draw(d);}
}
internal class Pane:Window{
    public View view=new View();
    public Point pointer=new Point(-100,-100);
    protected bool trackHover=true;
    HwndSource native;
    IntPtr handle;
    double dpiX=1,dpiY=1;
#if QA
    internal int positionCalls,refreshCalls;
#endif
    int lastPx=int.MinValue,lastPy=int.MinValue;
    void ResetPosition(){lastPx=lastPy=int.MinValue;}
    public Pane(double w,double h,bool hover=true){
        trackHover=hover;
        SourceInitialized+=(s,e)=>{
            handle=new WindowInteropHelper(this).Handle;
            native=HwndSource.FromHwnd(handle);
            var matrix=native.CompositionTarget.TransformToDevice;
            dpiX=matrix.M11;dpiY=matrix.M22;ResetPosition();
        };
        DpiChanged+=(s,e)=>{dpiX=e.NewDpi.DpiScaleX;dpiY=e.NewDpi.DpiScaleY;ResetPosition();};
        IsVisibleChanged+=(s,e)=>ResetPosition();
        SizeChanged+=(s,e)=>ResetPosition();
        Closed+=(s,e)=>{native=null;handle=IntPtr.Zero;};
        Title="蛋蛋鼠桌宠";WindowStyle=WindowStyle.None;AllowsTransparency=true;
        Background=Brushes.Transparent;ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false;Topmost=true;ShowActivated=false;WindowStartupLocation=WindowStartupLocation.Manual;
        Width=w;Height=h;Content=view;UseLayoutRounding=false;SnapsToDevicePixels=false;
        RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.Linear);
        MouseMove+=(s,e)=>{if(trackHover)pointer=e.GetPosition(view);};
        MouseLeave+=(s,e)=>{if(!trackHover)return;pointer=new Point(-100,-100);view.InvalidateVisual();};
    }
    public bool In(double x,double y,double w,double h)=>new Rect(x,y,w,h).Contains(pointer);
    public void Place(double x,double y,Rect work){
        MoveWindow(Limit(x,work.Left,work.Right-Width),Limit(y,work.Top,work.Bottom-Height));
    }
    [DllImport("user32.dll",EntryPoint="SetWindowPos")]
    static extern bool Position(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    protected void MoveWindow(double x,double y){
        if(IsVisible&&native!=null&&handle!=IntPtr.Zero){
            int px=(int)Round(x*dpiX),py=(int)Round(y*dpiY);
            if(px==lastPx&&py==lastPy)return;
            lastPx=px;lastPy=py;
#if QA
            positionCalls++;
#endif
            if(Position(handle,IntPtr.Zero,px,py,0,0,0x0615))return;
        }
        ResetPosition();Left=Round(x);Top=Round(y);
    }
    public void Refresh(){
#if QA
        refreshCalls++;
#endif
        view.InvalidateVisual();
    }
}

internal sealed class Drop {
    public double X,Y,V,Spin;
    public bool Gold;
    public Drop(double x,double y,double v,bool gold){X=x;Y=y;V=v;Gold=gold;Spin=x;}
}

internal abstract class MiniGame:Pane {
    public int payout,score,streak,best;
    public bool paused,done;
    public Action<int> Reward;
    readonly System.Diagnostics.Stopwatch frameClock=new System.Diagnostics.Stopwatch();
    TimeSpan lastFrame=TimeSpan.MinValue;
    internal bool Listening {get;private set;}
    protected MiniGame(int w,int h):base(w,h){
        ShowActivated=true;UseLayoutRounding=false;SnapsToDevicePixels=false;
        RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.Linear);
        // Hidden previews are advanced explicitly by Proof. Never root them through a static event.
        IsVisibleChanged+=(s,e)=>Listen(IsVisible);
        Closed+=(s,e)=>Listen(false);
    }
    void Listen(bool enabled){
        if(Listening==enabled)return;
        Listening=enabled;
        if(enabled){
            lastFrame=TimeSpan.MinValue;frameClock.Restart();
            CompositionTarget.Rendering+=OnFrame;
        }else{
            CompositionTarget.Rendering-=OnFrame;frameClock.Reset();
        }
    }
    void OnFrame(object sender,EventArgs args){
        var stamp=((RenderingEventArgs)args).RenderingTime;
        if(stamp==lastFrame)return;
        lastFrame=stamp;
        double elapsed=frameClock.Elapsed.TotalSeconds;
        if(elapsed<.0004)return;
        frameClock.Restart();
        if(IsVisible&&!paused&&!done)Tick(Limit(elapsed,0,.05));
    }
    protected static TResource Frozen<TResource>(TResource resource) where TResource:Freezable{
        resource.Freeze();return resource;
    }
    public abstract void Tick(double dt);
}
internal sealed class Rain:MiniGame{
    public const int W=482,H=366,Rim=284;
    public List<Drop> drops=new List<Drop>();
    public double time,clock,spawn,hx,target,cheer,tilt;
    public int bonus;
    bool fresh;
    bool left,right;
    Random rng=new Random();
    public Rain(int high):base(W,H){
        Title="瓜子雨";best=high;ShowActivated=true;
        Mini("idle",Closet.Current);Mini("yay",Closet.Current);
        view.Draw=Paint;Reset();
        Deactivated+=(s,e)=>{left=right=false;if(!done)paused=true;Refresh();};
        KeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){Close();return;}
            if(e.Key==Key.Space&&!e.IsRepeat){if(done)Reset();else paused=!paused;Refresh();}
            if(e.Key==Key.Left||e.Key==Key.A)left=true;
            if(e.Key==Key.Right||e.Key==Key.D)right=true;
        };
        KeyUp+=(s,e)=>{
            if(e.Key==Key.Left||e.Key==Key.A)left=false;
            if(e.Key==Key.Right||e.Key==Key.D)right=false;
        };
        MouseMove+=(s,e)=>{
            if(!paused&&!done&&pointer.Y>62)target=Limit(pointer.X,60,W-60);
            Cursor=In(416,21,46,44)||In(381,21,35,44)||done||paused?Cursors.Hand:pointer.Y<62?Cursors.SizeAll:Cursors.Arrow;
        };
        MouseLeftButtonDown+=(s,e)=>{
            pointer=e.GetPosition(view);
            if(In(421,18,44,48)){Close();return;}
            if(In(377,18,40,46)&&!done){paused=!paused;Refresh();return;}
            if(pointer.Y<65){DragMove();return;}
            if(done){if(In(158,211,166,49))Reset();else if(In(170,260,140,37))Close();}
            else if(paused)paused=false;
            else target=Limit(pointer.X,60,W-60);
            Refresh();
        };
    }
    public void Reset(){
        time=-2.4;spawn=0;hx=target=W/2;tilt=0;cheer=0;score=streak=bonus=0;
        drops.Clear();done=paused=left=right=fresh=false;Refresh();
    }
    public override void Tick(double delta){
        if(paused||done)return;
        clock+=delta;time+=delta;
        if(time>=30){
            done=true;fresh=score>best;best=Max(best,score);
            if(Reward!=null)Reward(score);Refresh();return;
        }
        if(left||right)target=Limit(hx+((right?1:0)-(left?1:0))*440*delta,60,W-60);
        double dx=target-hx;
        tilt+=(Limit(dx/8,-1,1)*7-tilt)*Min(1,delta*12);
        hx+=Limit(dx,-770*delta,770*delta);
        cheer=Max(0,cheer-delta);
        if(time>=spawn&&time<29.08){
            double x=64+rng.NextDouble()*(W-128);
            if(drops.Count>0)x=Limit(x,drops[drops.Count-1].X-220,drops[drops.Count-1].X+220);
            drops.Add(new Drop(x,47,132+time*3.5+rng.Next(18),rng.Next(5)==0));
            spawn=time+.81-.0105*time;
        }
        for(int i=drops.Count-1;i>=0;i--){
            var a=drops[i];double old=a.Y;a.V+=delta*96;a.Y+=a.V*delta;a.Spin+=delta*147;
            if(old<Rim-7&&a.Y>=Rim-7&&Abs(a.X-hx)<45){
                streak++;bonus=(a.Gold?3:1)+(streak%5==0?2:0);score+=bonus;cheer=.43;
                drops.RemoveAt(i);
            }else if(a.Y>340){streak=0;drops.RemoveAt(i);}
        }
        Refresh();
    }
    static void Cloud(D d,double x,double y,double s){
        At(d,x,y,s);
        Shape(d,"#CBFFFFFF","M0,0 C-2,-17 11,-22 20,-18 C26,-46 63,-45 70,-21 C91,-27 104,-8 93,0Z");d.Pop();
    }
    static void Daisy(D d,double x,double y,double s){
        At(d,x,y,s);for(int j=0;j<6;j++){Oval(d,"#FFFDF1",7*Cos(j*PI/3),7*Sin(j*PI/3),4.5,4.5);}
        Oval(d,Gold,0,0,4.5,4.5);d.Pop();
    }
    static readonly LinearGradientBrush sky=Frozen(new LinearGradientBrush(Color.FromRgb(156,223,216),Color.FromRgb(255,250,211),90));
    static readonly RectangleGeometry clip=Frozen(new RectangleGeometry(new Rect(12,11,W-24,H-26),21,21));
    public void Paint(D d){
        Card(d,W,H);
        d.PushClip(clip);
        d.DrawRectangle(sky,null,new Rect(10,9,W-20,H-20));
        Oval(d,"#4FFFEFA8",366,115,50,50);Oval(d,"#FFF6BD",366,115,37,37);
        Cloud(d,26+9*Sin(clock*.32),126,1);Cloud(d,333+12*Cos(clock*.4),153,1.2);Cloud(d,151+12*Cos(clock*.28),96,.62);
        Shape(d,"#A3D9AC","M0,239 Q61,155 178,237 Q212,181 284,232 Q395,128 499,219 V365 H0Z");
        Shape(d,"#70C79F","M0,215 Q88,201 249,295 Q352,210 500,225 V360 H0Z");
        Shape(d,"#DDEDA2","M0,275 Q241,251 490,275 V370 H0Z");
        Shape(d,"#B9DD88","M0,300 Q126,295 206,353 Q298,293 490,291 V369 H0Z");
        for(int i=0;i<14;i++){
            double x=(i*107+17)%458+12,y=287+(i*27%52);
            Line(d,"#90BF73",x,y,x-3,y-5);Line(d,"#90BF73",x,y,x+3,y-6);
        }
        Daisy(d,33,285,.85);Daisy(d,429,304,.78);Daisy(d,384,339,.55);Daisy(d,100,330,.66);
        Oval(d,"#332F542C",hx,316,46,6);
        double lift=cheer>0?Sin(PI*cheer/.43)*6:0;
        Ham(d,cheer>0?"yay":"idle",hx,313-lift,103,tilt,Sin(clock*5)*.012,tilt/8);
        foreach(var a in drops){
            if(a.Gold)Oval(d,"#69FFF8C8",a.X,a.Y,21,21);
            Seed(d,a.X,a.Y,15,a.Spin,a.Gold);
        }
        // The basket opening is the collision line.
        At(d,hx,Rim);
        Shape(d,"#ECAB54","M-39,0 L-31,22 Q-30,26 -22,26 H22 Q30,26 31,22 L39,0Z",Ink,2.2);
        for(int i=-2;i<=2;i++)Line(d,"#BE7B3D",i*13,3,i*10,24,2);
        Line(d,"#BE7B3D",-32,14,32,14,1.5);Box(d,"#FFD889",-43,-4,86,9,4,Ink,2);
        Heart(d,0,12,9,"#FF8876");
        if(cheer<=0){
            foreach(int side in new[]{-1,1}){
                At(d,side*24,-4,1,side*12);
                Shape(d,"#FFFEFC","M-8,0 Q-8,-8 0,-8 Q8,-7 8,0 C9,6 3,6 1,5 C-3,7 -8,5 -8,0Z",Ink,1.5);
                Line(d,"#EFA6A3",-2,2,-2,4,1.2);Line(d,"#EFA6A3",2,2,2,4,1.2);d.Pop();
            }
        }
        d.Pop();
        if(cheer>0){
            double y=153+cheer*65;
            Box(d,Ink,hx-22,y-14,44,28,14);
            T(d,"+"+bonus,hx,y,17,Gold);
            Star(d,hx-31,y-1,7);Star(d,hx+30,y+3,6);
        }
        Box(d,Paper,25,24,137,36,18);Seed(d,44,42,12,24);
        T(d,score.ToString(),61,42,19,Ink,true,-1);
        T(d,"最佳 "+best,150,42,11,Sub,true,1);
        Box(d,"#CCFFFFFF",176,26,135,32,16);
        Box(d,"#D4E5D8",188,39,71,6,3);
        Box(d,time>24?Pink:Green,188,39,71*(1-Limit(time,0,30)/30),6,3);
        T(d,Max(0,(int)Ceiling(30-Max(0,time)))+"s",284,42,13);
        if(!done){
            Oval(d,Paper,397,42,14,14);
            if(paused)ShapeAt(d,397,42,"M-4,-6 L6,0 L-4,6Z",Ink);
            else {Line(d,Ink,394,37,394,47,3);Line(d,Ink,400,37,400,47,3);}
        }
        CloseIcon(d,439,42,In(421,18,44,48));
        if(done||paused||time<0){
            if(paused||done)d.DrawRectangle(B("#38362418"),null,new Rect(0,0,W,H));
            if(done){
                Box(d,Paper,104,80,274,211,23,Ink,2);
                Star(d,157,121,13);Star(d,327,121,13);
                T(d,fresh?"新纪录！":"收好啦！",241,120,23);
                Seed(d,205,160,15,19,true);T(d,score+" 分",257,159,28,Green);
                T(d,"最佳 "+best+" 分  ·  瓜子币 +"+payout,241,192,13,Sub);
                Box(d,Green,159,214,164,41,20);T(d,"再玩一次",241,234,15,Paper);
                T(d,"回到桌面",241,273,13,Sub);
            }else if(paused){
                Box(d,Paper,110,131,262,91,20);
                T(d,"歇一会儿",241,160,20);T(d,"点击继续  ·  Esc 退出",241,194,13,Sub);
            }else{
                Box(d,Paper,81,89,320,103,19);
                T(d,"瓜子雨   "+(int)Ceiling(-time/.8),241,117,21);
                T(d,"左右移动鼠标，用小篮子接瓜子",241,148,14);
                T(d,"金瓜子 3 分  ·  连中 5 颗额外加 2 分",241,174,12,Green);
            }
        }else{
            if(streak>=3)T(d,"连中 "+streak,350,42,13,Green);
            T(d,"鼠标或 ← → 移动     空格暂停",241,336,11.5,"#37583B");
        }
        d.Pop();
    }
}
