<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Änderungen

**Alle Neuerungen im Gimbo Defragger, die neueste Version zuerst.**

[Download](../../releases) · [README](README.md)

</div>

## 0.9.1-alpha

- Neue Seite „Berichte“ in der Seitenleiste: Gesamtbericht über alle Laufwerke, Laufwerksbericht und Laufbericht für einen Zeitraum (heute bis alle Läufe)
- Gespeicherte Berichte in einer Liste: öffnen, im Ordner zeigen oder in den Papierkorb legen, Speicherort frei wählbar
- Auf Wunsch nach jedem Lauf automatisch einen Bericht je Laufwerk speichern, auch bei Zeitplan und Leerlauf
- Berichte zeigen Empfehlung, MFT-Teile und farbige Kennzahlen; im Gesamtbericht alle Karten kompakt nebeneinander
- Eigenes Symbol im Infobereich, in Windows-Benachrichtigungen und Hinweisfenstern: die Kachel mit den Kästchen aus dem Icon, gut erkennbar und nicht mit anderen Gimbo-Programmen zu verwechseln

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Verlauf-8B5CF6?style=flat-square" alt="Verlauf"></picture> | Boot-Optimierung, Lücken schließen und MFT zusammenfügen stehen im Verlauf jetzt mit ihrem Namen statt als „Analyse“ |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Zeitangaben wie „1 min 26 s“ werden nicht mehr zwischen Zahl und Einheit umbrochen |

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
