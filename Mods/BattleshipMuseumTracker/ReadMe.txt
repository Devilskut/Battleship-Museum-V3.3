================================================================================
         BATTLESHIP MUSEUM TRACKER (USS NEW JERSEY BB-62) - README
================================================================================

OVERVIEW
--------
Battleship Museum Tracker automatically logs your USS New Jersey (BB-62)
missions, every individual zombie class you eliminate, your survival stats,
and your earned Naval Accolade Rank. Progress saves automatically per world
and carries over across game restarts.

INSTALLATION
------------
1. Extract the "BattleshipMuseumTracker" folder directly into your 7 Days to Die
   "Mods" folder so the structure looks like this:

   7 Days To Die/
   └── Mods/
       └── BattleshipMuseumTracker/
           ├── ModInfo.xml
           └── BattleshipMuseumTracker.dll

   (Important: Place "BattleshipMuseumTracker" directly inside "Mods/",
   alongside your main Battleship Museum mod folder—do NOT nest it inside
   another mod folder.)

2. Launch 7 Days to Die with Easy Anti-Cheat (EAC) DISABLED (required for
   custom DLL mods).

HOW TO VIEW & SHARE YOUR SERVICE DEBRIEF
----------------------------------------
Method 1: One-Command Clipboard Copy (Fastest)
1. While loaded into your save, press F1 to open the in-game console.
2. Type:  bmreport
3. Press Enter. Your formatted Service Debrief is immediately copied to your
   Windows clipboard—paste it (Ctrl + V) into Discord, Nexus Mods, or the
   community forum.

Method 2: Open the Saved Report File
Your report updates automatically on disk after every kill and mission. Open:
%AppData%\7DaysToDie\Saves\<WorldName>\<SaveName>\BattleshipMuseum_Report.txt

(Note: If you launch via the 7D2D Mod Launcher using a custom UserDataFolder,
check inside that launcher's Saves folder instead.)

 VERIFICATION
----------------------------
* Verification Code  : Every debrief includes a unique tamper-check signature
                       (BB62-XXXX-XXXX-XXXX-XXXX) at the bottom. Copy and
                       paste the entire report from top to bottom without
                       editing any lines so your stats can be verified.
