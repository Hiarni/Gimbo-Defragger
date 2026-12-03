<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Changelog

**Everything new in Gimbo Defragger, latest version first.**

[Download](../../releases) · [README](README.en.md)

</div>

## 1.1.4

- Spare restore points is stricter: optimizing there now only joins fragmented files and rearranges nothing, not even boot files or fast folders to the front
- Before a run, the note at the drive shows about how much the restore points will grow (now on SSDs too); if their storage is too small for that, Gimbo asks before starting
- After the run, the result and the history show how much they actually grew and whether Windows deleted older points along the way

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Restore_points-0EA5E9?style=flat-square" alt="Restore points"></picture> | If the restore point storage was set to unbounded, they were not detected at all and Gimbo did not work gently there |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Despite “spare restore points”, boot files and fast folders were moved to the front |
| <picture><img src="https://img.shields.io/badge/Check-10B981?style=flat-square" alt="Check"></picture> | A cancelled “check drive” could rarely be reported as a finished check |

</details>

## 1.1.3

- Detailed drive list: model, free space and health values wrap cleanly instead of being cut off; values that belong together such as “6,120 h” stay on one line

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/List-8B5CF6?style=flat-square" alt="List"></picture> | In the detailed list long model names and health values were cut off with “…” |

</details>

## 1.1.2

- Pause now also holds “Check drive”; the button shows “Resume” and the running time stands still while paused. TRIM and the Windows optimization can only be stopped, and the button then says so
- Plugged-in or removed drives appear at once, even during a run; new ones can be started or queued right away
- The info for a block on the map follows the mouse, with a little distance so the block stays visible

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-5.svg" alt="5 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Runs-3B82F6?style=flat-square" alt="Runs"></picture> | Pause during “Check drive” did nothing: chkdsk kept running and the drive stayed busy |
| <picture><img src="https://img.shields.io/badge/Runs-3B82F6?style=flat-square" alt="Runs"></picture> | The pause button never showed “Resume”, and “Pause all” kept the same label |
| <picture><img src="https://img.shields.io/badge/Runs-3B82F6?style=flat-square" alt="Runs"></picture> | The running time kept counting while paused, so speed and time left were off afterwards |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | “Reload drives” did not work during a run, newly plugged-in drives were missing until the end |
| <picture><img src="https://img.shields.io/badge/Map-EC4899?style=flat-square" alt="Map"></picture> | The info for a block stayed where it opened instead of following the mouse |

</details>

## 1.1.1

- “Check drive” now shows how long it has been running and which step it is in; on large USB hard disks the check can take a while

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Check-10B981?style=flat-square" alt="Check"></picture> | “Check drive” (also before the first optimization) could get stuck at 0 %: Gimbo read the two outputs of chkdsk one after the other instead of at once, and a lot of progress on the second stalled chkdsk |
| <picture><img src="https://img.shields.io/badge/Runs-3B82F6?style=flat-square" alt="Runs"></picture> | Stopping a running check takes effect at once, even if Windows ends chkdsk only after the current step |

</details>

## 1.1.0

- First final version: Gimbo Defragger is no longer a beta
- Interrupted runs carry on: if a run ends because of shutdown, restart, an update or a crash, Gimbo continues it at the next start. Updating is now possible even while a run is going or paused
- Restore points: Gimbo shows them on the card and optimizes such drives gently (without closing gaps) so Windows does not delete them
- Check drive (under “More …”): checks the file system with `chkdsk /scan`, optionally once before the first optimization
- Defragment single files and folders: drop them onto the window or right-click them in Explorer (switch in the settings)
- Clicking a block on the map shows the files in it: show in Explorer, defragment, move the folder to the front or never move
- Fast folders (hard disks): games or programs that should load quickly go to the fast start of the disk
- Fragmentation over time: chart per hard disk with all optimizations and a forecast of when it pays off again
- SMART history: Gimbo records the values daily and warns once when new bad sectors or heat appear; on NVMe SSDs the minutes above the warning temperature count too
- Rules per drive (under “More …”): own settings and exclusions just for this drive
- Command line: e.g. `"Gimbo Defragger.exe" --optimize D: --exit`, help with `/?`; if Gimbo is already running, the open window takes over the job

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | A start by the schedule waited up to 5 minutes for an analysis that no longer starts by itself since 1.0.3 |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Changed exclusions re-read every drive, sleeping hard disks included; now only drives already analyzed |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | Reallocated and pending sectors could show huge bogus numbers on some hard disks because vendors use the upper bytes differently |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The README header still called the program alpha |

