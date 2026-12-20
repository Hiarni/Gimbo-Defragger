<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Änderungen

**Alle Neuerungen im Gimbo Defragger, die neueste Version zuerst.**

[Download](../../releases) · [README](README.md)

</div>

## 3.0.4

- **Berichtsfenster abgeschottet:** Seine Browserdaten liegen jetzt in einem Ordner nur für Administratoren, und es lädt nur noch den Bericht selbst, nichts aus dem Internet
- **Bericht und Danach-Aktion passen zusammen:** Soll der PC nach dem Lauf schlafen oder ausgehen, bleiben die Berichte zu; kommt es nicht dazu, etwa weil jemand am PC arbeitet, gehen sie doch auf. Ein Update mitten im Lauf vergisst die gewählte Danach-Aktion nicht mehr

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-14.svg" alt="14 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Beim Beiseitelegen einer kaputten Einstellungsdatei und beim Wiederherstellen einer Sicherung konnte Gimbo über eine Datei-Verknüpfung in fremde Dateien schreiben |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Programme ohne Adminrechte konnten die Browserdaten des Berichtsfensters verändern, das mit Adminrechten läuft; sie liegen jetzt in einem Ordner nur für Administratoren unter ProgramData |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Beim Verwerfen einer bereitgelegten Wiederherstellung ließ sich das Löschen mit Adminrechten in fremde Ordner umlenken |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Das Berichtsfenster lädt keine eingebetteten Seiten und nichts aus dem Internet mehr, nur den Bericht selbst |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Berichte gingen beim Beenden, bei einem Update oder vor dem Herunterfahren auf |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Nach Datei-Aufträgen und vor „Programm schließen“ gingen Berichte auf; bei mehreren Laufwerken zeigt Gimbo jetzt die Seite Berichte statt vieler Fenster, und fällt der Ruhezustand aus, weil jemand am PC arbeitet, gehen die Berichte doch auf |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Leiste „Danach:“ und Tray zeigten bei TRIM, Prüfen, Leerlauf und Fortsetzen eine falsche Aktion |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Update mitten im Lauf vergaß, was danach geschehen soll (Ruhezustand, Herunterfahren …) |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Update nahm auch ein Paket an, dessen Name die Version nur enthielt, etwa eine Beta unter dem fertigen Tag |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Neuerungen eines Updates, das nur Fehler behebt, zeigten „Keine Versionshinweise“ |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Deinstallieren ließ Reste abgebrochener Updates im Programmordner liegen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Beim Lückenschließen blieb eine Datei für den ganzen Durchgang liegen, wenn Windows gerade frei gewordene Cluster noch nicht hergab; Gimbo wartet jetzt so lange wie beim Zusammenfügen der MFT und versucht es später erneut |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Bei einer unvollständig gelesenen Belegungstabelle hätten belegte Bereiche als frei gegolten; Gimbo liest das Laufwerk dann über die Ordner ein |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | War ein Verlauf beschädigt und die Sicherung half aus, konnte das nächste Speichern die neuere, beschädigte Fassung ohne Spur verdrängen; sie wird jetzt beiseitegelegt |

</details>

## 3.0.3

- **Bericht nach dem Lauf:** Sind „Nach jedem Lauf speichern“ und „Nach dem Erstellen öffnen“ an, öffnet Gimbo nach einem selbst gestarteten Lauf gleich den Bericht jedes fertigen Laufwerks; nach Zeitplan, Leerlauf, Fortsetzen und `--exit` bleibt er zu, damit nachts nichts aufspringt
- **Updates selbst installieren** nennt jetzt die Gimbo-Signatur, die vor jedem Update geprüft wird

## 3.0.2

- **Neuerungen beim Update:** Findet Gimbo eine neue Version, zeigt *Einstellungen → Über* gleich ihre wichtigsten Neuerungen und wie viele Fehler sie behebt
- **Changelog in der App:** *Einstellungen → Über → Changelog* listet alle Versionen zum Aufklappen, mit allen Neuerungen und Fehlerbehebungen, auch ohne Internet
- **Icon ohne G:** App-Icon, Berichte und README zeigen das Gimbo-Symbol jetzt ohne das kleine G, ruhiger und auf einen Blick zu erkennen

## 3.0.1

- **Signierte Updates:** Jedes Release ist mit dem Gimbo-Schlüssel signiert, der nur auf dem PC des Entwicklers liegt. Gimbo installiert ein Update nur, wenn die Signatur zu Paket und Prüfsumme passt; ein übernommenes GitHub-Konto allein kann so kein falsches Update verteilen. Das Update auf 3.0.1 selbst läuft noch ohne diese Prüfung

## 3.0.0

- **Gründlich überprüft:** Der ganze Code wurde in vielen Runden Zeile für Zeile geprüft, über 100 Fehler sind behoben, die Tests sind von 215 auf 250 gewachsen
- **Sicherer mit Administratorrechten:** Aufträge laufen über eine Verbindung, die nur Programme mit Adminrechten erreichen; Gimbo schreibt und löscht in seinen Ordnern nie über Verknüpfungen, und Zeitplan, Autostart und Fortsetzen starten nur noch eine Gimbo-Datei unter „Programme“
- **Portable Version ohne Zeitplan:** Zeitplan, Start mit Windows und Fortsetzen nach einem Neustart gibt es nur noch mit dem Setup, weil andere Programme die portable EXE austauschen könnten. Wer die portable Version so genutzt hat, sieht nach dem Update einen Hinweis und installiert am besten das Setup
- **Große, alte Dateien bleiben hinten:** Lücken schließen, Defragmentieren und Boot-Optimierung holen sie nicht mehr nach vorn, damit das nächste Optimieren sie nicht wieder zurückschieben muss
- **Ein Maß für die Fragmentierung:** Automatik, Empfehlung, Verlauf, Prognose und Berichte messen nur noch, was sich beheben lässt; ausgeschlossene, gesperrte und komprimierte Dateien lösen keine Pflege mehr aus
- **Befehlszeile mit `--exit` für eigene Aufgaben:** keine Rückfragen mehr, im Zweifel bleibt das Laufwerk unangetastet und Gimbo meldet es per Benachrichtigung

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-30.svg" alt="30 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ und Beenden hielten wartende Pflege und spätere Aufträge nicht zuverlässig an |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Nach einem Neustart oder Update gingen Zeitplan-Starts und Aufträge verloren, die in der Zwischenzeit kamen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein abgebrochenes Herunterfahren ließ Gimbo ohne Symbol und Fenster zurück |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Die Nachtpflege arbeitete mit einer Analyse von vor Tagen, wenn das Fenster offen geblieben war |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Scheiterte die Analyse eines Laufwerks, wurde es still übergangen oder nach altem Stand gepflegt |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Laufwerk, das nicht eingelesen werden konnte, wurde nicht gemeldet, wenn andere Laufwerke liefen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle Laufwerke“ wurde zur festen Liste, sobald ein USB-Stick nicht angehakt war |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fehlte die Windows-Aufgabe des Zeitplans, merkte Gimbo es nicht |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fortsetzen nach einem Neustart konnte auf einem anderen Laufwerk mit demselben Buchstaben weitermachen oder ewig stehen bleiben |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Lücken schließen holte große, alte Dateien vom Ende nach vorn, das nächste Optimieren schob sie wieder zurück |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Ausnahmen und schnelle Ordner ohne Laufwerksbuchstaben oder mit „\“ am Ende griffen nicht |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Muster wie *.bak trafen auch Ordner und schlossen damit deren ganzen Inhalt aus |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Optimieren zerlegte manche Dateien zweimal, Nacharbeit zählte sie doppelt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine gelöschte oder geänderte Datei galt für den Rest des Laufs als gesperrt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf einem schreibgeschützten Datenträger wartete der Lauf bei jeder Datei erneut |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Boot-Optimierung brachte die Ladereihenfolge durcheinander, wenn eine Datei schon vorn lag |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine stark zerstreute MFT ließ sich nicht vollständig einlesen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Die Windows-Analyse gesperrter Laufwerke wurde nur auf Deutsch und Englisch verstanden |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein Programm ohne Adminrechte konnte über Verknüpfungen in Gimbos Ordnern Dateien anderswo überschreiben oder löschen lassen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein Programm ohne Adminrechte konnte sich als laufendes Gimbo ausgeben und Aufträge annehmen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ohne Rückfrage (Befehlszeile mit --exit) startete Lücken schließen trotz Wiederherstellungspunkten |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Wiederherstellen spielte kaputte oder fremde Verlaufsdateien ein, das Programm stürzte danach ab |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Sichern speicherte still einen alten Stand, wenn die aktuellen Einstellungen nicht gespeichert werden konnten |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Deinstallieren ließ angehaltene Läufe und Reste eines Updates zurück |
| <picture><img src="https://img.shields.io/badge/Gesundheit-14B8A6?style=flat-square" alt="Gesundheit"></picture> | Temperatur und Verschleiß wurden auf der Laufwerksseite nach anderen Grenzen gefärbt als im SMART-Fenster |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Der Berichtsordner wuchs ohne Ende; jetzt räumt Gimbo alte, automatisch gespeicherte Laufwerksberichte auf |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Fremde HTML-Dateien im Berichtsordner erschienen in der Berichtsliste |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Bestens in Ordnung“ erschien auch über der Grenze der Automatik |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Eine gestoppte Analyse beim Pflegen meldete „Alles in Ordnung“ |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Schalter und Felder der Einstellungen hatten keinen Namen für die Sprachausgabe |

