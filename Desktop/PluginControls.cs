// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace DarkBlue;
public partial class Editor {
    void PluginControls(Clip c){
        const string pattern="DarkBluE-Effekt (*.json)|*.json";
        var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        var load=new Button{Content="Plugin laden",ToolTip="Lokale JSON-Vorlage anwenden. Ersetzt Filter und Farbwerte. Rückgängig mit "+HintKey("Rückgängig")};
        var save=new Button{Content="Speichern als …",ToolTip="Aktuellen Filter und Farbwerte als eigenes JSON-Plugin speichern."};
        row.Children.Add(load);row.Children.Add(save);Inspector.Children.Add(row);
        load.Click+=(_,_)=>{
            StopPlay();
            var dlg=new OpenFileDialog{Title="Effekt-Plugin laden",Filter=pattern};
            if(dlg.ShowDialog(this)!=true||Chosen!=c)return;
            try{
                using var file=File.OpenRead(dlg.FileName);
                if(file.Length>16384)throw new InvalidDataException("Maximal 16 KiB je Vorlage.");
                using var reader=new StreamReader(file,new System.Text.UTF8Encoding(false,true));
                var plugin=EffectPlugin.Parse(reader.ReadToEnd());
                Checkpoint();plugin.Apply(c);Sync();Status("Effekt übernommen · "+plugin.Name);
            }catch(Exception e){MessageBox.Show(this,e.Message,"Plugin konnte nicht geladen werden");}
        };
        save.Click+=(_,_)=>{
            StopPlay();
            var dlg=new SaveFileDialog{Title="Effekt-Plugin speichern",Filter=pattern,DefaultExt=".json",FileName="Mein Effekt",OverwritePrompt=true};
            if(dlg.ShowDialog(this)!=true||Chosen!=c)return;
            try{
                if(!Path.GetExtension(dlg.FileName).Equals(".json",StringComparison.OrdinalIgnoreCase))throw new IOException("Bitte eine .json-Datei wählen.");
                string json=EffectPlugin.Export(c,Path.GetFileNameWithoutExtension(dlg.FileName));
                File.WriteAllText(dlg.FileName,json);Status("Plugin gespeichert · "+dlg.SafeFileName);
            }catch(Exception e){MessageBox.Show(this,e.Message,"Plugin konnte nicht gespeichert werden");}
        };
    }
}
