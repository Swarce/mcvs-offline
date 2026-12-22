# Player setup: MCVS Encore on the Steam (PC) version

**Status: draft for the third Windows round (WR3), build 22** (build 14's PC fixes; build 15 added only server features: the Special Events and an optional Practice tile (removed again in build 21); build 16 removes the config lines that most likely made Windows start the game without MCVS Encore in builds 14 and 15, and says when the game starts without it; build 17 delivers the unlock codes without the inbox and adds the `inbox` patch, which keeps a big redeem-code message from freezing the inbox; build 18 stops MCVS Encore itself from loading the game's own `Game.dll` at start, most likely the cause of build 17's `Game loaded from the game folder` and of WR2's; build 19 shortens the game's Settings menu, see section 4; build 20 keeps it short after a return from a submenu, where build 19 showed the stock menu again; build 21 lays it out in the same frame as the return, so the stock menu no longer flashes before it, and removes the Practice tile and its `bottile` patch; build 22 changes nothing you see on PC: it adds the switch **Lay out Settings before it is drawn**, which turns that step off, and turns it off by itself after a start that ended inside it). The second round (WR2, build 13) showed that the
install and the game start work, but the game kept loading its own `Game.dll` instead of our patched copy, so every
fix in that file was missing: the two inbox crashes, the missing "MCVS Encore" button in Settings › Account, the bot
match running the old way and probably the long freezes. Build 14 makes the game load our copy and says
`installed, NOT ACTIVE` when it does not. It also records crashes and freezes much better. WR3 repeats most of WR2 with
the fix in place, and tries what WR2 could not reach. Follow the steps in order, write down what the checklist in
section 7 asks for, and send back the files of section 8. If anything looks wrong, stop and send what you have; nothing
here can damage the Steam install (see section 3).

This guide is for the Steam version of Modern Combat Versus (Steam build 6372049, game version 1.17.30). The Android
version has its own guide: [PLAYER-SETUP.md](PLAYER-SETUP.md).

## 1. What you need

* Windows 10 or 11, 64-bit.
* Steam, running and signed in. For play without internet, use Steam's offline mode (Steam › Go Offline); the game
  does not start without Steam.
* Modern Combat Versus installed from Steam and started once (Steam's first start installs .NET Framework 4.5.2 or
  later, which the game needs; Windows 10/11 already have 4.8).
* The kit: one file, `McvsOffline.PcKit.exe` (about 35 MB), handed out in a zip named by its version, for example
  `mcvs-encore-pc-kit-1.10.1-rc.1.zip` (build 41; build 40's was `mcvs-encore-pc-kit-1.10.0.zip`). No .NET install, nothing else to download.
* Close the game before you install or uninstall.

## 2. Get the kit

1. Download the kit's zip (for example `mcvs-encore-pc-kit-1.10.1-rc.1.zip`) and unzip `McvsOffline.PcKit.exe` into any folder,
   for example `Downloads`. Its SHA-256 is
   `9f7302dde8bc829df1346989a81d1d947ad2e99b7a20d220dabb29dbcdf56089` (PowerShell:
   `Get-FileHash .\McvsOffline.PcKit.exe`).
2. **SmartScreen warning.** The exe is not code-signed, so Windows may show "Windows protected your PC". Click
   **More info**, then **Run anyway**. Your antivirus may scan it first.
3. Open a terminal in that folder: in Explorer, right-click an empty spot and choose **Open in Terminal** (Windows 11).
   On Windows 10, hold Shift while you right-click and choose **Open PowerShell window here**. Use a normal terminal,
   **not** "Run as administrator".
4. Check that it finds the game:

   ```powershell
   .\McvsOffline.PcKit.exe status
   ```

   It prints the game folder and `state: not installed`. If it cannot find the game, add
   `--game "<folder that holds ModernCombatVersus.exe>"` to **every** command below (Steam: right-click the game,
   **Manage** › **Browse local files** opens that folder), or set it once for the terminal window:
   `$env:MCVS_PC_GAME = "<folder>"`.

If you double-click the exe instead, it shows a numbered menu with the same commands (install, uninstall, status,
status listing, verify, probe, watch, collect, and "game folder" to give the folder by hand).

## 3. What the kit changes

Nothing that Steam owns is changed: every game file stays byte for byte as Steam installed it. The kit adds:

```
<game folder>\
  ModernCombatVersus.exe.config        tells .NET to load the patched copies below (removed by uninstall)
  args.txt                             written by MCVS Encore at every start (uninstall strips its block)
  McvsOffline\
    bin\                               patched copies of 6 game DLLs + the offline server (made on your PC from your files)
    install.json                       what was installed
    settings.json, accounts\, profiles\, logs\, exports\, ...   your offline saves, settings and logs
    kit\                               the kit's own log, listings and 'watch' recordings
```

The patched copies are made from **your** game files on **your** PC; the kit contains no game file.

**Important: uninstalling the game in Steam deletes `McvsOffline\` with your saves.** Export your save first (settings
page › Saves › Export).

The game itself also writes some files that are not ours: `dr0.bin`..`dr3.bin`, `OF_PP.bin` and `GameVersion` in the
game folder, `core.dmp` there when it crashes (its own crash dump; only the last crash's is kept), Gameloft device-id
files in Documents (`GDID.bin`, `DC.bin`, `HDIDFV.bin`), and its options (`MyLocalStorage`) and other data under
`%APPDATA%` and `%LOCALAPPDATA%\Gameloft`. That is stock behaviour; neither our uninstall nor Steam's removes them.

## 4. Install and play

1. Close the game. Quit capture and overlay tools (OBS, Discord overlay, Medal, GeForce Experience and the like) for
   this round. Once, before the round: turn on Windows' crash dumps for the game (section 6, "Crashes: Windows' own
   crash dumps", one administrator prompt).
2. `.\McvsOffline.PcKit.exe status --listing` (records the game folder **before** install).
3. `.\McvsOffline.PcKit.exe probe` (from the normal terminal; it checks the local ports, the folder and .NET).
4. `.\McvsOffline.PcKit.exe install`, then `.\McvsOffline.PcKit.exe verify` (do not skip `verify`: its `written`
   lines are compared with section 7). `status` should now say `installed, current` and, until the game has been
   started once, `activation: NOT VERIFIED: no start of MCVS Encore since the install (start the game once, then run
   status)`. The end of `install` names the exe and the config Windows has to read (`exe …\ModernCombatVersus.exe`,
   `config …\ModernCombatVersus.exe.config`): they must be in the folder Steam starts the game from (Steam › Manage ›
   Browse local files). If build 13 is still installed from WR2, run `.\McvsOffline.PcKit.exe uninstall` first (your
   saves and settings stay), then `install`. Over build 14 or 15, just run `install`: it rewrites their config (section 5).
   * `INSTALL FAILED` (in the double-click menu) or an `error:` line: read the error. "The game will start WITHOUT MCVS
     Offline until install succeeds" means the config was not written: fix the cause (game closed, folder writable) and
     run `install` again.
   * "`<name>_args.txt` is in the game folder": the game would read that file instead of `args.txt` and go online.
     Move it out of the game folder and run `install` again.
   * "a ModernCombatVersus.exe.config that is not ours exists": move it away and run `install` again.
5. In a second terminal: `.\McvsOffline.PcKit.exe watch` (records memory, debug output and network endpoints until the
   game exits or you press Ctrl+C; when the game freezes for a minute it also saves a dump of the game, see section 6).
6. Start the game **from Steam**, as usual. Do not start it under a debugger: the game then shows a dead window.
7. After the first start reaches the main menu, close the game and run `.\McvsOffline.PcKit.exe status`. It must say
   `installed, current` and `activation: active at the last start`. If it says `installed, NOT ACTIVE`, stop here, run
   `collect` and send the zip: the rest of the round would test the old files again. What the other answers mean:
   * `activation: NOT VERIFIED: no start of MCVS Encore since the install`: the game has not been started since the
     install (or it stopped before MCVS Encore wrote anything). Start it once from Steam, then run `status` again.
   * `activation: NOT ACTIVE: the game started without MCVS Encore; Windows did not use …\ModernCombatVersus.exe.config`:
     the game ran (it wrote its own `dr0.bin`/`OF_PP.bin`/`GameVersion`) but our files did not. The `hook:` line below it
     says whether our `EngineBridge.dll` ever ran (it leaves `%TEMP%\McvsOffline\hook.txt`). Run `collect` and send it.
   * `activation: NOT ACTIVE: MCVS Encore's EngineBridge ran at … but the server did not start: …`: our files were
     used, the offline server did not start; the text after it is the error. Run `collect` and send it. (While the game
     is still running this reads `NOT VERIFIED: MCVS Encore's EngineBridge ran at …; the game is still running`: close
     the game and run `status` again.)
   * `activation: NOT ACTIVE: the game started without MCVS Encore: …\ModernCombatVersus.exe.config is missing (install
     did not finish)`: the install stopped before it wrote the config (`status` says `PARTIAL`). Run `install` again.

**The settings page.** Settings › Account › **MCVS Encore** (or the "MCVS Encore" message in the inbox) opens the
offline settings page: Home (the status), Settings, Saves (save now, export, import, backups), Logs and More (restart and
the other actions, About). In a window at least 900 × 501 pixels it shows a sidebar; in a smaller one the layout of the phone. By default it
opens in the **Steam overlay**; when the overlay is turned off it opens in your **web browser** instead. If a click
showed nothing in the overlay, the next click opens the browser. The page also has **Open in the system browser**.
The setting `admin.openVia` in `McvsOffline\settings.json` picks the route: `auto` (default), `overlay`, `system`
(always the browser) or `game` (the game's own browser, after login).

**Steam achievements.** Real Steam achievements and stats unlock from offline progress, including whatever the
settings page's unlock tools grant. On a Steam account that never played MCVS on PC, the game's first start resets this
game's Steam stats (stock behaviour).

**The game's Settings menu** (builds 19 to 22): SOCIAL MEDIA, FORUM and CUSTOMER CARE, which cannot work offline, are hidden;
the six tiles left (GAMEPLAY SETTINGS, AUDIO, ACCOUNTS / HELP, LANGUAGES, PERFORMANCE) stand in two centred rows of three
with ABOUT alone below them, also after Back from any page behind them (build 19 showed the stock menu again after a
page and Back; build 20 could show the stock menu for a split second first; if build 21 or 22 still shows it at all, send the
`settings menu:` lines of `McvsOffline\logs\server.log`). Every page
behind them is Steam's own, unchanged; so is the Settings panel during a match.
The settings page's **Shorter Settings menu** (`admin.settingsMenu.trim`, Settings › Menus & codes, part of **Tidy game menus** on System) brings the stock menu
back the next time Settings opens. **Lay out Settings before it is drawn** (`admin.settingsMenu.sameFrame`, on by default)
lays the menu out in the frame that opens it; off, the stock menu can show for one frame first. It turns itself off when
the game closed during that step at the last start (a `same frame skipped` line in "Recent problems"; the marker file is
`McvsOffline\logs\settings-menu-same-frame.txt`, or `%TEMP%\McvsOffline\logs\` when the game folder cannot be written):
switch it back on to try again (if settings.json could not be saved, the line names the marker file to delete instead).

**Graphics.** Use the game's own menu: Settings › PERFORMANCE (graphics quality, antialiasing, screen scale, FPS limit,
full screen, Vsync, resolution, field of view, low resolution maps). The graphics quality applies at the next start and overrides the settings page's
`graphics.profile` (keep that at `auto`). High uses more memory, and the game is a 32-bit program with 2 GB at most: if
it crashes soon after you chose High, go back to Mid. The `[boot] graphics:` lines and the `graphics:` part of the
`[status]` lines in `McvsOffline\logs\bootstrap.log` say which profile ran and what the game's menu was set to.

**Frame rate** (build 27). The game's FPS LIMIT row (Settings › PERFORMANCE) offers 30, 60, 90 and 120. With **VSYNC on**
your screen's refresh rate is most likely the real limit, so on a 60 Hz screen 90 and 120 still show 60: for more, turn
VSYNC off or use a faster screen (please tell us what you see). For a value the row does not offer, use the settings page: Settings › Graphics & performance › **Frame rate limit**
(`graphics.pcFpsLimit` in `McvsOffline\settings.json`):
* **game** (the default): the in-game FPS LIMIT decides, exactly as before.
* **144**, **165**, **240** (also 30 to 120): that limit, whatever the in-game row says.
* **unlimited**: the game no longer holds frames back (internally it allows up to 1000 frames per second, which no screen
  reaches), so VSYNC and your graphics card decide. Android's "no limit" value (-1) cannot be used on Steam: the Steam
  game's frame pacer would turn it into 1 frame per second.

The change applies at once, also during a match. The in-game row keeps showing its own value while another one is chosen
on the settings page; set the page back to **game** to use the row again. More frames cost more CPU and heat (the match
servers inside the game run at the same rate, and bots think more often). Above 60 the bots need the `botmove` patch,
which is in the default set since build 27 (without it they wait at spawn). The line
`graphics: frame rate limit … ; VSYNC on|off` in `McvsOffline\logs\bootstrap.log`, and the `graphics:` part of every
`[status]` line, say which limit the game got and whether VSYNC was on. Needs the `fpslimit` patch (also in the default set
since build 27; `[boot] patches: … fpslimit yes`).

**Saves during a match (build 33).** The match server inside the game saves every player's profile every 5 minutes
during a match; with a large profile each save can stall the game for a moment. Since build 33 the `gsautosave` patch
(in the default set) leaves those saves out while **Save the profile during a match** (Settings › Graphics details, part of **Smoother matches**,
`embedded.profile.gsMatchAutoSave`) is off, which is the default. The end of the match, and leaving it, still save the
whole profile; only a game closed in the middle of a match loses that match's progress. Turn it on (and restart) for the
game's own saves. Not tried on Windows yet.

**Faster profile saves (build 34).** Every profile save first compared the whole old and new profile in a sorted form, and
the game turned the whole profile into a web-safe text three times per save, twice only for its own log. Since build 34 the
`fastsave` patch (in the default set) skips the comparison when the old and the new text are the same or of different
lengths (treated as a change), and gives the game's log lines a short summary of a big request instead; a save the game
would make is never left out. Since build 35 `McvsOffline\logs\bootstrap.log` also says, at the end of each match, whether the
second save of the profile there had the same text as the first (a `profile: repeated save` line; nothing is skipped).
**Faster profile saves** (Settings › Graphics details, `embedded.profile.fastSave`, on by default) turns both back to the game's own
code (restart). The patch edits `Gameloft.OnlinePlatform.dll`, so from build 34 the install redirects six game DLLs instead
of five: an install of an older kit shows `DAMAGED: McvsOffline/bin/Gameloft.OnlinePlatform.dll is not in install.json: run
install again` until you run `install` with the new kit. Not tried on Windows yet.

**Faster bot spawn (build 35).** When a match fills its empty slots with bots, the game read your whole profile again for
every bot, in one pause while the match loads. Since build 35 the `botspawn` patch (in the default set) reads it once for
the bots of a match and gives every bot its own copy of that read (the same profile a read of its own would give; a copy
costs about 57 to 74 % of a read on a development PC, so the pause gets only somewhat shorter; a match that spawns a single
bot gets a little slower). It also writes one `[game] bots: CloseRoom N spawned 7 bots in … ms` line per match into
`McvsOffline\logs\bootstrap.log`, with the time of every step of the bot spawn. **Faster bot spawn** (Settings ›
Gameplay, `embedded.bots.fastSpawn`, on by default) turns the shared read off (restart); the timing line stays. The patch
edits `Game.dll`, which the install already redirects, so the install still writes six game DLLs. Not tried on Windows yet.

**Different operators for the bots (build 36).** The game let several bots, or a bot and you, play the same operator. The
`botmercs` patch (in the default set, the 25th) makes each bot prefer an operator no other player of the match plays (yours
included), within the game's own rules (which operators bots may use, how many of one class a team may have); a bot
changes its operator only while it is dead (if you switch to a bot's operator, that bot changes at its next death), and
rarely one bot per match may repeat an operator of its own team (never yours). Settings ›
Gameplay: **Bots play different operators** (`embedded.bots.distinctOperators`, on), **Bots avoid your operator**
(`embedded.bots.avoidPlayerOperator`, on) and **Chance of a repeated operator in a team**
(`embedded.bots.duplicateOperatorChance`, 0.02 per bot); each applies at the next start. The log gets one `[game] bots:
operators match N: ...` line per match (operator ids only, yours marked `player merc`) and, once per start, one `[game] bots:
data ...` line about the game's bot tables (Settings › Developer, **Bot data line in the log**; off by default since build
38). The patch edits
`Game.dll`, which the install already redirects, so the install still writes six game DLLs. Not tried on Windows yet.

**Bot personalities (build 36).** The `botpersona` patch (in the default set, the 26th) gives each bot of a match a play style
(rusher, marksman, objective player, survivor, flanker, hot-head, or the game's own) and a temperament: aim still follows the
game's difficulty for your level and is only spread a little between the bots of a team (the team's average unchanged); the
difficulty's own cover and target choices are kept, no style changes how fast a bot moves while it fights, and health,
damage, upgrades, ultimate charge and the respawn delay are never touched. How much the play styles change a bot's strength
is not measured yet. At most one bot per team is set to hunt (in a mode without zones the others hunt anyway). Bots get more careful after two lives without a kill, bolder after three
kills in a life, and go back to the zones when their team is far behind. Settings › Bot behaviour (part of **Dynamic bots** on Gameplay): **Bot personalities**
(`embedded.bots.personalities`, on), **How much bots of one style differ** (`embedded.bots.personalityJitter`, 0.15) and **A
bodyguard bot in your team** (`embedded.bots.bodyguard`, off); each applies at the next start. The log gets one `[game] bots:
personas match N: ...` line per match and one `[game] bots: persona results match N: ...` line at its end (style names and
counts only). The patch edits `Game.dll`, which the install already redirects. Not tried on Windows yet.

**Bot emotes (build 36).** The `botemotes` patch (in the default set, the 27th; it needs `botpersona`) lets bots use the
game's emotes now and then: an enemy bot may wave or sometimes laugh after it killed you, ally bots may call out their
ultimate (at most once per bot every 4 minutes), a capture or a thank-you. Most events get no emote, never while a bot is in
danger or while you are fighting (you took or dealt damage in the last 4 seconds; a bot that just killed you is the
exception while you have not fought again), and on "normal" there are at most 3 per minute for the whole match, ally callouts included. Settings › Bot behaviour:
**Bot emotes** (`embedded.bots.emotes`: off, calm, normal (the default), lively) and **Bot emote test**
(`embedded.bots.emoteProbe`, off: the first enemy bot of each match waves when it first appears and laughs the first time it
kills you, for a bug report; since build 38 **Dynamic bots** off turns it off too); each applies at the next start. Since
build 38 the bot spawn's three speedups (**Faster bot spawn**, **Lighter bot profiles**, **Quicker bot operator unlock**)
are one switch of their own, **Faster match start** (Gameplay, on), and no longer part of **Dynamic bots**. Since build 39
Settings › Bot behaviour › Match loading also has two **experimental** rows, off by default
(**Apply new tables' CRM cells once**, `embedded.crm.batchNewDatabase`; **Find server cell rows through an index**,
`embedded.crm.indexedApply`; patch `crmtables`, the same on Steam); Faster match start does not turn them on, and the
`bots: CloseRoom` line times the work they change either way. Build 40 turns them on by default on Android only, after a
tester's comparison on a phone; on PC they stay off, because nobody has tried them on PC yet (nothing in your settings is
changed). Since build 40 the log gets a short CRM fingerprint of each new design database at the start. The log gets one `[game] bots: emotes match N: ...` line at the
end of a match (counts only). The patch edits `Game.dll`, which the install already redirects. Not tried on Windows yet.

**Lighter bot profiles (build 36).** The `botloadout` patch (in the default set, the 28th; it needs `botspawn`) makes each
bot's profile from the game's own starter profile (`DefaultProfile.tx`) plus only what a bot uses of yours (your operators
with their levels, upgrades, weapons, accessories, gear slots and gear, your rating, trophies, level, division and league)
instead of a copy of your whole profile. Bots stay as strong as before, and each wears a skin and a weapon camo picked from
the ones you own for its operator. If a check of the starter profile or of your profile fails at a match start, that match
uses build 35's copy and the log says why. The pause at the start of a match with bots gets shorter, but a pause of a few
seconds remains. Settings › Bot behaviour: **Lighter bot profiles** (`embedded.bots.generatedProfile`, on), **Bots wear different
skins** (`embedded.bots.loadoutVariety`, on), **Bots use different weapons** (`embedded.bots.weaponVariety`, off) and
**Quicker bot operator unlock** (`embedded.bots.cheapUnlock`, on); each applies at the next start. The `[game] bots: CloseRoom`
line ends with `profile: generated (...)` or `profile: copied (reason)`. The patch edits `Game.dll`, which the install already
redirects. Not tried on Windows yet.

**Physics step timing (build 33).** The `physics:` part of every `[status]` line now counts the physics steps on the game
thread and on other threads (their time, the waits at the step gate, the steps that overlapped) for the whole start and
the current match, and each match ends with one `[game] physics: match N (...)` line (since build 34 when the match ends,
the last one too; a match is the match server's World, from its creation until you leave it). The
new `embedded.physics.stepGateMode` (`always` by default, unchanged) is for testing only; on PC every World's Havok is
single-threaded, so `auto` never turns the gate on there.
Since build 39 the gate's numbers are measured to the microsecond, split by thread, with a count of waits by length; a
physics value left from such a test is named in one warning at each start and in every `[status]` line, and the MCVS Encore
page (Home, and Settings › Advanced › Physics) offers **Reset physics to defaults** (tap it, Save, restart). The status line
comes every minute during a match on PC too, and once just after it. The page's watchdog pause is unchanged on PC (the page is in your browser and
the game keeps running); the early end of that pause and the FPS cap in the frame lines are Android only.

**Device readings (build 34).** On Android the `[status]`, HITCH and `frames:` lines also show the phone's thermal status
and CPU frequencies (since build 35 also each cluster's cap and the core the game thread ran on). The PC reads none of them:
the `[status]` lines say `device: not measured on this platform`, and the other lines are unchanged.

**More log lines (build 35).** Minimizing the game (or opening the MCVS Encore page) writes one `[status] at a pause (...)`
line and writes the log files out, so minimize the game before you copy `McvsOffline\logs\` (closing the game writes
nothing: no code runs at its exit). One `[embedded] patch witnesses: botmove yes, crmtables yes, jsonnorm yes, templates yes,
gsautosave yes, fastsave yes, botspawn yes` line (since build 36 also `botmercs yes, botpersona yes, botemotes yes, botloadout yes`) names the patches the `[boot] patches:`
line does not (a patch your install did not apply says `off (not applied)`); the kit's `verify` does not check these yet. Every error report written to
`McvsOffline\logs\` gets a `[crash] report written: <file>` line, and the `[status]` lines count them (`exception reports
written: N`).

**Firewall.** Windows may ask about network access for the game: the game's own physics debug listeners
(`0.0.0.0:25001` and up) and the match's UDP socket. Allow or decline, both work for single-player.

**LAN play is not supported on PC.**

## 5. Uninstall

* `.\McvsOffline.PcKit.exe uninstall` removes the config, `McvsOffline\bin\`, `install.json` and the `args.txt` block.
  **Your data stays** in `McvsOffline\` (settings, saves, logs, exports).
* `.\McvsOffline.PcKit.exe uninstall --remove-data --yes` also deletes `McvsOffline\` (export your save first). The
  kit's log then continues in `%TEMP%\McvsOffline\kit\`.
* After a Steam update or "Verify integrity of game files", run `status`: it says when you need to uninstall and wait
  for a kit that knows the new build.
* **If you copied the files of `McvsOffline\bin` next to `ModernCombatVersus.exe`** (the work-around for build 14,
  whose config Windows most likely ignored): those copies replaced Steam's own files, and the kit cannot restore them.
  `status` names each copy (`Game.dll is MCVS Encore's copy from McvsOffline\bin (copied over the game's own file)`)
  and ends with `you copied MCVS Encore's DLLs over the game's own files; Steam > Verify integrity of game files
  restores them, then run install`. Its state is `STALE (…)`, or `DAMAGED (…)` while the build-14/15 config is still in
  place (the copies are listed first, then the old config). `install` and `uninstall` refuse until then (uninstall
  would delete the only proof of the copy and leave the game running it). To undo it: Steam › right-click Modern Combat
  Versus › Properties › Installed Files › **Verify integrity of game files** (it puts back `EngineBridge.dll`,
  `Game.dll`, `Gameloft.Engine.dll` and `Gameloft.Util.dll` and leaves `McvsOffline\` and the config alone), delete the
  `McvsOffline.Server.dll` you copied next to the exe (`status` lists it as a leftover; Steam keeps it; `uninstall`
  removes it too), then run `install` and start the game once.
* A config from build 14 or 15 (it has `<qualifyAssembly>` lines) makes `status` say `DAMAGED: ModernCombatVersus.exe.config
  has <qualifyAssembly> entries, which most likely make .NET ignore the whole file (…): an old build-14/15 config: run
  install again`. `install` replaces it; if that install fails before it writes the new config, it says the game will
  start WITHOUT MCVS Encore until install succeeds (the old config does not redirect it).
* `status` also reads the last start in `McvsOffline\logs\bootstrap.log`. `installed, NOT ACTIVE (Game loaded from the
  game folder)` (or `… the 'store' patch is missing`) means the files are installed but the game did not run them, so
  the offline fixes were missing in that start: close the game, run `install` again, start once, and if `status` still
  says NOT ACTIVE send `collect`. The settings page shows the same as a red banner, and the `[status]` line in
  `bootstrap.log` ends with `install: installed, NOT ACTIVE (…)`. When a file came from the game folder, `bootstrap.log`
  also says who loaded it (`load stack: Game (GAME FOLDER) was loaded by …` and the `at …` lines under it); build 17's
  was most likely MCVS Encore's own settings-page code, no longer done in build 18.

## 6. When something goes wrong

* `.\McvsOffline.PcKit.exe collect` makes one zip on your Desktop (`mcvs-offline-pc-<date>-<time>.zip`) with the logs,
  the kit's recordings, the settings, `install.json`, the config, a listing of the game folder, the game's crash
  logs and its Windows error events (times in UTC). It never takes your saves, accounts, the contents of Gameloft's id
  files or of `MyLocalStorage` (only their names, sizes and times), or the game's crash dump `core.dmp` (it can be
  2 GB: `summary.txt` gives its size and time). `summary.txt` and every command in the kit's log name the kit's
  version and its own SHA-256 (since build 40 the version and the build: `kit 1.10.0 (build 40), sha256 …`; `status` starts
  with `MCVS Encore 1.10.0 (build 40) - PC kit` and says `installed by: McvsOffline.PcKit 1.10.0 (build 40), server build 40,
  at …`; builds 37 to 39 said `kit build 39` and `MCVS Encore build 39 - PC kit`).
* Logs: `McvsOffline\logs\` (`bootstrap.log`, `server.log`, `game.log`); when the game folder is not writable,
  `%TEMP%\McvsOffline\logs\`. Debug output also goes to `OutputDebugString` (DebugView, or the kit's `watch`).
  Both folders are cleaned at every start: each start begins new log files (the previous start's are usually the `.1` files)
  and the logs of older starts are deleted (setting `logging.keepStarts`, default 1: this start and the previous one).
  So run `collect` before you start the game twice more. Since build 33 `server.log` records at `info` (one line per
  request; a `debug` stored by an earlier build becomes `info` once). For a bug report turn on **Diagnostics mode (for bug
  reports)** on the settings page (Diagnostics): the next 3 starts record at `debug` (every request and response), then it
  turns itself off. The PC takes no thread dumps, so the mode's hitch dumps do nothing there; the `HITCH` lines and the
  per-match `frames:` lines of the watchdog work the same (not yet checked on Windows). Since build 38 a match's closing
  line names its level, one `bots: slow hook calls match N` line per match gives the time of any slow bot calculation, and
  the settings page writes one `admin: page report` line into `server.log` when it closes (how long it took to load, its
  layout and look, frame gaps; nothing personal). The CPU readings of the status lines are Android only.
* If the game misbehaves, close capture and overlay tools and try again.
* **The port is busy** (from build 26). When another program holds 127.0.0.1:51780 at start, or Windows reserves it
  (Hyper-V/WSL excluded port ranges: `netsh int ipv4 show excludedportrange protocol=tcp`), the game does not wait for it:
  `bootstrap.log` has one WARN line such as `port 51780 is held by another program that does not answer as MCVS Encore:
  …; this start uses port 51781: …`, and `args.txt`, the settings page and the match's geo lookup use the new port for
  that start. `McvsOffline\settings.json` keeps 51780 and the next start tries it first. If what answers on 51780 is a
  working MCVS Encore server (a second copy of the game, or a developer's standalone server), the game uses that one
  and its own server stays off (a WARN line says so when it is another copy on the same `McvsOffline` folder: quit it;
  when that copy's server stops, this game's own server takes 51780 over). Two copies started at the same moment do
  not both run a server: the second waits up to 2 s for the first one's server and uses it
  (`McvsOffline\logs\server-start.txt`). The game's own LocalAnubis port (51750) is
  checked the same way; when it moves, the managed block of `args.txt` gets `-LocalAnubisFinderPort <n>` (not yet tried
  on a real PC). `"embedded": {"portFallback": false}` in `settings.json` turns this off (the server then keeps trying
  51780, as before build 26); `install --port <n>` still changes the preferred port.

### Crash and freeze dumps (WR3)

A dump is a snapshot of the game's memory. It shows us where the game was stuck or where it crashed. Dumps are large
(about 1.5 to 2 GB each), so `collect` never puts them in its zip. Its `summary.txt` and `dumps.txt` list each dump with
its path and size. Send the dumps separately, for example through a file-sharing link. Delete them after we have them.

* **Freezes.** While `watch` runs, it reads `McvsOffline\logs\bootstrap.log`. When the game has not run a frame for 60
  seconds (a `[watchdog] STALL` line), it saves one dump of the game to `%LOCALAPPDATA%\McvsOffline\dumps\`. The game
  pauses for a few seconds while the dump is written. `watch` saves one dump per freeze and at most 3 per run. It writes
  no dump when 6 dumps are already in that folder, or when the drive has less than 5 GB free. Keep `watch` running for
  the whole round.
* **Crashes: Windows' own crash dumps (once, needs an administrator).** Windows only keeps a full dump of a crashing
  game if you turn this on. Open **Command Prompt as administrator** (Start, type `cmd`, then "Run as administrator").
  Run these two commands exactly as written:

  ```
  reg add "HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps\ModernCombatVersus.exe" /v DumpType /t REG_DWORD /d 2 /f
  reg add "HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps\ModernCombatVersus.exe" /v DumpCount /t REG_DWORD /d 3 /f
  ```

  `DumpType 2` is a full dump. `DumpCount 3` keeps the last three. With no `DumpFolder` value, Windows writes them to
  `%LOCALAPPDATA%\CrashDumps\ModernCombatVersus.exe.<number>.dmp` of the user who played. `collect` lists them.
  To check the setting, run
  `reg query "HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps\ModernCombatVersus.exe"`. To turn
  it off after the round, run
  `reg delete "HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\LocalDumps\ModernCombatVersus.exe" /f`.
  This setting affects only this game.
* **Crashes: Windows' crash reports.** For every crash, Windows also keeps a small text report in a folder named
  `C:\ProgramData\Microsoft\Windows\WER\ReportArchive\AppCrash_ModernCombatVers_<…>`. Zip all of these folders and
  send the zip. In PowerShell (as administrator if it says access is denied):

  ```
  Compress-Archive -Path "C:\ProgramData\Microsoft\Windows\WER\ReportArchive\AppCrash_ModernCombatVers_*" -DestinationPath "$env:USERPROFILE\Desktop\mcvs-wer-reports.zip"
  ```

* After a crash, `McvsOffline\logs\` should hold a `crash-<time>-native.txt`. After a crash that the game logged
  first, it should also hold an `exception-<time>.txt` that starts with `PROBABLY FATAL`. `collect` includes both.
  The game's own `core.dmp` in the game folder is not needed. It holds only the last crash and is often empty.

## 7. WR3 checklist (what to record)

Write the answers into a text file (or the reply). "Expected" is what the Linux run predicts; anything else is a
finding, not a failure on your side. Step 4 decides the round: everything after it only counts when `Game` comes from
`McvsOffline\bin` and every patch says `yes`.

For every crash or freeze, also write down:

* the local time, and what you were doing just before (which screen, which button);
* for a freeze: whether the picture was frozen or still moving, how long you waited, and how you ended it (waited,
  Alt+F4, Task Manager);
* for a crash: whether Windows showed a message, and what it said.

Do the unlock codes and the unlock-all grant **only at step 8b** (and the claim of old coupon messages at 8a), after
the bot match: in WR2 they caused the long freezes, which would hide everything else.

| # | do | record | expected |
|---|---|---|---|
| 1 | `status --listing` (before install) | any leftovers it lists (an old config, `McvsOffline\spike\`, an `args.txt` block) | the listing file is written to `McvsOffline\kit\` (or `%TEMP%\McvsOffline\kit\`) |
| 2 | `probe` from a normal terminal | the http.sys line for `http://localhost:51750/`, the urlacl lines, port 51780, excluded port ranges, folder writable, the .NET Release value; the `GPU adapter:`, `display:`, `physical memory:` and `firewall rules naming ModernCombatVersus.exe:` lines | http.sys starts and stops without "access denied"; every GPU of the PC is listed with its memory |
| 3 | `install`, then `verify`, then `status` | the notes; the `written … sha256` lines of `verify` | `installed, current`; the six values in the table below, **exactly** |
| 4 | `watch` in a second window, then start the game from Steam; afterwards `status` | in `McvsOffline\logs\bootstrap.log`: the `[boot] runtime:`, `[boot] assemblies:` and `[boot] patches:` lines; the `state:` and `activation:` lines of `status` | `process x86, LAA no`, `Release` 528040 or higher (4.5.2 at least: 379893); every assembly from `McvsOffline\bin`, **`Game` included** (`assemblies: Game …\McvsOffline\bin\Game.dll`); every patch `yes` (`gameload yes`, `store yes`, `inbox yes`, `botmove yes` and `fpslimit yes` from build 27); no `NOT ACTIVE` anywhere; `status`: `installed, current`, `activation: active at the last start`. If `Game` still comes from the game folder (`assemblies: Game …\Game.dll (GAME FOLDER)`), the WARN right under it, `load stack: Game (GAME FOLDER) was loaded by (innermost first):`, lists in its indented `at …` lines the code that loaded it: copy that line and all its `at` lines into your notes and send `bootstrap.log`. If instead it says `assemblies: Game (no file) (elsewhere)`, the game's own loader read its stock `Game.dll` because loading ours failed: send `collect` too |
| 5 | reach the main menu | `[pc] quicklaunch:` lines; any `headless world:`, `server world:` or `component … not created` line; the `[boot] graphics:` line | LocalAnubis started and a room; the thread id equals the game thread; no headless/server-world lines; `MEM rule on, removed 1`; `excludedLoadingLayers` without `Physics` |
| 6 | open the settings page: Settings › Account › MCVS Encore (WR2 could not show it); then the inbox message; then the page's "Open in the system browser"; then `admin.openVia` = `system`, then `game` (restart the game each time); back to `auto`: once fullscreen, once windowed, once with Steam › Settings › In Game › "Enable the Steam Overlay while in-game" off | for each: where the page appeared and whether Status loads; the `admin: page opened … via …` line in `server.log` | the overlay shows the page in both window modes; with the overlay off: `via system` and the browser opens; `game` works after login; if `via overlay` ever shows nothing, the next click logs `via system … overlay showed no page last time` |
| 7 | on the page: Saves › Save the game now; Saves › Export (Explorer opens `McvsOffline\exports`); Logs › share; copy a text. Then with `admin.openVia` = `system` and the game **minimised** behind the browser: Save the game now | whether each works; whether "Save now" finishes while the game is minimised | all work |
| 8 | play one bot match to the end, started from **Battle › Classic multiplayer** (the game has no visible bot-match tile), with `watch` running, before any unlock code | bots and physics (nobody falls through the floor), rewards saved; `[pc] quicklaunch: automatch through the local Finder` | the match runs and ends normally; `automatch through the local Finder` appears (in WR2 it never did) |
| 8a | after step 8, before any unlock code: open the inbox. If it still holds old WR2 coupon messages (UNLOCKPAID, UNLOCKCAMOS and UNLOCKPAIDCAMOS were redeemed on 2026-10-29 and are kept for 7 days; uninstall keeps them): select one, stay in the inbox for 30 s, then press **Claim** | how long the inbox takes to open; how many rewards the message shows; any freeze while it is open (every 10 s?) or on Claim; how many rewards the popup lists; afterwards, whether the message is gone and the camos and jerseys of every agent are owned (loadout); or that no old message was left | the inbox opens within seconds (WR2 froze and crashed there with these messages); the message shows 30 rewards; no freeze while it is open; the popup lists 30; afterwards the message is gone and every camo or jersey of that code is owned (the `inbox` patch caps the display, the claim gives everything) |
| 8b | now redeem one big unlock code (`UNLOCKALL`) and time how long the game takes to answer; open the inbox; stay in the menus until the items stop arriving (about 30 rewards popups over a few minutes); then turn on the unlock-all grant once | the time; whether the game says the code was redeemed; what the inbox shows; after 8a's claim, what the camos and jerseys that message already gave turn into (the code gives them again: duplicates in the loadout, gear, nothing?); any freeze or `STALL` during the popups (and whether `watch` printed that it saved a dump); the `unlock code UNLOCKALL: … done, … keys written in … batch(es)` line in `server.log` | the game answers at once and says the code was redeemed; the inbox opens within seconds and shows one empty Coupon message (plus any old WR2 message 8a left, each with at most 30 rewards); the batches arrive with a popup each; the `done` line appears; a freeze of a minute or more leaves a dump in `%LOCALAPPDATA%\McvsOffline\dumps\` |
| 9 | during the match: minimise and restore; open the in-game menu; open the Steam overlay (Shift+Tab) | pauses, cursor in the menu and on the end screen | one pause each time, cursor visible |
| 10 | in the game's options: toggle fullscreen twice | crash? setting kept? | no crash, kept |
| 11 | firewall prompts (when, for what); `watch`'s endpoint lists | prompts and listeners | listeners: `0.0.0.0:25001` and up, the match's UDP socket, the Finder on 51750 |
| 12 | `watch` memory in the menu and through a whole match, once with the game's Settings › Graphics quality at Low and once at High (it applies at the next start); the `memory:` part of the `[status]` lines. Then set `graphics.profile` to `high` on the settings page and restart, once without and once after choosing a quality in the game's menu | private bytes, virtual size, % of 2048 MB, the highest value in each match; the `[boot] graphics:` lines | below 100 %; say which quality you played at when the numbers were highest |
| 13 | defaults: open the in-game store, buy one item with soft currency, open every news/promo screen the menu offers; look at `server.log`. Then once with `embedded.nativeOnlineSdk: true` in `settings.json` | hangs, error popups, crashes; `GlWebTools` or `connectionstatus` requests in `server.log`; with the SDK on: tracker posts and their log lines | no hang or crash; no `GlWebTools`/`connectionstatus` with the default; with the SDK on, each tracker post gets one INFO line and no MAC address appears in any log |
| 14 | Steam achievements: note one stat on the overlay's achievements page, open one crate (or note the first login of the day), compare | how far the stat moved | exactly one step |
| 15 | settings page › Restart; then once more with `admin.restartVia: host` | does the game close and come back through Steam within about 10 s? `logs\game.log` present? which exit path the log names | it comes back each time; `game.log` exists; `ExitAppAndroid` (or the host's kill with `host`) |
| 16 | `collect`, then `uninstall`, then `status --listing` | the zip; `listing-diff.txt` in the kit folder | differences only: `McvsOffline\` (your data) and the game's own files (`dr0.bin`..`dr3.bin`, `OF_PP.bin`, `GameVersion`, `core.dmp` with its size and time, or other entries with a game-run time); no `args.txt`, no config, no `*.mcvs-tmp` |
| 17 | optional, on a copy of the game folder or after exporting the save: `uninstall --remove-data --yes` | what is left | no `McvsOffline\`; the kit log continued in `%TEMP%\McvsOffline\kit\`; no `%TEMP%\mcvs-pckit-*` folder |
| 18 | optional: Steam › Verify integrity of game files while installed, then `status` | the state | still `installed, current` |
| 19 | question: had this Steam account played MCVS on PC before this project? | yes / no | — |

Expected `verify` values for step 3 (build 22: the Linux run of the same kit on Steam build 6372049; `install.json`
itself is not listed because it holds the install time):

| file | sha256 |
|---|---|
| `McvsOffline/bin/EngineBridge.dll` | `6309bef10d51eb20964e2cd39118c17477b343fa4a5576ba68cfe62a72b00e24` |
| `McvsOffline/bin/Game.dll` | `501da9f8b780139b4937bdb54e1e558e6c54e0b13c1d8e1d6e466fd9a1157662` |
| `McvsOffline/bin/Gameloft.Engine.dll` | `8ff58b12c5578b534b68fcd43be4552b8ada5ec8b8c43217e7feb8ba7e286980` |
| `McvsOffline/bin/Gameloft.Util.dll` | `9963c636a9b4692e1fcfe42973f0e9caa1f515535f0e552e3ab3388e9578440b` |
| `McvsOffline/bin/McvsOffline.Server.dll` | `c3e6d77a09f373de0871eac71b38d533446dcaab9b703692ee1121134dec2560` |
| `ModernCombatVersus.exe.config` | `3ebe99b3c93a9540cd7f7b03da55fc048a544501c17e8621457884eae456f94c` |

Any difference in this table stops the round until it is explained: the bytes you run must be the bytes we tested.
(The config is the one WR2 ran and build 16 wrote, with no `<qualifyAssembly>` lines: builds 14 and 15 wrote
`fda12aef…c4b6`, which has five of them. Build 22 changed only the server DLL; the four game DLLs change with it in
their MVID only, as in every build. Over an older install (build 21 or before), this kit's `status` and `verify` say
`installed, OLDER BUILD - OLDER BUILD (<n>; this kit installs build 22): run install to update it`: run it; the
install then writes exactly these values (checked over a build-21 install on Linux). A saved command line with
`bottile` in `--patch` (build 20 or before) still works: the kit prints `warn: patch 'bottile' was removed in build 21
(...): ignored` and installs the same bytes.)

## 8. What to send back

* the `collect` zip from step 16 (on your Desktop);
* the `watch` folder (`McvsOffline\kit\watch-<date>\`; with `--remove-data` it is gone, so copy it first);
* the dumps that `collect` lists in `dumps.txt` (`%LOCALAPPDATA%\McvsOffline\dumps\`, `%LOCALAPPDATA%\CrashDumps\`)
  and the zip of the `AppCrash_ModernCombatVers_*` folders (section 6), each sent separately;
* the two listings and `listing-diff.txt` from `McvsOffline\kit\` (or `%TEMP%\McvsOffline\kit\`);
* your checklist notes (section 7), with the times and descriptions of every crash and freeze;
* answers to the open WR2 questions, if you remember: did you set the game's Graphics quality to High during the first
  WR2 session and back to Low later; which graphics card(s) Task Manager › Performance shows and which one the monitor
  is plugged into; did you edit `settings.json` by hand to turn on `unlockAll`, or reset your save (your level went
  back to 1 around 14:15)?