</details>

## 2.3.4

- **Update und Zeitplan ohne Dateien im Temp-Ordner:** Das Update über winget und das Eintragen von Zeitplan, Autostart und Fortsetzen laufen nicht mehr über Dateien, die andere Programme ohne Adminrechte ändern könnten
- **Aufträge nur von Gimbo selbst:** Weitergereichte Aufträge (Befehlszeile, Explorer) nimmt Gimbo nur noch an, wenn ein Programm mit Adminrechten sie angelegt hat

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-13.svg" alt="13 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Zeitplan-Start oder Auftrag, der während eines Neustarts kam, ging in den letzten Sekunden davor noch verloren |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Kam während eines Update-Neustarts der Zeitplan, beendete sich Gimbo nach der Pflege und verschwand aus dem Infobereich |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein beim Start fortgesetzter Lauf kam der geplanten Pflege in die Quere; nachts wartete dann eine Rückfrage auf Antwort |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Dauerte die Analyse beim Start über 5 Minuten, fiel die große Platte aus der geplanten Pflege |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ließ sich beim Wiederherstellen eine Datei nicht überschreiben, blieb ein halber Stand ohne Hinweis zurück |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf Laufwerken mit gesperrter Belegungsabfrage (z. B. Xbox-Spiele) scheiterte das Zusammenfügen der MFT immer wieder mit „bitte neu analysieren“ |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Nach geänderten Ausschlüssen stand das Fenster beim Start eines Laufs auf großen Laufwerken einige Sekunden still |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Partitionen derselben Festplatte wurden gleichzeitig analysiert und brauchten zusammen länger |
| <picture><img src="https://img.shields.io/badge/Gesundheit-14B8A6?style=flat-square" alt="Gesundheit"></picture> | Eine NVMe-SSD mit Reserve genau auf der Grenze (oft 0 % / 0 %) galt als kritisch und wurde nicht mehr gepflegt |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Schalter „Pause bei PC-Nutzung“ im Infobereich und auf der Seite Zeitplan zeigten Verschiedenes |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Nach geänderten Laufwerksregeln blieb die Empfehlung bis zum Seitenwechsel veraltet |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Legende der Karte ging nur mit der Maus, Symbolknöpfe hatten keinen Namen für die Sprachausgabe |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Karte zeichnete während eines Laufs ständig das ganze Bild neu, auch bei minimiertem Fenster |

</details>

## 2.3.3

- **Wiederherstellen sicherer:** Eine Sicherung wird so geprüft, wie Gimbo sie beim Start liest; ein beschädigter Verlauf darin verhindert das Wiederherstellen nicht mehr, und eine liegen gebliebene Wiederherstellung überschreibt nie später neuere Einstellungen oder Verlauf
- **Berichtsfenster ohne Skripte:** Fremde HTML-Dateien im Berichtsordner können im Programm nichts ausführen und keine Websites öffnen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-10.svg" alt="10 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Nach dem Wiederherstellen setzte Gimbo Läufe fort, die beim Sichern gerade liefen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Kam während eines Neustarts (Sprache, Wiederherstellen, Update) ein Zeitplan-Start oder ein Auftrag aus dem Explorer, ging er verloren |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Nächster Lauf“ blieb auf Windows in anderen Sprachen als Deutsch und Englisch leer |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Hielt ein Virenscanner eine Verlaufsdatei kurz fest, ging der neueste Eintrag im Verlauf verloren |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Dateien, die zwischen Analyse und Lauf gelöscht wurden (z. B. Papierkorb geleert), zählten als gesperrt, und ihr Platz blieb belegt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf Laufwerken mit Millionen Dateien hing die Oberfläche kurz, wenn „Lücken schließen“ begann |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Bei voller Platte entstanden bis zu 99 leere Berichtsdateien statt einer Fehlermeldung |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Ein Bericht, dessen Fenster schon beim Laden geschlossen wurde, öffnete sich trotzdem im Browser |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Scheiterte das Berichtsfenster einmal, öffneten sich alle weiteren Berichte bis zum Neustart nur im Browser |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Unterstriche in Datei- und Ordnernamen fehlten im Klickmenü der Laufwerkskarte |

</details>

## 2.3.2

- **Helles Design mit mehr Kontrast:** Schrift deutlich dunkler, Karten deckend weiß mit klarem Rand, sichtbare Trennlinien, gewähltes Laufwerk und Kennzahlen grau hinterlegt
- Freier Platz auf der Laufwerkskarte hebt sich im hellen Design besser vom Kartengrund ab
- Schärfere kleine Schrift in allen Fenstern

## 2.3.1

- Das Update auf 2.3.0 schlug fehl („nicht die erwartete Version“), weil sich das Programm noch als 2.2.3 meldete; 2.3.1 enthält alle Neuerungen von 2.3.0

## 2.3.0

- **Einstellungen sichern und wiederherstellen** unter *Einstellungen → Erweitert → Daten*: Einstellungen, Zeitplan, Laufwerksregeln und Verlauf in einer Datei, etwa für einen neuen PC; beim Wiederherstellen startet Gimbo neu und übernimmt alles
- **Berichte im eigenen Fenster** in Gimbo: Suche mit Trefferzähler, Zoom, Drucken und PDF; auf der Berichte-Seite abschaltbar, dann öffnen sie wie bisher im Browser
- Berichte liegen jetzt bei den übrigen Daten unter `%APPDATA%\GimboDefragger\reports`; vorhandene Berichte aus „Dokumente“ ziehen beim ersten Öffnen der Berichte-Seite von selbst um

## 2.2.3

- Nach einem Update zeigen Startmenü und angeheftete Taskleisten-Symbole das neue Icon sofort, statt das alte von Windows zwischengespeicherte

## 2.2.2

- Neues App-Icon in Gold mit großer Cluster-Karte: neben den anderen Gimbo-Apps jetzt auf einen Blick zu unterscheiden (jede App hat ihre eigene Farbe und ihr eigenes Motiv)
- In Taskleiste und Infobereich eine eigene, pixelgenau gezeichnete kleine Fassung ohne „G“, damit das Symbol auch bei 16 Pixeln klar erkennbar bleibt
- README-Banner in den neuen Farben

## 2.2.1

- Setup repariert: „Gimbo Defragger starten“ am Ende der Installation schlug fehl, weil das Programm ohne Administratorrechte gestartet wurde; jetzt startet es gleich

## 2.2.0

- Neu als Hauptdownload: ein **Setup**, das Gimbo Defragger unter „Programme“ installiert, mit Startmenü-Eintrag, wahlweise Desktop-Symbol und Eintrag unter „Apps“ zum Entfernen
- Die **portable Fassung** bleibt: dieselbe ZIP wie bisher, entpacken und starten, ohne Installation
- **winget** installiert künftig das Setup (`winget install Hiarni.GimboDefragger`); `gimbo-defragger` funktioniert nach der Installation weiter über Win+R
- Beim **Deinstallieren** räumt Gimbo auf: ein laufendes Gimbo hält seine Läufe sicher an, Zeitplan, Autostart und Explorer-Menü verschwinden, und die Laufwerksoptimierung von Windows wird wieder eingeschaltet; Einstellungen und Verlauf bleiben für später
- Ein Update aus dem Programm heraus trägt die neue Version auch unter „Apps“ ein, damit Windows und winget den richtigen Stand sehen

