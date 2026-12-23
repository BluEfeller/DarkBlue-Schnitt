using DarkBlue;

public static class PluginTests
{
    private const string Valid = """{"apiVersion":1,"name":"Kino","filter":"Warm","brightness":-0.1,"contrast":1.2,"saturation":0.8}""";

    public static void Run()
    {
        var clip = new Clip { Kind = "video", Start = 3.5, X = -0.25, Y = 0.4, Volume = 0.6 };
        EffectPlugin.Parse(Valid).Apply(clip);
        var copy=EffectPlugin.Parse(EffectPlugin.Export(clip,"Kino"));
        if(copy!=EffectPlugin.Parse(Valid))throw new Exception("JSON round trip");
        Reject(Valid[..^1] + ",\"name\":\"Test\"}", "Doppelter Name");
        Reject(Valid.Replace("\"apiVersion\":1,", ""), "Fehlende API-Version");
        if (clip.Effect != "Warm" || clip.Bright != -0.1 || clip.Contrast != 1.2 || clip.Sat != 0.8)
            throw new InvalidOperationException("Das Plugin muss Filter, Helligkeit, Kontrast und Sättigung anwenden.");
        if (clip.Start != 3.5 || clip.X != -0.25 || clip.Y != 0.4 || clip.Volume != 0.6)
            throw new InvalidOperationException("Das Plugin muss Position und Lautstärke erhalten.");

        Reject(Valid.Replace("\"apiVersion\":1", "\"apiVersion\":2"), "Unbekannte API-Version");
        Reject(Valid.Replace("\"Warm\"", "\"FremdFilter\""), "Unbekannter Filter");
        Reject(Valid[..^1] + ",\"volume\":0.1}", "Unbekanntes Feld");
        Reject(Valid.Replace("-0.1", "99"), "Helligkeit außerhalb des Wertebereichs");
        Reject(Valid.Replace("1.2", "-1"), "Negativer Kontrast");
        Reject(Valid.Replace("0.8", "\"0.8\""), "Sättigung als Text");
    }

    private static void Reject(string json, string description)
    {
        try
        {
            EffectPlugin.Parse(json);
        }
        catch (Exception)
        {
            return;
        }
        throw new InvalidOperationException($"Das Plugin wurde trotz ungültiger Daten akzeptiert ({description}).");
    }
}
