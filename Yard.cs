using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

// Furniture lives beneath the real desktop pet. Only painted pixels take input.
internal sealed class Yard:Pane {
    public const int W=656,H=268,WheelY=145;
    public static readonly int[] Centers={108,298,462,592};
    readonly Pet pet;
    int hover=-1,pressed=-1;
    Point origin,start,pending;
    bool moving;
    public void SetSize(){Width=Round(W*pet.Ys);Height=Round(H*pet.Ys);}
    public void FlushMove(){
        if(!moving)return;
        moving=false;
        var delta=pending-origin;
        Place(start.X+delta.X,start.Y+delta.Y,pet.Area);pet.AlignYard();
    }
    bool moved;
    public bool busy=>pressed>=0;
    public double phase;
    public bool lit=>Abs(phase-360*Round(phase/360))<=40;
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    public void Behind(){
        if(!IsVisible||!pet.IsVisible)return;
        SetWindowPos(new WindowInteropHelper(this).Handle,new WindowInteropHelper(pet).Handle,0,0,0,0,0x13);
    }
    public Yard(Pet owner):base(W,H){
        pet=owner;Title="蛋蛋鼠的小窝";view.Draw=Paint;
        SourceInitialized+=(s,e)=>HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(NoActivate);
        MouseMove+=(s,e)=>{
            if(busy){
                var q=pet.DeskPoint;Vector diff=q-origin;
                if(diff.Length>5)moved=true;
                if(!moved)return;
                if(pressed==3){pet.MoveBaitFast(q);return;}
                pending=q;moving=true;pet.Pulse();
            }else{
                int i=Hit(e.GetPosition(view));
                if(i!=hover){hover=i;Refresh();}
                Cursor=i>=0?Cursors.Hand:Cursors.Arrow;
            }
        };
        MouseLeave+=(s,e)=>{if(!busy&&hover>=0){hover=-1;Refresh();}};
        MouseLeftButtonDown+=(s,e)=>{
            if(pet.nest!=null)pet.nest.Close();pet.panel.Hide();pressed=Hit(e.GetPosition(view));if(!busy)return;
            if(hover>=0){hover=-1;Refresh();}
            origin=pet.DeskPoint;start=new Point(Left,Top);moved=false;CaptureMouse();pet.Pulse();
        };
        MouseLeftButtonUp+=(s,e)=>{
            if(!busy)return;
            FlushMove();int id=pressed;pressed=-1;ReleaseMouseCapture();
            if(!moved)pet.Visit(id);
            else if(id==3)pet.DropSeed(pet.DeskPoint);
            else{pet.RememberHome();pet.Store();}
        };
        MouseWheel+=(s,e)=>Scroll(e.Delta);
        LostMouseCapture+=(s,e)=>{moving=false;if(pressed==3&&moved)pet.DropSeed(pet.DeskPoint);pressed=-1;};
        MouseRightButtonUp+=(s,e)=>{if(!busy)pet.Home(0);};
    }
    static IntPtr NoActivate(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x21){handled=true;return new IntPtr(3);}
        return IntPtr.Zero;
    }
    internal void Scroll(int delta){if(!busy&&delta!=0)pet.ResizeYard(Sign(delta));}
    public int Hit(Point q){
        q=new Point(q.X/pet.Ys,q.Y/pet.Ys);
        if(q.Y<38||q.Y>258||q.X<10||q.X>646)return -1;
        if(q.X<203&&q.Y>=82)return 0;
        if(q.X>=203&&q.X<=395)return 1;
        if(q.X>395&&q.X<=527&&q.Y>143)return 2;
        return q.X>527&&q.Y>119?3:-1;
    }
    public void Paint(D d){
        At(d,0,0,pet.Ys);
        // Rebuild the stationary layer only when furniture or occupancy changes.
        int state=pet.yardTheme*8+(pet.place==0?1:pet.place==2?2:0)+(pet.baiting?4:0);
        if(state!=furnitureState){
            furniture=Bake(Furniture);furnitureState=state;
        }
        d.DrawDrawing(furniture);
        Wheel(d);
        if(hover>=0&&!busy&&pet.place!=1&&hover!=pet.place){
            var hint=new[]{"点一下睡觉 · 拖动搬家","点跑轮，帮我追星星","点一下，吃哈根达斯","拖一颗瓜子给我追"}[hover];
            Bubble(d,hint,Min(562,Max(94,Centers[hover])),hover==1?27:hover==0?64:99,178);
        }
        d.Pop();
    }
    int furnitureState=-1;
    DrawingGroup furniture;
    readonly DrawingGroup[] rotors=new DrawingGroup[3];
    static DrawingGroup Bake(Action<D> draw){
        var group=new DrawingGroup();
        using(var dc=group.Open())draw(dc);
        group.Freeze();return group;
    }
    void Furniture(D d){
        // A few tufts, contact shadows, and white die-cut outlines tie objects to the pet.
        for(int i=0;i<4;i++){
            double cx=Centers[i];
            Oval(d,"#251C1521",cx,249,i==0?96:i==1?83:54,8);
        }
        At(d,Centers[0],244);if(pet.yardTheme==0)Bed(d);else Cabin(d);d.Pop();
        At(d,Centers[2],247);IceBar(d);d.Pop();
        At(d,Centers[3],247,1,pet.baiting?6:0);Jar(d);d.Pop();
    }
    void Spokes(D d){
        for(int i=0;i<24;i++){
            if(i%4==0){
                Line(d,Tint("#B3E1BB","#3D526B","#F6C782"),0,0,0,68,9);
                Box(d,Tint("#7ECFB1","#FFD058","#FCF1CA"),-12,75,24,10,5,"#46866C",1.5);
            }else Line(d,Tint("#488972","#75F6EC","#A45E38"),0,77,0,84,2.5);
            if(pet.yardTheme==2){
                Line(d,"#AB713F",-6,76,6,87,1.5);Line(d,"#AB713F",6,76,-6,87,1.5);
            }
            d.PushTransform(new RotateTransform(15));
        }
        for(int i=0;i<24;i++)d.Pop();
        Oval(d,"#FFBC55",0,0,17,17,Ink,2.3);
        Star(d,0,0,11,"#FFFEDA");
    }
    bool Neon=>pet.yardTheme==1;
    string Tint(string original,string dark,string sweet)=>pet.yardTheme==0?original:Neon?dark:sweet;
    void Cabin(D d){
        string shell=Neon?"M-91,-18 V-83 L-50,-132 H50 L91,-83 V-18Z":
            "M-92,-17 L-65,-108 Q-61,-129 0,-129 Q61,-129 65,-108 L92,-17Z";
        Shape(d,Paper,shell,"#FFFFFF",10);
        Shape(d,Neon?"#38384A":"#FFD979",shell,Ink,3);
        if(Neon){
            for(int s=-1;s<=1;s+=2){
                Line(d,"#FF5A63",s*82,-81,s*45,-123,6);
                Line(d,"#7CEBE6",s*80,-70,s*80,-49,4);
                Line(d,Gold,s*68,-123,s*79,-141,5);
            }
            Box(d,"#272838",-42,-143,84,38,13,Ink,3);
            Star(d,0,-126,13);Line(d,Gold,-31,-126,-18,-126,3);Line(d,Gold,18,-126,31,-126,3);
        }else{
            Shape(d,"#D77B39","M-67,-102 Q-65,-130 0,-130 Q65,-130 67,-102 Q61,-78 46,-97 Q34,-86 10,-96 Q-6,-80 -19,-94 Q-53,-69 -67,-102Z",Ink,2.5);
            Oval(d,Paper,0,-127,36,12,Ink,2);Oval(d,Paper,1,-138,24,11,Ink,2);
            Line(d,Ink,1,-146,14,-166,3);Oval(d,"#FA5966",0,-150,12,11,Ink,2);
            Oval(d,Paper,-4,-154,3,2);
        }
        Box(d,Neon?"#FFCE72":"#FFE8B0",-71,-93,142,84,39,Ink,3);
        Box(d,Neon?"#202433":"#9E5739",-64,-86,128,74,35,Ink,2);
        if(pet.place!=0){
            Box(d,Neon?"#EB515D":"#FFF3D2",-44,-68,88,36,16,Ink,2);
            if(Neon)Star(d,0,-53,10);else Heart(d,0,-53,9);
        }
        Quilt(d,pet.yardTheme);
    }
    void IceBar(D d){
        string edge=Tint("#990F37","#28304A","#BA632E");
        string trim=Tint("#FFD375","#72FFF8","#FFDB89");
        // Keep the counter behind the guest, stow the display cup while occupied.
        Box(d,edge,-50,-16,100,18,9,"#FFFFFF",9);
        Box(d,edge,-50,-16,100,18,9,Ink,2.6);
        Box(d,trim,-53,-18,106,10,5,Ink,2.4);
        for(int i=-1;i<=1;i++)Line(d,trim,i*22-4,-3,i*22+4,-3,2);
        if(pet.place==2)return;
        Shape(d,"#FFFFFF","M-41,-25 L-48,-65 L-39,-68 Q-33,-95 -6,-93 Q10,-111 21,-86 L37,-108 Q46,-114 52,-98 L39,-66 L47,-63 L33,-25Z","#FFFFFF",5);
        Ice(d,0,-51,2.34,pet.yardTheme);
        if(Neon){
            for(int s=-1;s<=1;s+=2){
                Oval(d,"#567EF9FF",s*44,-74,13,13);Star(d,s*44,-74,9,trim);Star(d,s*33,-95,5,Paper);
                ShapeAt(d,s*40,-43,"M-7,0 Q-10,-7 0,-7 Q4,-17 10,-7 Q17,-6 13,0Z","#BDFAFF");
            }
        }else if(pet.yardTheme==0)Berry(d,-34,-24,1.2);
        else Star(d,41,-34,9);
    }
    void Bed(D d){
        // A strawberry sleeping bag.
        const string berry="M-92,-31 C-105,-78 -69,-135 -12,-136 C44,-143 94,-98 93,-40 Q98,1 48,2 H-55 Q-87,2 -92,-31Z";
        Shape(d,"#F78983",berry,"#FFFFFF",10);
        Shape(d,"#FB8985",berry,Ink,2.7);
        Shape(d,"#EB686B","M-84,-56 Q-67,-109 1,-119 Q72,-116 89,-48 L85,-14 H-81Z");
        Shape(d,"#FFC4AB","M-79,-79 Q-61,-125 -16,-128 Q-51,-111 -57,-87Z");
        const string door="M-75,-22 C-77,-113 7,-127 52,-84 Q77,-63 75,-22Z";
        Shape(d,"#FFBD9B",door,Ink,2.6);
        Shape(d,pet.place==0?"#4A4264":"#8A4945","M-68,-22 C-65,-118 66,-118 68,-22Z",Ink,2.2);
        Shape(d,"#60C698","M-2,-137 Q-47,-160 -57,-118 Q-39,-124 -20,-127 Q-25,-120 -17,-104 Q2,-109 9,-127 Q28,-115 50,-117 Q44,-139 17,-141 Q22,-152 16,-160 L6,-158 L6,-140Z","#FFFFFF",9);
        Shape(d,"#65C699","M-2,-137 Q-47,-160 -57,-118 Q-39,-124 -20,-127 Q-25,-120 -17,-104 Q2,-109 9,-127 Q28,-115 50,-117 Q44,-139 17,-141 Q22,-152 16,-160 L6,-158 L6,-140Z",Ink,2.7);
        Shape(d,null,"M-4,-132 Q-15,-136 -29,-131 M1,-129 L-10,-116 M12,-134 L32,-125","#247A59",2.5);
        for(int i=-1;i<=1;i+=2)for(int j=0;j<3;j++){
            At(d,i*(81-j*j*5),-52-j*23,1,i*(12+j*12));
            Oval(d,"#FFE4A2",0,0,2.8,5,"#B75150",1);d.Pop();
        }
        if(pet.place==0){Star(d,47,-68,6,Gold);Star(d,-42,-70,4,Paper);}
        else{
            Box(d,"#FCD5C0",-60,-45,120,26,13,Ink,2.2);
            Box(d,"#FFFAE7",-46,-63,92,33,14,Ink,2.1);
            Heart(d,0,-47,10);
        }
        Quilt(d);
    }
    public static void Quilt(D d,int theme=0){
        const string edge="M-89,-34 Q-55,-39 -27,-30 Q-1,-24 27,-30 Q57,-40 89,-34 Q98,3 59,4 Q1,11 -59,4 Q-96,3 -89,-34Z";
        Shape(d,theme==1?"#474055":theme==2?"#FFBF72":"#FFAAA0",edge,Ink,2.7);
        Shape(d,theme==1?"#FF6464":"#FFF1D3","M-86,-42 Q-50,-43 -20,-36 Q1,-31 29,-38 Q53,-44 86,-42 Q100,-40 94,-30 Q92,-25 85,-26 Q58,-27 29,-21 Q3,-15 -28,-21 Q-50,-25 -87,-26 Q-100,-28 -95,-37 Q-93,-42 -86,-42Z",Ink,2.3);
        for(int i=-2;i<=2;i++)if(i!=0)Star(d,i*32,-9-Abs(i)*2,5,Paper,10);
        Heart(d,0,-6,8,"#FFF7E2");
    }
    void Wheel(D d){
        At(d,Centers[1],WheelY);
        Box(d,"#FFF1B0",-71,81,142,22,10,"#FFFFFF",10);
        Box(d,"#FFBD5C",-71,81,142,22,10,Ink,2.6);
        Line(d,"#FFEFBB",-59,87,59,87,3);
        Oval(d,"#A1E5C9",0,0,91,91,"#FFFFFF",10);
        Oval(d,Tint("#66C7AB","#2AD8DD","#B57244"),0,0,91,91,Ink,2.7);
        Oval(d,Tint("#C0F1D8","#444361","#F8CB89"),0,-2,86,85);
        Oval(d,Tint("#E5F7D9","#212735","#FFF1CA"),0,0,Stride.Track+1,Stride.Track+1,Ink,2.5);
        At(d,0,0,1,phase);
        if(rotors[pet.yardTheme]==null)rotors[pet.yardTheme]=Bake(Spokes);
        d.DrawDrawing(rotors[pet.yardTheme]);d.Pop();
        if(pet.place==1){
            Shape(d,null,"M-52,-62 A81,81 0 0 1 52,-62",lit?"#FFAF32":"#FFE882",13);
            Star(d,0,-97,12,Gold);
            At(d,0,0,1,phase);Oval(d,Paper,0,-81,11,11,Ink,2);Heart(d,0,-81,7);d.Pop();
            Box(d,"#FFFAEB",-53,76,106,28,14,Ink,2);
            for(int i=0;i<3;i++)Star(d,-30+30*i,90,9,i<pet.hits?Gold:"#D5D4BB");
            Bubble(d,lit?"现在点我！":"爱心到金色区时点我",0,-119,164);
            double left=pet.SecondsLeft;
            Box(d,"#FFEFD4",-52,110,104,5,2.5,Ink,1.3);
            Box(d,left<3?Pink:Green,-52,110,104*left/10,5,2.5);
        }else{
            Star(d,-74,-66,13);Star(d,-91,-45,6,Paper);
        }
        d.Pop();
    }
    void Jar(D d){
        const string glass="M-32,-89 Q-50,-84 -50,-61 L-48,-19 Q-47,0 -29,0 H30 Q47,0 48,-19 L50,-61 Q50,-83 32,-89 V-102 H-32Z";
        Shape(d,"#B6E8DC",glass,"#FFFFFF",10);Shape(d,Tint("#A9DCCA","#4BE0E1","#F0AC4D"),glass,Ink,2.6);
        Shape(d,Tint("#FEF4D1","#43415C","#FFDA7C"),"M-28,-85 Q-43,-76 -43,-61 V-20 Q-43,-7 -31,-7 H30 Q42,-7 42,-20 V-62 Q42,-80 27,-85Z");
        for(int j=0;j<3;j++)for(int i=0;i<4;i++)Seed(d,-30+i*20,-19-j*18-(i+j)%2*6,13,((i+j)%2==0?1:-1)*(20+8*i),j==2&&i%2==0);
        Box(d,"#EB8963",-40,-110,80,21,7,"#FFFFFF",9);
        Box(d,Tint("#F8AE6F","#E44B57","#C67D40"),-40,-110,80,21,7,Ink,2.5);
        Line(d,"#FFDC9E",-31,-104,31,-104,3);
        if(Neon){Line(d,"#60F7FF",-25,-98,25,-98,4);Star(d,0,-110,13);}
        else if(pet.yardTheme==2)Shape(d,Gold,"M-34,-103 H34 V-81 Q27,-72 21,-84 V-96 H-1 V-79 Q-9,-69 -13,-79 V-96 H-34Z",Ink,2);
        else Leaf(d,-2,-110,.85,7);
        Line(d,"#FFFFFF",-43,-63,-43,-46,4);
        Oval(d,"#FFFDF2",0,-45,21,20,Ink,2);Seed(d,1,-44,16,25,true);
    }
}
