using System;
using System.Windows;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

internal partial class Pet {
    public Yard yard;
    public bool furnished=>yard!=null && yard.IsVisible;
    public Point DeskPoint=>Pointer();
    public Rect Area=>work;
    public int place=-1,hits;
    int heading=-1;
    double fromX,fromY,arrival,reach,visitTime,lastBeat,roundTime;
    bool bailed,autoBed,autoRestore;
    public bool baiting;
    public bool InYard=>place>=0||heading>=0;
    public int yardScale=100;
    public double Ys=>yardScale/100.0;
    double SeatX(int id)=>yard.Left+Yard.Centers[id]*Ys;
    public void ResizeYard(int sign){
        if(down||yard?.busy==true)return;
        int next=(int)Limit(yardScale+10*Sign(sign),60,160);
        if(next==yardScale)return;
        double center=houseX+Round(Yard.W*Ys)/2,bottom=houseY+Round(Yard.H*Ys);
        if(furnished){center=yard.Left+yard.Width/2;bottom=yard.Top+yard.Height;}
        yardScale=next;
        if(yard!=null)yard.SetSize();
        if(furnished){
            yard.Place(center-yard.Width/2,bottom-yard.Height,work);
            Layout();AlignYard();RememberHome();MoveToPet();yard.Refresh();
        }else if(houseX!=int.MinValue){
            houseX=(int)Round(center-Round(Yard.W*Ys)/2);
            houseY=(int)Round(bottom-Round(Yard.H*Ys));
        }
        panel.Refresh();nest?.Refresh();Refresh();Save();
    }
    double SeatY(int id)=>yard.Top+(id==0?226:id==1?Yard.WheelY+Stride.Track:245)*Ys;
    public void ToggleYard(){
        if(furnished){Pack();return;}
        if(through)ToggleThrough();
        if(asleep||climbing||sneaking||follow||trip||toy){CancelTrip();follow=false;Wake();Fall();}
        if(yard==null)yard=new Yard(this);
        yard.SetSize();
        if(houseX==int.MinValue||!work.Contains(houseX+yard.Width/2,houseY+yard.Height/2)){
            double home=x>work.Left+work.Width*.5?x-Radius-yard.Width-18:x+Radius+18;
            yard.Place(home,work.Bottom-yard.Height,work);
        }else yard.Place(houseX,houseY,work);
        yard.Show();Layout();MoveToPet();yard.Behind();RememberHome();
        Say("拖一颗瓜子出来试试！",3.6);Refresh();
    }
    void Pack(){
        if(yard==null)return;
        RememberHome();yard.Hide();Layout();MoveToPet();
        if(InYard||baiting){CancelTrip();Wake();Fall();MoveToPet();}
        Save();Refresh();
    }
    public void RememberHome(){
        if(furnished){houseX=(int)yard.Left;houseY=(int)yard.Top;}
    }
    public void AlignYard(){
        if(place<0||!furnished)return;
        x=SeatX(place);y=SeatY(place);MoveToPet();Refresh();
    }
    public void Visit(int n){
        if(!furnished||n<0||n>3||down||quiet||game!=null||nest!=null)return;
        if(place==1&&n==1){Beat();return;}
        if(place==n&&n==0){LeaveBed();return;}
        if(n==3){ThrowFromJar(new Point(SeatX(3),yard.Top+152*Ys));return;}
        CancelTrip();Wake();follow=false;air=false;angle=0;vx=vy=0;
        if(pinned){bailed=true;pinX=x;pinY=y;}
        heading=n;Pulse();fromX=x;fromY=y;arrival=clock;
        reach=Limit((new Point(SeatX(n),SeatY(n))-new Point(x,y)).Length/680,.36,1.75);
        showUntil=0;
    }
    double pinX,pinY;
    void LeaveYard(){
        if(!InYard&&!baiting)return;
        autoBed=false;
        if(bailed){x=pinX;y=pinY;bailed=false;}
        heading=place=-1;asleep=manualSleep=false;pose="idle";angle=0;
        baiting=false;showUntil=0;nextTrip=clock+9;
        if(yard!=null)yard.Refresh();
    }
    void LeaveBed(){React("yay","睡得好香！",1.8);}
    double lastBaitMove=-1;
    bool baitPending;
    void FlushBait(){
        if(!baitPending)return;
        double now=watch.Elapsed.TotalSeconds;
        if(now-lastBaitMove<.0025)return;
        lastBaitMove=now;baitPending=false;
        nut.Place(baitX-31,baitY-31,work);
    }
    public void MoveBaitFast(Point at){
        Bait(at);
        if(baiting)FlushBait();
    }
    public void Bait(Point at){
        if(quiet||hidden||ending)return;
        bool start=!baiting;
        if(start){
            CancelTrip();Wake();air=false;follow=false;Fall();baiting=true;
            nextPlea=clock+.3;
        }
        double bx=Limit(at.X,work.Left+31,work.Right-31),by=Limit(at.Y,work.Top+31,work.Bottom-31);
        if(!start&&bx==baitX&&by==baitY)return;
        baitPending=true;baitX=bx;baitY=by;
        if(start){
            lastBaitMove=-1;FlushBait();
            if(IsVisible)nut.Show();
            nut.Refresh();if(!composing)Pulse();
        }
    }
    public void ThrowFromJar(Point at){
        if(quiet||hidden||ending)return;
        CancelTrip();Wake();follow=false;Fall();
        seedStart=Limit(at.X,work.Left+22,work.Right-22);
        seedFromY=Limit(at.Y,work.Top+22,Ground-10);
        seedFloor=pinned?y:Ground;
        double open=x>work.Left+work.Width/2?x-Size*1.42:x+Size*1.42;
        if(furnished&&Abs(yard.Left+yard.Width+Radius+18-x)<Size*2.2&&yard.Left+yard.Width+Radius+22<work.Right)
            open=yard.Left+yard.Width+Radius+18;
        seedEnd=pinned?Bound(x+Sign(seedStart-x)*Size*.35):Bound(open);
        LaunchSeed(.78,108);Say("等我呀！",.85);
    }
    void Beat(){
        if(place!=1||clock-lastBeat<.22)return;
        lastBeat=clock;
        if(yard.lit&&clock-lastWin>.95){
            lastWin=clock;hits++;
            // The cooldown gates a round. Its second and third stars still pay.
            if(hits==1)paidRound=clock-lastWheelPay>=25;
            if(paidRound){
                lastWheelPay=clock;coins=Min(99999,coins+(hits==3?4:1));Save();
            }
            fxStart=clock;hearts=true;
            if(hits==3){FinishRun(true);return;}
        }else if(!yard.lit){lastBeat=clock;fxStart=-50;}
        yard.Refresh();
    }
    public double SecondsLeft=>Limit(10-(clock-roundTime),0,10);
    double lastWin,lastWheelPay=-100;
    bool paidRound;
    void FinishRun(bool win){
        int count=hits;
        React(win?"yay":"idle",win?"三颗星，全接住啦！":count>0?"收集了 "+count+" 颗星！":"差一点，再来一次？",2.6);
        if(win&&Knows(1)){trick=1;danceUntil=clock+2.6;}
        if(count>0)Bond(count,2);
    }
    void VisitStep(double dt){
        if(heading>=0){
            double p=Limit((clock-arrival)/reach,0,1),u=Ease(p);
            int hops=(int)Ceiling(reach/.46);
            x=fromX+(SeatX(heading)-fromX)*u;
            y=Max(work.Top+145,fromY+(SeatY(heading)-fromY)*u-Abs(Sin(p*PI*hops))*45);
            angle=Sign(SeatX(heading)-fromX)*Sin(p*PI*hops)*6;
            if(p>=1){
                place=heading;heading=-1;angle=0;visitTime=clock;AlignYard();
                if(place==0){asleep=manualSleep=true;pose="sleep";if(!autoBed)Bond(1,3);}
                else if(place==2)EatIce(false);
                else{hits=0;lastBeat=lastWin=-100;roundTime=clock;yard.phase=180;}
                yard.Refresh();
            }
        }else if(place==0&&autoBed&&clock-visitTime>=42){LeaveBed();}
        else if(place==2&&clock-visitTime>=4.5){React("yay","冰冰凉凉超满足！",1.8);}
        else if(place==1){
            double elapsed=clock-roundTime;
            yard.phase=(180+elapsed*180)%360;
            angle=0;
            if(elapsed>=10)FinishRun(false);
            yard.Refresh();
        }
        if(heading>=0)MoveToPet();
        if(place==0)RefreshBreathing();else Refresh();
    }
    bool DropAtHome(){
        if(!furnished||pinned)return false;
        int id=yard.Hit(new Point(x-yard.Left,y-Min(Size*.33,55*Ys)-yard.Top));
        if(id<0)return false;
        air=false;Visit(id);return true;
    }
    void VisitArt(D d,double c,double foot){
        if(place==0){At(d,c,foot+18*Ys,Ys);Yard.Quilt(d,yardTheme);d.Pop();}
        if(place==1&&clock-lastBeat<.25&&clock-lastWin>.4){
            At(d,c,foot,Ys);for(int i=-1;i<=1;i+=2)Line(d,"#EC8069",62*i,-83,69*i,-92,3.5);d.Pop();
        }
    }
}