## 2.1.5

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-24.svg" alt="24 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine „Danach“-Wahl (z. B. Herunterfahren) blieb nach einem abgebrochenen Start unsichtbar stehen und griff später bei der nächtlichen Pflege |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wurde Gimbo beendet oder Windows heruntergefahren, während die Automatik noch analysierte, galt die Pflege trotzdem als erledigt und ruhte die ganze Frist |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein vergessener Haken bei „Probelauf“ ließ auch Zeitplan und Leerlauf nur planen statt pflegen; der Probelauf gilt jetzt nur für Läufe von Hand |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine gerade abgezogene USB-Platte fiel beim Ändern der Laufwerksauswahl der Automatik still heraus |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Herunterfahren nach einem Lauf wartete nicht, wenn gerade eine weitere Pflege vorbereitet wurde |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine nebenbei abgebrochene Analyse verhinderte die gewählte „Danach“-Aktion des laufenden Durchgangs |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Jetzt automatisch pflegen“ tat während eines Laufs still nichts; jetzt kommt ein Hinweis |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Auf Windows in anderen Sprachen (z. B. Französisch) galten abgeschaltete Aufgaben anderer Defragmentierer und von Windows als eingeschaltet |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Bei noch nicht analysierten Laufwerken fehlte die Rückfrage zu Wiederherstellungspunkten vor „Lücken schließen“ |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Hatte Windows seit der Analyse in die gewählte Lücke geschrieben, blieb die Datei zersplittert, statt eine andere Lücke zu nehmen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Dateien galten als gesperrt, wenn NTFS gerade erst frei gewordenen Platz noch zurückhielt, und blieben für den ganzen Lauf liegen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | TRIM und Windows-Optimierung lesen die Fehlerausgabe gleichzeitig mit, damit defrag.exe nicht hängen bleiben kann |
| <picture><img src="https://img.shields.io/badge/Gesundheit-14B8A6?style=flat-square" alt="Gesundheit"></picture> | Seagate-Platten über 55–60 °C galten als „kritisch“, weil ihr Temperaturwert unter die Herstellergrenze fiel; jetzt zählt das als Hitze und die Pflege wird nur verschoben |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Start während des Beendens (Startmenü, Zeitplan) ging verloren, das Fenster blitzte kurz auf; jetzt startet Gimbo danach neu |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Das automatische Update holte das Fenster nach Neustart in den Vordergrund, obwohl es im Infobereich versteckt war |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein maximiertes Fenster kam nicht maximiert wieder, wenn Gimbo minimiert beendet wurde |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Danach „Ruhezustand“: ein Fehlschlag konnte als Erfolg gelten, der Hinweis zum abgeschalteten Ruhezustand fehlte dann |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Doppelklick auf den Papierkorb in der Berichtsliste öffnete und löschte zusätzlich den nächsten Bericht |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Alle auswählen“ wählte bei teilweiser Auswahl alles ab statt alles an |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Fenster „Alle SMART-Werte“ und „Lizenzen“ schließen jetzt mit Esc |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Nach dem Einstecken eines anderen Laufwerks zeigten Name und freier Platz in der Laufwerksliste teils den alten Stand |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Der Laufbericht zählte gestoppte TRIM-Läufe als erledigte TRIM-Läufe |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Die Prognose nannte sinkende Fragmentierung „bleibt praktisch gleich“ statt „wird eher weniger“ |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Der Hinweis zur Windows-Optimierung schickte „unten“ zum Leerlauf, der aber oben steht |

</details>

## 2.1.4

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-10.svg" alt="10 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fiel die Pflege im Leerlauf aus (Laufwerk zu warm, keines angeschlossen, nicht lesbar), zählte sie trotzdem: bei „wöchentlich“ oder „monatlich“ ruhte die Pflege dann die ganze Frist. Jetzt folgt nach zwei Stunden ein neuer Versuch |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Der Hinweis zur Windows-Laufwerksoptimierung versprach TRIM für SSDs, auch wenn „SSDs per TRIM pflegen“ aus war |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Höchstens“ im Leerlauf erklärt jetzt, dass auch von Hand gestartete Automatik-Läufe mitzählen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Gruppenkästen zeigten eine doppelte Linie, wenn die erste Zeile ausgeblendet war, und einen leeren Rahmen, wenn alle Zeilen ausgeblendet waren |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Ausgegraute Optionen zeigten ihre ausführliche Erklärung (ⓘ) nicht, gerade dort, wo sie sagt, warum die Option aus ist |
| <picture><img src="https://img.shields.io/badge/Laufwerkskarte-10B981?style=flat-square" alt="Laufwerkskarte"></picture> | „Frei“ oder „MFT-Reserve“ in der Legende hervorzuheben färbte die ganze Karte grau, statt den Platz zu zeigen |
| <picture><img src="https://img.shields.io/badge/Laufwerkskarte-10B981?style=flat-square" alt="Laufwerkskarte"></picture> | Mit festgehaltener Legende blieben die abgedunkelten Kästchen während eines Laufs auf dem alten Stand |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Im Verlauf riet ein Filter ohne Treffer dazu, erst einmal zu optimieren; jetzt kommt der Tipp, Filter oder Zeitraum zu ändern |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Die Meldung beim Ändern während eines Laufs nannte „Große Dateien ab“ statt „Groß ab“ |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Verweise auf die Einstellungen (Dialog „Regeln“, Zeitplan) nennen jetzt den Reiter, in dem die Option steht |

</details>

## 2.1.3

- Der Dialog „Regeln für dieses Laufwerk“ im selben ruhigen Stil wie die Einstellungen: ein Kasten mit Trennlinien und grauen Symbolen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Einstellungen öffneten nach einem Neustart beim zuletzt benutzten Reiter statt bei „Allgemein“ |

</details>

## 2.1.1

- Neuer Knopf „Ursprüngliche Größe“ unter *Einstellungen → Allgemein → Start und Fenster*: setzt das Fenster wieder auf 1320 × 860 und mittig auf den Bildschirm, auf dem es gerade liegt, auch aus dem maximierten Zustand

## 2.1.0

- Einstellungen aufgeräumt: fünf Reiter (Allgemein, Optimieren, Sicherheit, Erweitert, Über), Gimbo merkt sich den zuletzt geöffneten
- Optionen stehen in ruhigen Gruppenkästen mit je einem kurzen Satz; die ausführliche Erklärung erscheint, wenn die Maus über der Zeile steht (kleines ⓘ)
- Abhängige Optionen sind eingerückt und ausgegraut, solange ihr Schalter aus ist; „Schnelle Ordner“ und „Nie verschieben“ sind zugeklappt und zeigen die Anzahl
- Zeitplan und Automatik im selben Stil
- Alle Seiten wachsen nur bis zu einer Höchstbreite mit und stehen auf großen und Breitbild-Monitoren mittig, wie im Gimbo Backup

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Auf breiten Monitoren zogen sich Laufwerke, Verlauf, Berichte und Einstellungen über die ganze Fensterbreite, Schalter standen weit weg von ihrem Text |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | In der Auswahl der MFT-Reserve war „etwa 200 MB (Standard)“ abgeschnitten |

</details>

## 2.0.2

- Pflege im Leerlauf wahlweise höchstens einmal am Tag, pro Woche oder im Monat, gezählt ab dem letzten automatischen Lauf
- Der Verlauf zeigt, ob ein automatischer Lauf vom Zeitplan oder vom Leerlauf kam, ebenso „Letzter automatischer Lauf“ unter Zeitplan
- Optimiert die Automatik eine HDD unter der eingestellten Fragmentierung, weil der freie Platz stark zersplittert ist, nennen Verlauf und Ergebnis diesen Grund

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Pflege im Leerlauf lief jeden Tag gleich nach Mitternacht, auch wenn der Zeitplan nur monatlich pflegen sollte; die Beschreibung sagte nicht, dass sie zusätzlich zum Zeitplan läuft |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Beschreibung von „HDDs optimieren ab“ verschwieg, dass auch eine HDD mit stark zersplittertem freiem Platz optimiert wird |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Im Verlauf ließ sich nicht erkennen, ob ein automatischer Lauf vom Zeitplan oder vom Leerlauf kam |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Eine HDD mit 0 % Fragmentierung wurde automatisch optimiert, ohne dass Verlauf oder Ergebnis den Grund nannten |

</details>

## 2.0.1

