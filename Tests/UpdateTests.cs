using DarkBlue;
using System.Security.Cryptography;
using System.Text.Json;
static class UpdateTests {
    public static void Run(string archive){
        var temp=Directory.CreateTempSubdirectory();
        try{
            string stage=Path.Combine(temp.FullName,"stage"),dest=Path.Combine(temp.FullName,"dest");
            var f=new FileInfo(archive);
            using var stream=f.OpenRead();
            var sha=Convert.ToHexString(SHA256.HashData(stream));
            string Json(string version,bool draft=false,bool pre=false)=>JsonSerializer.Serialize(new{body="Neu: Test",tag_name="v"+version,draft,prerelease=pre,assets=new[]{new{name=$"DarkBluE-Schnitt-{version}-Windows-x64.zip",size=f.Length,digest="sha256:"+sha,state="uploaded"}}});
            var current=new Version(0,7,0);
            if(ReleaseFeed.Parse(Json("0.7.0"),current)!=null||ReleaseFeed.Parse(Json("0.6"),current)!=null||
               ReleaseFeed.Parse(Json("0.8.0",true),current)!=null||ReleaseFeed.Parse(Json("0.9.0",false,true),current)!=null||
               ReleaseFeed.Parse(Json("0.10.0"),current)==null||ReleaseFeed.Allowed("../file.dll")||ReleaseFeed.Allowed("tools/ffmpeg.exe"))throw new Exception("release rules");
            var number=f.Name["DarkBluE-Schnitt-".Length..^"-Windows-x64.zip".Length];
            var pkg=ReleaseFeed.Parse(Json(number),new Version(0,0,0))!;
            if(pkg.Notes!="Neu: Test")throw new Exception("release notes");
            try{ReleaseFeed.Extract(pkg with{Hash=new string('0',64)},archive,stage,default);throw new Exception("hash");}catch(InvalidDataException){}
            ReleaseFeed.Extract(pkg,archive,stage,default);
            Directory.CreateDirectory(Path.Combine(dest,"tools"));
            var app=Path.Combine(dest,"DarkBlue.exe");
            File.WriteAllText(app,"original");
            var project=Path.Combine(dest,"Projekt.dbcut2");File.WriteAllText(project,"keep");
            var tool=Path.Combine(dest,"tools","ffmpeg.exe");File.WriteAllText(tool,"keep");
            try{InstallFiles.Apply(stage,dest,()=>throw new InvalidOperationException("test failure"));throw new Exception("rollback");}catch(InvalidOperationException){}
            if(File.ReadAllText(app)!="original"||File.Exists(Path.Combine(dest,"DarkNative.dll")))throw new Exception("restore");
            InstallFiles.Apply(stage,dest,()=>{});
            if(File.ReadAllText(project)!="keep"||File.ReadAllText(tool)!="keep"||new FileInfo(app).Length<10000)throw new Exception("install");
            Console.WriteLine("Update OK: versions, SHA256, actual ZIP, rollback, install, tools and project retained.");
        }finally{temp.Delete(true);}
    }
}
