using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using static System.Math;
using static A;
using D=System.Windows.Media.DrawingContext;

internal static class Closet {
    public static readonly string[] Names={"经典队服","晚安睡衣","小恐龙","小黄鸭","猎杀第一","宇航鼠鼠"};
    public static int Current;
    public static bool Shy;
    // Trace the connected jersey from inside the cloth. Isolated brown tufts,
    // paw outlines and the sticker edge share its palette but never touch it.
    static byte[] Jersey(byte[] p,int w,int h,string pose){
        bool side=pose=="stride",turn=pose=="turn",sleep=pose=="sleep";
        int top=side?495:turn?735:(int)(h*(sleep?.23:pose=="yay"||pose=="reach"||pose=="shock"?.48:.56));
        int bottom=side?731:turn?1067:(int)(h*(sleep?.62:.846));
        int left=side?44:turn?105:(int)(w*(sleep?.29:.11)),right=side?841:turn?1126:(int)(w*.89);
        var mask=new byte[w*h];
        var queue=new int[(right-left+1)*(bottom-top+1)];
        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
            int k=y*w+x,i=k*4;
            int r=p[i+2],g=p[i+1],b=p[i];
            if(p[i+3]<224||r>=180&&g>=165&&b>=160)continue;
            // Protect the props without cutting rectangles out of the jersey.
            // Coordinates are in the decoded cel (ice 760, others 544).
            if(pose=="ice"&&y<497&&x>=449+(y-390)*.13&&x<=580-(y-390)*.13)continue;
            if(pose=="seed"&&x>=139&&x<=230&&y<394-(x-180)*(x-180)*.017)continue;
            if(pose=="heart"&&x>=234&&x<=393&&y<368)continue;
            if(g>r+4&&g>b+5&&g>35&&(b<164||g>r+30&&g>b+25))mask[k]=2;
            else if(r>=68&&r<134&&r-g>=23&&g>=36&&g-b>=-3&&g-b<22&&b<84)
                mask[k]=1;
        }
        // The lightning and sleeves divide the cloth into separate panels.
        // Scale the minimum connected area for lower-resolution expression sprites.
        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
            int start=y*w+x;
            if(mask[start]!=1)continue;
            int count=1;queue[0]=start;mask[start]=3;
            for(int head=0;head<count;head++){
                int k=queue[head];
                for(int row=k-w;row<=k+w;row+=w)for(int j=row-1;j<=row+1;j++){
                    if(mask[j]!=1)continue;
                    mask[j]=3;queue[count++]=j;
                }
            }
            bool cuff=turn&&y>=875&&y<=902&&((x>=445&&x<=501)||(x>=959&&x<=1002));
            if(count<(side||turn?250:Max(18,w*w/11000))&&!(cuff&&count>=20))for(int j=0;j<count;j++)mask[queue[j]]=0;
        }
        // Resolve the antialiased mix between the stripe and its brown backing.
        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
            int k=y*w+x,i=4*k;
            if(mask[k]==3||p[i+3]<224)continue;
            int r=p[i+2],g=p[i+1],b=p[i];
            if(g<45||g>184||g-b<4||b>103||r>114||r==66&&g==46&&b==43)continue;
            bool stripe=false,cloth=false;
            for(int row=k-2*w;row<=k+2*w;row+=w)for(int j=row-2;j<=row+2;j++){
                stripe|=mask[j]==2;cloth|=mask[j]==3;
            }
            if(stripe&&cloth&&(g>=54||r>=74))mask[k]=4;
        }
        return mask;
    }
    // Traced in decoded pixels. The heart and folded sleeves occlude the top edge.
    internal static Geometry Patch(string pose){
        switch(pose){
            case "idle":return G("M401,534 L428,519 442,528 454,535 455,565 428,581 401,565Z");
            case "ice":return G("M435,522 L465,505 494,522 494,554 465,570 435,554Z");
            case "turn":return G("M777,903 L825,875 871,903 871,957 824,983 777,957Z");
            case "stride":return G("M504,633 L544,616 577,642 567,682 528,699 495,674Z");
            case "heart":return G("M345.5,401 L367.5,379 387,386 387,408 381,412 366,419 344,413Z");
            case "sleep":return G("M317,155 L339,154 356,169 348,189 325,191 310,177Z");
            case "seed":return G("M285,387 L294,383 304,382 315,380 328,387 327,410 306,421 285,410Z");
            case "reach":case "yay":return G("M296,360 L323,348 348,361 348,390 323,403 296,389Z");
            case "shock":return G("M293,368 L318,356 340,369 342,395 318,408 293,395Z");
            default:throw new ArgumentException(pose);
        }
    }
    // Read only fully tinted cloth. Reject antialiased ink blended into a
    // sleeve edge, including brown pixels that barely passed the cloth mask.
    static bool Pure(byte[] p,byte[] jersey,int k,Color cloth){
        int i=4*k;
        if(jersey[k]!=3||p[i+3]<245)return false;
        double v=(p[i]+p[i+1]+p[i+2])/(double)(cloth.B+cloth.G+cloth.R);
        return v>=.64&&v<=1.35&&Abs(p[i]-cloth.B*v)<=3&&
            Abs(p[i+1]-cloth.G*v)<=3&&Abs(p[i+2]-cloth.R*v)<=3;
    }
    static Color Swatch(byte[] p,byte[] jersey,int w,int x,int y,int direction,Color cloth){
        double b=0,g=0,r=0,total=0;
        for(int j=-4;j<=4;j++)for(int d=1;d<=8;d++){
            int k=(y+j)*w+x+direction*d,i=4*k;
            if(!Pure(p,jersey,k,cloth))continue;
            double weight=(5-Abs(j))*(9-d);
            b+=weight*p[i];g+=weight*p[i+1];r+=weight*p[i+2];total+=weight;
        }
        if(total==0)return cloth;
        return Color.FromRgb((byte)Round(r/total),(byte)Round(g/total),(byte)Round(b/total));
    }
    static byte Blend(byte a,byte b,double t,double light){
        return (byte)Min(255,Round((a+(b-a)*t)*light));
    }
    // Blend across rows as well as along them. Neighbouring real cloth
    // supplies fixed boundary colours. No pixel outside the patch is edited.
    static void Smooth(byte[] p,byte[] jersey,int w,int top,int[] left,int[] right,Color cloth){
        int start=(top-1)*w,rows=left.Length;
        for(int j=0;j<rows;j++)for(int x=left[j];x<=right[j];x++)
            jersey[(top+j)*w+x]=5;
        // Alternating sweep directions avoid bias near an occluded edge.
        for(int pass=0;pass<12;pass++){
            bool forward=(pass&1)==0;
            for(int n=0;n<rows;n++){
                int j=forward?n:rows-1-n;
                for(int col=left[j];col<=right[j];col++){
                    int x=forward?col:right[j]+left[j]-col;
                    int k=start+(j+1)*w+x;
                    int red=0,green=0,blue=0,count=0;
                    for(int row=k-w;row<=k+w;row+=w)for(int t=row-1;t<=row+1;t++){
                        if(jersey[t]!=5&&!Pure(p,jersey,t,cloth))continue;
                        int i=4*t;
                        blue+=p[i];green+=p[i+1];red+=p[i+2];count++;
                    }
                    p[4*k]=(byte)((blue+count/2)/count);
                    p[4*k+1]=(byte)((green+count/2)/count);
                    p[4*k+2]=(byte)((red+count/2)/count);
                }
            }
        }
    }
    static void Mend(byte[] p,byte[] jersey,int w,string pose,Color cloth){
        var patch=Patch(pose);Rect box=patch.Bounds;
        int top=(int)box.Top,rows=(int)box.Height;
        var left=new int[rows];var right=new int[rows];
        // Exclude the entire badge before sampling a single row, including
        // the sloping corners which can be inside an adjacent row's swatch.
        for(int j=0;j<rows;j++){
            int y=top+j,l=(int)box.Left,r=(int)box.Right-1;
            while(l<=r&&!patch.FillContains(new Point(l+.5,y+.5)))l++;
            while(r>=l&&!patch.FillContains(new Point(r+.5,y+.5)))r--;
            left[j]=l;right[j]=r;
            if(l<=r)Array.Clear(jersey,y*w+l,r-l+1);
        }
        for(int j=0;j<rows;j++){
            int y=top+j,l=left[j],r=right[j];
            if(l>r)continue;
            var a=Swatch(p,jersey,w,l,y,-1,cloth);
            var b=Swatch(p,jersey,w,r,y,1,cloth);
            double dome=.014*Sin(PI*(j+.5)/rows);
            for(int x=l;x<=r;x++){
                int i=4*(y*w+x);
                double t=(x-l+1.0)/(r-l+2),light=1+dome*4*t*(1-t);
                p[i]=Blend(a.B,b.B,t,light);
                p[i+1]=Blend(a.G,b.G,t,light);
                p[i+2]=Blend(a.R,b.R,t,light);
            }
        }
        Smooth(p,jersey,w,top,left,right,cloth);
        // Let the sleeping cape continue across the repaired back.
        for(int j=0;j<rows;j++)for(int x=left[j];x<=right[j];x++)jersey[(top+j)*w+x]=3;
    }
    // Material swap in memory. Keep outlines, fur, paws and props in the original palette.
    public static BitmapSource Fabric(string pose,int dress){
        BitmapSource raw=pose=="stride"||pose=="turn"?Sprite(pose):Img(pose);
        if(dress==0)return raw;
        var src=new FormatConvertedBitmap(raw,PixelFormats.Bgra32,null,0);
        int w=src.PixelWidth,h=src.PixelHeight;
        var pixels=new byte[w*h*4];src.CopyPixels(pixels,w*4,0);
        var jersey=Jersey(pixels,w,h,pose);
        Color cloth=((SolidColorBrush)B(new[]{"", "#A395E2","#54B88D","#FFCB46","#39313E","#63B8EC"}[dress])).Color;
        Color stripe=((SolidColorBrush)B(new[]{"","#FFECA4","#D9F78F","#F68541","#FFD257","#FFF0A8"}[dress])).Color;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int i=(y*w+x)*4;
            if(pixels[i+3]<20)continue;
            int r=pixels[i+2],g=pixels[i+1],b=pixels[i];
            int material=jersey[i/4];
            if(material<2)continue;
            bool seam=material==2;
            // Crimson under the molten gold stripe, with a brighter central lightning bolt.
            if(dress==4&&material!=3){
                bool lower=pose=="stride"?y>653:pose=="turn"?y>982:y>h*(pose=="sleep"?.52:.76);
                bool rim=jersey[i/4-w]!=2||jersey[i/4+w]!=2;
                stripe=lower||rim?Color.FromRgb(250,40,51):Color.FromRgb(255,204,66);
            }
            Color tint=seam?stripe:cloth;
            double light=seam?Limit(g/214.0,.43,1.09):Limit((r+g+b)/214.0,.50,1.09);
            if(dress==4&&!seam)light=Limit((r+g+b)/184.0,.78,1.34);
            if(material==4){
                double trimWeight=Limit((g-60)/160.0,0,1);
                tint=Color.FromRgb((byte)(cloth.R+(stripe.R-cloth.R)*trimWeight),
                    (byte)(cloth.G+(stripe.G-cloth.G)*trimWeight),(byte)(cloth.B+(stripe.B-cloth.B)*trimWeight));
                light=.96;
            }
            double opacity=material==3?Ease((r-67)/16.0):1;
            pixels[i]=(byte)Min(255,b+(light*tint.B-b)*opacity);
            pixels[i+1]=(byte)Min(255,g+(light*tint.G-g)*opacity);
            pixels[i+2]=(byte)Min(255,r+(light*tint.R-r)*opacity);

        }
        Mend(pixels,jersey,w,pose,cloth);
        if(dress==4)Cape(pixels,w,pose,jersey);
        var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        image.Freeze();return image;
    }
    // Draw the two panels once at material-bake time. Coordinates use the
    // 544 expression canvas, even for the larger idle, ice and turn cels.
    static void Panel(D d,double x,double y,double width,double height,bool right){
        d.PushTransform(new MatrixTransform((right?-1:1)*width/120,0,0,height/125,x,y));
        const string cut="M105,1 Q57,6 44,40 C35,68 25,82 3,98 Q19,112 43,108 Q64,125 108,115 L125,28Z";
        Shape(d,"#FFFFFF",cut,"#FFFFFF",22);
        Shape(d,"#302A37",cut,Ink,6);
        Shape(d,"#CFA046","M105,4 Q59,9 47,41 Q35,80 10,97 Q24,103 46,100 Q67,114 108,106 L123,26Z");
        Shape(d,"#AC2733","M106,4 Q59,8 47,41 Q37,73 20,89 Q34,95 48,91 Q73,108 111,96 L124,24Z");
        Shape(d,"#7D1A23","M43,92 Q62,77 70,46 Q69,77 59,96 Q74,102 111,96 L115,12 Q82,17 68,31 Q61,69 43,92Z");
        Shape(d,null,cut,Ink,5);
        d.Pop();
    }
    static void Mantle(D d,string pose){
        switch(pose){
            case "turn": Panel(d,14,311,170,119,false);Panel(d,532,321,106,111,true);break;
            case "idle": Panel(d,16,309,131,117,false);Panel(d,524,309,131,117,true);break;
            case "heart":Panel(d,24,314,142,111,false);Panel(d,509,283,122,122,true);break;
            case "seed": Panel(d,23,292,119,113,false);Panel(d,521,321,136,112,true);break;
            case "ice":  Panel(d,30,314,119,117,false);Panel(d,515,306,120,119,true);break;
            case "shock":Panel(d,21,294,129,115,false);Panel(d,526,294,129,115,true);break;
            default: Panel(d,26,295,126,131,false);Panel(d,521,305,126,131,true);break;
        }
    }
    static void Buckle(D d,double x,double y){
        Oval(d,"#7D1A23",x,y,13,13,Ink,3.6);
        Oval(d,"#CFA046",x,y,8.6,8.6);
        Oval(d,"#E4C373",x-2.5,y-3,3,2);
    }
    static void Clasps(D d,string pose){
        switch(pose){
            case "idle": Buckle(d,134,349);Buckle(d,402,349);break;
            case "seed": Buckle(d,91,349);Buckle(d,361,361);break;
            case "ice": Buckle(d,110,350);Buckle(d,444,357);break;
            case "heart": Buckle(d,170,365);Buckle(d,449,351);break;
            case "shock":Buckle(d,158,346);Buckle(d,389,346);break;
            case "turn": Buckle(d,134,365);Buckle(d,462,367);break;
            default: Buckle(d,166,328);Buckle(d,376,332);break;
        }
    }
    static int[] Layer(int w,string pose,bool pins){
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            At(dc,0,0,w/544.0);
            if(pins)Clasps(dc,pose);else Mantle(dc,pose);
            dc.Pop();
        }
        var b=new RenderTargetBitmap(w,w,96,96,PixelFormats.Pbgra32);
        b.Render(visual);
        int[] layer=new int[w*w];b.CopyPixels(layer,w*4,0);return layer;
    }
    // Walk inward from outside only. Stop at the first solid ink pixel, even
    // when the next region inside is pure white fur or a paw.
    internal static int Edge(byte[] p,int w,int y,int dir){
        int x=dir==1?0:w-1;
        for(int n=0;n<w/2;n++,x+=dir){
            int i=(y*w+x)*4;
            if(p[i+3]>200&&p[i+2]<119&&p[i+1]<101&&p[i]<105)return x;
        }
        return -1;
    }
    static void Cape(byte[] p,int w,string pose,byte[] cloth){
        if(pose=="sleep"){
            // The arched back is already facing the viewer. Drape the cloth
            // over the jersey only, preserving the ears, cheek and sleeping paw.
            for(int k=0;k<cloth.Length;k++)if(cloth[k]>=2){
                int x=k%w,y=k/w;
                double arc=Pow((x-264)/184.0,2)+Pow((y-313)/172.0,2);
                Color c=arc>.97?Color.FromRgb(48,42,55):arc>.86||cloth[k]==2?
                    Color.FromRgb(207,160,70):x>394||y>213?Color.FromRgb(125,26,35):Color.FromRgb(172,39,51);
                p[4*k]=c.B;p[4*k+1]=c.G;p[4*k+2]=c.R;
            }
            return;
        }
        bool side=pose=="stride";
        var layer=side?null:Layer(w,pose,false);
        int start=side?482:w/2,end=side?642:w*83/100;
        for(int y=start;y<end;y++)for(int dir=1;dir>=(side?1:-1);dir-=2){
            int stop=Edge(p,w,y,dir);
            if(stop<0)continue;
            for(int x=dir==1?0:w-1;x!=stop;x+=dir){
                int k=y*w+x,i=k*4;
                if(side){p[i]=p[i+1]=p[i+2]=p[i+3]=0;continue;}
                int color=layer[k],a=(int)((uint)color>>24);
                if(a==0||a<255&&p[i+3]>a)continue;
                for(int j=0;j<3;j++)p[i+j]=(byte)Min(255,((color>>(8*j))&255)*255/a);
                p[i+3]=(byte)a;
            }
        }
        if(side){
            // Only the near shoulder clasp is visible in profile.
            for(int y=580;y<629;y++)for(int x=151;x<202;x++){
                int k=y*w+x;
                double radius=Sqrt((x-176)*(x-176)+(y-604)*(y-604));
                if(radius>23||cloth[k]<2)continue;
                Color c=radius>17?Color.FromRgb(66,46,43):radius>13?Color.FromRgb(125,26,35):Color.FromRgb(207,160,70);
                p[4*k]=c.B;p[4*k+1]=c.G;p[4*k+2]=c.R;
            }
            return;
        }
        var pins=Layer(w,pose,true);
        for(int k=0;k<pins.Length;k++){
            int a=(int)((uint)pins[k]>>24);
            if(a==0||p[4*k+3]<250||cloth[k]<2&&!(p[4*k+2]>=120&&p[4*k+1]<60&&p[4*k]<65))continue;
            for(int j=0;j<3;j++)p[4*k+j]=(byte)Min(255,((pins[k]>>(8*j))&255)+p[4*k+j]*(255-a)/255);
        }
    }
    static void Lens(D d,double x,double y,double width,double height,bool right){
        At(d,x,y);
        d.PushTransform(new ScaleTransform((right?-1:1)*width/100,height/80));
        Shape(d,"#FDC653","M-105,-55 Q-84,-90 70,-73 Q111,-70 97,-19 C89,37 69,80 0,79 Q-85,83 -99,4Z","#301C24",9);
        Shape(d,"#191420","M-93,-46 Q-83,-72 73,-60 Q97,-52 79,-11 C70,48 45,68 -13,66 Q-88,61 -93,-46Z");
        Shape(d,"#43394B","M-91,-43 Q-83,-69 73,-59 Q89,-54 83,-31 Q-3,-31 -76,19Z");
        Shape(d,"#FBFAF3","M-64,-38 L-37,-43 -72,6 -77,-12Z M-19,-45 L-5,-45 -46,11 -58,11Z");
        Shape(d,"#E7373B","M-61,36 Q0,86 61,29 Q13,99 -61,36Z");
        d.Pop();d.Pop();
    }
    static readonly Dictionary<string,DrawingGroup> glasses=new Dictionary<string,DrawingGroup>();
    internal static void WarmShades(string pose){
        if(pose=="ice"||glasses.ContainsKey(pose))return;
        var group=new DrawingGroup();
        using(var dc=group.Open())DrawShades(dc,pose);
        group.Freeze();glasses[pose]=group;
    }
    internal static void Shades(D d,string pose){
        if(pose=="ice")return;
        if(!glasses.TryGetValue(pose,out var drawing)){
            WarmShades(pose);drawing=glasses[pose];
        }
        d.DrawDrawing(drawing);
    }
    static void DrawShades(D d,string pose){
        if(pose=="ice")return; // painted sunglasses
        double x=492,y=397,u=766,v=397,w=99,h=83,far=1;
        switch(pose){
            case "reach":x=215;y=155;u=344;v=164;w=40;h=33;break;
            case "yay":x=214;y=165;u=345;v=173;w=44;h=32;break;
            case "heart":x=236;y=203;u=350;v=182;w=40;h=34;far=.88;break;
            case "shock":x=224;y=198;u=321;v=198;w=35;h=26;break;
            case "sleep":x=181;y=343;u=308;v=344;w=42;h=24;break;
            case "seed":x=188;y=166;u=295;v=184;w=40;h=35;break;
            case "turn":x=681;y=416;u=972;v=404;w=112;h=72;far=.78;break;
            case "stride":x=643;y=299;u=845;v=274;w=83;h=70;far=.66;break;
        }
        double gap=Sqrt((u-x)*(u-x)+(v-y)*(v-y));
        double k=pose=="stride"||pose=="turn"||pose=="idle"?1:1254.0/544;
        At(d,x*k,y*k,k,Atan2(v-y,u-x)*180/PI);
        // Positions for the small cels are expressed in their native 544 canvas.
        double arm=pose=="stride"?2.42:1.65;
        Line(d,"#3A2322",-w*.83,-h*.36,-arm*w,-h*.91,h*.34);
        Line(d,"#E33237",-w*.83,-h*.36,-arm*w,-h*.91,h*.16);
        if(far==1){
            Line(d,"#3A2322",gap+w*.83,-h*.36,gap+arm*w,-h*.91,h*.34);
            Line(d,"#E33237",gap+w*.83,-h*.36,gap+arm*w,-h*.91,h*.16);
        }
        Line(d,"#30202A",w*.72,-h*.34,gap-w*far*.72,-h*.34,h*.35);
        Line(d,"#FFCF57",w*.72,-h*.34,gap-w*far*.72,-h*.34,h*.19);
        Lens(d,gap,0,w*far,h*(.58+.42*far),true);Lens(d,0,0,w,h,false);
        d.Pop();
    }
    static BitmapSource helmet;
    static BitmapSource Helmet=>helmet??(helmet=Reduce(Sprite("pred"),240));
    internal static void WarmArmor(){
        var front=Helmet;
        foreach(var pose in Poses)WarmShades(pose);
        WarmShades("turn");WarmShades("stride");
    }
    public static void Cap(D d,int style,string pose){
        if(style==0)return;
        // Ear centre, brim depth, ear spacing and head roll in 1254-space.
        double x=628,y=224,scale=5.15,tilt=0;
        switch(pose){
            case "seed": x=675;y=236;scale=4.65;tilt=5.4;break;
            case "ice": x=577;y=248;scale=4.78;tilt=-1.5;break;
            case "heart": x=612;y=264;scale=4.55;tilt=-9.2;break;
            case "reach": x=689;y=style==4?235:232;scale=4.55;tilt=-2.7;break;
            case "yay": x=689;y=style==4?252:274;scale=4.55;tilt=-2.7;break;
            case "shock": x=617;y=238;scale=5.08;tilt=-1.4;break;
            case "sleep": x=574;y=580;scale=5.65;tilt=2.2;break;
            case "turn": x=671;y=206;scale=5.4;tilt=-1;break;
        }
        // The original sparkle is a foreground hairpin, including when the head turns.
        string pin=pose=="turn"?"M365,146 C389,146 362,214 445,235 Q473,245 445,258 Q388,268 375,336 Q365,359 354,334 Q343,270 285,259 Q261,247 287,235 Q340,219 354,157Z":
            pose=="idle"?"M315,130 C334,130 315,195 383,218 Q401,230 383,240 Q331,254 325,310 Q315,331 304,311 Q294,253 240,240 Q224,228 242,217 Q288,204 304,141Z":
            pose=="heart"?"M334,149 Q348,149 352,180 Q360,217 413,240 Q434,256 406,267 Q354,281 333,343 Q311,371 302,336 Q291,284 235,269 Q209,254 242,239 Q300,222 318,164Z":
            pose=="ice"?"M865,247 Q876,247 880,268 Q884,293 918,301 Q937,311 918,320 Q884,328 877,367 Q866,391 856,369 Q850,331 818,322 Q800,311 822,301 Q851,292 855,258Z":null;
        if(style==4)Shades(d,pose);
        if(pin!=null)d.PushClip(G("F0 M-500,-500 H1800 V1500 H-500Z "+pin));
        At(d,x,y,scale,tilt);
        if(style==1){
            Shape(d,"#AC9BE5","M-44,0 Q-28,-68 38,-46 Q54,-40 58,-14 Q43,-24 35,-18 L42,2Z",Ink,3);
            Shape(d,"#D6CCFF","M-35,-12 Q-12,-55 27,-42 Q-8,-39 -19,-9Z");
            Shape(d,"#F5EEFF","M-46,-6 Q0,-19 44,-6 Q51,0 44,9 Q0,-2 -46,9 Q-53,0 -46,-6Z",Ink,3);
            Oval(d,Paper,59,-13,12,12,Ink,3);Moon(d,-8,-27,.65);Star(d,18,-25,6);
        }else if(style==2){
            Shape(d,"#FFAE56","M-27,-26 L-21,-49 L-7,-39 L2,-56 L14,-40 L32,-48 L28,-26Z",Ink,3);
            Shape(d,"#5ECC98","M-51,8 Q-46,-42 -11,-39 C-2,-46 16,-43 23,-36 Q48,-31 51,8 Q0,-11 -51,8Z",Ink,3);
            Oval(d,"#93E6A1",0,-9,42,12,Ink,2.6);
            foreach(int i in new[]{-1,1}){
                Oval(d,Ink,22*i,-28,4.2,5.5);Oval(d,"#FFFFFF",22*i-1,-30,1.5,1.5);
                Oval(d,Ink,9*i,-11,2,2.4);
                At(d,i*26,-1);Shape(d,"#FFFEEC","M-6,0 L0,11 L6,1Z",Ink,2.5);d.Pop();
            }
        }else if(style==4){
            d.DrawImage(Helmet,new Rect(-62,-53,124,63));
        }else if(style==5){
            Line(d,Ink,0,-30,0,-53,5);
            Star(d,0,-53,11);
            Shape(d,"#96D8FF","M-50,4 C-49,-54 49,-54 50,4 Q0,-11 -50,4Z",Ink,3);
            Shape(d,"#E0F5FF","M-38,-10 Q-34,-31 -4,-31 Q-23,-23 -30,-11Z");
            Shape(d,"#FFDB78","M-52,-4 Q0,-19 52,-4 L48,7 Q0,-5 -48,7Z",Ink,2.6);
            foreach(int i in new[]{-1,1}){
                Oval(d,Gold,47*i,0,10,14,Ink,2.5);Oval(d,"#73B9F9",47*i,0,6,9,Ink,2);
            }
        }else{
            Shape(d,"#FFCD44","M-49,5 Q-46,-37 -8,-39 Q-14,-52 -4,-49 Q2,-47 4,-38 Q15,-54 20,-44 L14,-37 Q44,-32 48,5 Q0,-6 -49,5Z",Ink,3);
            Shape(d,"#FFF099","M-38,-12 Q-34,-30 -16,-31 Q-29,-23 -28,-14Z");
            foreach(int i in new[]{-1,1}){
                Oval(d,Ink,20*i,-19,3.8,5);
                Oval(d,"#FF9458",31*i,-9,6,3);
            }
            Shape(d,"#FF9933","M-19,-5 Q0,-18 19,-5 Q26,6 0,7 Q-25,6 -19,-5Z",Ink,3);
            Line(d,"#BD5923",-9,-1,9,-1,1.8);
        }
        d.Pop();if(pin!=null)d.Pop();
    }
    public static void Blush(D d){
        for(int s=-1;s<=1;s+=2){
            At(d,625+s*224,480);
            Oval(d,"#92FF8A94",0,0,83,31);
            for(int k=-1;k<=1;k++)Line(d,"#DF7178",k*29-7,12,k*29+7,-12,9);
            d.Pop();
        }
    }
}