- Der Schalter für die Windows-Laufwerksoptimierung steht nur noch unter Zeitplan, zeigt „läuft“ oder „abgeschaltet“ und erklärt passend zu Gimbos Automatik, wer gerade pflegt
- Neue Warnung, wenn nach dem Abschalten von Windows kein Laufwerk mehr automatisch gepflegt wird oder SSDs kein regelmäßiges TRIM mehr bekommen
- Alle Beschreibungen unter Einstellungen und Zeitplan neu geschrieben: zuerst, was die Option tut, in klaren Worten statt Fachbegriffen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-6.svg" alt="6 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Der Hinweis zur Windows-Laufwerksoptimierung versprach, dass Gimbo übernimmt, auch wenn Gimbos eigener Zeitplan und Leerlauf aus waren; dann pflegte niemand mehr |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Der Schalter für die Windows-Laufwerksoptimierung stand doppelt da, unter Zeitplan und unter Einstellungen, jeweils mit anderem Text |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Bei anderen Defragmentierern war unklar, ob der Schalter an „darf laufen“ oder „abschalten“ bedeutet |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die Erklärung zur MFT-Reserve erschien erst, nachdem man den Wert geändert hatte |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Einige Optionen hatten gar keine Beschreibung, etwa „Große Dateien ab“ und „Selten genutzt nach“ |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | „Beim Start alle Laufwerke analysieren“ beschrieb nur, was passiert, wenn die Option aus ist |

</details>

## 2.0.0

- Neue, klarere Kartenfarben: „Optimiert“ hebt sich deutlich von „Große Dateien“ ab, dazu unter Einstellungen wahlweise eine farbenblind-freundliche Palette
- Legende nach Dateien, System und freiem Platz gruppiert: Zeigen auf einen Eintrag hebt diese Art in der Karte hervor, ein Klick hält die Hervorhebung fest
- Kopfzeile mit Überblick: Laufwerke mit Gesundheitswarnung auf einen Klick und der nächste geplante Lauf, der direkt zum Zeitplan führt
- Ergebnis als übersichtliche Leiste mit Fragmentierung vorher → nachher, Dateien, Dauer und Übersprungenen, mit Knopf zum Schließen
- Laufwerksliste aufgeräumt: Gesundheitspunkt am Laufwerkssymbol, Belegung als Text, „Alle analysieren“ ohne Auswahl und „Ausgewählte (n) pflegen“ nur bei Auswahl
- Rechte Spalte aufgeräumt: Gesundheit direkt unter der Empfehlung, Wiederherstellungspunkte als kurze Zeile mit Details beim Zeigen, besser lesbare Kacheln und „Weitere Aktionen“
- Verlauf mit Spalten für Fragmentierung vorher → nachher, Verschoben, Dauer und Hinweis sowie Filtern nach Art (Alle, Automatisch, Probleme) und Laufwerk

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-9.svg" alt="9 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Optimiert“ und „Große Dateien“ hatten in der Karte fast dieselbe Farbe und waren kaum zu unterscheiden |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Legende war eine lange, ungeordnete Liste ohne Bezug zur Karte |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Kacheln mit Zahlen hatten im hellen Modus wenig Kontrast, eine hohe Fragmentierung fiel dort nicht auf |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Das Ergebnis eines Laufs stand als langer Satz da und ließ sich bis zum nächsten Lauf nicht wegklicken |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Der Hinweis unter der Laufwerksliste stand immer da, auch wenn nichts ausgewählt war |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Ohne Auswahl gab es keinen schnellen Weg, alle Laufwerke auf einmal neu zu analysieren |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Die Gesundheit eines Laufwerks war erst nach dem Scrollen in der rechten Spalte zu sehen |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Der Hinweis zu Wiederherstellungspunkten nahm als langer Kasten viel Platz ein, jetzt eine kurze Zeile mit Details beim Zeigen |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Im Verlauf standen alle Angaben eines Laufs in einem langen Text und Probleme waren schwer zu finden |

</details>

## 1.2.0

