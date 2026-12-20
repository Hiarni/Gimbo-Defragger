<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Changelog

**Everything new in Gimbo Defragger, latest version first.**

[Download](../../releases) · [README](README.en.md)

</div>

## 3.0.4

- **Report window sealed off:** its browser data now lives in an admin-only folder, and it loads only the report itself, nothing from the internet
- **Reports and the after-run action fit together:** if the PC is meant to sleep or shut down after the run, reports stay closed; if that does not happen, for example because someone is using the PC, they open after all. An update during a run no longer forgets the chosen after-run action

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-14.svg" alt="14 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | When setting aside a broken settings file or restoring a backup, Gimbo could write into other files through a file link |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Programs without admin rights could change the browser data of the report window, which runs with admin rights; it now lives in an admin-only folder under ProgramData |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Discarding a staged restore could be redirected to delete other folders with admin rights |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | The report window no longer loads embedded pages or anything from the internet, only the report itself |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Reports opened when closing, during an update or before shutting down |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Reports opened after file tasks and before “Close the app”; with several drives Gimbo now shows the Reports page instead of many windows, and if sleep is skipped because someone is using the PC, the reports open after all |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The “Afterwards:” bar and the tray showed the wrong action for TRIM, checks, idle runs and resumed runs |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | An update during a run forgot what should happen afterwards (hibernate, shut down …) |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | An update also accepted a package whose name only contained the version, such as a beta under the final tag |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | What’s new for an update with only fixes showed “No release notes” |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Uninstalling left leftovers of interrupted updates in the program folder |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | When closing gaps, a file stayed put for the whole pass if Windows had not yet released just-freed clusters; Gimbo now waits as long as when merging the MFT and tries again later |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | With an incompletely read allocation table, used areas would have counted as free; Gimbo now reads the drive through its folders instead |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If a history file was damaged and the backup was used, the next save could push out the newer damaged version without a trace; it is now set aside |

</details>

## 3.0.3

- **Report after the run:** with “Save after every run” and “Open after creating” on, Gimbo opens the report of every finished drive right after a run you started; after schedule, idle, resume and `--exit` it stays closed, so nothing pops up at night
- **Install updates by itself** now mentions the Gimbo signature that is checked before every update

## 3.0.2

- **What's new on update:** when Gimbo finds a new version, *Settings → About* shows its main changes right away and how many bugs it fixes
- **Changelog in the app:** *Settings → About → Changelog* lists every version to fold out, with all changes and fixes, even offline
- **Icon without the G:** the app icon, reports and README now show the Gimbo symbol without the small G, calmer and easy to recognize at a glance

## 3.0.1

- **Signed updates:** every release is signed with the Gimbo key, which only exists on the developer's PC. Gimbo installs an update only if the signature matches package and checksum, so a hijacked GitHub account alone cannot ship a fake update. The update to 3.0.1 itself still runs without this check

## 3.0.0

