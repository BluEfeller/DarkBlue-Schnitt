# DarkBluE Schnitt

> **Hinweis zum Einsatz von KI**  
> BluEfeller hat das Projekt initiiert, Funktionen vorgegeben und Vorabversionen unter Windows ausprobiert. Bei der Entwicklung kam OpenAI Codex mit mehreren KI-Modellen zum Einsatz. Die KI hat wesentliche Teile des C#- und C++-Codes geschrieben, Fehler analysiert, Tests und Dokumentation erstellt sowie beim Einrichten von GitHub Actions geholfen. Automatisierte Tests decken nur einen Teil der möglichen Hardware- und Medienkombinationen ab. Bitte sichere wichtige Projekte vor dem Testen.

DarkBluE Schnitt ist ein Videoeditor für Windows x64. Er unterstützt mehrere Bild- und Tonspuren, Keyframes für Position und Größe, Effektvorlagen und MP4-Export über CPU oder unterstützte Grafikkarten.

**Vorabversion 0.8.1** · [Windows und Quellcode herunterladen](https://github.com/BluEfeller/DarkBlue-Schnitt/releases/tag/v0.8.1) · [Änderungsverlauf](https://github.com/BluEfeller/DarkBlue-Schnitt/blob/v0.8.1/Desktop/CHANGELOG.txt) · [Selbst bauen](https://github.com/BluEfeller/DarkBlue-Schnitt/blob/v0.8.1/Desktop/BAUEN.md)

## Offizielles Projekt und Beiträge

[BluEfeller](https://github.com/BluEfeller) betreut das [Originalprojekt](https://github.com/BluEfeller/DarkBlue-Schnitt) und entscheidet über offizielle Releases. Eigene Versionen sind willkommen. Bitte kennzeichne sie als inoffiziell, damit sich die Herkunft erkennen lässt.

Für einen ersten Beitrag kannst du eine [Effektvorlage erstellen](https://github.com/BluEfeller/DarkBlue-Schnitt/blob/v0.8.1/Plugins/README.md), einen Fehler melden oder per Fork und Pull Request mitentwickeln. Die [Hinweise für Mitwirkende](https://github.com/BluEfeller/DarkBlue-Schnitt/blob/v0.8.1/CONTRIBUTING.md) erklären den Ablauf.

## Effekt-Plugins ausprobieren

Lade [Abendlicht.json](https://github.com/BluEfeller/DarkBlue-Schnitt/blob/v0.8.1/Plugins/Abendlicht.json) herunter oder entpacke die Datei aus dem Quellcode-ZIP. Wähle einen Videoclip oder ein Bild aus und klicke im Eigenschaftenfenster unter **Effekt-Plugins · JSON** auf **Plugin laden**. Unter **Farbe** kannst du den Look anpassen und über **Speichern als …** eine eigene Vorlage erstellen.

Die Schnittstelle v1 kombiniert vorhandene Filter und Farbwerte. Sie lädt keine ausführbaren Erweiterungen. Die Werte werden mit dem Projekt gespeichert.

## Lizenz

Copyright © 2026 DarkBluE Schnitt contributors. Ab 0.8.0 steht das Gesamtprojekt unter der [GNU General Public License, Version 3](https://github.com/BluEfeller/DarkBlue-Schnitt/blob/v0.8.1/LICENSE) (SPDX `GPL-3.0-only`). Du darfst das Programm verwenden, verändern und unter den Bedingungen der GPLv3 weitergeben. Bei Weitergabe von Binärdateien muss auch der zugehörige Quellcode gemäß der Lizenz verfügbar gemacht werden. Es besteht keine Gewährleistung im gesetzlich zulässigen Umfang.

Die früher unter MIT veröffentlichten Fassungen behalten ihre Lizenz. Der ursprüngliche Lizenztext steht am Ende dieser Datei. Die mitgelieferte .NET-Laufzeit hat eigene Lizenzhinweise. FFmpeg wird separat eingerichtet. Die Lizenz des Editors bestimmt nicht die Lizenz deiner geschnittenen Videos.

## Schnelltest für 0.8.1

1. Die MP4-Demo **Licht.mp4** öffnen und einen Videoclip in der Timeline auswählen. Die Demo enthält die drei Tonspuren **Puls**, **Bass** und **Signal**.
2. Bei pausierter Wiedergabe den Clip in der Vorschau verschieben oder an einer Ecke skalieren. Die Skalierung erhält das Seitenverhältnis. Kanten und Mittelpunkte rasten am Bildrahmen und an sichtbaren Grenzen anderer Clips ein. **Alt** unterdrückt das Einrasten.
3. Die Position ist zunächst statisch. Die gelben Hilfslinien richten Ebenen an ihren Begrenzungen aus, nicht an einzelnen Motiven im Video. **Position und Größe animieren** setzt den ersten Punkt am Abspielkopf. Abspielkopf weiterbewegen und Position oder Größe ändern, um automatisch einen weiteren Punkt zu erstellen. X, Y und Größe sind animierbar. Beim Entfernen des Hakens bleiben die aktuelle Größe und Position für den gesamten Clip erhalten.
4. Den Videoclip rechtsklicken und **Ton trennen** wählen oder **Strg+T** drücken. Im Dialog eine oder mehrere Tonspuren auswählen. Nur die gewählten Tonspuren werden auf eigene Spuren getrennt. Andere bleiben im Video. Im Inspektor kann eine davon gewählt oder alle verbliebenen gemischt werden. Die Wellenform zeigt eine Spur. Der Export mischt nach Stereo.
5. Abspielen, pausieren und an mehrere Stellen springen. Bild und ausgewählte Töne prüfen. Vor der Trennung wird die erste Tonspur verwendet. Für die Audiovorschau von Mehrspurmedien legt der Editor beim ersten Abspielen temporäre M4A-Dateien an. Das kann bei langen Dateien dauern. Für den Export liest er die ausgewählten Streams direkt aus den Originalen. Projekt und Demo-Medien am ursprünglichen Speicherort belassen: Projekte speichern Dateiverweise.
6. Per Rechtsklick **Animationen …** oder im Inspektor eine Ein- oder Ausgangsanimation auswählen und ihre Dauer einstellen. Beim Darüberfahren zeigt eine Mini-Vorschau den Effekt. Verfügbar sind unter anderem Ein- und Ausblenden sowie Herein- und Herausschieben.
7. Über **Format** ein Ausgabeprofil wählen oder gerade Breite und Höhe von 64 bis 8192 frei eingeben. Die Fläche darf höchstens 8192 × 4320 Pixel betragen und das Seitenverhältnis höchstens 8:1. Verfügbare Bildraten sind 24, 25, 30, 48, 50, 60, 90, 100 und 120 fps. Einpassen zeigt bei Bedarf Balken, Füllen schneidet überstehende Bildteile ab. Anamorphes DAR legt das Anzeige-Seitenverhältnis fest. Für 534 × 932 Pixel mit Anzeige im Querformat als Arbeitsfläche 16:9 und als Modus Anamorph wählen. Manche Player ignorieren dieses Anzeigeformat. Die Miniatur dient zur Orientierung und zeigt den aktuellen Videoframe ohne separate Titel.
8. **E** oder Rechtsklick öffnet die Effekte, **F2** die Tastenkürzel. Im Kontextmenü teilt **Teilen** an der Klickposition, **S** am Abspielkopf. **Strg+X/C/V** schneidet aus, kopiert und fügt am Abspielkopf ein. Rechtsklick → Hier einfügen verwendet die Klickposition. **Entf** löscht den Clip. **Strg+Umschalt+Entf** entfernt nach Bestätigung die aktive Spur.

## Updates und Releases

Unten rechts auf die Versionsnummer klicken. Der Änderungsverlauf ist offline verfügbar. Mit „Jetzt suchen“ fragst du GitHub nach der neuesten stabilen Version. Beim Start und alle sechs Stunden läuft standardmäßig eine Suche. Den Haken im Fenster entfernen, um nur noch selbst zu suchen. Diese Einstellung bleibt auf deinem PC gespeichert.

Bei einer neuen Version erscheint „Update“ neben der Versionsnummer. Ein Klick zeigt vor dem Download die Beschreibung des Releases, falls vorhanden. „Später“ schließt das Fenster. Erst „Jetzt aktualisieren“ lädt die ZIP, prüft Größe, SHA-256 und Programmversion und startet die Aktualisierung. Bei offenen Änderungen kannst du speichern oder abbrechen. Das Programm startet anschließend neu. Der Ordner tools und Projektdateien bleiben erhalten.

Bei öffentlichen Releases ist keine Anmeldung nötig. Für private Releases brauchst du Leserechte und die GitHub CLI unter „Program Files/GitHub CLI“. Melde dich dafür einmal mit „gh auth login“ bei github.com an. Ohne Zugriff bleiben der Editor und der lokale Änderungsverlauf nutzbar.

## Start unter Windows 11 x64

1. ZIP vollständig in einen beschreibbaren Ordner entpacken, etwa unter Videos. DarkBlue.exe mit den Dateien daneben zusammenlassen. Die EXE ist nicht digital signiert. Browser, Python und eine separate .NET-Installation werden nicht benötigt.
2. DarkBlue.exe öffnen. Bei Bedarf dem einmaligen Download von FFmpeg 9.1 Essentials von gyan.dev zustimmen. Das Programm prüft dabei SHA-256 und extrahiert ffmpeg.exe und ffprobe.exe nach tools. Für die Einrichtung rund 114 MiB Download und 350 MiB zusätzlichen freien Speicher einplanen. Manuell geht es mit FFmpeg ab Version 7 inklusive libx264 und ffprobe im Ordner tools neben der EXE oder in PATH. Nach manueller Einrichtung neu starten.
3. Sobald unten „Bereit“ erscheint, MP4 mit H.264 und AAC als ersten Test ins Vorschaubild ziehen. Beim Ablegen in der Medienliste wird nur importiert. Doppelklick hängt ein Medium an. Aus der Liste lässt es sich auch direkt auf eine passende Spur ziehen.

## Sofort testen

Nach „Bereit“ oben Demo anklicken. Das zehnsekündige Projekt besteht aus zwei Videoebenen, einem Titel, drei eingebetteten Tonspuren in Licht.mp4 (Puls, Bass und Signal). Die Ansicht springt zur dritten Sekunde. Mit Pos1 und Leertaste von vorn abspielen. Die Medien im Demo-Ordner zusammen mit dem Programm belassen.

- Den kleinen Clip Orbit auswählen. Das Bild steht mit 50 % Größe links. Bei 3 Sekunden eine Ecke ziehen. Zwischen dem Hereingleiten am Anfang und der Blende am Ende bleibt das Bild an der gewählten Stelle. Erst mit aktivierter Positionsanimation erzeugt das Verschieben im Vorschaubild einen Positionspunkt. Die Rauten am unteren Rand des Clips markieren Punkte. Die Auswahlliste im Inspektor springt zu einem Punkt. „Sanft beschleunigen und bremsen“ ändert den Verlauf zwischen Punkten.
- Mit „Position und Größe animieren“ einen ersten Punkt am Abspielkopf setzen. Danach an einer anderen Stelle Position oder Größe ändern. Bis zu 64 Punkte pro Clip sind möglich. Ein- und Ausblendungen steuern die Deckkraft über die Zeit.
- Die Effektliste enthält zusätzlich zu Original elf Optionen. Je Clip ein Listen-Effekt, kombinierbar mit Helligkeit, Sättigung, Kontrast, Grünfilter und Transformation. Farbwirkung und Unschärfe können in der Vorschau von der Ausgabe abweichen.
- Tonspuren aus Licht.mp4 trennen und links auf Ton 2 klicken. Die Spur stummschalten und zum Vergleich wieder einschalten. Lautstärke auf 50 % und Tempo auf 0,5 × setzen. Das verlängert hier die Spur auf 20 Sekunden. Strg+Z macht eine Änderung rückgängig.
- Über + Video und + Ton Spuren ergänzen. Medien aus der Liste direkt darauf ziehen. Links auf den Spurnamen klicken, um umzubenennen, stummzuschalten, das Bild auszublenden, das Tempo zu ändern oder eine zusätzliche Spur zu löschen. Die letzte Spur jeder Art bleibt bestehen. Das Mausrad zoomt, den vertikalen Scrollbalken für weitere Spuren verwenden.
- Das Spurtempo skaliert alle Startzeiten, Lücken und Dauern dieser Spur ab Projektbeginn. Das relative Cliptempo verändert nur die Dauer des betroffenen Clips ab seinem Start. Folgende Clips behalten ihre Position. Lücken und Überlappungen sind möglich. Beide Tempo-Einstellungen werden multipliziert. Dasselbe gilt für die Lautstärken. Für voneinander unabhängiges Bild- und Tontempo zuerst „Ton trennen“. Bei extremem Tempo kann Windows den Ton in der Vorschau aussetzen. Beim Export verarbeitet FFmpeg den Ton mit atempo.
- F2 oder „Tasten“ öffnet die Einstellungen. Aktion anklicken, gewünschte Tastenkombination drücken, dann unten speichern. Belegungen liegen unter %LOCALAPPDATA%\DarkBlueSchnitt\shortcuts.json. Doppelte Kombinationen sind gesperrt. Systemweit reservierte Kürzel können Windows vorbehalten sein.
- GPU-Test prüft x264, NVIDIA NVENC, AMD AMF und Intel Quick Sync mit je fünf Testbildern in der aktuellen Auflösung und Bildrate. Bei Erfolg den gewünschten Encoder manuell wählen. Das Ergebnis ist ein Starttest, keine Geschwindigkeitsmessung. Für einen vollständigen Test die Demo exportieren. Bei nicht verfügbarem Encoder oder fehlendem Treiber CPU wählen.

## Schneiden

- Auf das Zeitlineal klicken oder mit gedrückter Maustaste spulen. Leertaste startet und pausiert. Links und rechts gehen ein Bild weiter. Pos1 springt zum Anfang. Das Mausrad über der Timeline zoomt um den Mauszeiger.
- Zum Verschieben in die Mitte eines Clips greifen. An den Rändern trimmen. Alt beim Ziehen unterdrückt das Einrasten an anderen Clips und am Abspielkopf. S teilt den ausgewählten Clip. Strg+D dupliziert ihn. Entf löscht. Strg+Z und Strg+Y nehmen Änderungen zurück oder wiederholen sie.
- Video 2 liegt über Video 1. Für eine Überblendung den oberen Clip früher starten und bei ihm Einblenden in Sekunden setzen. Beide Tonspuren werden gemischt. Beim Trennen wird für jede ausgewählte Tonspur eine freie Spur verwendet oder eine neue angelegt. Nicht getrennte Tonspuren bleiben im Video. Im Inspektor eine davon wählen oder alle verbliebenen mischen.
- Clip auswählen, Abspielkopf in den Clip setzen und das Bild in der Vorschau verschieben. Größe und Deckkraft lassen sich direkt regeln. Position und Größe können mit mehreren Punkten animiert werden. Zahlenfelder mit Enter oder Fokuswechsel übernehmen. Titel per T-Schaltfläche hinzufügen. Zum Verlassen eines Textfelds in die Timeline klicken.
- Die Trennleisten zwischen Medien, Vorschau, Eigenschaften und Zeitleiste sind verschiebbar. Für sehr großes Material zunächst 360p wählen. Die Vorschauauflösung beeinflusst den Export nicht.

## Speichern und Export

- Strg+S speichert ein Projekt mit der Endung .dbcut2. Es enthält absolute Pfade und keine Medienkopien. Originale am selben Ort belassen. Nur eigene oder vertrauenswürdige Projekte und Medien öffnen. Nach Änderungen wird eine lokale Wiederherstellung unter %LOCALAPPDATA%\DarkBlueSchnitt\Autosave.dbcut2 angelegt. Manuelles Speichern entfernt die Wiederherstellung. Bei älteren Projekten zunächst mit einer Kopie arbeiten. Es gibt nur einen Wiederherstellungsplatz.
- Projektgröße und fps über der Vorschau auswählen. Zum Export verarbeitet FFmpeg die Originaldateien. Format MP4 mit H.264, 8 Bit, 4:2:0 und bei Ton AAC 256 kbit/s. Kein eigenes Wasserzeichen. CPU nutzt x264 mit CRF 15, 18 oder 23. NVIDIA nutzt NVENC mit Preset p5 und CQ 15, 18 oder 23. AMD verwendet AMF mit CQP und Intel QSV mit global_quality. Der gleiche Zahlenwert bedeutet nicht gleiche Qualität. NVENC erfordert einen kompatiblen Grafikchip und Treiber. Bei Fehlern CPU wählen. Effekte laufen beim Export weiterhin auf der CPU. Bei einem Abbruch bleibt eine vorhandene Zieldatei erhalten.

## Grenzen und Teststand

Die Anwendung wurde für Windows x64 kompiliert. WPF, der automatische Windows-Download, Windows-Ton und die Hardware-Encoder wurden nicht auf einem Windows-PC ausgeführt. Der Test der Engine unter Linux mit CPU-Export prüfte Bildfarben, Schnittzeiten, Wellenform, Spulen, Tonspur und Projektdatei. Kurze synthetische Testclips sind kein Leistungstest für echtes 4K-Material.

Die Wiedergabe puffert vor dem Start bis zu vier Bilder. Die Warteschlange enthält höchstens acht vorberechnete Bilder. Die Vorschau arbeitet mit einer verkleinerten Darstellung und einem Cache für rund 96 MB Rohbilder. Das ist keine Grenze für den Gesamtspeicher. Bei großen Sprüngen startet FFmpeg gegebenenfalls neu. Die Tonvorschau nutzt Windows MediaPlayer und hängt vom installierten Codec ab. Verzögerungen und Abweichungen zwischen Vorschau und Export sind möglich, insbesondere bei vielen Schnitten, Greenscreen, Farbe und variabler Bildrate. Beim Export werden mehrere Eingänge gleichzeitig geöffnet. Lange Projekte mit sehr vielen Clips können viel Speicher brauchen.

Noch kein Import von .hfp oder .dbcut aus der Browserfassung. Dynamische Ton- und Videospuren, eine feste Titelspur, keine freien Andockfenster, kein Motion Tracking, kein HDR-Farbmanagement und keine voll GPU-beschleunigte Vorschau.


## Lizenzhinweis zum übernommenen Code bis einschließlich 0.7.1

```text
MIT License

Copyright (c) 2026 DarkBluE Schnitt contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