- Zeitplan geschützt: Gimbo pflegt nach Zeitplan nur noch, wenn laut Einstellungen wirklich ein Termin fällig ist, und trägt eine veraltete Windows-Aufgabe (andere Häufigkeit, Uhrzeit oder Programmpfad) von selbst neu ein
- Neue Option unter Zeitplan: Die Automatik pflegt auf Wunsch auch Laufwerke mit auffälligen Gesundheitswerten, statt sie jedes Mal zu überspringen; kritische Laufwerke bleiben immer ausgenommen
- Verlauf mit wählbarem Zeitraum (7, 30, 90, 365 Tage oder alle Läufe) und auf Wunsch automatisch gelöscht nach einer einstellbaren Zahl von Tagen
- Sparsamer im Hintergrund: Im Infobereich tickt Gimbo nur noch selten, die Karte zeichnet nur bei Änderungen neu, und der Arbeitsspeicher geht an Windows zurück
- Tiefe Prüfung aller Teile mit vielen Fehlerbehebungen, unter anderem beim Fortsetzen unterbrochener Läufe, bei der Danach-Aktion und beim Optimieren von SSDs
- Unter „Über und Rechtliches“ führt eine neue Karte direkt zum Projekt auf GitHub

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-141.svg" alt="141 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Stark zersplitterte Dateien werden in wenigen großen Schritten statt Stück für Stück verschoben, das geht viel schneller und schreibt weniger Verwaltungsdaten |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Fehlt einer großen Datei nur ein kleines Stück, wird nur dieses Stück daneben gesetzt, statt die ganze Datei umzuschreiben |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Schreibt Windows während eines Laufs in eine freie Lücke, gilt nur der wirklich belegte Teil als belegt, nicht die ganze Lücke |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Soll eine Datei in gerade frei gewordenen Platz, wartet Gimbo kurz, statt sie für den ganzen Lauf als gesperrt zu überspringen |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Dateien, die während eines Laufs gelöscht werden, gelten nicht mehr als gesperrt, ihr Platz wird sofort wieder genutzt |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Eine Datei, die nur kurz in Benutzung war, wird beim nächsten Lauf wieder versucht und nicht für immer übergangen |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Ein Laufwerk, das auf die Platte wartet, lässt sich mit Stopp einzeln aus der Warteschlange nehmen, ohne alle Läufe abzubrechen |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Einzelne Dateien auf einem gesperrten Laufwerk werden als „Nicht möglich“ gemeldet statt als „Gestoppt“ |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Netzwerkpfade ohne Laufwerksbuchstaben werden klar als „Pfad ohne Laufwerk“ gemeldet |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Auf einer SSD ohne TRIM (z. B. im USB-Gehäuse) fragt „Optimieren“ nach und fügt nur stark zersplitterte Dateien zusammen, statt wie auf einer Festplatte umzusortieren |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Große, selten genutzte Dateien werden nur noch einmal geschrieben, direkt ans Ende, statt erst nach vorn und dann nach hinten |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | „Lücken schließen“ funktioniert wieder mit „Große Dateien nach hinten“, findet für ausweichende Dateien auch weiter vorn Platz, und der freie Platz liegt danach am Stück |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Lücken schließen und „nach vorn“ verschieben weniger: kein Umzug für fast keinen Gewinn, bei gleich großen Dateien wandert die hinterste |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Auf FAT/exFAT-Sticks bleiben Systemdateien und Bootlader (z. B. ldlinux.sys von Rufus) liegen, Boot-Sticks starten danach weiter |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Auch beim Einlesen über die Ordner wird der Inhalt von „System Volume Information“ nicht mehr verschoben (z. B. BitLocker To Go) |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Lehnt Windows das Verschieben der MFT ab, bleibt die MFT-Reserve geschützt, und spätere Läufe legen keine Dateien hinein |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Startet Optimieren mit einer Analyse, bleibt das Laufwerk durchgehend beschäftigt: kein doppelter Start mehr, und Stopp erreicht den Lauf immer |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Ein Probelauf verändert die angezeigte Fragmentierung, den gemerkten Stand und den Verlauf nicht mehr |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | TRIM startet sofort, ohne die SSD vorher komplett einzulesen, und ein gestoppter TRIM heißt „TRIM abgebrochen“ statt „nicht möglich“ |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Der Fortschritt von TRIM und Windows-Optimierung springt nicht mehr auf falsche Werte und steht auf 100 %, solange Windows das Ergebnis nachmisst |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Die Analyse nach der Windows-Optimierung lässt sich stoppen, ein gelungener Lauf gilt nicht mehr als Fehler, und bei Fehlschlägen steht der Grund im Verlauf |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Ein Probelauf auf einem von Windows gesperrten Laufwerk verändert nichts mehr |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Nach einer Windows-Optimierung ohne Nachmessung gilt die Fragmentierung als unbekannt statt alt |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Hat sich die MFT seit der Analyse geändert, heißt es nicht mehr fälschlich, Windows verbiete das Verschieben |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Analyse und „Mit Gimbo defragmentieren“ aus dem Explorer sind auf großen Laufwerken schneller, und das Fenster friert dabei nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Eine Analyse lässt sich mit Stopp und „Alle stoppen“ abbrechen, auch auf großen exFAT- und USB-Laufwerken |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Die Analyse großer Laufwerke braucht weniger Speicher, und die Statistik während eines Laufs bremst Oberfläche und Verschieben nicht mehr |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | „Laufwerk prüfen“ erkennt Dateisystemfehler auch bei deutscher Ausgabe und auf FAT/exFAT-Sticks, die Begründung zeigt den Befund statt der Sektorstatistik |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Dateien mit vielen Hardlinks zeigen ihren langen Namen statt des DOS-Kurznamens, Ausschlüsse und Startdateien passen wieder |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Lässt sich die MFT wegen eines Lesefehlers nicht lesen, erklärt ein Hinweis das langsamere Einlesen und empfiehlt „Laufwerk prüfen“ |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Die Zersplitterung des freien Platzes zählt die MFT-Reserve nicht mehr mit und löst so keine unnötigen Läufe aus |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Die Prognose direkt nach dem Optimieren rechnet mit dem letzten Zyklus und unterschätzt das Wachstum nicht mehr |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Eine Analyse lässt sich jetzt auch direkt am Laufwerk stoppen |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Der Hinweis „Analyse abgebrochen“ verschwindet nach der nächsten gelungenen Analyse |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Danach-Auswahl in Leiste und Infobereich gilt für den laufenden Durchgang, die Einstellung für Zeitplan-Läufe; was sie anzeigt, wird auch ausgeführt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Danach-Aktionen wie Herunterfahren greifen nicht mehr nach Leerlauf-Läufen, fortgesetzten Läufen, einzelnen Dateien, Prüfungen, TRIM oder „Alle stoppen“ |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Energiesparen, Ruhezustand oder Herunterfahren nach dem Lauf wird ausgelassen, solange der PC benutzt wird oder ein Programm im Vollbild läuft |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Scheitern Energiesparen, Ruhezustand oder Herunterfahren, nennt ein Hinweis den richtigen Grund |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Unterbrochene Läufe gehen nach einem Neustart ohne erneute Rückfrage weiter, auch wenn das Laufwerk beim Start noch analysiert wird oder fehlt; Ausgelassenes wird gemeldet |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Einstellungen werden sofort fest auf die Platte geschrieben, deshalb geht ein unterbrochener Lauf auch nach einem Stromausfall zuverlässig weiter |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Läufe, die beim Beenden noch regulär fertig wurden, laufen nach dem Neustart nicht noch einmal |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Aufgabe „Fortsetzen“ bleibt nach sehr kurzen Läufen nicht mehr in der Aufgabenplanung stehen und wird beim Beenden nicht mehr halb angelegt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Während eine Rückfrage offen ist, startet die Leerlauf-Automatik nicht mehr dazwischen, und Fortsetzungsdaten gehen nicht verloren |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ und Beenden wirken auch während der Vorbereitung (Vorab-Analyse, Start-Layout): danach startet kein Lauf mehr und kein Laufwerk wird mehr eingelesen |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ausgeschlossene, gesperrte oder komprimierte Dateien lösen nicht mehr bei jedem Termin einen automatischen Lauf aus |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die automatische Pflege beachtet „Wiederherstellungspunkte schonen“, liest SSDs nicht unnötig ein und startet kein wirkungsloses Optimieren wegen verstreutem freiem Platz |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Fortsetzen“ und „Alle fortsetzen“ heben eine automatische Pause (PC in Benutzung, Akku) dauerhaft auf, statt nach einer Sekunde wieder zu pausieren |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Wer „Pause bei PC-Nutzung“ oder „Pause bei Akku“ ausschaltet, lässt angehaltene Läufe sofort weiterlaufen |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Pausierte Läufe halten den PC nicht mehr wach, im Akkubetrieb kann er wieder in den Energiesparmodus |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ausdrücklich angehakte externe Laufwerke und Wechseldatenträger werden gepflegt, auch wenn alle Laufwerke angehakt sind |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ist keines der gewählten Laufwerke da, heißt es „Keine Pflege möglich“ statt „Alles in Ordnung · 0 Laufwerke“, und wer alle abwählt, bekommt einen Hinweis |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Seite Zeitplan zeigt nächsten und letzten automatischen Lauf immer aktuell, und beide Schalter der Windows-Laufwerksoptimierung zeigen denselben Stand |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Eine eingetippte Uhrzeit wird auch bei Enter oder beim Schließen des Fensters übernommen, nicht erst beim Verlassen des Feldes |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Pause bei Akku oder PC-Nutzung greift auch bei Läufen, die gerade erst vorbereitet werden oder später starten |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Unterbrochene Läufe werden nur auf demselben Laufwerk fortgesetzt, nicht auf einem anderen mit gleichem Buchstaben |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ein Lauf zum Fortsetzen geht nicht mehr verloren, wenn er beim Start nicht losgehen konnte |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Bei unlesbaren Einstellungen bleibt die Windows-Aufgabe des Zeitplans erhalten und pflegt weiter |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Fällt ein Zeitplan-Termin nur wegen eines zu warmen Laufwerks aus, gilt er nicht als erledigt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Nach einer vorgestellten und wieder zurückgestellten Uhr bleibt der Zeitplan nicht mehr gesperrt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Zeitplan-Aufgabe und Prüfung lesen die Uhrzeit gleich, ungültige Wochentage werden bereinigt |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Wird ein Laufwerk während eines Laufs oder einer Analyse abgezogen, endet der Vorgang sauber mit Fehlermeldung statt „fertig“, und keine Datei gilt fälschlich als gesperrt |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Ein abgezogenes Laufwerk bleibt nicht als Geist in der Liste, und beim Wiedereinstecken geht der unterbrochene Lauf ohne veraltete Daten von selbst weiter |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Auf Xbox-Spielelaufwerken kostet eine nicht verschiebbare Datei keine Wartezeit und keine freien Lücken mehr, sie wird als gesperrt erkannt |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Gesperrte Laufwerke (z. B. Xbox) ohne Wert von Windows zeigen „Fragmentierung unbekannt“ statt 0 %, auch im Verlauf und im Vorher/Nachher der Windows-Optimierung |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | SUBST-Laufwerke erscheinen nicht mehr als eigene Laufwerke, und ein Laufwerk mit mehreren Buchstaben steht nur einmal in der Liste |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Nach „Laufwerke neu einlesen“ oder dem Abziehen eines angekreuzten Laufwerks stimmen „N ausgewählt“, der Knopf „Pflegen“ und das Kopf-Kästchen wieder |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Vor jedem Lauf werden die SMART-Werte frisch gelesen; eine vorübergehend warme Platte gilt nicht als angeschlagen, die Pflege wartet nur, solange sie zu warm ist |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Temperatur und Verschleiß kommen direkt von der Platte, statt von Nullwerten aus Windows verdrängt zu werden |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | „Geschrieben“ stimmt jetzt auch bei Intel- und Samsung-SSDs, der Verschleiß erscheint auch bei SandForce-SSDs |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Crucial- und Intel-SSDs werden wegen Attribut 183 (SATA-Herabschaltungen) nicht mehr als auffällig gemeldet |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Die kritische Warnung einer NVMe-SSD wird im Klartext erklärt, eine reine Temperaturwarnung gilt nicht mehr als kritisch |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Steigende Defektzähler werden auch nach lückenhafter Messung gemeldet; baugleiche Platten ohne Seriennummer vermischen ihren Verlauf nicht und warnen nicht mehr falsch |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Der Knopf „Alle SMART-Werte“ erscheint nicht mehr vom vorigen Laufwerk, solange SMART noch gelesen wird |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Die Schätzung des Wachstums vor „Lücken schließen“, „Startdateien nach vorn“ und beim Optimieren einer SSD zählt nur, was wirklich verschoben wird |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Wiederherstellungspunkte werden auch geschont, wenn die Art der Platte unbekannt ist (RAID, Speicherpools) oder sich die Punkte nicht abfragen lassen |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Hat Windows wegen des Laufs ältere Punkte gelöscht, meldet das Ergebnis nicht mehr „kaum gewachsen“, sondern dass der Speicher am Limit ist |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ein unbekannter Wert, etwa nach dem Wechsel auf eine ältere Version, setzt nicht mehr alles zurück; Ausschlüsse, Regeln je Laufwerk und Zeitplan bleiben erhalten |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Eine unlesbare Einstellungsdatei wird als Kopie aufgehoben, die gute Sicherung bleibt erhalten, und Gimbo sagt, ob zurückgesetzt oder aus der Sicherung geholt wurde |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Hält ein anderes Programm die Einstellungsdatei kurz fest, liest Gimbo sie erneut statt sie zurückzusetzen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Handbearbeitete Einstellungen mit Komma am Ende, Kommentaren oder leeren Listen werden gelesen, statt beim Start einen Fehler auszulösen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ausschlüsse und schnelle Ordner werden auch während eines Laufs gespeichert und gelten beim nächsten Lauf, auch nach abgebrochener Analyse und ohne Neueinlesen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ausschlüsse und schnelle Ordner mit abschließendem „\“ oder „/“ (z. B. „D:\VMs\“) werden einheitlich gespeichert und wirken auf alles darunter |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Geänderte Laufwerksregeln gelten auch für Läufe, die schon warten, ohne das Laufwerk neu einzulesen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | „Große Dateien ab“ wirkt sofort auf Karte, Legende und nächste Optimierung |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die MFT-Reserve wird richtig gelesen, auch zweistellige Werte, und zeigt die tatsächliche Größe (etwa 200 bis 800 MB) statt Prozentwerten |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die Seiten Zeitplan und Einstellungen frieren beim Öffnen, beim Anklicken der Wochentage und beim Umschalten von MFT-Reserve oder Windows-Optimierung nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ein abgeschalteter fremder Defrag-Dienst bekommt beim Wiedereinschalten seinen früheren Starttyp zurück, auch nach einem Neustart |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Der Schalter für das Explorer-Menü geht wieder aus, wenn Windows den Eintrag verweigert |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Zahlenfelder zeigen nach dem Speichern den Wert, der wirklich gilt, wenn ein unzulässiger Wert begrenzt wurde |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Textfelder werden auch beim Wechsel in ein anderes Fenster übernommen und gespeichert, auch mehrzeilige |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Eine beim Start nur gesperrte Einstellungsdatei wird vor dem Überschreiben gesichert |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Restzeit wird erst geschätzt, wenn der Lauf wirklich vorankommt; lange Restzeiten erscheinen als Tage und Stunden, ein späteres Ende mit Wochentag oder Datum |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Wartende Laufwerke zeigen kein Tempo und keine Restzeit vom vorigen Lauf mehr und zählen nicht mehr mit 100 % |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Fortschrittsbalken springt beim Optimieren nicht mehr, und bei großen Dateien bewegt er sich auch während des Verschiebens |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Das Ergebnis zählt jede Datei nur einmal, zeigt übersprungene Dateien, nennt nach dem Stoppen das Erledigte und schreibt auch im Verlauf „1 Datei“ statt „1 Dateien“ |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bei gewählten Dateien nennt der Hinweis den echten Grund (NTFS-komprimiert, gesperrt, ausgeschlossen oder Systemdatei) statt pauschal „gesperrt oder ausgeschlossen“ |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bewertung und Empfehlung richten sich nach der Fragmentierung, die ein Lauf beheben kann, und beachten Regeln je Laufwerk und schonenden Modus; der Rest steht getrennt |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Hinweis zu Wiederherstellungspunkten und die Empfehlung passen sich sofort an geänderte Einstellungen an |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Schwellenlinie im Fragmentierungsdiagramm und die Prognose folgen sofort der eingestellten Schwelle der Automatik |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Karte bleibt auch nach Änderungen von außen stimmig und zeigt freien Platz nicht zu klein |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Kästchen-Tooltip sucht erst, wenn die Maus kurz ruht, leere Kästchen lösen keine Suche aus; die Oberfläche ruckelt nicht mehr und Läufe werden nicht gebremst |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Kartentooltip folgt der Maus zuverlässig und zeigt das richtige Kästchen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Im Klickmenü der Karte sind Bootlader-Dateien als nicht verschiebbar gekennzeichnet |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Kästchenkarte passt sich an, wenn das Fenster auf einen Bildschirm mit anderer Skalierung gezogen wird, statt zu groß oder zu klein gezeichnet zu werden |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Ein Wechsel von Kästchengröße oder -stil baut die Karte nur noch einmal oder gar nicht neu auf und ist dadurch schneller |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bei „Wie Windows“ folgen Karte und Legende einem Wechsel zwischen hell und dunkel |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bei mehreren parallelen Läufen ruckelt die Oberfläche weniger, weil nicht gewählte Laufwerke seltener neu berechnet werden |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Neustart nach Update oder Sprachwechsel behält die aktuelle Fensterposition und -größe |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Auf Laptops mit 125–175 % Skalierung passt das Fenster auf den Bildschirm, die Titelleiste bleibt erreichbar |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Leiste mit „Alle stoppen“ verschwindet nach dem Ende eines Durchgangs sofort |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Tooltip von „Mehr …“ nennt genau die Aktionen, die im Menü stehen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Eine geänderte Grenze für große Dateien färbt die Karte sofort richtig |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Pause/Fortsetzen im Menü zeigt und tut dasselbe wie im Fenster und ist bei TRIM gesperrt, das sich nicht anhalten lässt |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Die Karte zeigt „Pausiert · Akkubetrieb“ mit dem Hinweis, dass es am Netz von selbst weitergeht, statt eines veralteten „PC in Benutzung“ |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Fällt das Symbol weg (Explorer abgestürzt), erscheint das Fenster minimiert in der Taskleiste, damit Läufe erreichbar bleiben |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Der Tooltip des Symbols nennt den Fortschritt in Prozent und die Zahl der Laufwerke |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Das Symbol bleibt nach einer Änderung der Skalierung scharf |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Der Menüpunkt heißt jetzt „Jetzt automatisch pflegen“ und sagt, dass nur gewählte Laufwerke gepflegt werden |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Der Infobereich zeigt den letzten Lauf unabhängig vom gewählten Zeitraum im Verlauf |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Update lässt sich nicht mehr doppelt starten und meldet nicht mehr fälschlich „Update fehlgeschlagen“ |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Wird der Neustart nach dem Update abgelehnt, bleibt die laufende Version sauber erhalten und das Update wird später wieder angeboten |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die Update-Suche hängt nicht mehr minutenlang, und Fehler bei Suche und Download (Abfragegrenze, keine Verbindung, keine Antwort) erscheinen als verständlicher Text |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Eine noch gesperrte alte Version blockiert keine weiteren Updates mehr |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Das automatische Update startet Gimbo nicht neu, wenn gerade ein Zeitplan-Lauf beginnt |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Der Start wartet nicht mehr auf die Aufgabenplanung, Autostart und Explorer-Menü werden im Hintergrund eingerichtet |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Beenden oder Neustart während einer Analyse fragt nach, und das Fenster verschwindet sofort, statt bis zu 10 s zu hängen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | --files und Aufträge mit relativen Pfaden wie „spiel.bin“ oder „.\Ordner“ treffen den richtigen Ort, auch wenn Gimbo schon läuft |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Fehlermeldungen und Hinweise der Befehlszeile erscheinen in der eingestellten Sprache statt in der Sprache von Windows |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Hängende Windows-Werkzeuge (Aufgabenplanung, fsutil, sc) werden nach einer Zeitgrenze beendet, die Meldung dazu erscheint auch auf Englisch |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Meldungen von Windows-Werkzeugen und der Windows-Laufwerksoptimierung erscheinen auch auf Windows in anderen Sprachen mit richtigen Zeichen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Scheitert der Neustart beim Update, gehen angehaltene Läufe gleich weiter |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Befehlszeile: „--files D:“ meint das ganze Laufwerk |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Verlauf, Fragmentierungs- und SMART-Verlauf überstehen Stromausfälle: es gibt eine Sicherungskopie, defekte Dateien werden beiseitegelegt statt überschrieben |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Einträge einer neueren Version gehen nach einem Downgrade nicht mehr verloren |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | „Verlauf löschen“ entfernt auch beiseitegelegte beschädigte Kopien |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Laufwerksprüfungen verfälschen die Fragmentierungswerte in Laufbericht und Verlauf nicht mehr, und die Meldung zeigt nicht mehr „0 % → 0 %“ |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Die Spalte Fragmentierung je Laufwerk im Bericht zählt nur Läufe mit bekanntem Ausgangswert |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Berichte zeigen für nicht analysierte Laufwerke den letzten bekannten Stand oder „nicht analysiert“ statt einer falschen Entwarnung |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | „Alle Läufe“ lässt sich im Laufbericht wieder auswählen und springt nicht mehr auf „Heute“ zurück |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Prüfergebnisse und feste Hinweise im Verlauf erscheinen in der eingestellten Sprache |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Verlauf und Meldung zeigen bei der Windows-Optimierung ohne Messung kein „x % → x %“ mehr |

