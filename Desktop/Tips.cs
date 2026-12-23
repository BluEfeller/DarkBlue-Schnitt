using System.Windows;
using System.Windows.Controls;

namespace DarkBlue;

public partial class Editor
{
    void SetTip(FrameworkElement element, string help, string? action = null)
    {
        string shortcut = action is null ? "" : HintKey(action);
        element.ToolTip = shortcut.Length == 0 ? help : $"{help}\nTastenkürzel  {shortcut}";
        ToolTipService.SetShowOnDisabled(element, true);
    }

    void Tips()
    {
        SetTip(NewBtn, "Erstellt ein leeres Projekt.", "Neu");
        SetTip(OpenBtn, "Öffnet ein gespeichertes DarkBluE-Projekt.", "Öffnen");
        SetTip(SaveBtn, "Speichert das aktuelle Projekt.", "Speichern");
        SetTip(SaveAsBtn, "Speichert das Projekt unter einem neuen Namen oder an einem anderen Ort.", "Speichern als");
        SetTip(DemoBtn, "Öffnet ein zehnsekündiges Beispielprojekt und ersetzt das aktuelle Projekt. Bei ungespeicherten Änderungen erscheint eine Speicherabfrage.", "Demo");
        SetTip(SettingsBtn, "Zeigt die Tastenkürzel an und lässt sie ändern.", "Tasten");
        SetTip(RenderBtn, "Exportiert die Zeitleiste als MP4 mit der gewählten Qualität und dem gewählten Encoder.");

        SetTip(ProbeBtn, "Prüft mit fünf Bildern, welche der vier Encoder bei der gewählten Projektauflösung und Bildrate funktionieren.");
        SetTip(Encoder, "Wählt den H.264-Encoder für den Export. x264 verwendet die CPU. NVENC, AMF und QSV nutzen unterstützte Hardware.");
        SetTip(Quality, "Bestimmt die Kompression beim Export. Höhere Qualität erhält mehr Details und ergibt meist größere Dateien.");
        SetTip(PreviewSize, "Wählt die Vorschauauflösung. Eine niedrigere Stufe kann die Wiedergabe beschleunigen.");
        SetTip(Resolution, "Bestimmt die Bildgröße des Projekts und der exportierten Datei.");
        SetTip(Rate, "Wählt die Bilder pro Sekunde für Projekt und Export. Die Bildrate bestimmt auch die Schrittweite beim Einzelbildsprung.");

        SetTip(ImportBtn, "Lädt Video-, Bild- und Audiodateien in die Medienliste.", "Importieren");
        SetTip(Media, "Doppelklick hängt ein Medium an. Ziehen legt es an einer bestimmten Stelle der Zeitleiste ab.");
        SetTip(Screen, "Sichtbare Clips lassen sich im Bild verschieben und an den Eckgriffen skalieren. Alt setzt das Einrasten aus.");
        SetTip(Clock, "Aktuelle Position des Abspielkopfs.");
        SetTip(Length, "Gesamtdauer des Projekts.");
        SetTip(HomeBtn, "Springt zum Projektanfang.", "Anfang");
        SetTip(BackBtn, "Springt ein Bild zurück.", "Zurück");
        SetTip(PlayBtn, "Startet oder pausiert die Wiedergabe.", "Wiedergabe");
        SetTip(NextBtn, "Springt ein Bild vor.", "Vorwärts");

        SetTip(UndoBtn, "Macht die letzte Bearbeitung rückgängig.", "Rückgängig");
        SetTip(RedoBtn, "Stellt die zuletzt rückgängig gemachte Bearbeitung wieder her.", "Wiederholen");
        SetTip(VideoAddBtn, "Fügt eine Spur für Videos und Bilder hinzu.", "Videospur");
        SetTip(AudioAddBtn, "Fügt eine Spur für Ton hinzu.", "Tonspur");
        SetTip(TextBtn, "Fügt am Abspielkopf einen Titelclip ein.", "Titel");
        SetTip(EffectBtn, "Öffnet die Effektauswahl für das gewählte Video oder Bild.", "Effekte");
        SetTip(CutBtn, "Teilt den gewählten Clip am Abspielkopf.", "Teilen");
        SetTip(CopyBtn, "Erstellt eine Kopie des gewählten Clips in der Zeitleiste.", "Duplizieren");
        SetTip(SoundBtn, "Trennt nur die ausgewählten Tonspuren. Die übrigen bleiben am Videoclip.", "Ton trennen");
        SetTip(DeleteBtn, "Entfernt den gewählten Clip aus der Zeitleiste.", "Löschen");
        SetTip(FitBtn, "Passt den Zoom so an, dass das gesamte Projekt in der Zeitleiste sichtbar ist.", "Einpassen");
        SetTip(Zoom, "Vergrößert oder verkleinert die Zeitachse. Das Mausrad zoomt um den Mauszeiger.");

        SetTip(Line, "Klick in die Zeitachse setzt den Abspielkopf.\nClips verschieben oder an ihren Kanten trimmen. Alt setzt das Einrasten aus.\nKlick auf einen Spurkopf öffnet die Spureinstellungen. Rechtsklick zeigt weitere Befehle.");
        SetTip(Progress, "Fortschritt beim Export.");
    }
}
