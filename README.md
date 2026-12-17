<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Defragger">

# Gimbo Defragger

**Defragmentiert und ordnet Festplatten, gemacht für HDDs, schonend für SSDs.**

Kästchen-Karte in Farbe · mehrere Laufwerke gleichzeitig · Boot-Optimierung und MFT · Zeitplan und Leerlauf-Automatik · alle SMART-Werte mit Verlauf · Berichte · Befehlszeile · TRIM für SSDs

[Download](../../releases) · [Schnellstart](#schnellstart) · [Funktionen](#funktionen) · [Änderungen](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · NTFS, FAT32, exFAT · Deutsch und Englisch · hell und dunkel</sub>

</div>

![Laufwerke](docs/screenshots/start.png)

> Die Analyse und das Verschieben sind auf echten Laufwerken und einer eigens angelegten Test-Platte geprüft
> (Prüfsummen aller Dateien vor und nach dem Verschieben, `chkdsk`). Trotzdem gilt: Vor dem ersten Optimieren wichtige Daten
> sichern und mit dem **Probelauf** beginnen.

## Schnellstart

1. **Setup** (empfohlen): `Gimbo-Defragger-Setup-….exe` aus [Releases](../../releases) ausführen. Es installiert unter „Programme“, legt einen Startmenü-Eintrag an und lässt sich unter „Apps“ wieder entfernen (dabei verschwinden auch Zeitplan, Autostart und Explorer-Menü; Einstellungen bleiben).
   **Portabel**: die ZIP entpacken und `Gimbo Defragger.exe` starten, ohne Installation. Beide fragen nach Administratorrechten, die braucht jedes Defragmentierprogramm. Zeitplan, Start mit Windows und Fortsetzen nach einem Neustart gibt es nur mit dem Setup (die portable EXE liegt in einem Ordner, in dem andere Programme sie austauschen könnten).
2. Links ein Laufwerk wählen und **Analysieren**: Die Karte zeigt seinen Zustand. Gelesen wird erst auf Knopfdruck (schont schlafende Platten); bis dahin zeigt die Liste den letzten bekannten Stand. Auf Wunsch analysiert Gimbo beim Start alle Laufwerke (Einstellungen).
3. **Optimieren** (Festplatte) oder **TRIM ausführen** (SSD). Mehrere auf einmal: ankreuzen und **Pflegen**. Weitere Aktionen unter **Mehr …**.
4. Unter **Zeitplan** einstellen, dass Gimbo die Pflege künftig selbst erledigt, und auf Wunsch die Windows-eigene Laufwerksoptimierung abschalten.

> Zeigt Windows eine SmartScreen-Warnung: *Weitere Informationen* → *Trotzdem ausführen*.

## Funktionen

| Bereich | Was es tut |
|---|---|
| **Kästchen-Karte** | Das ganze Laufwerk als farbige Kästchen: Dateien, fragmentiert, Ordner, große Dateien, Startdateien, MFT, MFT-Reserve, System, frei. Während des Laufs leuchten die bewegten Bereiche, Verschobenes wird grün. Beim Darüberfahren zeigt jedes Kästchen Lage, Anteile und die Dateien darin, ein Klick bietet sie an: im Explorer zeigen, zusammenfügen, Ordner nach vorn holen, nie verschieben. Die Legende ist nach Dateien, System und freiem Platz gruppiert: Zeigen auf einen Eintrag hebt diese Art in der Karte hervor, ein Klick hält sie fest. Stil wählbar (flach, weich, Füllstand, Punkte, klassisch), Farben wahlweise farbenblind-freundlich |
| **Optimieren (HDD)** | Fügt zersplitterte Dateien zusammen, holt Startdateien von Windows und Ordner nach vorn in die schnellste Zone, schiebt große, lange nicht geänderte Dateien nach hinten und schließt die Lücken, bis der freie Platz am Stück liegt |
| **Weitere Aktionen** | Nur defragmentieren · Freien Platz zusammenfassen · **Boot-Optimierung** (Windows erstellt das Start-Layout neu, die Startdateien kommen in Ladereihenfolge an den Anfang) · **MFT optimieren** (Master File Table zusammenfügen) · **Laufwerk prüfen** (Dateisystem mit `chkdsk /scan`, auf Wunsch einmal vor dem ersten Optimieren) · **Regeln für dieses Laufwerk** (eigene Einstellungen und Ausschlüsse) |
| **SSD** | TRIM über die Laufwerksoptimierung von Windows. Defragmentiert werden nur sehr zersplitterte Dateien (Grenze einstellbar), das schont die SSD |
| **Mehrere Laufwerke** | Liste kompakt, normal oder ausführlich, mit Zustand, Belegung, Gesundheitspunkt und Fortschritt je Laufwerk. Ohne Auswahl analysiert ein Klick alle Laufwerke, ankreuzen und **Ausgewählte pflegen** macht je Laufwerk das Richtige. Die Kopfzeile zeigt Laufwerke mit Gesundheitswarnung und den nächsten geplanten Lauf. Verschiedene Platten laufen gleichzeitig, Laufwerke auf derselben Platte nacheinander. Eingesteckte Laufwerke erscheinen sofort, auch während eines Laufs, und lassen sich gleich dazustarten |
| **Ergebnis** | Nach jedem Lauf eine kurze Leiste: Fragmentierung vorher → nachher, Dateien und Datenmenge, Dauer und Übersprungenes, mit Knopf zum Schließen |
| **Fortschritt** | Prozent, Laufzeit, Tempo, geschätzte Restzeit und „fertig gegen“, je Laufwerk und gesamt, auch in der Karte am Infobereich. Pause und Stopp jederzeit, „Danach“ wählbar (Programm beenden, Energie sparen, Ruhezustand, Herunterfahren). Endet ein Lauf durch Herunterfahren, Neustart, Update oder Absturz, macht Gimbo beim nächsten Start weiter |
| **Gesundheit (SMART)** | Alle Werte direkt von der Platte: bei SATA die komplette Attributtabelle (Wert, Tiefstwert, Grenze, Rohwert), bei NVMe das Health-Protokoll (Verschleiß, geschrieben, Reserve, unsichere Abschaltungen, Medienfehler …). Jeder Wert erklärt beim Darüberfahren, was er bedeutet. Bei auffälligen Werten fragt Gimbo vor dem Optimieren nach. Die Werte werden täglich gemerkt: Kommen defekte Sektoren oder Hitze dazu, warnt Gimbo einmal |
| **Einzelne Dateien** | Dateien und Ordner ins Fenster ziehen oder im Explorer per Rechtsklick zusammenfügen (Schalter in den Einstellungen) |
| **Schnelle Ordner** | Auf Festplatten kommen gewählte Ordner (z. B. Spiele) an den schnellen Anfang und gelten nie als „selten genutzt“ |
| **Verlauf und Prognose** | Diagramm der Fragmentierung je Festplatte mit allen Optimierungen und der Schätzung, wann sich das nächste Optimieren lohnt |
| **Automatik** | Zeitplan (täglich, wöchentlich, monatlich) über die Windows-Aufgabenplanung, ohne Rückfrage nach Administratorrechten, verpasste Termine werden nachgeholt; Gimbo gleicht die Aufgabe beim Start mit den Einstellungen ab und pflegt nur, wenn wirklich ein Termin fällig ist. Dazu Pflege im Leerlauf (höchstens täglich, wöchentlich oder monatlich), Pause bei PC-Nutzung und Vollbild, schonende Hintergrund-Priorität, nur wo es nötig ist |
| **Andere Defragmentierer** | Die geplante Laufwerksoptimierung von Windows lässt sich unter Zeitplan abschalten, Gimbo sagt dort, wer gerade pflegt, und warnt, wenn danach niemand mehr automatisch pflegt. Gefundene Aufgaben oder Dienste anderer Defragmentierer lassen sich unter *Einstellungen → Erweitert* abschalten, damit nicht mehrere Programme gegeneinander arbeiten |
| **Berichte** | Eigene Seite in der Seitenleiste: Gesamtbericht über alle Laufwerke, Laufwerksbericht (Karte, Kennzahlen, alle SMART-Werte, die am stärksten zersplitterten Dateien, Verlauf) und Laufbericht für einen Zeitraum. Als HTML in einem eigenen Fenster mit Suche, Zoom, Drucken und PDF (oder im Browser), auf Wunsch nach jedem Lauf automatisch gespeichert. Gespeicherte Berichte öffnen, im Ordner zeigen oder in den Papierkorb legen |
| **Infobereich** | Start mit Windows (auf Wunsch nur im Infobereich), Schließen in den Infobereich, Karte mit Fortschritt per Klick, Doppelklick öffnet das Fenster, Menü mit Pause, Stopp und „Danach“. Größe und Lage des Fensters bleiben gespeichert, „Ursprüngliche Größe“ in den Einstellungen setzt sie zurück |
| **Mehr** | Windows-Benachrichtigungen mit Ergebnis, Verlauf aller Läufe mit Spalten für Fragmentierung, Verschobenes, Dauer und Hinweis, Filter nach Art und Laufwerk (Zeitraum wählbar, auf Wunsch nach X Tagen automatisch gelöscht), Prozesspriorität, MFT-Reserve, Ausschlüsse nach Pfad oder Muster, Pause im Akkubetrieb, Einstellungen samt Verlauf in einer Datei sichern und wiederherstellen |
| **Updates** | Sucht einmal am Tag auf GitHub und installiert auf Wunsch selbst, sobald kein Lauf aktiv ist (laufende Optimierungen gehen nach dem Neustart weiter). Unter *Einstellungen → Über* stehen gleich die Neuerungen der neuen Version, dazu der ganze Changelog zum Aufklappen, auch ohne Internet |
| **Analyse** | NTFS wird direkt aus der MFT gelesen: Hunderttausende Dateien in wenigen Sekunden. FAT32 und exFAT über die Ordner. Erkennt HDD, SSD, Anschluss (NVMe, SATA, USB) und TRIM selbst. Laufwerke, auf denen Windows Fremdprogramme sperrt (z. B. Xbox-Spielelaufwerke), pflegt Gimbo über die Windows-Laufwerksoptimierung |

## Darauf ist Verlass

- **Verschoben wird nur über Windows selbst.** Gimbo nutzt ausschließlich die Defragmentier-Schnittstelle von NTFS (`FSCTL_MOVE_FILE`): Das Dateisystem kopiert die Daten und schaltet erst danach um. Auch bei Stromausfall bleibt jede Datei gültig.
- **Erst prüfen, dann bewegen.** Vor jedem Schritt liest Gimbo die echte Lage der Datei und ob das Ziel wirklich frei ist. Hat ein anderes Programm etwas geändert, wird umgeplant statt blind weitergemacht.
- **Systemdateien bleiben, wo sie sind.** Auslagerungsdatei, Ruhezustand, NTFS-Metadaten, Schattenkopien und gesperrte Dateien werden nicht angefasst. Die MFT wird nur auf ausdrücklichen Wunsch zusammengefügt.
- **Wiederherstellungspunkte bleiben.** Hat ein Laufwerk Wiederherstellungspunkte, fügt Gimbo dort nur zersplitterte Dateien zusammen und sortiert nichts um: Jedes Verschieben füllt den Speicher dafür, und Windows löscht dann alte Punkte. Vor dem Lauf zeigt Gimbo, um wie viel sie etwa wachsen, danach, um wie viel sie tatsächlich gewachsen sind.
- **Kein unnötiges Schreiben.** Die Automatik optimiert eine HDD erst ab einer einstellbaren Fragmentierung (gezählt wird nur, was sich beheben lässt: ausgeschlossene, gesperrte und komprimierte Dateien nicht) oder bei stark zersplittertem freiem Platz (der Verlauf nennt dann den Grund), Datenlaufwerke aus fast nur großen Dateien werden nicht umgeschichtet, SSDs bekommen TRIM statt Dauerdefragmentierung, Laufwerke mit kritischen SMART-Werten fasst die Automatik nie schreibend an, auffällige nur, wenn du es unter Zeitplan erlaubst.
- **Nur echte Updates.** Jedes Release ist mit dem Gimbo-Schlüssel signiert, der nur auf dem PC des Entwicklers liegt. Gimbo installiert ein Update nur, wenn Signatur und Prüfsumme zum Paket passen, sonst lädt es nichts.
- **Sparsam im Hintergrund.** Wartet Gimbo im Infobereich, tickt es nur noch selten und gibt seinen Arbeitsspeicher an Windows zurück.

## Die Farben der Karte

| Farbe | Bedeutung |
|---|---|
| <picture><img src="https://img.shields.io/badge/-%20-4C8DF0?style=flat-square" alt="4C8DF0"></picture> | Dateien in einem Stück |
| <picture><img src="https://img.shields.io/badge/-%20-F24E5E?style=flat-square" alt="F24E5E"></picture> | Fragmentiert, in mehreren Stücken verstreut |
| <picture><img src="https://img.shields.io/badge/-%20-F5B83D?style=flat-square" alt="F5B83D"></picture> | Ordnerverzeichnisse |
| <picture><img src="https://img.shields.io/badge/-%20-2DC2B4?style=flat-square" alt="2DC2B4"></picture> | Große Dateien (Filme, Archive, Abbilder) |
| <picture><img src="https://img.shields.io/badge/-%20-A78BFA?style=flat-square" alt="A78BFA"></picture> | Startdateien von Windows |
| <picture><img src="https://img.shields.io/badge/-%20-E06CF0?style=flat-square" alt="E06CF0"></picture> | MFT, das Inhaltsverzeichnis von NTFS |
| <picture><img src="https://img.shields.io/badge/-%20-4A3F6B?style=flat-square" alt="4A3F6B"></picture> | MFT-Reserve (frei, aber für die MFT freigehalten) |
| <picture><img src="https://img.shields.io/badge/-%20-7A8092?style=flat-square" alt="7A8092"></picture> | System, fest (Auslagerung, Ruhezustand, gesperrt) |
| <picture><img src="https://img.shields.io/badge/-%20-8ADB5A?style=flat-square" alt="8ADB5A"></picture> | In diesem Lauf optimiert |
| <picture><img src="https://img.shields.io/badge/-%20-3A3D45?style=flat-square" alt="3A3D45"></picture> | Frei |

Unter *Einstellungen → Allgemein → Kartenfarben* gibt es eine farbenblind-freundliche Palette (Blau und Orange statt Rot und Grün).

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/optimieren.png" alt="Mehrere Laufwerke gleichzeitig"><br><sub><b>Mehrere Laufwerke gleichzeitig · Restzeit · „Danach“</b></sub></td>
<td width="50%"><img src="docs/screenshots/ergebnis.png" alt="Nach dem Optimieren"><br><sub><b>Nach dem Optimieren · Daten vorne, freier Platz am Stück</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/smart-hdd.png" alt="SMART-Werte"><br><sub><b>Alle SMART-Werte mit Erklärung</b></sub></td>
<td width="50%"><img src="docs/screenshots/liste-ausfuehrlich.png" alt="Ausführliche Liste"><br><sub><b>Laufwerksliste ausführlich</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/zeitplan.png" alt="Zeitplan und Automatik"><br><sub><b>Zeitplan und Automatik</b></sub></td>
<td width="50%"><img src="docs/screenshots/einstellungen.png" alt="Einstellungen"><br><sub><b>Einstellungen</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/start-hell.png" alt="Helles Design"><br><sub><b>Helles Design</b></sub></td>
<td width="50%"><img src="docs/screenshots/tray-karte.png" alt="Infobereich"><br><sub><b>Infobereich · Karte per Klick</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/berichte.png" alt="Berichte"><br><sub><b>Berichte · Gesamt, Laufwerk, Läufe</b></sub></td>
<td width="50%"><img src="docs/screenshots/verlauf.png" alt="Verlauf"><br><sub><b>Verlauf aller Läufe · Filter nach Art und Laufwerk</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/verlauf-diagramm.png" alt="Fragmentierung im Verlauf"><br><sub><b>Fragmentierung im Verlauf · Prognose</b></sub></td>
<td width="50%"><img src="docs/screenshots/regeln.png" alt="Regeln je Laufwerk"><br><sub><b>Regeln je Laufwerk</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/bericht-fenster.png" alt="Berichtsfenster"><br><sub><b>Bericht im eigenen Fenster · Suche, Zoom, PDF</b></sub></td>
<td width="50%"><img src="docs/screenshots/einstellungen-erweitert.png" alt="Erweiterte Einstellungen"><br><sub><b>Erweitert · Sichern und wiederherstellen</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/ueber-changelog.png" alt="Changelog in der App"><br><sub><b>Changelog in der App · alle Versionen zum Aufklappen</b></sub></td>
<td width="50%"><img src="docs/screenshots/ssd.png" alt="SSD"><br><sub><b>SSD · TRIM statt Verschieben</b></sub></td>
</tr>
</table>

## Befehlszeile

Für Skripte und Verknüpfungen. In den Beispielen steht kurz `gimbo-defragger`: nach der Installation funktioniert das über Win+R und `Start-Process`, in der Eingabeaufforderung und in Skripten den vollen Pfad nehmen (`"C:\Program Files\Gimbo Defragger\Gimbo Defragger.exe"` bzw. die entpackte EXE):

| Befehl | Was passiert |
|---|---|
| `gimbo-defragger --optimize D: E:` | Optimiert D: und E: (`--defrag`, `--consolidate`, `--trim`, `--mft` ebenso) |
| `gimbo-defragger --maintain --all` | Pflegt alle Laufwerke wie der Zeitplan: Festplatten optimieren, SSDs TRIM |
| `gimbo-defragger --boot` | Boot-Optimierung des Windows-Laufwerks |
| `gimbo-defragger --check D:` | Prüft das Dateisystem von D: |
| `gimbo-defragger --files "D:\Spiele\Spiel"` | Fügt die Dateien eines Ordners zusammen |
| `gimbo-defragger --analyze --all` | Liest alle Laufwerke ein und gibt die Fragmentierung aus |

`--exit` beendet Gimbo nach getaner Arbeit, ohne Rückfragen (gedacht für eigene Aufgaben in der Aufgabenplanung): Wo Gimbo sonst fragen würde, etwa wegen Wiederherstellungspunkten oder auffälliger Gesundheitswerte, lässt es das Laufwerk aus und meldet das per Benachrichtigung. `/?` zeigt alle Befehle. Läuft Gimbo schon, übernimmt das offene Fenster den Auftrag.

## Warum HDDs anders behandelt werden

Eine Festplatte liest außen (am Anfang) etwa doppelt so schnell wie innen, und jeder Sprung des Lesekopfs kostet Millisekunden.
Gimbo legt deshalb, was Windows beim Start und im Alltag braucht, nach vorn, schiebt selten genutzte große Dateien ans Ende und sorgt
dafür, dass der freie Platz am Stück liegt. Neue Dateien landen dann gleich zusammenhängend. Eine SSD hat keinen Lesekopf: Für sie ist
TRIM die eigentliche Pflege, Verschieben wäre nur unnötiger Verschleiß.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Defragger"></p>

## Lizenz und Rechtliches

- [MIT-Lizenz](LICENSE) © 2026 Hiarni. Verwendete Bibliotheken und ihre Lizenzen: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md), auch im Programm unter *Einstellungen → Über*.
- Bereitgestellt ohne Gewähr. Gimbo verschiebt nur über die Schnittstelle von Windows, trotzdem gilt: Vor dem Optimieren wichtiger Laufwerke Daten sichern.
- Microsoft, Windows, Xbox und NTFS sind Marken der Microsoft-Unternehmensgruppe. Gimbo Defragger steht in keiner Verbindung zu Microsoft.
