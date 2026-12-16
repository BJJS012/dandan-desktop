using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Diagnostics;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

// One signed Windows archive for manual downloads and in-app updates.
internal static class Releases {
    const string Repository="BJJS012/dandan-desktop";
    const string Web="https://github.com/"+Repository+"/releases/";
    const string Api="https://api.github.com/repos/"+Repository+"/releases/";
    internal const int MaxBytes=33554432;
    [DataContract] sealed class Release {
        [DataMember] public Asset[] assets {get;set;}
        [DataMember] public bool draft {get;set;}
        [DataMember] public bool prerelease {get;set;}
    }
    [DataContract] sealed class Asset {
        [DataMember] public long id {get;set;}
        [DataMember] public string name {get;set;}
    }

    internal static bool Allowed(Uri uri){
        return uri!=null && uri.IsAbsoluteUri && uri.Scheme==Uri.UriSchemeHttps &&
            uri.IsDefaultPort && uri.UserInfo.Length==0 &&
            (uri.Host=="github.com" || uri.Host=="api.github.com" ||
             uri.Host=="release-assets.githubusercontent.com" ||
             uri.Host=="objects.githubusercontent.com" ||
             uri.Host=="github-releases.githubusercontent.com");
    }
    static void Get(string url,Stream output,int limit,bool json=false){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var uri=new Uri(url);
        var watch=Stopwatch.StartNew();
        for(int i=0;i<5;i++){
            if(!Allowed(uri))throw new InvalidDataException();
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.AllowAutoRedirect=false;
            req.Timeout=12000;req.ReadWriteTimeout=20000;
            req.UserAgent="DandanDesktop/1";
            req.Accept=json?"application/vnd.github+json":"application/octet-stream";
            req.Headers["Cache-Control"]="no-cache";
            HttpWebResponse response;
            try{response=(HttpWebResponse)req.GetResponse();}
            catch(WebException ex){if(ex.Response!=null)ex.Response.Close();throw;}
            using(response){
                int code=(int)response.StatusCode;
                if(code==301||code==302||code==303||code==307||code==308){
                    if(!Uri.TryCreate(uri,response.Headers["Location"],out Uri target))throw new InvalidDataException();
                    uri=target;
                    continue;
                }
                if(code!=200||response.ContentLength>limit)throw new InvalidDataException();
                using(var s=response.GetResponseStream()){
                    int n,total=0;var b=new byte[65536];
                    while((n=s.Read(b,0,b.Length))>0){
                        total+=n;
                        if(total>limit||watch.Elapsed.TotalMinutes>4)throw new InvalidDataException();
                        output.Write(b,0,n);
                    }
                    if(response.ContentLength>=0 && total!=response.ContentLength)throw new WebException("Incomplete response");
                }
                return;
            }
        }
        throw new InvalidDataException();
    }
    static void ViaApi(string release,string file,Stream dst,int max){
        using(var stream=new MemoryStream()){
            Get(Api+release,stream,262144,true);
            stream.Position=0;
            var info=(Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(stream);
            if(info==null||info.draft||info.prerelease||info.assets==null)throw new InvalidDataException();
            foreach(var a in info.assets){
                if(a!=null&&a.name==file&&a.id>0){
                    Get(Api+"assets/"+a.id,dst,max);
                    return;
                }
            }
            throw new WebException("Release asset missing");
        }
    }
    internal static void Download(int build,Stream dst,int max){
        string file=build==0?"latest.txt":"Dandan.zip";
        string tag="v1.0."+build;
        string path=build==0?"latest/download/":"download/"+tag+"/";
        try{Get(Web+path+file,dst,max);}
        catch(IOException){dst.SetLength(0);dst.Position=0;ViaApi(build==0?"latest":"tags/"+tag,file,dst,max);}
        catch(WebException){dst.SetLength(0);dst.Position=0;ViaApi(build==0?"latest":"tags/"+tag,file,dst,max);}
    }
    // Read only the one known executable. Never unpack paths from the archive.
    internal static void Extract(Stream input,Stream output,int length){
        using(var zip=new ZipArchive(input,ZipArchiveMode.Read,true)){
            var entry=zip.GetEntry("蛋蛋鼠桌宠/蛋蛋鼠桌宠.exe");
            if(entry==null||entry.Length!=length)throw new InvalidDataException();
            using(var src=entry.Open()){
                int n,total=0;var bytes=new byte[65536];
                while((n=src.Read(bytes,0,bytes.Length))>0){
                    total+=n;
                    if(total>length)throw new InvalidDataException();
                    output.Write(bytes,0,n);
                }
                if(total!=length)throw new InvalidDataException();
            }
        }
    }
}