- **Thoroughly reviewed:** the whole code was checked line by line in many rounds, over 100 bugs are fixed, and the tests grew from 215 to 250
- **Safer with administrator rights:** tasks travel over a connection only elevated programs can reach; Gimbo never writes or deletes through links in its folders, and schedule, autostart and resume only start a Gimbo file in “Program Files”
- **Portable version without schedule:** schedule, start with Windows and resume after a restart now need the setup, because other programs could swap the portable EXE. If you used the portable version that way, you see a notice after the update and should install the setup
- **Large, old files stay at the back:** closing gaps, defragmenting and boot optimization no longer pull them forward, so the next optimization does not have to push them back again
- **One measure for fragmentation:** automation, recommendation, history, forecast and reports now only count what can be fixed; excluded, locked and compressed files no longer trigger maintenance
- **Command line with `--exit` for your own tasks:** no more questions; when in doubt the drive is left alone and Gimbo says so in a notification

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-30.svg" alt="30 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Stop all” and closing did not reliably stop waiting maintenance and later tasks |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Scheduled starts and tasks that arrived during a restart or update were lost |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A cancelled shutdown could leave Gimbo without icon or window |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Night maintenance worked from an analysis days old when the window had been left open |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If a drive's analysis failed, it was skipped silently or maintained from an old state |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A drive that could not be read was not reported when other drives ran |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “All drives” turned into a fixed list as soon as a USB stick was unchecked |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Gimbo did not notice when the schedule's Windows task was missing |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Resume after a restart could continue on another drive with the same letter or stay pending forever |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Closing gaps pulled large, old files from the end to the front, and the next optimization pushed them back |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Exclusions and fast folders without a drive letter or with a trailing “\” did not apply |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Patterns such as *.bak also matched folders and so excluded all their contents |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Optimizing split some files twice, and the follow-up pass counted them twice |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A deleted or changed file counted as locked for the rest of the run |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | On a write-protected drive the run waited again on every file |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Boot optimization mixed up the load order when a file was already in front |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A heavily scattered MFT could not be read completely |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Windows analysis of blocked drives was only understood in German and English |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A program without admin rights could make Gimbo overwrite or delete files elsewhere through links in its folders |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A program without admin rights could pose as the running Gimbo and accept tasks |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Without questions (command line with --exit) closing gaps started despite restore points |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Restore accepted broken or foreign history files, and the program then crashed |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Backup silently saved an old state when the current settings could not be saved |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Uninstalling left paused runs and update leftovers behind |
| <picture><img src="https://img.shields.io/badge/Health-14B8A6?style=flat-square" alt="Health"></picture> | Temperature and wear were colored by different limits on the drive page than in the SMART window |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | The reports folder grew without end; Gimbo now clears old automatically saved drive reports |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Foreign HTML files in the reports folder showed up in the report list |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | “All fine” also appeared above the automation threshold |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Stopping an analysis during maintenance reported “All fine” |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Switches and fields in the settings had no name for screen readers |

</details>

## 2.3.4

- **Update and schedule without files in the temp folder:** the winget update and registering schedule, autostart and resume no longer use files that other programs without admin rights could change
- **Tasks only from Gimbo itself:** forwarded tasks (command line, Explorer) are only accepted when a program with admin rights created them

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-13.svg" alt="13 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A scheduled start or task arriving during a restart could still be lost in its last seconds |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If the schedule fired during an update restart, Gimbo closed after maintenance and vanished from the notification area |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A run resumed at start got in the way of scheduled maintenance; a question then waited for an answer at night |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If the analysis at start took over 5 minutes, the large disk was left out of scheduled maintenance |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | If a file could not be overwritten during a restore, a half-restored state remained without notice |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | On drives with a blocked allocation query (e.g. Xbox games), joining the MFT failed again and again with “please analyze again” |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | After changed exclusions the window froze for a few seconds when a run started on large drives |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Partitions of the same disk were analyzed at the same time and took longer together |
| <picture><img src="https://img.shields.io/badge/Health-14B8A6?style=flat-square" alt="Health"></picture> | An NVMe SSD with spare exactly at the threshold (often 0 % / 0 %) counted as critical and was no longer maintained |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The “Pause while the PC is in use” switch in the tray and on the Schedule page showed different states |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | After changed drive rules the recommendation stayed outdated until the page was switched |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The map legend only worked with the mouse, icon buttons had no name for screen readers |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The map kept redrawing the whole picture during a run, even with the window minimized |

</details>

## 2.3.3

- **Safer restore:** a backup is checked the way Gimbo reads it at start; a damaged history inside no longer blocks the restore, and a restore left waiting never later overwrites newer settings or history
- **Report window without scripts:** foreign HTML files in the reports folder cannot run anything inside the program or open websites

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-10.svg" alt="10 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | After a restore, Gimbo resumed runs that were in progress when the backup was made |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A scheduled start or an Explorer task arriving during a restart (language, restore, update) was lost |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Next run” stayed empty on Windows in languages other than German and English |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | If a virus scanner briefly held a history file, the newest history entry was lost |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Files deleted between analysis and run (e.g. recycle bin emptied) counted as locked and their space stayed in use |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | On drives with millions of files the window briefly froze when “Closing gaps” began |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | With a full disk up to 99 empty report files were created instead of an error message |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | A report whose window was closed while still loading opened in the browser anyway |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | If the report window failed once, all further reports opened only in the browser until restart |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Underscores in file and folder names were missing in the drive map's click menu |

