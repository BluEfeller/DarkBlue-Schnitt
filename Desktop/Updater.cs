using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
namespace DarkBlue;
public partial class Editor {
    readonly DispatcherTimer updateTimer=new(){Interval=TimeSpan.FromHours(6)};
    Package? available;
    bool checking,updating,installing;
    static readonly string ManualFile=Path.Combine(Path.GetDirectoryName(Recovery)!,"manual-updates");
    string checkStatus="Suche noch nicht ausgeführt.";
    event Action? UpdateChanged;
    void SetupUpdates(){
        VersionLabel.Text="v"+ReleaseFeed.Installed;
        VersionLabel.MouseLeftButtonUp+=(_,_)=>ShowUpdates();
        UpdateBtn.Click+=(_,_)=>ShowUpdates();
        updateTimer.Tick+=async(_,_)=>await CheckUpdates(false);
        Loaded+=(_,_)=>{if(!File.Exists(ManualFile)){updateTimer.Start();_=CheckUpdates(false);}};
        Closed+=(_,_)=>updateTimer.Stop();
    }
    async Task CheckUpdates(bool manual){
        if(checking||closing||updating)return;
        checking=true;UpdateChanged?.Invoke();
        VersionLabel.ToolTip="Suche nach Updates …";
        string info;
        try{
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            available=await Task.Run(()=>ReleaseFeed.Check(timeout.Token));
            info=available==null?"Keine neuere stabile Version gefunden.":"Version "+available.Version+" ist verfügbar.";
        }catch(Exception ex){
            available=null;info="Update-Prüfung fehlgeschlagen. "+ex.Message;
        }finally{checking=false;}
        if(closing)return;
        checkStatus=info;UpdateChanged?.Invoke();
        VersionLabel.ToolTip=info+"\nÄnderungsverlauf und Einstellungen öffnen.";
        UpdateBtn.Visibility=available==null?Visibility.Collapsed:Visibility.Visible;
        if(available!=null)UpdateBtn.Content="↑ Update "+available.Version;
        if(manual)Status(info);
    }
    async Task UpdateNow(){
        if(updating||checking||available is not {} pkg)return;
        if(exportCancel!=null){Status("Vor dem Update bitte den Export abschließen.");return;}
        string? stage=null;
        updating=true;UpdateBtn.IsEnabled=false;RenderBtn.IsEnabled=false;
        try{
            UpdateBtn.Content="Laden und prüfen …";
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
            timeout.CancelAfter(TimeSpan.FromMinutes(12));
            stage=await Task.Run(()=>ReleaseFeed.Stage(pkg,timeout.Token));
            if(closing)return;
            StopPlay();System.Windows.Input.Keyboard.ClearFocus();
            if(!Confirm())return;
            using(var probe=new FileStream(Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".tmp"),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){}
            IsEnabled=false;UpdateBtn.Content="Neustart …";
            await Task.Run(()=>UpdateProcess.Prepare(stage));
            stage=null;installing=true;Close();
        }catch(Exception ex){
            if(!closing)MessageBox.Show(this,"Update nicht gestartet. "+ex.Message,"DarkBluE Schnitt");
        }finally{
            if(stage!=null)try{Directory.GetParent(stage)!.Delete(true);}catch{}
            if(!closing){IsEnabled=true;updating=false;UpdateBtn.IsEnabled=true;RenderBtn.IsEnabled=true;UpdateBtn.Content="↑ Update "+pkg.Version;}
        }
    }
}
static class UpdateProcess {
    static string EventName(Guid key)=>@"Local\DarkBlue-"+key.ToString("N");
    static Process Run(string dir,params string[] args){
        var info=new ProcessStartInfo(Path.Combine(dir,"DarkBlue.exe")){WorkingDirectory=dir,UseShellExecute=false};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        return Process.Start(info)??throw new IOException("Programmstart fehlgeschlagen.");
    }
    public static void Prepare(string stage){
        var key=Guid.NewGuid();
        using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,EventName(key));
        using var helper=Run(stage,"--apply-update",Environment.ProcessId.ToString(),key.ToString());
        if(!ready.WaitOne(TimeSpan.FromSeconds(15))){
            if(!helper.HasExited)helper.Kill();
            throw new IOException("Das Hilfsprogramm konnte nicht gestartet werden.");
        }
    }
    public static void Apply(int pid,Guid key){
        string? target=null;
        try{
            using var parent=Process.GetProcessById(pid);
            var app=parent.MainModule!.FileName;
            if(!string.Equals(Path.GetFileName(app),"DarkBlue.exe",StringComparison.OrdinalIgnoreCase))return;
            string dest=Path.GetDirectoryName(app)!;
            using var ready=EventWaitHandle.OpenExisting(EventName(key));
            ready.Set();
            if(!parent.WaitForExit(60000))return;
            target=dest;
            InstallFiles.Apply(AppContext.BaseDirectory,dest,()=>{
                using var started=Run(dest,"--after-update",Environment.ProcessId.ToString());
                if(started.WaitForExit(1800))throw new IOException("Neue Version konnte nicht starten.");
            });
        }catch(Exception e){
            MessageBox.Show("Update fehlgeschlagen. "+e.Message,"DarkBluE Schnitt");
            if(target!=null)try{Run(target);}catch{}
        }
    }
    public static void Cleanup(int pid){
        try{
            using var helper=Process.GetProcessById(pid);
            var file=new FileInfo(helper.MainModule!.FileName);
            var dir=file.Directory?.Parent;
            if(file.Name!="DarkBlue.exe"||file.Directory?.Name!="app"||dir==null||
                !dir.Name.StartsWith("DarkBlueUpdate-",StringComparison.Ordinal)||
                !string.Equals(dir.Parent?.FullName,Path.TrimEndingDirectorySeparator(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase))return;
            if(helper.WaitForExit(30000))dir.Delete(true);
        }catch{}
    }
}
