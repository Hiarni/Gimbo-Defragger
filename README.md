<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Defragger">

# Gimbo Defragger

**Defragmentiert und ordnet Festplatten, gemacht für HDDs, schonend für SSDs.**

Kästchen-Karte in Farbe · mehrere Laufwerke gleichzeitig · Boot-Optimierung und MFT · Zeitplan und Leerlauf-Automatik · alle SMART-Werte mit Verlauf · Berichte · Befehlszeile · TRIM für SSDs

![Version](https://img.shields.io/github/v/release/Hiarni/Gimbo-Defragger?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![Lizenz](https://img.shields.io/badge/Lizenz-MIT-f5a623)

[**Herunterladen**](../../releases/latest) · [**Alle Versionen**](../../releases) · [**Änderungen**](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · NTFS, FAT32, exFAT · Deutsch und Englisch · hell, warm und dunkel</sub>

</div>

![Laufwerke](docs/screenshots/start.png)

> Analyse und Verschieben sind auf echten Laufwerken und einer Test-Platte geprüft (Prüfsummen aller Dateien vorher und nachher, `chkdsk`).
> Trotzdem: Vor dem ersten Optimieren wichtige Daten sichern und mit dem **Probelauf** beginnen.

## Schnellstart

1. **Setup** (empfohlen) aus [Releases](../../releases) ausführen, oder die **portable ZIP** entpacken und `Gimbo Defragger.exe` starten. Beide brauchen Administratorrechte.
2. Links ein Laufwerk wählen und **Analysieren**.
3. **Optimieren** (Festplatte) oder **TRIM ausführen** (SSD); mehrere Laufwerke ankreuzen und **Pflegen**.
4. Unter **Zeitplan** die Pflege automatisch erledigen lassen.

> Zeigt Windows eine SmartScreen-Warnung: *Weitere Informationen* → *Trotzdem ausführen*.

## Funktionen

| Bereich | Was es tut |
|---|---|
| **Kästchen-Karte** | Das ganze Laufwerk in Farbe; Darüberfahren zeigt die Dateien, ein Klick bietet Aktionen an. Fünf Kästchen-Stile, Farben auch farbenblind-freundlich |
| **Laufwerksliste** | Kompakt, normal oder ausführlich mit Modell, Gesundheit und Temperatur; neu angesteckte Laufwerke erscheinen von selbst |
| **Oberfläche** | Hell, warm, dunkel oder automatisch wie Windows; Seitenleiste mit Beschriftung oder nur mit Symbolen |
| **Optimieren (HDD)** | Fügt Dateien zusammen, holt Startdateien und Ordner nach vorn, schiebt große, alte Dateien nach hinten, schließt die Lücken |
| **Weitere Aktionen** | Nur defragmentieren, freien Platz zusammenfassen, Boot-Optimierung, MFT optimieren und ihre Reserve vergrößern, Laufwerk prüfen; **Probelauf** plant nur und verschiebt nichts |
| **Eigene Regeln** | Schnelle Ordner (etwa Spiele) kommen nach vorn, ausgeschlossene Dateien und Ordner bleiben liegen; dazu eigene Schalter und Ausnahmen je Laufwerk |
| **SSD** | TRIM statt Verschieben; nur sehr zersplitterte Dateien werden zusammengefügt |
| **Mehrere Laufwerke** | Verschiedene Platten gleichzeitig, mit Fortschritt, Restzeit und „Danach“ (beenden, Energie sparen, Ruhezustand, herunterfahren) |
| **Gesundheit (SMART)** | Alle Werte von SATA und NVMe mit Erklärung und Verlauf; warnt, wenn sich etwas verschlechtert, und fragt bei auffälligen Werten vor dem Optimieren nach |
| **Automatik** | Zeitplan über die Windows-Aufgabenplanung, Pflege im Leerlauf, Fortsetzen nach Neustart oder Update, zu warme Festplatten später nachholen |
| **Rücksicht** | Die Automatik pausiert, solange jemand am PC arbeitet oder ein Spiel oder Film im Vollbild läuft; im Akkubetrieb pausieren alle Läufe |
| **Andere Defragmentierer** | Die Optimierung von Windows und andere Programme mit eigenem Plan lassen sich abschalten, damit nicht zwei gegeneinander arbeiten |
| **Berichte** | Gesamt, Laufwerk und Läufe als HTML im eigenen Fenster, mit Suche, Zoom, Drucken und PDF; auf Wunsch nach jedem Lauf gespeichert |
| **Verlauf** | Alle Läufe mit Ergebnis und Kennzahlen, nach Laufwerk und Zeitraum gefiltert; je Laufwerk die Fragmentierung als Diagramm mit Prognose |
| **Infobereich** | Fortschritt als Ring im Symbol; die Karte zeigt laufende Laufwerke und pausiert auf Klick |
| **Benachrichtigungen** | Wenn ein Lauf fertig ist, ein Laufwerk auffällt oder ein Update da ist |
| **Explorer** | Dateien, Ordner und Laufwerke per Rechtsklick defragmentieren |
| **Befehlszeile** | `--optimize D:`, `--maintain --all`, `--boot`, `--check`, `--files`, `--analyze`; `--exit` ohne Rückfragen; `/?` zeigt alle |
| **Sichern** | Einstellungen, Zeitplan, Laufwerksregeln und Verlauf in einer Datei, etwa für einen neuen PC |
| **Updates** | Täglich auf GitHub gesucht: automatisch installieren, nur Bescheid geben oder nur von Hand; Changelog in der App |

## Was geht und was nicht

- NTFS wird direkt aus der MFT gelesen, FAT32 und exFAT über die Ordner. ReFS und Netzlaufwerke werden nicht optimiert.
- Auslagerungsdatei, Ruhezustand, NTFS-Metadaten, Schattenkopien und gesperrte Dateien bleiben, wo sie sind; die MFT nur auf Wunsch.
- Auf Laufwerken mit Wiederherstellungspunkten fügt Gimbo nur Dateien zusammen, damit Windows keine Punkte löscht.
- Große Dateien aus Stücken ab 64 MB gelten wie bei Windows nicht als zersplittert; Gimbo fügt nur ihren kleinen Rest an.
- Xbox-Spielelaufwerke sperrt Windows für Fremdprogramme; die pflegt Gimbo über die Laufwerksoptimierung von Windows.
- Zeitplan, Start mit Windows und Fortsetzen gibt es nur mit dem Setup und ab Windows 11; unter Windows 10 und mit der portablen Version startet man Gimbo von Hand.

## Darauf ist Verlass

- **Verschoben wird nur über Windows selbst** (`FSCTL_MOVE_FILE`): NTFS kopiert und schaltet erst danach um, auch bei Stromausfall bleibt jede Datei gültig.
- **Erst prüfen, dann bewegen:** Vor jedem Schritt liest Gimbo die echte Lage der Datei und ob das Ziel frei ist.
- **Kein unnötiges Schreiben:** Die Automatik optimiert erst ab einstellbarer Fragmentierung oder wenn der freie Platz stark zersplittert ist, und fasst Laufwerke mit kritischen SMART-Werten nie schreibend an.
- **Keine heißen Platten:** Ist eine Festplatte 60 °C oder wärmer, schreibt die Automatik nicht und holt die Pflege später nach.
- **Geschützter Start:** Die installierte Fassung startet mit Adminrechten nur über einen kleinen Starter, der eingeschleuste .NET-Variablen entfernt.
- **Sauber deinstalliert:** Zeitplan, Autostart und Explorer-Menü verschwinden, die Optimierung von Windows ist wieder an; deine Einstellungen bleiben.
- **Nur echte Updates:** Jedes Release ist signiert; Gimbo installiert nur, wenn Signatur und Prüfsumme passen.

## Verbindungen

Gimbo spricht nur mit **GitHub**: `api.github.com` für die Update-Prüfung (einmal am Tag, abschaltbar) und die Download-Server von GitHub für das Update selbst. Keine Telemetrie, keine Konten. Das Berichtsfenster lädt nichts aus dem Internet.

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/optimieren.png" alt="Mehrere Laufwerke gleichzeitig"><br><sub><b>Mehrere Laufwerke gleichzeitig</b></sub></td>
<td width="50%"><img src="docs/screenshots/ergebnis.png" alt="Nach dem Optimieren"><br><sub><b>Nach dem Optimieren</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/smart-hdd.png" alt="SMART-Werte"><br><sub><b>SMART-Werte</b></sub></td>
<td width="50%"><img src="docs/screenshots/liste-ausfuehrlich.png" alt="Ausführliche Liste"><br><sub><b>Laufwerksliste</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/zeitplan.png" alt="Zeitplan und Automatik"><br><sub><b>Zeitplan und Automatik</b></sub></td>
<td width="50%"><img src="docs/screenshots/einstellungen.png" alt="Einstellungen"><br><sub><b>Einstellungen</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/start-hell.png" alt="Helles Design"><br><sub><b>Helles Design</b></sub></td>
<td width="50%"><img src="docs/screenshots/start-warm.png" alt="Warmes Design"><br><sub><b>Warmes Design</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/tray-karte.png" alt="Infobereich"><br><sub><b>Infobereich</b></sub></td>
<td width="50%"><img src="docs/screenshots/berichte.png" alt="Berichte"><br><sub><b>Berichte</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/verlauf.png" alt="Verlauf"><br><sub><b>Verlauf aller Läufe</b></sub></td>
<td width="50%"><img src="docs/screenshots/verlauf-diagramm.png" alt="Fragmentierung im Verlauf"><br><sub><b>Fragmentierung und Prognose</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/regeln.png" alt="Regeln je Laufwerk"><br><sub><b>Regeln je Laufwerk</b></sub></td>
<td width="50%"><img src="docs/screenshots/bericht-fenster.png" alt="Berichtsfenster"><br><sub><b>Berichtsfenster</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/einstellungen-erweitert.png" alt="Erweiterte Einstellungen"><br><sub><b>Sichern und wiederherstellen</b></sub></td>
<td width="50%"><img src="docs/screenshots/ueber-changelog.png" alt="Changelog in der App"><br><sub><b>Changelog in der App</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/einstellungen-optimieren.png" alt="Einstellungen zum Optimieren"><br><sub><b>Optimieren und schnelle Ordner</b></sub></td>
<td width="50%"><img src="docs/screenshots/smart-ssd.png" alt="SMART-Werte einer SSD"><br><sub><b>SMART-Werte einer SSD</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/ssd.png" alt="SSD"><br><sub><b>SSD mit TRIM</b></sub></td>
<td width="50%"><img src="docs/screenshots/hinweis.png" alt="Benachrichtigung"><br><sub><b>Benachrichtigung</b></sub></td>
</tr>
</table>

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Defragger"></p>

## Bauen

.NET 10 SDK unter Windows:

```powershell
dotnet test app/GimboDefragger.sln -c Release
dotnet publish app/src/GimboDefragger.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

Das ergibt die portable Fassung (eine EXE). Vorher `app/starter/build.ps1` ausführen (Visual Studio Build Tools mit C++): Den Starter braucht die installierte Fassung für alle Starts, das Setup lässt sich ohne ihn nicht bauen.

Fürs Setup (DLLs neben der EXE):

```powershell
dotnet publish app/src/GimboDefragger.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:DebugType=none -o publish-setup
Rename-Item 'publish-setup\GimboDefragger.exe' 'Gimbo Defragger.exe'
Copy-Item 'LICENSE' 'publish-setup\LICENSE.txt'
Copy-Item 'THIRD-PARTY-NOTICES.md' 'publish-setup\THIRD-PARTY-NOTICES.txt'
```

Danach `installer/GimboDefragger.iss` mit Inno Setup 6 bauen.

## Lizenz

- [MIT-Lizenz](LICENSE) © 2026 Hiarni, bereitgestellt ohne Gewähr.
- Mitgelieferte Bibliotheken stehen unter ihren eigenen Lizenzen: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- Nur auf Laufwerken und PCs verwenden, für die du die Erlaubnis hast.
- Microsoft, Windows, Xbox und NTFS sind Marken der Microsoft-Unternehmensgruppe; Gimbo Defragger steht in keiner Verbindung zu Microsoft.