</details>

## 2.3.2

- **Light theme with more contrast:** text clearly darker, cards solid white with a clear border, visible dividers, selected drive and figures on a grey background
- Free space on the drive map stands out better from the map background in the light theme
- Sharper small text in all windows

## 2.3.1

- The update to 2.3.0 failed (“not the expected version”) because the program still reported itself as 2.2.3; 2.3.1 contains everything new in 2.3.0

## 2.3.0

- **Back up and restore settings** under *Settings → Advanced → Data*: settings, schedule, drive rules and history in one file, for example for a new PC; on restore Gimbo restarts and takes everything over
- **Reports in a window of their own** inside Gimbo: search with hit counter, zoom, print and PDF; can be switched off on the Reports page, then they open in the browser as before
- Reports are now kept with the other data under `%APPDATA%\GimboDefragger\reports`; existing reports from “Documents” move over by themselves the first time the Reports page opens

## 2.2.3

- After an update, the Start menu and pinned taskbar icons show the new icon right away instead of the old one cached by Windows

## 2.2.2

- New app icon in gold with a large cluster map: now easy to tell apart from the other Gimbo apps at a glance (each app has its own colour and motif)
- A separate, pixel-exact small version without the “G” for the taskbar and notification area, so the icon stays clearly recognizable even at 16 pixels
- README banner in the new colours

## 2.2.1

- Setup fixed: “Launch Gimbo Defragger” at the end of the installation failed because the program was started without administrator rights; it now starts right away

## 2.2.0

- New main download: a **setup** that installs Gimbo Defragger to “Program Files”, with a Start menu entry, an optional desktop icon and an entry under “Apps” for removal
- The **portable version** stays: the same ZIP as before, unzip and run, no installation
- **winget** now installs the setup (`winget install Hiarni.GimboDefragger`); `gimbo-defragger` keeps working via Win+R after installing
- **Uninstalling** cleans up: a running Gimbo stops its runs safely, the schedule, autostart and Explorer menu are removed, and Windows' own drive optimization is turned back on; settings and history are kept for later
- An update from within the app also records the new version under “Apps”, so Windows and winget see the right version

## 2.1.5

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-24.svg" alt="24 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | An “After” choice (e.g. shut down) stayed set invisibly after a cancelled start and later applied to the nightly maintenance |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If Gimbo was closed or Windows shut down while automation was still analyzing, maintenance still counted as done and paused for the whole period |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A forgotten “Dry run” tick also made the schedule and idle maintenance only plan instead of maintain; dry run now applies to manual runs only |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A USB drive that was unplugged at the moment silently dropped out when changing the automation drive selection |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Shutting down after a run did not wait while another maintenance was still being prepared |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Cancelling an unrelated analysis prevented the chosen “After” action of the running batch |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Maintain automatically now” silently did nothing during a run; it now shows a notice |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | On Windows in other languages (e.g. French) disabled tasks of other defragmenters and of Windows were shown as on |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | For drives not analyzed yet the restore point question before “Close gaps” was missing |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | If Windows had written into the chosen gap since the analysis, the file stayed fragmented instead of using another gap |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Files were treated as locked when NTFS was still holding back space that had just been freed, and were left alone for the whole run |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | TRIM and the Windows optimizer now read the error output at the same time, so defrag.exe cannot get stuck |
| <picture><img src="https://img.shields.io/badge/Health-14B8A6?style=flat-square" alt="Health"></picture> | Seagate drives above 55–60 °C were rated “critical” because their temperature value fell below the vendor threshold; this now counts as heat and maintenance is only postponed |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A start while Gimbo was closing (Start menu, schedule) was lost and the window flashed briefly; Gimbo now starts again afterwards |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The automatic update brought the window to the front after restarting although it was hidden in the notification area |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A maximized window did not come back maximized when Gimbo was closed while minimized |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | After-action “Hibernate”: a failure could count as success, so the hint about hibernation being off was missing |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Double-clicking the bin in the report list also opened and deleted the next report |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | “Select all” cleared everything instead of selecting everything when only some drives were ticked |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The “All SMART values” and “Licenses” windows now close with Esc |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | After plugging in another drive, name and free space in the drive list partly showed the old state |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | The runs report counted stopped TRIM runs as completed ones |
| <picture><img src="https://img.shields.io/badge/Texts-64748B?style=flat-square" alt="Texts"></picture> | The forecast called falling fragmentation “stays practically the same” instead of “is rather going down” |
| <picture><img src="https://img.shields.io/badge/Texts-64748B?style=flat-square" alt="Texts"></picture> | The Windows optimizer hint pointed “below” to idle maintenance, which is above |

