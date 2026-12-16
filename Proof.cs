using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Linq;
using static A;
using D=System.Windows.Media.DrawingContext;
using System.Diagnostics;
using System.Windows.Threading;
internal static class Proof {
    public static string folder=AppDomain.CurrentDomain.BaseDirectory;
    public static void Expect(bool condition,string label){
        if(!condition)throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    public static void Save(string name,int w,int h,Action<D> render,double dpi=1){
        var v=new DrawingVisual();RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
        using(var dc=v.RenderOpen()){render(dc);}
        var b=new RenderTargetBitmap((int)(w*dpi),(int)(h*dpi),96*dpi,96*dpi,PixelFormats.Pbgra32);b.Render(v);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));
        using(var file=File.Create(Path.Combine(folder,name+".png")))enc.Save(file);
    }
    internal static int[] Pixels(BitmapSource bmp){
        var b=new FormatConvertedBitmap(bmp,PixelFormats.Bgra32,null,0);
        var data=new int[b.PixelWidth*b.PixelHeight];b.CopyPixels(data,b.PixelWidth*4,0);return data;
    }
    static readonly int[] tones={0,0xA395E2,0x54B88D,0xFFCB46,0x39313E,0x63B8EC};
    static void CheckBadge(string pose,int style,BitmapSource source,int[] raw,int[] result){
        var patch=Closet.Patch(pose);
        var bounds=patch.Bounds;
        int count=0,black=0,white=0,green=0,wrong=0;
        // Check a two-pixel ring beyond the badge. Rectangular corners can
        // contain white paws, which must retain their original highlights.
        var rim=P(Ink,4);
        bounds.Inflate(2,2);
        int color=tones[style],cr=color>>16,cg=color>>8&255,cb=color&255;
        for(int y=(int)bounds.Top;y<bounds.Bottom;y++)
        for(int x=(int)bounds.Left;x<bounds.Right;x++){
            int i=y*source.PixelWidth+x,a=result[i],r=a>>16&255,g=a>>8&255,b=a&255;
            if(!patch.FillContains(new Point(x+.5,y+.5))){
                if(style!=0){
                    int c=raw[i],rr=c>>16&255,gg=c>>8&255,bb=c&255;
                    if((c&0xffffff)==0x422e2b&&a!=c)wrong++;
                    if(patch.StrokeContains(rim,new Point(x+.5,y+.5))){
                        if(rr>185&&gg>185&&bb>185&&r>185&&g>185&&b>185)white++;
                        if(gg>100&&gg>rr+60&&gg>bb+50&&a==c)green++;
                    }
                }
                continue;
            }
            count++;
            if((a>>24)!=(raw[i]>>24))wrong++;
            if(r<45&&g<45&&b<45)black++;
            if(r>190&&g>190&&b>190)white++;
            if(g>r+50&&g>b+48)green++;
            if(style==0)continue;
            if(style==4&&pose=="sleep"){
                // The finished cape crosses the former badge. Its trim must
                // follow the same arc all the way through, with no box cutout.
                double arc=Math.Pow((x-264)/184.0,2)+Math.Pow((y-313)/172.0,2);
                int expected=arc>.97?0x302A37:arc>.86?0xCFA046:0xAC2733;
                if((a&0xffffff)!=expected)wrong++;
                continue;
            }
            double v=(r+g+b)/(double)(cr+cg+cb);
            if(v<.60||v>1.39||Math.Abs(r-v*cr)>5||Math.Abs(g-v*cg)>5||Math.Abs(b-v*cb)>5)wrong++;
        }
        if(style==0){
            Expect(count>600&&black>30&&green>30&&white>0&&result.SequenceEqual(raw),
                pose+" original team badge "+black+"/"+green+"/"+white);
            return;
        }
        Expect(count>600&&wrong==0&&white==0&&green==0&&black==0,
            pose+" plain cloth "+style+" pixels "+count+" off-tone "+wrong+" dark "+black+" green "+green+" white "+white);
        if(style!=4)return;
        Save("detail_"+pose,160,135,d=>{
            var pic=Closet.Fabric(pose,4);
            d.DrawImage(pic,new Rect(80-bounds.Left-bounds.Width/2,67-bounds.Top-bounds.Height/2,pic.PixelWidth,pic.PixelHeight));
        },2);
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen())Closet.Shades(d,pose);
        Expect(pose=="ice"?(visual.Drawing==null||visual.Drawing.Bounds.IsEmpty):visual.Drawing.Bounds.Width>150,pose+" single pair of shades");
    }
    static void BadgeSheet(){
        Save("badges",6*182,10*152,d=>{
            var poses=Poses.Concat(new[]{"turn","stride"}).ToArray();
            for(int j=0;j<poses.Length;j++)for(int i=0;i<6;i++){
                var pose=poses[j];var pic=Closet.Fabric(pose,i);
                var b=Closet.Patch(pose).Bounds;
                double s=103/b.Height;
                At(d,91+182*i,76+152*j);
                d.PushClip(new RectangleGeometry(new Rect(-89,-74,178,148)));
                d.DrawImage(pic,new Rect(-s*(b.X+b.Width/2),-s*(b.Y+b.Height/2),s*pic.PixelWidth,s*pic.PixelHeight));
                d.Pop();d.Pop();
            }
        });
    }
    static void CapeSheet(){
        Save("cape",1440,1140,d=>{
            Box(d,"#BDDED7",0,0,1440,1140,0);
            for(int j=0;j<8;j++)Ham(d,Poses[j],180+j%4*360,352+375*(j/4),355,0,0,0,false,4);
            Stride.TurnPose(d,180,1110,348,1,4,.5);
            for(int j=1;j<4;j++)Stride.Draw(d,180+360*j,1100,310,1,j*.25,false,4,0,0,false,true);
        });
    }
    static bool[] CapeCheck(string pose,BitmapSource source,int[] raw,int[] pixels){
        int w=source.PixelWidth,h=source.PixelHeight;
        bool side=pose=="stride",sleep=pose=="sleep";
        var outside=new bool[raw.Length];int contacts=0,red=0,bad=0;
        for(int y=0;y<h;y++){
            if(sleep)break;
            if(side?(y<482||y>=642):(y<w/2||y>=w*83/100))continue;
            for(int dir=1;dir>=(side?1:-1);dir-=2){
                int x=dir==1?0:w-1;
                for(int n=0;n<w/2;n++,x+=dir){
                    int i=y*w+x,c=raw[i];
                    if((uint)c>>24>200&&(c>>16&255)<119&&(c>>8&255)<101&&(c&255)<105){
                        if(side){
                            if((uint)pixels[i-1]>>24>0)bad++;
                            contacts++;
                        }else{
                            int a=pixels[i-dir*4];
                            if((uint)a>>24>245&&(a>>16&255)>110&&(a>>8&255)<85){
                                contacts++;
                                for(int k=1;k<=3;k++)if((pixels[i-dir*k]>>8&255)>180)bad++;
                            }
                        }
                        break;
                    }
                    outside[i]=true;
                }
            }
        }
        if(side){
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){
                dc.DrawDrawing(Stride.Streamer(.25,true,false));
                dc.DrawImage(Closet.Fabric(pose,4),new Rect(0,0,w,h));
            }
            var rt=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            rt.Render(v);pixels=Pixels(rt);
            Expect(Stride.Streamer(.25,true,false).IsFrozen&&Stride.Streamer(.25,true,false)!=Stride.Streamer(.75,true,false),"two flowing cape extremes");
        }
        for(int i=0;i<pixels.Length;i++)if((outside[i]||sleep)&&(pixels[i]&0xffffff)==0xac2733)red++;
        Expect(red>100&&(sleep||contacts>25)&&bad==0,pose+" cape red "+red+" contacts "+contacts+" white gaps "+bad);
        return outside;
    }
    static void CheckMatte(){
        foreach(var key in new[]{"pred","champ"}){
            var p=Pixels(Sprite(key));
            int bright=0,whiteInterior=0;
            // Flood only through transparent pixels and the near-white sticker rim.
            var rim=new bool[p.Length];var q=new int[p.Length];int count=1;rim[0]=true;
            int[] offsets={-560,560,-1,1};
            for(int n=0;n<count;n++)foreach(int off in offsets){
                int k=q[n]+off;if(k<0||k>=p.Length||rim[k])continue;
                int c=p[k];if((uint)c>>24>120&&((c&255)<210||(c>>8&255)<210||(c>>16&255)<210))continue;
                rim[k]=true;q[count++]=k;
            }
            for(int i=560;i<p.Length-560;i++){
                int c=p[i];if((uint)c>>24<240)continue;
                if((c>>16&255)>245&&(c>>8&255)>230&&(c&255)<175)bright++;
                if((c&0xffffff)==0xffffff&&!rim[i])whiteInterior++;
            }
            Expect(bright==0&&whiteInterior==0&&new[]{0xcfa046,0xac2834,0xc7ccd4,0x302a37}.All(rgb=>p.Count(c=>(c&0xffffff)==rgb)>500),key+" matte, white interior "+whiteInterior);
        }
    }
    public static void CheckArt(){
        BadgeSheet();CapeSheet();CheckMatte();
        var reach=Img("reach");var raised=Pixels(reach);var happy=Pixels(Img("yay"));
        Expect(reach.PixelWidth==544&&reach.PixelHeight==544&&raised.Skip(300*544).SequenceEqual(happy.Skip(300*544)),"reach original body");
        Expect(!raised.Where((a,k)=>k%544<156&&k/544<144).Any(a=>(uint)a>>24>90&&((a>>16)&255)>210&&((a>>8)&255)>160&&(a&255)<70),"no happy star");
        Expect(raised.Where((c,i)=>{int x=i%544,y=i/544;
            return ((x>=120&&x<199&&y>=177&&y<230)||(x>=326&&x<=428&&y>=192&&y<239)||
              (x<226||x>322)&&y>=217&&y<290)&&c!=happy[i];}).Count()==0,"original whiskers and continuous cheek fur");
        Expect(raised.Where((c,i)=>i%544>=228&&i%544<=323&&i/544>=205&&i/544<284&&(c>>8&255)<166).Count()<475,"tiny pout");
        Expect(new[]{155*544+215,164*544+344}.All(i=>Enumerable.Range(-17,35).Sum(y=>Enumerable.Range(-17,35).Count(x=>(raised[i+y*544+x]>>8&255)<100))>810)&&
            !raised.Where((c,i)=>i%544>130&&i%544<410&&i/544>123&&i/544<260).Any(c=>(c&255)>(c>>16&255)+30&&(c&255)>(c>>8&255)+10),"dark eyes without blue tears");
        Expect(Pet.Prices[5]==480&&Pet.Prices.Max()==480,"premium outfit 480");
        foreach(string key in new[]{"stride","turn"}){
            var master=Sprite(key);int[] raw=Pixels(master);
            CheckBadge(key,0,master,raw,Pixels(Closet.Fabric(key,0)));
            for(int style=1;style<6;style++){
                int[] colored=Pixels(Closet.Fabric(key,style));int changed=0,leaked=0;
                var cape=style==4?CapeCheck(key,master,raw,colored):null;
                CheckBadge(key,style,master,raw,colored);
                for(int i=0;i<raw.Length;i++)if(raw[i]!=colored[i]){
                    if(cape!=null&&cape[i])continue;
                    changed++;int y=i/master.PixelWidth;
                    if(y<(key=="stride"?466:707)||y>(key=="stride"?731:1067)||(raw[i]>>24)!=(colored[i]>>24))leaked++;
                }
                Expect(changed>12000&&leaked==0,key+" fixed fur and facial pixels "+style);
            }
        }
        foreach(string pose in Poses){
            var master=Img(pose);
            var raw=Pixels(master);int w=master.PixelWidth;
            CheckBadge(pose,0,master,raw,Pixels(Closet.Fabric(pose,0)));
            var patch=Closet.Patch(pose);
            for(int style=1;style<6;style++){
                int[] tint=Pixels(Closet.Fabric(pose,style));
                int painted=0,leaks=0,miss=0;
                var cape=style==4?CapeCheck(pose,master,raw,tint):null;
                CheckBadge(pose,style,master,raw,tint);
                for(int k=0;k<raw.Length;k++){
                    int c=raw[k],x=k%w,y=k/w,r=(c>>16)&255,g=(c>>8)&255,b=c&255;
                    bool prop=pose=="heart"&&x>=234&&x<=393&&y<368||
                        pose=="ice"&&x>=467&&x<=561&&y>=413&&y<=494||
                        pose=="seed"&&x>=152&&x<=203&&y<=375;
                    if(cape!=null&&cape[k])continue;
                    if(tint[k]!=c){
                        painted++;
                        if(!prop&&(c&0xffffff)!=0x422e2b&&patch.Bounds.Contains(x+.5,y+.5)&&patch.FillContains(new Point(x+.5,y+.5)))continue;
                        if(prop||(tint[k]>>24)!=(c>>24)||(c&0xffffff)==0x422e2b||
                           (r>=180&&g>=165&&b>=160)||y<w*(pose=="sleep"?.22:.47))leaks++;
                    }else if(!prop&&(uint)c>>24>235&&g>85&&g>r+30&&g>b+25)miss++;
                }
                Expect(painted>5000&&leaks==0&&miss==0,pose+" style "+style+" cloth "+painted+" protected "+leaks+" missed trim "+miss);
            }
        }
        // On the alpha mask every toe and hat must touch the main silhouette.
        Expect(Closet.Names[4]=="猎杀第一"&&Sprite("pred").PixelWidth==560&&Sprite("champ").PixelWidth==560,"helmet pair");
        var armor=Pixels(Closet.Fabric("idle",4));
        Expect(armor.Count(z=>(uint)z>>24>200&&(z&255)>((z>>16)&255)&&((z>>16)&255)<80)>1500&&
            armor.Count(z=>((z>>16)&255)>180&&((z>>8)&255)<65)>300&&
            armor.Count(z=>((z>>16)&255)>200&&((z>>8)&255)>145&&(z&255)<90)>350,"carbon red gold jersey");
        foreach(double factor in new[]{.6,1.6}){
            int size=320;int[] buf=new int[size*size];int overshoot=0,gaps=0;
            double track=Stride.Track*factor;
            for(int outfit=0;outfit<6;outfit++)for(int step=0;step<24;step++){
                var vis=new DrawingVisual();
                using(var dc=vis.RenderOpen())Stride.Draw(dc,160,160+track,Stride.WheelSize*factor,1,step/24.0,true,outfit);
                var bmp=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);bmp.Render(vis);bmp.CopyPixels(buf,size*4,0);
                double outer=0;
                for(int z=0;z<buf.Length;z++){
                    if((uint)buf[z]>>24<90)continue;
                    double dx=z%size-159.5,dy=z/size-159.5;
                    outer=Math.Max(outer,Math.Sqrt(dx*dx+dy*dy));
                }
                if(outer>track+2*factor+.5)overshoot++;
                if(outer<track-2*factor-.5)gaps++;
            }
            Console.WriteLine("scale "+factor+" overshoot "+overshoot+" gap "+gaps);
            Expect(overshoot==0&&gaps==0,"scaled tread "+factor);
        }
        Expect(Mini("idle",4).PixelWidth==260&&Mini("idle",4,true).PixelWidth==420,"two prefiltered levels");
        const int n=200;
        var q=new int[n*n];var px=new int[n*n];int detached=0,over=0,gap=0,oversize=0;
        for(int style=0;style<6;style++)for(int mode=0;mode<2;mode++)for(int k=0;k<24;k++){
            bool wheel=mode==1;
            var v=new DrawingVisual();double w=wheel?Stride.WheelSize:162;
            using(var dc=v.RenderOpen())Stride.Draw(dc,100,172,w,k%2==0?1:-1,k/24.0,wheel,style,0,0,k==4);
            var rt=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);rt.Render(v);rt.CopyPixels(px,n*4,0);
            int top=n,low=0,left=n,right=0;double outer=0;
            for(int z=0;z<px.Length;z++){
                if((uint)px[z]>>24<90){px[z]=0;continue;}
                int x=z%n,y=z/n;
                top=Math.Min(y,top);low=Math.Max(y,low);left=Math.Min(left,x);right=Math.Max(right,x);
                if(wheel)outer=Math.Max(outer,Math.Sqrt((x-99.5)*(x-99.5)+(y-99.5)*(y-99.5)));
            }
            if(wheel?outer>74:low>173){over++;if(style==0)Console.WriteLine($"over: wheel={wheel}, k={k}, bottom={low}, r={outer}");}
            if(wheel?outer<70:low<169)gap++;
            if(!wheel&&style==0){
                double ratio=(right-left+1.0)/(low-top+1);
                if(ratio<1.12||ratio>1.22)oversize++;
            }
            if(top<=0||left<=0||right==n-1)throw new Exception($"clipped sprite {style} {k} {left} {right} {top}");
            for(int j=0;j<px.Length;j++)if(px[j]!=0){
                int tail=1;q[0]=j;px[j]=0;
                for(int head=0;head<tail;head++)for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++){
                    int idx=q[head]+a*n+b;
                    if(px[idx]!=0){q[tail++]=idx;px[idx]=0;}
                }
                if(tail>5&&tail<1600)detached++;
            }
        }
        Console.WriteLine($"288 poses: separate parts {detached}, overshoot {over}, floating {gap}, off ratio {oversize}");
        Expect(detached==0,"attached paws and hats");
        Expect(over==0&&gap==0,"ground and wheel contact");
        Expect(oversize==0,"round classic proportions");
    }
    // Pump the actual WPF compositor independently of the stopped pet timer.
    public static void VerifyFrames(MiniGame game,Func<double> time){
        var loop=new DispatcherFrame();
        var limit=new DispatcherTimer(DispatcherPriority.Send){Interval=TimeSpan.FromSeconds(2)};
        int moving=0,stopped=0;
        double before=time(),last=before;
        game.paused=false;
        EventHandler sample=(s,e)=>{
            if(moving<5){
                if(time()>last){moving++;last=time();}
                if(moving==5)game.paused=true;
            }else if(++stopped>=3)loop.Continue=false;
        };
        limit.Tick+=(s,e)=>loop.Continue=false;
        CompositionTarget.Rendering+=sample;limit.Start();
        try{Dispatcher.PushFrame(loop);}
        finally{limit.Stop();CompositionTarget.Rendering-=sample;game.paused=false;}
        Expect(moving==5&&last>before&&stopped>=3&&time()==last,game.Title+" live composition and pause");
    }
    public static void Memory(){
        // Keep only rendered surfaces alive, as in a wardrobe session.
        var visual=new DrawingVisual();
        var canvas=new RenderTargetBitmap(330,330,96,96,PixelFormats.Pbgra32);
        for(int style=0;style<6;style++){
            foreach(string pose in Poses){
                using(var dc=visual.RenderOpen())Ham(dc,pose,165,314,164,0,0,0,false,style);
                canvas.Render(visual);
            }
            using(var dc=visual.RenderOpen()){
                Stride.Draw(dc,165,314,164,1,.3,false,style);
                Stride.TurnPose(dc,165,314,164,1,style,.4);
            }
            canvas.Render(visual);
        }
        GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
        using(var p=Process.GetCurrentProcess())
            Console.WriteLine("6 outfits, 60 poses, working set {0:F1} MiB, private {1:F1} MiB, managed {2:F1} MiB",p.WorkingSet64/1048576.0,p.PrivateMemorySize64/1048576.0,GC.GetTotalMemory(false)/1048576.0);
    }
    public static void Run(){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(Environment.GetCommandLineArgs().Contains("--online")){
            var release=Package.Check();
            Expect(release.build==Package.Current,"live manifest matches this build");
            using(var zip=new MemoryStream())
            using(var exe=new MemoryStream()){
                Releases.Download(release.build,zip,release.zipLength);zip.Position=0;
                release.Unpack(zip,exe);exe.Position=0;
                Expect(Package.Digest(exe)==release.hash,"live ZIP and EXE match signed hashes");
            }
            app.Shutdown();return;
        }
        if(Environment.GetCommandLineArgs().Contains("--updates")){
            new Pet().VerifyUpdate();app.Shutdown();return;
        }
        if(Environment.GetCommandLineArgs().Contains("--badges")){BadgeSheet();app.Shutdown();return;}
        if(Environment.GetCommandLineArgs().Contains("--cape")){CapeSheet();app.Shutdown();return;}
        if(Environment.GetCommandLineArgs().Contains("--memory")){Memory();app.Shutdown();return;}
        if(Environment.GetCommandLineArgs().Contains("--motion")){
            new Pet().Film();app.Shutdown();return;
        }
        if(Environment.GetCommandLineArgs().Length>1){
            var w=new Window{Title="桌宠测试窗",Width=486,Height=278,Left=SystemParameters.WorkArea.Left+205,Top=SystemParameters.WorkArea.Top+245,ShowActivated=false,ShowInTaskbar=true,Content=new System.Windows.Controls.TextBlock{Text="测试窗口 · 验证爬窗与跟随",Margin=new Thickness(36),FontSize=18}};
            var deadline2=new DispatcherTimer(){Interval=TimeSpan.FromSeconds(12)};
            deadline2.Tick+=(ss,ee)=>app.Shutdown();deadline2.Start();
            w.ContentRendered+=(ss,ee)=>File.WriteAllText(Path.Combine(folder,"handle.txt"),new System.Windows.Interop.WindowInteropHelper(w).Handle.ToInt64().ToString());
            var commands=new DispatcherTimer(){Interval=TimeSpan.FromMilliseconds(80)};
            commands.Tick+=(ss,ee)=>{
                string signal;try{signal=File.ReadAllText(Path.Combine(folder,"action.txt"));}catch(IOException){return;}
                if(signal=="close"){app.Shutdown();return;}
                if(signal=="min"){w.WindowState=WindowState.Minimized;return;}
                if(signal=="move"){w.Left=SystemParameters.WorkArea.Left+250;w.Top=SystemParameters.WorkArea.Top+270;}
            };
            commands.Start();
            w.Closed+=(ss,ee)=>app.Shutdown();
            app.Run(w);return;
        }
        var pet=new Pet();
        pet.StartCheck();
        var deadline=new DispatcherTimer(){Interval=TimeSpan.FromSeconds(1.1)};
        deadline.Tick+=(s,e)=>{
            deadline.Stop();
            try{pet.Check();}catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
            finally{pet.Exit();}
        };
        deadline.Start();
        app.Run();
    }
}
internal partial class Pet {
    public void ChaseBench(){
        cfg=Path.Combine(Proof.folder,"chase.ini");
        work=new Rect(0,0,1100,620);nextScreen=99999;sneakEnabled=false;esport=1;
        scale=100;Closet.Current=4;Layout();x=410;y=Ground;MoveToPet();
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.Linear);
        var surface=new RenderTargetBitmap((int)Math.Ceiling(Width),(int)Math.Ceiling(Height),96,96,PixelFormats.Pbgra32);
        Stride.WarmRun(4,Size);
        int startBakes=Stride.Bakes,startMini=MiniBakes;
        Bait(new Point(820,128));Tease(3);
        int running=0,jumping=0;
        Action<int> frame=i=>{
            int part=i%200;
            Bait(new Point(part<50?900:part<100?130:x,140));
            Step(1.0/120);
            if(dash)running++;else if(baitLift>0)jumping++;
            if(clock+.3>=showUntil)Say(Pleas[1],2);
            using(var dc=visual.RenderOpen())Paint(dc);
        };
        for(int i=0;i<200;i++)frame(i);
        int baked=Stride.Bakes;
        Proof.Expect(startBakes==baked&&startMini==MiniBakes,"chase warm start zero misses");
        for(int pass=0;pass<2;pass++){
            running=jumping=0;
            var sw=Stopwatch.StartNew();
            for(int i=0;i<1000;i++){
                frame(i);
                if(pass==1){surface.Clear();surface.Render(visual);}
            }
            sw.Stop();
            Console.WriteLine("Chase {0} 1000 frames {1:F2} ms, {2:F4} ms/frame; {3}x{4} run={5} jump={6} misses={7}",
                pass==0?"Step+Paint":"Step+Paint+raster",sw.Elapsed.TotalMilliseconds,sw.Elapsed.TotalMilliseconds/1000,
                surface.PixelWidth,surface.PixelHeight,running,jumping,Stride.Bakes-baked);
            if(pass==1)Proof.Expect(sw.Elapsed.TotalMilliseconds<2500,"chase raster budget");
            Proof.Expect(Frantic&&running>300&&jumping>300&&Stride.Bakes==baked,"chase benchmark "+pass);
        }
        Proof.Expect(Proof.Pixels(surface).Any(v=>v!=0),"chase full raster pixels");
        CancelTrip();
    }
    void CheckSlowDrag(){
        int style=Closet.Current;double initial=x;
        Closet.Current=4;Stride.WarmRun(4,Size);
        int bakes=Stride.Bakes,images=MiniBakes;
        var vis=new DrawingVisual();
        x=work.Left+120;sideView=0;
        bool smooth=true;
        Action frame=()=>{
            double before=sideView;
            Step(1.0/120);
            smooth&=Math.Abs(sideView-before)<=1.0/120/Stride.Turn+.00001;
            using(var dc=vis.RenderOpen())Paint(dc);
        };
        MoveBaitFast(new Point(x+25,y-10));frame();
        Proof.Expect(!dash&&pose=="idle","no start in dead zone");
        int paints=nut.refreshCalls;
        nut.Place(x,y-110,work);
        int calls=nut.positionCalls;
        for(int i=0;i<1000;i++)nut.Place(x,y-110,work);
        Proof.Expect(calls>0&&calls==nut.positionCalls,"1000 duplicate points zero native moves");
        var burst=Stopwatch.StartNew();
        for(int i=0;i<2000;i++)MoveBaitFast(new Point(x+50+i%70,y-120));
        burst.Stop();
        int moves=nut.positionCalls-calls;
        Console.WriteLine($"Input burst 2000 events in {burst.Elapsed.TotalMilliseconds:F3} ms, native moves {moves}, refresh {nut.refreshCalls-paints}");
        Proof.Expect(moves<=1+burst.Elapsed.TotalMilliseconds/2.5&&paints==nut.refreshCalls,"coalesced burst without repaint");
        lastBaitMove=-1;FlushBait();
        Proof.Expect(!baitPending&&Math.Abs(nut.Left+31-baitX)<1.1,"flush last pointer");
        MoveBaitFast(new Point(x+80,y-10));frame();
        double started=dashStart;int switches=0;
        for(int i=0;i<360;i++){
            MoveBaitFast(new Point(x+12+i%14,y-10));frame();
            if(!dash||face!=1||dashStart!=started)switches++;
        }
        Proof.Expect(switches==0&&Frantic&&sideView==1,"360 slow frames no restart");
        for(int i=0;i<9;i++){Bait(new Point(x-5,y-10));frame();}
        Proof.Expect(dash&&face==1,"settling waits and ignores tiny reverse");
        for(int i=0;i<22;i++){Bait(new Point(x,y-10));frame();}
        Proof.Expect(!dash&&sideView==0&&pose=="reach"&&smooth,"continuous side transition");
        Bait(new Point(x,y-Size));for(int i=0;i<20;i++)frame();
        Proof.Expect(pose=="reach"&&baitLift>0,"jump uses reach");
        DropSeed(new Point(x,y-15));for(int i=0;i<100;i++)frame();
        Proof.Expect(pose=="seed"&&Stride.Bakes==bakes&&MiniBakes==images,"warm chase through catch zero new tiles");
        CancelTrip();Wake();Closet.Current=style;x=initial;MoveToPet();
    }
    public void Film(){
        // Isolated animation renders. Only the test build has this entry point.
        cfg=Path.Combine(Proof.folder,"film.ini");work=new Rect(0,0,710,290);
        nextScreen=9999;sneakEnabled=false;esport=1;clock=3;blinkAt=5.36;
        x=120;y=Ground;Layout();MoveToPet();
        Directory.CreateDirectory(Path.Combine(Proof.folder,"frames"));
        var bg=new LinearGradientBrush(Color.FromRgb(187,227,221),Color.FromRgb(255,235,200),45);
        Action<D> actor=d=>{At(d,Left,Top);Paint(d);d.Pop();};
        yard=new Yard(this);yard.Left=0;yard.Top=0;
        place=1;roundTime=clock;hits=0;lastWin=lastBeat=-100;x=Yard.Centers[1];y=Yard.WheelY+Stride.Track;MoveToPet();
        for(int f=0;f<125;f++){
            clock=roundTime+f/25.0;VisitStep(.04);AdvanceView(.04);
            if(f==25||f==75)Beat();
            Proof.Save("frames/w"+f.ToString("D3"),Yard.W,270,d=>{
                d.DrawRectangle(bg,null,new Rect(0,0,Yard.W,270));yard.Paint(d);actor(d);
            },1.25);
        }
        LeaveYard();sideView=0;fxStart=-100;clock=10;x=117;y=Ground;blinkAt=11.81;nextTrip=100;
        wish=2;MoveToPet();Closet.Current=4;
        Bait(new Point(210,128));
        for(int f=0;f<225;f++){
            if(f<30)Bait(new Point(210+380*Ease(f/23.0),118+8*Math.Sin(f*.19)));
            else if(f<53)Bait(new Point(590-195*Ease((f-30)/14.0),109));
            else if(f==53)DropSeed(new Point(395,148));
            else if(f==69){
                Proof.Expect(!Frantic&&Flight==1&&GrabSeed(new Point(395,249))&&Frantic,"film ground steal triggers panic");
            }
            else if(f>69&&f<94)Bait(new Point(395-280*Ease((f-69)/8.0),249-194*Ease((f-69)/7.0)));
            else if(f>=94&&f<135)Bait(new Point(115+482*Ease((f-94)/11.0),55-10*Ease((f-94)/16.0)));
            else if(f>=135&&f<166)Bait(new Point(597-470*Ease((f-135)/11.0),45+78*Ease((f-135)/9.0)));
            else if(f==166)DropSeed(new Point(127,123));
            lastBaitMove=-1;Step(.02);Step(.02);
            if(f==127)Proof.Expect(pose=="reach"&&baitLift>0&&!dash,"film frantic reach");
            Proof.Save("frames/d"+f.ToString("D3"),710,290,d=>{
                d.DrawRectangle(bg,null,new Rect(0,0,710,290));actor(d);
                if(toy||baiting){At(d,nut.Left,nut.Top);DrawToy(d);d.Pop();}
            });
        }
        Proof.Expect(!baiting&&!toy&&pose=="seed","film ends eating seed");
        // Synchronized unshaded and armored views share a baseline.
        string[] daily={"idle","heart","yay","shock","reach","seed","ice","sleep"};
        for(int f=0;f<200;f++){
            int i=f/25;double t=(f%25)/25.0;
            Proof.Save("frames/a"+f.ToString("D3"),640,350,d=>{
                d.DrawRectangle(bg,null,new Rect(0,0,640,350));
                double wave=Math.Sin(Math.PI*2*t),hop=i==4?30*Math.Pow(wave,2):i==2?18*Math.Abs(wave):0;
                for(int a=0;a<2;a++){
                    double cx=164+a*312;
                    Oval(d,"#26074A45",cx,299,85-hop*.4,9);
                    Ham(d,daily[i],cx,298-hop,247,i==7?0:wave*2,.012*wave,wave*.7,f==13||f==14,a*4);
                    if(i==4)Seed(d,cx+wave*22,20,13,12);
                }
            });
        }
        var runner=new Runner(36,4);
        for(int f=0;f<175;f++){
            if(f==38||f==77||f==117||f==156)runner.Jump();
            runner.Tick(.04);
            Proof.Save("frames/r"+f.ToString("D3"),Runner.W,Runner.H,runner.Paint,1.25);
        }
        runner.Close();
    }
    public void StartCheck(){
        cfg=Path.Combine(Proof.folder,"startup.ini");
        Begin();esport=1;ChangeQuiet(false);
    }
    public void Check(){
        int savedDress=Closet.Current;
        new Pet().ChaseBench();Closet.Current=savedDress;
        Proof.Expect(IsVisible&&tray.Visible&&timer.IsEnabled&&clock>.1&&virtualDpi>0&&PresentationSource.FromVisual(this)!=null,"native startup, timer and tray");
        down=true;Pulse();
        Proof.Expect(composing,"active desktop subscribed");
        var pump=new DispatcherFrame();
        var wake=new DispatcherTimer(DispatcherPriority.Send){Interval=TimeSpan.FromMilliseconds(300)};
        wake.Tick+=(s,e)=>pump.Continue=false;
        var oldStamp=frameStamp;double oldClock=clock;
        wake.Start();Dispatcher.PushFrame(pump);wake.Stop();
        Proof.Expect(frameStamp!=oldStamp&&clock>oldClock,"desktop composition advances");
        down=false;follow=trip=dash=false;look=0;cursor=new Point(x,y);blinkAt=clock+2;Pulse();
        Proof.Expect(!composing,"idle listener off");
        asleep=true;Pulse();Proof.Expect(!composing,"sleep listener off");asleep=false;
        panel.Show();Proof.Expect(composing,"pocket uses desktop composition");panel.Hide();
        ChangeQuiet(true);Proof.Expect(!composing&&timer.Interval.TotalMilliseconds==250,"quiet listener off");ChangeQuiet(false);
        timer.Stop();sneakEnabled=false;scale=100;pinned=false;love=0;best=0;Closet.Current=0;
        Proof.Expect(work.Contains(x,y),"inside visible workspace");
        cfg=Path.Combine(Proof.folder,"test.ini");
        work=ScreenFor(Pointer());x=work.Left+work.Width*.6;y=Ground;
        Layout();MoveToPet();rng=new Random(7);
        esport=0;Proof.Save("panel",Pocket.W,Pocket.H,panel.Paint,1.5);
        Proof.Save("poses",900,400,d=>{
            Box(d,"#A2DAD0",0,0,900,400,0);
            for(int i=0;i<7;i++)Ham(d,Poses[i],(i%4)*224+112,i<4?183:383,184,0,0,i==0?1:0);
            Ham(d,"idle",784,383,184,0,0,-1,true);
        });
        Proof.Save("desktop",676,590,d=>{
            var bg=new LinearGradientBrush(Color.FromRgb(177,224,218),Color.FromRgb(246,242,207),65);
            d.DrawRectangle(bg,null,new Rect(0,0,676,590));
            At(d,293,33);panel.Paint(d);d.Pop();
            Oval(d,"#280E4C34",156,376,78,8);
            Ham(d,"idle",156,375,235,0,0,.3);
            Bubble(d,"左键摸摸 · 右键玩耍",156,119,165);
        },1.5);
        esport=1;var rain=new Rain(28);
        rain.hx=196;rain.time=10.6;rain.score=16;rain.streak=3;rain.cheer=.27;rain.bonus=3;
        rain.drops.Add(new Drop(95,137,143,false){Spin=29});
        rain.drops.Add(new Drop(339,201,130,true){Spin=-17});
        rain.drops.Add(new Drop(251,92,132,false){Spin=48});
        Proof.Save("rain",Rain.W,Rain.H,rain.Paint,1.5);
        rain.cheer=0;Proof.Save("catch",Rain.W,Rain.H,rain.Paint);
        Proof.Save("walk",850,212,d=>{
            Box(d,"#DCF3E5",0,0,850,212,14);
            for(int i=0;i<4;i++){
                double px=102+i*213;
                Oval(d,"#24204728",px,181,57,6);
                if(i==1)Seed(d,px+74,115,17,25);
                Ham(d,new[]{"heart","idle","seed","sleep"}[i],px,181-(i==1?26:0),156,i==1?7:0);
                if(i==0){Heart(d,44,47,13);Heart(d,157,36,9);}
            }
        });
        rain.Reset();rain.time=.1;rain.spawn=100;rain.hx=rain.target=200;
        rain.drops.Add(new Drop(200,Rain.Rim-8,160,true));rain.Tick(.02);
        Proof.Expect(rain.score==3,"gold seed");
        rain.paused=true;double time0=rain.time;rain.Tick(.2);Proof.Expect(rain.time==time0,"pause");rain.paused=false;
        for(int i=0;i<4;i++){rain.drops.Add(new Drop(200,Rain.Rim-8,160,false));rain.Tick(.02);}
        Proof.Expect(rain.streak==5&&rain.score==9,"5 catches");
        rain.drops.Add(new Drop(20,340,200,false));rain.Tick(.02);Proof.Expect(rain.streak==0,"miss");
        rain.Reset();int rewards=0;rain.Reward=(s)=>rewards++;
        for(int i=0;i<1970;i++){if(rain.drops.Count>0)rain.target=rain.drops[0].X;rain.Tick(1.0/60);}
        Proof.Expect(rain.done&&rain.best>=rain.score&&rain.score>25&&rewards==1,"full round "+rain.score);
        Proof.Save("result",Rain.W,Rain.H,rain.Paint);
        rain.Close();
        Proof.Save("styles",1200,990,d=>{
            Box(d,"#E7F4ED",0,0,1200,990,12);
            for(int a=0;a<6;a++)for(int i=0;i<Poses.Length;i++)
                Ham(d,Poses[i],75+150*i,159+165*a,147,0,0,0,false,a);
        });
        Proof.Save("profiles",1290,492,d=>{
            Box(d,"#DAF1E7",0,0,1290,492,10);
            for(int a=0;a<6;a++)for(int i=0;i<2;i++){
                double px=108+214*a,py=227+i*234;
                Oval(d,"#220C4735",px,py,80,6);
                Stride.Draw(d,px+(a==4?(i==0?9:-9):0),py,a==4?181:195,i==0?1:-1,(a+i*4)/8.0,false,a,0,0,i==1&&a==0);
            }
        });
        Proof.Save("fits",1380,245,d=>{
            Box(d,"#B2DACE",0,0,1380,245,5);
            for(int a=0;a<6;a++){
                double px=115+230*a;
                Oval(d,"#B4ECD4",px,120,108,108,Ink,3);
                At(d,px,228,1.5);Stride.Draw(d,0,0,Stride.WheelSize,1,.64,true,a);d.Pop();
            }
        });
        Proof.Save("turns",1290,245,d=>{
            Box(d,"#4E6F6B",0,0,1290,245,5);
            for(int a=0;a<6;a++)Stride.TurnPose(d,108+a*214,220,182,1,a,.5);
        });
        Proof.Save("qa_all_hats",1180,2248,d=>{
            Box(d,"#FDF7ED",0,0,1180,2248,0);
            string[] rows=Poses.Concat(new[]{"turn","stride"}).ToArray();
            for(int style=1;style<=5;style++){
                int cx=190+(style-1)*220;
                T(d,Closet.Names[style],cx,24,19);
                for(int j=0;j<rows.Length;j++){
                    int fy=248+j*220;
                    if(style==1)T(d,rows[j],42,fy-92,16,Sub);
                    Box(d,(j+style)%2==0?"#DEF1E9":"#F7E5DC",cx-107,fy-199,214,214,15);
                    if(rows[j]=="stride")Stride.Draw(d,cx+(style==4?9:0),fy,style==4?176:190,1,.37,false,style);
                    else if(rows[j]=="turn")Stride.TurnPose(d,cx,fy,183,1,style,.5);
                    else Ham(d,rows[j],cx,fy,178,0,0,0,false,style);
                }
            }
        });
        Proof.CheckArt();
        nextScreen=999;clock=4;
        Action<double> run=(sec)=>{for(int i=0;i<(int)(sec*60);i++)Step(1.0/60);};
        BeginTouch(new Point(x,y-Size*.71));Release(this,null);
        Proof.Expect(pose=="heart","pat head");
        BeginTouch(new Point(x,y-Size*.71));Release(this,null);
        Proof.Expect(pose=="yay","double tap");
        run(2);BeginTouch(new Point(x,y-Size*.54));Release(this,null);
        Proof.Expect(pose=="shock"&&speech=="阿嚏！","nose tap");
        run(2);BeginTouch(new Point(x,y-Size*.6));Motion(new Point(x-40,y-Size*.6-124));
        Proof.Expect(drag&&pose=="shock"&&y<Ground-100,"pick up");
        Release(this,null);run(3);Proof.Expect(!drag&&!air&&y==Ground,"release");
        double orig=x;
        Toss();run(.28);Proof.Expect(dash&&y==Ground&&stride>0,"side run for distant seed");run(1.35);Proof.Expect(pose=="seed"&&!toy&&!nut.IsVisible&&Math.Abs(x-orig)>50,"pursuit");
        run(4);Proof.Expect(pose=="idle","eat then idle");
        x=work.Left+work.Width*.5;orig=x;
        Toss();run(.1);
        // Drive the real routed handlers. The isolated desktop may not expose a mouse device.
        Action<RoutedEvent> button=evt=>nut.view.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=evt});
        button(Mouse.MouseDownEvent);
        Proof.Expect(baiting&&!toy&&(nut.IsMouseCaptured||seedPolling),
            nut.IsMouseCaptured?"ordinary seed captures mouse":"ordinary seed tracks press without WPF capture");
        if(nut.IsMouseCaptured)nut.ReleaseMouseCapture();
        else nut.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.LostMouseCaptureEvent});
        Proof.Expect(!baiting&&toy&&!seedPolling&&!nut.IsMouseCaptured,"capture loss releases seed");
        button(Mouse.MouseDownEvent);button(Mouse.MouseUpEvent);
        Proof.Expect(!baiting&&toy&&!seedPolling&&!nut.IsMouseCaptured,"left button releases seed");
        CancelTrip();Wake();
        Point rightBait=new Point(work.Right-35,work.Top+55),leftBait=new Point(work.Left+35,work.Top+55);
        Bait(rightBait);run(.25);
        Proof.Expect(!Frantic&&dash&&Math.Abs(chaseSpeed-Size*2.05)<.01,"curious trot speed");
        Bait(new Point(x,y-Size));run(.35);
        Proof.Expect(pose=="idle"&&baitLift>6&&baitLift<=8&&!Frantic,"gentle tiptoe");
        run(2.18);Proof.Expect(!Frantic&&franticAt<0,"before 2.8 seconds");
        Step(.04);Proof.Expect(Frantic&&franticAt==clock,"natural panic threshold");
        run(.20);Proof.Expect(pose=="reach"&&baitLift>=23&&baitLift<=30&&baiting,"frantic reach");
        Bait(new Point(x,y-20));run(.1);Proof.Expect(pose=="reach"&&baitLift==0&&!dash,"frantic near face");
        Bait(leftBait);run(.18);Proof.Expect(dash&&Math.Abs(chaseSpeed-Size*3.85)<.01,"urgent speed");
        CancelTrip();Wake();Proof.Expect(!Frantic&&teaseTime==0&&franticAt<0,"cancel resets panic");
        CheckSlowDrag();
        Toss();GrabSeed(rightBait);Proof.Expect(!Frantic&&teaseTime==1.6,"first steal");
        DropSeed(rightBait);GrabSeed(leftBait);Proof.Expect(Frantic&&teaseTime==3.2,"double steal");
        CancelTrip();Wake();x=orig;
        Toss();run(.08);Proof.Expect(yard==null&&GrabSeed(rightBait),"grab tossed seed midair without yard");
        run(.32);Proof.Expect(dash&&baiting&&!toy&&face>0&&x>orig,"chase held seed right");
        double turnX=x;Bait(leftBait);run(.18);
        Proof.Expect(face<0&&dash&&x<turnX,"reverse toward held seed");
        Bait(new Point(x,y-Size*1.2));run(1.25);
        Proof.Expect(baiting&&!toy&&pose=="reach"&&baitLift>0&&nut.IsVisible,"jump without eating");
        DropSeed(new Point(x,y-Size));run(catchAt-clock+.23);
        Proof.Expect(toy&&!baiting&&nut.IsVisible&&Flight>=1,"ground grace period");
        Proof.Expect(GrabSeed(leftBait),"regrab landed seed");run(.16);
        DropSeed(leftBait);run(.13);
        Proof.Expect(GrabSeed(rightBait),"regrab again during fall");run(.12);
        DropSeed(rightBait);run(catchAt-clock+.37);
        Proof.Expect(toy||Math.Abs(seedEnd-x)<12,"no remote eating");
        run(Math.Abs(seedEnd-x)/ChaseLimit+.6);
        Proof.Expect(!Frantic&&teaseTime==0&&franticAt<0,"eating calms pet");
        Proof.Expect(!toy&&!baiting&&pose=="seed"&&!nut.IsVisible&&Math.Abs(x-seedEnd)<12,"finish after last release");
        run(4);
        moveAim=x-Size*.4;trip=true;run(.2);Proof.Expect(!dash&&hopEnd>0&&y<Ground,"short hop unchanged");run(.55);
        RunTo(x-Size*1.7);run(.3);Proof.Expect(face<0&&dash&&y==Ground,"left run");
        BeginTouch(new Point(x,y-Size*.4));Release(this,null);Proof.Expect(!dash&&!trip,"interrupt run");run(3);
        Nap();run(.8);Proof.Expect(asleep&&pose=="sleep","sleep");
        Nap();Proof.Expect(!asleep&&pose=="yay","wake up");
        y=work.Top+170;x=work.Right-90;vx=1060;vy=-390;air=true;pose="shock";
        run(3);Proof.Expect(y==Ground&&!air&&Bound(x)==x&&pose=="idle","gravity, bounce, settle");
        Pin();x=Bound(x);orig=x;Toss();GrabSeed(leftBait);run(.45);Proof.Expect(x==orig&&baiting&&pose=="idle","fixed reaches without moving");DropSeed(leftBait);run(1.5);Proof.Expect(pose=="seed"&&orig==x,"feed fixed");
        for(int i=0;i<20;i++)Resize(1);Proof.Expect(scale==170,"zoom limit");
        for(int i=0;i<20;i++)Resize(-1);Proof.Expect(scale==60,"min size");
        best=51;Save();best=0;Read();Proof.Expect(best==51&&scale==60&&pinned,"persistence");
        Pin();Follow();run(1);Proof.Expect(follow,"follow");Follow();run(2);
        run(114);Proof.Expect(asleep&&pose=="sleep","automatic sleep");
        run(43);Proof.Expect(!asleep,"natural wake");
        Layout();MoveToPet();Show();Menu();Proof.Expect(panel.IsVisible,"menu");
        panel.Do(3);Proof.Expect(!panel.IsVisible&&follow,"menu action");
        panel.Do(5);Proof.Expect(game!=null&&!IsVisible,"mini-game start");
        game.Close();Proof.Expect(game==null&&IsVisible,"return from game");
        ToggleThrough();Proof.Expect(through,"click through");ToggleThrough();
        sneakEnabled=true;scale=100;Layout();x=Bound(work.Left+work.Width*.75);y=Ground;
        MoveToPet();houseX=int.MinValue;
        Home(0);Proof.Expect(furnished&&IsVisible&&nest==null,"desktop furniture, live pet");
        Action<string> preview=name=>Proof.Save(name,940,314,d=>{
            d.DrawRectangle(new LinearGradientBrush(Color.FromRgb(162,216,209),Color.FromRgb(250,237,198),36),null,new Rect(0,0,940,314));
            At(d,26,24);yard.Paint(d);
            At(d,Left-yard.Left,Top-yard.Top);Paint(d);d.Pop();
            if(nut.IsVisible){At(d,nut.Left-yard.Left,nut.Top-yard.Top);DrawToy(d);d.Pop();}
            d.Pop();
        },1.35);
        run(.5);preview("home");
        Visit(0);run(2);Proof.Expect(asleep&&place==0&&IsVisible,"sleep in place");
        run(2.6);preview("bed");
        double before=x;yard.Left+=25;AlignYard();Proof.Expect(x==before+25,"moving bed takes pet");
        yard.Left-=25;AlignYard();Visit(0);run(2);
        Proof.Expect(!asleep&&y==Ground,"wake on desktop");
        Visit(1);run(2);Proof.Expect(place==1&&yard.phase>0,"run in place");
        run(.14);preview("wheel");
        CheckYard(run);
        int wheelBefore=coins;
        yard.phase=0;Beat();Proof.Expect(hits==1&&coins==wheelBefore,"wheel rapid replay no coins");
        CancelTrip();Wake();clock=lastWheelPay+25;Visit(1);run(2);
        wish=0;
        Proof.Expect(Stride.Paw(0,false,false,0,out _).Y==0&&Stride.Paw(.72,false,false,0,out _).Y<-9,"stance and recovery");
        double radius=Stride.Track*200/Stride.WheelSize;
        var p1=Stride.Paw(0,false,false,radius,out double theta1);
        var p2=Stride.Paw(.2,false,false,radius,out double theta2);
        Proof.Expect(Math.Abs(theta2-theta1-.2*Stride.Length/radius*180/Math.PI)<.001,"planted tread");

        for(int i=0;i<3;i++){run(.35);while(place==1&&!yard.lit)run(.05);Beat();run(.24);}
        Proof.Expect(coins==wheelBefore+6,"wheel pays for stars and triple");
        Proof.Expect(hits==3&&place<0&&pose=="yay","three timed hits");run(3);
        Point bait=new Point(yard.Left+Yard.W+70,yard.Top+125);
        Bait(bait);Proof.Expect(baiting&&nut.IsVisible,"drag seed");
        run(.12);DropSeed(bait);run(.35);preview("food");run(4);
        Proof.Expect(!toy&&!baiting&&Math.Abs(x-bait.X)<4,$"chase released seed {x} to {bait.X} landing {seedEnd}");
        Visit(3);run(3);Proof.Expect(!toy&&pose=="seed","jar click");run(4);
        x=SeatX(0);y=SeatY(0);Proof.Expect(DropAtHome()&&heading==0,"drop on bed");run(1);
        Pack();run(2);Proof.Expect(!furnished&&!InYard&&y==Ground,"pack up");
        Pin();double anchor=x,anchorY=y;Home(0);Visit(0);run(2);Pack();
        Proof.Expect(pinned&&x==anchor&&y==anchorY,"fixed position survives bed");Pin();
        Home(0);sneakEnabled=false;Visit(1);run(13);Proof.Expect(!InYard&&hits==0,"timeout wheel");
        run(4);lastInput=clock-111;nextTrip=clock+500;run(2);
        Proof.Expect(place==0&&asleep,"idle goes to bed");clock+=43;run(1);Proof.Expect(place==-1&&!asleep,"wake after nap");Pack();
        sneakEnabled=true;Home(1);
        for(int i=0;i<4;i++){nest.Act(i+40);Proof.Expect(Closet.Current==i,"costume "+i);}
        nest.Act(42);run(4);Proof.Save("closet",Nest.W,Nest.H,nest.Paint,1.5);
        nest.Act(4);nest.Act(13);nest.Act(13);Proof.Expect(sneakEnabled,"auto snack setting");love=24;wish=1;inherited=0;lastGift[0]=lastGift[1]=-100;nest.Act(60);Proof.Expect(nest!=null&&trick<0,"affinity locked");
        bondAt=-4;Bond(1);Proof.Expect(Level==1,"affinity earn");
        int beforeWish=love;Bond(1);Proof.Expect(love==beforeWish,"tap cooldown");
        Bond(2,1);Proof.Expect(wish==2&&love==beforeWish+3,"fulfil wish");
        File.WriteAllLines(cfg,new[]{"100","51","100","200","0","16","0","1","1","0","0","2","1"});
        Read();Proof.Expect(love==16&&Level==2&&Knows(1)&&!Knows(2),"16 points: legacy unlocks");
        Save();inherited=0;Read();Proof.Expect(Level==2&&love==16,"persist old unlocks");
        run(4);Proof.Save("bond",Nest.W,Nest.H,nest.Paint,1.5);
        nest.Act(10);run(2);Proof.Expect(nest==null&&place==1,"play wish without menu");Pack();run(3);
        love=18;Home(2);nest.Act(61);Proof.Expect(nest==null&&trick==1&&pose=="yay","unlock dance");
        love=280;Trick(0);Proof.Expect(trick==0,"blush");Trick(2);Proof.Expect(trick==2,"stars");
        love=1800;Trick(3);Proof.Expect(trick==3,"high five");Trick(4);Proof.Expect(trick==4,"confetti");
        inherited=0;love=16;Proof.Expect(!Knows(0)&&Rank==0,"new difficulty");
        love=779;Proof.Expect(!Knows(3),"high five gated");love=780;Proof.Expect(Knows(3),"high five at 780");
        love=5200;Proof.Expect(Rank==7&&Level==5,"long term rank");
        love=9998;wish=1;RestoreRewards(Array.Empty<string>());Bond(2,1);Proof.Expect(love==Cap&&Rank==9,"cap");
        Save();love=0;Read();Proof.Expect(love==Cap,"save cap");
        love=31;Closet.Current=2;int initial=love;wish=1;Bond(2,1);
        Proof.Expect(love==initial,"cooldown survives reload");
        lastGift[1]-=91;Bond(1,1);Proof.Expect(love==initial+2&&wish==2,"wish after cooldown");
        love=31;
        int oldWish=wish,oldMemories=memories;
        Save();love=0;Closet.Current=0;Read();Proof.Expect(oldWish==wish&&oldMemories==memories,"bond save");Proof.Expect(love==31&&Closet.Current==2,"new save");
        File.WriteAllLines(cfg,new[]{"100","22","100","200","0"});Read();Proof.Expect(scale==100&&best==22&&!pinned&&love==0&&Closet.Current==0&&sneakEnabled&&esport==0,"old save");esport=1;
        run(5);Steal();StealStep(false);clock+=1.4;StealStep(true);
        Proof.Expect(!sneaking&&!nut.IsVisible&&pose=="idle"&&speech.Contains("什么"),"caught stealing");
        Steal();clock+=5;StealStep(false);Proof.Expect(!sneaking&&pose=="seed","sneaky feast");
        pinned=true;nextTrip=clock+1000;lastInput=clock-105;Steal();clock+=5;StealStep(false);run(4);
        Proof.Expect(asleep,"snacks still allow automatic sleep");Wake();pinned=false;
        sneakEnabled=false;run(5);
        esport=0;ObserveFull(3,true);Proof.Expect(quiet,"fullscreen detected");
        ObserveFull(4,false);ObserveFull(4.8,false);Proof.Expect(quiet,"brief exit ignored");
        ObserveFull(5.4,false);Proof.Expect(!quiet,"auto return");
        esport=1;QuietNow();Proof.Expect(quiet&&Opacity<1&&esport==2,"esports on");Resume();
        Proof.Expect(!quiet&&Opacity==1&&esport==1,"esports restore");
        Steal();ChangeQuiet(true);Proof.Expect(!nut.IsVisible&&!sneaking,"hide stolen seed");ChangeQuiet(false);
        Home(0);Visit(0);run(2);ChangeQuiet(true);Proof.Expect(!furnished&&quiet&&!InYard,"hide furniture");ChangeQuiet(false);
        Proof.Expect(furnished,"restore furniture");Pack();panel.Do(14);ChangeQuiet(true);Proof.Expect(!nest.IsVisible,"hide home");ChangeQuiet(false);
        Proof.Expect(nest.IsVisible,"restore home");nest.Close();
        StartGame();var activeRain=(Rain)game;
        Proof.VerifyFrames(activeRain,()=>activeRain.time);
        ChangeQuiet(true);Proof.Expect(!game.IsVisible&&game.paused&&!game.Listening,"pause game");ChangeQuiet(false);game.Close();
        Proof.Expect(!activeRain.Listening,"rain listener detached");
        var ledgeTest=new Rect(work.Left+300,work.Top+280,430,340);
        StartClimb(new IntPtr(1),ledgeTest);clock+=6;LedgeStep(ledgeTest);
        Proof.Expect(perched&&Math.Abs(y-ledgeTest.Top-3)<1,"perch");
        double lastX=x;ledgeTest.Offset(26,11);LedgeStep(ledgeTest);
        Proof.Expect(Math.Abs(x-lastX-26)<2,"follow window");
        DropDown();run(3);Proof.Expect(y==Ground&&!climbing,"detach");
        var handlePath=Path.Combine(Proof.folder,"handle.txt");
        File.WriteAllText(handlePath,"");
        var control=Path.Combine(Proof.folder,"action.txt");File.WriteAllText(control,"");
        var proc=Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--test-window"){UseShellExecute=false,CreateNoWindow=true});
        try{
            long handle=0;
            for(int k=0;k<160&&handle==0;k++){System.Threading.Thread.Sleep(50);try{long.TryParse(File.ReadAllText(handlePath),out handle);}catch(IOException){}}
            var hwnd=new IntPtr(handle);
            System.Threading.Thread.Sleep(120);

            Proof.Expect(handle!=0&&Desktop.Bounds(hwnd,virtualDpi,out frame),"real window bounds");
            work=ScreenFor(frame.TopLeft);StartClimb(hwnd,frame);run(6);
            Proof.Expect(perched&&climbing,"climb Windows frame");
            double prevY=y;File.WriteAllText(control,"move");
            for(int i=0;i<40&&Math.Abs(y-prevY)<15;i++){System.Threading.Thread.Sleep(50);Step(.05);}
            Proof.Expect(Math.Abs(y-prevY-25)<3&&climbing,"follow real window");
            File.WriteAllText(control,"min");
            for(int i=0;i<40&&climbing;i++){System.Threading.Thread.Sleep(50);Step(.05);}
            run(3);Proof.Expect(!climbing&&!air&&y==Ground,"minimize real window");
            StartClimb(hwnd,frame);
        }finally{File.WriteAllText(control,"close");proc.WaitForExit(12000);}
        run(4);Proof.Expect(!climbing&&!air,"window closed");
        CheckCare(run);
        CheckB(run);
        HidePet();Proof.Expect(!IsVisible,"hide");Recall();Proof.Expect(IsVisible&&panel.IsVisible,"recall");
    }

    void CheckYard(Action<double> run){
        Action<bool,string> ok=Proof.Expect;
        ok(yardScale==100,"default yard scale");
        double baseX=yard.Left+yard.Width/2,baseY=yard.Top+yard.Height;
        panel.Do(21);
        ok(yardScale==90&&Math.Abs(yard.Top+yard.Height-baseY)<=1&&Math.Abs(yard.Left+yard.Width/2-baseX)<=1,"pocket bottom centre");
        panel.Do(22);ok(yardScale==100,"pocket larger");
        Home(1);nest.Act(14);ok(yardScale==90,"wardrobe smaller");nest.Act(15);
        ok(yardScale==100,"wardrobe larger");nest.Close();
        Visit(1);run(2);yard.phase=0;
        var at=new Point(x,y-40);
        BeginTouch(at);Motion(at+new Vector(6,0));
        ok(hits==1&&wheelHold&&down&&!drag&&place==1,"wheel instant beat");
        Release(this,null);ok(!down&&!wheelHold&&place==1,"tap leaves wheel running");
        ScaleWheel(-120);ok(yardScale==90&&scale==100,"scroll on resident");
        yard.Scroll(120);ok(yardScale==100,"scroll on house");
        for(int i=0;i<16;i++)ResizeYard(-1);
        ok(yardScale==60,"minimum house");
        for(int i=60;i<=160;i+=10){
            if(i>60)ResizeYard(1);
            ok(yardScale==i&&yard.Width==Math.Round(Yard.W*Ys)&&yard.Height==Math.Round(Yard.H*Ys)
                &&Math.Abs(x-SeatX(1))<.01&&Math.Abs(y-SeatY(1))<.01
                &&Enumerable.Range(0,4).All(j=>yard.Hit(new Point(Yard.Centers[j]*Ys,190*Ys))==j),"scale seats and hits "+i);
        }
        ResizeYard(1);ok(yardScale==160,"maximum house");
        Save();yardScale=100;Read();ok(yardScale==160,"scale roundtrip");
        var lines=File.ReadAllLines(cfg);LoadExtra(lines.Take(33).ToArray());ok(yardScale==100,"pre-scale B1 defaults");
        LoadExtra(lines);AlignYard();
        int old=Closet.Current;Closet.Current=4;
        Proof.Save("yard_scales",1100,1020,d=>{
            int top=0;
            foreach(int pct in new[]{60,100,150}){
                while(yardScale!=pct)ResizeYard(Math.Sign(pct-yardScale));
                double w=yard.Width,h=yard.Height;
                At(d,0,top);Box(d,pct==100?"#EAE7FA":"#DDF1E7",0,0,1100,h+58,0);
                T(d,pct+"%",40,28,19);
                At(d,(1100-w)/2,29);yard.Paint(d);
                At(d,Left-yard.Left,Top-yard.Top);Paint(d);d.Pop();d.Pop();d.Pop();
                top+=(int)h+58;
            }
        });
        Closet.Current=old;
        while(yardScale>100)ResizeYard(-1);
        at=new Point(x,y-40);BeginTouch(at);
        dragPoint=at+new Vector(8,0);queued=true;FlushInput();
        ok(!wheelHold&&drag&&down&&!InYard,"wheel lift past six pixels");
        Motion(at+new Vector(0,-210));Release(this,null);run(3);
        ok(!down&&!drag&&!InYard,"wheel release outside");
        Pack();run(2);x=Bound(work.Left+work.Width*.75);y=Ground;MoveToPet();
        ToggleYard();Visit(1);run(2);
    }
    void CheckCare(Action<double> run){
        Action<bool,string> ok=Proof.Expect;
        cfg=Path.Combine(Proof.folder,"m1.ini");
        CancelTrip();Wake();esport=1;
        string[] legacy={"100","51",((int)x).ToString(),((int)Ground).ToString(),"0","26","2","1","1","0","0","2","1","0","-100,-100,-100,-100,-100,-100,-100"};
        foreach(int size in new[]{5,13,15}){
            File.WriteAllLines(cfg,legacy.Take(size));Read();
            ok(coins==45&&fullness==88&&mood==88&&spirit==92&&ownedDress==15&&ownedYard==1&&yardTheme==0&&bag.SequenceEqual(new[]{2,0,0,1,0}),"welcome "+size);
        }
        ok(love==26&&Closet.Current==2&&wish==2&&best==51,"v1 identity");
        Save();ok(File.ReadAllLines(cfg).Take(15).SequenceEqual(legacy),"first 15 lines preserved");
        Layout();MoveToPet();
        panel.Do(12);ok(nest!=null&&nest.tab==0,"care shortcut");
        string[] pages={"care","shop","jobs","closet","bond"};
        for(int i=0;i<5;i++){
            nest.Act(i);
            Proof.Save((i==2||i==4?"m1_other_":"m1_nest_")+pages[i],Nest.W,Nest.H,nest.Paint,2);
            ok(nest.Hit(new Point(new[]{60,145,260,379,480}[i],71))==i,"tab "+i);
        }
        nest.Act(1);nest.Act(30);ok(coins==33&&bag[0]==3,"shop shortcut");
        nest.Close();
        Proof.Save("ice_6",810,454,d=>{
            Box(d,"#F7E8E8",0,0,810,454,24);
            for(int i=0;i<6;i++){
                int cx=135+i%3*270,fy=218+i/3*222;
                Ham(d,"ice",cx,fy,196,0,0,0,false,i);
                deluxeIce=true;IceArt(d,cx,fy,196);
            }
        },1.5);
        Proof.Save("m1_outfits6",1044,560,d=>{
            for(int a=0;a<6;a++){
                int cx=87+174*a;
                Box(d,a%2==0?"#E4F3ED":"#F8F2E3",a*174,0,174,560,0);
                Ham(d,"idle",cx,174,148,0,0,0,false,a);
                Stride.TurnPose(d,cx,343,151,1,a,.5);
                Stride.Draw(d,cx,504,156,1,.38,false,a);
                T(d,Closet.Names[a],cx,534,15);
            }
        },1.5);
        Proof.Save("qa_faces",1200,990,d=>{
            Box(d,"#D7E6E2",0,0,1200,990,0);
            for(int a=0;a<6;a++)for(int i=0;i<Poses.Length;i++)Ham(d,Poses[i],75+150*i,159+165*a,143,0,0,0,false,a);
        });
        ReadCare(legacy);ok(Boost&&Earn(10)==11,"ten percent");
        esport=0;ObserveFull(5,true);CareStep(1200);
        ok(quiet&&fullness==88&&mood==88&&spirit==92,"fullscreen freeze");
        ChangeQuiet(false);esport=1;QuietNow();CareStep(1200);
        ok(quiet&&fullness==88&&mood==88&&spirit==92,"manual freeze");Resume();
        CareStep(120);ok(fullness==87&&mood==87&&spirit==91,"active decay");
        asleep=true;CareStep(25);asleep=false;ok(spirit==96,"rest recovery");
        fullness=29;mood=29;spirit=27;ok(Mood=="肚肚饿了","hungry");fullness=30;ok(Mood=="嘴馋想吃冰","craving");
        mood=30;ok(Mood=="困困充电","tired");spirit=28;ok(Mood=="悠闲自在","rested");
        coins=0;Buy(0);Dress(5);Theme(2);ok(coins==0&&bag[0]==2&&Closet.Current==2&&yardTheme==0,"locked and broke");
        panel.Do(2);ok(mood==54&&coins==0&&pose=="ice"&&bag[3]==1,"free ice shortcut");
        panel.Do(12);nest.Act(11);
        ok(nest==null&&mood==78&&bag[3]==1&&coins==0,"free ice care button");
        coins=1500;
        for(int i=0;i<9;i++){
            int before=coins;Buy(i);
            ok(coins==before-Prices[i],"price "+i);
            if(i>=5){Buy(i);ok(coins==before-Prices[i],"no duplicate "+i);continue;}
            int qty=bag[i],old=love;fullness=mood=spirit=10;
            UseItem(i);
            if(i==3)ok(speech=="哈根达斯自由，超幸福！","deluxe strawberry line");
            ok(bag[i]==qty-1&&fullness==10+Food[i]&&mood==(i==3?65:10)&&spirit==10+Energy[i]&&love==old+Hearts[i]&&(i!=3||pose=="ice"&&deluxeIce),"use item "+i);
        }
        for(int i=0;i<6;i++){Dress(i);ok(Closet.Current==i,"dress "+i);}
        Wake();sneakEnabled=false;ToggleYard();
        Proof.Save("m1_yards3",704,840,d=>{
            for(int i=0;i<3;i++){
                Theme(i);ok(yardTheme==i,"theme "+i);
                At(d,0,i*280);Box(d,new[]{"#DFF3E9","#BDC7E3","#FFEACC"}[i],0,0,704,280,0);
                T(d,Themes[i],28,29,16,Ink,true,-1);
                At(d,24,4);yard.Paint(d);d.Pop();d.Pop();
            }
        },1.5);
        for(int i=0;i<4;i++)ok(yard.Hit(new Point(Yard.Centers[i],190))==i,"station "+i);
        mood=18;Visit(2);run(2);
        ok(place==2&&pose=="ice"&&mood==42&&!toy,"ice bar visit");
        ok(speech=="今天是草莓哈根达斯！"&&Status=="吃冰中","ice bar greeting");
        Proof.Save("at_ice",Yard.W,Yard.H,d=>{
            Box(d,"#FFEACC",0,0,Yard.W,Yard.H,0);yard.Paint(d);
            At(d,Left-yard.Left,Top-yard.Top);Paint(d);d.Pop();
        },2);
        run(4.4-(clock-visitTime));ok(place==2,"ice still seated");
        run(.2);ok(!InYard&&pose!="ice"&&speech=="冰冰凉凉超满足！","finish ice");
        x=SeatX(2);y=SeatY(2);
        ok(DropAtHome()&&heading==2,"drop at ice bar");run(1);
        ok(place==2&&pose=="ice","drop eats ice");Pack();
        best=0;coins=0;ok(RainReward(20)==9&&RainReward(0)==1,"rain record and floor");
        RestoreRewards(new string[0]);wish=0;int start=coins;
        Bond(1);Bond(1);ok(coins==start+3,"wish and pat cooldown");
        coins=0;bag[0]=0;fullness=0;Save();
        var data=CareLines();ReadCare(legacy);Read();
        ok(data.SequenceEqual(CareLines())&&Closet.Current==5&&ownedDress==63&&ownedYard==7&&yardTheme==2,"v2 roundtrip including zero");
        ok(File.ReadAllLines(cfg)[18]==mood.ToString()&&Goods[3]=="草莓哈根达斯"&&Prices[3]==20,"mood save slot and ice item");
        int stock=bag[1];UseItem(1);ok(stock==0&&bag[1]==0&&fullness==0,"empty bag");
        coins=99998;Earn(30);ok(coins==99999,"coin cap");
    }

    void CheckB(Action<double> run){
        Action<bool,string> ok=Proof.Expect;
        cfg=Path.Combine(Proof.folder,"m2.ini");
        CancelTrip();Wake();esport=1;scale=100;Layout();pinned=false;MoveToPet();
        string[] original={"100","12",((int)x).ToString(),((int)Ground).ToString(),"0","26","2","1","1","0","0","2","1","0","-100,-100,-100,-100,-100,-100,-100"};
        for(int len=5;len<=15;len+=len==5?8:2){
            studyLevel=6;postcards=255;bestRun=99;task=2;
            File.WriteAllLines(cfg,original.Take(len));Read();
            ok(!Busy&&studyLevel==0&&postcards==0&&bestRun==0&&coins==45,"B migration "+len);
        }
        Save();var old=File.ReadAllLines(cfg).Take(25).ToArray();
        File.WriteAllLines(cfg,old);Read();Save();
        ok(old.SequenceEqual(File.ReadAllLines(cfg).Take(25))&&!Busy&&!tomato,"A fields unchanged");
        for(int i=0;i<panel.areas.Length;i++){
            var r=panel.areas[i];
            ok(panel.Hit(new Point(r.X+r.Width/2,r.Y+r.Height/2))==i&&r.Right<Pocket.W&&r.Bottom<Pocket.H&&!panel.areas.Take(i).Any(a=>a.IntersectsWith(r)),"pocket "+i);
        }
        mood=60;coins=300;love=30;fullness=spirit=100;
        ok(StartTask(2)!=null&&StartTask(1)!=null&&!Busy,"locked jobs");
        ok(StartTask(0)==null&&remaining==90&&fullness==90&&spirit==88,"start job");
        ok(StartTask(3)!=null&&coins==300,"exclusive task");
        ErrandStep(13);QuietNow();Step(.03);ErrandStep(100);
        ok(remaining==77,"quiet stops work");Resume();
        Save();task=-1;remaining=0;Read();ok(task==0&&remaining==77,"job resume");
        ErrandStep(77);ErrandStep(3);ok(!Busy&&coins==310&&love==31,"single payout");
        tomato=true;StartTask(0);ok(Focusing&&remaining==1500,"25 minutes");
        ErrandStep(1499);ok(coins==310&&remaining==1,"no early pay");
        ErrandStep(1);ok(coins==340&&love==36,"focus triple and affection");
        tomato=false;
        for(int i=0;i<6;i++){
            fullness=spirit=100;int balance=coins;
            ok(StartTask(3+i%3)==null&&spirit==90&&coins==balance-25,"lesson cost "+i);
            ErrandStep(60);ok(studyLevel==i+1,"level "+studyLevel);
            if(i==1||i==3){
                int id=(i+1)/2;
                ok(StartTask(id)==null&&remaining==Times[id],"job unlocked "+id);
                ErrandStep(Times[id]);ok(coins==balance-25+(Wage[id]*(20+studyLevel)+10)/20,"trained payout "+id);
            }
        }
        ok(StartTask(3)!=null&&studyLevel==6,"graduation");
        fullness=mood=spirit=100;ok(Skilled(10)==14,"mood and study stack");
        int balance0=coins;StartTask(1);CancelTask();ok(!Busy&&coins==balance0&&fullness==100&&spirit==100,"cancel refund");
        wish=8;PlayWish();ok(task==6&&remaining==120,"travel wish");
        Action<string> travelShot=name=>Proof.Save(name,320,340,d=>{
            Box(d,"#D8EEE4",0,0,320,340,16);
            At(d,160-Width/2,310-Height+Size*.15+8);Paint(d);d.Pop();
        },2);
        travelShot("bye");run(5);Save();Read();ok(task==6&&Math.Abs(remaining-115)<.01,"travel resume");
        travelShot("trip");
        for(int i=0;i<9;i++){
            if(i>0){fullness=spirit=100;StartTask(6);}
            int count=bag.Sum(),income=coins;
            int bonus=wish==8?3:0;
            ErrandStep(120);
            int pay=coins-income-bonus-(i==8?6:0);
            ok(!Busy&&Collected==Math.Min(8,i+1)&&bag.Sum()>=count+(i==8?1:0)&&bag.Sum()<=count+1&&pay>=6&&pay<=14,"postcard "+i);
        }
        ok(postcards==255&&wish!=8,"all postcards");
        panel.Do(20);ok(game is Runner,"run shortcut");game.Close();
        panel.Do(19);ok(nest!=null&&nest.tab==2,"work shortcut");
        Action<string> page=name=>Proof.Save(name,Nest.W,Nest.H,nest.Paint,2);
        nest.Act(70);page("jobs");nest.Act(71);page("school");
        nest.Act(72);page("album");nest.Act(97);page("diary");nest.Act(99);nest.Act(70);nest.Act(73);
        nest.Act(80);ok(Focusing&&nest==null,"task from UI");ErrandStep(532);Save();Read();ok(Focusing&&remaining==968,"pomodoro resume");
        Home(5);page("busy");nest.Act(74);ok(!Busy,"cancel from UI");nest.Close();
        mood=10;ok(ChooseWish(0)==6,"mood priority");wish=6;int iceCash=coins,iceStock=bag[3];PlayWish();
        ok(pose=="ice"&&wish!=6&&coins==iceCash+3&&bag[3]==iceStock,"ice wish");fullness=20;mood=75;ok(ChooseWish(0)==1,"food priority");
        var target=new Rect(work.Left+250,work.Top+280,510,330);
        clock=Math.Max(clock,lastLucky+45);
        StartClimb(new IntPtr(1),target);clock+=6;LedgeStep(target);int cash=coins,aff=love;
        ok(lucky&&nut.IsVisible,"spawn lucky coin");Collect();Collect();
        ok(!lucky&&!nut.IsVisible&&coins==cash+3&&love==aff+1,"click coin once");
        DropDown();StartClimb(new IntPtr(1),target);clock+=6;LedgeStep(target);
        ok(!lucky,"lucky coin cooldown");
        DropDown();clock=lastLucky+45;StartClimb(new IntPtr(1),target);clock+=6;LedgeStep(target);cash=coins;
        clock+=1.2;LedgeStep(target);ok(ledgeRun&&walked>0,"run along ledge");
        clock+=3;LedgeStep(target);ok(!ledgeRun&&!lucky&&coins==cash+3,"auto collect");DropDown();
        Wake();air=false;y=Ground;trip=true;findAt=0;cash=coins;
        quiet=true;Surprise();quiet=false;ok(coins==cash,"quiet blocks encounters");
        Surprise();ok(coins==cash+2&&findAt-clock>=240&&findAt-clock<=420,"wandering gift");trip=false;
        wish=7;PlayWish();var runner=game as Runner;
        ok(runner!=null&&runner.style==Closet.Current,"runner wish and actual clothes");
        // Show() may synchronously compose the first frame. Compare against the actual pause instant.
        Proof.VerifyFrames(runner,()=>runner.time);
        double openedAt=runner.time;
        ChangeQuiet(true);Step(.05);ok(runner.paused&&!runner.IsVisible&&!runner.Listening&&runner.time==openedAt,"runner quiet");ChangeQuiet(false);
        ok(runner.Listening&&!runner.UseLayoutRounding&&RenderOptions.GetBitmapScalingMode(runner.view)==BitmapScalingMode.Linear,"composition listener and linear sampling");
        runner.paused=false;Step(.02);ok(runner.time==openedAt,"pet timer never advances game");
        runner.Jump();runner.Tick(.15);ok(runner.jumps==1&&runner.rise>0,"jump");
        double altitude=runner.rise;runner.Jump();runner.Jump();runner.Tick(.1);
        ok(runner.jumps==2&&runner.rise>altitude,"double jump cap");
        runner.Reset();runner.items.Clear();runner.streak=4;
        runner.items.Add(new Runner.Token(4,Runner.Player,0));runner.Tick(.01);
        ok(runner.stun>.63&&runner.streak==0&&!runner.done,"trip over key");
        runner.Tick(.66);ok(runner.stun==0,"recover");
        runner.items.Add(new Runner.Token(2,Runner.Player,36));runner.Tick(.01);
        ok(runner.score==5&&runner.magnet>3.9,"supply magnet");
        runner.items.Add(new Runner.Token(1,Runner.Player+165,120));runner.Tick(.26);
        ok(runner.score==8,"pulled gold seed");
        runner.paused=true;double time=runner.time;runner.Tick(2);ok(time==runner.time,"manual pause");
        runner.paused=false;coins=0;love=15;fullness=spirit=mood=100;boostTenths=0;
        runner.Tick(30);cash=coins;runner.Tick(1);
        ok(runner.done&&runner.time==30&&bestRun==runner.score&&coins==cash&&cash==runner.payout+3+(((Math.Max(1,runner.score/5)+6)*26+10)/20%10>=7?1:0)&&love>15&&wish!=7,"30 seconds settle once and wish");
        Proof.Save("finish",Runner.W,Runner.H,runner.Paint,1.5);
        runner.Reset();runner.style=4;runner.Tick(.47);
        Proof.Save("runner",Runner.W,Runner.H,runner.Paint,2);
        Proof.Save("six",Runner.W*2,Runner.H*3,d=>{
            for(int i=0;i<6;i++){
                runner.style=i;At(d,i%2*Runner.W,i/2*Runner.H);runner.Paint(d);d.Pop();
            }
        });
        runner.Close();ok(game==null&&IsVisible&&!runner.Listening,"runner returns and detaches");
        var bench=new Runner(0,5);
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.Linear);
        Action<int> frame=i=>{
            if(i%89==20)bench.Jump();
            bench.Tick(1.0/120);
            using(var dc=visual.RenderOpen())bench.Paint(dc);
        };
        for(int i=0;i<40;i++)frame(i);
        bench.Reset();
        int baked=Stride.Bakes;
        var sw=Stopwatch.StartNew();
        for(int i=0;i<1000;i++)frame(i);
        sw.Stop();
        Console.WriteLine("Runner 1000 Tick + Paint frames {0:F2} ms, {1:F4} ms/frame, tile misses {2}",sw.Elapsed.TotalMilliseconds,sw.Elapsed.TotalMilliseconds/1000,Stride.Bakes-baked);
        ok(Math.Abs(bench.time-1000.0/120)<.000001&&bench.distance>1800&&!bench.Listening,"1000 frames offline simulation");
        ok(baked==Stride.Bakes,"zero tile misses");
        bench.Reset();
        var surface=new RenderTargetBitmap(Runner.W,Runner.H,96,96,PixelFormats.Pbgra32);
        sw.Restart();
        for(int i=0;i<1000;i++){frame(i);surface.Clear();surface.Render(visual);}
        sw.Stop();
        Console.WriteLine("Runner 1000 Tick + Paint + software raster frames {0:F2} ms, {1:F4} ms/frame",sw.Elapsed.TotalMilliseconds,sw.Elapsed.TotalMilliseconds/1000);
        ok(Stride.Bakes==baked&&Proof.Pixels(surface).Any(v=>v!=0),"1000 full raster frames");
        bench.Close();
        Save();var state=ErrandLines();ReadErrand(original);Read();
        ok(state.SequenceEqual(ErrandLines())&&bestRun>0&&studyLevel==6&&postcards==255,"B complete roundtrip");
        CheckBalance();
    }
    void CheckBalance(){
        Action<bool,string> ok=Proof.Expect;
        cfg=Path.Combine(Proof.folder,"balance.ini");
        CancelTrip();Wake();inherited=0;
        ok(Goals.SequenceEqual(new[]{25,95,280,780,1800,3200,5200,7600,9999})&&Need.SequenceEqual(Goals.Take(5)),"progression table");
        for(int i=0;i<Goals.Length;i++){
            love=Goals[i]-1;ok(Rank==i,"before rank "+i);
            love++;ok(Rank==i+1,"reach rank "+(i+1));
        }
        ok(Prices.SequenceEqual(new[]{12,22,36,20,26,480,180,160,220})&&Hearts.SequenceEqual(new[]{0,1,2,1,0}),"prices and snacks");
        ok(Times.SequenceEqual(new[]{90,150,240,60,60,60,120})&&Wage.SequenceEqual(new[]{10,18,32})&&Favor.SequenceEqual(new[]{1,2,3}),"job table");
        mood=50;fullness=spirit=100;studyLevel=0;ownedDress=15;coins=479;love=121;wish=8;
        Buy(5);ok(coins==479&&!HasDress(4),"premium insufficient");
        coins=480;Buy(5);ok(HasDress(4)&&coins==0,"premium costs 480");
        coins=24;ok(StartTask(3)!=null&&!Busy&&coins==24,"tuition insufficient");
        coins=25;ok(StartTask(4)==null&&coins==0,"charge tuition");
        Save();Read();CancelTask();ok(coins==25,"tuition refund after restart");
        Closet.Current=4;coins=732;Save();
        var old=File.ReadAllLines(cfg).Take(34).ToArray();
        old[29]="3";old[30]="20300";File.WriteAllLines(cfg,old);
        Read();ok(coins==732&&love==121&&Level==3&&HasDress(4)&&Closet.Current==4,"v2 keeps prior coins clothes and tricks");
        Save();Read();CancelTask();ok(coins==744,"legacy tuition refund only 12");
        inherited=0;love=0;coins=0;wish=8;RestoreRewards(new string[0]);
        Bond(1,0);ok(love==1&&coins==0,"no petting coins");
        Bond(1,2);Bond(1,4);ok(love==1,"global 10s includes wheel and games");
        bondAt-=11;Bond(1,6);ok(coins==0&&love==2,"no sneaking coins");
        bondAt-=11;Bond(1,1);ok(coins==1&&love==3,"one seed coin");
        lastGift[1]-=70;Save();Read();Bond(1,1);ok(coins==1&&love==3,"90s survives reload past 60");
        ok(Cooldown(2)==25&&Cooldown(4)==45&&Cooldown(0)==90&&Cooldown(1)==90,"cooldown table");
        for(int k=0;k<2;k++){
            int[] scores={0,1,14,15,31,32,54,55},favor={0,0,0,1,1,2,2,3};
            for(int i=0;i<scores.Length;i++){
                RestoreRewards(new string[0]);best=bestRun=0;love=0;wish=8;
                int s=scores[i],basePay=Math.Max(1,s/5);
                int paid=k==0?RainReward(s):RunReward(s);
                ok(paid==basePay+(s>0?5+k:0)&&love==favor[i],"game "+k+" score "+s);
                paid=k==0?RainReward(s):RunReward(s);
                ok(paid==basePay&&love==favor[i],"repeat score "+s+" no record or favor");
            }
        }
        wish=4;RunReward(55);ok(wish==4,"runner cannot fulfill rain wish");
        rng=new Random(42);int snacks=0;wish=1;
        for(int i=0;i<500;i++){
            postcards=0;int count=bag.Sum();TravelGift();snacks+=bag.Sum()-count;
        }
        ok(snacks>=210&&snacks<=290,"500 seeded journeys snacks "+snacks);
    }
}

