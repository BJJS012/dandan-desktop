using System;
using System.Windows;
using System.Windows.Media;
using static A;
using static System.Math;
using D=System.Windows.Media.DrawingContext;

internal partial class Nest {
    int section,detail=-1;
    static readonly string[] Diary={"偷藏一颗橘子太阳。","从 W 键跳到云端！","冰块像一座小雪山。","金杯能装好多瓜子。","搭绒伞去追风。","芝士比月亮还圆。","风吹来一圈花瓣。","想和你一起数星星。"};
    void JournalAction(int id){
        if(tab!=2)return;
        until=0;hover=-1;zones.Clear();
        if(id>=70&&id<=72){section=id-70;detail=-1;}
        else if(id==73&&!pet.Busy){pet.tomato=!pet.tomato;pet.Store();}
        else if(id==74&&pet.Busy){pet.CancelTask();Tell("已收回，入场消耗已退还");}
        else if(id>=80&&id<=86){
            string why=pet.StartTask(id-80);if(why==null)return;
            Tell(why);
        }
        else if(id>=90&&id<98)detail=id-90;
        else if(id==99)detail=-1;
        Refresh();
    }
    void Journal(D d){
        for(int i=0;i<3;i++){
            double x=24+i*119,w=i==2?139:111;
            Area(d,70+i,x,100,w,29,section==i?Mint:"#F4EFE7",section==i,14);
            T(d,new[]{"打工","学堂","探险·明信片"}[i],x+w/2,114,12.5,section==i?Green:Ink);
        }
        T(d,"学堂 Lv."+pet.studyLevel,520,114,13,Green,true,1);
        if(pet.Busy){
            Box(d,"#FFF0CB",24,138,500,43,13);
            T(d,pet.SignText,38,159,12,Ink,true,-1);
            Box(d,Paper,193,155,195,8,4);
            Box(d,Green,193,155,195*(1-pet.remaining/pet.Duration),8,4);
            Button(d,74,pet.task==6?"提前叫回":"取消任务",405,145,108,29);
        }else if(section==2){
            T(d,"旅行 "+pet.Collected+" / 8",26,159,14,Ink,true,-1);
            T(d,Pet.Times[6]+" 秒  ·  饱腹 −12  活力 −10",152,159,12,Sub,false,-1);
            Button(d,86,"出门探险",399,143,125,31);
        }else{
            Box(d,"#FFF0CB",24,138,500,43,13);
            if(section==0){
                T(d,pet.tomato?"专注完成享 3 倍工钱和 5 好感":"普通班次  ·  学堂加成 +"+pet.studyLevel*5+"%",38,159,12,Ink,true,-1);
                Area(d,73,348,144,169,31,Paper);
                T(d,"番茄钟 25m",407,159,12);
                Box(d,pet.tomato?Green:"#D7C9B9",464,150,41,19,10);
                Oval(d,Paper,pet.tomato?495:474,159.5,7,7);
            }else T(d,"每节 60 秒  ·  打工和微游戏收益 +5%/级 · 最高 +30%",274,159,12);
        }
        if(section==2){
            if(detail>=0)LargeCard(d,detail);
            else for(int i=0;i<8;i++){
                int x=24+i%4*126,y=189+i/4*99;
                bool unlocked=(pet.postcards&(1<<i))!=0;
                Area(d,90+i,x,y,121,94,"#F4EBDC",false,9);
                At(d,x+4,y+4);Scene(d,i,unlocked);d.Pop();
                T(d,Pet.Cards[i],x+60,y+67,11.5);
                T(d,unlocked?Diary[i]:"等待寄回",x+60,y+83,10.2,unlocked?Sub:"#927D71",false);
            }
        }else for(int j=0;j<3;j++){
            int id=j+section*3,y=190+j*66;
            bool locked=section==0?pet.studyLevel<j*2:pet.studyLevel==6;
            bool focus=pet.Busy?pet.Focusing:pet.tomato;
            string title=Pet.Tasks[id];
            Box(d,Tones[(id+1)%6],24,y,500,60,15);
            Ham(d,new[]{"seed","yay","heart","shock","idle","ice"}[id],57,y+54,48,0,0,0,false,0);
            T(d,title,91,y+18,13.5,Ink,true,-1);
            T(d,section==1?Pet.Times[id]+" 秒   ·   "+Pet.Tuition+" 币   ·   活力 −10":(focus?"25 分钟":Pet.Times[id]+" 秒")+"   ·   饱腹 −"+Pet.Hunger[id]+"   活力 −"+Pet.Power[id],91,y+41,11.5,Sub,false,-1);
            T(d,section==0?"+"+Pet.Wage[id]*(focus?3:1)+" 币":"等级 +1",337,y+18,13,Green);
            T(d,section==0?"好感 +"+(focus?5:Pet.Favor[id]):"收益 +5%",337,y+41,11.5,Sub);
            string act=locked?(section==0?"Lv."+j*2+" 解锁":"已毕业"):pet.Busy?pet.task==id?"进行中":"等待中":section==0?"接单":"上课";
            if(!pet.Busy&&!locked)Button(d,80+id,act,407,y+15,104,30);
            else{Box(d,"#BDFFFFFF",407,y+15,104,30,15);T(d,act,459,y+30,12,Sub);}
        }
        Note(d,pet.Busy?"避让时暂停，提前结束退回消耗，不发奖励":section==2?"带回 6–14 币，零食概率 50%，集齐后额外 +6 币并必得零食":section==1?"三门课自由选修，满 6 级毕业":"显示基础工钱，结算时另算学堂与元气加成");
    }
    void LargeCard(D d,int i){
        bool have=(pet.postcards&(1<<i))!=0;
        Box(d,"#F4EBDD",24,190,500,191,17);
        At(d,34,214,2.55);Scene(d,i,have);d.Pop();
        T(d,Pet.Cards[i],421,230,18);
        T(d,have?Diary[i]:"这张还在路上",421,268,13,Sub,false);
        Button(d,99,"回到图鉴",358,311,128,31);
    }
    static void Scene(D d,int i,bool have){
        string[] sky={"#FFA68B","#A9D9ED","#BDEBF7","#E9A459","#B9E8E4","#54477D","#FFCCDD","#383B6D"};
        string[] ground={"#FDD699","#829BC4","#FFFFFF","#C75D5E","#91D595","#A891C8","#97CDAB","#537088"};
        d.PushClip(new RectangleGeometry(new Rect(0,0,113,55),7,7));
        if(!have)d.PushOpacity(.38);
        Box(d,sky[i],0,0,113,55,0);
        Oval(d,ground[i],57,60,88,24);
        if(i==0){
            Oval(d,"#FFE794",43,25,15,15);Box(d,"#C97560",0,43,113,6,1);
            Line(d,Paper,20,0,20,43,3);Line(d,Paper,0,12,113,12,2);
            Box(d,"#AB5544",7,33,15,12,3,Ink,1);Leaf(d,14,33,.51,10);
        }else if(i==1){
            for(int j=0;j<4;j++){
                int y=26+Abs(1-j)*8;
                Box(d,"#8892C4",j*23+2,y,22,25,4,Ink);
                Box(d,Paper,j*23+2,y,22,15,4,Ink);T(d,"WASD"[j].ToString(),j*23+13,y+7,9);
            }
        }else if(i==2){
            Shape(d,"#6AC0EF","M-3,42 L29,6 L56,42 L71,18 L94,43Z",Ink,1.4);
            Shape(d,Paper,"M14,24 L29,6 L43,24 L30,19 L23,24Z");
            Star(d,53,13,7,Paper);Box(d,"#CAF4FF",3,36,21,14,3,Ink);
        }else if(i==3){
            for(int j=0;j<3;j++)Box(d,"#A94E46",10+j*29,39-8*(j%2),28,24,2,Ink);
            for(int s=-1;s<=1;s+=2)Oval(d,Gold,52+13*s,16,6,6,Ink);
            Shape(d,Gold,"M39,9 H65 Q63,26 54,25 L58,31 H46 L50,25 Q41,25 39,9Z",Ink,1.6);
            Star(d,52,16,5,Paper);
        }else if(i==4){
            for(int j=0;j<3;j++){
                int x=13+22*j,y=15+(j%2)*12;
                Line(d,Green,x,y,x+6,55,1.5);Oval(d,Paper,x,y,10,10);
                for(int k=0;k<9;k++)Oval(d,Paper,x+9*Cos(k*.7),y+9*Sin(k*.7),3,3);
                Oval(d,Gold,x,y,4,4);
            }
        }else if(i==5){
            Moon(d,19,13,.46);
            Box(d,"#ED9F44",19,34,39,12,6,Ink);Box(d,"#794634",18,26,41,12,6,Ink);
            Shape(d,Gold,"M17,25 L64,25 L48,36 L39,31 L21,35Z",Ink,1);
            Box(d,"#FFC770",18,13,42,15,8,Ink);
            for(int j=0;j<3;j++)Oval(d,Paper,28+j*10,19,2,1);
        }else if(i==6){
            Oval(d,Paper,34,28,21,21,Ink,2);Oval(d,"#FFB5CC",34,28,17,17,Ink);
            for(int j=0;j<6;j++)Line(d,Paper,34,28,34+16*Cos(j*PI/3),28+16*Sin(j*PI/3),2);
            Heart(d,34,28,7);for(int j=0;j<5;j++)Oval(d,Paper,8+12*j,7+Sin(j*3)*4,4,3);
        }else{
            Moon(d,18,14,.62);
            Shape(d,"#F8AB54","M15,44 L36,16 L59,44Z",Ink,1.5);
            Shape(d,"#905260","M28,44 L36,27 L43,44Z");
            Star(d,53,12,5,Paper);Star(d,68,8,3,Gold);
        }
        Ham(d,"idle",78,54,35,0,0,0,false,0);
        if(!have)d.Pop();
        At(d,98,14,1,-13);
        Oval(d,have?"#FFF6DD":"#F6F1E9",0,0,12,12,have?"#AD5448":Sub,1.3);
        T(d,have?"已寄":"未寄",0,0,9,have?"#A64B41":Sub);d.Pop();d.Pop();
    }
}
