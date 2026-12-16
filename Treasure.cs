using System;
using System.Windows;
using static A;
using static System.Math;
using D=System.Windows.Media.DrawingContext;

internal partial class Pet {
    bool lucky,ledgeRun,clover;
    double depart,walked,lastLucky=-100,findAt=240,greetAt=35,findTime=-100;
    int greeted=-1;
    static void LuckyArt(D d,double time){
        double k=.27+.73*Abs(Cos(4*time));
        Oval(d,"#66FFF29D",31,31,25,25);
        Oval(d,"#D98932",31,32,17*k+1,18,Ink,2);
        Oval(d,Gold,31,30,15*k,16,"#FFEB95",2);
        Star(d,31,30,11*k,Paper);Star(d,47,14,6+1.6*Sin(8*time));Star(d,12,42,4,Paper);
    }
    void StartHunt(){
        walked=0;
        if(clock-lastLucky<45)return;
        lastLucky=clock;lucky=true;depart=clock+.85;
        nut.Show();Say("那边在闪光！",.75);
    }
    void EndHunt(){
        if(lucky)nut.Hide();
        if(ledgeRun){
            returnWidth=TravelWidth;returnStep=stride;
            returnWheel=false;
        }
        lucky=ledgeRun=false;
    }
    void Collect(){
        if(!lucky||quiet||!perched)return;
        EndHunt();
        coins=Min(99999,coins+3);love=Min(Cap,love+1);
        fxStart=clock;hearts=false;Say("在窗口顶捡到私房钱啦！",2.7);
        Save();Refresh();
    }
    void Hunt(double source,double high){
        double goal=Bound((side<0?frame.Right:frame.Left)+side*Size*.54);
        double dist=Abs(goal-source);
        if(lucky){
            nut.Place(goal-31,high-58+Sin(clock*5)*3,work);nut.Refresh();
            if(clock>=depart){
                if(!ledgeRun){ledgeRun=true;dashStart=clock;face=goal<source?-1:1;}
                walked=Min(dist,(clock-depart)*Size*1.85);
                stride=walked/(TravelWidth*Stride.Length/200);
            }
        }
        x=source+Sign(goal-source)*Min(walked,dist);
        if(ledgeRun&&walked>=dist)Collect();
    }
    void Surprise(){
        if(quiet||hidden||Busy||through||panel.IsVisible||down||toy||follow||air||sneaking||pose!="idle"||clock<showUntil)return;
        if(trip&&clock>findAt){
            clover=rng.Next(2)==0;findAt=clock+rng.Next(240,421);findTime=clock;
            coins=Min(99999,coins+2);
            Say(clover?"四叶草带来 2 枚币！":"挖到私房瓜子啦！+2",2.6);Save();
        }else if(!trip&&clock>greetAt&&clock-lastInput>15){
            greetAt=clock+300;
            int hour=DateTime.Now.Hour,part=hour<6?0:hour<11?1:hour<14?2:hour<18?3:hour<22?4:0;
            if(part==greeted)return;
            greeted=part;
            Say(new[]{"夜深啦，早点休息呀","早安，伸个懒腰吧","到饭点啦，吃饱饱","喝口水，看看远处吧","辛苦啦，陪你放松一下"}[part],3);
        }
    }
    void FindArt(D d,double cx,double foot,double size){
        double p=(clock-findTime)/2.6;
        if(p<0||p>1||Busy||InYard)return;
        d.PushOpacity(Min(1,(1-p)*4));
        At(d,cx+size*.53,foot-size*(.5+.16*p),.8,Sin(p*8)*12);
        if(clover){
            Line(d,Green,0,0,5,24,3);
            for(int i=0;i<4;i++){At(d,0,0,1,90*i);Heart(d,0,-10,10,"#66D697");d.Pop();}
            Star(d,0,0,7);
        }else Seed(d,0,0,21,20,true);
        d.Pop();d.Pop();
    }
}