</details>

## 1.1.4

- Wiederherstellungspunkte schonen ist strenger: Optimieren fügt dort nur noch zersplitterte Dateien zusammen und sortiert nichts um, auch keine Startdateien oder schnellen Ordner nach vorn
- Vor dem Lauf zeigt der Hinweis beim Laufwerk, um wie viel die Wiederherstellungspunkte etwa wachsen werden (jetzt auch bei SSDs); reicht ihr Speicher dafür nicht, fragt Gimbo vor dem Start nach
- Nach dem Lauf steht im Ergebnis und im Verlauf, wie viel sie tatsächlich gewachsen sind und ob Windows dabei ältere Punkte gelöscht hat

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | War der Speicher der Wiederherstellungspunkte ohne Grenze eingestellt, wurden sie gar nicht erkannt, und Gimbo arbeitete dort nicht schonend |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Trotz „Wiederherstellungspunkte schonen“ wurden Startdateien und schnelle Ordner nach vorn sortiert |
| <picture><img src="https://img.shields.io/badge/Pr%C3%BCfung-10B981?style=flat-square" alt="Prüfung"></picture> | Ein abgebrochenes „Laufwerk prüfen“ konnte selten als fertige Prüfung gemeldet werden |

</details>

## 1.1.3

- Ausführliche Laufwerksliste: Modell, freier Platz und Gesundheitswerte brechen sauber um statt abgeschnitten zu werden; zusammengehörige Angaben wie „6 120 h“ bleiben dabei beisammen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Liste-8B5CF6?style=flat-square" alt="Liste"></picture> | In der ausführlichen Liste wurden lange Modellnamen und Gesundheitswerte mit „…“ abgeschnitten |

