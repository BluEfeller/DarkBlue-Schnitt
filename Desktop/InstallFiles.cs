using System.IO;
namespace DarkBlue;
static class InstallFiles {
    // Replace only packaged files. Keep the backup on the same volume for atomic moves.
    public static void Apply(string stage,string target,Action restart){
        var backup=Directory.CreateDirectory(Path.Combine(target,".previous-"+Guid.NewGuid().ToString("N")));
        List<(string dest,string? old)> journal=[];
        try{
            foreach(var file in Directory.EnumerateFiles(stage,"*",SearchOption.AllDirectories)){
                string rel=Path.GetRelativePath(stage,file).Replace('\\','/');
                if(!ReleaseFeed.Allowed(rel))throw new IOException("Unerwartete Datei im Installationsordner.");
                string dest=Path.Combine(target,rel);
                var dir=Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                if(dir.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Verknüpfter Zielordner.");
                string? old=null;
                if(File.Exists(dest)){
                    old=Path.Combine(backup.FullName,rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(old)!);
                    File.Move(dest,old);
                }
                journal.Add((dest,old));
                File.Copy(file,dest,false);
            }
            restart();
        }catch(Exception error){
            bool restored=true;
            foreach(var (dest,old) in journal.AsEnumerable().Reverse()){
                try{File.Delete(dest);if(old!=null)File.Move(old,dest);}
                catch{restored=false;}
            }
            if(!restored)throw new IOException("Wiederherstellung unvollständig. Sicherung unter "+backup.FullName,error);
            try{backup.Delete(true);}catch{}
            throw;
        }
        try{backup.Delete(true);}catch{}
    }
}
