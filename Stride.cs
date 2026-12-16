using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

// A single painted cel, anchored at the bottom centre. All measurements are
// relative to 200 units across the cel. The paws use independent tread contact.
internal static class Stride {
    public const double Length=72,Track=72,WheelSize=113,Turn=.090;
    public static double Frac(double t)=>t-Floor(t);
    public static Point Paw(double step,bool rear,bool far,double radius,out double turn){
        // Far paws touch down half a cycle after the near pair. Use distance,
        // not an independent timer: during contact, travel cancels body motion.
        double t=Frac(step+(rear?.43:0)+(far?.50:0));
        const double planted=.41;
        double swing=Limit((t-planted)/(1-planted),0,1);
        double run=(rear?-30:27)+(far?-4:1)+Length*(planted*.5-t+Ease(swing));
        double lift=(rear?11:10)*Pow(Sin(PI*swing),2);
        double bend=radius>0?run/radius:0;
        turn=-bend*180/PI+Sin(swing*PI*2)*13;
        if(radius==0)return new Point(run,-lift);
        return new Point((radius-lift)*Sin(bend),(radius-lift)*Cos(bend)-radius);
    }
    // A small mip level for the common desktop scale. Keep the originals
    // for the cloth mask and use a larger level for high zoom.
    static readonly Dictionary<string,BitmapSource[]> tiles=new Dictionary<string,BitmapSource[]>();
    static int Level(double width)=>width<115?112:width>195?368:200;
    internal static int Bakes {get;private set;}
    static readonly string[] runningPoses={"idle","reach","seed","shock"};
    internal static void WarmRun(int style,double size){
        double width=size*.95;
        Tile("stride",style,Level(width));
        // Width interpolates between TravelWidth and Size during the turn.
        int lo=Level(width*.93),hi=Level(size*.98);
        Tile("turn",style,lo);
        if(hi!=lo)Tile("turn",style,hi);
        Tile("pawA",0,52);Tile("pawB",0,52);
        if(style!=0)HatTile(style);
        if(style==4)Streamer(0,false,false);
        if(style==4)Closet.WarmArmor();
        foreach(var pose in runningPoses){
            Mini(pose,style,size>230);
            if(size>230&&width<=230)Mini(pose,style);
        }
    }
    internal static void WarmRun(int style){
        Tile("stride",style,Level(87));Tile("pawA",0,52);Tile("pawB",0,52);
        if(style!=0)HatTile(style);
        if(style==4)Streamer(0,false,false);
    }
    static readonly string[] hats={"","night","dino","duck","champ","astro"};
    static BitmapSource HatTile(int style)=>Tile(hats[style],0,style>=4?196:112);
    static BitmapSource Tile(string key,int style=0,int pixels=112){
        if(!tiles.TryGetValue(key,out var levels))tiles[key]=levels=new BitmapSource[30];
        int id=style*5+(pixels==52?0:pixels==112?1:pixels==196?2:pixels==200?3:4);
        var mip=levels[id];
        if(mip!=null)return mip;
        var master=key=="stride"||key=="turn"?Closet.Fabric(key,style):Sprite(key);
        mip=Reduce(master,pixels);
        levels[id]=mip;Bakes++;return mip;
    }
    public static void TurnPose(D d,double x,double foot,double width,int direction,int style,double side){
        At(d,x,foot,width/1254,direction*(side-.5)*4);
        d.PushTransform(new ScaleTransform(direction,.96-.06*side));
        d.DrawImage(Tile("turn",style,Level(width)),new Rect(-627,-1204,1254,1254));
        At(d,-627,-1204);
        Closet.Cap(d,style,"turn");d.Pop();d.Pop();d.Pop();
    }
    static void Toes(D d,double cycle,bool rear,bool far,double radius,double settle){
        var q=Paw(cycle,rear,far,radius,out double tilt);
        if(settle>0&&radius==0){
            q.X+=( (rear?-32:28)+(far?-6:4)-q.X)*settle;
            q.Y*=1-settle;tilt*=1-settle;
        }
        At(d,q.X,q.Y,far?.94:1,tilt);
        // Sole in the painted art is 92% down the tile.
        d.DrawImage(Tile(rear?"pawA":"pawB",0,52),new Rect(-17,-24.8,35,27));
        d.Pop();
    }
    static readonly RadialGradientBrush feather=MakeMask();
    static RadialGradientBrush MakeMask(){
        var m=new RadialGradientBrush();
        m.GradientStops.Add(new GradientStop(Colors.Black,.86));
        m.GradientStops.Add(new GradientStop(Colors.Transparent,1));m.Freeze();return m;
    }
    static readonly LinearGradientBrush lid=MakeLid();
    static LinearGradientBrush MakeLid(){
        var b=new LinearGradientBrush(Color.FromRgb(213,213,216),Color.FromRgb(253,251,251),90);
        b.Freeze();return b;
    }
    static void Eye(D d,double x,double y,double rx,double ry,double tilt,double smile){
        At(d,x,y,1,tilt);
        d.PushOpacityMask(feather);
        d.DrawEllipse(lid,null,new Point(0,0),rx,ry);d.Pop();d.Pop();
        At(d,x,y+7,smile);
        Shape(d,null,"M-44,-6 Q-3,31 42,-6","#40251D",12);d.Pop();
    }
    // Coordinates in the 972 x 818 master, not screen pixels. The far ear
    // tucks into the hat while the sparkle by the near ear stays exposed.
    static void Hat(D d,int style){
        if(style==0)return;
        double x=style==1?636:style==2?650:style==4?677:style==5?654:665;
        double y=style==1?49:style==2?69:style==4?52:style==5?53:49;
        At(d,x,y,1,style==1?16:style==2?17:15);
        if(style==1)d.DrawImage(HatTile(style),new Rect(-275,-154,550,322));
        if(style==2)d.DrawImage(HatTile(style),new Rect(-261,-170,522,347));
        if(style==4)d.DrawImage(HatTile(style),new Rect(-247,-137,482,298));
        if(style==5)d.DrawImage(HatTile(style),new Rect(-231,-164,448,327));
        if(style==3)d.DrawImage(HatTile(style),new Rect(-252,-152,504,343));
        d.Pop();
    }
    // The shoulder stays fixed. Only the trailing half shears with the stride.
    // The 33 transforms share one small prefiltered image in the drawing cache.
    static readonly DrawingGroup[] streamers=new DrawingGroup[66];
    internal static DrawingGroup Streamer(double step,bool frantic,bool wheel){
        if(streamers[0]==null)WarmCape();
        double beat=Sin(2*PI*step);
        int index=(int)Round(wheel?16+beat*4:frantic?10+beat*10:19+beat*6);
        return streamers[index+(wheel?33:0)];
    }
    static void WarmCape(){
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen()){
            At(dc,124,-364);
            const string hem="M145,473 C52,520 12,422 -97,402 Q-57,454 -99,518 Q-47,524 -73,582 Q-14,618 98,674 L165,628Z";
            Shape(dc,"#302A37",hem,"#FFFFFF",43);
            Shape(dc,"#302A37",hem,Ink,12);
            Shape(dc,"#CFA046","M130,483 C35,516 9,436 -73,418 Q-40,457 -79,510 Q-21,515 -53,574 Q-2,611 114,664Z");
            Shape(dc,"#AC2733","M143,480 C45,519 11,437 -59,428 Q-23,456 -60,502 Q-2,513 -36,570 Q31,616 111,642Z");
            Shape(dc,"#7D1A23","M-60,502 Q-5,502 84,548 Q-10,527 -36,570 L111,642 138,562Z");
            dc.Pop();
        }
        var full=new RenderTargetBitmap(304,340,96,96,PixelFormats.Pbgra32);
        full.Render(v);var image=Reduce(full,128);
        for(int i=0;i<streamers.Length;i++){
            var group=new DrawingGroup();
            using(var dc=group.Open()){
                double slope=(16-i%33)*.019;
                double stretch=i>=33?.49:.84;
                dc.PushTransform(new MatrixTransform(stretch,slope,0,1,52*(1-stretch),-52*slope));
                dc.DrawImage(image,new Rect(-124,364,304,340));dc.Pop();
            }
            group.Freeze();streamers[i]=group;
        }
    }
    public static void Draw(D d,double cx,double foot,double width,int direction,double step,bool wheel,int style,double sniff=0,double settle=0,bool blink=false,bool frantic=false){
        double k=width/200,r=wheel?Track*200.0/WheelSize:0;
        At(d,cx,foot,k);d.PushTransform(new ScaleTransform(direction,1));
        Toes(d,step,true,true,r,settle);Toes(d,step,false,true,r,settle);
        Toes(d,step,true,false,r,settle);Toes(d,step,false,false,r,settle);
        double phase=step*2*PI;
        double breath=Sin(phase*2)*(1-settle);
        double hem=(wheel?-11:-8.6)+breath*1.15;
        At(d,0,hem,200.0/972,1.45*Sin(phase)*(1-settle)+sniff*3.2);
        d.PushTransform(new ScaleTransform(1+breath*.005,1-breath*.009-sniff*.028));
        d.PushTransform(new TranslateTransform(-486,-803));
        if(style==4)d.DrawDrawing(Streamer(step,frantic,wheel));
        d.DrawImage(Tile("stride",style,Level(width)),new Rect(0,0,972,818));
        if(style==4)Closet.Shades(d,"stride");
        else if(blink){
            Eye(d,643,299,73,62,23,1.02);
            Eye(d,845,274,56,32,53,.64);
        }
        Hat(d,style);
        d.Pop();d.Pop();d.Pop();d.Pop();d.Pop();
    }
}
