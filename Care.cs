using System;
using System.Windows;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

internal partial class Pet {
    public int coins=45,fullness=88,mood=88,spirit=92,ownedDress=15,ownedYard=1,yardTheme;
    public readonly int[] bag={2,0,0,1,0};
    public static readonly string[] Goods={"奶油瓜子","冻干草莓","黄金芝士","草莓哈根达斯","元气果冻"};
    public static readonly string[] Themes={"草莓田园窝","霓虹电竞窝","奶油甜品窝"};
    public static readonly int[] Prices={12,22,36,20,26,480,180,160,220};
    static readonly int[] Food={18,26,42,0,10}, Energy={6,14,18,15,38}, Hearts={0,1,2,1,0};
    double hungerTime,moodTime,energyTime;
    int boostTenths;
    bool deluxeIce;
    public bool Boost=>Min(fullness,Min(mood,spirit))>=75;
    public string Mood=>Boost?"元气满满":fullness<30?"肚肚饿了":mood<30?"嘴馋想吃冰":spirit<28?"困困充电":"悠闲自在";
    public bool HasDress(int i)=>i>=0&&i<6&&(ownedDress&(1<<i))!=0;
    public bool HasYard(int i)=>i>=0&&i<3&&(ownedYard&(1<<i))!=0;
    public bool Owned(int id)=>id>=5&&(id<7?HasDress(id-1):HasYard(id-6));
    static int Stat(int n)=>Max(0,Min(100,n));
    // Lines 0..14 belong to v1. A stored zero is a real value, not a missing gift.
    string[] CareLines()=>new[]{"v2",coins.ToString(),fullness.ToString(),mood.ToString(),spirit.ToString(),
        ownedDress.ToString(),ownedYard.ToString(),yardTheme.ToString(),string.Join(",",bag),boostTenths.ToString()};
    void ReadCare(string[] a){
        bool v2=a.Length>15&&a[15]=="v2";
        int ReadInt(int i,int fallback,int max)=>v2&&a.Length>i&&int.TryParse(a[i],out int n)?Max(0,Min(max,n)):fallback;
        coins=ReadInt(16,45,99999);fullness=ReadInt(17,88,100);mood=ReadInt(18,88,100);spirit=ReadInt(19,92,100);
        ownedDress=ReadInt(20,15,63)|15;ownedYard=ReadInt(21,1,7)|1;
        yardTheme=ReadInt(22,0,2);if(!HasYard(yardTheme))yardTheme=0;
        var items=v2&&a.Length>23?a[23].Split(','):new string[0];
        for(int i=0;i<5;i++)bag[i]=i<items.Length&&int.TryParse(items[i],out int n)?Max(0,Min(999,n)):i==0?2:i==3?1:0;
        boostTenths=Balanced(a)?ReadInt(24,0,9):2*ReadInt(24,0,4);
        hungerTime=moodTime=energyTime=0;
    }
    void CareStep(double dt){
        if(quiet||hidden||dt<=0)return;
        hungerTime+=dt;moodTime+=dt;
        int f=(int)(hungerTime/75),c=(int)(moodTime/95);
        hungerTime-=75*f;moodTime-=95*c;
        fullness=Stat(fullness-f);mood=Stat(mood-c);
        energyTime+=dt*(asleep?1.0/5:-1.0/120);
        int delta=(int)energyTime;
        energyTime-=delta;spirit=Stat(spirit+delta);
        if(f+c>0)Save();
    }
    // Carry fractional bonus coins between payouts, including after restart.
    int Earn(int amount){
        int before=coins;
        if(Boost)boostTenths+=amount;
        coins=Min(99999,coins+amount+boostTenths/10);boostTenths%=10;
        return coins-before;
    }
    static int GameFavor(int score)=>score>=55?3:score>=32?2:score>=15?1:0;
    int RainReward(int score){
        int amount=Skilled(Max(1,score/5)+(score>best?5:0));
        best=Max(best,score);
        Bond(GameFavor(score),4);
        Save();return amount;
    }
    public string Buy(int id){
        if(id<0||id>=Prices.Length||quiet)return "暂时不能购买";
        if(Owned(id))return "已经拥有啦";
        if(id<5&&bag[id]>=999)return "这一格已经装满啦";
        if(coins<Prices[id])return "还差 "+(Prices[id]-coins)+" 枚瓜子币";
        coins-=Prices[id];
        if(id<5)bag[id]++;
        else if(id<7)ownedDress|=1<<(id-1);
        else ownedYard|=1<<(id-6);
        Save();
        return id<5?Goods[id]+" ×1 已放入背包":"已解锁，去衣柜·小窝换上吧";
    }
    public void Theme(int n){
        if(!HasYard(n))return;
        yardTheme=n;yard?.Refresh();Refresh();Save();
    }
    public void UseItem(int i){
        if(quiet||i<0||i>=5||bag[i]<=0)return;
        if(i==3){EatIce(true);return;}
        nest?.Close();bag[i]--;
        fullness=Stat(fullness+Food[i]);spirit=Stat(spirit+Energy[i]);
        love=Min(Cap,love+Hearts[i]);if(wish==1)Bond(1,1);
        React(i==0?"seed":"yay",Goods[i]+"，好好吃！",3.1);Save();
    }
    public void EatIce(bool deluxe){
        if(quiet||deluxe&&bag[3]<=0)return;
        nest?.Close();
        if(deluxe){bag[3]--;spirit=Stat(spirit+Energy[3]);love=Min(Cap,love+Hearts[3]);}
        deluxeIce=deluxe;mood=Stat(mood+(deluxe?55:24));CompleteWish(6);
        string line=deluxe?"哈根达斯自由，超幸福！":"今天是草莓哈根达斯！";
        if(place==2){pose="ice";visitTime=clock;Say(line,2.4);}
        else React("ice",line,4.5);
        Save();Refresh();
    }
    void IceArt(D d,double cx,double foot,double size){
        int count=deluxeIce?10:6;
        for(int j=0;j<count;j++){
            double p=(clock*.48+(j/2)*2.0/count+(j%2)*.119)%1;
            double u=cx+(j%2==0?-1:1)*size*(.41+.09*p+.035*Sin(8*p+j)),v=foot-size*(.22+.79*p);
            d.PushOpacity(Sin(PI*p));
            At(d,u,v,size/160,42*p-21);
            if(deluxeIce&&j%3==1)Berry(d,0,0,.73);
            else Star(d,0,0,deluxeIce?7:5,Gold,30*p);
            d.Pop();d.Pop();
        }
    }
}
