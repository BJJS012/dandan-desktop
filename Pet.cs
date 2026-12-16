using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.Reflection;
using F=System.Windows.Forms;
using D=System.Windows.Media.DrawingContext;
using static A;
using static System.Math;
[assembly: AssemblyTitle("蛋蛋鼠桌宠")]
[assembly: AssemblyProduct("蛋蛋鼠桌宠")]

internal class Pocket:Pane {
    public const int W=348,H=524;
    public Pet owner;
    public int focus=-1;
    public readonly Rect[] areas={
        new Rect(292,17,36,38),
        new Rect(23,177,71,69),new Rect(100,177,71,69),new Rect(177,177,71,69),new Rect(254,177,71,69),
        new Rect(23,257,147,61),new Rect(23,378,102,73),new Rect(197,376,36,37),new Rect(289,376,36,37),
        new Rect(23,464,76,35),new Rect(183,464,67,35),new Rect(253,464,72,35),
        new Rect(23,62,302,58),new Rect(254,129,71,39),new Rect(100,129,71,39),
        new Rect(23,328,95,40),new Rect(123,328,113,40),new Rect(241,328,84,40),
        new Rect(23,129,71,39),new Rect(177,129,71,39),new Rect(178,257,147,61),new Rect(197,415,36,37),new Rect(289,415,36,37),new Rect(101,464,80,35)};
    public int Hit(Point pt)=>Array.FindIndex(areas,r=>r.Contains(pt));
    public Pocket(Pet p):base(W,H){
        owner=p;view.Draw=Paint;
        ShowActivated=true;
        Deactivated+=(s,e)=>Hide();
        MouseMove+=(s,e)=>{focus=-1;Cursor=Hit(pointer)>=0?Cursors.Hand:Cursors.Arrow;Refresh();};
        MouseLeftButtonUp+=(s,e)=>{Do(Hit(e.GetPosition(view)));};
        KeyDown+=(s,e)=>{
            if(e.Key==Key.Escape)Hide();
            if(e.Key==Key.Tab||e.Key==Key.Right||e.Key==Key.Left){
                focus=(focus+(e.Key==Key.Left||Keyboard.Modifiers==ModifierKeys.Shift?areas.Length-1:1))%areas.Length;e.Handled=true;Refresh();}
            if(e.Key==Key.Enter||e.Key==Key.Space)Do(focus);
        };
    }
    public void Do(int index){
        if(index<0)return;
        if(index!=7&&index!=8&&index!=6&&index!=16&&index!=21&&index!=22)Hide();
        switch(index){
            case 1:owner.Toss();break;
            case 2:owner.EatIce(false);break;
            case 3:owner.Follow();break;
            case 4:owner.Nap();break;
            case 5:owner.StartGame();break;
            case 6:owner.Pin();break;
            case 7:owner.Resize(-1);break;
            case 8:owner.Resize(1);break;
            case 21:case 22:owner.ResizeYard(index==21?-1:1);break;
            case 9:owner.ToggleThrough();break;
            case 10:owner.HidePet();break;
            case 23:owner.CheckUpdate(true);break;
            case 11:owner.Exit();return;
            case 12:owner.Home(3);break;
            case 13:owner.Home(1);break;
            case 14:owner.Home(4);break;
            case 18:owner.Home(0);break;
            case 19:owner.Home(5);break;
            case 20:owner.StartGame(true);break;
            case 15:owner.Climb();break;
            case 16:owner.CycleGame();break;
            case 17:owner.QuietNow();break;
        }
        Refresh();
    }
    bool Hot(int id)=>focus==id||(focus<0&&areas[id].Contains(pointer));
    public void Paint(D d){
        Card(d,W,H);
        Leaf(d,36,46,.61,-10);T(d,"蛋蛋鼠",53,36,17,Ink,true,-1);
        Box(d,Mint,114,24,77,25,12);T(d,owner.Status,153,36,11.5,Green);
        Box(d,"#FFEDBC",199,24,91,25,12);Seed(d,215,36,9,20,true);
        T(d,owner.coins.ToString(),254,36,12);
        CloseIcon(d,310,36,Hot(0));
        Box(d,Hot(12)?Mint:"#F2EFE2",23,62,302,58,14);
        int[] stats={owner.fullness,owner.mood,owner.spirit};
        for(int i=0;i<3;i++){
            int x=36+99*i;
            T(d,new[]{"饱腹","心情","活力"}[i],x,80,12,Ink,true,-1);
            T(d,stats[i].ToString(),x+78,80,11,Sub,true,1);
            Box(d,Paper,x,97,78,8,4);Box(d,new[]{"#F2AE42","#50B99B","#AA91DD"}[i],x,97,78*stats[i]/100,8,4);
        }
        int[] nav={18,14,19,13};
        for(int i=0;i<4;i++){
            var a=areas[nav[i]];
            Box(d,Hot(nav[i])?Mint:"#EFEBDD",a.X,a.Y,a.Width,a.Height,12);
            T(d,new[]{owner.furnished?"收起窝":"小窝","杂货铺","打工探险","衣柜"}[i],a.X+35.5,148,12.5);
            a=areas[i+1];double x=a.X+35.5,y=201-(Hot(i+1)?3:0);
            Box(d,new[]{"#FFE5A4","#FBDDE9","#CFF0DE","#EAE5FF"}[i],a.X,a.Y,a.Width,a.Height,14,Hot(i+1)?Green:null,1.5);
            if(i==0)Seed(d,x,y,16,22);
            if(i==1)Ice(d,x,y,.91);
            if(i==2){ShapeAt(d,x-4,y,"M-9,-13 L13,1 L3,2 L8,13 L2,15 L-3,4 L-9,10Z",Ink);Heart(d,x+10,y-9,6);}
            if(i==3)Moon(d,x,y,.9);
            T(d,new[]{"丢瓜子","哈根达斯",owner.follow?"不跟啦":"跟我走",owner.asleep?"叫醒它":"打个盹"}[i],x,230,12.5);
        }
        for(int i=0;i<2;i++){
            var a=areas[i==0?5:20];
            Box(d,Hot(i==0?5:20)?Ink:i==0?"#1E6753":"#635199",a.X,a.Y,147,61,16);
            T(d,i==0?"瓜子雨":"仓鼠跑酷",a.X+14,276,15,Paper,true,-1);
            T(d,"最佳 "+(i==0?owner.best:owner.bestRun)+" 分",a.X+14,300,11.5,Paper,false,-1);
            Oval(d,Gold,a.X+119,287,15,15);ShapeAt(d,a.X+120,287,"M-4,-7 L7,0 L-4,7Z",Ink);
        }
        for(int i=15;i<=17;i++){
            var a=areas[i];Box(d,Hot(i)?Mint:"#F4EFE2",a.X,a.Y,a.Width,a.Height,11);
            T(d,i==15?(owner.climbing?"下来":"爬窗寻宝"):i==16?"电竞模式  "+owner.GameSetting:"立即避让",a.X+a.Width/2,348,12);
        }
        T(d,"固定位置",71,396,13,Hot(6)?Green:Ink);
        Box(d,owner.pinned?Green:"#DBCFC1",50,416,42,22,11);
        Oval(d,"#FFFFFF",owner.pinned?81:61,427,8,8);
        Line(d,"#EDE4D5",123,384,123,444,1);
        for(int row=0;row<2;row++){
            double y=394+39*row;
            T(d,row==0?"桌宠大小":"小窝大小",163,y,12);
            for(int i=0;i<2;i++){
                int id=(row==0?7:21)+i;double x=areas[id].X+18;
                Oval(d,Hot(id)?Mint:"#F0EBDE",x,y,14,14);
                Line(d,Ink,x-5,y,x+5,y,2);if(i==1)Line(d,Ink,x,y-5,x,y+5,2);
            }
            T(d,(row==0?owner.scale:owner.yardScale)+"%",261,y,13);
        }
        Line(d,"#EDE4D5",23,458,325,458,1);
        T(d,owner.UpdateLabel,141,482,13,Hot(23)?Ink:Green);
        for(int i=9;i<=11;i++)T(d,i==9?(owner.through?"取消穿透":"鼠标穿透"):i==10?"隐藏":"退出",areas[i].X+areas[i].Width/2,482,13,Hot(i)?Green:i==11?"#BA554B":Sub);
    }
}

