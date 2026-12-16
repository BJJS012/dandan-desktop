using System;
using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Linq;
using static A;
using static System.Math;
using D=System.Windows.Media.DrawingContext;
using F=System.Windows.Forms;

internal static class Desktop {
    [StructLayout(LayoutKind.Sequential)] struct Frame{public int L,T,R,B;}
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Frame frame);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int bytes);
    [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int max);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint cmd);
    [DllImport("user32.dll")]static extern IntPtr GetTopWindow(IntPtr h);
    static readonly int self=Process.GetCurrentProcess().Id;
    static bool External(IntPtr h){
        if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||h==GetShellWindow())return false;
        if(GetWindowThreadProcessId(h,out uint pid)==0||pid==self)return false;
        var name=new System.Text.StringBuilder(96);GetClassName(h,name,96);
        string s=name.ToString();
        if(s=="WorkerW"||s=="Progman"||s.StartsWith("Shell_")||s=="Windows.UI.Core.CoreWindow")return false;
        return DwmGetWindowAttribute(h,14,out int flags,4)!=0||flags==0;
    }
    public static bool Full(){
        if(SHQueryUserNotificationState(out int state)==0&&(state==3||state==4))return true;
        var h=GetForegroundWindow();
        if(!External(h)||!GetWindowRect(h,out Frame r))return false;
        var m=F.Screen.FromHandle(h).Bounds;
        return r.L<=m.Left+1&&r.R>=m.Right-1&&r.T<=m.Top+1&&r.B>=m.Bottom-1;
    }
    public static bool Bounds(IntPtr h,double dpi,out Rect rect){
        rect=Rect.Empty;
        if(!External(h)||IsZoomed(h)||!GetWindowRect(h,out Frame r)||r.R-r.L<270||r.B-r.T<160)return false;
        rect=new Rect((r.L+7)/dpi,r.T/dpi,(r.R-r.L-14)/dpi,(r.B-r.T-7)/dpi);
        return true;
    }
    public static IntPtr Window(double dpi,Rect work,double size,out Rect r){
        r=Rect.Empty;
        int count=0;
        for(var h=GetTopWindow(IntPtr.Zero);h!=IntPtr.Zero&&count++<100;h=GetWindow(h,2)){
            if(!Bounds(h,dpi,out var f))continue;
            if(f.Top<work.Top+size||Rect.Intersect(work,f).Width<size*.86||f.Bottom<work.Top+size||f.Top>work.Bottom-size*.4)continue;
            if(f.Left<work.Left+size*.38&&f.Right>work.Right-size*.38)continue;
            r=f;return h;
        }
        return IntPtr.Zero;
    }
}

