<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Changelog

**Everything new in Gimbo Defragger, latest version first.**

[Download](../../releases) · [README](README.en.md)

</div>

## 3.27.0

- **New “Warm” theme:** light background in linen and brown, for all windows, the drive map, notices, the notification area and the report window
- **Choose the theme:** Automatic, Light, Warm or Dark; “Automatic” used to be “Like Windows”

## 3.26.0

- **New interface:** In the style of Gimbo Bench, dark and light, including tray, notifications, dialogs and reports
- **Sidebar your way:** With labels or icons only, by a button in the sidebar or in the settings
- **Tray:** The card shows running drives with progress and has buttons, the icon shows progress as a ring
- **History and updates:** Four key figures above the history; Gimbo installs updates itself, just tells you, or leaves them entirely to you

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-62.svg" alt="62 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | More protection against other programs planting folders or the browser of the report window |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Large files are no longer left in two pieces after “Close gaps” when another program gets in the way |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Defragmenting counts deleted and already joined files correctly |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Chosen small and Windows-packed files get an honest message |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A file system error after a pause stops the run, and what was moved is in the history |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Freshly freed space is avoided better until Windows releases it |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | The boot file estimate is right, broken time stamps no longer abort reading |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Exclusions and chosen files also work for files with several names (hard links) |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Optimizing again no longer moves the same files on an unchanged drive (except nearly full drives, 90 % and above) |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Close gaps”: the bar no longer fills up too early and also counts files from the end of the drive |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Two Windows accounts no longer optimize the same drive at once; the second one waits |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | A completely worn-out SSD is no longer shown as healthy |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | Crucial MX500: no more false alarm over a single “pending sector” |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | WD and SanDisk SSDs no longer always show 0 % wear |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | No more false SMART warnings on some Seagate, SK hynix and OCZ drives, NVMe warnings name their reason |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | Check drive: tells you when Windows fixed small errors right away and names the right repair command for exFAT |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | File system errors fixed by Windows right away also appear in the history |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Shut down afterwards” no longer kicks in right after the PC has woken up |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If an action afterwards (e.g. shut down) is still waiting after a run, it stays visible and can be cancelled with “Nothing” |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | After maintenance made up because of heat, Gimbo exits by itself again |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | The PC no longer falls asleep while “Shut down afterwards” waits for a drive to cool down |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If another Windows account is open and not locked, Gimbo does not switch the PC off and starts no idle maintenance |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Idle maintenance does not start while an after-run action waits for quiet |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If you click Analyse right before maintenance, it waits for the analysis instead of skipping the drive |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Afterwards: a new choice also applies while a shutdown is already waiting, also from the tray |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | An unplugged USB drive stays selected for automation |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Maintenance postponed due to heat is caught up even after a brief unplug |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Stop all” also applies to interrupted runs still waiting |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Pause all” also covers drives still being prepared and is not lifted by battery or usage pauses |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Schedule: tasks of a deleted account are replaced, and Gimbo tells you when a task would never run under the wrong account |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Stop all” also applies to maintenance postponed due to heat |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A briefly disconnected drive is still maintained instead of silently dropping out |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A schedule task disabled or changed in Windows is noticed and registered again |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If “resume after restart” cannot be set up, Gimbo says so |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Resume after restart: a drive that is busy at the start still gets its turn in the same session |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | If the restart after a nightly update fails, you get a notification instead of a waiting window |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | The update search also runs when Gimbo stays open for days |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | The new version notice disappears after the update |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | If the server does not answer at all, the update download gives up after a short time and tries again instead of waiting up to 15 minutes |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | After a power cut during an update, the new version is completely on disk |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Reinstalling after an interrupted update is no longer disturbed by leftovers |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Fragmented SSDs are no longer shown in red in the report although all is fine |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Night reports saved later are opened too |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | The drive report keeps the chosen drive after rereading the drives |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | A failed automatic run lists what was already moved in the history, even with dry run ticked |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Overall report: “all healthy” only appears when health values exist |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | If the chosen reports folder cannot be used, Gimbo says so once instead of silently using the default folder |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Exiting waits for a report that still has to go to a sleeping network drive |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | “1 file” instead of “1 files” in the map |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Closing the window without the tray icon quits Gimbo cleanly instead of leaving it hanging invisibly |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Map: the block tooltip no longer shows wrong details after switching drives |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Dry run and block size are saved right away |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Uninstalling also closes Gimbo in a second signed-in Windows account and leaves no files behind |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Command line with --exit: exit code 1 if a task was not or not fully possible |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Taskbar: no second button next to the pinned icon; older pinned icons are adjusted |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Maximised window: an automatically hidden taskbar appears again at the screen edge |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | History: all columns stay visible in narrow windows |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The tray card fits on the screen even with many drives |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Drives locked by Windows (e.g. Xbox games): the note in the map is fully readable |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Ctrl+click on the selected drive no longer clears the selection |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | After renaming a drive, the page title shows the new name too |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Schedule: an underscore in the drive name stays visible |

