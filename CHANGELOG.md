<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Änderungen

**Alle Neuerungen im Gimbo Defragger, die neueste Version zuerst.**

[Download](../../releases) · [README](README.md)

</div>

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