internal partial class Pet {
    public int love,esport; // 0 auto, 1 off, 2 quiet until recalled
    public bool sneakEnabled=true;
    public Nest nest;
    public const int Cap=9999;
    public static readonly int[] Need={25,95,280,780,1800};
    public static readonly int[] Goals={25,95,280,780,1800,3200,5200,7600,Cap};
    public static readonly string[] Titles={"初次见面","熟悉啦","好朋友","形影不离","最佳拍档","心有灵犀","甜蜜搭档","心意相通","灵魂挚友","一生挚友"};
    int inherited;
    public int Rank=>Max(inherited,Goals.Count(n=>love>=n));
    public bool Knows(int i)=>i>=0&&i<Level;
    public static readonly string[] Tricks={"害羞脸","蹦蹦舞","星星眼","击个掌","撒花花"};
    public int Level=>Min(Need.Length,Rank);
    double bondAt=-100,danceUntil;
    int trick=-1;
    double sneakAt=34,sneakStart;
    bool wasClose,sneaking;
    int side;
    IntPtr ledge;
    Rect frame;
    double climbTime,climbFrom,climbY,climbHeight,ledgeUntil;
    public bool climbing=>ledge!=IntPtr.Zero;
    bool perched;
    double lastCheck=-10,allowPlay,offSince;
    bool quiet;
    public bool InMatch=>quiet;
    public string GameSetting=>new[]{"自动","关闭","开启"}[esport];
    public void Store(){Save();}
    public void Dress(int index){
        if(!HasDress(index))return;
        Closet.Current=index;Layout();Stride.WarmRun(index,Size);Save();Refresh();
    }
    public void Trick(int n){
        if(!Knows(n))return;
        React(n==1||n>=3?"yay":"idle",new[]{"有点害羞…","跟我跳！","闪闪发光！","来，击个掌！","最喜欢你啦！"}[n],3.7);
        trick=n;danceUntil=clock+3.7;fxStart=clock;hearts=n==0;
    }
    public void Home(int tab){
        if(quiet||game!=null)return;
        panel.Hide();
        if(tab==0){if(nest!=null)nest.Close();ToggleYard();return;}
        tab=tab==1?3:tab==2?4:tab==4?1:tab==5?2:0;
        if(nest!=null){nest.Act(tab);nest.Activate();return;}
        if(InYard||climbing||toy||baiting||sneaking||trip){CancelTrip();Wake();Fall();MoveToPet();Refresh();}
        nest=new Nest(this);nest.Act(tab);
        double left=x+Radius+nest.Width+6<work.Right?x+Radius+4:x-Radius-nest.Width-4;
        nest.Place(left,y-nest.Height+6,work);
        nest.Closed+=(s,e)=>{
            nest=null;if(ending)return;
            Save();Layout();MoveToPet();Refresh();
        };
        nest.Show();nest.Activate();Pulse();
    }
    int houseX=int.MinValue,houseY;
    void LoadExtra(string[] a){
        love=0;Closet.Current=0;esport=0;sneakEnabled=true;houseX=int.MinValue;houseY=0;
        int n;
        if(a.Length>=6&&int.TryParse(a[5],out n))love=(int)Limit(n,0,Cap);
        inherited=a.Length<14?new[]{5,15,30,60,100}.Count(v=>love>=v):0;
        if(a.Length>=14&&int.TryParse(a[13],out n))inherited=(int)Limit(n,0,Need.Length);
        // Grandfather previously earned talents once. New saves carry the balance marker.
        if(a.Length>=14&&!Balanced(a)){
            int prior=new[]{10,40,120,360,900}.Count(v=>love>=v);
            if(prior>Goals.Count(v=>love>=v))inherited=Max(inherited,prior);
        }
        RestoreRewards(a);ReadCare(a);ReadErrand(a);
        if(a.Length>=7&&int.TryParse(a[6],out n))Closet.Current=HasDress(n)?n:0;
        if(a.Length>=8)esport=a[7]=="1"?1:0;
        if(a.Length>=9)sneakEnabled=a[8]!="0";
        wish=1;memories=0;
        if(a.Length>=13&&int.TryParse(a[11],out n)&&n>=0&&n<Wish.Length){wish=n;if(int.TryParse(a[12],out n))memories=(int)Limit(n,0,99999);}
        if(a.Length>=11&&int.TryParse(a[9],out n)&&int.TryParse(a[10],out int ny)){houseX=n;houseY=ny;}
    }
    void SetPass(bool yes){
        foreach(Pane w in new Pane[]{this,nut}){
            var hwnd=new WindowInteropHelper(w).EnsureHandle();
            int style=GetWindowLong(hwnd,-20);
            SetWindowLong(hwnd,-20,yes?style|32:style&~32);
        }
    }
    public void CycleGame(){
        esport=esport==0?1:0;Save();
        if(esport==1)ChangeQuiet(false);
        else lastCheck=-10;
    }
    int savedSport;
    public void QuietNow(){if(quiet)return;savedSport=esport;esport=2;ChangeQuiet(true);}
    void ChangeQuiet(bool value){
        if(quiet==value)return;
        offSince=0;
        quiet=value;
        if(tray!=null)tray.Text=value?"蛋蛋鼠桌宠 · 避让中，点击叫回":"蛋蛋鼠桌宠 · 点击打开菜单";
        if(quiet){
            panel.Hide();
            if(nest!=null)nest.Hide();
            autoRestore=furnished;if(autoRestore)Pack();
            if(game!=null){game.paused=true;game.Hide();}
            if(game==null){
                if(climbing||trip||air||toy||baiting||sneaking){CancelTrip();air=false;angle=0;if(!pinned)y=Ground;if(pose=="shock")pose="idle";}
                follow=false;showUntil=0;
                SetPass(true);Opacity=.62;
                MoveWindow(work.Right-Width/2-49,work.Bottom-Height+5);
            }
        }else{
            if(esport==2)esport=savedSport;
            if(nest!=null||game!=null){
                Pane pane=nest!=null?(Pane)nest:game;
                pane.ShowActivated=false;pane.Show();pane.ShowActivated=true;
            }
            if(game==null){
                Opacity=1;SetPass(through);MoveToPet();nextTrip=clock+6;
                if(autoRestore){autoRestore=false;ToggleYard();showUntil=0;}
            }
        }
        Refresh();Pulse();
    }
    bool MatchTick(double dt){
        double now=watch.Elapsed.TotalSeconds;
        if(!down&&!baiting&&!(yard?.busy??false)&&esport==0&&now>=allowPlay&&now-lastCheck>.65){
            lastCheck=now;
            ObserveFull(now,Desktop.Full());
        }
        if(quiet)return true;
        ErrandStep(dt);
        if(game==null||!game.paused&&!game.done)CareStep(dt);
        if(nest!=null){nest.Step(dt);return true;}
        return false;
    }
    void ObserveFull(double now,bool full){
            if(full){offSince=0;ChangeQuiet(true);}
            else if(quiet){
                if(offSince<=0)offSince=now;
                else if(now-offSince>1.2)ChangeQuiet(false);
            }
    }
    void Resume(){
        if(quiet)ChangeQuiet(false);
        allowPlay=watch.Elapsed.TotalSeconds+10;
        if(nest!=null){nest.Show();nest.Activate();}
        else if(game!=null){game.Show();game.Activate();}
    }