internal partial class Pet:Pane {
    public Pocket panel;
    public MiniGame game;
    Pane nut;
    F.NotifyIcon tray;
    readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
    Stopwatch watch=Stopwatch.StartNew();
    Random rng=new Random();
    double previous,clock,lastInput,restUntil,blinkAt=3,showUntil,actionUntil,nextTrip=8,trailUntil;
    public int scale=100,best;
    public bool pinned,follow,asleep,through;
    bool nose,drag,down,hidden,ending,first=true,trip,toy,manualSleep;
    double x,y,vx,vy,angle,look,squash,moveAim,hopTime,hopEnd,hopFrom,hopTo,landing,petting;
    double seedStart,seedEnd,seedTime,seedFloor,seedFromY;
    double catchAt,dragDX,dragDY,dragTime,fxStart=-50,walkDelay,virtualDpi=1;
    bool air,hearts;
    Point pressed,lastMove,cursor;
    string pose="idle",speech="";
    Rect work;
    string cfg=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"鼠窝.ini");
    double Size=>164*scale/100.0;
    double Ground=>work.Bottom-7;
    double Radius=>Size*.47;
    public string Status=>pose=="ice"?"吃冰中":Busy?SignText.Split(' ')[0]:dash?"小跑中":place==1?"追星星":heading>=0?"回窝中":climbing?(perched?"看风景":"爬窗中"):sneaking?"藏零食":asleep?"睡得香":down&&drag?"被拎起":follow?"跟着你":baiting||toy?"追瓜子":pose=="seed"?"嗑瓜子":pinned?"待在这":trip?"散步中":Mood;
    public Pet():base(260,306,false){
        view.Draw=Paint;Cursor=Cursors.Hand;Title="蛋蛋鼠桌宠";
        nut=new Pane(62,62,false);nut.view.Draw=DrawToy;nut.Cursor=Cursors.Hand;
        nut.MouseLeftButtonDown+=(s,e)=>{if(lucky)Collect();else if(sneaking){wasClose=true;StealStep(true);}
            else if(GrabSeed(Pointer())){
                e.Handled=true;
                // A disconnected desktop may have no active WPF mouse source.
                // In that case sample only this press until the button comes up.
                seedPolling=!nut.CaptureMouse()&&baiting;
            }
        };
        nut.MouseMove+=(s,e)=>{if(baiting&&nut.IsMouseCaptured)MoveBaitFast(Pointer());};
        nut.MouseLeftButtonUp+=(s,e)=>{if(baiting)DropSeed(Pointer());};
        nut.LostMouseCapture+=(s,e)=>{if(baiting)DropSeed(Pointer());};
        panel=new Pocket(this);
        MouseLeftButtonDown+=Press;
        MouseLeftButtonUp+=Release;
        LostMouseCapture+=(s,e)=>{if(down){down=drag=wheelHold=queued=false;if(place!=1)Fall();}};
        MouseMove+=Move;
        MouseRightButtonUp+=(s,e)=>{if(!down)Menu();};
        MouseWheel+=(s,e)=>{ScaleWheel(e.Delta);};
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape){if(follow)Follow();panel.Hide();}};
        Closing+=(s,e)=>{if(!ending){e.Cancel=true;Dispatcher.BeginInvoke(new Action(Exit));}};
        nut.Closing+=(s,e)=>{if(!ending){e.Cancel=true;CancelTrip();}};
        panel.Closing+=(s,e)=>{if(!ending){e.Cancel=true;panel.Hide();}};
    }
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr hwnd,int index,int value);
    Point Pointer(){
        var pt=F.Cursor.Position;return new Point(pt.X/virtualDpi,pt.Y/virtualDpi);
    }
    Rect ScreenFor(Point p){
        var r=F.Screen.FromPoint(new System.Drawing.Point((int)Round(p.X*virtualDpi),(int)Round(p.Y*virtualDpi))).WorkingArea;
        return new Rect(r.Left/virtualDpi,r.Top/virtualDpi,r.Width/virtualDpi,r.Height/virtualDpi);
    }
    public void Begin(){
        var hwnd=new WindowInteropHelper(this).EnsureHandle();
        // The visual is attached only during Show. The native window already has a DPI.
        var source=HwndSource.FromHwnd(hwnd);
        virtualDpi=source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        cursor=Pointer();work=ScreenFor(cursor);x=work.Right-153;y=Ground;
        Read();Layout();Stride.WarmRun(Closet.Current,Size);MoveToPet();
        Show();tray=new F.NotifyIcon(){Icon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),Text="蛋蛋鼠桌宠 · 点击打开菜单",Visible=true};
        tray.MouseClick+=(s,e)=>{Dispatcher.BeginInvoke(new Action(()=>{if(ending)return;Resume();if(game!=null||nest!=null)return;if(hidden){hidden=false;Show();}if(through)ToggleThrough();Menu();}));};
        timer.Tick+=(s,e)=>{if(!composing||watch.Elapsed.TotalSeconds-previous>.15)Update();};previous=watch.Elapsed.TotalSeconds;timer.Interval=TimeSpan.FromMilliseconds(25);timer.Start();
        panel.IsVisibleChanged+=(s,e)=>Pulse();
        IsVisibleChanged+=(s,e)=>Pulse();
        if(first)Say("左键摸摸 · 右键玩耍",6);
    }
    public void Recall(){
        Resume();if(game!=null||nest!=null)return;
        if(through)ToggleThrough();
        hidden=false;if(furnished)Pack();CancelTrip();air=false;work=ScreenFor(Pointer());x=work.Right-Size*.8;y=Ground;
        Layout();MoveToPet();Show();Menu();
    }
    void Read(){
        try{
            var a=ReadSave(cfg);
            if(a==null)a=ReadSave(cfg+".bak");
            if(a==null)return;

            if(a.Length<5)return;
            LoadExtra(a);
            scale=(int)Limit(int.Parse(a[0]),60,170);best=(int)Limit(int.Parse(a[1]),0,10000);
            double px=int.Parse(a[2]),py=int.Parse(a[3]);pinned=a[4]=="1";
            var area=ScreenFor(new Point(px,py-6));
            if(area.Contains(px,py-6)){work=area;x=px;y=pinned?py:Ground;}
            first=false;
        }catch{scale=100;}
    }
    static string[] ReadSave(string file){
        try{
            if(!File.Exists(file))return null;
            var a=File.ReadAllLines(file);
            if(a.Length<5||a.Take(5).Any(v=>!int.TryParse(v,out _)))return null;
            if(a.Length>15&&a[15]=="v2"&&a.Length<25)return null;
            if(a.Length>25&&a[25]=="B1"&&a.Length<33)return null;
            if(a.Length>34&&a[34]=="C1"&&(a.Length<36||!int.TryParse(a[35],out _)))return null;
            return a;
        }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    }
    bool saveOk;
    void Save(){
        saveOk=false;
        string tmp=cfg+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllLines(tmp,new[]{scale.ToString(),best.ToString(),Round(bailed?pinX:x).ToString(),Round(bailed?pinY:y).ToString(),pinned?"1":"0",love.ToString(),Closet.Current.ToString(),(esport==2?savedSport:esport)==1?"1":"0",sneakEnabled?"1":"0",houseX.ToString(),houseY.ToString(),wish.ToString(),memories.ToString(),inherited.ToString(),RewardTimes()}.Concat(CareLines()).Concat(ErrandLines()));
            if(File.Exists(cfg))File.Replace(tmp,cfg,ReadSave(cfg)==null?null:cfg+".bak");else File.Move(tmp,cfg);
            saveOk=true;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        finally{if(!saveOk)try{File.Delete(tmp);}catch{}}

    }
    double Bound(double a)=>Limit(a,work.Left+Radius+2,work.Right-Radius-2);
    double TopBound=>work.Top+Size*(Closet.Current==0?.96:1.12)+4;
    void Layout(){
        double space=Max(Size,furnished?150*Ys:0);
        Width=Max(235,space*1.62);Height=space*1.52+86;
        x=Bound(x);y=Limit(y,TopBound,Ground);
    }
    void MoveToPet(){
        MoveWindow(x-Width/2,y-Height+FootPad);
    }
    public void Menu(){
        if(game!=null||hidden||quiet)return;
        if(nest!=null)nest.Close();
        if(panel.IsVisible){panel.Hide();return;}
        panel.focus=-1;panel.pointer=new Point(-10,-10);
        double px=x+Radius+3+panel.Width<work.Right?x+Radius+2:x-Radius-panel.Width-2;
        panel.Place(px,y-panel.Height+12,work);panel.Show();panel.Activate();panel.Refresh();
    }
    void ScaleWheel(int delta){
        if(down||delta==0)return;
        if(InYard)ResizeYard(Sign(delta));else Resize(Sign(delta));
    }
    public void Resize(int sign){
        scale=(int)Limit(scale+10*sign,60,170);
        Layout();Stride.WarmRun(Closet.Current,Size);if(InYard)AlignYard();MoveToPet();Refresh();Save();
    }
    public void ToggleThrough(){
        through=!through;
        SetPass(through);
        if(through){
            if(furnished)Pack();CancelTrip();follow=false;Fall();
            Say("点托盘图标恢复互动",3.3);
        }else Say("又能摸我了！",1.8);
    }
    public void HidePet(){if(furnished)Pack();CancelTrip();Fall();hidden=true;Pulse();Hide();Save();}
    public void Exit(){
        if(ending)return;ending=true;RememberHome();Save();timer.Stop();
        CompositionTarget.Rendering-=Frame;composing=false;
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        Application.Current.Shutdown();
    }
    public void Say(string msg,double seconds){
        speech=msg;showUntil=clock+seconds;Pulse();
    }
    void Wake(){
        asleep=manualSleep=false;pose="idle";lastInput=clock;
        actionUntil=0;nextTrip=clock+9+rng.Next(11);showUntil=0;
    }
    void CancelTrip(){
        RememberTurn();dash=false;CancelExtras();trip=toy=false;hopEnd=0;
        baitLift=chaseSpeed=teaseTime=0;jumpStart=franticAt=-1;
        seedPolling=baitPending=false;settleHold=0;
        if(nut.IsMouseCaptured)nut.ReleaseMouseCapture();
        nut.Hide();walkDelay=0;
    }
    public void React(string which,string msg,double duration){
        Wake();follow=false;CancelTrip();pose=which;actionUntil=clock+duration;
        if(which=="heart"||which=="yay"||which=="ice"){fxStart=clock;hearts=which=="heart";}
        if(!pinned&&y<Ground-.5&&!air)Fall();
        Say(msg,Min(duration,2.4));Refresh();
    }
    public void Pin(){
        CancelTrip();follow=false;pinned=!pinned;air=false;vx=vy=0;
        if(!pinned)Fall();else if(y>=Ground-Size*.2)y=Ground;
        nextTrip=clock+10;Save();Refresh();
    }
    public void Nap(){
        bool was=asleep;CancelTrip();Wake();follow=false;
        if(was){React("yay","睡醒啦！",1.7);return;}
        asleep=manualSleep=true;pose="sleep";Fall();Refresh();
    }
    public void Follow(){
        bool was=follow;CancelTrip();Wake();
        follow=!was;
        if(follow){pinned=false;Fall();Say("我跟着你，点我停下",2.8);}
        else Say("就在这里啦",1.5);
    }
    void Fall(){
        if(!pinned&&y<Ground-.5){air=true;vx=vy=0;}
    }
    void Press(object s,MouseButtonEventArgs e){
        if(through||e.ChangedButton!=MouseButton.Left)return;
        BeginTouch(Pointer());
        CaptureMouse();
    }
    bool wheelHold,queued;
    Point dragPoint;
    void BeginTouch(Point point){
        if(place==1){
            Beat();wheelHold=true;down=true;drag=false;pressed=point;
            dragDX=x-point.X;dragDY=y-point.Y;dragTime=watch.Elapsed.TotalSeconds;
            Pulse();return;
        }
        if(nest!=null)nest.Close();
        nose=!dash&&pose=="idle"&&!air&&(point-new Point(x,y-Size*.54)).Length<=Size*.078;
        panel.Hide();restUntil=asleep?clock+1:0;
        CancelTrip();Wake();follow=false;air=false;vx=vy=0;
        down=true;drag=false;pressed=point;Pulse();dragDX=x-pressed.X;dragDY=y-pressed.Y;dragTime=watch.Elapsed.TotalSeconds;
    }
    void Move(object s,MouseEventArgs e){
        if(baiting)return;
        if(down){dragPoint=Pointer();queued=true;if(!composing)Pulse();}
        else {Motion(Pointer());cursor=lastMove;Pulse();}
    }
    void FlushInput(){
        yard?.FlushMove();
        if(queued){queued=false;Motion(dragPoint);}
    }
    void Motion(Point now){
        if(down){
            if(wheelHold){
                if((now-pressed).Length<=6)return;
                wheelHold=false;
                CancelTrip();Wake();follow=air=false;vx=vy=0;drag=true;
            }
            if(!drag&&(now-pressed).Length>5)drag=true;
            if(drag){
                work=ScreenFor(now);
                double px=Bound(now.X+dragDX),py=Limit(now.Y+dragDY,TopBound,Ground);
                double dt=Max(.008,watch.Elapsed.TotalSeconds-dragTime);
                vx=.62*vx+.38*Limit((px-x)/dt,-1280,1280);
                vy=.62*vy+.38*Limit((py-y)/dt,-1280,1280);
                dragTime=watch.Elapsed.TotalSeconds;
                x=px;y=py;pose="shock";MoveToPet();Refresh();
            }
        }else if(!through&&!InYard&&!asleep&&!climbing&&!sneaking&&pose=="idle"&&!trip&&!air&&!follow&&clock>trailUntil){
            if((now-lastMove).Length<50&&now.Y<y-Size*.43)petting+=(now-lastMove).Length;
            if(petting>Size*1.3){petting=0;trailUntil=clock+3;React("heart","再摸一下嘛",2.25);Bond(1);}
        }
        lastMove=now;
    }
    void Release(object s,MouseButtonEventArgs e){
        if(!down)return;
        FlushInput();
        down=false;ReleaseMouseCapture();
        if(wheelHold){wheelHold=false;Pulse();return;}
        if(drag){
            if(watch.Elapsed.TotalSeconds-dragTime>.1)vx=vy=0;
            drag=false;air=!pinned;pose=air?"shock":"idle";angle=0;
            if(DropAtHome())return;
            if(pinned){pose="idle";Save();}
        }else{
            if(restUntil>clock)React("yay","醒啦！",1.7);
            else if(clock-lastTap<.38)React("yay","好耶！",1.5);
            else if(nose){React("shock","阿嚏！",1.25);squash=.095;landing=clock;}
            else React("heart",new[]{"给你一颗心","贴贴！","嘿嘿，摸到啦"}[rng.Next(3)],2);
            if(pose=="yay"&&Knows(3)){trick=3;danceUntil=clock+1.5;Say("击掌！",1.4);}
            lastTap=clock;Bond(1);
        }
    }
    double lastTap=-5;
    public void Toss(){
        CancelTrip();Wake();follow=false;
        double dir=x<work.Left+work.Width/2?1:-1;
        seedStart=x;seedFromY=y-Size*.55;seedFloor=pinned?y:Ground;
        seedEnd=Bound(x+dir*(pinned?Size*.61:Min(445,Size*(1.6+rng.NextDouble()))));
        Fall();LaunchSeed(.78,108);Say("我的瓜子！",.88);
    }
    double teaseTime,franticAt=-1;
    public bool Frantic=>teaseTime>=2.8;
    double ChaseLimit=>Size*(Frantic?3.85:2.05);
    void Tease(double seconds){
        bool calm=!Frantic;
        teaseTime+=seconds;
        if(teaseTime>2.8-1e-9&&calm){
            teaseTime=Max(teaseTime,2.8);
            franticAt=clock;nextPlea=clock;jumpStart=-1;
        }
    }
    bool seedPolling;
    double baitX,baitY,baitLift,chaseSpeed,arcHeight,nextPlea,jumpStart=-1;
    bool GrabSeed(Point at){
        if(!toy||lucky||sneaking||quiet||hidden||ending)return false;
        toy=false;baiting=true;catchAt=double.PositiveInfinity;
        nextPlea=clock+.4;showUntil=0;Tease(1.6);
        baitPending=true;lastBaitMove=-1;MoveBaitFast(at);nut.Refresh();if(!composing)Pulse();return true;
    }
    void LaunchSeed(double duration,double height){
        seedTime=clock;catchAt=clock+duration;arcHeight=Min(height,Max(0,seedFromY-work.Top-30));
        toy=true;lastInput=clock;MoveSeed();
        if(IsVisible&&!nut.IsVisible)nut.Show();
        Pulse();
    }
    public void DropSeed(Point at){
        if(!baiting)return;
        Bait(at);baitPending=baiting=seedPolling=false;
        if(nut.IsMouseCaptured)nut.ReleaseMouseCapture();
        seedStart=baitX;seedFromY=baitY;seedFloor=pinned?y:Ground;
        seedEnd=Bound(seedStart);
        double fall=Max(0,seedFloor-seedFromY);
        LaunchSeed(Limit(.24+Sqrt(fall/1600),.25,.85),Min(32,fall*.1+12));
    }
    double Flight=>Limit((clock-seedTime)/Max(.001,catchAt-seedTime),0,1);
    void MoveSeed(){
        double a=Flight;
        double px=seedStart+(seedEnd-seedStart)*(1-Pow(1-a,1.4));
        double py=seedFromY+(seedFloor-17-seedFromY)*a-4*a*(1-a)*arcHeight;
        if(a>=1)py-=Max(0,1-(clock-catchAt)*3)*Abs(Sin((clock-catchAt)*12))*14;
        nut.Place(px-31,py-31,work);nut.Refresh();
    }
    static readonly string[] Curious={"咦？香香的瓜子！","等等蛋蛋嘛～"};
    static readonly string[] Pleas={"啊啊啊别逗我啦！！","急死鼠了！！快给我咬一口！","坏主人！！小短腿要冒烟啦！！","盯——瓜子不许飞走！！"};
    void ChaseBait(double dt){
        if(seedPolling){
            if((F.Control.MouseButtons&F.MouseButtons.Left)!=0)Bait(cursor);
            else DropSeed(cursor);
        }
        Tease(dt);
        if(baiting)FlushBait();
        else MoveSeed();
        double delta=(baiting?Bound(baitX):seedEnd)-x;
        double distance=Abs(delta);
        settleHold=dash&&baiting&&distance<=9?settleHold+dt:0;
        // After release, close the last few pixels even inside the held-seed dead zone.
        bool race=!pinned&&!air&&(dash?(baiting?settleHold<.1:distance>1):distance>Size*.22);
        if(toy&&!race&&!air&&!pinned)x+=Limit(delta,-Size*dt,Size*dt);
        look+=(Limit(delta/Size,-1,1)-look)*Min(1,dt*15);
        double tilt=baiting&&!race&&!Frantic?5*Sin(teaseTime*3.6):0;
        angle+=((pinned?look*7:tilt)-angle)*Min(1,dt*16);
        if(race){
            int dir=Sign(delta);
            if(!dash){
                dashStart=clock;face=dir;dash=true;
                dashLength=double.PositiveInfinity;chaseSpeed=Size*.95;
            }
            if(distance>18)face=dir;
            chaseSpeed=Min(ChaseLimit,chaseSpeed+dt*Size*(Frantic?25:13));
            // Approach a moving target gently so a slow drag doesn't repeatedly restart the turn.
            double step=Min(Abs(delta),dt*Min(chaseSpeed,baiting?Abs(delta)*8:chaseSpeed));
            x+=dir*step;stride+=step/(TravelWidth*Stride.Length/200);
        }else if(dash){
            RememberTurn();dash=false;landing=clock;squash=.045;
        }
        bool high=baiting&&!air&&!race&&baitY<y-Size*.78;
        if(!dash&&distance>18)face=Sign(delta);
        if(high&&jumpStart<0){jumpStart=clock;if(clock>=nextPlea-.4)nextPlea=clock;}
        if(!high)jumpStart=-1;
        double period=Frantic?.43:.75;
        double phase=high?(clock-jumpStart)%period/period:0;
        baitLift=high?(Frantic?Limit(Size*.17,24,30):8)*4*phase*(1-phase):0;
        pose=Frantic?"reach":"idle";
        if((baiting||Frantic)&&clock>=nextPlea){
            var lines=Frantic?Pleas:Curious;
            Say(lines[rng.Next(lines.Length)],1.45);nextPlea=clock+3.2;
        }
        if(toy&&!air&&Flight>=1&&clock>=catchAt+.35&&(pinned||Abs(seedEnd-x)<3))CatchSeed();
        MoveToPet();Refresh();
    }
    static readonly DrawingGroup[] sweat=Particles(true),dust=Particles(false);
    static DrawingGroup[] Particles(bool drop){
        var levels=new DrawingGroup[8];
        for(int i=0;i<8;i++){
            string alpha="#"+((i+1)*255/8).ToString("X2");
            var group=new DrawingGroup();
            using(var dc=group.Open()){
                if(drop){
                    Shape(dc,alpha+"9CE9FF","M0,-10 Q-11,1 -5,6 C0,11 9,6 5,-1Z",alpha+"387FAC",1.8);
                    Oval(dc,alpha+"FFFFFF",-1,2,2.1,3.1);
                }else{
                    Shape(dc,alpha+"FFFEF6","M-9,5 C-17,5 -17,-5 -10,-6 C-7,-16 6,-14 8,-6 C19,-6 17,6 8,6Z",alpha+"C5AF9D",1.5);
                    Line(dc,alpha+"E6D7C5",-6,2,2,2,1.6);
                }
            }
            group.Freeze();levels[i]=group;
        }
        return levels;
    }
    void HurryArt(D d,double c,double foot,double size){
        double t=clock-franticAt,k=size/164;
        int dir=face;
        At(d,c,foot-baitLift,k);
        // Keep the punctuation upright, opposite the held seed and clear of the crown.
        double pop=1+.09*Sin(t*14)+.32*Exp(-t*10);
        At(d,dir*82,-149+3*Sin(t*12),pop,dir*13);
        for(int i=0;i<2;i++){
            At(d,i*12-6,0,1,i==0?-6:6);
            const string bang="M-4,-11 Q0,-14 4,-11 L2,4 Q0,6 -2,4Z";
            Shape(d,"#FF3E37",bang,"#76241F",4.4);
            Shape(d,"#FF3E37",bang,"#FFDE63",2.2);
            Oval(d,"#FFDE63",0,11,4.7,4.7,"#76241F",1.4);
            Oval(d,"#FF3E37",0,11,2.6,2.6);
            d.Pop();
        }
        d.Pop();
        for(int j=0;j<3;j++){
            double p=(t*1.85+j/3.0)%1;
            int band=(int)Round(8*Min(1,(1-p)*3));if(band==0)continue;
            At(d,-dir*(49+49*p),-100-23*Sin(PI*p)+25*p,.8+.2*Sin(PI*p),dir*(50-95*p));
            d.DrawDrawing(sweat[band-1]);d.Pop();
        }
        if(dash)for(int j=0;j<4;j++){
            double p=(t*2.6+j*.25)%1;
            int band=(int)Round(8*(1-p*p));if(band==0)continue;
            At(d,-dir*(42+65*p),-5-18*p*p+(j%2)*4,.38+.72*p);
            d.DrawDrawing(dust[band-1]);d.Pop();
        }
        d.Pop();
    }
    void DrawToy(D d){
        if(lucky){LuckyArt(d,clock);return;}
        double a=Flight;
        if(baiting){Seed(d,31,31,22,23,true);return;}
        if(sneaking){Seed(d,31,31,18,side*(26+Sin(clock*6)*8));return;}
        if(a==1)Oval(d,"#370F0A09",31,49,17,3);
        Seed(d,31,29,18,26+a*540);
        if(a>=1)Star(d,47,17,6);
    }
    void CatchSeed(){React("seed","咔嚓咔嚓",3.6);Bond(1,1);}
    public void StartGame(bool run=false){
        if(game!=null||quiet)return;
        nest?.Close();panel.Hide();CancelTrip();Wake();follow=false;air=false;if(!pinned)y=Ground;
        if(furnished)Pack();Hide();game=run?(MiniGame)new Runner(bestRun,Closet.Current):new Rain(best);
        game.Place(x-game.Width/2,y-game.Height,work);
        game.Reward=score=>game.payout=run?RunReward(score):RainReward(score);
        game.Closed+=(s,e)=>{
            bool done=game.done;int points=game.score;game=null;
            if(ending)return;
            Layout();MoveToPet();Show();
            if(done&&points>=25){
                EatIce(false);
                if(Knows(4)){trick=4;danceUntil=clock+3.7;}
            }
            else if(done&&points>0)React("seed","丰收啦！",3);
            else React("yay","下次再玩！",1.5);
        };
        game.Show();game.Activate();Pulse();
    }


    double nextScreen;
    bool dash;
    int face=1;
    double stride,dashFrom,dashTo,dashStart,dashLength;
    double TravelWidth=>Size*.95;
    void RunTo(double target){
        dash=true;trip=true;dashFrom=x;dashTo=Bound(target);
        dashStart=clock;face=Sign(dashTo-dashFrom);stride=0;
        dashLength=Abs(dashTo-dashFrom)/(Size*2.15)+.14;
        y=Ground;angle=0;hopEnd=0;
    }
    void DashStep(){
        double elapsed=clock-dashStart;
        double t=Limit(elapsed,0,dashLength);
        const double accel=.14;
        double dist=t<accel?t*t/(2*accel):t>dashLength-accel?
            dashLength-accel-Pow(dashLength-t,2)/(2*accel):t-accel/2;
        double now=dashFrom+(dashTo-dashFrom)*Limit(dist/(dashLength-accel),0,1);
        stride+=Abs(now-x)/(TravelWidth*Stride.Length/200);x=now;
        if(elapsed>=dashLength+.32){
            RememberTurn();x=dashTo;dash=trip=false;landing=clock;squash=.055;

        }
    }
    double hintAt=26;
    double checkYard;
    double lastBreath=double.NaN;
    string lastPose;
    void RefreshBreathing(){
        double breath=Sin(clock*(asleep?2.4:3.5))*(asleep?.019:.010);
        if(!composing&&lastPose==pose&&clock>showUntil+.2&&clock>gainAt+2.5&&clock>landing+.5&&
            !Busy&&Abs(lastBreath-breath)*Size<.28)return;
        lastBreath=breath;lastPose=pose;Refresh();
    }
    bool composing;
    TimeSpan frameStamp;
    double FootPad=>Max(Size*.15,furnished?24*Ys:0)+8;
    bool Active=> !hidden&&!quiet&&!ending&&game==null&&(
        down||drag||air||trip||dash||ledgeRun||follow||toy||baiting||sneaking||
        climbing&&(!perched||lucky)||heading>=0||place==1||pose=="ice"||pose=="seed"||
        clock-fxStart<1.25||sideView>0||clock<danceUntil||
        clock>=blinkAt-.05&&clock<=blinkAt+.2||
        !asleep&&!InYard&&!climbing&&pose=="idle"&&Abs(Limit((cursor.X-x)/Max(120,Size),-1,1)-look)>.006||
        panel.IsVisible||nest!=null||yard?.busy==true);
    internal void Pulse(){
        if(ending||!timer.IsEnabled)return;
        bool next=Active;
        if(next!=composing){
            composing=next;
            if(next){
                frameStamp=TimeSpan.MinValue;
                CompositionTarget.Rendering+=Frame;
            }else CompositionTarget.Rendering-=Frame;
        }
        int ms=quiet||hidden?250:game!=null?100:composing?200:asleep?125:67;
        if(timer.Interval.TotalMilliseconds!=ms)timer.Interval=TimeSpan.FromMilliseconds(ms);
    }
    void Frame(object sender,EventArgs args){
        var stamp=((RenderingEventArgs)args).RenderingTime;
        if(stamp==frameStamp||!composing)return;
        frameStamp=stamp;Update();
    }
    void Update(){
        double now=watch.Elapsed.TotalSeconds;
        double elapsed=Limit(now-previous,0,.25);
        if(elapsed<.0004)return;
        previous=now;
        if(!quiet&&!hidden)FlushInput();
        Step(Min(composing?.05:.15,elapsed),elapsed);
        Pulse();
    }
    void Step(double dt,double activeTime=0){
        if(hidden||MatchTick(activeTime>0?activeTime:dt))return;
        if(game!=null)return; // MiniGame owns the composition clock.
        MoveStep(dt);
        AdvanceView(dt);
    }
    double sideView,settleHold;
    int viewDir=1;
    void AdvanceView(double dt){
        bool running=dash||place==1||ledgeRun;
        int desired=place==1?1:face;
        // Reverse through the half-turned cel without snapping back to idle.
        if(sideView<=.5&&running)viewDir=desired;
        double target=!running?0:viewDir==desired?1:.5;
        sideView+=Limit(target-sideView,-dt/Stride.Turn,dt/Stride.Turn);
        if(sideView<=.5&&running)viewDir=desired;
    }
    void MoveStep(double dt){
        clock+=dt;cursor=Pointer();
        if(!baiting&&furnished&&clock>checkYard){
            checkYard=clock+.5;
            if(work!=ScreenFor(new Point(yard.Left+yard.Width/2,yard.Top+yard.Height/2)))Pack();
        }
        if(clock>blinkAt+.15)blinkAt=clock+2.2+rng.NextDouble()*3;
        if(InYard){VisitStep(dt);return;}
        if(clock>nextScreen&&!drag&&(!baiting||x<work.Left||x>work.Right||baitX<work.Left||baitX>work.Right)){
            nextScreen=clock+1.5;Rect area=ScreenFor(new Point(x,y-10));
            if(area!=work){if(furnished)Pack();work=area;Layout();CancelTrip();if(!pinned)y=Ground;}
        }
        if(panel.IsVisible){lastInput=clock;nextTrip=clock+10;}
        petting=Max(0,petting-dt*33);
        if(climbing){
            if(!Desktop.Bounds(ledge,virtualDpi,out var r)||!work.IntersectsWith(r)||r.Top<TopBound-3||r.Top>work.Bottom-Size*.36)DropDown();
            else{LedgeStep(r);return;}
        }
        if(!baiting)Surprise();
        if(!Busy&&!panel.IsVisible&&clock>=showUntil&&clock>hintAt&&clock-lastInput>20&&!down&&!air&&!toy&&!baiting&&!trip&&!through&&!follow&&pose=="idle"&&!sneaking){
            hintAt=clock+180;Say(Boost||Mood=="悠闲自在"?Wish[wish]+"…":Mood+"，陪陪我吧",2.4);
        }
        if(sneaking){StealStep((cursor-new Point(x,y-Size*.42)).Length<Size*1.44||down);return;}
        if(!Busy&&sneakEnabled&&!(yard?.busy??false)&&clock>sneakAt&&!trip&&!follow&&!air&&!toy&&!baiting&&!down&&!through&&!panel.IsVisible&&pose=="idle"&&clock-lastInput>12){
            Steal();return;
        }
        if(air){
            vy+=dt*1810;x+=vx*dt;y+=vy*dt;vx*=Exp(-dt*.8);
            if(x!=Bound(x)){x=Bound(x);vx*=-.37;}
            if(y<TopBound){y=TopBound;vy=Abs(vy)*.4;}
            if(y>=Ground){
                y=Ground;squash=.112;landing=clock;
                if(vy>430){vy*=-.29;vx*=.66;}
                else{
                    air=false;vx=vy=0;
                    if(pose=="shock"){pose="idle";lastInput=clock;nextTrip=clock+9;}
                    Save();
                }
            }
        }
        if(baiting||toy){ChaseBait(dt);return;}
        if(!down&&!air&&!panel.IsVisible){
            if(clock>=actionUntil&&!asleep)pose="idle";
            if(asleep&&!manualSleep&&clock>restUntil)Wake();
            if(!Busy&&!follow&&pose=="idle"&&!trip&&clock-lastInput>110){
                if(furnished&&!pinned&&!yard.busy){Visit(0);autoBed=true;return;}
                asleep=true;restUntil=clock+42;pose="sleep";
            }
            if(!pinned&&!asleep&&pose=="idle"&&!trip){
                if(follow){
                    moveAim=Bound(cursor.X);
                    if(Abs(x-moveAim)>Size*.36)trip=true;
                }else if(!Busy&&clock>=nextTrip){
                    int dir=rng.Next(2)==1?1:-1;
                    double dist=Size*(.65+rng.NextDouble()*1.4);
                    moveAim=Bound(x+dir*dist);
                    if(Abs(moveAim-x)<40)moveAim=Bound(x-dir*dist);
                    trip=true;nextTrip=clock+12+rng.Next(15);
                    if(Abs(moveAim-x)>Size*1.12&&rng.Next(2)==0)RunTo(moveAim);
                }
            }
        }
        if(dash)DashStep();
        else if(trip&&!pinned&&!air&&!down){
            if(hopEnd<=0&&clock>walkDelay&&!panel.IsVisible){
                if(follow)moveAim=Bound(cursor.X);
                double delta=moveAim-x;
                if(Abs(delta)<(follow?Size*.32:3)){
                    trip=false;y=Ground;

                }else{
                    hopFrom=x;hopTo=x+Limit(delta,-Size*.68,Size*.68);
                    hopTime=clock;hopEnd=clock+(follow?.295:.41);
                }
            }
            if(hopEnd>0){
                double a=Limit((clock-hopTime)/(hopEnd-hopTime),0,1);
                x=hopFrom+(hopTo-hopFrom)*a;
                y=Ground-4*a*(1-a)*Min(Size*.195,9+Abs(hopTo-hopFrom)*.24);
                if(a>=1){
                    y=Ground;x=hopTo;hopEnd=0;walkDelay=clock+(follow?.014:.09);
                    landing=clock;squash=.085;
                    if(Abs(x-moveAim)<3){trip=false;}
                }
            }
        }
        double goal=Limit((cursor.X-x)/Max(120,Size),-1,1);
        look+=(goal-look)*Min(1,dt*7);
        double wanted=drag?Limit(-vx*.016,-17,17):air?Limit(vx*.009,-10,10):
                    hopEnd>0?Sign(hopTo-hopFrom)*7:0;
        angle+=(wanted-angle)*Min(1,dt*15);
        if(!drag&&(Math.Abs(Left-(x-Width/2))>.5||Math.Abs(Top-(y-Height+FootPad))>.5))MoveToPet();
        RefreshBreathing();
    }

    double returnStep,returnWidth;
    bool returnWheel;
    double Cycle=>place==1?(clock-roundTime)*PI*Stride.Track/(Stride.Length*Stride.WheelSize/200):stride;
    void RememberTurn(){
        if(!dash&&place!=1)return;
        returnWheel=place==1;returnStep=Cycle;
        returnWidth=returnWheel?Stride.WheelSize*Ys:TravelWidth;
    }
    public void Paint(D d){
        if(quiet){Ham(d,"sleep",Width/2,Height-8,77);return;}
        double size=Size,c=Width/2,foot=Height-FootPad;
        if(heading>=0)size=Size+((heading==0?138:heading==2?143:Stride.WheelSize)*Ys-Size)*Ease((clock-arrival)/reach);
        if(place==0)size=138*Ys;
        if(place==1)size=Stride.WheelSize*Ys;
        if(place==2)size=143*Ys;
        bool dance=trick==1&&clock<danceUntil;
        if(dance)c+=size*.10*Sin(clock*9);
        if(sneaking)foot-=size*.024*Abs(Sin((clock-sneakStart)*7));
        double t=clock-fxStart;
        double offset=pose=="yay"&&t<1?-Abs(Sin(PI*t*2))*size*.09*(1-t):0;
        offset-=baitLift;
        double press=squash*Exp(-Max(0,clock-landing)*16);
        double rhythm=Sin(clock*(asleep?2.4:3.5))*(asleep?.019:.010);
        if(Busy&&!Focusing&&pose=="idle"&&!InYard)rhythm+=.018*Sin(clock*(task==1?11:6));
        if(pose=="seed")rhythm+=.012*Sin(clock*22);
        bool blink=(clock>=blinkAt&&clock<=blinkAt+.13);
        if(!InYard&&!drag&&!air&&(pinned||Ground-y<size*.3)){
            double shadowY=foot+(pinned?0:Ground-y);
            Oval(d,"#180F1128",c,shadowY,size*.35,size*.046);
            Oval(d,"#260F1128",c,shadowY,size*.285,size*.031);
        }
        if(clock-landing<.22&&landing>0&&trip){
            double k=(clock-landing)/.22;
            d.PushOpacity((1-k)*.8);
            for(int i=-1;i<=1;i+=2){
                double a=c+i*size*(.29+k*.18),b=foot-size*k*.13;
                Line(d,Paper,a,b,a+i*size*.045,b-size*.018,2.3);
                Oval(d,Gold,a-i*size*.025,b-size*.035,2,2);
            }
            d.Pop();
        }
        Closet.Shy=trick==0&&clock<danceUntil;
        if(dance)offset=-size*.104*Abs(Sin(clock*9));
        bool running=place==1||dash||ledgeRun;
        double side=Ease(sideView);
        int direction=viewDir;
        double elastic=Sin(PI*sideView);
        // A short weight shift, then a softened change of view at the dip.
        // Anchor both images at the same ground point, including at wheel entry.
        if(elastic>.0001){
            At(d,c+direction*size*.018*elastic,foot);
            d.PushTransform(new ScaleTransform(1-.085*elastic,1-.062*elastic));
            d.PushTransform(new TranslateTransform(-c,-foot));
        }
        // Each frame has only one face. A dedicated half-turned cel fills
        // the middle 48ms of the turn and carries the blink through the dip.
        double frontSize=running||returnWidth<=0?size:size+(returnWidth-size)*side;
        if(side<.13){
            bool waving=!baiting&&!toy&&task==6&&pose=="idle"&&Duration-remaining<2.6&&!InYard&&!climbing;
            Ham(d,waving?"yay":pose,c,foot+offset,frontSize,(waving?5*Sin(clock*9):dance?9*Sin(clock*9):angle)+(pose=="heart"?Sin(t*6)*2.4:pose=="ice"?Sin(clock*4)*2:0),press+rhythm,trick==2&&clock<danceUntil?0:look,!(trick==2&&clock<danceUntil)&&blink);
        }else if(side<.87){
            Stride.TurnPose(d,c,foot,frontSize*(.93+.05*side),direction,Closet.Current,side);
        }else{
            double sniff=dash?Limit((clock-dashStart-dashLength)/.32,0,1):0;
            double settle=dash?Ease((clock-dashStart-dashLength+.065)/.125):0;
            Stride.Draw(d,c,foot,running?(place==1?size:TravelWidth):returnWidth,direction,running?Cycle:returnStep,
                running?place==1:returnWheel,Closet.Current,Frantic&&dash?.95+.22*Sin(stride*PI*2):Sin(PI*sniff)*(1+.32*Sin(sniff*13)),settle,blink,Frantic&&dash);
        }
        if(elastic>.0001){d.Pop();d.Pop();d.Pop();}
        Closet.Shy=false;
        ExtraArt(d,c,foot+offset,size);
        if(Frantic)HurryArt(d,c,foot,size);
        VisitArt(d,c,foot);
        if(pose=="ice"&&side<.13)IceArt(d,c,foot+offset,size);
        if(pose=="seed"&&side<.13){
            for(int k=0;k<3;k++){
                double u=(clock*1.8+k*.33)%1;
                d.PushOpacity(.9*(1-u));
                Oval(d,"#FFDB90",c+size*(-.168-.07*u+.024*k),foot-size*(.465-.185*u),size*.012,size*.01,Ink,.75);
                d.Pop();
            }
        }
        if(t>=0&&t<1.12){
            for(int i=0;i<6;i++){
                double p=(t-i*.054)/.82;if(p<0||p>=1)continue;
                double sign=i%2==0?1:-1;
                double px=c+sign*size*(.23+.31*p+.05*Sin(6*p+i*3)),py=foot-size*(.52+p*.69+i%3*.056);
                d.PushOpacity(1-p*p);
                double r=size*(.038+.023*(i%3))*Sin(PI*Sqrt(p));
                if(hearts)Heart(d,px,py,r,i%3==0?"#FFA3C1":Pink,sign*17);
                else Star(d,px,py,r,Gold,p*75);d.Pop();
            }
        }
        FindArt(d,c,foot,size);TaskArt(d,c,foot,size);
        Affection(d,c,foot,size);
        if(place!=1&&clock<showUntil&&speech.Length>0&&!drag&&!sneaking){
            double width=Max(85,Min(221,34+speech.Length*13.1));
            double cy=foot-size*(Frantic?1.08:Closet.Current==0?.947:1.044)-30-baitLift;
            if(baiting||toy){
                double center=nut.Top-Top+31;
                if(Abs(nut.Left+31-x)<width/2+18&&Abs(center-cy)<49){
                    cy=center-51;
                    if(cy<19||Top+cy<work.Top+19)return;
                }
            }
            if(Top+cy-18<work.Top)cy=foot-size*.2;
            double cx=Limit(c,work.Left-Left+width/2+1,work.Right-Left-width/2-1);
            double fade=Limit((showUntil-clock)*4,0,1);
            if(fade<.99)d.PushOpacity(fade);
            Bubble(d,speech,cx,cy,width);
            if(fade<.99)d.Pop();
        }
    }
}
internal static class Program {
    [STAThread] public static void Main(){
#if QA
        Proof.Run();
#else
        var args=Environment.GetCommandLineArgs();
        if(args.Length==3&&args[1]=="--apply"&&int.TryParse(args[2],out int parent)){Package.Apply(parent);return;}
        bool first;
        using(var mutex=new Mutex(true,@"Local\DanDanDeskPet.Studio.1",out first))
        using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\DanDanDeskPet.Studio.Reveal")){
            if(!first){wake.Set();return;}
            var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var p=new Pet();
            var wait=ThreadPool.RegisterWaitForSingleObject(wake,(state,timeout)=>app.Dispatcher.BeginInvoke(new Action(p.Recall)),null,-1,false);
            try {
                p.Begin();p.StartUpdates(args);
                if(Environment.GetCommandLineArgs().Contains("--home")&&!Desktop.Full())p.Home(0);
                app.Run();
            } catch(Exception ex) {
                if(!args.Contains("--updated"))MessageBox.Show("启动桌宠时遇到问题。\n"+ex.Message,"蛋蛋鼠桌宠",MessageBoxButton.OK,MessageBoxImage.Error);
                Environment.ExitCode=1;
            } finally {
                wait.Unregister(null);mutex.ReleaseMutex();
            }
        }
#endif
    }
}
