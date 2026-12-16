using System;
using System.Linq;
using System.Windows;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

internal partial class Pet {
    public static readonly string[] Tasks={"剥瓜子工坊","跑轮发电站","直播应援助理","灵敏特训","才艺进修","寻宝嗅觉","外出探险"};
    public static readonly string[] Cards={"窗台日落","键盘山脉","冰箱极地","猎杀奖杯台","蒲公英之旅","午夜芝士堡","樱花跑轮园","星空露营夜"};
    public static readonly int[] Times={90,150,240,60,60,60,120},Hunger={10,14,16,0,0,0,12},Power={12,15,18,10,10,10,10};
    public static readonly int[] Wage={10,18,32},Favor={1,2,3};
    static readonly string[] Signs={"剥瓜子中","发电中","应援中","特训中","练习中","寻宝课","探险中"};
    public int studyLevel,postcards,bestRun,task=-1;
    public bool tomato;
    public double remaining;
    public const int Tuition=25;
    int paidFee;
    static bool Balanced(string[] a)=>a.Length>34&&a[34]=="C1";
    double checkpoint;
    public bool Busy=>task>=0;
    public bool Focusing=>Busy&&task<3&&tomato;
    public int Duration=>!Busy?0:Focusing?1500:Times[task];
    public string SignText=>!Busy?"":(Focusing?"专注中":Signs[task])+" · "+Minute(remaining);
    public static string Minute(double t){int n=(int)Ceiling(Max(0,t));return (n/60).ToString("00")+":"+(n%60).ToString("00");}
    public int Collected=>Enumerable.Range(0,8).Count(i=>(postcards&(1<<i))!=0);
    string[] ErrandLines()=>new[]{"B1",studyLevel.ToString(),postcards.ToString(),bestRun.ToString(),
        task.ToString(),((int)Ceiling(remaining*1000)).ToString(),tomato?"1":"0","0",yardScale.ToString(),"C1",paidFee.ToString()};
    void ReadErrand(string[] a){
        int Field(int i,int max,int fallback=0)=>a.Length>i&&a[15]=="v2"&&a[25]=="B1"&&int.TryParse(a[i],out int n)&&n>=0&&n<=max?n:fallback;
        studyLevel=Field(26,6);postcards=Field(27,255);bestRun=Field(28,999999);
        task=Field(29,6,-1);tomato=Field(31,1)==1;// Slot 32 is retired. Keep the cost of a pending legacy course for exact cancellation.
        paidFee=task>=3&&task<=5?(Balanced(a)?Field(35,Tuition,Tuition):12):0;
        int savedSize=Field(33,160,100);
        yardScale=savedSize>=60&&savedSize%10==0?savedSize:100;
        remaining=Field(30,Duration*1000)/1000.0;
        if(remaining<=0||task>=3&&task<=5&&studyLevel==6||task>=0&&task<3&&task*2>studyLevel){task=-1;remaining=0;}
        if(!Busy)paidFee=0;
        checkpoint=0;
    }
    int Skilled(int amount)=>Earn((amount*(20+Min(6,studyLevel))+10)/20);
    int RunReward(int score){
        int won=Skilled(Max(1,score/5)+(score>bestRun?6:0));
        bestRun=Max(score,bestRun);Bond(GameFavor(score),4,false);
        if(score>0)CompleteWish(7);Save();return won;
    }
    public string StartTask(int id){
        if(quiet||hidden||game!=null||id<0||id>6)return "稍后再试吧";
        if(Busy)return "先完成或取消当前任务吧";
        bool course=id>=3&&id<6;
        if(id<3&&studyLevel<2*id)return "学堂 Lv."+2*id+" 解锁";
        if(course&&studyLevel>=6)return "已经毕业啦！";
        if(course&&coins<Tuition)return "上课需要 "+Tuition+" 枚瓜子币";
        if(fullness<Hunger[id])return "先吃点零食吧";
        if(spirit<Power[id])return "活力不足，先休息一下吧";
        paidFee=course?Tuition:0;coins-=paidFee;
        fullness-=Hunger[id];spirit-=Power[id];
        CancelTrip();Wake();follow=false;Fall();
        task=id;remaining=Duration;checkpoint=0;fxStart=gainAt=-100;
        nest?.Close();panel.Hide();
        if(id==6)Say("出门寻宝啦，等我带礼物回来！",2.6);
        Save();Refresh();return null;
    }
    public void CancelTask(){
        if(!Busy||quiet)return;
        fullness=Stat(fullness+Hunger[task]);spirit=Stat(spirit+Power[task]);
        coins=Min(99999,coins+paidFee);paidFee=0;
        task=-1;remaining=0;showUntil=0;Save();Refresh();
    }
    string TravelGift(){
        int[] free=Enumerable.Range(0,8).Where(i=>(postcards&(1<<i))==0).ToArray();
        bool complete=free.Length==0;
        string snack="";
        if(complete||rng.Next(2)==0){
            int[] space=new[]{0,1,2,4}.Where(i=>bag[i]<999).ToArray();
            if(space.Length>0){
                int gift=space[rng.Next(space.Length)];bag[gift]++;
                snack=" · "+Goods[gift];
            }else snack=" · 背包已满";
        }
        int before=coins;
        coins=Min(99999,coins+rng.Next(6,15)+(complete?6:0));
        int pay=coins-before;
        string souvenir="纪念币";
        if(free.Length>0){
            int id=free[rng.Next(free.Length)];postcards|=1<<id;souvenir=Cards[id];
        }
        CompleteWish(8);
        return souvenir+snack+" · +"+pay+" 币";
    }
    void ErrandStep(double dt){
        if(!Busy||quiet||hidden||dt<=0)return;
        remaining-=dt;checkpoint+=dt;
        if(remaining>0){
            if(checkpoint>=15){Save();checkpoint=0;}
            if(nest!=null)Refresh();
            return;
        }
        int id=task;bool focus=Focusing;paidFee=0;task=-1;remaining=0;
        string message;
        if(id<3){
            int amount=Skilled(Wage[id]*(focus?3:1)),points=focus?5:Favor[id];
            love=Min(Cap,love+points);message="赚了 "+amount+" 币 · 好感 +"+points;
        }else if(id<6){
            studyLevel=Min(6,studyLevel+1);message="学堂 Lv."+studyLevel+" · 收益 +"+studyLevel*5+"%";
        }else message=TravelGift();
        Save();lastInput=clock;nextTrip=clock+8;
        if(nest!=null)nest.Tell(message,5);
        else if(game==null)Say(message,4);
        Refresh();
    }
    void TaskArt(D d,double c,double foot,double size){
        if(!Busy||drag||InYard||climbing)return;
        if(task==6&&pose=="idle"&&!dash){
            At(d,c+size*.356,foot-size*.302,size/164,6*Sin(clock*5));
            Box(d,"#D5914D",-13,-21,27,36,9,Ink,2);
            Box(d,"#FFCC73",-14,-20,29,15,6,Ink,2);Star(d,0,-8,5,Paper);d.Pop();
            if(Duration-remaining<2.6){
                At(d,c-size*.365,foot-size*.48,size/164,-9+8*Sin(clock*11));
                for(int i=0;i<3;i++)Line(d,"#B86244",-12-i*2,-i*6,-20-i*3,-i*8,2);
                d.Pop();
            }
        }
        if(clock<showUntil)return;
        double cy=foot-size*1.09-21;
        if(Top+cy-15<work.Top)cy=foot-18;
        double cx=Limit(c,work.Left-Left+72,work.Right-Left-72);
        Box(d,Paper,cx-69,cy-15,138,32,14,Ink,1.6);
        if(task==6)Star(d,cx-53,cy-2,7);else Seed(d,cx-53,cy-2,8,20,true);
        T(d,SignText,cx+9,cy-3,12);
        Box(d,"#EFE3CE",cx-53,cy+7,106,4,2);
        Box(d,Green,cx-53,cy+7,106*(1-remaining/Duration),4,2);
    }
}