</details>

## 1.1.2

- Pause hält jetzt auch „Laufwerk prüfen“ an; der Knopf zeigt „Fortsetzen“ und die Laufzeit steht in der Pause still. TRIM und die Windows-Optimierung lassen sich nur stoppen, der Knopf sagt das dann
- Eingesteckte oder entfernte Laufwerke erscheinen sofort, auch während eines Laufs; neue lassen sich gleich starten oder einreihen
- Die Info zu einem Kästchen der Karte wandert mit der Maus mit, mit etwas Abstand, damit das Kästchen sichtbar bleibt

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-5.svg" alt="5 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Pause während „Laufwerk prüfen“ tat nichts: chkdsk lief weiter und das Laufwerk blieb ausgelastet |
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Der Pause-Knopf zeigte nie „Fortsetzen“, und „Alle pausieren“ blieb gleich beschriftet |
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Die Laufzeit lief in der Pause weiter, dadurch stimmten Tempo und Restzeit danach nicht |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | „Laufwerke neu einlesen“ ging während eines Laufs nicht, neu eingesteckte Laufwerke fehlten bis zum Ende |
| <picture><img src="https://img.shields.io/badge/Karte-EC4899?style=flat-square" alt="Karte"></picture> | Die Info zu einem Kästchen blieb dort stehen, wo sie aufging, statt der Maus zu folgen |

</details>

## 1.1.1

- „Laufwerk prüfen“ zeigt jetzt, wie lange es schon läuft und in welchem Schritt es ist; auf großen USB-Festplatten kann die Prüfung länger dauern

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Pr%C3%BCfung-10B981?style=flat-square" alt="Prüfung"></picture> | „Laufwerk prüfen“ (auch vor dem ersten Optimieren) konnte bei 0 % hängen bleiben: Gimbo las die beiden Ausgaben von chkdsk nacheinander statt gleichzeitig, und viel Fortschritt auf der zweiten hielt chkdsk an |
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Stoppen einer laufenden Prüfung wirkt sofort, auch wenn Windows chkdsk erst nach dem aktuellen Schritt beendet |

</details>

## 1.1.0

- Erste fertige Version: Gimbo Defragger ist keine Beta mehr
- Unterbrochene Läufe gehen weiter: Endet ein Lauf durch Herunterfahren, Neustart, Update oder Absturz, macht Gimbo beim nächsten Start dort weiter. Ein Update ist jetzt auch während eines laufenden oder pausierten Laufs möglich
- Wiederherstellungspunkte: Gimbo zeigt sie auf der Karte und optimiert solche Laufwerke schonend (ohne Lücken-Schließen), damit Windows sie nicht löscht
- Laufwerk prüfen (unter „Mehr …“): prüft das Dateisystem mit `chkdsk /scan`, auf Wunsch einmal vor dem ersten Optimieren
- Einzelne Dateien und Ordner zusammenfügen: ins Fenster ziehen oder im Explorer per Rechtsklick (Schalter in den Einstellungen)
- Klick auf ein Kästchen der Karte zeigt die Dateien darin: im Explorer zeigen, zusammenfügen, Ordner nach vorn holen oder nie verschieben
- Schnelle Ordner (Festplatten): Spiele oder Programme, die schnell laden sollen, kommen an den schnellen Anfang der Platte
- Fragmentierung im Verlauf: Diagramm je Festplatte mit allen Optimierungen und einer Prognose, wann es sich wieder lohnt
- SMART-Verlauf: Gimbo merkt sich die Werte täglich und warnt einmal, wenn neue defekte Sektoren oder Hitze dazukommen; bei NVMe-SSDs zählen auch die Minuten über der Warntemperatur
- Regeln je Laufwerk (unter „Mehr …“): eigene Einstellungen und Ausschlüsse nur für dieses Laufwerk
- Befehlszeile: z. B. `"Gimbo Defragger.exe" --optimize D: --exit`, Hilfe mit `/?`; läuft Gimbo schon, übernimmt das offene Fenster den Auftrag

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ein Start durch den Zeitplan wartete bis zu 5 Minuten auf eine Analyse, die seit 1.0.3 gar nicht mehr von selbst startet |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Geänderte Ausschlüsse ließen alle Laufwerke neu einlesen, auch schlafende Festplatten; jetzt nur die schon analysierten |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Neu zugewiesene und schwebende Sektoren konnten bei manchen Festplatten riesige Fantasiewerte zeigen, weil Hersteller die oberen Bytes anders nutzen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die Kopfzeile der README nannte das Programm noch Alpha |

</details>

## 1.0.3-beta

- Laufwerke werden nicht mehr bei jedem Start eingelesen, sondern erst auf Knopfdruck: schont schlafende Festplatten und den Windows-Start
- Die Liste zeigt bis dahin den letzten bekannten Stand („24,1 % fragmentiert · Stand 29.11.“), die Karte einen Knopf „Analysieren“
- Neuer Schalter „Beim Start alle Laufwerke analysieren“ (Einstellungen, standardmäßig aus); Zeitplan, Leerlauf und Optimieren analysieren weiterhin selbst

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | „Am stärksten zersplittert“ zeigte „Keine fragmentierten Dateien“, obwohl das Laufwerk noch gar nicht analysiert war |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die README nannte das Programm noch Alpha-Version |

</details>

## 1.0.2-beta

- Symbol im Infobereich: Die Karte mit dem Fortschritt erscheint erst per Linksklick statt beim Darüberfahren, ein Doppelklick öffnet das Fenster; beim Darüberfahren zeigt Windows nur den kurzen Tooltip
- Fokusrahmen nur noch an Bedienelementen und überall im runden Windows-11-Stil

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Nach Alt+Tab oder einem Klick ins Leere erschien ein gestrichelter Rahmen um Fenster, Seite oder Liste |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Navigationsleiste, Wochentage, Ansichts-Umschalter und Listeneinträge hatten bei Tastaturbedienung den alten gestrichelten Rahmen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die Karte am Infobereich ging auf, sobald die Maus nur darüberstrich, und blitzte vor dem Öffnen des Fensters kurz auf |

</details>

## 1.0.1-beta

