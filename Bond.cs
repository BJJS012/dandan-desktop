using System;
using System.Windows;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;
internal partial class Pet {
    // head, seed, wheel, bed, rain, climbing
    public static readonly string[] Wish={"摸摸我的头","想追一颗瓜子","想玩跑轮","想钻进被窝","一起接瓜子雨","爬上窗看风景","想吃一杯哈根达斯","想玩仓鼠跑酷","想出门探险带礼物"};
    int ChooseWish(int old){
        if(mood<65&&old!=6)return 6;
        if(fullness<60&&old!=1)return 1;
        // Keep the original seed-to-wheel tutorial, vary later choices.
        if(old==1&&memories<4)return 2;
        int n=rng.Next(Wish.Length-1);return n>=old?n+1:n;
    }
    void CompleteWish(int kind){
        if(wish!=kind||quiet)return;
        Earn(3);wish=ChooseWish(kind);memories=Min(99999,memories+1);
        gained=love<Cap?1:0;love+=gained;wishMet=true;gainAt=clock;
    }
    public int wish=1,memories;
    double gainAt=-100;
    int gained;
    bool wishMet;
    readonly double[] lastGift={-100,-100,-100,-100,-100,-100,-100};
    static double Seconds()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()/1000.0;
    static double Cooldown(int k)=>k==2?25:k==4?45:90;
    string RewardTimes()=>string.Join(",",Array.ConvertAll(lastGift,v=>((long)Floor(v)).ToString()));
    void RestoreRewards(string[] a){
        double now=Seconds();bondAt=-100;
        string[] entries=a.Length>14?a[14].Split(','):new string[0];
        for(int i=0;i<lastGift.Length;i++){
            lastGift[i]=-100;
            if(i<entries.Length&&long.TryParse(entries[i],out long ts)&&ts<=now&&ts>=now-90){
                lastGift[i]=ts;bondAt=Max(bondAt,ts);
            }
        }
    }
    public void Bond(int points,int kind=0,bool allowWish=true){
        double now=Seconds();
        if(points<=0||quiet||kind<0||kind>=lastGift.Length)return;
        if(now<bondAt)RestoreRewards(Array.Empty<string>());
        bool fulfills=allowWish&&kind!=6&&kind==wish;
        if(now-lastGift[kind]<Cooldown(kind)||!fulfills&&now-bondAt<10)return;
        wishMet=fulfills;
        lastGift[kind]=now;bondAt=now;
        int old=Rank;
        if(kind==1)Earn(1);
        if(wishMet)Earn(3);
        if(wishMet){points+=1;wish=ChooseWish(kind);memories=Min(99999,memories+1);}
        gained=Min(Cap-love,points);love+=gained;
        gainAt=clock;Save();
        if(old<Rank){
            string msg="解锁了"+(Rank<=5?Tricks[Rank-1]:Titles[Rank])+"！";
            if(nest!=null)nest.Tell(msg);
            else if(game==null)Say(msg,2.6);
        }
    }
    void Affection(D d,double c,double foot,double size){
        double elapsed=clock-gainAt;
        if(gained==0||elapsed>2.35||elapsed<0||drag)return;
        double dy=foot-size*.72-12*Ease(elapsed);
        double dx=c+(x>work.Left+work.Width*.5?-1:1)*Min(Width*.32,size*.49);
        double width=wishMet?86:50;
        dx=Limit(dx,width/2+2,Width-width/2-2);
        d.PushOpacity(Limit((2.35-elapsed)*3,0,1));
        Box(d,"#FFF8E9",dx-width/2,dy-13,width,25,12,Ink,1.5);
        Heart(d,dx-width/2+13,dy,7);
        T(d,(wishMet?"如愿 ":"")+"+"+gained,dx+9,dy,12,"#AD414A");
        d.Pop();
    }
    public void PlayWish(){
        int id=wish;
        if(nest!=null)nest.Close();
        switch(id){
            case 0:CancelTrip();Wake();Fall();Say("来，摸摸我的头",2.5);break;
            case 1:Toss();break;
            case 2:case 3:if(!furnished)ToggleYard();Visit(id==2?1:0);break;
            case 4:StartGame();break;
            case 5:Climb();break;
            case 6:EatIce(false);break;
            case 7:StartGame(true);break;
            case 8:string why=StartTask(6);if(why!=null)Say(why,2.6);break;
        }
    }
}