</details>

## 2.1.4

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-10.svg" alt="10 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If idle maintenance could not run (drive too warm, none connected, not readable), it still counted: with “weekly” or “monthly” maintenance then paused for the whole period. Now it tries again after two hours |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | The hint about the Windows drive optimizer promised TRIM for SSDs even when “Maintain SSDs with TRIM” was off |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “At most” for idle maintenance now explains that automatic runs started by hand count too |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Group boxes showed a double line when the first row was hidden, and an empty frame when all rows were hidden |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Greyed-out options did not show their detailed explanation (ⓘ), exactly where it says why the option is off |
| <picture><img src="https://img.shields.io/badge/Drive_map-10B981?style=flat-square" alt="Drive map"></picture> | Highlighting “Free” or “MFT reserve” in the legend turned the whole map grey instead of showing the space |
| <picture><img src="https://img.shields.io/badge/Drive_map-10B981?style=flat-square" alt="Drive map"></picture> | With a pinned legend entry the dimmed cells kept their old state during a run |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | In the history a filter without matches suggested running a first optimization; now it suggests changing the filter or period |
| <picture><img src="https://img.shields.io/badge/Texts-64748B?style=flat-square" alt="Texts"></picture> | The message when changing it during a run said “Large files from” instead of “Large from” |
| <picture><img src="https://img.shields.io/badge/Texts-64748B?style=flat-square" alt="Texts"></picture> | References to the settings (“Rules” dialog, schedule) now name the tab the option is on |

</details>

## 2.1.3

- The “Rules for this drive” dialog in the same calm style as the settings: one box with dividers and grey icons

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Settings opened on the last used tab after a restart instead of on “General” |

</details>

## 2.1.1

- New “Original size” button under *Settings → General → Startup and window*: puts the window back to 1320 × 860, centred on the screen it is on, also from the maximized state

## 2.1.0

- Settings tidied up: five tabs (General, Optimize, Safety, Advanced, About), Gimbo remembers the last one you opened
- Options sit in calm group boxes with one short sentence each; the detailed explanation appears when the mouse is over the row (small ⓘ)
- Dependent options are indented and greyed out while their switch is off; “Fast folders” and “Never move” are collapsed and show the count
- Schedule and automation in the same style
- All pages grow only up to a maximum width and stay centred on large and widescreen monitors, as in Gimbo Backup

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | On wide monitors Drives, History, Reports and Settings stretched across the whole window, switches sat far away from their text |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | In the MFT reserve choice “about 200 MB (default)” was cut off |

</details>

## 2.0.2

- Idle maintenance optionally at most once a day, a week or a month, counted from the last automatic run
- The history shows whether an automatic run came from the schedule or from idle maintenance, as does “Last automatic run” under Schedule
- If automation optimizes an HDD below the set fragmentation because its free space is heavily scattered, the history and the result name that reason

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Idle maintenance ran every day right after midnight even when the schedule was set to monthly; the description did not say that it runs in addition to the schedule |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The description of “Optimize HDDs from” did not mention that an HDD with heavily scattered free space is optimized too |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | The history did not show whether an automatic run came from the schedule or from idle maintenance |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | An HDD with 0% fragmentation was optimized automatically without the history or the result naming the reason |

</details>

## 2.0.1

- The switch for the Windows drive optimizer is now only under Schedule, shows “running” or “turned off” and explains, matching Gimbo's automation, who is maintaining your drives
- New warning when, after turning Windows off, no drive is maintained automatically any more or SSDs no longer get regular TRIM
- All descriptions under Settings and Schedule rewritten: first what the option does, in plain words instead of technical terms

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-6.svg" alt="6 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The note on the Windows drive optimizer promised that Gimbo takes over even when Gimbo's own schedule and idle maintenance were off; then nobody maintained the drives |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The switch for the Windows drive optimizer appeared twice, under Schedule and under Settings, each with a different text |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | For other defragmenters it was unclear whether the switch on meant “may run” or “turn off” |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | The explanation of the MFT reserve only appeared after changing the value |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Some options had no description at all, such as “Large files from” and “Rarely used after” |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | “Analyse all drives at startup” only described what happens when the option is off |