</details>

## 1.0.3-beta

- Drives are no longer read at every start, only when you ask: spares sleeping hard disks and Windows startup
- Until then the list shows the last known state (“24.1 % fragmented · as of 29 Nov”), the map shows an “Analyse” button
- New switch “Analyse all drives at startup” (Settings, off by default); schedule, idle and optimize still analyse by themselves

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | “Most fragmented” said “No fragmented files” although the drive had not been analysed yet |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The README still called the program an alpha version |

</details>

## 1.0.2-beta

- Notification area icon: the progress card now appears on left-click instead of on hover, a double-click opens the window; hovering only shows the short Windows tooltip
- Focus frames only on controls and everywhere in the rounded Windows 11 style

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | After Alt+Tab or a click on an empty spot a dashed frame appeared around the window, page or list |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Navigation bar, weekdays, view switches and list entries had the old dashed frame when using the keyboard |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The notification area card opened as soon as the mouse merely passed over it and flashed briefly before the window opened |

</details>

## 1.0.1-beta

- The “Schedule and automation” page now uses the full width like Settings: when to maintain on the left, what automation does on the right

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | “Pause while someone works on the PC”, “Also pause during full-screen games and videos” and “Gentle background priority for automatic runs” were only saved on exit |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Settings were offset by 2 pixels compared with the other pages |
| <picture><img src="https://img.shields.io/badge/Reports-EC4899?style=flat-square" alt="Reports"></picture> | The “Create a report” heading had no space above it and was slightly indented |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Drop-downs and number fields in Schedule and Settings have the same width, fields with a unit line up exactly |

</details>

## 1.0.0-beta

- Version 1.0 as a beta: from now on every version is published as a regular release on GitHub
- Includes everything from 0.9.1-beta: thoroughly reviewed, 30 bugs fixed, faster optimizing and analysis, “Reports” page

## 0.9.1-beta