    public void Climb(){
        if(climbing){DropDown();return;}
        if(furnished)Pack();
        var handle=Desktop.Window(virtualDpi,work,TopBound-work.Top,out Rect rect);
        if(handle==IntPtr.Zero){Say("把普通窗口往下挪一点吧",3);Refresh();return;}
        StartClimb(handle,rect);
    }
    void StartClimb(IntPtr handle,Rect target){
        CancelTrip();Wake();air=follow=pinned=false;
        ledge=handle;frame=target;perched=false;
        side=Abs(x-frame.Left)<Abs(x-frame.Right)?-1:1;
        if(frame.Left<work.Left+Size*.38)side=1;
        if(frame.Right>work.Right-Size*.38)side=-1;
        climbFrom=x;climbY=y;climbTime=clock;
        climbHeight=Limit((Ground-frame.Top)/360,1.05,3.2);
        Say("让我爬上去看看！",1.35);
    }
    void DropDown(){
        EndHunt();ledge=IntPtr.Zero;perched=false;angle=0;nextTrip=clock+9;Fall();
    }
    void LedgeStep(Rect bounds){
        frame=bounds;
        double edge=side<0?frame.Left:frame.Right;
        double dt=clock-climbTime,high=Max(TopBound,frame.Top+3);
        double sideX=Bound(edge+side*Size*.315);
        double onTop=Bound(edge-side*Size*.54);
        double start=Limit(frame.Bottom+9,high,Ground);
        if(dt<.68){
            double u=dt/.68;
            x=climbFrom+(sideX-climbFrom)*Ease(u);
            y=Max(TopBound,climbY+(start-climbY)*Ease(u)-Size*.4*Sin(u*PI));
            angle=side*Sin(PI*u)*10;
        }else if(dt<.68+climbHeight){
            double u=(dt-.68)/climbHeight;
            double beat=(dt-.68)*17;
            x=Bound(sideX+side*Size*.025*Sin(beat));
            y=Limit(start+(high-start)*u+Size*.023*Sin(beat*2),TopBound,Ground);
            angle=-side*9+5*Cos(beat);
        }else{
            double u=Limit((dt-.68-climbHeight)/.48,0,1);
            x=sideX+(onTop-sideX)*Ease(u);
            y=Max(TopBound,high-Sin(PI*u)*Size*.28);
            angle=-side*10*(1-u);
            if(!perched&&u>=1){
                perched=true;ledgeUntil=clock+16;Bond(2,5);
                StartHunt();
            }
            if(perched)Hunt(onTop,high);
            if(perched&&clock>ledgeUntil)DropDown();
        }
        look=-side*.7;MoveToPet();Refresh();
    }
    void Steal(){
        sneaking=true;sneakStart=clock;wasClose=false;sneakAt=clock+47+rng.Next(30);
        seedStart=x;side=x>work.Left+work.Width*.5?-1:1;pose="idle";StealStep((cursor-new Point(x,y-Size*.42)).Length<Size*1.44);nut.Show();
    }
    void StealStep(bool noticed){
        double u=clock-sneakStart;
        if(!noticed)wasClose=true;
        if(noticed&&wasClose&&u>.24){
            CancelTrip();React("idle","我什么也没拿呀…",2.7);
            trick=0;danceUntil=clock+2.7;Bond(1,6);return;
        }
        if(u>4.9){double previousInput=lastInput;React("seed","就吃一颗！",3.3);lastInput=previousInput;Bond(1,6);return;}
        double p=Ease((u-1)/3.9);
        look=u<1?Sin(u*6):side;
        double spread=Size*(.71-.48*p);
        double px=x+side*spread,py=y-Size*(.06+.26*p)-Abs(Sin(p*11))*5;
        if(furnished){
            double trail=Ease((u-.55)/3.45);
            px=(SeatX(3))*(1-trail)+px*trail;
            py=(yard.Top+148*Ys)*(1-trail)+py*trail-Sin(PI*trail)*52;
            look=Limit((px-x)/Size,-1,1);
        }
        nut.Place(px-31,py-31,work);
        nut.Refresh();Refresh();
    }
    void CancelExtras(){
        EndHunt();LeaveYard();sneaking=false;ledge=IntPtr.Zero;perched=false;trick=-1;
        sneakAt=clock+32+rng.Next(28);
    }
    void ExtraArt(D d,double c,double foot,double size){
        if(climbing&&!perched&&clock-climbTime>.67&&clock-climbTime<.68+climbHeight){
            for(int i=-1;i<=1;i+=2){
                double px=c-side*size*.36,py=foot-size*(.25+.13*i+.05*i*Sin((clock-climbTime)*17));
                Oval(d,"#FFFCF9",px,py,size*.059,size*.05,Ink,1.6);
                Line(d,"#EDB2AD",px-2,py+1,px-2,py+4);Line(d,"#EDB2AD",px+2,py+1,px+2,py+4);
            }
        }
        if(clock<danceUntil&&trick==3){
            for(int i=-1;i<=1;i+=2)Star(d,c+i*size*.38,foot-size*.49,size*(.055+.04*Abs(Sin(clock*6))),Gold);
        }
        if(clock<danceUntil&&trick==4){
            for(int i=0;i<17;i++){
                double t=((clock-danceUntil+4)*.75+i*.127)%1;
                double px=c+size*(i%2==0?1:-1)*(.31+.24*Sin(i*33+2*t));
                double py=foot-size*(1.22-t);
                if(i%3==0)Heart(d,px,py,size*.043);else Star(d,px,py,size*.042,i%2==0?Gold:"#A6F2C9",t*160);
            }
        }
        if(clock<danceUntil&&trick==2){
            for(int i=-1;i<=1;i+=2)Star(d,c+i*.108*size,foot-size*.628,size*(.034+.005*Cos(clock*9)),"#FFF491",Sin(clock*7)*15);
        }
    }
}