</details>

## 2.0.0

- New, clearer map colours: “Optimized” now stands apart from “Large files”, plus an optional colour-blind friendly palette under Settings
- Legend grouped into files, system and free space: pointing at an entry highlights that kind in the map, a click keeps the highlight
- Header with an overview: drives with health warnings in one click and the next scheduled run, which leads straight to the schedule
- Result shown as a clear bar with fragmentation before → after, files, duration and skipped items, with a button to close it
- Tidier drive list: health dot on the drive icon, used space as text, “Analyse all” without a selection and “Maintain selected (n)” only with one
- Tidier right column: health right below the recommendation, restore points as a short line with details on hover, easier to read tiles and “More actions”
- History with columns for fragmentation before → after, moved, duration and note, plus filters by kind (All, Automatic, Problems) and drive

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-9.svg" alt="9 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | “Optimized” and “Large files” had almost the same colour in the map and were hard to tell apart |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The legend was a long, unordered list with no link to the map |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The number tiles had little contrast in light mode, and high fragmentation did not stand out there |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The result of a run was one long sentence and could not be dismissed until the next run |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | The hint below the drive list was always shown, even with nothing selected |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | Without a selection there was no quick way to analyse all drives at once |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | A drive's health was only visible after scrolling down the right column |
| <picture><img src="https://img.shields.io/badge/Restore_points-0EA5E9?style=flat-square" alt="Restore points"></picture> | The restore points note took up a lot of space as a long box, it is now a short line with details on hover |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | In the history all details of a run were one long text and problems were hard to find |

</details>

## 1.2.0

