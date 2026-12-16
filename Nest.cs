using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using static A;
using static System.Math;
using D=System.Windows.Media.DrawingContext;

internal partial class Nest:Pane {
    public const int W=548,H=432;
    public Pet pet;
    public int tab,hover=-1;
    public double t,until;
    string hint="";
    static readonly string[] Tabs={"养护","杂货铺","打工·探险","衣柜·小窝","好感"};
    static readonly string[] Tones={"#E1F3E6","#EDE6FF","#CFF2DF","#FFF0BE","#FFDFDE","#DBEEFF"};
    static readonly string[] Effects={"饱腹 +18   活力 +6","饱腹 +26   活力 +14   好感 +1","饱腹 +42   活力 +18   好感 +2","心情 +55   活力 +15   好感 +1","活力 +38   饱腹 +10"};
    readonly System.Collections.Generic.Dictionary<int,Rect> zones=new System.Collections.Generic.Dictionary<int,Rect>();
    public Nest(Pet p):base(W,H){
        pet=p;ShowActivated=true;Title="蛋蛋鼠 · 养成中心";view.Draw=Paint;
        MouseMove+=(s,e)=>{
            int h=Hit(e.GetPosition(view));Cursor=h>=0?Cursors.Hand:pointer.Y<54?Cursors.SizeAll:Cursors.Arrow;
            if(hover!=h){hover=h;Refresh();}
        };
        MouseLeave+=(s,e)=>{hover=-1;Refresh();};
        MouseLeftButtonDown+=(s,e)=>{
            Point q=e.GetPosition(view);int id=Hit(q);
            if(id>=0)Act(id);else if(q.Y<54)DragMove();
        };
        KeyDown+=(s,e)=>{
            if(e.Key==Key.Escape)Close();
            else if(e.Key==Key.Left||e.Key==Key.Right)Act((tab+(e.Key==Key.Left?4:1))%5);
            else if(e.Key>=Key.D1&&e.Key<=Key.D5)Act((int)e.Key-(int)Key.D1);
        };
    }
    public int Hit(Point q){
        foreach(var kv in zones)if(kv.Value.Contains(q))return kv.Key;
        return -1;
    }
    public void Tell(string message,double duration=3){hint=message;until=t+duration;Refresh();}
    public void Act(int id){
        if(id==5){Close();return;}
        if(id>=70){JournalAction(id);return;}
        if(id>=0&&id<5){tab=id;until=0;if(tab==2&&pet.Busy)section=pet.task/3;hover=-1;zones.Clear();Refresh();return;}
        if(id==10){pet.PlayWish();return;}
        if(id==11){pet.EatIce(false);return;}
        if(id==12){Close();pet.ToggleYard();return;}
        if(id==14||id==15){pet.ResizeYard(id==14?-1:1);Refresh();return;}
        if(id==13){pet.sneakEnabled=!pet.sneakEnabled;pet.Store();}
        if(id>=20&&id<25){
            if(pet.bag[id-20]==0){Act(1);Tell("先买一份"+Pet.Goods[id-20]+"吧");}
            else pet.UseItem(id-20);
            return;
        }
        if(id>=30&&id<39)Tell(pet.Buy(id-30));
        if(id>=40&&id<46){
            if(pet.HasDress(id-40)){pet.Dress(id-40);Tell("穿上了"+Closet.Names[id-40]);}
            else{Act(1);Tell("可在这里解锁"+Closet.Names[id-40]);}
        }
        if(id>=50&&id<53){
            if(pet.HasYard(id-50)){pet.Theme(id-50);Tell("换成了"+Pet.Themes[id-50]);}
            else{Act(1);Tell("可在这里解锁"+Pet.Themes[id-50]);}
        }
        if(id>=60&&id<65){
            int i=id-60;
            if(!pet.Knows(i))Tell("再攒 "+(Pet.Need[i]-pet.love)+" 点就能解锁"+Pet.Tricks[i]);
            else{Close();pet.Trick(i);return;}
        }
        Refresh();
    }
    public void Step(double dt){
        double previous=t;t+=dt;
        if(tab==0||tab==3||tab==2&&pet.Busy||previous<until&&t>=until||
            paintedCoins!=pet.coins||paintedLove!=pet.love||paintedTask!=pet.task)Refresh();
    }
    int paintedCoins,paintedLove,paintedTask;
    void Area(D d,int id,double x,double y,double w,double h,string fill,bool selected=false,int radius=13){
        zones[id]=new Rect(x,y,w,h);
        Box(d,fill,x,y,w,h,radius,selected?Green:hover==id?"#73AE95":null,selected?2:1.4);
    }
    void Button(D d,int id,string label,double x,double y,double w,double h,bool yes=true){
        Area(d,id,x,y,w,h,yes?(hover==id?"#20533E":Green):"#F3EDE2",false,14);
        T(d,label,x+w/2,y+h/2,12,yes?Paper:Ink);
    }
    void Note(D d,string fallback){
        T(d,t<until?hint:fallback,274,399,12,t<until?Green:Sub,t<until);
    }
    public void Paint(D d){
        paintedCoins=pet.coins;paintedLove=pet.love;paintedTask=pet.task;
        zones.Clear();Card(d,W,H);
        Leaf(d,40,45,.69,-12);T(d,"蛋蛋的日常",61,35,17,Ink,true,-1);
        Box(d,"#FFF0C2",225,21,144,28,14);
        Oval(d,Gold,241,35,9,9,"#B47925",1.5);Star(d,241,35,5,Paper);
        T(d,"瓜子币  "+pet.coins,257,35,12,Ink,true,-1);
        Box(d,"#FFE5E3",376,21,108,28,14);Heart(d,392,35,8);
        T(d,"好感  "+pet.love,406,35,12,Ink,true,-1);
        zones[5]=new Rect(493,18,34,34);CloseIcon(d,510,35,hover==5);
        int[] widths={78,89,115,115,79};
        int x=24;
        for(int i=0;i<5;i++){
            Area(d,i,x,57,widths[i],32,tab==i?Green:hover==i?Mint:"#F2EDE2",false,16);
            T(d,Tabs[i],x+widths[i]*.5,73,13,tab==i?Paper:Ink);
            x+=widths[i]+6;
        }
        switch(tab){
            case 0:Care(d);break;
            case 1:Shop(d);break;
            case 2:Journal(d);break;
            case 3:Wardrobe(d);break;
            case 4:Friends(d);break;
        }
    }
    void Item(D d,int i,double x,double y,double size){
        At(d,x,y,size);
        if(i==0){Seed(d,0,0,17,26,true);Star(d,-11,-9,5,Paper);}
        if(i==1){
            Shape(d,"#FF7778","M-14,-1 Q-16,-15 0,-10 Q17,-16 14,0 Q0,33 -14,-1Z",Ink,2);
            Leaf(d,0,-6,.54,-6);for(int j=-1;j<=1;j++)Oval(d,Paper,j*6,2-Abs(j)*3,1.3,2);
        }
        if(i==2){
            Shape(d,Gold,"M-17,0 L5,-13 L17,-5 V11 H-17Z",Ink,2);
            Shape(d,"#FFED95","M-17,0 L5,-13 L17,-5Z",Ink,1.5);
            Oval(d,"#D69331",-9,5,3,3);Oval(d,"#D69331",7,3,4,4);
        }
        if(i==3)Ice(d,0,0,.92);
        if(i==4){
            Shape(d,"#78DEBF","M-14,10 L-10,-9 Q0,-16 10,-9 L14,10 Q0,15 -14,10Z",Ink,2);
            Line(d,Ink,-17,12,17,12,3);Heart(d,0,1,6,Paper);
        }
        d.Pop();
    }
    void WishBar(D d,double y){
        Area(d,10,24,y,500,43,"#FFF0CA");Star(d,46,y+21,11);
        T(d,"心愿   "+Pet.Wish[pet.wish],67,y+21,13,Ink,true,-1);
        T(d,"+3 瓜子币",388,y+21,12,"#99551C",true,1);
        Box(d,Green,407,y+7,107,29,14);T(d,"去完成",460,y+21,12,Paper);
    }
    void Care(D d){
        Box(d,"#E2F4E9",24,101,500,112,17);
        Ham(d,"idle",81,205,97,0,.012*Sin(t*3));
        T(d,pet.Mood,140,131,16,Green,true,-1);
        T(d,pet.Boost?"瓜子币 +10%":"照顾一下我吧",140,156,12,Sub,false,-1);
        T(d,"三项满 75 有加成",140,180,10.8,Sub,false,-1);
        int[] stats={pet.fullness,pet.mood,pet.spirit};
        for(int i=0;i<3;i++){
            int y=128+i*29;
            T(d,new[]{"饱腹","心情","活力"}[i],283,y,12);
            Box(d,Paper,310,y-5,153,10,5);
            Box(d,new[]{"#F9AC51","#4DBCA0","#A18CE3"}[i],310,y-5,153*stats[i]/100,10,5);
            T(d,stats[i].ToString(),504,y,12,Ink,true,1);
        }
        WishBar(d,222);
        T(d,"随身背包",26,286,14,Ink,true,-1);
        Button(d,11,"尝口哈根达斯  ·  免费",347,272,176,27);
        for(int i=0;i<5;i++){
            int x=24+i*101;
            Area(d,20+i,x,305,96,74,Tones[(i+1)%6]);
            Item(d,i,x+33,329,.9);T(d,"×"+pet.bag[i],x+88,330,11,Ink,true,1);
            T(d,Pet.Goods[i],x+48,361,12);
        }
        Note(d,hover>=20&&hover<25?Effects[hover-20]:"点道具直接使用，空格子可以去补货");
    }
    void Shop(D d){
        for(int i=0;i<5;i++){
            int y=100+i*39;
            Area(d,30+i,24,y,500,36,i%2==0?"#F5F0E7":"#FCF7EC",false,10);
            Item(d,i,47,y+18,.73);T(d,Pet.Goods[i],70,y+18,12,Ink,true,-1);
            T(d,Effects[i],168,y+18,11.2,Sub,false,-1);
            Box(d,"#FFE7A1",420,y+5,96,26,13);T(d,Pet.Prices[i]+" 币 · 买入",468,y+18,12);
        }
        for(int i=0;i<4;i++){
            int x=24+126*i;bool own=pet.Owned(5+i);
            Area(d,35+i,x,302,121,78,i==0?"#FFF0CC":Tones[(i+4)%6]);
            if(i==0)Box(d,"#00FFFFFF",x+1,303,119,76,14,"#DB9A39",2);
            if(i<2)Ham(d,"idle",x+25,359,46,0,0,0,false,i+4);
            else HomeIcon(d,x+25,338,i-1);
            T(d,i<2?Closet.Names[i+4]:Pet.Themes[i-1],x+81,324,11.5);
            Box(d,own?Paper:Green,x+48,341,67,24,12);
            T(d,own?"已拥有":Pet.Prices[i+5]+" 币",x+81,353,12,own?Green:Paper);
        }
        Note(d,"零食和冰淇淋放入背包，服装与小窝永久拥有");
    }
    void HomeIcon(D d,double x,double y,int theme){
        At(d,x,y);
        Box(d,theme==1?"#4F526A":"#F3BB68",-15,-7,30,20,5,Ink,2);
        Shape(d,theme==1?"#ED535E":"#FFE4AA","M-20,-5 L0,-20 L20,-5Z",Ink,2);
        Star(d,0,1,8,theme==1?"#74E9F5":Paper);d.Pop();
    }
    void Wardrobe(D d){
        for(int i=0;i<6;i++){
            int x=24+84*i;bool selected=Closet.Current==i;
            Area(d,40+i,x,105,79,152,i==4?"#FFF0CC":Tones[i],selected);
            if(i==4)Box(d,"#00FFFFFF",x+1,106,77,150,14,"#DB9A39",2);
            Ham(d,"idle",x+39,192,78,0,selected?.015*Sin(t*4):0,0,false,i);
            T(d,Closet.Names[i],x+39,209,12);
            Box(d,selected?Green:Paper,x+7,224,65,24,12);
            T(d,selected?"穿着呢":pet.HasDress(i)?"换上":Pet.Prices[i+1]+" 币解锁",x+39,236,11,selected?Paper:Ink);
        }
        T(d,"我的小窝",27,285,15,Ink,true,-1);
        T(d,"小窝大小",180,285,12,Sub);
        Button(d,14,"−",222,271,28,28,false);
        T(d,pet.yardScale+"%",279,285,13);
        Button(d,15,"+",308,271,28,28,false);
        Button(d,12,pet.furnished?"收起小窝":"展开小窝",397,270,126,30);
        for(int i=0;i<3;i++){
            int x=24+i*168;bool yes=pet.yardTheme==i;
            Area(d,50+i,x,314,163,64,Tones[i==0?4:i==1?5:3],yes,21);
            HomeIcon(d,x+32,347,i);
            T(d,Pet.Themes[i],x+99,334,13);
            T(d,yes?"使用中":pet.HasYard(i)?"切换":Pet.Prices[6+i]+" 币解锁",x+99,356,12,Green);
        }
        Note(d,"点击已拥有的装扮即可切换，锁定款可去杂货铺解锁");
    }
    void Friends(D d){
        int level=pet.Rank;bool max=level==Pet.Goals.Length;
        Box(d,"#FFE5DE",24,101,500,86,17);
        Ham(d,"heart",75,181,80);
        T(d,Pet.Titles[level],135,124,16,Ink,true,-1);
        T(d,pet.love+" / 9999",502,124,13,Ink,true,1);
        Box(d,Paper,135,143,367,10,5);
        Box(d,Pink,135,143,367*(max?1:Limit((double)pet.love/Pet.Goals[level],0,1)),10,5);
        T(d,max?"好感已满，心愿仍会记录":"下一等级 "+Pet.Goals[level]+" 点  ·  还差 "+(Pet.Goals[level]-pet.love)+" 点",135,169,12,Sub,false,-1);
        WishBar(d,195);
        for(int i=0;i<5;i++){
            int x=24+i*101;bool yes=pet.Knows(i);
            Area(d,60+i,x,248,96,89,yes?"#FFF0D0":"#F2EEE9");
            double cx=x+48;
            if(i==0)Heart(d,cx,271,12);
            if(i==1)Leaf(d,cx,281,.81,8);
            if(i==2)Star(d,cx,271,12);
            if(i==3){Oval(d,Pink,cx,277,10,7,Ink);for(int j=-1;j<=1;j++)Oval(d,Pink,cx+j*10,263+Abs(j)*3,3,4,Ink);}
            if(i==4){Heart(d,cx-6,271,10);Star(d,cx+9,264,8);Star(d,cx+8,280,5,Mint);}
            T(d,Pet.Tricks[i],cx,300,12.5);
            T(d,yes?"表演一下":Pet.Need[i]+" 点解锁",cx,320,11,yes?Green:Sub);
        }
        T(d,"已完成 "+pet.memories+" 个心愿",27,364,13,Ink,true,-1);
        Area(d,13,372,349,151,30,"#F2EEE6");
        T(d,"偷吃瓜子",420,364,12);
        Box(d,pet.sneakEnabled?Green:"#C9BBAE",469,354,40,20,10);
        Oval(d,Paper,pet.sneakEnabled?498:480,364,7,7);
        Note(d,"摸头、陪玩和完成心愿都能增加好感");
    }
}