</details>

## 3.25.1

- **Protected start:** Schedule, autostart, Start menu and uninstalling go through a small starter that removes injected .NET variables
- **Large files like Windows:** Pieces of 64 MB and more stay put, a grown VM file is no longer rewritten in full
- **Too warm? Later:** If a hard drive is too warm at the scheduled time, Gimbo makes up the maintenance after 45 minutes
- **Shutdown without force:** Other programs no longer lose unsaved data, and updates also arrive for schedule-only starts

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-148.svg" alt="148 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | User environment variables can no longer redirect the report window's browser, which runs with admin rights |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A program without admin rights can no longer redirect Gimbo's file access in the user profile to system files through a junction |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Uninstalling no longer deletes a data folder that another program created beforehand (the deletion with admin rights could be redirected there) |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Schedule and autostart no longer accept a folder in “Program Files” that all users may change |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | The portable version only registers the installed Gimbo EXE for autostart, schedule and resume, never a program that another program wrote into a task |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | The update package can no longer be swapped between verification and extraction |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A planted report can no longer open the browser on its own |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A portable version copied to “Program Files” no longer gets tasks with administrator rights (it loads program parts from the temp folder) |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A portable version unpacked over the installation no longer gets tasks with administrator rights (it loads its program parts from the temp folder) |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Windows 10 lacks a Windows protection; scheduled, autostart and resume tasks with administrator rights are no longer created there, Gimbo says why |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Schedule, autostart and resume start Gimbo through a small starter, so other programs can no longer abuse .NET environment variables to act with administrator rights |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A custom report folder in a location only administrators can write to is no longer used |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Dropping files onto the window removed (programs without admin rights could crash Gimbo through it); single files still work from the Explorer context menu |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Starts from the Start menu, desktop, Win+R, Explorer menu and Gimbo's own restart now also go through the starter that removes the user's .NET variables |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | After an in-app update, Start menu, desktop and Win+R also start through the protected starter |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | If Windows wants to repair the drive (after a crash), Gimbo moves nothing and says how to repair it; clusters used by files never count as free |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | After an in-app update, uninstalling also goes through the starter (without the user's .NET variables) |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | Uninstalling also removes the Explorer entry for other signed-in accounts |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | If Windows notices file system errors during a run, Gimbo stops moving files right away |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | On Windows 10, the protection against planted links can no longer be bypassed through a redirected user folder |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | After a small file is deleted, “Close gaps” no longer rewrites big files just to fill a few KB of gap |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Defragment with Gimbo” with very many selected files starts without a long wait |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Boot files to the front” moves all boot files forward, even when one of them was split further back |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Large files to the end” also works on older HDDs where ordinary files already sit up to the end |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Defragmenting puts split large old files straight at the end instead of joining them at the front; a later optimize no longer writes them again |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A single optimize run moves all large old files to the end, including those that only find room after closing gaps |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | After deleting a small file, Optimize no longer rewrites dozens of MB by moving the files behind it back and forth |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | If old large files make up just over 60 % of a drive, Optimize no longer pulls them to the front (and later back again) |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A large file at the end of the drive (e.g. a VM) that was changed once no longer moves to the front and back again weeks later |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A large file with a small remainder elsewhere (e.g. a grown VM disk) is no longer rewritten whole and no longer triggers maintenance |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | The optimize progress bar no longer sits at 96–98 % for a long time and no longer goes backwards |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Large files in large pieces are no longer rewritten whole, and nightly maintenance no longer runs every night without effect because of them |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | If another program took space since the analysis, the following files no longer fail one after another because of it |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | On very large hard disks (from about 20 TB) the optimize progress bar is right again |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Boot optimization no longer moves the same boot files again on a second run without changes |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Close gaps” gives the restore point growth as an approximate value instead of an upper limit that did not always hold |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Progress for “close gaps” no longer jumps from about 60 % to 100 % at the end |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Large files from fast folders come to the front in the same Optimize run, the next run no longer rewrites them |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Optimize no longer writes large old files twice in one run (less writing on full drives) |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A bad spot in free space no longer leaves every file headed there marked as locked |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Syslinux boot loader (ldlinux.sys) stays put in subfolders too, so the stick still boots |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | The number of files and folders is now right, small and empty files count too |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | If a USB stick is pulled during analysis, Gimbo says so instead of showing an incomplete result |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Gimbo never moves anything onto space used by an extra data stream of a file, even if the allocation map is wrong after a crash |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Files” now really counts the small files stored entirely in the MFT |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | If Gimbo stops mid-file because of file system errors, the map and free space are still correct |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | After a crash with a damaged allocation table, Gimbo no longer writes into the piece list of heavily fragmented files or into named streams |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | A heavily fragmented huge file on a nearly full drive no longer spends minutes recalculating without progress |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | Healthy Crucial and Intel SSDs are no longer marked “Needs attention” because of vendor-specific SMART values |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | NVMe SSDs in USB enclosures without health data no longer show a false spare warning |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | If a failing drive does not answer before a run, its known warning still applies and maintenance does not write to it unasked |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | The notice about worse SMART values no longer promises a prompt when “Check health” is off |
| <picture><img src="https://img.shields.io/badge/Drive_health-EF4444?style=flat-square" alt="Drive health"></picture> | A kept drive warning takes the new temperature and no longer sticks on drives without SMART values |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Shut down afterwards” (or sleep) no longer gets skipped after short runs or when chosen during the run |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Interrupted runs now continue after a restart even when a scheduled maintenance or your own task starts first at logon |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | An after-run action chosen during a run (e.g. shut down) waits for quiet as long as intended again instead of only 2 minutes |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Close the program afterwards” no longer closes Gimbo while a dialog is open (e.g. rules); the input stays and a notice says so |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Turning off “Start with Windows” during a run no longer loses continuing after a restart |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Turning off autostart or the schedule reports an error when Task Scheduler does not respond instead of silently leaving the task in place |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Opening a page while maintenance is still analyzing no longer leaves a needless “Resume” task behind |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If the schedule fires while Gimbo only runs to resume, the maintenance no longer gets dropped silently |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | 'Afterwards' in the tray, picked only after the run ended, no longer becomes the permanent setting |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | An interrupted run is no longer lost when another disk gets the same drive letter or single files are defragmented on that drive |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A TRIM run no longer drops an interrupted optimize of the same drive |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A pending shutdown or sleep no longer gets dropped because an interrupted run resumes |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If “Afterwards” is chosen after stopping a drive, the choice now applies to the remaining drives |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Idle after” is now at least 2 minutes, idle maintenance no longer pauses itself right away at 1 minute |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Updating from an old version keeps schedule and autostart; missing program parts are offered for installation right away |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If scheduled maintenance had nothing to do, “last maintenance” now stays correct (idle maintenance no longer rereads everything the same day) |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A drive paused or resumed on its own is no longer overruled by the pause on PC use or battery |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | After stopping a drive only a new Afterwards choice for this run counts, not a change on the settings page |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A shutdown chosen for a run is no longer dropped because scheduled maintenance starts shortly after |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Interrupted runs now also resume when Gimbo started only for that while an Afterwards action was still waiting |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Stop all” also cancels a deferred “afterwards” action (Gimbo no longer closes anyway) |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Closing after the pending scheduled maintenance no longer skips its shutdown |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A deferred shutdown waits for quiet as usual and shows the manual run's reports if it is skipped |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A scheduled start with nothing to do no longer exits before interrupted runs continue |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A resumed run whose drive was briefly busy is retried in the same session |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | On battery, the battery check no longer pauses runs you resumed by hand right away |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | The “resume” task is created at start when it is missing (otherwise nothing continued after a restart) |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Afterwards: Shut down” no longer closes other programs without saving; if Windows refuses, Gimbo says so |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A second admin account no longer deletes or takes over the first account's schedule and autostart; Gimbo says who owns the task |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If a new run starts while Gimbo waits for a late report, it no longer shuts down in the middle of it |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | The open-dialog notice names “Afterwards: Exit program” like the menu |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If a program holds up the shutdown, Gimbo says so at its next start and shows the reports |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Sleep and hibernate after a run now wait for a due scheduled maintenance instead of skipping it |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If scheduled maintenance starts before the notification area is ready, Gimbo no longer stays open afterwards |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | The automatic threshold no longer accepts invalid input |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | Maintenance no longer runs twice in a row (a catch-up shortly before the next date, idle runs around midnight) |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | A notebook on battery no longer misses the scheduled date; Gimbo waits for mains power itself with its battery pause |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | If a drive is too warm at the scheduled time, Gimbo retries the maintenance after 45 minutes (for up to 6 hours) instead of skipping it until the next date |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Afterwards: Shut down” (or hibernate, exit) after scheduled maintenance waits until a maintenance run postponed for heat is done |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Afterwards: Shut down” after a manual run also waits until maintenance postponed for heat has been done |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | “Afterwards: Exit program” no longer closes the window hours later while it is in use |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | When “Afterwards” waits for maintenance postponed for heat after a manual run, Gimbo says so and shows the reports right away |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | A final version is no longer offered a beta as an update |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Automatic updates no longer restart Gimbo while someone is working in the window; only the notice appears then |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | An older install without program parts next to the EXE sees “Install missing program parts” instead of “New version available” for the version already running |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Gimbo no longer deletes other programs' backup files (“*.dll.old”) next to the portable EXE |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | A future beta no longer hides an update from final versions |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Auto-update no longer restarts Gimbo while an after-run action waits for quiet or a dialog is open |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | The portable version no longer touches other programs' DLL files in its folder (e.g. Downloads) when updating |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | The setup version is recognized even when started through another path (e.g. a subst drive) |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | A test build with an unknown suffix no longer counts as a final version (beta users no longer get stuck on it) |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Automatic updates are installed as soon as nobody is working instead of the next day |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | If the restart after an automatic update fails, Gimbo no longer retries every hour |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | If an update is interrupted mid-swap (e.g. power failure), the remaining program parts are completed at the next start |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | A newer release without a valid signature no longer blocks later signed updates |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | If the restart after an update fails, the chosen after-run action (e.g. shut down) still applies |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | With “Update automatically”, new versions now also arrive when Gimbo only starts on schedule |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | An automatic update no longer restarts Gimbo while a maintenance run postponed for heat or a held shutdown is waiting |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | An update before shutting down or exiting now arrives reliably, and exiting no longer cancels a running download |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | The note “joined into a few large pieces” now appears only once in the optimize report |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Reports in folders with “%” in the name now open correctly (in the browser) instead of an empty or wrong window |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | A file that first found no room and was then placed in a few large pieces no longer also shows as skipped in the report |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | In a narrow report window (e.g. half the screen) the whole toolbar is reachable; folder and browser buttons are no longer cut off |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | In a narrow report window the note after saving a PDF no longer pushes buttons out of view |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | If the report folder is on a sleeping network drive, the window no longer freezes for over a minute after a run but reports it |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | In the report a SMART note is now blue as in the app instead of green like “OK” |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | If the network drive with the reports is asleep, the reports page says so instead of “no reports”, nothing freezes any more, and at night the report is still saved |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | With one report or one drive it now says “1 report” and “1 drive” |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | A night report for a sleeping network drive is no longer lost when Gimbo then exits or turns the PC off |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | Opening, showing and deleting in the report list no longer freeze when the network drive is asleep |
| <picture><img src="https://img.shields.io/badge/Reports-0EA5E9?style=flat-square" alt="Reports"></picture> | The forecast no longer says “nothing to do” when the drive is already above the threshold |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A command with --exit (e.g. from your own task) no longer closes Gimbo when you have opened the window in the meantime |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A second “Defragment with Gimbo” request for a drive that is busy now says so instead of vanishing silently |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | A command with --exit and “shut down afterwards” closes Gimbo only after the action ran or was skipped |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Relative paths with --files are resolved against the caller's folder again |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Command line: help, progress and result show in the console again |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | If the program is missing, starting it shows a message instead of silently doing nothing |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Uninstalling no longer leaves the starter in the program folder |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Closing the console or Ctrl+C no longer ends Gimbo in the middle of a command-line run |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Settings mention the 500-run limit of the history |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | When setup moves from an old folder, no update leftovers stay behind there |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Scripts using --exit no longer wait for an update check and download |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Setup no longer deletes an old copy outside “Program Files” itself (another account could have redirected it) and asks you to do it instead |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | “Reload drives” no longer freezes the window while a disk spins up |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Resizing the window no longer stutters on large drives; the cluster map is only rebuilt when needed |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Opening Gimbo while it is closing and the schedule arrives at the same time now shows the window afterwards |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The tray menu no longer shows “Ready” while drives are read before maintenance, and offers Stop |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | “Theme like Windows” follows the current Windows theme even after starting in the tray and stays dark with the dark themes Glow and Captured Motion |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | The tray menu no longer counts a manual analysis next to running maintenance |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Dark contrast themes: report window and dialogs stay dark |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | A maximized window comes back maximized from the notification area |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | After an Explorer crash, the restored window stays open after a scheduled run |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | When Gimbo starts in the notification area at sign-in, no extra taskbar button stays behind |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | After quitting, no update notification stays behind whose button no longer works |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Progress bar and remaining time for “Close gaps” and “Optimize” no longer jump from about 50 % to 100 % at the end |

</details>

## 3.0.6

- **Installed version sealed off:** program parts only from “Program Files”, not the temp folder; its update brings them along
- **More reliable when others delete files:** files deleted by another program no longer make others count as locked

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-8.svg" alt="8 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | The installed version loaded program parts with admin rights from the temp folder that any user program can change; they now live in “Program Files”, and its update brings them along |
| <picture><img src="https://img.shields.io/badge/Safety-8B5CF6?style=flat-square" alt="Safety"></picture> | A user environment variable could load foreign code into the elevated program |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | When another program deleted files just before or during a run, many other files were wrongly treated as locked |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | Very heavily fragmented large files needed a lot of memory while being moved |
| <picture><img src="https://img.shields.io/badge/Optimizing-F59E0B?style=flat-square" alt="Optimizing"></picture> | “Check before first optimization” applied per drive letter; a new disk under the same letter is now checked first again |
| <picture><img src="https://img.shields.io/badge/Automation-3B82F6?style=flat-square" alt="Automation"></picture> | The fragmentation history got duplicate points, and the status showed the current time instead of the last real measurement |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | Choosing Exit in the tray while the restart question was open still restarted the app |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Plugging in a USB drive that was still spinning up briefly froze the window |

</details>

## 3.0.4

- **Report window sealed off:** browser data admin-only, nothing loaded from the internet
- **Reports fit the after-run action:** sleep or shutdown keeps them closed, an update keeps the action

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

- **Report after the run:** opens after runs you start yourself, not after schedule, idle or `--exit`

## 3.0.2

- **What's new on update:** *Settings → About* shows the main changes and how many bugs are fixed
- **Changelog in the app:** every version to fold out under *Settings → About*, even offline
- **Icon without the G:** the Gimbo symbol is calmer and easy to recognize at a glance

## 3.0.1

- **Signed updates:** Gimbo only installs updates whose signature matches the developer's Gimbo key

## 3.0.0

- **Thoroughly reviewed:** over 100 bugs fixed, 250 tests
- **Safer with admin rights:** protected tasks; schedule and autostart only start Gimbo in “Program Files”
- **Portable version without schedule:** schedule, autostart and resume now need the setup
- **Large, old files stay at the back:** closing gaps and defragmenting no longer pull them forward
- **One measure for fragmentation:** only what can be fixed is counted
- **Command line with `--exit`:** no questions; when in doubt the drive is left alone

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

- **Update and schedule without temp files:** nothing goes through files other programs could change
- **Tasks only from Gimbo itself:** they count only if a program with admin rights created them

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

- **Safer restore:** a damaged history no longer blocks it, and newer settings are never overwritten
- **Report window without scripts:** foreign HTML files cannot run anything or open websites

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

- **Light theme with more contrast:** darker text, clear borders, free space on the map easier to see
- **Sharper text:** small text is sharper in all windows

## 2.3.1

- **Update fixed:** the update to 2.3.0 failed; 2.3.1 contains everything new in 2.3.0

## 2.3.0

- **Back up and restore settings:** settings, schedule, rules and history in one file
- **Reports in their own window:** with search, zoom, print and PDF; can be switched off for the browser
- **Reports kept with the other data:** now under `%APPDATA%\GimboDefragger\reports`, old ones move by themselves

## 2.2.3

- **New icon right away:** after an update, Start menu and taskbar show the new icon at once

## 2.2.2

- **New app icon:** gold with a large cluster map, easy to tell apart from the other Gimbo apps
- **Small symbol without the “G”:** pixel-exact for taskbar and tray, clear even at 16 pixels

## 2.2.1

- **Setup fixed:** “Launch Gimbo Defragger” at the end of the installation now works

## 2.2.0

- **Setup as main download:** installs to “Program Files”, with Start menu and an entry under “Apps”
- **Portable version stays:** the same ZIP as before, unzip and run
- **winget installs the setup:** `winget install Hiarni.GimboDefragger`
- **Clean uninstall:** schedule, autostart and Explorer menu are removed, Windows' optimizer is back on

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

- **Drive rules in the new style:** the “Rules for this drive” dialog looks like the settings

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | Settings opened on the last used tab after a restart instead of on “General” |

</details>

## 2.1.1

- **“Original size” button:** puts the window back to 1320 × 860, centred on its screen

## 2.1.0

- **Settings in five tabs:** Gimbo remembers the last one you opened
- **Calmer options:** group boxes with a short sentence, details on hover, dependent options greyed out
- **Maximum width for all pages:** centred on widescreen monitors

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | On wide monitors Drives, History, Reports and Settings stretched across the whole window, switches sat far away from their text |
| <picture><img src="https://img.shields.io/badge/Interface-EC4899?style=flat-square" alt="Interface"></picture> | In the MFT reserve choice “about 200 MB (default)” was cut off |

</details>

## 2.0.2

- **Idle maintenance less often:** optionally at most once a day, a week or a month
- **Origin in the history:** shows whether an automatic run came from the schedule or from idle
- **Reason for scattered free space:** history and result say why an HDD was optimized anyway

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

- **Windows optimizer under Schedule:** the switch shows whether it runs and who is maintaining your drives
- **New warning:** when no drive is maintained automatically any more or SSDs get no TRIM
- **Clearer descriptions:** settings and schedule in plain words instead of technical terms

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

- **New map colours:** easier to tell apart, optionally colour-blind friendly; the legend highlights kinds
- **Header with an overview:** health warnings and the next scheduled run in one click
- **Result as a bar:** fragmentation before → after, files, duration and skipped items
- **Tidier lists:** drive list, right column and history with columns and filters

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

- **Schedule protected:** maintains only when a run is due and re-registers an outdated Windows task
- **Automation with health warnings:** optionally maintains such drives too, never critical ones
- **History with a time range:** 7 to 365 days or all runs, optionally deleted automatically
- **Lighter in the background:** less work in the tray, memory is handed back to Windows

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

- **Restore points spared more strictly:** optimizing there only joins fragmented files
- **Growth of restore points:** estimate before the run, a prompt if storage is short, result in the history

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

- **Detailed drive list:** model, free space and health values wrap cleanly instead of being cut off

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/List-8B5CF6?style=flat-square" alt="List"></picture> | In the detailed list long model names and health values were cut off with “…” |

</details>

## 1.1.2

- **Pause while checking:** “Check drive” can be paused, the running time stands still
- **Drives detected at once:** plugged-in or removed drives appear even during a run
- **Info follows the mouse:** the info for a map block follows with a little distance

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

- **Progress while checking:** “Check drive” shows its running time and current step

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Check-10B981?style=flat-square" alt="Check"></picture> | “Check drive” (also before the first optimization) could get stuck at 0 %: Gimbo read the two outputs of chkdsk one after the other instead of at once, and a lot of progress on the second stalled chkdsk |
| <picture><img src="https://img.shields.io/badge/Runs-3B82F6?style=flat-square" alt="Runs"></picture> | Stopping a running check takes effect at once, even if Windows ends chkdsk only after the current step |

</details>

## 1.1.0

- **First final version:** Gimbo Defragger is no longer a beta
- **Interrupted runs carry on:** after a restart, update or crash Gimbo continues where it stopped
- **New tools:** check drive, defragment single files, fast folders, rules per drive, command line
- **More in view:** restore points, fragmentation with forecast and SMART history with warnings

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

- **Analysis only when you ask:** spares sleeping disks; until then the list shows the last known state
- **New switch:** “Analyse all drives at startup”, off by default

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analysis-10B981?style=flat-square" alt="Analysis"></picture> | “Most fragmented” said “No fragmented files” although the drive had not been analysed yet |
| <picture><img src="https://img.shields.io/badge/App-D946EF?style=flat-square" alt="App"></picture> | The README still called the program an alpha version |

</details>

## 1.0.2-beta

- **Tray on click:** the progress card appears on left-click, a double-click opens the window
- **Focus frames:** only on controls and in the rounded Windows 11 style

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

- **Full-width schedule page:** when to maintain on the left, what automation does on the right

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

- **Version 1.0 as a beta:** every version is now a release on GitHub, with everything from 0.9.1-beta

## 0.9.1-beta

- **First beta:** thoroughly reviewed, 30 bugs fixed
- **Faster:** optimize plans many times faster, analysis skips small MFT files
- **New “Reports” page:** overall, drive and run reports, saved reports in a list
- **Report after every run:** optionally saved per drive, also for schedule and idle runs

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

- **First alpha:** live block map by category, optimizing for HDDs, TRIM for SSDs
- **Several drives:** maintain one or several, with progress, pause and an after-run action
- **Health and schedule:** SMART values for SATA and NVMe, schedule and maintenance when idle
- **Reports and more:** HTML report per drive, history, updates, light and dark theme, German and English
