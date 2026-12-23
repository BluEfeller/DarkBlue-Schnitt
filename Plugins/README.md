# Effekt-Plugins für DarkBluE Schnitt

Version 1 kombiniert einen eingebauten Filter mit drei Farbwerten. Der Editor wertet JSON aus. Das Format enthält keine Skripte, DLLs, externen Dateien oder FFmpeg-Befehle.

## In einer Minute zum ersten Plugin

1. [Abendlicht.json](Abendlicht.json) lokal speichern. Ein Video oder Bild in der Timeline auswählen.
2. Unter **Effekt-Plugins · JSON** auf **Plugin laden** klicken und die Datei auswählen. Der Clip wird wärmer und etwas kontrastreicher.
3. Unter **Farbe** die Werte nach Geschmack ändern. **Speichern als …** legt eine neue Vorlage an. Der Dateiname ohne Endung wird ihr Anzeigename.
4. Zum Weitergeben reicht die JSON-Datei. Ein gespeichertes Projekt behält die vier Effektwerte auch ohne installierte Vorlage. Strg+Z macht das Anwenden rückgängig.

## Dateiformat v1

UTF-8, maximal 16 KiB, ein Objekt mit genau den folgenden sechs Pflichtfeldern. Feldnamen und Filter unterscheiden Groß- und Kleinschreibung. Dezimalzahlen verwenden einen Punkt.

| Feld | Werte |
|---|---|
| apiVersion | Ganzzahl 1 |
| name | 1 bis 64 Zeichen ohne Steuerzeichen, kein reiner Leerraum |
| filter | Exakter Name aus der Effektliste |
| brightness | −1 bis 1, neutral 0 |
| contrast | 0 bis 3, neutral 1 |
| saturation | 0 bis 3, neutral 1 |

Gültige Filter sind Original, Schwarzweiß, Sepia, Kühl, Warm, Negativ, Weichzeichnen, Schärfen, Spiegeln ↔, Spiegeln ↕, 180° drehen und Vignette.

Eine Vorlage ersetzt den aktuellen Filter und die drei Farbwerte. Position, Animation, Ton und Schnitt bleiben erhalten. Unbekannte oder doppelte Felder, falsche Typen und Werte außerhalb der Grenzen führen zur Ablehnung der gesamten Vorlage.

Wer ein Beispiel beitragen möchte, legt es in diesem Ordner ab und beschreibt im Pull Request kurz das erwartete Ergebnis und die Herkunft der Vorlage.