- Die Seite „Zeitplan und Automatik“ nutzt jetzt wie die Einstellungen die ganze Breite: links, wann gepflegt wird, rechts, was die Automatik dabei tut

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Pausieren, solange jemand am PC arbeitet“, „Auch bei Spielen und Filmen pausieren“ und „Automatische Läufe schonend“ wurden erst beim Beenden gespeichert |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die Einstellungen standen um 2 Pixel versetzt zu den anderen Seiten |
| <picture><img src="https://img.shields.io/badge/Berichte-EC4899?style=flat-square" alt="Berichte"></picture> | Die Überschrift „Bericht erstellen“ hatte keinen Abstand nach oben und war leicht eingerückt |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Auswahllisten und Zahlenfelder in Zeitplan und Einstellungen sind einheitlich breit, Felder mit Einheit stehen genau untereinander |

</details>

## 1.0.0-beta

- Version 1.0 als Beta: ab jetzt erscheint jede Version als reguläres Release auf GitHub
- Enthält alles aus 0.9.1-beta: gründlich durchgeprüft, 30 Fehler behoben, schnelleres Optimieren und Analysieren, Seite „Berichte“

## 0.9.1-beta

- Erste Beta: das ganze Programm gründlich durchgeprüft, 30 Fehler behoben
- Optimieren plant auf Laufwerken mit sehr vielen Dateien um ein Vielfaches schneller (Lücken schließen: Rechenzeit von Minuten auf Sekundenbruchteile)
- Große Dateien, für die keine passende Lücke frei ist, werden in wenige große Stücke zusammengelegt statt übersprungen
- Schnellere Analyse: kleine Dateien, die ganz in der MFT liegen, werden beim Einlesen gleich übersprungen; versteckt im Infobereich rechnet und zeichnet Gimbo deutlich weniger
- Neue Seite „Berichte“ in der Seitenleiste: Gesamtbericht über alle Laufwerke, Laufwerksbericht und Laufbericht für einen Zeitraum (heute bis alle Läufe)
- Gespeicherte Berichte in einer Liste: öffnen, im Ordner zeigen oder in den Papierkorb legen, Speicherort frei wählbar
- Auf Wunsch nach jedem Lauf automatisch einen Bericht je Laufwerk speichern, auch bei Zeitplan und Leerlauf
- Berichte zeigen Empfehlung, MFT-Teile und farbige Kennzahlen; im Gesamtbericht alle Karten kompakt nebeneinander
- Eigenes Symbol im Infobereich, in Windows-Benachrichtigungen und Hinweisfenstern: die Kachel mit den Kästchen aus dem Icon, gut erkennbar und nicht mit anderen Gimbo-Programmen zu verwechseln

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-30.svg" alt="30 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Erweiterungsdatensätze der MFT selbst wurden als eigene Dateien gelesen, die Karte zeigte dadurch falsche Teile |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Sehr zersplitterte Dateien mit ausgelagerter Attributliste werden jetzt vollständig erfasst |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Ein beschädigter MFT-Datensatz bricht die Analyse nicht mehr ab, er wird übersprungen |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Ist das direkte Lesen gesperrt, wechselt die Analyse bei jedem Fehler auf das Einlesen über die Ordner |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Hardlinks werden beim Einlesen über die Ordner nur noch einmal gezählt |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Verschlüsselte Dateien (EFS) lassen sich verschieben; eine nicht verschiebbare Datei sperrt nicht mehr den freien Platz dahinter |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Ordner auf FAT- und exFAT-Laufwerken werden nicht mehr angefasst |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Die SMART-Ausfallvorhersage wird jetzt sicher der richtigen Platte zugeordnet |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Verschleiß ab 90 % und Temperatur aus SMART oder NVMe lösen die Warnung jetzt auch aus, eine voll verbrauchte SSD zeigt nicht mehr „gut“ |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Aktion „Danach“ (Ruhezustand, Herunterfahren …) läuft nur noch, wenn wirklich etwas erledigt wurde, nicht nach Stopp oder „nichts zu tun“ |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ein Durchgang endet nicht mehr zu früh oder doppelt, wenn ein Laufwerk zwischendurch neu eingelesen wird |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Jetzt pflegen“ und „Alle Laufwerke pflegen“ im Infobereich pausieren nicht mehr sofort, weil der PC benutzt wird |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Der PC schläft während eines Laufs nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die geplante Aufgabe beendet Gimbo nicht mehr nach 12 Stunden |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Zeitplan mit gesperrtem Laufwerk (Xbox) wartet nicht mehr 5 Minuten, und ein unsichtbarer Start beendet sich auch, wenn nichts zu tun ist |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Nach einem Stopp setzen Akku- und Benutzungspause beim nächsten Lauf wieder richtig ein; von Hand pausierte Läufe bleiben pausiert |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Optimieren und die anderen Knöpfe bleiben nutzbar, während auf einer anderen Platte schon ein Lauf läuft |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Beenden, Neustart und Abmelden halten Läufe sauber an und tragen sie in den Verlauf ein; Neustart fragt vorher |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Boot-Optimierung und ein anderer Lauf auf C: kommen sich nicht mehr in die Quere |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein gesperrtes Laufwerk bleibt nicht mehr dauerhaft bei „Analyse“ hängen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Alle Schalter und Felder der Einstellungen werden sofort gespeichert, unsinnige Werte werden begrenzt |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Eine beschädigte Einstellungsdatei wird aus der Sicherung gelesen und entfernt nicht mehr den Autostart |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Dezimalzahlen mit Komma (z. B. 2,5 %) werden angenommen |
| <picture><img src="https://img.shields.io/badge/Update-E5A00D?style=flat-square" alt="Update"></picture> | Updates kennen Alpha, Beta und fertige Versionen; Vorabversionen werden nur angeboten, solange selbst eine läuft |
| <picture><img src="https://img.shields.io/badge/Update-E5A00D?style=flat-square" alt="Update"></picture> | Ein Auto-Update startet nie mitten in einen geplanten Lauf hinein |
| <picture><img src="https://img.shields.io/badge/Berichte-EC4899?style=flat-square" alt="Berichte"></picture> | Zwei Berichte in derselben Sekunde überschreiben sich nicht mehr, ein nicht erreichbarer Berichtsordner wird gemeldet |
| <picture><img src="https://img.shields.io/badge/Verlauf-8B5CF6?style=flat-square" alt="Verlauf"></picture> | Boot-Optimierung, Lücken schließen und MFT zusammenfügen stehen im Verlauf jetzt mit ihrem Namen statt als „Analyse“ |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Zeitangaben wie „1 min 26 s“ werden nicht mehr zwischen Zahl und Einheit umbrochen |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Die Meldung beim Herunterfahren nennt jetzt Gimbo Defragger |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Zeitplan-Meldungen von Windows erscheinen mit richtigen Umlauten |

</details>

## 0.9.0-alpha

- Erste Alpha-Version: Kästchen-Karte in Farben nach Kategorien, die sich während des Laufs live mitbewegt, mit Infos beim Darüberfahren und fünf wählbaren Stilen (Standard flach)
- Optimieren für HDDs: Defragmentieren, Startdateien und Ordner nach vorn, große selten genutzte Dateien nach hinten, Lücken schließen
- Weitere Aktionen: nur defragmentieren, freien Platz zusammenfassen, Boot-Optimierung in Ladereihenfolge und MFT optimieren
- SSDs: TRIM über Windows, Defragmentieren nur bei sehr zersplitterten Dateien; von Windows gesperrte Laufwerke (z. B. Xbox) über die Windows-Laufwerksoptimierung
- Mehrere Laufwerke in einer Liste (kompakt, normal, ausführlich), einzeln oder gemeinsam pflegen, verschiedene Platten gleichzeitig
- Fortschritt mit Laufzeit, Tempo und geschätzter Restzeit, Pause und Stopp, wählbar was danach passiert (beenden, Energie sparen, Ruhezustand, Herunterfahren)
- Gesundheit (SMART) mit allen Werten für SATA und NVMe, jeder Wert mit Erklärung beim Darüberfahren, Rückfrage vor dem Optimieren bei auffälligen Werten
- Zeitplan über die Windows-Aufgabenplanung und Pflege im Leerlauf, mit Pause bei PC-Nutzung, schonender Hintergrund-Priorität und wählbarer Prozesspriorität
- Windows-eigene Laufwerksoptimierung und andere Defragmentierer lassen sich abschalten, damit nur noch Gimbo pflegt
- Bericht je Laufwerk als HTML mit Karte, Kennzahlen, SMART-Werten und den am stärksten zersplitterten Dateien
- Infobereich mit Karte und Menü, Start mit Windows, Windows-Benachrichtigungen, Verlauf, Update von GitHub oder über winget, helles und dunkles Design, Deutsch und Englisch, Lizenzen im Programm einsehbar
