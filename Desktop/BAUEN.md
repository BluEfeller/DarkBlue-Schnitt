# DarkBlue unter Windows 11 x64 bauen

Voraussetzungen: .NET 10 SDK und Visual Studio mit C++-Buildtools. Eine **x64 Native Tools Command Prompt for Visual Studio** öffnen, in diesen Ordner wechseln und `Build.cmd` ausführen.

Das Skript kompiliert `Native.cpp` zu `DarkNative.dll`, veröffentlicht `DarkBlue.csproj` für `win-x64` nach `out` und kopiert die DLL dorthin. Das Paket enthält die .NET-Laufzeit. Der Projektordner lässt sich direkt in Visual Studio öffnen. Für F5 zuerst die C++-DLL mit Build.cmd erzeugen.

Für die Nutzung werden FFmpeg 7 oder neuer sowie `ffprobe.exe` benötigt. `ffmpeg.exe` und `ffprobe.exe` in `out\tools` ablegen oder über `PATH` verfügbar machen.

## Windows-Release lokal paketieren

In der x64 Native Tools Command Prompt im Ordner `Desktop` ausführen.

```bat
powershell -NoProfile -File .\Release.ps1
```

Die Version stammt aus `DarkBlue.csproj`. Das Skript baut mit `Build.cmd` in einem temporären Verzeichnis und legt `DarkBluE-Schnitt-X.Y.Z-Windows-x64.zip` in `Desktop` ab. Das ZIP enthält den frischen Windows-Build, die Demo-Medien, die Programm-README und die Lizenz in einem gemeinsamen Stammordner. Vorhandene Builds und ZIP-Dateien bleiben erhalten. Es findet kein Upload statt.

## Struktur

- Editor.xaml und Editor.xaml.cs enthalten die Oberfläche und die Schnittbefehle. Inspector.cs erzeugt die Eigenschaften. Timeline.cs zeichnet die sichtbaren Bereiche und verarbeitet Zeigergesten.
- Engine.cs verwaltet Projekt, Metadaten und Audiowerte. Preview.cs liest BGRA-Bilder über FFmpeg. Native.cpp berechnet die Vorschau und die Wellenform. Playback.cs synchronisiert Vorschau, Titel und Windows-Ton. Export.cs erzeugt den FFmpeg-Filtergraph. Startup.cs startet WPF und richtet bei Bedarf die Werkzeuge ein.
- Für den Windows-Build in diesem Paket wurde die C++-DLL mit Zig 0.13 im Modus x86_64-windows-gnu übersetzt. Build.cmd verwendet lokal MSVC und dieselben C-Exporte.
- Tests im Nachbarordner verwenden die echte Medien-Engine ohne WPF. Zum Testen unter Windows die Ordner Desktop und Tests beibehalten, Desktop über Build.cmd bauen, ffprobe und FFmpeg in PATH aufnehmen und im Ordner Tests die folgenden Befehle in cmd ausführen.

```bat
set "PATH=%CD%\..\Desktop;%PATH%"
dotnet run -c Release
```

Unter Linux im Ordner Tests mit .NET 10 SDK, g++ und FFmpeg 7+ im PATH

```bash
g++ -O3 -shared -fPIC ../Desktop/Native.cpp -o libDarkNative.so
LD_LIBRARY_PATH="$PWD" dotnet run -c Release
```

Linux ist nur Testplattform für die Engine. Die WPF-Oberfläche und die Windows-Tonwiedergabe brauchen Windows.