internal partial class Pet {
    public void VerifyUpdate(){
        cfg=Path.Combine(Proof.folder,"check-save.ini");scale=100;best=23;coins=888;
        Save();Proof.Expect(saveOk,"first save");
        best=24;Save();Proof.Expect(saveOk&&File.Exists(cfg+".bak"),"rotate saves");
        File.WriteAllLines(cfg,File.ReadAllLines(cfg).Take(29));
        coins=12;Read();Proof.Expect(coins==888&&best==23,"recover incomplete save");
        Save();Proof.Expect(saveOk&&ReadSave(cfg+".bak")!=null,"retain good backup");
        love=Cap;wish=7;RunReward(0);Proof.Expect(wish==7,"empty run keeps wish");
        RunReward(1);Proof.Expect(wish!=7&&love==Cap&&gained==0,"real wish at cap");
        Proof.Expect(panel.Hit(new Point(142,480))==23,"updates menu");
        Proof.Expect(Releases.Allowed(new Uri("https://github.com/BJJS012/"))&&Releases.Allowed(new Uri("https://release-assets.githubusercontent.com/a")),"official downloads");
        Proof.Expect(!Releases.Allowed(new Uri("http://github.com/"))&&!Releases.Allowed(new Uri("https://github.com.example.org/"))&&!Releases.Allowed(new Uri("https://github.com:444/")),"reject unsafe redirects");
        if(!Package.Enabled){
            StartUpdates(new string[0]);
            Proof.Expect(poll==null&&!checking&&UpdateLabel=="关于桌宠","no outbound requests in offline builds");
            ending=true;return;
        }
        Proof.Expect(UpdateLabel=="检查更新","update menu enabled");
        if(!File.Exists(Path.Combine(Proof.folder,"latest.txt"))){
            Console.WriteLine("Signed release fixtures not present. Skipping signature and archive checks.");
            ending=true;return;
        }
        string raw=File.ReadAllText(Path.Combine(Proof.folder,"latest.txt"));
        var pkg=Package.Parse(raw);
        string path=Path.Combine(Proof.folder,"test-extract.tmp");
        byte[] archive=File.ReadAllBytes(Path.Combine(Proof.folder,"Dandan.zip"));
        using(var f=File.Create(path))pkg.Unpack(new MemoryStream(archive),f);
        archive[archive.Length/2]^=1;
        try{pkg.Unpack(new MemoryStream(archive),Stream.Null);Proof.Expect(false,"modified zip accepted");}
        catch(InvalidDataException){Proof.Expect(true,"corrupt ZIP rejected before extraction");}
        pkg.Validate(path);Proof.Expect(pkg.build==Package.Current,"signed build");
        try{Package.Parse((raw[0]=='Y'?"Z":"Y")+raw.Substring(1));Proof.Expect(false,"bad signature accepted");}
        catch(InvalidDataException){Proof.Expect(true,"bad signature rejected");}
        var tmp=File.ReadAllBytes(path);tmp[tmp.Length/2]^=1;
        string bad=Path.Combine(Proof.folder,"corrupt.tmp");File.WriteAllBytes(bad,tmp);
        try{pkg.Validate(bad);Proof.Expect(false,"corrupt payload accepted");}
        catch(InvalidDataException){Proof.Expect(true,"corrupt payload rejected");}
        finally{File.Delete(bad);File.Delete(path);}
        try{pkg.Fetch();Proof.Expect(false,"same build allowed");}
        catch(InvalidDataException){Proof.Expect(true,"no repeat installation");}
        popup=new UpdateBubble(this){title="蛋蛋鼠有更新啦",detail=pkg.notes,seconds=45,ready=true};
        Proof.Save("update",346,244,popup.Paint);
        Proof.Save("menu-update",348,522,panel.Paint);
        Later();Proof.Expect(remainingSeconds==45&&nextPoll>DateTime.UtcNow.AddHours(3),"defer");
        ending=true;
    }
}
