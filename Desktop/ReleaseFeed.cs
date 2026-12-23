using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace DarkBlue;

record Package(Version Version,string Tag,string Name,long Size,string Hash,bool Private,string Notes);
static class ReleaseFeed {
    const string Repo="BluEfeller/DarkBlue-Schnitt";
    const string Endpoint="repos/"+Repo+"/releases/latest";
    const long Limit=350L*1024*1024;
    static readonly string Cli=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"GitHub CLI","gh.exe");
    static readonly HttpClient Http=new(new HttpClientHandler{AllowAutoRedirect=false}){
        Timeout=TimeSpan.FromMinutes(10),MaxResponseContentBufferSize=2_000_000,
        DefaultRequestHeaders={{"User-Agent","DarkBlue-Schnitt-Updater/1.0"}}};
    public static Version Installed {
        get{var v=typeof(ReleaseFeed).Assembly.GetName().Version!;return new(v.Major,v.Minor,v.Build);}
    }
    public static Package? Parse(string json,Version installed,bool viaCli=false){
        using var doc=JsonDocument.Parse(json);var root=doc.RootElement;
        if(root.GetProperty("draft").GetBoolean()||root.GetProperty("prerelease").GetBoolean())return null;
        string tag=root.GetProperty("tag_name").GetString()??"";
        var match=Regex.Match(tag,@"\Av?([0-9]{1,5}\.[0-9]{1,5}(?:\.[0-9]{1,5})?)\z");
        if(!match.Success)return null;
        string number=match.Groups[1].Value;
        var v=Version.Parse(number.Count(c=>c=='.')==1?number+".0":number);
        if(v<=installed)return null;
        foreach(var asset in root.GetProperty("assets").EnumerateArray()){
            string name=asset.GetProperty("name").GetString()??"";
            if(name!=$"DarkBluE-Schnitt-{number}-Windows-x64.zip"&&name!=$"DarkBluE-Schnitt-{v}-Windows-x64.zip")continue;
            if(asset.GetProperty("state").GetString()!="uploaded")continue;
            long size=asset.GetProperty("size").GetInt64();
            string digest=asset.TryGetProperty("digest",out var hash)?hash.GetString()??"":"";
            if(size is >0 and <=Limit&&Regex.IsMatch(digest,@"\Asha256:[0-9a-fA-F]{64}\z"))
                return new(v,tag,name,size,digest[7..],viaCli,root.TryGetProperty("body",out var body)?body.GetString()?.Trim()??"":"");
        }
        throw new InvalidDataException("Neueres Release ohne passendes Windows-Paket mit SHA-256.");
    }
    static async Task<string> Gh(CancellationToken token,params string[] args){
        var info=new ProcessStartInfo(Cli){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
            RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(Cli)!};
        info.Environment["GH_PROMPT_DISABLED"]="1";info.Environment["GH_HOST"]="github.com";
        foreach(var arg in args)info.ArgumentList.Add(arg);
        using var p=Process.Start(info)!;p.StandardInput.Close();
        using var reg=token.Register(()=>{try{p.Kill(true);}catch{}});
        var output=p.StandardOutput.ReadToEndAsync();var errors=p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync(token);await errors;
        if(p.ExitCode!=0)throw new IOException("GitHub-Release nicht abrufbar. Anmeldung, Leserechte und veröffentlichtes Release prüfen.");
        return await output;
    }
    public static async Task<Package?> Check(CancellationToken token){
        using var r=await Http.GetAsync("https://api.github.com/"+Endpoint,token);
        if(r.StatusCode==HttpStatusCode.NotFound){
            if(File.Exists(Cli))return Parse(await Gh(token,"api","--hostname","github.com",Endpoint),Installed,true);
            throw new IOException("Kein öffentliches Release gefunden. Für private Releases GitHub CLI anmelden.");
        }
        r.EnsureSuccessStatusCode();return Parse(await r.Content.ReadAsStringAsync(token),Installed);
    }
    static async Task Download(Package pkg,string file,CancellationToken ct){
        if(pkg.Private){
            await Gh(ct,"release","download",pkg.Tag,"--repo","github.com/"+Repo,"--pattern",pkg.Name,"--output",file);
            return;
        }
        Uri url=new($"https://github.com/{Repo}/releases/download/{pkg.Tag}/{pkg.Name}");
        for(int i=0;i<5;i++){
            if(url.Scheme!="https"||!url.IsDefaultPort||url.UserInfo!=""||url.Host is not ("github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com"))
                throw new IOException("Unbekanntes Downloadziel.");
            using var r=await Http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,ct);
            if((int)r.StatusCode is >=300 and <400&&r.Headers.Location is {} next){url=new Uri(url,next);continue;}
            r.EnsureSuccessStatusCode();
            await using var input=await r.Content.ReadAsStreamAsync(ct);
            await using var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write);
            byte[] buf=new byte[131072];int n;
            while((n=await input.ReadAsync(buf,ct))>0){
                if(output.Position+n>pkg.Size)throw new InvalidDataException("Download zu groß.");
                await output.WriteAsync(buf.AsMemory(0,n),ct);
            }
            return;
        }
        throw new IOException("Zu viele Weiterleitungen.");
    }
    public static async Task<string> Stage(Package pkg,CancellationToken ct){
        var dir=Directory.CreateTempSubdirectory("DarkBlueUpdate-");
        try{
            string zip=Path.Combine(dir.FullName,"update.zip"),stage=Path.Combine(dir.FullName,"app");
            await Download(pkg,zip,ct);
            Extract(pkg,zip,stage,ct);File.Delete(zip);return stage;
        }catch{try{dir.Delete(true);}catch{}throw;}
    }
    public static void Extract(Package pkg,string zip,string stage,CancellationToken ct){
        using var input=File.OpenRead(zip);
        if(input.Length!=pkg.Size||!Convert.ToHexString(SHA256.HashData(input)).Equals(pkg.Hash,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Prüfsumme oder Dateigröße stimmt nicht.");
        input.Position=0;using var archive=new ZipArchive(input,ZipArchiveMode.Read);
        long total=0;string root=pkg.Name[..^"-Windows-x64.zip".Length]+"/";
        if(archive.Entries.Count>3000)throw new InvalidDataException("Zu viele Dateien.");
        foreach(var e in archive.Entries){
            ct.ThrowIfCancellationRequested();
            string path=e.FullName.Replace('\\','/');
            if(!path.StartsWith(root,StringComparison.Ordinal))throw new InvalidDataException("Falscher Paketordner.");
            if(path.EndsWith('/'))continue;
            string relative=path[root.Length..];
            if(!Allowed(relative)||e.Length>800_000_000-total)throw new InvalidDataException("Unzulässiger Paketinhalt.");
            total+=e.Length;
            string dest=Path.Combine(stage,relative);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);e.ExtractToFile(dest,false);
        }
        foreach(string name in new[]{"DarkBlue.exe","DarkBlue.dll","DarkBlue.deps.json","DarkBlue.runtimeconfig.json","DarkNative.dll","coreclr.dll","hostfxr.dll","PresentationFramework.dll"})
            if(!File.Exists(Path.Combine(stage,name)))throw new InvalidDataException("Unvollständiges Windows-Paket.");
        var v=AssemblyName.GetAssemblyName(Path.Combine(stage,"DarkBlue.dll"));
        if(v.Name!="DarkBlue"||v.Version!=new Version(pkg.Version.Major,pkg.Version.Minor,pkg.Version.Build,0))
            throw new InvalidDataException("Programmversion passt nicht zum Release.");
    }
    public static bool Allowed(string path){
        if(path is "createdump.exe" or "DarkBlue.exe" or "DarkBlue.runtimeconfig.json" or "DarkBlue.deps.json" or "README.md" or "LICENSE" or "DOTNET-LICENSE.txt" or "ThirdPartyNotices.txt" or "Demo/Licht.mp4" or "Demo/Orbit.mp4" or "Demo/Puls.wav" or "Demo/Bass.wav")return true;
        return Regex.IsMatch(path,@"\A(?:[a-z]{2}(?:-[A-Za-z]{2,4})?/)?[a-zA-Z0-9_][a-zA-Z0-9_.-]*\.dll\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
}