- Schedule protected: Gimbo only maintains on schedule when a run is really due according to the settings, and re-registers an outdated Windows task (other frequency, time or program path) on its own
- New option under Schedule: automation can also maintain drives with health warnings instead of skipping them every time; critical drives are always excluded
- History with a choosable time range (7, 30, 90, 365 days or all runs) and optionally deleted automatically after a set number of days
- Lighter in the background: in the tray Gimbo ticks only rarely, the map only redraws on changes, and memory is handed back to Windows
- Thorough review of every part with many fixes, among them resuming interrupted runs, the afterwards action and optimizing SSDs
- Under “About and legal” a new card leads straight to the project on GitHub

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-141.svg" alt="141 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Heavily split files are moved in a few large steps instead of piece by piece, which is much faster and writes less file system metadata |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | If a large file is only missing a small piece, just that piece is placed next to it instead of rewriting the whole file |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | If Windows writes into a free gap during a run, only the part really in use counts as taken, not the whole gap |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | If a file is meant to go into space that was just freed, Gimbo waits briefly instead of skipping it as locked for the whole run |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Files deleted during a run no longer count as locked, and their space is used again right away |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | A file that was only briefly in use is tried again on the next run and no longer skipped for good |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | A drive waiting for the disk can be taken out of the queue on its own with Stop, without cancelling all runs |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Single files on a locked drive are reported as “Not possible” instead of “Stopped” |
| <picture><img src="https://img.shields.io/badge/Defragmentation-3B82F6?style=flat-square" alt="Defragmentation"></picture> | Network paths without a drive letter are clearly reported as “path without a drive” |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | On an SSD without TRIM (e.g. in a USB enclosure), “Optimize” asks first and only joins heavily split files instead of rearranging it like a hard disk |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | Large, rarely used files are written only once, straight to the end, instead of first to the front and then to the back |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | “Close gaps” works again with “Large files to the end”, also finds room further forward for files that make way, and the free space ends up in one piece |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | Closing gaps and moving to the front move less: no move for almost no gain, and among equal-sized files the rearmost one moves |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | On FAT/exFAT sticks, system files and boot loaders (e.g. ldlinux.sys from Rufus) stay in place, so boot sticks still start afterwards |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | When reading via folders, the contents of “System Volume Information” are no longer moved either (e.g. BitLocker To Go) |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | If Windows refuses to move the MFT, the MFT reserve stays protected and later runs put no files into it |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | When Optimize starts with an analysis, the drive stays busy throughout: no double start, and Stop always reaches the run |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | A dry run no longer changes the shown fragmentation, the remembered state or the history |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | TRIM starts right away without reading the whole SSD first, and a stopped TRIM shows “TRIM cancelled” instead of “not possible” |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | The progress of TRIM and the Windows optimization no longer jumps to wrong values and shows 100 % while Windows measures the result |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | The analysis after the Windows optimization can be stopped, a successful run no longer counts as an error, and failures show the reason in the history |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | A dry run on a drive locked by Windows no longer changes anything |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | After a Windows optimization without a new measurement the fragmentation shows as unknown instead of the old value |
| <picture><img src="https://img.shields.io/badge/Optimization-8B5CF6?style=flat-square" alt="Optimization"></picture> | If the MFT changed since the analysis, it no longer wrongly says Windows forbids moving it |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Analysis and “Defragment with Gimbo” from Explorer are faster on large drives, and the window no longer freezes |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | An analysis can be cancelled with Stop and “Stop all”, even on large exFAT and USB drives |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Analysing large drives needs less memory, and the statistics during a run no longer slow down the interface and moving |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | “Check drive” recognises file system errors in German output and on FAT/exFAT sticks too, and the reason shows the finding instead of the sector statistics |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Files with many hard links show their long name instead of the DOS short name, so exclusions and boot files match again |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | If the MFT cannot be read due to a read error, a note explains the slower reading and suggests “Check drive” |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | Free space fragmentation no longer counts the MFT reserve, so it no longer triggers needless runs |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | The forecast right after optimizing uses the last cycle and no longer underestimates growth |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | An analysis can now also be stopped directly at the drive |
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | The “Analysis cancelled” note disappears after the next successful analysis |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The afterwards choice in the toolbar and tray applies to the current run, the setting to scheduled runs, and what it shows is what happens |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | After-run actions such as shutdown no longer fire after idle runs, resumed runs, single files, checks, TRIM or “Stop all” |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Sleep, hibernate or shutdown after a run is skipped while the PC is in use or a program runs full screen |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | If sleep, hibernate or shutdown fails, a notice gives the right reason |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Interrupted runs continue after a restart without asking again, even if the drive is still being analysed or missing at startup; skipped drives are reported |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Settings are written straight to disk, so an interrupted run reliably continues even after a power cut |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Runs that still finished normally while closing no longer run again after a restart |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The “Resume” task no longer stays in Task Scheduler after very short runs and is no longer left half-created when Gimbo closes |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | While a confirmation dialog is open, idle automation no longer starts in between, and resume data is no longer lost |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | “Stop all” and exiting also work during preparation (preliminary analysis, boot layout): no run starts and no further drive is scanned afterwards |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Excluded, locked or compressed files no longer trigger an automatic run at every scheduled time |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Automatic maintenance respects “spare restore points”, no longer scans SSDs needlessly and starts no pointless optimization because of scattered free space |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | “Resume” and “Resume all” lift an automatic pause (PC in use, battery) for good instead of pausing again after a second |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Turning off “pause on PC use” or “pause on battery” resumes paused runs immediately |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Paused runs no longer keep the PC awake, so on battery it can go to sleep again |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Explicitly ticked external and removable drives are maintained, even when all drives are ticked |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | If none of the selected drives is present, it says “No maintenance possible” instead of “All fine · 0 drives”, and deselecting all drives shows a hint |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The schedule page always shows the next and last automatic run up to date, and both Windows drive optimizer switches show the same state |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | A typed time is now applied on Enter or when the window is closed, not only when leaving the field |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Pause on battery or PC use now also applies to runs that are still preparing or start later |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | Interrupted runs only resume on the same drive, not on another one with the same letter |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | A run waiting to resume is no longer lost when it could not start |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | With unreadable settings the scheduled Windows task is kept and still maintains |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | A scheduled run skipped only because a drive was too warm no longer counts as done |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The schedule is no longer blocked after the clock was set ahead and back again |
| <picture><img src="https://img.shields.io/badge/Automation-14B8A6?style=flat-square" alt="Automation"></picture> | The scheduled task and its check read the time the same way, invalid weekdays are cleaned up |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | If a drive is unplugged during a run or analysis, it ends cleanly with an error instead of “done”, and no file is wrongly marked as locked |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | A disconnected drive no longer stays in the list as a ghost, and when plugged back in the interrupted run continues on its own without stale data |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | On Xbox game drives a file that cannot be moved no longer costs waiting time or free gaps; it is recognised as locked |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | Locked drives (e.g. Xbox) without a value from Windows show “fragmentation unknown” instead of 0 %, also in the history and the Windows optimization before/after |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | SUBST drives no longer show up as separate drives, and a drive with several letters is listed only once |
| <picture><img src="https://img.shields.io/badge/Drives-F59E0B?style=flat-square" alt="Drives"></picture> | After “Reload drives” or unplugging a ticked drive, “N selected”, the Maintain button and the header checkbox are correct again |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | SMART values are read fresh before every run; a temporarily warm drive no longer counts as damaged, and maintenance only waits while it is too warm |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | Temperature and wear come directly from the drive instead of being overridden by zero values from Windows |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | “Data written” is now correct for Intel and Samsung SSDs, and wear is shown for SandForce SSDs too |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | Crucial and Intel SSDs are no longer flagged because of attribute 183 (SATA downshifts) |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | An NVMe SSD's critical warning is explained in plain words, and a temperature-only warning no longer counts as critical |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | Rising defect counters are reported even after an incomplete reading; identical drives without a serial number no longer mix their history or give false warnings |
| <picture><img src="https://img.shields.io/badge/Health-EF4444?style=flat-square" alt="Health"></picture> | The “All SMART values” button no longer lingers from the previous drive while SMART is still being read |
| <picture><img src="https://img.shields.io/badge/Restore_points-0EA5E9?style=flat-square" alt="Restore points"></picture> | The growth estimate before “Close gaps”, “Boot files to the front” and when optimizing an SSD counts only what is really moved |
| <picture><img src="https://img.shields.io/badge/Restore_points-0EA5E9?style=flat-square" alt="Restore points"></picture> | Restore points are also protected when the disk type is unknown (RAID, storage pools) or the points cannot be queried |
| <picture><img src="https://img.shields.io/badge/Restore_points-0EA5E9?style=flat-square" alt="Restore points"></picture> | If Windows deleted older points because of the run, the result no longer says “barely grew” but that the storage is at its limit |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | An unknown value, e.g. after going back to an older version, no longer resets everything; exclusions, per-drive rules and the schedule are kept |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | An unreadable settings file is kept as a copy, the good backup is preserved, and Gimbo says whether settings were reset or restored from the backup |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | If another program briefly locks the settings file, Gimbo reads it again instead of resetting it |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Hand-edited settings with a trailing comma, comments or empty lists are read instead of causing an error at start |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Exclusions and fast folders are saved even during a run and apply to the next run, also after a cancelled analysis and without rescanning |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Exclusions and fast folders ending in “\” or “/” (e.g. “D:\VMs\”) are saved in a uniform form and apply to everything below them |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Changed drive rules also apply to runs already waiting, without rescanning the drive |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | “Large files from” takes effect immediately on the map, legend and next optimization |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | The MFT reserve is read correctly, including two-digit values, and shows the actual size (about 200 to 800 MB) instead of percentages |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | The schedule and settings pages no longer freeze when opened, when clicking weekdays or when changing the MFT reserve or Windows optimization |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | A disabled foreign defrag service gets its previous start type back when re-enabled, even after a restart |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | The Explorer menu switch turns off again if Windows refuses the entry |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Number fields show the value that actually applies after saving when an invalid value was limited |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | Text fields are applied and saved when switching to another window too, multi-line ones included |
| <picture><img src="https://img.shields.io/badge/Settings-0EA5E9?style=flat-square" alt="Settings"></picture> | A settings file that was only locked at startup is backed up before being overwritten |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Time left is only estimated once the run is really progressing; long times are shown as days and hours, and a later end with the weekday or date |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Waiting drives no longer show speed and time left from the previous run and no longer count as 100 % |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The progress bar no longer jumps during Optimize, and it keeps moving while large files are being moved |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The result counts each file once, shows skipped files and what was done after stopping, and says “1 file” instead of “1 files”, also in the history |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | For chosen files, the note gives the real reason (NTFS-compressed, locked, excluded or system file) instead of a blanket “locked or excluded” |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Rating and recommendation are based on the fragmentation a run can fix and respect per-drive rules and gentle mode; the rest is shown separately |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The restore point note and the recommendation update immediately after settings change |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The threshold line in the fragmentation chart and the forecast follow the automatic threshold right away |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The map stays accurate after outside changes and no longer shows too little free space |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The block tooltip only searches once the mouse rests briefly, and empty blocks trigger no search; the interface no longer stutters and runs are not slowed down |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The map tooltip reliably follows the mouse and shows the right block |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The map click menu marks boot loader files as not movable |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The block map adapts when the window is moved to a screen with different scaling instead of being drawn too large or too small |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Changing block size or style rebuilds the map only once or not at all, so it is faster |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | With “Like Windows”, the map and legend follow a switch between light and dark |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | With several parallel runs the interface stutters less because unselected drives are recalculated less often |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Restarting after an update or language change keeps the current window position and size |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | On laptops with 125–175 % scaling the window fits the screen and the title bar stays reachable |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The bar with “Stop all” disappears right after a run ends |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The tooltip of “More …” lists exactly the actions in the menu |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | A changed large-file limit recolors the map right away |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | Pause/Resume in the menu shows and does the same as in the window and is disabled for TRIM, which cannot be paused |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | The card shows “Paused · on battery” and that it continues on mains power, instead of a stale “PC in use” |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | If the tray icon disappears (Explorer crashed), the window appears minimized in the taskbar so runs stay reachable |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | The tray icon tooltip shows progress in percent and the number of drives |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | The tray icon stays sharp after changing the display scaling |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | The menu item is now called “Maintain automatically now” and says that only the chosen drives are maintained |
| <picture><img src="https://img.shields.io/badge/Tray-E5A00D?style=flat-square" alt="Tray"></picture> | The tray shows the last run regardless of the period chosen in the history |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | An update can no longer be started twice and no longer wrongly reports “Update failed” |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | If the restart after an update is declined, the running version stays intact and the update is offered again later |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The update check no longer hangs for minutes, and errors while checking or downloading (request limit, no connection, no response) show a clear message |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A still locked old version no longer blocks further updates |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Automatic updates no longer restart Gimbo while a scheduled run is starting |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Startup no longer waits for Task Scheduler; autostart and the Explorer menu are set up in the background |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Exiting or restarting during an analysis asks first, and the window disappears at once instead of hanging for up to 10 s |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | --files and tasks with relative paths such as “spiel.bin” or “.\Folder” hit the right place, even when Gimbo is already running |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Command-line errors and messages appear in the chosen language instead of the Windows language |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Hanging Windows tools (Task Scheduler, fsutil, sc) are stopped after a time limit, and the message about it is shown in English too |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Messages from Windows tools and the Windows drive optimizer show the right characters on Windows in other languages too |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | If the restart for an update fails, paused runs continue right away |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Command line: “--files D:” means the whole drive |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | Run, fragmentation and SMART history survive power failures: there is a backup copy, and damaged files are set aside instead of overwritten |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | Entries from a newer version are no longer lost after a downgrade |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | “Clear history” also removes damaged copies that were set aside |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | Drive checks no longer distort the fragmentation figures in the run report and history, and the notification no longer shows “0 % → 0 %” |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | The per-drive fragmentation column in the report only counts runs with a known starting value |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | Reports show the last known state or “not analysed” for drives not analysed yet instead of a false all-clear |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | “All runs” can be selected in the run report again and no longer jumps back to “Today” |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | Check results and fixed notes in the history appear in the chosen language |
| <picture><img src="https://img.shields.io/badge/History_and_reports-64748B?style=flat-square" alt="History and reports"></picture> | History and notification no longer show “x % → x %” for a Windows optimization without a measurement |

</details>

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
