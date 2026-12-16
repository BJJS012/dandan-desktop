using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Input;
using static A;
using D=System.Windows.Media.DrawingContext;
[assembly:AssemblyFileVersion("1.0.0.1")]

internal sealed class Package {
    // Self-hosted builds provide their own HTTPS endpoint and verification key.
    public const string Root="";
    public static bool Enabled=>Root.StartsWith("https://",StringComparison.OrdinalIgnoreCase)&&Root.EndsWith("/")&&PublicKey.Blob.Length>0;
    public static readonly string App=Assembly.GetExecutingAssembly().Location;
    public static readonly int Current=FileVersionInfo.GetVersionInfo(App).FilePrivatePart;
    public int build,length;
    public string hash,notes,manifest;
    public static Package Parse(string raw){
        if(raw==null||raw.Length>8192)throw new InvalidDataException();
        string[] parts=raw.Split('.');
        if(parts.Length!=2)throw new InvalidDataException();
        byte[] body=Convert.FromBase64String(parts[0]);
        using(var rsa=new RSACryptoServiceProvider()){
            rsa.PersistKeyInCsp=false;
            rsa.ImportCspBlob(Convert.FromBase64String(PublicKey.Blob));
            if(!rsa.VerifyData(body,"SHA256",Convert.FromBase64String(parts[1])))throw new InvalidDataException();
        }
        string[] fields=new UTF8Encoding(false,true).GetString(body).Split(new[]{'\n'},5);
        if(fields.Length!=5||fields[0]!="DanDan.Windows.1"||fields[3].Length!=64||fields[4].Length>170)throw new InvalidDataException();
        var pkg=new Package{build=int.Parse(fields[1]),length=int.Parse(fields[2]),hash=fields[3],notes=fields[4],manifest=raw};
        if(pkg.build<=0||pkg.build>65535||pkg.length<1024||pkg.length>33554432)throw new InvalidDataException();
        return pkg;
    }
    public static string Digest(Stream input){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
    }
    public void Validate(string file){
        using(var f=File.OpenRead(file)){
            if(f.Length!=length||Digest(f)!=hash||FileVersionInfo.GetVersionInfo(file).FilePrivatePart!=build)throw new InvalidDataException();
        }
    }
    static void Download(string name,Stream dst,int limit){
        if(!Enabled)throw new InvalidOperationException();
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(Root+name);
        req.Timeout=15000;req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
        req.UserAgent="DandanDesktop/1";req.Headers["Cache-Control"]="no-cache";
        using(var r=(HttpWebResponse)req.GetResponse()){
            if(r.StatusCode!=HttpStatusCode.OK||r.ContentLength>limit)throw new InvalidDataException();
            using(var s=r.GetResponseStream()){
                int n,total=0;byte[] b=new byte[65536];
                var watch=Stopwatch.StartNew();
                while((n=s.Read(b,0,b.Length))>0){
                    total+=n;
                    if(total>limit||watch.Elapsed.TotalMinutes>4)throw new InvalidDataException();
                    dst.Write(b,0,n);
                }
            }
        }
    }
    public static Package Check(){
        using(var s=new MemoryStream()){
            Download("latest.txt",s,8192);
            return Parse(Encoding.ASCII.GetString(s.ToArray()));
        }
    }
    public static string Folder=>Path.GetDirectoryName(App);
    public static string Data=>Path.Combine(Folder,".dandan");
    public static string Stage=>Path.Combine(Data,"next.exe");
    public static string Failed=>Path.Combine(Data,"failed.txt");
    public void Fetch(){
        if(build<=Current)throw new InvalidDataException();
        Directory.CreateDirectory(Data);
        if(File.Exists(Stage)){
            try{Validate(Stage);return;}catch(InvalidDataException){}
        }
        string tmp=Path.Combine(Data,Guid.NewGuid().ToString("N")+".part");
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Download(build+".exe",f,length);
            Validate(tmp);
            if(File.Exists(Stage))File.Replace(tmp,Stage,null);else File.Move(tmp,Stage);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static Process Launch(string path,string args){
        return Process.Start(new ProcessStartInfo(path,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
    }
    public void Handoff(){
        Validate(Stage);
        string helper=Path.Combine(Data,"apply.exe");
        File.Copy(App,helper,true);
        File.WriteAllText(Path.Combine(Data,"signed.txt"),manifest,Encoding.ASCII);
        File.WriteAllText(Path.Combine(Data,"target.txt"),Path.GetFileName(App));
        Launch(helper,"--apply "+Process.GetCurrentProcess().Id);
    }
    static void Swap(string src,string dst,string backup){
        for(int j=0;;j++){
            try{File.Replace(src,dst,backup);return;}
            catch(IOException){if(j>=25)throw;}
            catch(UnauthorizedAccessException){if(j>=25)throw;}
            Thread.Sleep(200);
        }
    }
    public static void Apply(int parent){
        if(!Enabled||!Path.GetFileName(Folder).Equals(".dandan",StringComparison.OrdinalIgnoreCase))return;
        string target=null,backup=Path.Combine(Folder,"previous.exe");
        bool replaced=false,closed=false;
        Package pkg=null;
        try{
            string name=File.ReadAllText(Path.Combine(Folder,"target.txt"));
            if(name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||!name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return;
            target=Path.Combine(Directory.GetParent(Folder).FullName,name);
            using(var original=File.OpenRead(target))
            using(var self=File.OpenRead(App))if(Digest(original)!=Digest(self))return;
            try{using(var parentProcess=Process.GetProcessById(parent))if(!parentProcess.WaitForExit(18000))return;}
            catch(ArgumentException){}
            closed=true;
            pkg=Parse(File.ReadAllText(Path.Combine(Folder,"signed.txt")));
            if(pkg.build<=Current)throw new InvalidDataException();
            var next=Path.Combine(Folder,"next.exe");
            pkg.Validate(next);
            string nonce=Guid.NewGuid().ToString("N");
            using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Dandan.Ready."+nonce)){
                Swap(next,target,backup);replaced=true;
                pkg.Validate(target);
                using(var child=Launch(target,"--updated "+nonce)){
                    for(int i=0;i<180&&!child.HasExited;i++)if(ready.WaitOne(200))return;
                    // Never terminate a live application on a timeout. The previous
                    // binary is kept next to the update journal for manual recovery.
                    if(!child.HasExited)return;
                }
                throw new InvalidDataException();
            }
        }catch{
            if(!closed)return;
            try{
                if(replaced)Swap(backup,target,null);
                try{if(pkg!=null)File.WriteAllText(Path.Combine(Folder,"failed.txt"),pkg.hash);}catch{}
                Launch(target,"--restored");
            }catch{MessageBox.Show("更新没有完成，请保留鼠窝.ini，并从 .dandan 文件夹取回 previous.exe。","蛋蛋鼠桌宠");}
        }
    }
}

internal sealed class UpdateBubble:Pane {
    readonly Pet pet;
    public string title="",detail="";
    public bool ready;
    public int seconds;
    public UpdateBubble(Pet p):base(346,244){
        pet=p;ShowActivated=false;view.Draw=Paint;
        MouseLeftButtonDown+=(s,e)=>{
            Point q=e.GetPosition(view);
            if(q.Y>181&&q.Y<222&&q.X>=158&&q.X<322&&ready){pet.Install();return;}
            if((q.Y>181&&q.Y<222&&q.X>=22&&q.X<322)||q.X>287&&q.Y<63){pet.Later();return;}
            if(q.Y<68)DragMove();
        };
        MouseMove+=(s,e)=>{Cursor=pointer.Y>181||pointer.X>288&&pointer.Y<61?Cursors.Hand:Cursors.Arrow;};
        Closing+=(s,e)=>{if(!pet.Ending){e.Cancel=true;pet.Later();}};
    }
    public void Paint(D d){
        Card(d,Width,Height);Seed(d,45,41,15,21,true);T(d,title,71,41,16,Ink,true,-1);
        CloseIcon(d,306,41,pointer.X>289&&pointer.Y<62);
        var message=new System.Windows.Media.FormattedText(detail,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
            new System.Windows.Media.Typeface("Microsoft YaHei UI"),13,B(Sub),1.0);
        message.MaxTextWidth=285;message.MaxTextHeight=106;message.LineHeight=21;
        d.DrawText(message,new Point(30,70));
        if(ready){
            Box(d,"#F3EBDD",25,182,121,36,14);T(d,"稍后提醒",86,200,13);
        }
        Box(d,Green,ready?157:25,182,ready?164:296,36,14);
        T(d,ready?"立即重启"+(seconds>0?"  "+seconds+" 秒":""):"知道了",ready?239:173,200,13,Paper);
    }
}

internal partial class Pet {
    UpdateBubble popup;
    Package pending;
    bool checking,manual,installing,deferred;
    int remainingSeconds=45;
    DateTime nextPoll;
    DispatcherTimer poll;
    public bool Ending=>ending;
    public string UpdateLabel=>!Package.Enabled?"关于桌宠":pending!=null?"有更新":checking?"检查中":"检查更新";
    bool Occupied=>quiet||hidden||down||baiting||game!=null||nest!=null||Busy||InYard||air||climbing||toy||follow||sneaking||panel.IsVisible;
    void Notify(string title,string detail,bool ready=false){
        popup.title=title;popup.detail=detail;popup.ready=ready;popup.seconds=ready?remainingSeconds:0;
        popup.Place(work.Right-popup.Width-14,work.Bottom-popup.Height-Size-19,work);
        popup.Show();popup.Refresh();
    }
    public void Later(){
        popup.Hide();popup.ready=false;manual=false;deferred=true;remainingSeconds=45;nextPoll=DateTime.UtcNow.AddHours(4);
    }
    void TickUpdate(){
        if(ending||installing)return;
        bool busy=Occupied;
        if(busy&&popup.IsVisible&&(!manual||game!=null||nest!=null||hidden)){popup.Hide();manual=false;if(pending!=null)nextPoll=DateTime.UtcNow.AddSeconds(5);}
        if(quiet||Desktop.Full()){if(popup.IsVisible)popup.Hide();manual=false;return;}
        if(popup.IsVisible){
            if(popup.ready&&!busy&&popup.seconds>0&&!popup.IsMouseOver){
                popup.seconds=--remainingSeconds;
                if(popup.seconds==0){Install();return;}
                popup.Refresh();
            }
            return;
        }
        if(checking||DateTime.UtcNow<nextPoll)return;
        if(pending!=null){if(!busy)Notify("蛋蛋鼠有更新啦",pending.notes,true);return;}
        CheckUpdate(false);
    }
    public void CheckUpdate(bool byHand){
        if(ending||popup==null||installing)return;
        if(!Package.Enabled){
            if(byHand){manual=true;Notify("蛋蛋鼠桌宠","开源版 · 离线运行\n存档在程序旁的「鼠窝.ini」。\n右键打开菜单，拖动蛋蛋鼠可以搬家。");}
            return;
        }
        if(byHand){
            manual=true;deferred=false;remainingSeconds=45;
            if(pending!=null){Notify("蛋蛋鼠有更新啦",pending.notes,true);return;}
            Notify("正在检查更新","正在联系更新服务器，完成后会自动校验下载的文件。");
        }
        if(checking)return;
        checking=true;deferred=false;panel.Refresh();
        ThreadPool.QueueUserWorkItem(_=>{
            Package result=null;
            string status="已是最新版",info="当前桌宠已是最新版本。打开时会自动检查，运行期间每 4 小时检查一次。";
            bool failed=false;
            try{
                var p=Package.Check();
                if(p.build>Package.Current){
                    if(File.Exists(Package.Failed)&&File.ReadAllText(Package.Failed)==p.hash){
                        status="已保留上一版";info="这个版本上次启动失败，已暂停安装。下个新版发布后会再试。";
                    }else{p.Fetch();result=p;}
                }
            }catch(Exception ex){
                failed=true;status="更新暂未完成";
                info=ex is WebException?"暂时连不上服务器。桌宠可以继续使用，稍后会自动重试。":
                    ex is UnauthorizedAccessException||ex is IOException&&!(ex is InvalidDataException)?
                    "请检查桌宠所在文件夹是否可写，并确认磁盘有足够空间。":"更新文件校验失败，已保留原版。";
            }
            Dispatcher.BeginInvoke(new Action(()=>{
                if(ending)return;
                checking=false;pending=result;panel.Refresh();
                if(deferred)return;
                nextPoll=DateTime.UtcNow.AddMinutes(failed?15:240);
                if(manual&&!quiet&&!Desktop.Full()){
                    if(result==null)Notify(status,info);else Notify("蛋蛋鼠有更新啦",result.notes,true);
                }else if(result!=null)nextPoll=DateTime.UtcNow;
            }));
        });
    }
    public void Install(){
        if(ending||installing||pending==null)return;
        if(quiet||game!=null||nest!=null||Busy||Desktop.Full()||down||baiting){
            remainingSeconds=45;
            popup.Hide();manual=false;nextPoll=DateTime.UtcNow.AddSeconds(15);return;
        }
        installing=true;
        try{
            RememberHome();Save();
            if(!saveOk)throw new IOException();
            pending.Handoff();Exit();
        }catch{
            remainingSeconds=45;installing=false;pending=null;manual=true;nextPoll=DateTime.UtcNow.AddMinutes(15);
            Notify("暂时无法安装","请确认桌宠目录可以写入，稍后再点「检查更新」。已保留当前程序。");
        }
    }
    public void StartUpdates(string[] args){
        popup=new UpdateBubble(this);
        if(!Package.Enabled)return;
        nextPoll=DateTime.UtcNow.AddSeconds(6);
        poll=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        poll.Tick+=(s,e)=>TickUpdate();poll.Start();
        if(args.Length==3&&args[1]=="--updated"&&Guid.TryParseExact(args[2],"N",out var nonce)){
            var ack=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
            ack.Tick+=(s,e)=>{
                ack.Stop();
                try{using(var ev=EventWaitHandle.OpenExisting(@"Local\Dandan.Ready."+nonce.ToString("N")))ev.Set();}catch(WaitHandleCannotBeOpenedException){}
                if(!quiet)Say("更新好啦！",3);
            };ack.Start();
        }
        if(args.Length==2&&args[1]=="--restored"&&!Desktop.Full())Notify("已恢复上一版","新版启动没有完成，已恢复原来的桌宠。");
    }
}