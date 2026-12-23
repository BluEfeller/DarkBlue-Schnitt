using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows;

namespace DarkBlue;
static class Startup {
    [STAThread] public static void Main(string[] args){
        if(args is ["--apply-update",var id,var key]){
            if(int.TryParse(id,out int parent)&&Guid.TryParse(key,out var token))UpdateProcess.Apply(parent,token);
            return;
        }
        if(args is ["--after-update",var helper]&&int.TryParse(helper,out int pid))_=Task.Run(()=>UpdateProcess.Cleanup(pid));
        var app=new Application();
        app.DispatcherUnhandledException+=(_,e)=>{MessageBox.Show(e.Exception.ToString(),"DarkBluE Schnitt");e.Handled=true;};
        app.Run(new Editor());
    }
    static bool Available(string name){
        try{
            using var p=FF.Run(name,"-version");
            string? line=p.StandardOutput.ReadLine();
            return line!=null&&System.Text.RegularExpressions.Regex.IsMatch(line,@"version (?:n)?(?:[7-9]|[1-9][0-9])\.");
        }catch{return false;}
    }
    public static async Task<bool> Setup(Action<string> message){
        if(await Task.Run(()=>Available("ffmpeg")&&Available("ffprobe")))return true;
        if(MessageBox.Show("FFmpeg 7 oder neuer wird benötigt. FFmpeg und ffprobe von gyan.dev herunterladen und lokal unter tools ablegen? Ca. 114 MiB.","Medienwerkzeuge",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return false;
        string folder=Path.Combine(AppContext.BaseDirectory,"tools");
        Directory.CreateDirectory(folder);
        string tmp=Path.GetTempFileName();
        try{
            message("FFmpeg wird geladen …");
            using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(15)};
            const string id="ffmpeg-9.1-essentials_build";
            await using(var stream=File.Create(tmp)){
                using var input=await client.GetStreamAsync("https://www.gyan.dev/ffmpeg/builds/packages/"+id+".zip");
                await input.CopyToAsync(stream);
                stream.Position=0;
                if(Convert.ToHexString(await SHA256.HashDataAsync(stream))!="B9BBBB3ACECE000CBEEC994F856649354E52C773807841E78908374B24D658FD")throw new Exception("Abweichende Prüfsumme. Bitte FFmpeg manuell bereitstellen.");
            }
            message("Medienwerkzeuge werden entpackt …");
            await Task.Run(()=>{
                using var zip=ZipFile.OpenRead(tmp);
                foreach(var name in new[]{"ffmpeg.exe","ffprobe.exe"}){
                    var target=Path.Combine(folder,name);
                    if(File.Exists(target))throw new Exception("Vorhandene Datei bitte prüfen: "+target);
                    zip.GetEntry(id+"/bin/"+name)!.ExtractToFile(target);
                }
            });
            return await Task.Run(()=>Available("ffmpeg")&&Available("ffprobe"));
        }finally{File.Delete(tmp);}
    }
}
