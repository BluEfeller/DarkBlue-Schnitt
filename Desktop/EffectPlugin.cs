// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace DarkBlue;

// v1 is declarative. Only built-in filter IDs and bounded values may enter the project.
internal sealed record EffectPlugin(int ApiVersion,string Name,string Filter,double Brightness,double Contrast,double Saturation){
    private static readonly JsonSerializerOptions Options=new(){
        PropertyNamingPolicy=JsonNamingPolicy.CamelCase,WriteIndented=true,MaxDepth=4,
        RespectRequiredConstructorParameters=true,RespectNullableAnnotations=true,
        AllowDuplicateProperties=false,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow
    };
    public static EffectPlugin Parse(string json){
        var p=JsonSerializer.Deserialize<EffectPlugin>(json,Options)??throw new InvalidDataException("Leere Vorlage.");
        if(p.ApiVersion!=1)throw new InvalidDataException("Nur Plugin-Version 1 wird unterstützt.");
        if(string.IsNullOrWhiteSpace(p.Name)||p.Name.Length>64||p.Name.Any(char.IsControl))
            throw new InvalidDataException("Name mit 1 bis 64 Zeichen erforderlich.");
        if(!Clip.Filters.ContainsKey(p.Filter))throw new InvalidDataException("Unbekannter Filter.");
        if(p.Brightness is not (>=-1 and <=1)||p.Contrast is not (>=0 and <=3)||p.Saturation is not (>=0 and <=3))
            throw new InvalidDataException("Helligkeit muss zwischen −1 und 1 liegen, Kontrast und Sättigung zwischen 0 und 3.");
        return p;
    }
    public static string Export(Clip c,string name){
        var json=JsonSerializer.Serialize(new EffectPlugin(1,name,c.Effect,c.Bright,c.Contrast,c.Sat),Options);
        Parse(json);return json;
    }
    public void Apply(Clip c){
        if(c.Kind is not ("image" or "video"))throw new InvalidOperationException("Bitte Bild oder Video auswählen.");
        (c.Effect,c.Bright,c.Contrast,c.Sat)=(Filter,Brightness,Contrast,Saturation);
    }
}