- First beta: the whole program thoroughly reviewed, 30 bugs fixed
- Optimize plans many times faster on drives with very many files (closing gaps: computing time down from minutes to fractions of a second)
- Large files for which no matching gap is free are joined into a few large pieces instead of being skipped
- Faster analysis: small files that live entirely in the MFT are skipped right away while reading; hidden in the tray, Gimbo computes and draws much less
- New "Reports" page in the sidebar: overall report for all drives, drive report and run report for a period (today up to all runs)
- Saved reports in a list: open, show in folder or move to the recycle bin, location of your choice
- If you like, a report per drive is saved automatically after every run, also for schedule and idle runs
- Reports show the advice, MFT pieces and coloured figures; the overall report shows all maps compactly side by side
- Own symbol in the notification area, in Windows notifications and pop-ups: the tile with the blocks from the icon, easy to recognise and not mixed up with other Gimbo apps

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-30.svg" alt="30 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Extension records of the MFT itself were read as separate files, so the map showed wrong pieces |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Heavily fragmented files with an external attribute list are now read completely |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | A damaged MFT record no longer aborts the analysis, it is skipped |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | When direct reading is blocked, the analysis now falls back to reading the folders on any error |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Hard links are counted only once when reading the folders |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Encrypted files (EFS) can be moved; a file that cannot be moved no longer blocks the free space behind it |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Folders on FAT and exFAT drives are no longer touched |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | The SMART failure prediction is now reliably matched to the right disk |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | Wear from 90 % and temperature from SMART or NVMe now trigger the warning too, a fully worn SSD no longer shows “good” |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The “Afterwards” action (sleep, shutdown …) only runs when something was actually done, not after stopping or “nothing to do” |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | A batch no longer ends too early or twice when a drive is re-read in between |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | “Maintain now” and “Maintain all drives” in the tray no longer pause right away because the PC is in use |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The PC no longer goes to sleep during a run |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The scheduled task no longer ends Gimbo after 12 hours |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Schedule with a blocked drive (Xbox) no longer waits 5 minutes, and a hidden start also exits when there is nothing to do |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | After a stop, battery and in-use pauses work again on the next run; runs paused by hand stay paused |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Optimize and the other buttons stay usable while a run is already going on another disk |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Exit, restart and sign-out stop runs cleanly and record them in the history; restart asks first |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Boot optimization and another run on C: no longer get in each other's way |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A blocked drive no longer stays stuck at “Analysis” |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | All switches and fields in the settings are saved right away, nonsensical values are limited |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | A damaged settings file is read from the backup and no longer removes autostart |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Decimal numbers are accepted in the format of the chosen language (e.g. 2,5 % in German) |
| <picture><img src="https://img.shields.io/badge/Update-E5A00D?style=flat-square" alt="Update"></picture> | Updates know alpha, beta and final versions; prereleases are only offered while a prerelease is running |
| <picture><img src="https://img.shields.io/badge/Update-E5A00D?style=flat-square" alt="Update"></picture> | An automatic update never restarts in the middle of a scheduled run |
| <picture><img src="https://img.shields.io/badge/Reports-EC4899?style=flat-square" alt="Reports"></picture> | Two reports in the same second no longer overwrite each other, an unreachable report folder is reported |
| <picture><img src="https://img.shields.io/badge/History-8B5CF6?style=flat-square" alt="History"></picture> | Boot optimization, closing gaps and joining the MFT now show their names in the history instead of “Analysis” |
| <picture><img src="https://img.shields.io/badge/Notices-F59E0B?style=flat-square" alt="Notices"></picture> | Durations like “1 min 26 s” no longer wrap between number and unit |
| <picture><img src="https://img.shields.io/badge/Notices-F59E0B?style=flat-square" alt="Notices"></picture> | The shutdown message now names Gimbo Defragger |
| <picture><img src="https://img.shields.io/badge/Notices-F59E0B?style=flat-square" alt="Notices"></picture> | Schedule messages from Windows appear with correct umlauts |

</details>

## 0.9.0-alpha

- First alpha version: block map coloured by category that moves along live during a run, with details on hover and five selectable styles (flat by default)
- Optimize for HDDs: defragment, boot files and folders to the front, large rarely used files to the end, close gaps
- More actions: defragment only, consolidate free space, boot optimization in load order and MFT optimization
- SSDs: TRIM through Windows, defragmenting only heavily split files; drives locked by Windows (e.g. Xbox) through the Windows drive optimizer
- Several drives in one list (compact, normal, detailed), maintain one or several at once, different disks at the same time
- Progress with running time, speed and estimated time left, pause and stop, choice of what happens afterwards (exit, sleep, hibernate, shut down)
- Health (SMART) with all values for SATA and NVMe, every value explained on hover, a prompt before optimizing when values look bad
- Schedule through Windows Task Scheduler and maintenance when idle, with pause while the PC is in use, gentle background priority and selectable process priority
- Windows' own drive optimizer and other defragmenters can be turned off so only Gimbo maintains the drives
- Report per drive as HTML with map, figures, SMART values and the most fragmented files
- Notification area with card and menu, start with Windows, Windows notifications, history, updates from GitHub or via winget, light and dark theme, German and English, licenses viewable in the program
