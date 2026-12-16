using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

internal sealed class Runner:MiniGame {
    public const int W=610,H=370,FloorY=282,Player=111;
    internal class Token {
        public double x,height;
        public int kind; // seed, gold, magnet, acorn, key, book
        public Token(int type,double px,double h){kind=type;x=px;height=h;}
    }
    public readonly List<Token> items=new List<Token>();
    public double time,rise,stun,magnet,distance;
    public int jumps,style;
    double velocity,spawn,flash;
    int pattern,last;
    bool record;
    readonly Random random=new Random();
    public Runner(int high,int dress):base(W,H){
        Title="仓鼠跑酷";best=high;style=dress;Stride.WarmRun(style);view.Draw=Paint;
        KeyDown+=(s,e)=>{
            if(e.IsRepeat)return;
            if(e.Key==Key.Escape){Close();return;}
            if(e.Key==Key.P&&!done)paused=!paused;
            if(e.Key==Key.Space||e.Key==Key.W||e.Key==Key.Up)Jump();
            Refresh();
        };
        MouseLeftButtonDown+=(s,e)=>{
            pointer=e.GetPosition(view);
            if(In(554,15,40,44)){Close();return;}
            if(In(510,15,42,44)&&!done){paused=!paused;Refresh();return;}
            if(pointer.Y<64){DragMove();return;}
            if(done){if(In(229,220,152,43))Reset();else if(In(245,266,120,31))Close();}
            else Jump();
            Refresh();
        };
        Deactivated+=(s,e)=>{if(!done)paused=true;Refresh();};
        MouseMove+=(s,e)=>Cursor=pointer.Y<63&&pointer.X<505?Cursors.SizeAll:Cursors.Hand;
        Reset();
    }
    public void Reset(){
        score=payout=streak=jumps=pattern=0;time=rise=stun=magnet=distance=velocity=flash=0;
        done=paused=record=false;items.Clear();
        for(int i=0;i<4;i++)items.Add(new Token(i==3?1:0,260+i*45,30+12*Sin(i)));
        items.Add(new Token(3,550,0));items.Add(new Token(2,550,112));
        spawn=1.09;Refresh();
    }
    public void Jump(){
        if(done){Reset();return;}
        if(paused){paused=false;return;}
        if(jumps>=2||stun>0)return;
        velocity=jumps++==0?490:405;
    }
    void Spawn(){
        double start=W+27;
        int obstacle=3+random.Next(3);
        for(int i=0;i<5;i++){
            int type=i==2&&pattern%4==2?2:i==2?1:0;
            items.Add(new Token(type,start+i*44,32+79*Sin(i*PI/4)));
        }
        items.Add(new Token(obstacle,start+88,0));pattern++;
        spawn=1.30+random.NextDouble()*.35;
    }
    public override void Tick(double dt){
        if(paused||done)return;
        while(dt>0&&!done){
            double h=Min(.01,dt);dt-=h;
            time+=h;
            if(time>=30-1e-8){
                done=true;time=30;record=score>best;best=Max(best,score);Reward?.Invoke(score);break;
            }
            stun=Max(0,stun-h);magnet=Max(0,magnet-h);flash=Max(0,flash-h);
            double speed=222+time*2.5,step=speed*h;distance+=step;
            velocity-=1290*h;rise+=velocity*h;
            if(rise<=0){jumps=0;rise=velocity=0;}
            if(rise>117){rise=117;velocity=Min(0,velocity);}
            spawn-=h;if(spawn<=0)Spawn();
            for(int i=items.Count-1;i>=0;i--){
                var it=items[i];it.x-=step;
                double dx=it.x-Player,dy=it.height-rise-36;
                if(it.kind<=1&&magnet>0&&Abs(dx)<195){
                    it.x-=dx*9*h;it.height-=dy*10*h;
                }
                bool hit=it.kind>=3?Abs(dx)<42&&rise<29:dx*dx+dy*dy<46*46;
                if(hit){
                    if(it.kind>=3){if(stun<=0){stun=.65;streak=0;flash=0;}}
                    else{
                        if(it.kind==2)magnet=4;
                        last=it.kind==2?5:it.kind==1?3:1;score+=last;streak++;flash=.38;
                    }
                }
                if(hit||it.x< -30)items.RemoveAt(i);
            }
        }
        Refresh();
    }
    void Meadow(D d){
        d.DrawRectangle(sky,null,new Rect(0,0,W,H));
        Oval(d,"#FFF5B2",469,119,40,40);Oval(d,"#FFE383",469,119,32,32);
        for(int i=0;i<4;i++){
            double u=(i*210+800-distance*.085%840+840)%840-90,v=101+25*Sin(i*8);
            Box(d,"#FFFEED",u-39,v,78,15,8);
            Oval(d,"#FFFEED",u-14,v,15,12);Oval(d,"#FFFEED",u+8,v,20,18);
        }
        for(int row=0;row<2;row++)for(int i=0;i<5;i++){
            double u=(i*217+row*96-distance*(row+1)*.14%1085+1085)%1085-215;
            Oval(d,row==0?"#99CFAD":"#B3DE8F",u,283,170,113-row*39+20*Sin(i*13));
            if(row==1){
                Box(d,"#AD7147",u-5,218,10,38,4,Ink,1.6);
                Oval(d,"#62B68B",u,206,24,37,Ink,2);
                Oval(d,"#8ED997",u-7,193,10,14);
                Oval(d,"#FF9275",u+12,211,5,5,Ink,1.5);
            }
        }
        for(int i=0;i<2;i++)Box(d,"#FFF3D4",0,246+15*i,W,6,2,"#C08D61",1.2);
        for(int j=0;j<14;j++){
            double u=j*50-distance*.71%50;
            Box(d,"#FFF3D4",u,236,11,40,5,"#C08D61",1.5);
        }
        Box(d,"#83CF7A",0,271,W,65,0);
        Box(d,"#E9B474",0,297,W,40,0);
        // Repeat the full two-tuft pattern so flowers do not jump every 40 pixels.
        for(int j=0;j<19;j++){
            double u=j*40-distance%80;
            Oval(d,"#83CF7A",u,296,22,7);
            Line(d,"#FFE0A0",u,314,u+9,312,3);
            Line(d,"#569B64",u+7,289,u+3,285,2);Line(d,"#569B64",u+7,289,u+10,283,2);
            if(j%2==0){Oval(d,Paper,u+22,278,5,5);Oval(d,Gold,u+22,278,2,2);}
        }
    }
    void DrawToken(D d,Token it){
        At(d,it.x,FloorY-it.height,1,it.kind<3?10*Sin(it.x*.03):0);
        switch(it.kind){
            case 0:case 1:Seed(d,0,0,14,24,it.kind==1);if(it.kind==1)Star(d,10,-10,5,Paper);break;
            case 2:
                Oval(d,"#62FFF8BC",0,0,28,28);Oval(d,"#9CFFEF92",0,0,21,21);
                Star(d,0,0,18,Gold,10);Star(d,17,-15,6,Paper);Star(d,-15,13,4,Paper);break;
            case 3:
                Oval(d,"#DE8950",0,-14,14,15,Ink,2.2);Line(d,Ink,0,-26,5,-37,4);
                Box(d,"#986043",-17,-31,34,13,6,Ink,2);Oval(d,"#FFCC84",-6,-14,3,5);break;
            case 4:
                Box(d,"#AD92D1",-18,-32,36,32,6,Ink,2.3);Box(d,"#F3E5FF",-16,-33,32,25,5,Ink,2);
                T(d,"W",0,-20,15);break;
            case 5:
                Box(d,"#EE766B",-20,-17,40,17,4,Ink,2);Box(d,Paper,-15,-13,35,9,2,Ink);
                Box(d,"#78C6DE",-15,-33,38,15,4,Ink,2);Line(d,Paper,-10,-26,10,-26,4);break;
        }
        d.Pop();
    }
    static readonly LinearGradientBrush sky=Frozen(new LinearGradientBrush(Color.FromRgb(157,223,239),Color.FromRgb(255,250,204),90));
    static readonly RectangleGeometry clip=Frozen(new RectangleGeometry(new Rect(10,9,W-20,H-23),22,22));
    public void Paint(D d){
        Card(d,W,H);
        d.PushClip(clip);
        Meadow(d);
        foreach(var it in items)DrawToken(d,it);
        Oval(d,"#393B4834",Player,FloorY+1,38-rise*.14,5);
        double px=Player+(stun>0?4*Sin(stun*64):0),py=FloorY-rise;
        if(magnet>0){
            Oval(d,"#42FFEE78",px,py-38,53,49,"#FFFDC4",3);
            Star(d,px-48,py-57,7);Star(d,px+44,py-13,9);
        }
        At(d,px,py,1,stun>0?Sin(stun*31)*11:-velocity*.018);
        d.PushTransform(new ScaleTransform(1-.045*Sin(PI*rise/117),1+.065*Sin(PI*rise/117)));
        Stride.Draw(d,0,0,87,1,distance/(87*Stride.Length/200),false,style,0,rise>0?.68:0,stun>.42);
        d.Pop();d.Pop();
        if(stun>0){Star(d,px-23,py-89,9,Gold);Star(d,px+12,py-92,6,Paper);}
        if(flash>0)T(d,"+"+last,px+52,py-80,17,Ink);
        Box(d,Paper,23,22,174,33,16);Seed(d,42,39,11,21,true);
        T(d,score.ToString(),60,38,17,Ink,true,-1);T(d,"最佳 "+best,183,38,12,Sub,true,1);
        Box(d,"#E9FBF5",212,22,139,33,16);
        Box(d,"#BADACA",225,35,75,7,4);Box(d,Green,225,35,75*(1-time/30),7,4);
        T(d,Ceiling(30-time)+"s",326,38,13);
        if(magnet>0||streak>1){
            Box(d,"#FFE8A4",362,22,136,33,16);Star(d,380,38,9);
            T(d,magnet>0?"磁铁 "+Ceiling(magnet)+"s · "+streak+" 连":"连击 × "+streak,437,38,12);
        }
        Oval(d,Paper,531,38,14,14);
        if(paused)ShapeAt(d,531,38,"M-4,-7 L7,0 L-4,7Z",Ink);
        else for(int i=-1;i<=1;i+=2)Line(d,Ink,531+3*i,33,531+3*i,43,3);
        CloseIcon(d,574,38,In(554,15,40,44));
        Box(d,Paper,0,325,W,40,0);T(d,"空格 / ↑ / W / 点击跳跃    ·    连按二段跳    ·    P 暂停    ·    Esc 退出",W/2,340,12,Sub);
        if(done||paused){
            Box(d,"#60412A26",0,0,W,H,0);
            Box(d,Paper,154,77,302,224,22,Ink,2);
            T(d,done?(record?"新纪录！":"到达终点！"):"中场休息",305,111,21);
            if(done){
                T(d,score+" 分",305,154,26,Green);T(d,"瓜子币 +"+payout+"   ·   最佳 "+best,305,192,14);
            }else Ham(d,"idle",305,213,85,0,0,0,false,style);
            Box(d,Green,229,220,152,43,20);T(d,done?"再跑一次":"继续跑",305,241,15,Paper);
            T(d,done?"回到桌面":"按 P 继续",305,280,12,Sub);
        }
        d.Pop();
    }
}
