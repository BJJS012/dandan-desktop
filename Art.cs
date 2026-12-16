using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using static System.Math;
using D=System.Windows.Media.DrawingContext;

internal static class A {
    public const string Ink="#422E2B", Sub="#846E64", Green="#19745B", Mint="#CBF2DC", Gold="#FFCB49", Paper="#FFFCF2", Pink="#FC8288";
    public static readonly string[] Poses={"idle","yay","heart","shock","sleep","seed","ice","reach"};
    static Dictionary<string,Brush> brushes = new Dictionary<string,Brush>();
    static Dictionary<string,Geometry> geo = new Dictionary<string,Geometry>();
    static Dictionary<string,FormattedText> labels = new Dictionary<string,FormattedText>();
    public static double Limit(double v,double lo,double hi)=>Min(Max(lo,hi),Max(lo,v));
    public static double Ease(double x){x=Limit(x,0,1);return x*x*(3-2*x);}
    public static Brush B(string c) {
        if(!brushes.TryGetValue(c,out var b)){
            b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));b.Freeze();brushes.Add(c,b);
        }
        return b;
    }
    static readonly Dictionary<string,Dictionary<double,Pen>> pens=new Dictionary<string,Dictionary<double,Pen>>();
    public static Pen P(string c,double w=2){
        if(c==null)return null;
        if(!pens.TryGetValue(c,out var sizes))pens[c]=sizes=new Dictionary<double,Pen>();
        if(sizes.TryGetValue(w,out var cached))return cached;
        var p=new Pen(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        p.Freeze();if(sizes.Count<64)sizes[w]=p;return p;
    }
    public static Geometry G(string data) {
        if(!geo.TryGetValue(data,out var g)){g=Geometry.Parse(data);g.Freeze();geo.Add(data,g);}
        return g;
    }
    public static void Shape(D d,string fill,string data,string edge=null,double w=2)=>d.DrawGeometry(fill==null?null:B(fill),P(edge,w),G(data));
    public static void Box(D d,string c,double x,double y,double w,double h,double r,string edge=null,double width=1)=>d.DrawRoundedRectangle(B(c),P(edge,width),new Rect(x,y,w,h),r,r);
    public static void Oval(D d,string c,double x,double y,double rx,double ry,string edge=null,double width=1.5)=>d.DrawEllipse(B(c),P(edge,width),new Point(x,y),rx,ry);
    public static void Line(D d,string c,double x,double y,double u,double v,double w=1.6)=>d.DrawLine(P(c,w),new Point(x,y),new Point(u,v));
    public static void At(D d,double x,double y,double scale=1,double rot=0){
        Matrix m=Matrix.Identity;m.Scale(scale,scale);m.Rotate(rot);m.Translate(x,y);d.PushTransform(new MatrixTransform(m));
    }
    static Typeface Regular=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
    static Typeface Bold=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
    public static void T(D d,string text,double x,double centerY,double size=14,string color=Ink,bool heavy=true,int align=0) {
        var key=text+"|"+size+color+heavy;
        if(!labels.TryGetValue(key,out var t)){
            if(labels.Count>400)labels.Clear();
            t=new FormattedText(text,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,heavy?Bold:Regular,size,B(color),1.0);
            labels.Add(key,t);
        }
        d.DrawText(t,new Point(x-(align==0?t.Width/2:align<0?0:t.Width),centerY-t.Height/2));
    }
    public static BitmapImage Img(string name){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){
            var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;
            bmp.StreamSource=s;
            if(Array.IndexOf(Poses,name)>=0)bmp.DecodePixelWidth=name=="idle"||name=="ice"?760:544;
            bmp.EndInit();bmp.Freeze();return bmp;
        }
    }
    // Preserve original sprite dimensions and discard near-invisible alpha
    // residue outside the sticker. Decode once and hand WPF a frozen surface.
    public static BitmapSource Sprite(string name){
        var raw=new FormatConvertedBitmap(Img(name),PixelFormats.Bgra32,null,0);
        int w=raw.PixelWidth,h=raw.PixelHeight;
        var p=new byte[w*h*4];raw.CopyPixels(p,w*4,0);
        for(int i=3;i<p.Length;i+=4){
            if(p[i]<24)p[i]=0;
            if(p[i]>244)p[i]=255;
        }
        var img=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,p,w*4);
        img.Freeze();return img;
    }
    public static void Star(D d,double x,double y,double r,string c=Gold,double tilt=0){
        At(d,x,y,r/12,tilt);
        Shape(d,c,"M0,-12 Q1,-2 11,0 Q1,2 0,12 Q-2,2 -11,0 Q-2,-2 0,-12Z",Ink,1.7);d.Pop();
    }
    public static void Heart(D d,double x,double y,double r,string c=Pink,double tilt=0){
        At(d,x,y,r/12,tilt);
        Shape(d,c,"M0,-6 C-9,-16 -20,-3 0,11 C20,-3 9,-16 0,-6Z",Ink,1.7);
        Oval(d,"#FFF1EF",-5,-5,2,1.5);d.Pop();
    }
    public static void Seed(D d,double x,double y,double r,double rot,bool gold=false){
        At(d,x,y,r/20,rot);
        Shape(d,gold?Gold:"#53423B","M0,-20 C-4,-15 -13,-1 -11,10 C-9,23 9,23 11,10 C13,-1 4,-15 0,-20Z",Ink,2);
        Shape(d,gold?"#FFF5A9":"#FBE4B0","M-1,-16 Q-8,4 -4,16 Q-13,10 -1,-16 M1,-16 Q10,4 4,16 Q6,2 1,-16");
        Shape(d,gold?"#FFAC24":"#867167","M0,-10 Q-3,7 -1,13 Q3,6 0,-10");
        if(gold)Star(d,8,-9,7,"#FFFFCA");d.Pop();
    }
    public static void Berry(D d,double x,double y,double scale){
        At(d,x,y,scale,12);
        Shape(d,"#F85966","M-8,-2 Q-8,-10 0,-6 Q9,-10 8,-1 Q1,16 -5,6Z",Ink,1.5);
        Shape(d,"#65C98E","M-7,-5 L-2,-8 L0,-11 L3,-8 L7,-6 L2,-5 L0,-2 L-2,-5Z",Ink,1.25);
        Oval(d,Paper,-3,0,1,1.6);Oval(d,Paper,3,-1,1,1.5);Oval(d,Paper,0,4,.8,1.2);d.Pop();
    }
    public static void Ice(D d,double x,double y,double scale,int theme=0){
        At(d,x,y,scale);
        bool neon=theme==1,sundae=theme==2;
        string gold=neon?"#FFE48A":"#FFC65B",cream=neon?"#91FAFF":"#FFA7B0";
        if(sundae){
            Line(d,Ink,-8,-8,-16,-22,4);Line(d,Pink,-8,-8,-16,-22,2.4);
            Line(d,Paper,-14,-20,-15,-18,1);
        }
        Line(d,Ink,8,-4,17,-19,3.8);Line(d,gold,8,-4,17,-19,2);
        At(d,17,-18,1,30);Oval(d,gold,0,0,2.8,4.6,Ink,1.1);Oval(d,Paper,-.6,-.8,.8,2);d.Pop();
        Oval(d,cream,0,-4,14,12,Ink,1.5);
        Shape(d,neon?"#45CADF":"#ED677C","M-12,-5 Q-9,-10 -6,-6 Q-3,-2 0,-6 T9,-6 L13,-3 H-13Z");
        Oval(d,Paper,-6,-11,3,1.3);Oval(d,Paper,9,-8,1.5,1);
        if(!neon)Berry(d,2,-15,.56);else Star(d,1,-14,5);
        const string tub="M-16,-2 L-12,14 Q0,19 12,14 L16,-2Z";
        Shape(d,neon?"#242B46":sundae?"#D88A46":"#920F36",tub,Ink,1.6);
        if(sundae){
            d.PushClip(G(tub));
            for(int i=-4;i<=4;i++){
                Line(d,"#FFDD8D",i*7,0,i*7+17,17,1.1);
                Line(d,"#FFDD8D",i*7,0,i*7-17,17,1.1);
            }
            d.Pop();
        }
        Box(d,gold,-18,-4,36,5,2.5,Ink,1.35);
        Shape(d,null,"M-11,13 Q0,16 11,13",gold,1.3);
        if(neon)Shape(d,"#72FFF5","M0,2 H6 L1,7 H5 L-5,14 L-2,9 H-6Z");
        else if(sundae)Heart(d,0,7,5,Paper);
        else{
            Oval(d,Paper,0,7,10,5,gold,1);
            if(scale>1.5)T(d,"Häagen-Dazs",0,7,2.84,Ink);
            else Heart(d,0,7,4.4,"#CB2946");
        }
        d.Pop();
    }
    public static void Moon(D d,double x,double y,double scale){
        At(d,x,y,scale,-9);
        Shape(d,"#FFCE60","M1,-17 A17,17 0 1 0 17,6 Q-3,10 1,-17Z",Ink,2);
        Star(d,12,-9,6,"#FFF58E");Shape(d,null,"M-10,2 Q-7,7 -4,2",Ink,1.7);d.Pop();
    }
    public static void Leaf(D d,double x,double y,double scale,double angle){
        At(d,x,y,scale,angle);Shape(d,"#55C590","M0,0 Q-20,-6 -17,-19 Q-1,-17 0,0 M1,-2 Q2,-23 22,-22 Q20,-3 1,-2",Ink,2.3);
        Line(d,Ink,0,0,10,-11,1.6);d.Pop();
    }
    // The lower fur contour hides the joint between the head and the jersey.
    static Geometry head=G("M0,0 H1254 V780 L990,784 Q920,795 868,753 Q803,765 736,740 L627,803 L514,742 Q475,765 437,744 Q343,790 238,777 L0,790Z");
    static Geometry body=G("M0,745 L238,753 Q340,773 432,718 Q485,740 512,718 L628,778 L730,719 Q803,742 870,731 L977,760 H1254 V1254 H0Z");
    // Pre-filter the small room, wardrobe and basket sprites once for smooth fur.
    static readonly Dictionary<string,BitmapSource> small=new Dictionary<string,BitmapSource>();
    // Copy pixels out of the WIC transform so cached levels don't retain their full-size source.
    internal static BitmapSource Reduce(BitmapSource full,int width){
        double scale=Min(1.0,(double)width/full.PixelWidth);
        var filtered=new TransformedBitmap(full,new ScaleTransform(scale,scale));
        var p=new FormatConvertedBitmap(filtered,PixelFormats.Pbgra32,null,0);
        int w=p.PixelWidth,h=p.PixelHeight;
        var data=new byte[w*h*4];p.CopyPixels(data,w*4,0);
        var tile=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,data,w*4);
        tile.Freeze();return tile;
    }
    internal static int MiniBakes=>small.Count;
    internal static BitmapSource Mini(string pose,int dress,bool large=false){
        string key=pose+(dress+(large?6:0));
        if(!small.TryGetValue(key,out var image)){
            var full=Closet.Fabric(pose,dress);
            image=Reduce(full,large?420:260);
            small.Add(key,image);
        }
        return image;
    }
    static readonly LinearGradientBrush blinkShade=MakeShade();
    static readonly RadialGradientBrush blinkFade=MakeFade();
    static readonly int[] eyeCenters={492,766};
    static LinearGradientBrush MakeShade(){
        var b=new LinearGradientBrush(Color.FromRgb(229,230,232),Color.FromRgb(251,251,251),90);
        b.Freeze();return b;
    }
    static RadialGradientBrush MakeFade(){
        var b=new RadialGradientBrush();
        b.GradientStops.Add(new GradientStop(Colors.Black,.8));
        b.GradientStops.Add(new GradientStop(Colors.Transparent,1));
        b.Freeze();return b;
    }
    public static void Ham(D d,string pose,double x,double floor,double size,double roll=0,double squish=0,double look=0,bool blink=false,int dress=-1){
        double s=size/1254;
        At(d,x,floor,s,roll);
        d.PushTransform(new ScaleTransform(1+squish*.45,1-squish));
        d.PushTransform(new TranslateTransform(-627,pose=="sleep"? -1098 : pose=="ice"? -1195 : pose=="idle"?-1183:-1164));
        var rect=new Rect(0,0,1254,1254);
        if(dress<0)dress=Closet.Current;
        var pic=Mini(pose,dress,size>230);
        if(pose=="idle"){
            d.PushClip(body);d.DrawImage(pic,rect);d.Pop();
            d.PushTransform(new RotateTransform(look*3,626,735));
            d.PushClip(head);d.DrawImage(pic,rect);d.Pop();
            if(blink&&dress!=4){
                foreach(var center in eyeCenters){
                    d.PushOpacityMask(blinkFade);
                    d.DrawEllipse(blinkShade,null,new Point(center,397),69,68);d.Pop();
                    At(d,center,397);
                    Shape(d,null,"M-41,2 Q-4,40 41,2","#362018",11);d.Pop();
                }
            }
            d.Pop();
        } else d.DrawImage(pic,rect);
        if(pose=="idle")d.PushTransform(new RotateTransform(look*3,626,735));
        Closet.Cap(d,dress,pose);
        if(Closet.Shy&&pose=="idle")Closet.Blush(d);
        if(pose=="idle")d.Pop();
        d.Pop();d.Pop();d.Pop();
    }
    static readonly Dictionary<string,DrawingGroup> bubbles=new Dictionary<string,DrawingGroup>();
    static string lastText;
    static double lastWidth;
    static DrawingGroup lastBubble;
    public static void Bubble(D d,string msg,double x,double y,double w){
        double width=Round(w);
        if(lastBubble==null||lastText!=msg||lastWidth!=width){
            string key=msg+"|"+width;
            if(!bubbles.TryGetValue(key,out lastBubble)){
                var group=new DrawingGroup();
                using(var dc=group.Open())DrawBubble(dc,msg,0,0,width);
                group.Freeze();
                if(bubbles.Count>=64)bubbles.Clear();
                bubbles[key]=lastBubble=group;
            }
            lastText=msg;lastWidth=width;
        }
        At(d,x,y);d.DrawDrawing(lastBubble);d.Pop();
    }
    static void DrawBubble(D d,string msg,double x,double y,double w){
        Box(d,"#174D3326",x-w/2,y-14,w,35,17);
        Box(d,Paper,x-w/2,y-17,w,34,17,"#E4D7BF",1.3);
        ShapeAt(d,x,y+15, "M-6,0 Q-4,5 1,9 Q5,5 7,0Z",Paper);
        T(d,msg,x,y,12.5);
    }
    public static void ShapeAt(D d,double x,double y,string shape,string fill){
        At(d,x,y);Shape(d,fill,shape);d.Pop();
    }
    public static void Card(D d,double width,double height){
        for(int i=6;i>0;i--)Box(d,"#06402C1F",9-i,13-i*.55,width-18+2*i,height-21+i*1.35,23+i);
        Box(d,Paper,9,8,width-18,height-20,23,"#FFFFFF",2);
    }
    public static void CloseIcon(D d,double x,double y,bool hover){
        Oval(d,hover?"#FFD9D6":"#FFFFFF",x,y,13,13,"#E6DBC7",1);
        Line(d,Ink,x-4,y-4,x+4,y+4);Line(d,Ink,x+4,y-4,x-4,y+4);
    }
}
