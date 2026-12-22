# Status

What is implemented, how it was checked, what the device tests showed, and the checklist for the next device sessions.
The project is now called **MCVS Encore** (the display name only: the code name `McvsOffline`, the data folders, the settings keys, the `MCVSOFFLINE` code and the repository name are unchanged, so existing saves and installs keep working; the history below keeps the old name). Last updated for build 41's packaging checks (December 2026, on `wip/b41`, version 1.10.1-rc.1): the APK `mcvs-encore-1.10.1-rc.1.apk` and the PC kit `mcvs-encore-pc-kit-1.10.1-rc.1.zip` built twice with the same bytes, the same signing key, the assembly versions unchanged, the PC kit end to end and over a build-40 install (see "Build 41", "Checks (APK, PC kit, PC end to end)"). Before that, build 41's review fixes: an apply is no longer named after a database loaded earlier (the first `Changer` names its own; a fingerprint or a batch with no apply names none), the gate split's samples before the cap add up with the one without a reading among them, the room's slow-apply lines are written after its line, a new longest apply gets a line past the limit of 8, an apply during a thread dump says so, the status line says `this start:` and does not repeat the start's longest, and docs; no IL change, no new setting, no default change; not tried on a device; see "Build 41", "Review fixes". Before that, build 41 part 2: the log fixes of the tester's build-40 report: the gate split counts the start's first sample (no gate reading) before the cap, the status line keeps the page's pause reason, the early resume says "the page's last lease renewal", "(batching off)", the hitch dump marks and recognises the game thread's block, a database after a room is named the player's or a bot's by the game's key (never written), plurals, the settings line says whether each CRM value is the platform default and the turn-on line no longer names build 39; no IL change, no new setting, no default change; not tried on a device; see "Build 41", part 2. Before that, build 41 part 1: the owner answered "Start build 41" after a third-party tester's build-40 logs (their numbers are right; 18 of the 29 fingerprint matches compared only a table count; one CRM apply of 35-96 ms per log that the lines could not explain); log lines and wording only: the room line and the status line name the longest full CRM apply (database, bot, cells, rows, indexed or scanned, the GCs during it), an apply of 20 ms or more gets a line with what came right before it (at most 8 per start), the fingerprints of databases without CRM cells say "table count only", the status counts them apart and puts the cells outside "longest", the fingerprint's cost is now the phone's; no IL change, no new setting, no default change; not tried on a device; see "Build 41". Before that, build 40's packaging checks (December 2026, on `wip/b40`): the APK `mcvs-encore-1.10.0.apk` and the PC kit `mcvs-encore-pc-kit-1.10.0.zip` built twice with the same bytes, the same signing key, the assembly versions unchanged, the PC kit end to end and over a build-39 install (see "Build 40 as a whole"). Before that, build 40's version review fixes: two reviews of the version commit, no bug that breaks behaviour or compatibility; the assembly versions read again, unchanged (0.0.0.0 for the shipped server DLLs, 0.1.0.0 for the tools); fixed: a release candidate can now be built (`McvsPrerelease`; the file version stays four numbers), the release-candidate rule no longer contradicts itself (1.10.0 is handed out as it is, by the owner's "Use 1.10.0"; a fix build after a handed-out build always gets a new version), the landscape in-game header shows "1.10.0 (build 40)" too, old builds show their version ("MCVS Encore 1.7.0 (build 37)"), the patcher's copy of the version rule matches the server's on hand-edited values, a fresh build's PC kit carries the server DLL, and docs; not changed: the OLDER BUILD texts keep build numbers; see "Review fixes (version scheme)" under "Build 40". Before that, build 40's version scheme: build 40 is **version 1.10.0**. Asked "Ship build 40 as 1.10.0, with build 29 as 1.0.0?", the owner answered "Use 1.10.0". MCVS Encore now uses Semantic Versioning 2.0.0 with build 29 (the 1.0 release) as 1.0.0; people see "MCVS Encore 1.10.0 (build 40)", machine fields carry "1.10.0+40", and the build number stays; build 37's bare build number as the version was a misunderstanding and is replaced; every older build heading below now names its version; new: `CHANGELOG.md` and `docs/RELEASING.md`; old saves, logs and PC installs still read; the assembly versions are unchanged; no tag pushed; see "Version scheme (1.10.0)" under "Build 40". Before that, build 40's review fixes (December 2026, on `wip/b40`, stacked on build 39's PR #29): two reviews of build 40, no bug that breaks behaviour; fixed: the CRM fingerprint's hash could call two tables the same (two sign flips cancelled; the high bits are now spread after every value), the bots' fingerprints are left out of the room's times (comparable with build 39; a HITCH still includes them), nothing is hashed past the 16-line limit, the line outside a bot room says "the player's" only before the first room, the help's evidence says what the tester measured (no spawn hitched in 3 matches against 3 of 3), plurals, no cell hashed past the cell limit, the hitch dump's room line measured against Mono's dump itself and written only when it ran, the closing line's cause called inferred, a background carried into a page pause waits for the build-38 grace, TS Worlds not followed to their close counted, a flaky watchdog test, docs; rejected with reasons: the PC wording on non-game hosts, a version compare for the marker; left for the owner: a PC A/B, the Downloads names in UTC, the version scheme; no IL change, no default change; not tried on a device; see "Review fixes (after part 2)" under "Build 40". Build 40 part 2 (December 2026, on `wip/b40`): the logging fixes of the third-party tester's build-39 report (log lines only, no IL change, no default change): the frame lines' gate split counts only the samples that knew the FPS cap; one background line per page pause; the hitch dump's closing line names the left-out thread blocks and says when the game thread's block is missing (Mono's dump has no thread ids, so it cannot be picked out by id), and a line says whether the dump completed inside the bot spawn room; every line limit that drops lines is counted on the room or status line; the CloseRoom line says changer sets applied against stored by the batch; the two save lines name their time anchors; the thread-dump files' names in UTC; one line per TS World created and closed, with its callers; plurals; the compact status line not done; not tried on a device; see "Build 40". Build 40 part 1 (December 2026): the owner answered "On for Android only": `embedded.crm.batchNewDatabase` and `embedded.crm.indexedApply` are on by default on Android (no "Experimental" badge; a stored false of build 39 is turned on once, with one line and the marker `embedded.crm.defaultsVersion`, following the owner's build-38 precedent) and off and experimental on PC (no migration); still not members of Faster match start, not changed by the diagnostics mode; the schema's first per-platform default; from a third-party tester's build-39 A/B on a phone (the bot spawn 886.4 against 511.2 ms per room, spawn hitches 3 of 3 against 0 of 3, 71 of 71 new databases batched, no errors); a deterministic CRM fingerprint of each new per-user database's final CRM tables after its load (the player's at every start, the bots' on the `bots: CloseRoom` line in the diagnostics mode, a status part; 28.4 ns per cell on the development machine), through one call more in the `crmtables` helper (no game method changes); the batch's help names the player's databases too; not tried on a device; see "Build 40". The owner's answer on build 39 (December 2026, on `wip/b39`): the `[exit]` history keeps its times ("Keep exit times"); see "Decided by the owner" under "Review fixes (after part 2)" in "Build 39". Build 39's checks (December 2026, on `wip/b39`, stacked on build 38's PR #28): the APK (same key, reproducible), the PC kit (reproducible) and a PC end to end (install, verify, status naming build 39, ILVerify unchanged on six DLLs, reinstall the same bytes, uninstall restores) pass; see "Checks" under "Build 39 as a whole". Build 39's review fixes (December 2026, on `wip/b39`): two reviews of build 39 (the CRM changes, part 2's diagnostics), no bug found; fixed: the docs name the batch's assumption (no other thread sets a new database's Changer during the event) and every difference of a failing final apply, the batch line says `the last changer is applied once now`, a scan's rows are counted with a reference loop (about 2-3 % of a scan on the development machine, on the scan side only), the index keeps no table after a full apply and drops a map sized for a much larger table, the CRM test compares the TablesLoaded count, the page's lease ends at a match start only with the browser closed or frames running (no false background line behind an open browser), a status line at the first minute after a match, the diagnostics mode's minute only in the foreground, free-text setting values print as their length in bootstrap.log, the 100 ms cap is called inferred, the staged physics row reads `Off (unsaved)` and text values come unquoted; no IL change, no new default; left for the owner: the `[exit]` history's times; not tried on a device; see "Review fixes (after part 2)" under "Build 39". Build 39 part 2 (December 2026, on `wip/b39`): the rest of the build-38 device report's list, no IL change and nothing new on by default: on Android the page's watchdog lease ends once the game runs again (a match begins, or the browser is closed and frames run for 3 s; never a share lease; PC unchanged), the step gate's summary in Stopwatch ticks per thread with a wait histogram and each frame sample split by game-thread gate waits (for a later stepGateMode auto A/B), the FPS cap in words and the late share against it, the status line's frames part since the last status line and a status line every minute during a match, a shadow-mode line per match-end save (would a reuse keyed on state have been right; nothing skipped), a leftover physics A/B named in the WARN, the status and the page with a one-tap reset to the defaults, the mirror's and the page's lines in bootstrap.log, at most one dump per start for a hitch inside a bot spawn, the notification date and the leaderboard bucket out of the logs; not tried on a device; see "Build 39" (part 2 and "Build 39 as a whole"). Build 39 part 1 (December 2026, on `wip/b39`, stacked on build 38's PR #28): from a third-party tester's build-38 logs (issue 21), every full CRM apply of a bot spawn is timed and counted on the `bots: CloseRoom` line (applies, cells, rows walked, changer sets, new per-user databases, per room and per bot), small phases are named, the watchdog's context names the generated profile, a room whose crm lines hit their limit gets a summary; the owner decided that the CRM chain may change only behind settings that are off by default, not turned on by the diagnostics mode and not members of Faster match start: two experimental settings, `embedded.crm.batchNewDatabase` (a new per-user database's changers applied once) and `embedded.crm.indexedApply` (rows found through an index), `crmtables` IL on both builds, tested equal to the game's on the real engines; no device effect claimed; not tried on a device; see "Build 39". Build 38, the owner's answer (December 2026, on `wip/b38`): the once-only turn-off of a stored `dataDiagnostics: true` stays ("Keep the switch-off"); see "Decided by the owner" under "Review fixes (after part 2)". Build 38's checks (December 2026, on `wip/b38`, stacked on build 37's PR #27): the APK (same key, reproducible), the PC kit (reproducible) and a PC end to end (install, verify, status naming build 38, ILVerify unchanged on six DLLs, reinstall the same bytes, uninstall restores) pass; see "Checks" under "Build 38 as a whole". Build 38's review fixes (December 2026, on `wip/b38`): two reviews of build 38; fixed: the page's report no longer renews the watchdog's page lease (it kept the watchdog paused through a Save now's game save), the in-game browser's own pause of the game's activity is no longer logged as a background (after a lease a flag still set counts only after 3 s), the report's frame gaps skip the time the page was hidden, the exit's copy waits only for what is left of its 2000 ms, a copy on demand whose lock was busy is retried, the previous start's Downloads copies are scanned again at the next start, the watchdog's snapshot no longer waits for the bot hooks' lock, a match closed by the next one gets its slow-hook line, the report's error text drops separators and bidi controls, a hitch's forced CPU read stays out of the status window, the emote test alone no longer marks Dynamic bots Unsaved, Faster match start at Custom notes the missing skins, wording and checklist fixes; the `dataDiagnostics` turn-off is left for the owner to confirm; no IL change, no new default; not tried on a device; see "Review fixes (after part 2)" under "Build 38". Build 38 part 2 (December 2026, on `wip/b38`): the rest of the build-37 log's fixes: the Downloads copies are also made at once by the exit's "flush the logs" step, after each settings Save and at the start of each pause (each start's last seconds were missing there); each status line has the CPU of its window (mean MHz, lowest cap, the game thread's share on the fastest cluster); a match's closing line names its level; one `bots: slow hook calls match N` line gives the time and kind of any single bot hook call of 8 ms or more; the watchdog sees a background that began while the page was open; the page sends one session report when it hides (boot times, layout, look, the blur's `@supports`, errors, frame gaps), logged as one line; `(1 in progress)` on an open hitch; the R3-A spike line is gone and a listener fault is written once to logcat; the docs prefer the Downloads files to a logcat; no IL change, no new default; the owner reports that build 37's page looks fine and performs well; not tried on a device; see "Build 38" and "Build 38 as a whole". Build 38 part 1 (December 2026, on `wip/b38`, stacked on build 37's PR #27): the owner decided "Keep spawn speedups on": Dynamic bots now controls only how bots play (off also turns the emote test off), and the three spawn speedups (`fastSpawn`, `generatedProfile`, `cheapUnlock`) are a master of their own, Faster match start (Gameplay › Matches, on; no migration); the bot log fixes of the owner's build-37 log (`bot lives` counted per death, the operators line from one look at the match end, the probe's merc at the send, a tick cost line with personalities off, the pump's lock wait apart, a STALL inside a bot spawn says so, wordings); `embedded.bots.dataDiagnostics` off by default (a stored true of builds 36-37 turned off once); two more marks in the bot spawn (`botspawn` IL); the owner reports that build 37's page looks fine and performs well; not tried on a device; see "Build 38". Build 37's checks (December 2026, on `wip/b37`, stacked on build 36's PR #26): the APK (same key, reproducible), the PC kit (reproducible) and a PC end to end (install, verify, status naming build 37, ILVerify unchanged on six DLLs, reinstall the same bytes, uninstall restores) pass; see "Checks" under "Build 37 as a whole". Build 37's review fixes: two reviews of build 37; fixed: a page loaded before the game's own settings save could overwrite another page session's save (the remembered fingerprints are now dropped at every write of the page), the settings tabs stayed live over the repair panel, a master that needs one that is off showed its switch on, the bars on 254-286 px screens get tight (a one-line Save bar), the import file's Check result scrolls into view, the desktop sidebar follows the glass rules, the PC kit's `status` and `--help` name the build, a slow bot's line names the generated profile, and wording and docs nits ("Automatic", "Restart · N", Home › Details); no IL change, no new default; not tried on a device; see "Review fixes (after part 3)" under "Build 37". Part 3: the fixes from the owner's build-36 log: the emote "seen on the player's World" count now subscribes the player's World from the host (the owner saw the ally Thanks and heard enemy voice lines; the log said 0), with a subscription line, the raw client events and why any was not counted, per-trigger draws, wins, sends and suppressions and the player's deaths; per-match cost counters (calls and time, no allocation) for `botpersona`'s tick, Sample, Apply and sites, the emote pump and handlers and `botmercs`' hooks, to find why combat frames were slower than build 34; the duplicate grant logged; no false STALL in the background (Android sets only `Interrupted`); the Downloads copies recreate a vanished folder; the data line finds bare component names; no false "edited outside the page" after the game's own settings save; a failed store purchase is one line, not an exception report; `respawns` is `OnRespawn hook calls` next to `bot lives`, the template phase is named after the generated profile; no IL change, no new default (`dataDiagnostics` stays true until a log shows the corrected line); not tried on a device; see "Build 37", part 3 and "Build 37 as a whole". Part 2: the settings page is rewritten in the owner's "Liquid glass, redesigned" look from the server's new layout (glass header, navigation, Save bar and dialogs over solid content; Home with the status at a glance; the four feature tabs with master switches such as Dynamic bots that turn several keys on or off in one Save, Custom when a part leaves its preset, and the fine-tune tabs with "No effect while … is off"; Saves, Logs and More keep everything the old page did; Glass, Frosted or Solid and the Motion choice are saved as settings; layouts for the game's landscape browser, a phone in portrait and a desktop; light and dark from the device; the page limit is now 256 KB); checked with the smoke harness against a live server and in a headless browser at five sizes, not on a device; see "Build 37", part 2. Part 1: the owner decided that the current builds are release builds, so the build number is now the version (replaced in build 40 by version 1.10.0, see "Version scheme (1.10.0)"): everything a person sees says "MCVS Encore build 37" (the page's Status and About, the log start lines, the PC kit, save exports), machine fields carry "37", nothing says "dev", the assembly versions are unchanged, and old "0.1.0-dev" saves, install manifests and log lines are still read; the server also serves the layout of the owner's chosen settings-page redesign ("Liquid glass, redesigned": four feature tabs with master switches such as "Dynamic bots", fine-tune tabs, Advanced grouped, a Developer tab; no key renamed or removed) and two new page keys, `admin.appearance` and `admin.motion`; the page itself is rewritten in part 2; not tried on a device; see "Build 37". Build 36's checks (December 2026, on `wip/b36`): the APK (same key, reproducible), the PC kit (reproducible) and a PC end to end (install, verify, status with 28 patches, ILVerify unchanged on six DLLs, reinstall the same bytes, uninstall restores) pass; see "Checks" under "Build 36 as a whole". Build 36's review fixes: two reviews of the four parts; fixed: the match's duplicate bot now leaves the player's operator at its next death (it could keep or even take it), a dead bot without a character re-picks once per death instead of once per match, no phantom operators line after a match ended, part 4's DefaultProfile check fails closed when it throws, the personas no longer move the difficulty row's cover, target choice and strafe delay nor (biased low) the strafe speed, a game write between two persona sites is kept, the "killed the player" emote waits once the player fights again after respawning, a selection of `botloadout` without `botspawn` (or `botemotes` without `botpersona`) is refused up front; docs no longer claim the same average strength beyond the aim; not tried on a device; see "Review fixes (after part 4)" under "Build 36". Build 36 part 4: a fourth new default patch, `botloadout` (Game.dll, Android and PC; needs `botspawn`), makes each bot's profile from the game's own `DefaultProfile.tx` plus only what a bot uses of the player's (merc entries with level and Xp, mods, weapons, accessories, gear slots and the gears they use, MMR, trophies, Xp, division, league; summarized once per room from the live profile with the game's own converter; no owned signatures; skins and camos drawn from the player's owned ones; the displayed operators unlocked without the game's build of every merc), checked per room at run time with build 35's copy as the fallback (reason on the `bots: CloseRoom` line); settings `embedded.bots.generatedProfile` (true), `loadoutVariety` (true), `weaponVariety` (false), `cheapUnlock` (true); estimated, not measured: the bot-spawn stall about 2.3-3.2 s, still a multi-second freeze; not tried on a device; see "Build 36" and "Build 36 as a whole". Build 36 part 3: a third new default patch, `botemotes` (Game.dll, Android and PC; needs `botpersona`), lets bots use the game's emotes now and then, calmly: an enemy bot may wave (and sometimes laugh) after it killed the player, ally bots may call out their ultimate (at most once per bot per 4 minutes), a capture or a thank-you; silence-heavy draws by temperament, at most 3 audible emotes per minute for the whole match on `normal` (ally first-person lines included), nothing while the bot is in danger or the player took or dealt damage in the last 4 s; sent only from part 2's tick on the GS World, never from an event handler; no game method changes (a helper with event handlers and accessors; the three emote methods fingerprinted); settings `embedded.bots.emotes` (off, calm, normal, lively; normal) and `embedded.bots.emoteProbe` (false); one `bots: emotes match N` line per match; not tried on a device (whether the player sees and hears enemy emotes is the open question); see "Build 36". Build 36 part 2: a second new default patch, `botpersona` (Game.dll, Android and PC), gives every bot of a match a play style and a temperament (aim still from the game's difficulty row, spread within ±10 % with each team's mean unchanged; since the review fixes the row's cover, target choice and strafe delay are kept and no style changes the strafe speed; the behaviour knobs' effect on strength is not measured; health, damage, upgrades, elixir, ability use and respawn delay never touched; at most one Hunter per team, in every mode; a mood per life), re-applied after every difficulty row, table load and respawn without compounding; one `bots: personas` line per match and one `bots: persona results` line at its end; settings `embedded.bots.personalities` (true), `personalityJitter` (0.15), `bodyguard` (false); not tried on a device; see "Build 36". Build 36 part 1 (on `wip/b36`, stacked on build 35's PR #25): a new default patch, `botmercs` (Game.dll, Android and PC), makes every bot prefer an operator no other player of the match plays (the player's included), within the game's own filters and class cap (a short pool or the class cap can still give a shared one), with a rare budgeted same-team duplicate (0.02 per bot, at most one per match); a bot re-picks only while dead, and its death-cooldown swap follows the same order; one `bots: operators` line per match and a once-per-start `bots: data` line (the AI tables, the operator cooldown, the respawn delay, DefaultProfile.tx's parts) for parts 2 to 4; settings `embedded.bots.distinctOperators`, `avoidPlayerOperator`, `duplicateOperatorChance`, `dataDiagnostics`; nothing of it is tried on a device yet; see "Build 36". Build 35 (December 2026, parts 1 to 3 and the review fixes on `wip/b35`; the APK (same key) and the PC kit are built and the PC end to end on the Steam files passed): build 35's first part makes the bot spawn of a match cheaper with a new default patch, `botspawn` (Game.dll, Android and PC): the bots one `CloseRoom` spawns share one read of the human's profile text and each gets its own copy of it (`TNode.Copy`, the same tree a read of its own gives; the owner's build-34 log: 7 reads, 1.3 s of a 5.7 s stall; a copy costs 57-74 % of a read on the development machine, so the gain is estimated at about 0.2-0.4 s, the check of the read for a declared base not counted; a room of one bot gets slower), with a switch `embedded.bots.fastSpawn` (default true), and times every phase of the bot spawn in one `bots: CloseRoom` line per match to find the 3.8 s no log explains yet; its second part looked for a cheaper match-end save that never loses progress and found none it can prove: the GS World's second save at the match end (CloseConnection) is an independent save that acts as the retry when the match-over save fails, and its merge request carries the play time since the first one (so neither its check nor its merge can be dropped), and nothing proves that the profile cannot change between the two saves (so its `FromObject`, about 1 s on the S22, stays); it adds a diagnostic line instead (`profile: repeated save`: whether a save's new profile text is the same as the previous save's, and whether it was compared before the previous save's text was the saved one) so the next device log says whether a skip would have been safe; no IL change, no new setting; its third part fixes the diagnostics
the build-34 log found wanting: a `[status]` line (and the logs flushed) at each pause (the app going to the background, the MCVS
Encore page), the first HITCH snapshot's busiest threads (a CPU baseline), the `[exit]` times in UTC with a `Z`, a bootstrap.log
line and a status count for every exception report written, one `patch witnesses:` line naming `botmove`, `crmtables`, `jsonnorm`,
`templates`, `gsautosave`, `fastsave` and `botspawn` on both platforms, each CPU cluster's current cap (`scaling_max_freq`) and the
CPU the game thread last ran on in the device lines (Android), the large normalizes counted by section, and the wording and docs
fixes (no IL change, no new setting); the review fixes end a room at `CloseRoom`'s own catch (an exception in the bot loop no
longer leaves the room and its kept read open), load the kept read once per bot, count a save's late recheck as no new text,
find `@layers` in single-quoted names too, and correct the docs (the gain estimate above, a room of one bot, the pause lines
need the watchdog); nothing of it is confirmed on a device yet; see "Build 35". Build 34 (December 2026, parts 1 to 3 and the review fixes on `wip/b34`, open as PR #24): build 34's first part fixes the log bugs the owner's build-33 log on the Galaxy S22 showed (each automatch was counted as two matches, the last match never got its closing `frames:`/`physics:` lines, the game thread's name printed as `''`/`?`, the game definition's `FromObject` counted as a profile save) by counting one match per GS World, and filters the game's listener fault that left a false exception file (a NullReferenceException in `StreamReader.ReadBufferAsync`), with a line in bootstrap.log; its second part puts the phone's thermal status (Android's PowerManager, through JNI) and the CPU frequency of each cluster (sysfs) in the `[status]` lines, the HITCH snapshots and each match's `frames:` line, read by the watchdog thread only (Android only; PC says `device: not measured on this platform`); its third part makes every profile save cheaper with a new default patch, `fastsave` (Gameloft.OnlinePlatform.dll, Android and PC): `ProfileSection.IsModified` answers without a normalize when the saved and the new text are the same (not modified) or, for the gameProfile, differ in length (treated as modified), and the game's request log lines get a summary of long parameters instead of the URL encoding of the whole profile (the body is unchanged), with a switch `embedded.profile.fastSave` (default true); the review fixes keep every other profile section on the game's compare, count a match's autosaves only during it, read the device after the game thread in a HITCH snapshot, close a thread-name race, filter a mix of the two listener faults, read a CPU cluster offline at the start again, and correct docs that claimed more than the evidence (the JIT cost of the dropped AOT image is an inference); the APK (same key) and the PC kit are built and the PC end to end on the Steam files passed; nothing of it is confirmed on a device yet; see "Build 34". Build 33 (December 2026): build 33 answers issue #21 (FPS dips in combat on a 120 Hz phone): in its first part the thread dumps at hitches become opt-in (`diagnostics.hitchDumps`, default 0), server.log records at `info` instead of `debug` (a stored `debug` is changed once), a "Diagnostics mode (for bug reports)" switch turns both on for 3 starts, and the watchdog logs a frame-time summary per match and the `json normalize` lines say where they ran; in its second part a new default patch, `gsautosave`, leaves out the GS World's periodic profile autosave during a match (`embedded.profile.gsMatchAutoSave`, default false; the match end still saves); in its third part the `[status]` lines and one line per match count the physics steps on the game thread and on other threads (their time, the step gate's waits, the overlaps), and a test-only `embedded.physics.stepGateMode` is added (`always` by default, the gate unchanged; `auto`, `off`); the APK (same key) and the PC kit are built and the PC end to end on the Steam files passed; nothing of it is confirmed on a device yet; see "Build 33". Build 32 (November 2026): build 32 removes the quadratic name scan of the game's template reader, which froze agent selection for 27.7 s in the owner's build-31 log (each of the 7 bots read the human's unlock-all profile again, about 4 s each; profile loads and reloads use the same reader; to be confirmed on a device), takes the same kind of scan out of the profile saves' writer and the profile loads' merge with the default profile (the
same text and tree; their gain on a phone is not measured yet), answers a profile lock left by a start that was killed as
released (the 7.4 s ownership loop at boot; to be confirmed on a device), names the World and callers of every profile
save in the log, and takes managed thread dumps at the first hitches of a start; see "Build 32". Build 31 removes the main cost of the stutter every 5 s during agent selection (each bot the match adds made the game parse `MCVS_Meta.xlsx` three times; a file read before is now restored from memory; to be confirmed on a device, see "Build 31" for the per-bot work that is left) and says in the log when the watchdog is off by the settings; see "Build 31". Build 30 removes two hitches of ours (the game no longer reloads `MCVS_Meta.xlsx` at every match, and a profile save normalizes its JSON once instead of four times), adds a hitch probe for the rest, and ships the in-match bot names off; see "Build 30". Build 29 is **the 1.0 release** (players already use it; the owner approved every open device check of builds 22-29 except the Cosmetic crate, which they confirmed with their build-30 report): build 29 replaces the generic gamer tags with about 2,000 hand-written names; see "Build 29". Build 28 gives the leaderboard rivals gamer-tag names and their own emblems, and the in-match bots thousands of names; see "Build 28". The owner confirmed build 27's bot fix on Steam. Build 27 fixes the Steam bots (a resting bot could not start on frames shorter than 1/60 s) and adds a Steam frame rate setting up to unlimited; see "Build 27". Build 26 starts normally when another program holds the server's port (it moves to a free one and everything follows); see "Build 26". Build 25 brings the project's own launcher icon (the owner's art), a dark red launch screen and a new background for the game's data installer (kept outside the repository); see "Build 25". Build 24 keeps ABOUT centred on the return from a tab (the owner's build-23 log: the tile just tapped was still in its pressed animation and our width check refused it); see "Build 24". Build 23 fixes what the owner saw on the phone in build 22 (the PERFORMANCE title drawn over its icon, ABOUT right of centre, a small stutter on the gear tap) and adds timings to the `settings menu:` log lines; Steam is unchanged apart from log text; not yet tested on a phone or on Windows; see "Build 23". The Steam bots' report (they idle at spawn and sometimes stop moving) is open: its investigation was stopped before any result, see "Build 23". Build 22: on the owner's phone build 21 still flashed
MORE GAMES and the FORUM tile on a return to Settings; build 22 no longer races the game's own `setup()`: on the phone
its stock writes are made to draw nothing (the engine's text remap turns FORUM into PERFORMANCE, the icon is out of its
reach, the removed tiles are off the panel, ABOUT stays at the game's own place on the bottom row), prepared before
`setup()` runs; a new switch, **Lay out Settings before it is drawn** (`admin.settingsMenu.sameFrame`), turns that work
off, and turns itself off after a start that ended inside it (one `same frame skipped` line). Build 21: build 20 fixed the stock Settings menu after
a return, but the stock menu still flashed for a split second before our layout; build 21 lays the grid out inside the
frame of the return itself (from a Flash native the game's own `setup()` calls after its last stock write:
`GetPlatformId` on the phone, `GetLanguage` on Steam), so no frame draws the stock grid, keeps build 20's run as the
safety net, and says per return whether it landed in the same frame (`same frame: laid out`, `stock grid drawn 0
frames`); it also removes the Practice tile and its `bottile` patch (an old `settings.json` loads as before); not yet
tested on a phone or on Windows; see "Build 21". Build 20: on the owner's phone and PC build 19's
shorter Settings menu showed on the first entry, but the stock menu came back after a tab and Back; the game's code puts
the stock grid back on every return and build 19 laid it out once per return, with no second try; why that one try failed
on the device is not known; build 20 tries again on the following frames, lays the grid out again when the stock grid
comes back, and logs per return what it found (`settings menu: focus-in …`); not yet tested on a phone or on Windows; see
"Build 20". Build 19: the game's Settings menu without the tiles
that cannot work offline (both platforms), and on the phone the Steam version's PERFORMANCE page (graphics, antialiasing,
screen scale, frame rate limit up to 120, low resolution maps) with GRAPHICS SETTINGS and FRAME RATE LIMIT out of
Gameplay Settings; not yet tested on a phone or on Windows; see "Build 19". Build 18: on the owner's PC build 17 still ran the
game's own `Game.dll` (`store NO, inbox NO`) although every other file came from `McvsOffline\bin`; the cause was most
likely MCVS Offline's own start code, which loaded `Game` by a partial name before the game did; build 18 no longer
loads any game assembly itself and logs who loaded one from the game folder; see "Build 18". Build 17: the big unlock
codes froze the inbox (one inbox message with thousands of rewards); the codes now go straight into the inventory
ledger, and the new `inbox` patch bounds the inbox for any message, also one already in a profile; see "Build 17". Build 16 (PC only, no APK): the
build-14/15 PC config most likely made Windows start the game without MCVS Offline (the owner's "game fails to
connect"); build 16 writes the WR2-proven config again and says when a start ran without us; see "Build 16 (PC only)". Build 15: rotating Special Events (the Battle menu's Arena box,
filled with bots, a new mode every day, or one pinned mode), an optional Practice tile (off by default; removed in build 21) and the
corrected match-mode docs (the full-reward bot match is Battle › Classic multiplayer); server only, not yet tested on
a phone; see "Build 15". Build 14: the PC port's fixes after the second Windows round (WR2:
the game ran its own `Game.dll`; build 14 loads ours and says when it does not, and captures crashes and freezes),
ready for the third Windows round, plus small shared log and page changes on Android; see "Build 14". Build 13 (not
yet tested on the phone): the Android 'game' manifest flags, a Settings › Account menu with only Redeem code and MCVS
Offline, log cleanup at every start; see "Build 13". Before that, build 12 and device test 9 (the owner's Galaxy S22,
Android 16): the ASTC HD data pack and the graphics profiles work, and builds 10 to 12 (target Android 15) install and
play; see "Build 12 and device test 9". Before that: the build 11 device test (the HD installer could not write in `McvsOffline/hd/`; fixed in build
12). The build 11 plan put HD textures into `Data/` ("Build 11 (plan)"). On build 10 the HD texture probe showed that
route B fails and route A works. Build 10 targets Android 15 and adds graphics profiles and the PC test kit ("Build
10"). Device test 8 tested the MCVS Offline page ("Device test 8", "Build 9"). The Cosmetic crate starts on 2026-11-09
and is not yet tested on the phone. Not yet merged into `main-dev`: builds 13 to 22 (the PC port, the Android
'game' manifest flags and build 17's unlock-code and inbox changes are on `wip/pc-port`). Earlier: device tests 6 and 7 on the same S22 ("Build 8", "Build 7", "Device test 6").

**Summary:** the Federation server is complete for the offline single-player goals and passes its full test suite, including a
conformance harness that runs the game's own client libraries against it (the count of the last full run is under
"Checked" in the newest build's section). Device test 1 put the player build (patcher +
embedded host) on a phone for the first time and found two blockers (a stall with the internet on, a crash of the headless
TS World). Build 2 fixed both: in device test 2 the whole boot chain up to the TS handshake ran, and the TS World loaded its
level. Then the game hung on "connecting", with the game thread asleep in a futex. Build 3 gave the server Worlds
single-threaded physics, let only one World step at a time and added thread dumps to the watchdog: **in device test 3 the
game booted to the menu and played matches**; it found two crashes (unlock-all, the shop), fixed in build 4. **Device test
4: boot, bot matches, saves, the shop and the unlock codes work**; open were the installer stalling at 0 MB / 0 % on a
copied `Data/` folder and the avatar editor freezing after unlock-all. Build 5 adds the offline data install, an optional
64-bit-only APK (`--abi arm64-v8a`; 32-bit is kept by default again) and live ops (weekly division seasons, daily missions, weekly events).
**Device test 5: live ops and the copied-data install work**; leaving the firing range took ~11 s on "connecting to the
server". Build 6 makes the CRM document the game reloads there ~78% smaller for an unlock-all profile: **in device test 6
the return to the menu was fast**, and a thread dump finally caught the kill-signature screen freeze, which build 7 patches;
**device test 7 (builds 7 and 8): the signature screen is fast and the debloated build works.** Build 9 adds the
in-game MCVS Offline page: settings, saves (also from one phone to another) and logs, without a PC (**device test 8:
it works**), and the Cosmetic crate, a play path for the ~600 items that never had a source (from 2026-11-09). Build 10
targets Android 15 (no Play Protect "older version" warning; the game's Java code adapted), adds graphics profiles, an
HD texture probe and a Windows test kit for the Steam version. Build 11 installs HD textures converted from the Steam
version into the game's own data. Build 12 accepts a full ASTC data pack with 2,215 PC textures in it: **device test 9:
the HD textures and the graphics profiles work, at the same frame rate as before**, and builds 10 to 12 (target Android
15) installed and played fine.

## Build 41 (1.10.1-rc.1, December 2026): the slowest CRM apply shown, and the fingerprints of databases without CRM cells marked (part 1); the log fixes of the tester's build-40 report (part 2); the review fixes

On `wip/b41` (`McvsVersion.Build` is `41`, version 1.10.1-rc.1; it starts from `wip/b40` = build 40 at `78617d6`). Build 41 acts
on a third-party tester's build-40 logs from a phone (PR 30). Nothing here is tried on a phone or on Windows yet, and no device
effect of build 41 is claimed.

**Decided by the owner (build 41).** Asked "Start build 41 with the slow-apply logging, the fingerprint wording and the log
fixes?", the owner answered **"Start build 41"** (December 2026). So build 41 changes log lines and their wording only: no
behaviour change, no new setting, no default change, no IL change. Still open for the owner, not part of build 41: the bots'
fingerprints outside the diagnostics mode, a per-setting A/B and a PC A/B before any PC default changes, a faster generated
profile, the match-end reuse's step 2, a stepGateMode `auto` A/B, the compact status line.

**Version.** Build 41 is a fix-only build after the handed-out 1.10.0, handed out before its branch is merged, so it is
**1.10.1-rc.1 (build 41)** (`docs/RELEASING.md`, "Tags and release candidates"): `McvsVersion` 1.10.1, `McvsPrerelease` rc.1,
`McvsBuild` 41, the same in `McvsConstants.cs`; machine fields carry "1.10.1-rc.1+41", the tools' file version is 1.10.1.41.
The deliverables are `mcvs-encore-1.10.1-rc.1.apk` and `mcvs-encore-pc-kit-1.10.1-rc.1.zip`. The table of old builds
(`McvsConstants.cs`, `PcReportText.cs`) now lists build 40 too, so a bare "40" reads "1.10.0 (build 40)".

### What the tester's build-40 logs showed

Three logs from one phone (a Galaxy S26 Ultra): a first start over an older build with both CRM settings on and the
diagnostics mode off, then the diagnostics mode with both settings off, then with both on. One bot room and one match per log.
The device report is kept outside the repository; nothing of the logs is copied here (they hold player names and ids).
- **The tester's numbers are right.** Every number they quoted is in the logs. Some framing went too far: not every checklist
  item was done (the page and Home step, the dump file, the same map in both halves, the PC part); "bit-for-bit" for all 29
  fingerprints (see the next point); the 100.0 ms cap wording is build 39's, not a build-40 fix; the first log had 2 boot
  hitches before the probe was armed; the start right after the migration is not among the logs.
- **The fingerprints matched, 29 of 29, but 18 of them compared only a table count.** MCVS_Gameplay, MCVS_AI and
  MCVS_Notifications have no CRM cells, so their fingerprint hashes only their table count (the same in both modes by
  construction). The 11 real content checks are MCVS_Meta (10: the player's, the bots', one after the room) and MCVS_System (1).
  MCVS_Meta holds all the CRM work of the bot spawn, and its fingerprint was the same with both settings off and on: for the
  tables its final changer names, the batch's one indexed apply gave the same rows as the game's own sequence, on that phone.
- **One slow apply per log.** Every build-40 log has one full CRM apply of 35-96 ms, while the others take about 2 ms with the
  settings on. Build 39's log with the settings on had none over 7 ms. In the diagnostics log with both on it was inside the
  room (bot 1's MCVS_Meta, by the timestamps), and it made the room's 7 applies take 45.5 ms instead of about 11 ms. The
  report's guess is a GC or scheduling pause (inferred: that room had a gen1 GC, the first log's room none; the room with both
  off had two and no unusual apply); the lines could not say.
- **The fingerprint's cost on that phone** (one phone, its sessions of this test): about 22 ns per cell warm; 2.2 ms for the
  21 bot databases of a 7-bot room (99,645 cells, nearly all MCVS_Meta); the first fingerprint of a start 0.4 ms (STATUS feared
  3.8-4.1 ms from the real-engine test); the first MCVS_Meta 1.1-1.8 ms, later ones 0.3-0.4 ms; the player's at a start 1.8-2.9
  ms in all.
- **The room times.** The settings on saved about 397-436 ms per room against off, as in build 39. One room per side, on
  different maps; a hitch dump ran inside the room with both off.

### Part 1: the slowest apply, the table-count fingerprints, the phone's cost

**What changed** (`hosts/embedded/GameDataHooks.cs`, `hosts/embedded/EmbeddedHost.cs`; log lines only).
- *(a) The longest full CRM apply* (report section 4, 6.8, candidate 1). Each full apply now keeps a record: its time, the
  database's file, where it ran (`bot N` of the room, or `outside the bots`; outside a room `before the first one: at the
  start` or `after N bot rooms`), the cells it looked up and the rows walked during it, `indexed, N cells by index` or
  `scanned, no cell by index`, and the GC count change per generation (`GC.CollectionCount`, gen0 to gen2 as far as the
  runtime has them; Mono's SGen has gen0 and gen1) or `no GC during it`. The timer still brackets only the game's
  `ApplyCRMTableChanges`: the counters and the GC counts are read before the timer starts and after it stops, so the room's
  totals keep their meaning. The database is known from the CRM work that came right before the apply on the same thread: a
  restore from memory, a read from disk and parse, or the end of a new per-user database's batch (each names its file);
  otherwise `a database not known`. The counts are the process's counters during the apply (another thread's apply at the
  same time would add to them; none was seen in the logs).
  - The room line's CRM part: `CRM applies 7 full (45.5 ms; 11158 cells, 21357 rows walked, 10955 cells by index), the longest
    35.0 ms (MCVS_Meta, bot 1; 1594 cells, 3051 rows walked, indexed, 1565 cells by index; GC gen0 +1, gen1 +1 during it),
    changer sets applied …` (numbers made up from the report's; only when the room had an apply). The room's "lines not
    written" summary has the same part.
  - The status line's `crm applies: …` part, after the index maps: `the longest apply 35.0 ms (MCVS_Meta, CloseRoom 1, bot 1;
    …); since the last status line: 3 full applies, the longest 4.2 ms (MCVS_Meta, outside a bot room, after 1 bot room; …);
    N of 20 ms or more`. A status line (and the pause status line) starts the next window; a description that is not a status
    line does not.
  - A line per apply of 20 ms or more, at most 8 per start, then once `crm tables: more than 8 full CRM applies of 20 ms or more
    this start: no more lines (…)`: `crm tables: a full CRM apply took 35.0 ms (20 ms or more, line 1 of at most 8 per start):
    Design/MCVS_Meta.xlsx, CloseRoom 1, bot 1, on thread …; 1594 cells, …; GC gen0 +1, gen1 +1 during it; right before it: the
    end of a new per-user database's batch (its one apply), which ended 0.1 ms before it; the previous full apply on this thread
    ended 59.0 ms before it; the last CRM fingerprint on this thread ended 12.0 ms before it (embedded.crm.batchNewDatabase
    true, embedded.crm.indexedApply true)`. "Right before it" is the last CRM work on that thread: a restore from memory, a read
    from disk and parse, the batch's end, a CRM fingerprint, or another full apply. With both settings off the game's scanned
    MCVS_Meta applies take about 15-21 ms on that phone, so some of them get lines; the limit bounds them.
  - `GC.CollectionCount` was already read by the room line and the normalize lines in the embedded build (the game's trimmed
    mscorlib has it); the embedded build passes with no error.
- *(b) Fingerprints of databases without CRM cells* (report 6.4, 6.5, candidate 3's first half). The hash is unchanged (the
  pinned test value too), so build-40 and build-41 fingerprints compare.
  - The line outside a bot room says `table count only (no CRM cells: 253 tables), nothing to compare` instead of `no CRM
    cells: 253 tables`.
  - The room line (the diagnostics mode) lists them in a group of their own after the ones compared by content: `CRM
    fingerprints (21 databases, 2.2 ms left out of the room's times above, 99645 cells hashed): MCVS_Meta 1a2b3c4d (7 bots);
    table count only (no CRM cells, nothing to compare): MCVS_Gameplay 5e6f7a8b (7 bots), MCVS_AI 9c0d1e2f (7 bots)` (values
    made up).
  - The status line: `crm fingerprints: 29 (8 outside bot rooms, 21 in them), 11 compared by content, 18 by table count only,
    4.4 ms in all, 142352 cells (longest 1.1 ms)`. The cells are the total of all fingerprints; build 40 printed them inside
    "longest", as if they were the longest one's.
- *(c) The fingerprint's cost* in STATUS ("Open (build 40)", part 1's cost paragraph and "Open (part 1)") is now the phone's
  (above), marked as one phone and one test.
- *(d) Version 1.10.1-rc.1 (build 41)*, the CHANGELOG entry, the README badge and text, `docs/RELEASING.md`'s examples.

**IL.** None. No patch changes; the Android output pins and the PC hook contract are unchanged.

**Defaults.** None changed. No new setting.

**Log lines (new or changed):** the room line's `the longest … (…)` after the CRM applies; `crm tables: a full CRM apply took
… (20 ms or more, line N of at most 8 per start): …` and its one `crm tables: more than 8 full CRM applies …` line; the
status's `the longest apply …; since the last status line: …; N of 20 ms or more`; the fingerprint line's `table count only
(no CRM cells: N tables), nothing to compare`; the room line's `table count only (no CRM cells, nothing to compare): …` group;
the status's `N compared by content, M by table count only, X ms in all, N cells (longest Y ms)`. Every existing field stays.

**Tests** (synthetic values):
- `BotSpawnHookTests.TheLongestApplyIsNamedAndASlowApplyGetsALine` (new): the room line's longest apply with its database
  (named by the batch's end), its bot and the GCs of a `GC.Collect` inside it; the slow line with what came right before it;
  the status's longest, the window that a status line starts again and a plain description does not; the 8-line limit and its
  one line; the count. `ARoomWithOnlyTableCountFingerprintsSaysSo` (new). The room-line, fingerprint and status tests that
  pinned the old wording follow the new one.
- `GameDataHooksTests.AnAppliesRecordNamesItsDatabaseWhatCameBeforeAndItsIndexUse` (new): a restore, then a parse and a
  fingerprint, name the database and what came before; an indexed apply says `indexed, 2 cells by index` with its rows.
  `TheGcPartNamesTheGenerations` (new). The fingerprint test: `table count only`, `TableCountOnly`, a changer whose named tables
  are all missing is not table-count-only; the hash value pinned as before.
- `VersionTests`: build 40 in the table of old builds (CHANGELOG's "1.10.0"), "1.10.1-rc.1+41" read as people read it; the
  one-source, CHANGELOG and badge tests check 1.10.1-rc.1 and build 41.

- `RealHitchPatchTests.TheSameCellsKeepTheTablesAndRaiseTablesLoadedLikeAReload`: its count of all lines leaves out the
  slow-apply lines (the first applies on the real engine, with the JIT, can take 20 ms or more on a busy machine).
- The real-engine tests find `GameDataHooks.Describe()` by name, so the status line's variant is a method of its own,
  `DescribeStatus(bool statusLine)`, not an overload.

All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`,
`/tmp/mcvs-embed-tests` removed before each run, after a `--no-incremental` build of the solution, the embedded DLL and the
PC server DLL (0 errors):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1739 | 1723 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1770 (207 / 373 / 1190) | 1767 (205 / 373 / 1189) | 3 |
| PcKit | 68 | 68 | 0 |
| PcSpike | 62 | 61 | 1 |

Against build 40's last run: 4 tests more in Embed (the new ones above). The 20 failures are the known environmental ones: 13
need the Android data pack, 2 real-client end-to-end tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`,
`RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`; the PC install's data view.

**Device checklist (part 1).**
1. *The start's first line:* `MCVS Encore 1.10.1-rc.1 (build 41) embedded host starting (…)`.
2. *The player's fingerprints at the start:* MCVS_Meta and MCVS_System say `N CRM tables of M, … cells hashed`; MCVS_Gameplay and
   MCVS_Notifications say `table count only (no CRM cells: N tables), nothing to compare`. The values are the same as in build
   40's logs.
3. *Each `bots: CloseRoom` line:* `CRM applies N full (…), the longest X ms (MCVS_Meta, bot K; …; GC … during it)`. Send the
   room line with the times.
4. *Any `crm tables: a full CRM apply took …` line:* it says which database, where, the GCs during it and what came right
   before it. Send them all, with both settings on and off, and the `more than 8 …` line if there is one. Build 40's logs had
   one slow apply per start; with both off some MCVS_Meta applies of about 20 ms are normal.
5. *A status line after the match:* `crm applies: …; the longest apply X ms (…); since the last status line: …; this start: N
   of 20 ms or more` and `crm fingerprints: …, N compared by content, M by table count only, X ms in all, N cells (longest Y ms)`.
6. *In the diagnostics mode:* the room line's `CRM fingerprints (…): MCVS_Meta … (7 bots); table count only (no CRM cells,
   nothing to compare): MCVS_Gameplay … (7 bots), MCVS_AI … (7 bots)`.
7. *For a tester willing:* one session with both CRM settings off and one with both on, on the same map, the same day, no
   other setting changed, each in two kinds of start: the diagnostics mode for the fingerprints (only the MCVS_Meta and
   MCVS_System ones are content checks), and a start outside it for the room times (the diagnostics mode always takes 3
   hitch dumps). Send all the logs and every start from the first on.
8. *Plurals:* `1 GS World candidate`, `0 of 1 match`, `1 row walked` where a count is 1.

**Open (part 1).** Nothing of it is tried on a phone or on Windows. The slow apply's cause is still not known: build 41 only
makes the log able to tell. The report's other logging fixes (section 6 items 1-3, 6, 7 and 9-11) are part 2's. The APK and the
PC kit are not built for part 1.

### Part 2: the log fixes of the tester's build-40 report

The report's section 6, items 1-3, 6, 7 and 9-11 (items 4, 5 and 8 were part 1). Each was checked against the lines the report
cites and the code that writes them. Log lines and wording only.

**What changed.**
- *(1) The gate split's samples before the cap* (`GameThreadWatchdog.cs`, `FrameStats.Describe`). A window of 64 samples said
  `30 without, late …` and `33 samples before the cap was known`: one short. The start's first poll has no gate reading (there
  is no earlier poll to compare with), and it was in neither count. The count before the cap is now all samples minus those
  that knew the cap, and the ones with no gate reading are named: `(34 samples before the cap was known not in the split; 1
  sample with no gate reading, in neither count (the start's first poll has none to compare with, or the read failed))`.
  Without a known cap the fallback split names them the same way.
- *(2) The status line's pause reason* (`GameThreadWatchdog.cs`). The status window kept the page's paused time, but its reason
  came from the frame histogram, which a match start clears: `paused: no frame samples …` while the frames line said `MCVS
  Encore page open`. The window now keeps its own reasons (each once, at most three, then `and others`) and starts again with
  each status line.
- *(3) The early resume's wording* (`GameThreadWatchdog.cs`). `the page's last request was 6.9 s ago` came 3.0 s after the page's
  report. The time is since the last lease renewal, and the report the page sends while it hides does not renew the lease
  (build 38). It now says `the page's last lease renewal was 6.9 s ago (its requests renew it, the report it sends while it
  hides does not; its lease would have run 38.1 s more)`. The time itself is unchanged.
- *(6) Batching off* (`GameDataHooks.cs`). `new per-user databases 21 (batched 0, not batched 0)` read like a counting bug:
  "not batched" counts only refusals while the switch is on. With the switch off and nothing counted, the room line says
  `new per-user databases 21 (batching off)` and the status line `batches 0 (batching off)`. With the switch on, both are as
  before.
- *(7) The hitch dump's game thread* (`Diagnostics/ThreadDump.cs`, `EmbeddedHost.cs`). Both extracted blocks were
  `"<unnamed thread>"`, and nothing said which was the game thread's. The block the code already picks as the game thread's
  (the one under `GameApplication._UpdateWorlds`) is now marked after its name: `"<unnamed thread>" (the game thread)  at …`.
  The closing line says `the game thread's block was recognised: the one marked '(the game thread)' above (under
  GameApplication._UpdateWorlds)`; when it was not, it says so as in build 40. The room line after a dump inside a bot room
  says `the game thread's block (marked '(the game thread)' above) shows the room's code if it had managed frames then`, or
  `the game thread's block was not recognised in the extract (see the line above), so it cannot show the room's code`.
- *(9) Whose a database after a room is* (`GameDataHooks.cs`). A Gameplay and Meta pair 5-9 s after every room said `whose is
  not known`. Our hooks get only the database, not the credential, and passing it would need IL. But the game keeps its
  per-user databases in a map whose key is `path@credential` (`PerUserDatabase.databases`). The hook finds the database in
  that map by reference (reflection, no IL) and compares the key's credential with the ones of the player's databases at the
  start and of the bots' new databases in the rooms. The bots' are read at the room's end, after its end time was taken, so
  the room's times are unchanged; inside the room the batch hook only adds the database to a list (at most 64 per room). The
  line says `the player's (the credential of the player's databases at the start)`, `a bot's (the credential of a bot's
  database in a bot room)`, or `whose is not known` (with `(its credential is neither the player's at the start nor a bot's
  in a room)` when the key was found). The credential is never written to a log. A real-engine test checks that the hook
  finds the key in the real engine's map.
- *(10) Plurals.* `1 GS World candidate`, `1 slow or large one`, `1 of 1 match`, and also `1 file kept`, `1 bot` (the bot
  spawns status part), `1 bot database not hashed`, `1 GetProfileTemplate call`, `1 hitch dump per start`, `1 file` and `1
  copy` (the mirror's status). The logs had the first three.
- *(11) The settings line and the turn-on line* (`EmbeddedHost.cs`). The CRM settings line keeps its fields and adds `; stored:
  batchNewDatabase true (the platform default), indexedApply false (not the platform default, true)` (a value that is not
  true or false says so). The defaults are written at the first start, so the values are always stored; what the line can
  tell is whether each one is the platform default. The once-only turn-on line says `an earlier build stored false with its
  default` instead of naming build 39 (the logs cannot show which build ran before).

**IL.** None. **Defaults:** unchanged. **No new setting.**

**Log lines (new or changed):** the frames lines' `(N samples before the cap was known not in the split; N sample(s) with no gate
reading, in neither count (…))`; the status line's `the watchdog was paused for N s of it (<reason>: …)` with the window's own
reason; `[watchdog] resumed: the page's pause ended early, …; the page's last lease renewal was N s ago (its requests renew it,
the report it sends while it hides does not; its lease would have run N s more)`; `(batching off)` on the room line and
`batches 0 (batching off)` on the status line; a hitch dump's `"<name>" (the game thread)  at …`, its closing line's `the game
thread's block was recognised: …` and the room line's `the game thread's block (marked '(the game thread)' above) …`; the
fingerprint line after a room: `the player's (…)`, `a bot's (…)` or `whose is not known (…)`; the plurals above; the settings
line's `; stored: …`; the turn-on line's `an earlier build stored false`. Every other field stays.

**Tests** (synthetic values):
- `WatchdogLeaseEndTests.TheSamplesBeforeTheCapAddUpAndTheOneWithoutAGateReadingIsNamed` (new: the tester's 64 = 30 + 33 + 1
  shape, all samples with a reading, one before the cap, the fallback split); `TheWindowKeepsItsPauseReasons` (new);
  `AFramesLineSaysWhenThePauseCoveredPartOfItsPeriod` now also ends the pause, starts a new period and checks that the status
  window keeps the reason; `AMatchThatBeginsEndsThePageLeaseAndALaterBlockIsAHitch` checks the new resume wording;
  `TheGateSplitCountsOnlyTheSamplesThatKnewTheCap` follows the new wording.
- `ThreadDumpEmitTests.TwoUnnamedBlocksTheGameThreadsIsMarkedAndRecognised` (new); the existing emit test checks the mark and the
  closing line; `HitchDumpLineTests` checks the room line when the block was recognised, was not, or is not known.
- `BotSpawnHookTests.ADatabaseAfterARoomIsThePlayersOrABotsByItsCredential` (new, with a stand-in map of per-user databases:
  the player's, a bot's, another credential, a database not in the map; no credential in any line); the batching-off and
  plural assertions follow the new wording.
- `RealCrmSpeedupTests`: every database the real engine's `GetDatabase` makes is found in its map with the key `path@bot:N`.
- `PcHostWiringTests`: the settings line's `stored:` part on Android (each migration case, a value that is not a bool) and on
  PC; the turn-on line without "build 39".
- `BotMercHookTests`, `GameDataHooksTests`: the singulars.

All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`,
`/tmp/mcvs-embed-tests` removed before each run, after a `--no-incremental` build of the solution, the embedded DLL and the
PC server DLL (0 errors):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1739 | 1723 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1774 (207 / 373 / 1194) | 1771 (205 / 373 / 1193) | 3 |
| PcKit | 68 | 68 | 0 |
| PcSpike | 62 | 61 | 1 |

Against part 1: 4 tests more in Embed (the new ones above). The 20 failures are the known environmental ones (part 1's list).

**Device checklist (part 2)**, in log order.
1. *The settings line at the start:* `…; stored: batchNewDatabase true (the platform default), indexedApply true (the platform
   default); CRM fingerprints: …`.
2. *A frames line or status line with samples before the cap was known:* the gate split's numbers and the ones in parentheses
   add up to the samples (`30 without` + `34 samples before the cap was known` = 64, `1 of them with no gate reading`).
3. *A hitch dump inside a room (diagnostics mode, both settings off):* one block marked `(the game thread)`, the closing line's
   `the game thread's block was recognised: …`, and the room line's `the game thread's block (marked '(the game thread)' above)
   …`. Attach the dump file.
4. *A room line with both settings off:* `new per-user databases 21 (batching off)`; the status line `batches 0 (batching off)`.
5. *The database lines after a room:* each says `the player's (…)`, `a bot's (…)` or `whose is not known (…)`; none shows a
   credential or a name.
6. *An early resume after the page:* `the page's last lease renewal was N s ago (its requests renew it, …)`.
7. *A status line after the page was open during a match start:* `the watchdog was paused for N s of it (MCVS Encore page open:
   …)`, not `(paused: …)`.

**The next tester's checklist** (the report's section 8, candidate 8).
1. Play the same map in both halves (both CRM settings off, then on), on a device that has cooled down.
2. For the room times, play with the hitch dumps off or report the dump's time apart: a dump inside the room adds its time
   to the room. The diagnostics mode always takes 3 hitch dumps per start, so room times for a comparison come from starts
   outside it (`diagnostics.hitchDumps` 0, the default).
3. Upload every start from the migration on, including the diagnostics mode's start 3 of 3.
4. Attach the dump file the hitch dump names (`threaddump-hitch-…Z.txt`).
5. Do the page and Home step: open the MCVS Encore page in a match, press Home, come back.
6. Play one match that ends with a quit from the pause menu, and one with a level-up.
7. Turn the mirror on (`diagnostics.publicLogCopy`), so the `[mirror]` lines are in the logs.
8. Run one PC session (the PC kit), and send its log.

**Open (part 2).** Nothing of it is tried on a phone or on Windows. Whose a database after a room is depends on the game's map
still holding the database and on the credentials seen at the start and in the rooms; a database of another credential stays
"not known". The APK and the PC kit are not built yet.

### Review fixes (after part 2)

Two reviews of build 41 (code correctness; logs and docs). Every finding was checked against the code and, where it cites one,
against the tester's build-40 log line. Log lines and wording only: no IL change, no new setting, no default change.

**What changed** (`hosts/embedded/GameDataHooks.cs` unless named).
- *An apply named after the wrong database.* The database of an apply came from the last restore, parse or batch end on the
  thread. Two paths left a stale file there. The game's `Changer` setter applies right away when a database gets its first
  changer with CRM cells (its `OnTableLoaded`, no `Load`), and our setter hook noted nothing; a `Load` with no changer applies
  nothing and leaves its file behind. So a global or GS database's first apply could carry the name of the file loaded last.
  Now the setter hook notes the database when its first changer has table changers (`right before it: the database's first
  Changer set (the game applies it right away)`). A fingerprint names no database, and a batch with no apply of its own names
  none either (`the end of a new per-user database's batch (no apply of its own)`). The context is noted after the restore's,
  the parse's and the batch's own line, and a fingerprint outside a room ends after its line, so "which ended X ms before it"
  no longer holds the line's write.
- *The gate split* (`Diagnostics/GameThreadWatchdog.cs`). Part 2's line read `30 without … (34 samples before the cap was known
  not in the split; 1 sample with no gate reading, in neither count …)`: 30 + 34 + 1 looked like 65, but the one was among the
  34. Now the samples before the cap are one count with the ones without a reading named among them: `(34 samples before the
  cap was known not in the split, 1 of them with no gate reading: the start's first poll has none to compare with, or the read
  failed)`. A sample after the cap was known with no reading is apart: `1 sample after the cap was known with no gate reading,
  in neither count (…)`. Without a known cap the line is as before.
- *The slow-apply lines inside a room* wait for the room's end and are written after the room's line, ending `; written after
  the room's line (its time is not in the room's)`. Their string building and write are no longer in the room's phase, its
  bot's time or its total. Lines of an apply outside a room are written at once.
- *The 8-line limit.* Past it, an apply that is the start's new longest still gets a line: `(20 ms or more, past the 8 lines
  per start: the start's longest so far)`. In L2 the 96 ms apply came after 25 applies of about 15-21 ms, so it could have
  lost its line. The limit's one line says `no more lines but for a new longest of the start`.
- *An apply during a thread dump.* The host brackets each thread dump capture (`EmbeddedHost.DuringDump`); an apply that a
  capture began or ran during adds `; a thread dump ran during it` after its GC part. In L2 Mono's dump caught the game thread
  inside an apply, and the capture runs GCs of its own.
- *The status line.* `; this start: N of 20 ms or more` (the count is the start's, not the window's). When the window's longest
  apply is the start's, it says `since the last status line: N full applies, the longest is the start's` instead of printing
  the same record twice.
- *Smaller ones.* `1 row walked` in an apply's record. An apply on another thread while a room runs says `outside a bot room, on
  another thread while CloseRoom N runs`. The room's new per-user databases are kept as weak references until the room's end,
  so a room that never ends keeps no bot database alive.
- *Docs.* `docs/design/pc-port.md`'s room-line row has `(batching off)` and the new forms; `docs/RELEASING.md` says PRs #23 to
  #30 and `wip/b41`; the version comments in `Directory.Build.props` and `McvsConstants.cs` give 1.10.1-rc.1 (build 41) as the
  current value; the player guides' example file names are build 41's; the build-40 cost paragraph cites the tester's build-40
  report; "What the tester's build-40 logs showed" says L1's room had no gen1 GC and the room with both off had two; part 1's
  room-line example says `1565 cells by index`; part 1's checklist asks for the `more than 8` line and the plurals, says build
  40 had one slow apply per start, and asks for diagnostics-mode starts for the fingerprints and normal starts for the room
  times; part 2's checklist is in log order.

**Not changed, and why.**
- The reason for a sample after the cap with no gate reading keeps both causes: the start's first poll can come after the cap
  was known, because the cap is read in the same poll right before the sample.
- `docs/RELEASING.md` keeps 1.10.0 (build 40) as its main example, with build 41's release candidate beside it: both are right,
  and the section describes the scheme as build 40 set it up.

**Log lines (new or changed):** the slow-apply line's `the database's first Changer set (the game applies it right away)`, `the
end of a new per-user database's batch (no apply of its own)`, `; a thread dump ran during it`, `(20 ms or more, past the 8 lines
per start: the start's longest so far)` and `; written after the room's line (its time is not in the room's)`; the limit line's
`no more lines but for a new longest of the start`; the status line's `this start: N of 20 ms or more` and `the longest is the
start's`; the gate split's `N samples before the cap was known not in the split, M of them with no gate reading: …` and `N
samples after the cap was known with no gate reading, in neither count (…)`; `outside a bot room, on another thread while
CloseRoom N runs`; `1 row walked`. Every other field stays.

**Tests** (synthetic values):
- `GameDataHooksTests.AnAppliesRecordNamesItsDatabaseWhatCameBeforeAndItsIndexUse`: a fingerprint names no database; a `Load`
  with no changer then a first `Changer` names the changer's database; a first changer without table changers notes nothing; a
  batch with no apply names none; a batch that applies names its own; a thread dump during an apply is named.
- `BotSpawnHookTests.TheLongestApplyIsNamedAndASlowApplyGetsALine`: the room's slow line comes after the room's line and says so;
  `this start:` and `the longest is the start's`; the limit line's new wording; past the limit a new longest gets a line and a
  shorter one does not. `AnApplyOnAnotherThreadDuringARoomIsNamedSo` (new).
- `WatchdogLeaseEndTests`: 30 + 34 = 64 with the one without a reading among the 34; one after the cap apart; one before the cap
  in the singular.

All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`,
`/tmp/mcvs-embed-tests` removed before each run, after a `--no-incremental` build of the solution, the embedded DLL and the
PC server DLL (0 errors):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1739 | 1723 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1775 (207 / 373 / 1195) | 1772 (205 / 373 / 1194) | 3 |
| PcKit | 68 | 68 | 0 |
| PcSpike | 62 | 61 | 1 |

Against part 2: 1 test more in Embed (the new one above). The 20 failures are the known environmental ones (part 1's list).
In one run `TheLongestApplyIsNamedAndASlowApplyGetsALine` failed: the room's apply holds a `GC.Collect`, which took longer than
the test's fixed "new longest" in the full suite; the test now waits longer than the start's longest so far. One run also had
`DiagnosticsTests.WatchdogReportsAStalledGameThreadAndItsRecovery` fail once (a timing test this change does not touch); it
passed alone and in the next full run.

**Open (review fixes).** Nothing of it is tried on a phone or on Windows. The game reaches a full apply only through `Load`
and the first `Changer`, and both now name their database; a path we do not know of would show `a database not known` or an
older file.

### Checks (APK, PC kit, PC end to end)

On `e02dd79`, after a `--no-incremental` rebuild of the solution, the embedded and PC server DLLs, the patcher and the PC kit (0
errors). The files are named by version, as `docs/RELEASING.md` says (1.10.1-rc.1, a release candidate):
- APK: `mcvs-encore-1.10.1-rc.1.apk`, sha256 `e56b45fff25e43ea6208847dbd829b1a857b0ba0ce1b06cbd7cec766488891e3`, from the
  original 1.17.32 APK with the default patches. Same key as builds 22-40 (certificate SHA-256 `fc0db84e…7357d16`), so it
  installs over build 40 and keeps the saves; apksigner verify OK. versionCode 1173200 and versionName 1.17.32, the game's, as
  before. A second build gives the same bytes. Its server DLL is the embedded build's
  (`87648f7774993bff0179b585d1d4251bce943f5acd955bd6fd96a57084b44994`).
- PC kit: `mcvs-encore-pc-kit-1.10.1-rc.1.zip` (sha256 `82d60902c1033cf6fb91728733fbe101b5e3c4bb3a720ad314da78e77cd86f92`),
  the exe inside `60899a3d34a0027e6adb7834b097272ba893aad8bf1d134f26bdc1eb73807d63`, the PC server DLL
  `89784bfca7faa1c8122197ece66f4bac1577518918ead4a059c1ec67d90115af`. Two publishes give the same bytes. The exe's bundle,
  taken apart, carries that PC server DLL byte for byte.
- Assembly versions, read with a metadata reader (System.Reflection.Metadata): the PC server DLL, the embedded one and the
  APK's copy are 0.0.0.0, as build 40's PC server DLL and APK copy; the patcher and the PC kit are 0.1.0.0, as in the build-40
  exe. Only the file version (1.10.1.41) and the informational version (`1.10.1-rc.1+41`) of the tools changed. The patched PC
  game DLLs reference `McvsOffline.Server` 0.0.0.0.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` ("MCVS Encore 1.10.1-rc.1 (build 41) - PC kit", `installed, current`, "installed by: McvsOffline.PcKit
  1.10.1-rc.1 (build 41), server build 41", the same 28 patches as build 40). ILVerify of the six patched DLLs against their
  originals: the same findings before and after on all six (0, 1, 290, 3, 0, 0 errors; an empty diff with the paths
  normalized), and the same as build 40's patched DLLs. `install --force` writes the same bytes (only `install.json` and the kit
  log change); `uninstall` leaves the folder identical to the original.
- The upgrade from build 40, with the build-40 kit exe from build 40's zip (sha256 `1c70fe39…8787f3e`, the exe of build 40's
  checks; its managed files taken out of the exe and run with .NET 8 on Linux, as the 1.10.1-rc.1 exe's): after its `install`,
  the 1.10.1-rc.1 kit's `status` says `OLDER BUILD (40; this kit installs build 41)` and shows "McvsOffline.PcKit 1.10.0 (build
  40)", and `verify` stops with the same OLDER BUILD error (exit 1). `install` over it then gives `installed, current`,
  `verify` passes, and the folder holds the same bytes as a fresh 1.10.1-rc.1 install (`install.json` and the kit log aside).
  `install --force` changes only `install.json` and the kit log; `uninstall` leaves the folder identical to the original.
  `install --force` straight over the build-40 install, and `uninstall` straight over it, also leave the folder identical to
  the original after the uninstall.
Not run on Windows, and not on a phone.

## Build 40 (1.10.0, December 2026): the two CRM settings on by default on Android only, and a CRM fingerprint of each new per-user database (part 1); the logging fixes of the tester's build-39 report (part 2)

On `wip/b40` (`McvsVersion.Build` is `40`, version 1.10.0; it starts from `wip/b39` = build 39 at `0fb181d`, open as PR #29). Part 1 follows
the owner's answer on the two CRM settings and the third-party tester's build-39 A/B (below). Nothing here is tried on a phone
or on Windows yet, and no device effect of build 40 is claimed.

**Decided by the owner (build 40).** Asked whether build 40 should turn `embedded.crm.batchNewDatabase` and
`embedded.crm.indexedApply` on by default, the owner answered **"On for Android only"** (December 2026). So both are on by
default on Android (the embedded host's `android` platform) and stay off, and marked experimental, on PC (Steam). They stay
standalone settings, as the owner's build-39 rule had them: not members of Faster match start or of any other master, and the
diagnostics mode does not change them.

### Part 1: the defaults, the migration, the fingerprint

**Evidence** (the third-party tester's build-39 A/B on a Galaxy S26 Ultra, posted for PR 29; the device report is kept
outside the repository and uses only the claims its verifier confirmed; the headline numbers below were read again from the
two logs for this section; nothing of the logs is copied here). Run A had both settings off, run B both on, 3 bot matches each:
- the bot spawn per room: 915.2, 855.2 and 888.7 ms against 505.4, 482.8 and 545.4 ms, so 886.4 ms against 511.2 ms on
  average (−375.2 ms, −42 %); the slowest room of B was 309.8 ms faster than the fastest room of A;
- per room 21 full CRM applies (323-326 ms) against 7 (14-15 ms), 1,860,978 rows walked against 21,357, 41-42 CRM table
  restores against 20-21, 14 changer sets with other cells against 0; the CRM time explains −363.3 ms of the −375.2 ms;
- spawn hitches (700 ms or more): 3 of 3 (824-956 ms) against 0 of 3, with the hitch probe on in both runs;
- 71 of 71 new per-user databases batched in B (none refused, none ended early); no WARN, ERROR or exception report in
  either run.
What the A/B does not show (report section 4): that the final tables are the same in both modes on a phone (no content check;
hence the fingerprint below); the two settings were switched together, so neither one's share is known; one phone, one
session per mode, different maps; PC never ran them.

**What changed.**
- *(a) A default per platform* (`server/Services/Admin/SettingsSchema.cs`, `SettingsApi.cs`, `hosts/embedded/EmbeddedHost.cs`).
  The schema had per-platform wording and visibility, not per-platform defaults. New: `SettingsSchema.ForPlatform(def,
  platform)` (on `android`, a key of the new `AndroidDefaults` table gets a copy with Android's default, help and one-line
  summary and without the Experimental mark; every other platform, and every other key, gets the definition itself),
  `FindFor(key, platform)` and `DefaultFor(key, platform)`; `SettingDefinition` gets `Summary` (a platform's summary; null:
  `SettingsLayout.SummaryOf`) and `WithPlatformDefault`. The definition in `Keys` (and `Find`, which validates a save) is the
  PC's: false, experimental. `GroupsFor("android")` serves Android's copies; `GET settings`' layout values, `settings/reset`
  and the save pipeline use `FindFor` with the host's platform (read before the settings lock). The embedded host writes
  `SettingsSchema.DefaultFor(key, platform)` for a missing key and reads with the same default: true on `android`, false on
  `windows` and on the test host (`directory`). The layout is unchanged: the two rows stay in Bot behaviour › Match loading,
  members of no master.
- *(a) The page.* On Android the two rows lose the "Experimental" badge; their help starts "On by default (since build 40).",
  says what the setting does, gives the A/B in one sentence ("In a tester's comparison on a phone (build 39, both settings
  together) a match's bot spawn took about 510 ms instead of 890 ms and its stutters were gone.") and how to turn it off
  ("switch it off and restart"); the summary starts "On by default:". On PC they keep the badge and stay off; the help starts
  "Experimental, off by default: it is untested on PC (on Android it is on by default since build 40)." and the summary
  "Experimental, off (untested on PC):". The page's code is unchanged (the badge follows the schema's `experimental`).
- *(b) The migration on Android* (`EmbeddedHost.TurnOnCrmSpeedupsOnce`). Build 39 wrote both keys as false into every
  `settings.json`. This follows the owner's build-38 precedent (`embedded.bots.dataDiagnostics`, "Keep the switch-off"),
  the other way round: on Android a stored `false` of either key without the new marker `embedded.crm.defaultsVersion` is
  turned on once, with one line, and the marker (`40`) is written; turned off afterwards on the page it stays off (the marker is
  there). A stored `true` stays; a value that is not a bool (only a hand edit makes one) is left as it is; a new file gets
  true and the marker, without the line; an unreadable `settings.json` stays untouched (as for every default). PC: no
  migration and no marker; a stored value stays as it is. No reason was found that makes this unsafe: the marker makes it
  once-only, and the line names the keys and how to turn them off.
- *(c) A CRM fingerprint of each new per-user database* (`hosts/embedded/GameDataHooks.cs`, report section 8 candidate 2,
  the one open safety question). After a new per-user database's `DatabaseLoaded` handlers, in both modes (after the batch's
  one apply, or after the game's last reload), `GameDataHooks.CrmDatabaseLoaded` hashes its final CRM tables: the tables its
  final `Changer` names (each once, in the changer's order: where the batch and the index do their work), per table its name,
  field names, row count and every cell in order (kind and value: 15L, 15.0 and "15" differ), then the database's table
  count; a database without CRM cells (MCVS_Gameplay and MCVS_AI in the tester's log) hashes its table count. A 64-bit
  multiply-xor hash, the same in every process (no `string.GetHashCode`), printed as 8 hex digits. Tables the final changer
  does not name are the file's rows in both modes (every reload of the game restores the file first, and the batch applies no
  intermediate changer) and are not hashed, to keep the cost down. Bounded: at most 250,000 cells per database (then names and
  row counts only, and the line says "capped"). Where it is printed:
  - each new per-user database outside a bot room (the player's, at the start; at most 16 lines per start): `crm tables:
    Design/MCVS_Meta.xlsx: CRM fingerprint 1a2b3c4d after its load (a new per-user database outside a bot room: the player's;
    29 CRM tables of 541, 3480 rows, 52200 cells hashed; 1.5 ms; embedded.crm.batchNewDatabase true, embedded.crm.indexedApply
    true)` (numbers made up);
  - the bots' databases, on the `bots: CloseRoom` line, only in the diagnostics mode: `CRM fingerprints (21 databases, 10.4 ms,
    365400 cells hashed): MCVS_Meta 1a2b3c4d (7 bots), MCVS_Gameplay 5e6f7a8b (7 bots), MCVS_AI 9c0d1e2f (7 bots)` (each kind
    in the order first seen, its distinct fingerprints with how many of the room's bots share each; `MCVS_Meta 2 different:
    … (6 bots), … (1 bot)` when they differ), otherwise `CRM fingerprints of the bots: only in the diagnostics mode`;
  - the status line: `crm fingerprints: N (N outside bot rooms, N in them[, N bot databases not hashed: only in the diagnostics
    mode][, N capped]), X ms in all (longest Y ms, N cells)`.
  *The cost and the gate.* Measured on the development machine only (.NET 8, not Mono, not a phone): 28.4 ns per cell; a
  database shaped like the tester's MCVS_Meta (29 CRM tables of its 541; the sizes of those tables are not in the logs, so 120
  rows of 15 cells each are assumed, 52,200 cells) takes 1.5 ms, so a room of 7 bots about 10 ms here and more on a phone.
  That is more than a few ms per room, so the bots' fingerprints are taken only in the diagnostics mode (the time is inside
  the room's total and printed on its line; the tester's build-39 runs had the diagnostics mode on); the player's are taken
  at every start (a few databases, outside the bot spawn, each line timed). The first device log gives the phone's cost per
  database. *Measured on a phone (the tester's build-40 report, one phone, one test):* about 22 ns per cell warm, 2.2 ms for a 7-bot room's
  21 databases, 0.4 ms for the first fingerprint of a start, 1.8-2.9 ms for the player's at a start; see "Build 41".
- *(d) The batch's help* (report 6.8). It said "When a match adds a bot…"; the batch touches each new per-user database, the
  player's at the start and each bot's in a match. Both helps now say "(yours at the start, and each bot's when a match adds
  bots)", and the label is now **Apply new tables' CRM cells once** (was "Apply a new bot's CRM cells once"; the key is
  unchanged).
- *(e) Version:* `McvsVersion.Build` = "40", `<McvsBuild>40</McvsBuild>`: everything showed "MCVS Encore build 40" (replaced
  at the end of build 40 by "MCVS Encore 1.10.0 (build 40)": see "Version scheme (1.10.0)" below).
- *The start line* now ends with the platform's default and the fingerprint rule: `settings embedded.crm.batchNewDatabase true,
  embedded.crm.indexedApply true (a new per-user database's CRM changers are applied once; a CRM apply finds its rows through a
  map; needs patch 'crmtables' of build 39 or later; both on by default on Android since build 40; CRM fingerprints: the
  player's new databases always, the bots' only in the diagnostics mode)` (on PC `…; both off by default here, untested on
  PC; …`).

**IL (one call more, in the helper; no game method changes).** The fingerprint needs the moment after a new database's last
handler. The existing hooks cannot tell it: in the game's own sequence (the batch off) each handler's Changer set looks the
same to the setter's hook as any later set, the last reload's `ApplyEnd` does not say it is the last, and a set that does not
reload calls no hook after it; waiting for a later point (the room's end) works for the bots but not for the player's
databases, which get more changer sets later (the handshake's). So the patch's own helper method `McvsCrmTables.RaiseLoaded`
(made by `crmtables` in build 39; `GetDatabase`'s change, which calls it, is unchanged) now ends both its paths with
`ldloc.0; call Loaded; ret`: `Loaded` is a new latched hook (the patch's `hooksMissing` latch: a missing hook disables all of
them and the game's code runs) forwarding to `GameDataHooks.CrmDatabaseLoaded(object)`, which never throws. A handler that
throws ends `RaiseLoaded` before the call (no fingerprint), as before. The fingerprints of the five changed game methods are
unchanged on both builds; ILVerify: the same 6 findings before and after on the whole assembly, none in the changed methods
or the helper; the Android output pin of Gameloft.Engine.dll moved (its file, method and reference-table hashes; reason in
`AndroidOutputUnchangedTests`), the other files are unchanged; the PC hook contract has one more import
(`GameDataHooks::CrmDatabaseLoaded(System.Object)`); the patch's description and report notes name the new defaults and
the call.

**Defaults.** `embedded.crm.batchNewDatabase` and `embedded.crm.indexedApply`: true on Android (a stored false of build 39
turned on once, marker `embedded.crm.defaultsVersion` 40), false on PC (no migration). Every other key keeps its default.

**Log lines (new or changed):** `settings: embedded.crm.batchNewDatabase and embedded.crm.indexedApply turned on once (build
40: on by default on Android, the owner's decision after a tester's build-39 comparison on a phone; build 39 stored false
with its default). To keep them off, turn them off again in Settings, Bot behaviour, Match loading: that stays.` (Android, once;
it names only the key it turned on); the start line above; `crm tables: <file>: CRM fingerprint <8 hex> after its load (…)`;
the room line's `CRM fingerprints (…): …` or `CRM fingerprints of the bots: only in the diagnostics mode` (after the CRM part,
before the GC counts); the status's `crm fingerprints: …`.

**Tests:**
- `RealCrmSpeedupTests.TheCrmFingerprintIsTheSameWithTheBatchAndTheIndexOnOrOffAndDiffersWithACell` (new; the real
  Gameloft.Engine.dll of Android and of Steam): 3 new per-user databases with the spawn's handler shape (none, A, B, A
  again) on the shipped engine, the patched one with the batch off and the index off, off and on, on and off, on and on, and
  without the server: the same final rows, the same fingerprint everywhere (the hook's own line in the four patched runs, the
  test's copy of the hash on the shipped engine); another final changer, and one changed cell of a named table, give another
  fingerprint; `TheBuild39IlIsTheVerifiedChange` (RaiseLoaded's two `ldloc.0; call Loaded; ret`, `Loaded` latched);
  `IlVerifyAcceptsTheBuild39Methods` unchanged (6 findings).
- `GameDataHooksTests`: the fingerprint follows the named tables' cells (a cell, its kind, null against "", a row less, a
  field name, the row order, a missing table, the table count, no changer each change it; an unnamed table and a second
  changer of the same table do not; the value pinned, so it is the same in every process); the line outside a bot room (16
  at most, the status part, a foreign object or null: nothing); the cost on a Meta-shaped database (printed) and the cell cap.
- `BotSpawnHookTests`: the room line's fingerprints per kind with "2 different" and the bot counts in the diagnostics mode,
  no per-database line inside a room, and `only in the diagnostics mode` (counted as not hashed) outside it; the two existing
  room-line patterns have the new part.
- `WindowsEmbeddedHostTests` (`PcHostWiringTests.cs`): a new Android host writes both true and the marker; a PC host writes
  both false and no marker; on Android a stored false of both, or of one, is turned on once with one line naming it, a false
  with the marker stays, a true stays, a string "false" is left alone, a new file gets true without the line; on PC a stored
  false or true stays, no line.
- `SettingsLayoutTests`: on Android on by default, no Experimental mark, the help's "On by default", A/B sentence and how to
  turn it off; on PC, the test host and without a platform off, experimental, "untested on PC"; both helps say "(yours at the
  start, and each bot's when a match adds bots)"; no other key differs per platform; no master's member; Faster match start's
  state unchanged by them. `SettingsSchemaPlatformTests`: Android's groups carry the copies; a new API test: `GET settings`'
  default and value of a missing key and `settings/reset` follow the host's platform (Android true, PC false).
- `page-smoke.js`: the fixtures (Android) show the two rows on and without the badge, the live server (no platform) off and
  marked; turning one over leaves Faster match start as it is; the PC run shows the badge and the PC summary.
- `AndroidOutputUnchangedTests` (the Engine pin), `PcHookContractTests` (the import).

All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`,
`/tmp/mcvs-embed-tests` removed between runs:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1721 | 1705 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1748 (201 / 373 / 1174) | 1745 (199 / 373 / 1173) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (13 need the Android data pack, 2 real-client end-to-end tests,
`RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`; the PC
install's data view). One earlier run of "the rest" also failed `WatchdogPauseTests.PauseAndResumeAreNoticesAndStallsAreReports`
(a timing test, under load); it passed three times on its own and in the run above. The three builds pass with no error.

**Device checklist (part 1).**
1. *Android, the start's first lines:* `settings embedded.crm.batchNewDatabase true, embedded.crm.indexedApply true (…; both on
   by default on Android since build 40; …)`. On a phone that had build 39: once, `settings: embedded.crm.batchNewDatabase and
   embedded.crm.indexedApply turned on once (build 40 …)`; at the next start no such line. On the page, Bot behaviour › Match
   loading shows both rows on, without the "Experimental" badge; turn one off, Save and restart: it stays off.
2. *The player's fingerprints:* a few `crm tables: Design/MCVS_….xlsx: CRM fingerprint … after its load (…)` lines at the
   start (MCVS_Notifications, MCVS_Gameplay, MCVS_Meta, MCVS_System), each with its time; send them with the times.
3. *The bots' fingerprints:* with the diagnostics mode on, each `bots: CloseRoom` line has `CRM fingerprints (…): MCVS_Meta …
   (7 bots), …`: one fingerprint per kind is expected (all bots of a room get the same tables); its ms is inside the room's
   total. Without the diagnostics mode the line says `only in the diagnostics mode`.
4. *For a tester willing:* the diagnostics mode on, one session with both settings off (turn them off, Save and restart) and
   one with both on, on the same map, the same day, no other setting changed; the fingerprints of each database kind (the
   player's at the start, the bots' per room) must match between the two sessions. Send both logs.
5. *PC:* unchanged: the start line says `false … false (…; both off by default here, untested on PC; …)`, the page shows the
   two rows off and marked "Experimental", no "turned on once" line; the player's fingerprint lines appear at the start.

**Open (part 1).** Nothing of it is tried on a phone or on Windows. The fingerprint covers the tables the final changer
names, not the whole database. Its cost on a phone was measured by the tester's build-40 logs (one phone, one test): about
22 ns per cell warm, about 2.2 ms per 7-bot room, about 0.4 ms for the first fingerprint, 2-3 ms for the player's at a start
(see "Build 41"). Whether the bots' fingerprints are taken outside the diagnostics mode is the owner's call. The report's other candidates (a per-setting A/B and a PC A/B, the generated profile's speed, the match-end reuse's
step 2, a stepGateMode auto A/B) and its logging fixes 6.1-6.7, 6.9 and 6.10 are not part of part 1. The APK and the PC kit are
not built for part 1.

**Open, for the owner.** None blocks part 1. For later: when (or whether) the two settings are tried on PC (a PC A/B,
report candidate 3), before any PC default changes.

### Part 2: the logging fixes of the tester's build-39 report

Part 2 is the report's section 6 (items 6.1-6.7, 6.9 and 6.10; 6.8, the batch's help, was part 1). Each item was checked against
the code and the two logs before it was changed; none of them turned out to be wrong, but 6.3 cannot be done the way the
report asked (below). All of them change log lines only: no IL change, no setting, no default. Nothing here is tried on a
phone or on Windows.

**What changed.**
- *6.1 The frame lines' gate split* (`hosts/embedded/Diagnostics/GameThreadWatchdog.cs`, `FrameStats`). Confirmed: a sample
  taken before the FPS cap was known was judged against 13.3 ms and still counted in the split labelled "late vs the cap",
  so one line had "late vs the cap … (30 of 242)" next to a split over 272 samples. The split now counts only the samples that
  knew the cap (its two counts add up to the cap's "of N", but for polls whose gate wait was not known) and names the others:
  `…: 10 samples after a poll with one, late vs the cap 100.0%; 30 without, late 0.0% (30 samples before the cap was known not
  in the split)`. With no sample that knew the cap the split is over all samples and says so: `late vs 13.3 ms (1.2 times 90
  FPS, used without a known cap)`. "1 sample" in the singular.
- *6.2 Two contradictory background lines* (`GameThreadWatchdog`, the page pause's start and `EndLeaseBackground`). Confirmed in
  the code: a background noted after one page pause ended (`wentToBackground`, `backgroundSince`) was still set when the next
  page pause began; that pause's own count said "in the background for 0.1 s … back before the pause ended", and the next
  poll then said "back from the background after 25.1 s", counted from the first pause's end. Now a background that is still
  open when a page pause begins is carried into the pause's own count, from its real start, and the pause's end writes one
  line: `the game was in the background for 12.4 s, from 11.3 s before the page's pause began (1 time; back before the pause
  ended)`, or, still there at the end, `the game went to the background 11.3 s before the page's pause began (… s ago) and is
  still there now that the pause ended` (then the usual "back from the background after N s" at the return). No second line.
- *6.3 The hitch dump's extract* (`hosts/embedded/Diagnostics/ThreadDump.cs`, `EmbeddedHost.cs`). The report asked to always
  include the game thread's block "by managed thread id". That cannot be done: Mono's dump names each thread block by the
  thread's name only (`"<unnamed thread>"` for the game thread on Android, and for the render thread too), with no managed or
  native id, and the game thread's block, when it has managed frames, is always under `(wrapper native-to-managed)
  GameApplication._UpdateWorlds` and so already passes the filter. So the build-39 extract (only the render thread) means the
  game thread had no managed frame entered from native code when Mono's dump reached it. What changed instead: the closing
  line names the left-out blocks by thread name, most first, with how many of them have no managed frame (at most 8 names,
  then a count), and says when no block of the extract is the game thread's: `56 other thread blocks are only in …; by name:
  '<unnamed thread>' 30 (5 with no managed frame), '<threadpool thread>' 12, …; the game thread's block is not in this extract
  (no block under GameApplication._UpdateWorlds): it had no managed frame entered from native code when Mono's dump reached it
  (…)`. And a new line after a hitch's managed dump that began inside a bot spawn room: `the managed dump above began and
  completed inside a bot spawn room (its CloseRoom was still running): …` or `… began inside a bot spawn room and completed 3.0
  ms after that room ended (its 'bots: CloseRoom' line is above): the game thread may have left the room's code before Mono's
  dump reached it` (from `GameDataHooks.SpawnRoomsFinished`/`SpawnRoomFinishedAt`, a count and a timestamp set where the room's
  line starts). Only the dump file on a phone can tell the rest.
- *6.4 Line limits that cut lines silently.* Every limit the report named now says how many lines it left out:
  - the physics World lines (8 per start, `GameHooks.PhysicsWorldLineLimit`): the status line's `physics: 11 Havok worlds built
    (… 1 multithreaded; 3 more 'physics: … World #' lines not written (at most 8 per start)), step gate …`;
  - the listener-fault lines (10 per start, `CrashReporter`): `listener reads filtered: 15 (…, not reported; 5 more listener
    fault lines not written (at most 10 per start))`, and the same for the store's purchase faults;
  - the batch lines (20 per start): a batch line past the limit inside a room now adds to the room's "lines not written"
    summary (it did not, so rooms 2 and 3 had neither lines nor summary), whose limits now name the batch lines too (`the
    per-start limits: 40 changer lines, 80 file lines, 20 batch lines`); outside a room it is counted on the status line.
  Other silent limits found and given a count: every per-start line limit of the data hooks, in one status part that appears
  only when one was reached: `; lines not written (their per-start limits reached): crm batch 3 (at most 20), crm fingerprint 2
  (at most 16), …` (crm changer, crm file, crm batch, crm fingerprint, template, profile, autosave, fastsave, save parameters,
  repeated save, match-end reuse, slow bot, bot room); the watchdog's early hitch lines (`2 before the probe was armed (1 line
  of them not written: at most 20 per start)`); the new TS World lines (below). Left as they are: the limits of 200 lines per
  start (match lines, bot operators, personas, emotes, slow hook calls) and the two that already write a closing line (the
  page's lines in bootstrap.log, the mirror's copies): no session of a normal length reaches 200, and their status parts have
  the totals.
- *6.5 The CloseRoom line's changer sets* (`GameDataHooks.RoomCrmPart`). Confirmed: "changer sets 0" stood next to "84 changer
  sets stored" (the batch's sets are not the setter's). Now `changer sets applied 0 (0 other cells: the game reloads, 0 the same
  cells: kept); 84 stored by the batch, new per-user databases 21 (batched 21, not batched 0)`, and the status line's `changer
  sets applied N; … batches N (M changer sets stored by the batch, …)`.
- *6.6 The two save lines' anchors* (`GameDataHooks.ProfileSave`, `RepeatedText`). Confirmed: the save line measures from the
  previous save's FromObject end to this one's; the repeated-save line from the previous text check to this one's. Both now
  say so: `319.8 ms after the previous one, from its FromObject's end to this one's (GS: …)` and `261.4 ms after the previous
  one's text check (from that check to this one's, after FromObject and ToString)`.
- *6.7 The thread-dump files' names in UTC* (`EmbeddedHost.DumpFileStamp`): `threaddump-20261219-130622Z.txt` and
  `threaddump-hitch-…Z.txt` (were local time, which next to the logs' UTC stamps tells the phone's UTC offset). The
  retention and the Downloads copies go by prefix and write time, not by the name's time. Not changed: the Downloads mirror's
  session names (`20261219-130622-bootstrap.log.txt`) stay in local time: they are what the player sees in Downloads, and the
  log does not print them.
- *6.9 One line per TS World created and closed* (`hosts/embedded/Diagnostics/MatchClock.cs`, from the game's `WorldAdded` and
  `WorldRemoved` events it already follows; no IL change): `TS World 5 of this start created (World #9, its headless World 6,
  server type ts; 4 closed before it), for GameServerComponent.TakeProfileLock <- …` and `TS World 4 closed after 2.3 s (5
  created and 4 closed this start), for …` (the callers from `GameDataHooks.Callers`, read only for a line that is written; at
  most 40 lines per start); the status line's `matches:` part adds `, TS Worlds 7 created, 6 closed` once there was more than
  one (and the lines not written). The cause of the re-creation is not known; these lines are meant to show it.
- *6.10 Plural nits.* A shared helper (`hosts/embedded/LogWords.cs`: `Count`, `NotWritten`) and, in the files the tests compile
  on their own as the stand-in server (`GameDataHooks.cs`, `BotMercHooks.cs`, `BotEmoteHooks.cs`), local ones. Fixed: `1 server
  World made single-threaded`, `1 Havok world built`, `1 gate wait`, `bot operators: 1 match ended`, `bot emotes: 1 match
  ended`, `subscribed 1 time`, `(1 table, 1 cell)`, `(1 table, 1 row, 2 cells)`, `crm tables 1 reload skipped`, `thread dumps
  of the first hitch`, `1 sample after a poll`. (`1 match drawn` and `1 hitch of 700 ms` were already fixed in build 39; the
  report's examples of them are from build 38's logs.)
- *Report 8 item 7.10, a compact in-match status line: not done.* The status line is about 20 parts, and the device
  checklists of builds 33 to 40 quote their wording field by field; a compact form needs a checklist-by-checklist audit and
  new tests for every part, so it is neither cheap nor clearly safe. It stays a candidate.

**IL:** none. **Defaults:** unchanged (part 1's stand). **Player docs:** `docs/PLAYER-SETUP.md` (the dump files' UTC names
and the room line, in `diagnostics.hitchDumps`).

**Tests:**
- `WatchdogLeaseEndTests.TheGateSplitCountsOnlyTheSamplesThatKnewTheCap` (new): the split over cap-known samples, the count of
  the others, the 13.3 ms fallback named, the copy and the clear; the status window test takes "samples?".
- `WatchdogHitchTests.ABackgroundThatANewPauseBeganInIsOneLineAtItsEnd` (new): a background noted after one lease, a new lease
  that begins in it, the game back during it: one line from the background's real start, no "back from the background"
  after it. The early-hitch test checks the status line's "1 line of them not written: at most 1 per start".
- `ThreadDumpEmitTests.TheClosingLineNamesTheLeftOutBlocksAndAMissingGameThread` (new): names by count, "with no managed frame",
  the bound of 8 names, the missing game thread; the existing filtered test's closing line names its two blocks.
- `HitchDumpLineTests` (new): the UTC stamp (also from a local time); the room line inside a room, after one or two rooms
  ended, nothing outside a room.
- `MatchClockTests.EachTsWorldCreatedAndClosedGetsALineWithItsCallersAndACount` (new): the lines, the counts, the callers, "for
  ?" without a reader, a TS World never a match, the bound and the status part; `MatchClockFakes.Attached` leaves the boot's TS
  line out of the other tests' lists.
- `BotSpawnHookTests.BatchLinesPastTheLimitAreCountedAndTheRoomLineNamesTheStoredSets` (new): batch lines past the limit on the
  room's summary and the status line's "lines not written"; "changer sets applied 0 …; 12 stored by the batch".
- `PhysicsHooksTests.TheWorldLinesPastTheLimitAreCountedOnTheStatusLine` (new); `DiagnosticsTests` (the listener faults' "6 more
  … not written"); `LogWordsTests` (new).
- Updated for the new wordings: `BotSpawnHookTests`, `BotEmoteHookTests`, `BotMercHookTests`, `GameDataHooksTests`,
  `PhysicsHooksTests`, `ProfileSaveLineTests`, `RepeatedSaveHookTests`.

**Device checklist (part 2).**
1. *A status line in a match:* `frames since the last status line …; fps cap 120, late vs the cap … (N of M); game-thread
   gate waits …: A samples after a poll with one, late vs the cap …; B without, late …` with A + B at most M, and `(K samples
   before the cap was known not in the split)` when some were.
2. *The page and Home:* open the page, press Home, come back, close the page, open it again soon: at most one background line
   per page pause, no "back from the background after N s" right after a "back before the pause ended" line.
3. *In the diagnostics mode, a spawn hitch with a dump:* the dump's closing line names the left-out blocks and says whether the
   game thread's block is in the extract; the next line says whether the dump completed inside the room. The file's name ends
   in `Z.txt`. Please send the dump file too (`logs/threaddump-hitch-*Z.txt`): it holds every thread and tells whether the game
   thread had managed frames.
4. *After a match:* `TS World N … created` and `… closed after …` lines with their callers if the TS World is made again (the
   tester's runs had 3 to 6 such cycles after a match), and the status line's `TS Worlds N created, M closed`.
5. *The room line:* `changer sets applied 0 (…); 84 stored by the batch` with both CRM settings on (Android's default).
6. *Line limits:* a long session's status line has `physics: … N more 'physics: … World #' lines not written`, and `lines not
   written (their per-start limits reached): …` once a data-hooks limit was reached.

**Open (part 2).** Nothing of it is tried on a phone. 6.3's cause (the dump's timing or the game thread in native code) needs
the dump file of a device; the report's other ask (the block by managed thread id) cannot be met with Mono's dump format. The
compact status line (report 8 item 7.10) is not done. The Downloads mirror's session names stay in local time.

### Review fixes (after part 2)

Two reviews of build 40 (part 1: the defaults, the migration, the fingerprint; part 2: the logging fixes) found no bug that
breaks behaviour. One finding was a real weakness in the fingerprint's own hash, and two could mislead on the very questions
the lines are meant to answer. What was done with each finding (no IL change, no default change; nothing tried on a phone or
on Windows):

*Review of part 1:*
1. **The fingerprint's hash could call two different tables the same (fixed).** `Mix` xor-ed a 64-bit value in and then
   multiplied. A multiply only carries bits upward, so a difference in bit 63 stayed in bit 63 for ever and two of them
   cancelled: two doubles with their signs flipped gave the same fingerprint (the reviewer reproduced it). Now every value is
   followed by `h ^= h >> 32`, so the next multiply spreads the high half again (`GameDataHooks.Mix`). The pinned value in
   `GameDataHooksTests` moved (`f889a5ef`), and two new changes in that test flip two signs each and must change the
   fingerprint. The fingerprints of part 1 and of the review fixes differ for the same tables; no device ran part 1.
2. **In the diagnostics mode the room's times included the bots' fingerprints (fixed).** The fingerprints run inside the bot
   spawn, so a build-40 room line would have been slower than build 39's for the same work. Now their time is left out of the
   room's times: the room's total, the phase they fell in and the bot's own time (the room's start, its last mark and the bot's
   start move later by it, `GameDataHooks.RoomPrint`). The status line's bot-room totals leave it out too. The line prints it
   apart: `CRM fingerprints (21 databases, 10.4 ms left out of the room's times above, 365400 cells hashed): …`. A new test
   gives a bot whose only work is a large fingerprint: the room's total is below the fingerprint's time. The watchdog's hitch
   times cannot leave it out (the game thread did wait): in the diagnostics mode a `HITCH` inside a bot spawn includes the
   fingerprints. The device checklist says so.
3. **Hashing went on after the 16-line limit (fixed).** Outside a bot room the line budget is now checked before the hash, so
   nothing is hashed once the 16 lines are written. The status line counts these: `…, N outside bot rooms not hashed: past
   the 16-line limit`. A foreign object (one the hash cannot read) gives its line back.
4. **"Its stutters were gone" said more than the tester measured (fixed).** The Android help (`SettingsSchema.CrmEvidence`)
   and `docs/PLAYER-SETUP.md` now say: "a match's bot spawn took about 510 ms instead of 890 ms, and none of its 3 spawns
   hitched (3 of 3 did with both off); one phone, three matches each."
5. **The line outside a bot room always said "the player's" (fixed).** Before the first bot room of a start it says
   `(a new per-user database outside a bot room, before the first one: the player's at the start; …)`; after one it says
   `(…, after 2 bot rooms: whose is not known; …)`. The tester's log had 2 such databases after room 1, of unknown origin.
6. **Plurals in the fingerprint line (fixed):** `1 CRM table of 3, 1 row, 1 cell hashed`, `1 named table missing`.
7. **What happened after the cell limit did not match the docs (fixed in the code).** Past 250,000 cells, later shorter rows
   were still hashed. Now no cell is hashed after the limit; names, row counts and row lengths still are (the docs now say
   "row lengths" too).
8. **The first fingerprint's fixed cost (docs).** In the real-engine test the first fingerprint of a 19-cell database took
   3.8-4.1 ms and the later ones 0.0-0.1 ms (reflection and JIT setup). The first line at a start will include it on a phone
   too. The cost per cell on the development machine also varies a lot between runs: 28.4 ns in part 1's run, 11.7 ns in the
   reviewer's run, 8.0-8.2 ns after this fix (0.42 ms for the Meta-shaped database). None of these is a phone's number. Both
   points are in "Open (build 40)".
9. **"Untested on PC" also shows on the test host and the standalone server (rejected).** Those hosts do not run the game's
   engine, so the two settings do nothing there and nobody plays with them; the PC is where the wording matters, and "untested
   on PC" says the right thing there. Changing it would only move the page and its tests away from what PC players need.
10. **Two master functions read the platform-less default (guarded).** `SettingsLayout.ApplyOf` and `StateOf` use
    `SettingsSchema.Find`. That is right while no key with a per-platform default is a master's member or value. New test
    `SettingsLayoutTests.NoKeyWithAPlatformDefaultIsAMastersMemberOrValue` checks every key whose platform copy differs (today
    the two CRM settings on Android) against every master; a comment in `StateOf` points to it.
11. **The marker check does not compare a version (no change).** A check of `< 40` instead of "present" would turn the two
    settings on again whenever a later build raised the number, undoing a player's own "off". A later once-only change should
    test its own marker or threshold. The reviewer also called it fine as it stands.
12. **A flaky watchdog test (fixed in the test).** `WindowsThreadsTests.TheWatchdogWritesTheInjectedSnapshotInsteadOfProc`
    failed once under load. The cause: when the test's single drain came later than the first 300 ms threshold, the watchdog
    reported a STALL before it knew the game thread (`game thread: unknown`), and the test read that report as the first one.
    The test now reads only the STALL reports written after the game thread was known. No watchdog code changed.

*Review of part 2:*
1. **The room line after a hitch dump measured the wrong window (fixed).** It compared the room's end with the time before the
   native view and the time after the extract had been written. Now `ThreadDump.Capture` fills a `ManagedDumpTimes` (Stopwatch
   timestamps right before Mono's dump is requested and at the poll that saw it complete, or gave up) before the extract is
   written, and `EmbeddedHost.HitchDumpRoomLine` says where the room ended against that window:
   - `the managed dump above ran inside a bot spawn room: its CloseRoom was still running when Mono's dump completed; …`;
   - `… began in a bot spawn room, but the room ended 20.0 ms before Mono's dump began (during the native view; …): the game
     thread's block shows it after the room`;
   - `… and the room ended 3.0 ms after Mono's dump began and 57.0 ms before its poll saw it complete (…): the game thread
     may have left the room's code before Mono's dump reached it`;
   - `… ran inside a bot spawn room: the room ended 5.0 ms after Mono's dump's poll saw it complete (while the extract was
     written); …`;
   - with more than one room ended, the count and the last one's time; a dump that did not complete says "gave up".
   The line is written only when Mono's dump ran. The count of ended rooms is read before the room flag (the room clears its
   flag before it counts itself ended). The poll runs every 50 ms, so "saw it complete" is up to 50 ms after the real end.
   `docs/PLAYER-SETUP.md`'s `diagnostics.hitchDumps` row says what the line tells.
2. **The dump's closing line stated a cause it cannot know (fixed).** It now says `the game thread's block was not recognised
   in this extract (no block under GameApplication._UpdateWorlds): probably it had no managed frame entered from native code
   then (inferred), or Mono's dump left it out or the game thread was under another native entry (its block would then be
   above)`, and, for a dump that did not complete, `or Mono's dump did not reach it (the dump is NOT complete)`
   (`EmitDump` is told whether it completed). Part 2's 6.3 text above is to be read with this: the cause is inferred, and the
   game thread's block is under `_UpdateWorlds` when the game thread is inside its frame loop, not always.
3. **A background carried into a page pause skipped the build-38 grace (fixed).** When such a background was still set at the
   pause's end behind the open in-game browser (whose own pause sets the same flag), or still set just after the browser
   closed, the line said "still there" at once, and a poll later could say "back from the background". Now the line waits for
   the build-38 grace (`LeaseGraceMs`, 3 s): still set after it, one line from the background's real start (`the game went to
   the background 11.3 s before the page's pause began (40.2 s ago) and is still there 3.0 s after the pause ended`, then "back
   from the background after N s" at the return); back within it, one line with an upper bound (`the game was in the
   background from 11.3 s before the page's pause began until at most 0.4 s after it ended (at most 29.1 s; the in-game browser
   was open or the game's activity resumed after the pause, so its return was not seen)`). A background that began during
   the pause (not carried) with the browser closed keeps its immediate line, as in build 38. Two new tests.
4. **TS World tracking (fixed, and docs).** More than 8 TS Worlds alive at once dropped the oldest from the list, so its close
   was never counted. The status line now says so: `TS Worlds 12 created, 9 closed (1 not followed to their close: more than
   8 alive at once)`. Not changed, and said here: in the tester's pattern (about 6 TS World cycles after a match, so 12 lines
   per match) the 40-line limit is used up after about 3 matches, after which only the status line's counts remain; each line
   reads its callers with a `StackTrace` on the thread that raises the event (most likely the game thread, in the menu),
   bounded by the same 40 lines.
5. **Docs and nits (fixed):** the new `SaveAnchor` summary now sits above `ProfileSave`'s own; `docs/ARCHITECTURE.md` quotes
   the save line with its anchors; `docs/PLAYER-SETUP.md`'s `diagnostics.threadDump` row names the UTC file names; the room
   line reads `kept); 84 stored by the batch; new per-user databases 21 (…)` (a semicolon, also with nothing stored; the
   checklists' quoted part is unchanged); the 6.7 note: the Downloads mirror's `session.txt` file holds the same local-time
   stamp as its file names, and copies a tester sends from Downloads carry local-time names next to UTC contents; the owner
   decision below now names both.

**Tests (new or changed):** `GameDataHooksTests` (the new pinned value, two sign flips, plurals, the budget before the hash and
its status count, the first line's new wording), `BotSpawnHookTests` (the room line's "left out of the room's times above", a
large fingerprint left out of the room's total, the line after a room "whose is not known", the semicolon),
`RealCrmSpeedupTests` (the line's wording on the real engines), `HitchDumpLineTests` (rewritten: the room line against Mono's
dump's window, including a room that ended during the native view, and no line when Mono's dump never ran),
`ThreadDumpEmitTests` (the inferred cause, the incomplete dump), `WatchdogHitchTests.ACarriedBackgroundBehindTheOpenBrowserWaitsForTheGrace`
and `ACarriedBackgroundStillThereAfterTheGraceIsOneLineFromItsStart` (new), `MatchClockTests` (the TS Worlds not followed),
`WindowsThreadsTests` (the flake), `PcHostWiringTests` (the PC stub's new `Capture` overload and type), `SettingsLayoutTests`
(the evidence sentence; the new master guard).

**Device checklist changes:** in the diagnostics mode the room's times leave the fingerprints out, so they compare with
build 39's room lines directly; the `HITCH` lines' times include them. The line after a spawn hitch's dump says where the
room ended against Mono's dump. These are folded into "Build 40 as a whole" below.

### Version scheme (1.10.0)

**Decided by the owner (build 40).** Asked "Ship build 40 as 1.10.0, with build 29 as 1.0.0?", the owner answered **"Use
1.10.0"** (December 2026). Earlier they had said: "i didn't meant for you to use the build number as the version but rather do
proper versioning like 1.0.0 and so on, yk best practices and stuff" and "see the earlier builds and prs notes and catch up to
the latest version". Build 37 made the bare build number the product version; that was a misunderstanding, and it is
replaced now.

**The scheme** (details in `docs/RELEASING.md`, every version in `CHANGELOG.md`).
- Semantic Versioning 2.0.0. 1.0.0 is build 29, which the project already called the 1.0 release (the README badge
  "release-1.0 (build 29)"). Builds 1 to 28 are 0.1.0 to 0.24.0, build 30 is 1.1.0, build 31 is 1.1.1, builds 32 to 39 are
  1.2.0 to 1.9.0, build 40 is 1.10.0. Every "## Build N" heading in this file now names its version. No build after 1.0.0
  broke the public API, so there is no 2.0.0.
- The public API (what MAJOR protects): the APK installs over the previous one and keeps saves; saves and settings read as
  before; no setting removed or renamed without a migration; the page's HTTP API keeps its fields; the PC kit installs over
  the old install and uninstalls cleanly. Log formats and diagnostics are not part of it.
- People see "MCVS Encore 1.10.0 (build 40)"; machine fields carry "1.10.0+40" (the build as SemVer build metadata). The
  build number stays: bumped for every build handed to a device test, shown in parentheses.
- Tags: an annotated `vX.Y.Z` on the merged commit. 1.10.0 (build 40) is handed out as it is, by the owner's answer; from
  the next version on, a build handed out before the merge is a release candidate ("1.11.0-rc.1 (build 41)", `vX.Y.Z-rc.N`
  may be used), and a fix build after a handed-out build always gets a new version. No tag is pushed; tagging the
  releases already on main is the owner's call.
- Deliverables from now on: `mcvs-encore-1.10.0.apk` and `mcvs-encore-pc-kit-1.10.0.zip` (the exe inside keeps its name,
  `McvsOffline.PcKit.exe`).

**What changed.**
- *One source.* `Directory.Build.props`: new `McvsVersion` 1.10.0 next to `McvsBuild` 40; `InformationalVersion` =
  `$(McvsVersion)+$(McvsBuild)` ("1.10.0+40", with `IncludeSourceRevisionInInformationalVersion` false: the SDK had appended
  the git commit, "40+cec9f7a…", which the tools cut off, and which changed the tools' bytes with every commit);
  `FileVersion` 1.10.0.40; `AssemblyVersion` pinned to 0.1.0.0, what `Version` 0.1.0 gave before. `server/Core/McvsConstants.cs`:
  `McvsVersion.Semantic` = "1.10.0" (new), `Build` = "40", `Current` = "1.10.0+40", `Display` = "MCVS Encore 1.10.0 (build
  40)", `LegacyVersion` kept; new `TryParse` (a version into its SemVer and build) and `IsSemantic`. A test checks that the
  props and the constants agree.
- *The assembly versions, read with a metadata reader before and after* (Release builds): the PC server DLL and Android's
  embedded server DLL **0.0.0.0** before and after (they generate no assembly attributes; the patched game DLLs reference
  `McvsOffline.Server, Version=0.0.0.0`); the patcher, the PC kit, the net8 server library, the standalone host, the HD and
  spike tools **0.1.0.0** before and after. Only the tools' informational version ("40+<commit>" to "1.10.0+40") and file
  version (0.1.0.0 to 1.10.0.40) changed. The old props comment said the patched PC DLLs reference the 0.1.0 assembly; that
  was wrong (the PC server DLL is 0.0.0.0) and is corrected.
- *People-facing text* (`McvsVersion.Display` or `Describe`): the page's Status heading, Home and About ("MCVS Encore 1.10.0
  (build 40)"), its header ("1.10.0 (build 40)", also in the landscape in-game header next to the name, since the review fixes), the export's first line
  ("… made by MCVS Encore 1.10.0 (build 40)."), the text report's status line, the start lines `MCVS Encore 1.10.0 (build 40)
  embedded host starting (…)` and `MCVS Encore server 1.10.0 (build 40), data directory …`, `starts.txt` (`<time> android
  1.10.0 (build 40)`), the port probe (`MCVS Encore 1.10.0 (build 40) answers`), the PC kit's title (`MCVS Encore 1.10.0 (build
  40) - PC kit`) and its `kit 1.10.0 (build 40), sha256 …` lines, the spike's summary.
- *Machine fields* (`McvsVersion.Current`, "1.10.0+40"): `GET /` (`mcvs-offline/1.10.0+40`), `GET /_mcvs/status`, the status
  API's `version` (new field `semantic` = "1.10.0"; `build` stays "40"), the `Server: McvsOffline/1.10.0+40` header (`+` is a
  tchar, a test checks the product token), save bundles' `server.version` ("1.10.0+40", `server.build` "40"), install.json's
  `installer.version` and the server's `serverVersion` ("1.10.0+40"; `serverBuild` stays "40").
- *Old labels still read.* `Describe`: "1.10.0+40" gives "1.10.0 (build 40)", a bare "37" gives "build 37" (builds 37-39;
  "1.7.0 (build 37)" since the review fixes), "0.1.0-dev" and "mcvs-offline/0.1.0-dev" stay as they are, null or empty
  gives "?". Save bundles of builds 36 and older ("0.1.0-dev") and of builds 37-39 ("37") import as before (nothing checks
  the version) and read "MCVS Encore build N" ("MCVS Encore 1.7.0 (build 37)" since the review fixes). The
  PC kit compares installs only by `serverBuild`, a whole number: a build-39 install ("39") is OLDER BUILD for the 1.10.0 kit,
  and install over it, `--force`, verify, status and uninstall work as before (uninstall reads no version). Every log reader
  keys on " embedded host starting" or the time, so old and new start lines are all starts. The patcher's copy of the rule
  (`PcReportText.VersionText`) gives the same results; its new `WithoutSourceRevision` cuts an SDK commit suffix if one is
  ever added. The status line's install line is now `installed by: McvsOffline.PcKit 1.10.0 (build 40), server build 40, at
  …` (it was `… build 39 (server build 39) at …`).
- *The migration markers stay build numbers* (`crm.botNamesVersion` 30, `logging.fileLevelVersion` 33,
  `embedded.bots.dataDiagnosticsVersion` 38, `embedded.crm.defaultsVersion` 40). Nothing compares product versions.
- *Not changed:* the APK's versionCode 1173200 and versionName 1.17.32 (the game's), the assembly versions, every IL patch
  (the server DLLs' bytes change only through the version constants and text), the Android output pins (they use a stand-in
  server with a fixed MVID), every default.
- *Docs:* `CHANGELOG.md` (Keep a Changelog, every version from 0.1.0 to 1.10.0; 1.10.0 is marked as not yet released),
  `docs/RELEASING.md` (the scheme, the public API, the build number, tags, the deliverables' names), README (the badge
  `release-1.10.0 (build 40)`, a Versions section), ARCHITECTURE, ROADMAP, the settings-page and PC-port designs, the player
  setups.

**Tests.** `VersionTests`: `Semantic` is a SemVer core, `Current` and `Display` are built from it, the Server header is one
product token, `Describe` and the patcher's `VersionText` agree on every form (old ones included), `TryParse` cases, the props
equal the constants, the tools' informational version is `Current` and their file version 1.10.0.40, the tools' assembly
version 0.1.0.0, both shipped server DLLs 0.0.0.0 and carrying this version's constants, CHANGELOG.md's newest entry and the
README badge. Old save bundles (builds 37-39, a release candidate), install.json of each scheme, a build-39 PC install under
the 1.10.0 kit (OLDER BUILD) and a 1.10.0 one (current), old and new start lines (PcBootActivation, the kit's stall dumps,
`starts.txt`) and the port probe; the page smoke test checks the new header, heading and About.

### Review fixes (version scheme)

Two reviews of the version commit (compatibility; history and docs). Neither found a bug that breaks behaviour or
compatibility. Both confirmed the assembly versions: 0.0.0.0 for the two shipped server DLLs, 0.1.0.0 for the tools, before
and after. Read again with a metadata reader after these fixes: the same, byte for byte (PC server, embedded server, the
net8 server library, the patcher, the PC kit).

**Fixed.**
- *Release candidates could not be built.* RELEASING allowed "1.11.0-rc.1+41", but the only place for it was `McvsVersion`,
  which also makes the file version (a compiler warning and a wrong Windows version), and the tests wanted a bare X.Y.Z.
  Now `Directory.Build.props` has `McvsPrerelease` (empty) next to `McvsVersion`, and `McvsConstants.cs` has `Core` and
  `Prerelease`, from which `Semantic` is made. The file version takes only MAJOR.MINOR.PATCH and the build. A trial build
  with `rc.1` gave file version 1.11.0.41 and informational version "1.11.0-rc.1+41", with no warning. The tests accept an
  optional pre-release.
- *The rule for builds handed out before a merge contradicted itself.* RELEASING now says: 1.10.0 (build 40) is handed out
  as it is, by the owner's "Use 1.10.0"; release candidates start with the next version; a fix build after a handed-out
  build always gets a new version (the next `rc.N`, or the next PATCH: a fix of build 40 is 1.10.1). No two handed-out
  builds share a version or a file name. The line "several builds can share a version" is gone.
- *The landscape in-game header showed "1.10.0" without the build.* It now shows "1.10.0 (build 40)", like the portrait
  header. Checked in a headless browser at 600, 740 and 800 x 330: it fits, the tabs scroll as before. The header no
  longer shows "build –" before the status loads; it stays empty.
- *Old builds now show their version* (the history file asked for it). A table of builds 1 to 39 in `McvsVersion`
  (`OfBuild`, `DescribeBuild`) and in the patcher's `PcReportText` (`BuildText`). A save of build 37 reads "MCVS Encore
  1.7.0 (build 37)", one of build 9 "MCVS Encore 0.8.0 (build 9)". The port probe and the kit's `installed by:` line do
  the same. A build the table does not know reads "build N". A test checks both tables against CHANGELOG.md's headings.
- *The patcher's copy of the rule differed on hand-edited values.* `VersionText` matched "37\n" and "1.10.0+40\n" (a
  regex `$` before a line break) and accepted "1.10.0-rc.01+40". It now ends at `\z` and forbids leading zeros in numeric
  pre-release identifiers. The equality test runs on these inputs and on every number from 0 to 45.
  `WithoutSourceRevision("0.1.0+<commit>")` gives "0.1.0" again.
- *The PC kit built without the server DLL on a fresh build.* See "Checks" below. The solution's build dependency is
  replaced by the project reference.
- *Docs.* CHANGELOG 1.1.1 says what build 31 did (`MCVS_Meta.xlsx` restored from memory per bot; the agent-select freeze
  was fixed in 1.2.0). 1.1.0 says "fewer hitches". 1.0.0 names the Cosmetic crate as the one check left, which the owner
  confirmed with the build-30 report (the STATUS summary said the same thing differently). The 1.10.0 entry and the
  README say what the tester measured: no spawn hitch in 3 matches, against 3 of 3. "In place of "build N" (builds
  37-39)". RELEASING: the old file names (builds 33 to 39 by build, earlier ones by commit, the PC kit an exe), "no
  release tags pushed yet" (a stray `test` tag exists), minSdk 21 and both ABIs as part of the public API, the shields.io
  badge of a release candidate. Stale comments in `KitServer.cs` and `InstallManifest.cs`; the build-37 sentence at the
  top of this file now says it was replaced. settings-page.md describes the header and the old saves' labels.

**Not changed, with reasons.**
- The OLDER BUILD texts keep naming build numbers ("this kit is build 40"). The verdict compares build numbers only, and
  the kit has no version table entry for itself: build 40 and later carry their version, and `Status` gets only the build.
  The kit's version is in its title and `installed by:` line.

**Tests.** `VersionTests`: `Core`, `Prerelease` and `Semantic`, the props' three values, the file version without the
pre-release, old builds against CHANGELOG.md, the patcher's rule on the new inputs, `WithoutSourceRevision`. Save bundles
of builds 9 and 37-39 read with their versions, an unknown build 41 as "build 41". The port probe, install.json and the
kit's status line read old builds with their versions. The page smoke test checks that both header places show the same
"X.Y.Z (build N)".

### Build 40 as a whole

**What it is.** Part 1: the owner's answer "On for Android only": `embedded.crm.batchNewDatabase` and
`embedded.crm.indexedApply` on by default on Android (a once-only turn-on of build 39's stored false, marker
`embedded.crm.defaultsVersion`), off and experimental on PC; the schema's first per-platform default; a CRM fingerprint of
each new per-user database (one call more in the `crmtables` helper); the batch's help. Part 2: the logging fixes of the
tester's build-39 report (the gate split, one background line, the dump's closing line and room line, every line limit
counted, applied against stored changer sets, the save lines' anchors, the dump names in UTC, the TS World lines, plurals).
The review fixes: the fingerprint's hash spreads its high bits (two sign flips no longer cancel), the bots' fingerprints are
left out of the room's times, nothing is hashed past the line limit, the line outside a room says whose database only when
it is known, the evidence sentence says what the tester measured, the hitch dump's room line is measured against Mono's dump
itself, the closing line calls its cause inferred, a carried background waits for the grace, TS Worlds not followed are
counted, a flaky test fixed. The version scheme: version 1.10.0 (the owner's "Use 1.10.0"; SemVer with build 29 as 1.0.0),
"MCVS Encore 1.10.0 (build 40)" for people and "1.10.0+40" in machine fields, `CHANGELOG.md` and `docs/RELEASING.md`. Nothing
posted on GitHub, no tag pushed.

**Defaults.** `embedded.crm.batchNewDatabase` and `embedded.crm.indexedApply`: true on Android (a stored false of build 39
turned on once), false on PC. Every other key keeps its default; Faster match start on, Dynamic bots on, stepGateMode
`always`, serverMultithreaded false.

**IL.** Part 1 only (`crmtables`, Gameloft.Engine.dll, both builds): the patch's own helper `McvsCrmTables.RaiseLoaded` ends
both its paths with `ldloc.0; call Loaded; ret` (`Loaded` latched through the patch's `hooksMissing` latch, forwarding to
`GameDataHooks.CrmDatabaseLoaded(object)`); the fingerprints of the five changed game methods unchanged on both builds; sites
by operand as before; ILVerify the same 6 findings before and after; the Android output pin of Gameloft.Engine.dll moved (reason
in `AndroidOutputUnchangedTests`); the PC hook contract has one more import. Part 2 has no IL change.

**Checks.** The builds (the solution, the embedded DLL against `MCVS_REFS`, the PC server DLL against `MCVS_PC_REFS`, the
patcher and the PC kit, each with `--no-incremental`) pass with no error. With the version scheme the solution's rebuild
started to fail now and then: the PC kit embeds the PC server DLL, and a rebuild could compile the kit while the server
project had just cleaned that DLL. Since the version review fixes the kit has a build-order-only project reference to the
PC server and adds the DLL as a resource in a target, after that reference was built (it was added at evaluation, so a
fresh build made a kit without it); a fresh worktree's build and two rebuilds in a row pass, and the kit carries the DLL.
The four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1
MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`, `/tmp/mcvs-embed-tests` removed between runs (after the version review
fixes):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1739 | 1723 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1766 (207 / 373 / 1186) | 1763 (205 / 373 / 1185) | 3 |
| PcKit | 68 | 68 | 0 |
| PcSpike | 62 | 61 | 1 |

Against the review fixes' run: 17 tests more in Tests, 6 in Embed and 2 in PcKit, all of the version scheme and its review
fixes.

The 20 failures are the known environmental ones: 13 need the Android data pack, 2 real-client end-to-end tests,
`RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`; the PC
install's data view.

**Checks (APK, PC kit, PC end to end):** on `d4dfde6`, after a `--no-incremental` rebuild of the solution, the embedded and PC
server DLLs, the patcher and the PC kit (0 errors). The files are named by version, as `docs/RELEASING.md` says (the owner's
"Use 1.10.0"):
- APK: `mcvs-encore-1.10.0.apk`, sha256 `43d5affb5b112b0b600a1432fc438ec36de3f80b7a3d3a61c17a2ddb4cb48112`, from the
  original 1.17.32 APK with the default patches. Same key as builds 22-39 (certificate SHA-256 `fc0db84e…7357d16`), so it
  installs over build 39 and keeps the saves; apksigner verify OK. versionCode 1173200 and versionName 1.17.32, the game's, as
  before. A second build gives the same bytes. Its server DLL is the embedded build's
  (`d71a55dc2a6e106a03d0dae5597fd00b24cc37162f5e7fa8d5a822d88328aff3`).
- PC kit: `mcvs-encore-pc-kit-1.10.0.zip` (sha256 `4a4abb432cd5291b87ae4f65dd821d72fb4bd4e045ad1a4b90ced0a1d0c087bd`), the
  exe inside `1c70fe39cd9d9d6ea10b13e0448bf294c4113f86cf98d36b8a81e282b8787f3e`, the PC server DLL
  `1fa1c3833c668255081c6cde84e536b266ddaaa95a148d0de498aa5372e76451`. Two publishes give the same bytes. The exe's bundle,
  taken apart, carries that PC server DLL byte for byte.
- Assembly versions, read with a metadata reader (System.Reflection.Metadata): the PC server DLL, the embedded one and the
  APK's copy are 0.0.0.0, as build 39's PC server DLL and APK copy; the patcher and the PC kit are 0.1.0.0, as in the build-39
  exe. Only the file version (1.10.0.40) and the informational version (`1.10.0+40`) of the tools changed. The patched PC game
  DLLs reference `McvsOffline.Server` 0.0.0.0.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` ("MCVS Encore 1.10.0 (build 40) - PC kit", `installed, current`, "installed by: McvsOffline.PcKit 1.10.0
  (build 40), server build 40", the same 28 patches as build 39). ILVerify of the six patched DLLs against their originals: the
  same findings before and after on all six (0, 1, 290, 3, 0, 0 errors; an empty diff with the paths normalized), and the same
  as build 39's patched DLLs. `install --force` writes the same bytes (only `install.json` and the kit log change);
  `uninstall` leaves the folder identical to the original.
- The upgrade from build 39, with the build-39 kit exe (sha256 `f48b207a…6692d`; its managed files taken out of the exe and run
  with .NET 8 on Linux, as the 1.10.0 exe's): after its `install`, the 1.10.0 kit's `status` says `OLDER BUILD (39; this kit
  installs build 40)` and shows "McvsOffline.PcKit 1.9.0 (build 39)", and `verify` stops with the same OLDER BUILD error (exit
  1). `install` over it then gives `installed, current`, `verify` passes, and the folder holds the same bytes as a fresh 1.10.0
  install (`install.json` and the kit log aside). `install --force` changes only `install.json` and the kit log; `uninstall`
  leaves the folder identical to the original. `install --force` straight over the build-39 install, and `uninstall` straight
  over it, also leave the folder identical to the original after the uninstall.
Not run on Windows, and not on a phone.

**Device checklist (build 40 as a whole), in this order:**
1. *Android, the start's first lines:* `settings embedded.crm.batchNewDatabase true, embedded.crm.indexedApply true (…; both on
   by default on Android since build 40; …)`. On a phone that had build 39: once, `settings: embedded.crm.batchNewDatabase and
   embedded.crm.indexedApply turned on once (build 40 …)`; at the next start no such line. On the page, Bot behaviour › Match
   loading shows both rows on, without the "Experimental" badge; turn one off, Save and restart: it stays off.
2. *The player's fingerprints:* a few `crm tables: Design/MCVS_….xlsx: CRM fingerprint … after its load (…)` lines at the
   start, each with its time; send them with the times.
3. *The bots' fingerprints:* with the diagnostics mode on, each `bots: CloseRoom` line has `CRM fingerprints (…, X ms left out
   of the room's times above, …): MCVS_Meta … (7 bots), …` (one fingerprint per kind expected) and `changer sets applied 0
   (…); N stored by the batch`. The room's times leave the fingerprints out, so they compare with build 39's room lines
   directly; a `HITCH` inside a bot spawn includes them. Without the diagnostics mode: `CRM fingerprints of the bots: only in
   the diagnostics mode`.
4. *A status line in a match:* the gate split's counts add up to at most the cap's "of N", with `(K samples before the cap was
   known not in the split)` when some were; `lines not written (…)` and `… more 'physics: … World #' lines not written` only
   once a limit was reached.
5. *The page and Home:* open the page, press Home, come back, close it, open it again soon: at most one background line per page
   pause.
6. *After a match:* `TS World N … created` / `… closed after …` lines with their callers if the TS World is made again, and the
   status line's `TS Worlds N created, M closed`.
7. *In the diagnostics mode, a spawn hitch with a dump:* the closing line names the left-out blocks and says whether the game
   thread's block was recognised in the extract (the cause it gives is inferred); the next line says where the room ended
   against Mono's dump (before it began, while it ran, or after its poll saw it complete); the file name ends in `Z.txt`.
   Send the dump file too.
8. *For a tester willing:* the diagnostics mode on, one session with both CRM settings off (turn them off, Save and restart) and
   one with both on, on the same map, the same day, no other setting changed: the fingerprints of each database kind must
   match between the two sessions (build 40's review fixes changed the hash: compare only logs of the same build). Send both
   logs.
9. *PC:* the start line says `false … false (…; both off by default here, untested on PC; …)`, the page shows the two rows off
   and marked "Experimental", no "turned on once" line; the player's fingerprint lines appear at the start.

**Open (build 40).** Nothing of build 40 was tried on Windows. On a phone, a third-party tester's build-40 logs measured the
fingerprint's cost (one phone, one test; see "Build 41"): about 22 ns per cell warm, about 2.2 ms per 7-bot room, about 0.4
ms for the first fingerprint of a start (not the feared 3.8-4.1 ms of the real-engine test), 2-3 ms for the player's at a
start. Still open: 6.3's cause; the compact status line. The TS World lines stop after 40 per start (about 3 matches in the
tester's pattern), then only the status counts remain. Candidates, not done: the generated profile's reuse across rooms (the
player's summary is built again in every room, about 57-68 ms per room after the first in the tester's log); the match-end
reuse's step 2 (a state fingerprint next to the text compare, still in shadow mode); a stepGateMode `auto` A/B; a PC A/B of
the two CRM settings (before any PC default changes); a per-setting A/B (batch only, index only). Still open from earlier
builds: the cause of build 36's slow DogDays minutes, Glass against Frosted.

**Open, for the owner.** None blocks build 40. For later:
- when (or whether) the two CRM settings are tried on PC (a PC A/B) before any PC default changes;
- whether the Downloads mirror's session names, and the local-time stamp inside its `session.txt`, should move to UTC like the
  dump files (they stay in local time, which is what a player browsing Downloads expects; the log does not print them, but a
  tester's copies from Downloads carry local-time names next to UTC contents, which tells the phone's UTC offset);
- whether to tag the releases already on main (v1.0.0 for build 29 to v1.2.0 for build 32) and the stacked builds 33 to 39
  once they are merged (merge commits, not squash, keep their build commits in main's history). The version scheme itself
  was decided: "Use 1.10.0" (see "Version scheme (1.10.0)").

## Build 39 (1.9.0, December 2026): the bot spawn's CRM work timed and counted, and two experimental settings for its A/B (part 1); the diagnostics of the next A/B: the page's lease, the gate summary, the frame lines, the status cadence, the match-end save's shadow mode, the leftover physics A/B, the log copies in bootstrap.log, the dump budget, two privacy fixes (part 2); the review fixes

On `wip/b39` (`McvsVersion.Build` is `39`; it starts from `wip/b38` = build 38 at `c78cadb`, open as PR #28, stacked on #27,
#26, #25, #24 and #23). Part 1 follows the ranked build-39 list of a device report on a third-party tester's build-38 logs
(a Galaxy S26 Ultra at 120 Hz, two starts of three matches each, posted on GitHub issue 21; the report is kept outside the
repository, and nothing of the logs is copied here): its item 4's CRM part and two of its spawn-line fixes, then items 1 and
2. Part 2 follows the rest of the list (items 3 to 9 and the privacy follow-ups). Nothing here is tried on a phone or on
Windows yet, and no device effect is claimed.

**Decided by the owner (build 39).** In build 31 the owner chose to time the CRM chain of a bot's spawn, not change it,
because each changer set may matter to the `DatabaseLoaded` listeners. Build 39 may change it **only behind settings that are
off by default**, so the next device logs can compare (an A/B). The diagnostics mode must not turn them on (the A/B stays
clean). The page shows them in Bot behaviour › Match loading as clearly marked experimental rows that are **not members of
Faster match start** (its On preset does not turn them on and its state does not change). All three are done that way.

### Part 1: the bot spawn

**Why.** The tester's six rooms took 855-902 ms each for 7 bots; the three `GetSignature*List` calls and their picks were
460-513 ms of each (52-59 %). Three of the five thread dumps caught the game thread in this chain: `CreateBotWithProfile` →
`GetSignatureBackgroundsList` → `PlayerProfileComponent.GetDatabase` → `PerUserDatabase.GetDatabase` → a
`PerUserDatabase_DatabaseLoaded` handler → `Database.set_Changer` → `Database.Load` → `OnTableLoaded` →
`Table.ApplyCRMTableChanges` (two of the three samples in the linear `GetRowByFieldValue` scan). Per room the log has 42
MCVS_Meta restores and 14 "got other CRM cells" lines, the same in all six rooms. What the build-38 logging could not show:
- the full CRM applies were timed nowhere; the room line's `CRM table restores` (8-14 % of the room) are only the row copies;
- the crm lines stop at their per-start limits (40 changer lines, 80 file lines): the third room of each start had none;
- the watchdog's spawn context named the template phase "GetProfileTemplate's own work" in rooms with generated profiles;
- the FedId phase (build 38) was on no room line: phases under 0.05 ms were dropped silently, although build 38's checklist
  asked testers to look for it.

**The chain, derived again** (the b33 Android 1.17.32 and b35 Steam 1.17.30 decompiles, read-only; the tester's log):
- `PerUserDatabase.GetDatabase(path, credential, acceptInvalid)` (identical on both builds): for a new key, `new Database()`,
  `database.File = path` (its `Load`: the first restore; the Changer is null, so no cells), `databases[key] = database`, then
  `DatabaseLoaded?.Invoke(new DatabaseLoadedArgs(database, credential))`. The event is static, so in our single process the
  handlers of every World run on the bot's database.
- The subscribers in every assembly of both builds (a search for `add_DatabaseLoaded`: only Game.dll and Gameloft.Engine.dll):
  `CRMComponent.PerUserDatabase_DatabaseLoaded` (`Changer = GetChanger(CrmConfig?.RawGameParameters, File)`),
  `GameplayCRMComponent.PerUserDatabase_DatabaseLoaded` (the GS: the server settings' cells; a client: its `databaseOverrides`,
  an empty changer when there are none) and `ScheduleDataTableController<T>.PerUserDatabase_DatabaseLoaded`. The two CRM
  handlers only set `Changer`; neither reads a table.
- `Database.Changer`'s setter: for a different object, the old or the new changer has table changers → reload; from null it
  applies in place (`OnTableLoaded`), otherwise `Load(File)` (a restore from memory since build 31) and a full apply, then
  `TablesLoaded`.
- So per bot: restore 1 (the new database), an empty changer (no reload; build 30's "same cells" check returns before its line
  when one side is empty), the 29-table GS set (restore 2 and an apply; no line, for the same reason), the player's 28-table
  set (`tables 29 -> 28`, restore 3, an apply), the GS set again (`tables 28 -> 29`, restore 4, an apply): 4 restores, 3 full
  applies, and the last state is the GS set's, as on Gameloft's own servers. The log's per-bot timeline matches it.
- `ScheduleDataTableController` (Gameloft.Engine; `GameNotificationComponent.RuleSetController` and
  `NotificationAuthorityComponent.Controller`) subscribes in its constructor. Its handler acts only when its own database has
  the same file (`Database != null && database.File == Database.File`): then `SetDatabase(newDb)` (it subscribes the new
  database's `TablesLoaded`) and a typed `GetTable` of the new database's rows, during the event, and later
  `RefreshRuleSet`, whose writes into the notification configs depend on the order of what it saw. Its file is
  `DatabasePath` from the component's template data, which is not in the repository; the tester's log shows
  `Design/MCVS_Notifications.xlsx` parsed once as a new database at boot and never again, so it most likely watches that file
  (inferred). Whatever it watches, the batch below is never used for a database whose file a controller watches.
- One more side effect, PC only: Steam's `Database.ApplyCRMTableChanges(CRMDatabaseChanger)` sets the global
  `GameApplication.IsDisableGamepadAimAssist` from any changer table whose name contains `GamepadAimAssist`. No CRM document of
  this server has such a table (repository search), but the batch guards it anyway (below).

**What changed.**
- *(a) The CRM work on the room line* (`hosts/embedded/GameDataHooks.cs`; IL below). Every full CRM apply
  (`Database.OnTableLoaded`'s `ApplyCRMTableChanges(Changer)`) is counted and timed with Stopwatch ticks; every row lookup of
  `Table.ApplyCRMTableChanges` is counted with the rows the game's scan walked (up to the row it found, or all of them; a map
  build counts its rows); every changer set, every new per-user database and every batch is counted. The `bots: CloseRoom`
  line gets one part after the row copies: `CRM applies 21 full (35.2 ms; 4410 cells, 123456 rows walked, 0 cells by index),
  changer sets 28 (14 other cells: the game reloads, 7 the same cells: kept), new per-user databases 21 (batched 0, not
  batched 0), per bot 3.0 applies (5.0 ms), 630 cells, 17637 rows walked, 6.0 restores; embedded.crm.batchNewDatabase false,
  embedded.crm.indexedApply false` (the numbers here are made up). The status line gets `crm applies: …` (totals since the
  start). Per call: a Stopwatch read or two, Interlocked counters, no allocation, no reflection. Counting the rows a scan walked
  walks them once more up to the found row (a reference compare per row), inside the timed apply: on the development machine
  about 2-3 % of a scan's time (.NET 8, 300 rows; not Mono, not a phone), on the scan side only (every cell with the index
  off, a column's first lookup with it on), so it favours the index a little in the comparison (since the review fixes).
- *(a) A summary when the crm lines run out.* A room in which a `crm tables:` line was not written because of the per-start
  limits gets one line after its room line: `crm tables: CloseRoom 3: 52 lines not written (the per-start limits: 40 changer
  lines, 80 file lines); this room: CRM table restores …, CRM file parses …; CRM applies …`.
- *(a) The context's phase name.* The watchdog's `context: inside CloseRoom …` names the template phase as the room line does
  (`the generated profile (patch 'botloadout': …)` in a room with generated profiles; `TemplatePhaseName(generated, calls,
  reads, copies)` is shared).
- *(a) Small phases are named.* A phase that ran but took less than the line's floor (0.05 ms on the room line, 1 ms on a slow
  bot's line) is listed by name with its count at the end of the phase list: `…, under 0.05 ms: the profile's FedId (set by
  reflection) (7), OnPlayerListChanged (7)`.
- *(b) Experimental: a new per-user database's changers applied once* (`embedded.crm.batchNewDatabase`, default false). In
  `PerUserDatabase.GetDatabase(string, Credential, bool)` the new database's `DatabaseLoaded?.Invoke(args)` goes through
  `McvsCrmTables.RaiseLoaded`. With the setting on, a database whose Changer is still null, and the hook's yes
  (`CrmBatchBegin`: every handler is one of the two CRM handlers, or a `ScheduleDataTableController` whose own database is null
  or has another file), the database's new `mcvsBatch` field is set while the handlers run; the Changer setter's new first
  branch then keeps the game's identity test, stores the changer, counts it and notes whether the game would have reloaded
  (`changer?.TableChangers.Count > 0 || value?.TableChangers.Count > 0`, the game's own test), without reloading. In a finally,
  after the last handler (also when a handler throws), the new `Database.McvsFlushBatch` applies the stored changer once
  (`OnTableLoaded(null)`, which raises `TablesLoaded`) when any stored set would have reloaded. A changer with a table whose
  name contains `GamepadAimAssist` first applies what is pending and ends the batch (the game's setter from that set on), so
  the PC side effect is never skipped. Any other handler, a controller of this file, the setting off, or a missing server DLL:
  the game's Invoke, unchanged.
  Why the result is the game's ("must stay identical", §8 item 1 of the report):
  - every handler still runs, in order: the game's own `Invoke` of the same delegate list; only the setter's work is deferred;
  - `Changer` is the last handler's object: each set stores its object;
  - the final rows equal the unpatched ones: the database is new, its rows are the file's (the first `Load` applied nothing,
    the Changer was null), no handler reads a table during the event (a controller of this file refuses the batch), and no
    other thread sets its Changer then (the database is already reachable through `PerUserDatabase.GetDatabase(key)`, and
    the batch's fields have no lock: the batch assumes this, which holds for every Changer setter in both builds, the bots'
    databases being set only on the spawning thread; since the review fixes), so the file's rows plus the last changer's cells are what the game's last reload gives (after the last set
    that reloads, every later set has no table changers, so their cells are nothing);
  - `TablesLoaded` is raised once after the final state (the game: once per reload, with no subscriber on a new database
    during the event, for the same reasons);
  - a throwing handler leaves the state of the last completed set: the finally applies the changer stored by the last
    completed set, and the exception goes on as before.
  The differences that stay, and only if the game's own code fails (never seen; the player's own cells are applied to the
  player's database at every login too): when the apply of an intermediate changer would throw, the batch does not run it;
  when the deferred final apply throws, the game would have thrown inside the handler whose set reloaded last (later handlers
  not run, Changer that handler's object), while the batch has run every handler, holds the last handler's object and throws
  from its finally (an exception of a handler is then replaced by the apply's); and the batch's line, written before that
  apply, says `the last changer is applied once now` (since the review fixes; it said `applied once`).
  Expected effect (inferred from the log, not measured): per bot 1 MCVS_Meta restore and 1 full apply instead of 4 and 3, no
  "got other CRM cells" lines in a room, the room's restores about 21 instead of 42.
- *(c) Experimental: the row lookup through an index* (`embedded.crm.indexedApply`, default false).
  `Table.ApplyCRMTableChanges` starts with `McvsCrmTables.TableApplyBegin()` (the maps of this thread start empty), and its
  `GetRowByFieldValue<string>(IndexField, CellRefValue)` becomes `McvsCrmTables.RowFor(this, IndexField, CellRefValue,
  fieldIndex)`. With the setting on, `GameDataHooks.CrmRowFor` answers from a map of the index column: the FIRST row per key
  (FirstOrDefault), the key made as the game's `EqualsAfterConvert<string>` makes it (`TryConvert<string>` is
  `Convert.ChangeType(cell, typeof(string), CultureInfo.InvariantCulture)`, false on any exception: that row never matches),
  compared ordinally as `string.Equals(object)` does; the field looked up as `GetFieldIndex` does (the first equal name). It
  falls back to the game's scan (-2, then the game's own `GetRowByFieldValue`): with the setting off; for the first lookup of
  a column in a table apply (one scan is cheaper than a map; the second builds it); for a column the apply has written into
  (every write of the game's apply goes into the row the lookup returned, at the apply's field index, so marking that column
  after each lookup keeps every map equal to what a scan would see; this covers the report's rule, a changer that writes any
  index field, exactly); for a key that converts to null or a null or short row (the game's scan would throw when it reaches
  it); on any failure. The maps are per thread, reused and cleared; no reflection.
- *(d) The page* (`SettingsSchema.cs`, `SettingsLayout.cs`, `index.html`). Two rows at the end of Bot behaviour › Match
  loading, **Apply a new bot's CRM cells once** and **Find server cell rows through an index**, with an "Experimental" badge
  (the schema's new `experimental` field, sent only when true). They are members of no master: Faster match start does not
  turn them on, they do not change its state and they are not dimmed while it is off. Their help says what they do, that they
  are off by default for a comparison in the next bug report, and that Faster match start does not turn them on. The page is
  248,380 bytes (limit 262,144).
- *Version:* `McvsVersion.Build` = "39", `<McvsBuild>39</McvsBuild>`: everything shows "build 39".

**Evidence.** The device report's sections 4.1 (phase table), 4.2 (the chain, the counters, the per-bot timeline, the
listener), 5.2 items 3-5 and 8 items 1, 2 and 4; the tester's two bootstrap logs (the per-bot restore and "other cells"
lines, the one new-database parse of the notifications file, the room lines); the decompiles named above (`PerUserDatabase`,
`Database` and `ScheduleDataTableController` identical on both builds apart from Steam's GamepadAimAssist code); the search of
every assembly of both builds for `DatabaseLoaded` subscribers.

**Defaults.** `embedded.crm.batchNewDatabase` false, `embedded.crm.indexedApply` false (both new; written into
`settings.json` as false at the start). The diagnostics mode does not touch them; Faster match start does not either. Every
other key keeps its default. With both off the patched code runs the game's code (the tests prove it), timed.

**IL** (patch `crmtables`, Gameloft.Engine.dll, Android and PC; `patcher/Patches/CrmTablesPatch.cs`). Three more methods are
changed, each checked against its fingerprint first, the same on both builds: `Database.OnTableLoaded`
`454553878dc2d1c0f52fc6ade983d74ba427c0f8a33d4757ad14aef22f0e2434` (`ApplyBegin`/`ApplyEnd` around its one
`ApplyCRMTableChanges(Changer)`, found by operand after `ldarg.0; ldarg.0; call get_Changer`), `Database.Table.ApplyCRMTableChanges`
`d7c03ced467259991752b4ddb564eaf6224518c3d0291f72b0d4330fd03a5acc` (`TableApplyBegin` first; its one
`GetRowByFieldValue<string>` after `GetFieldIndex`, fed by `ldarg.0, IndexField, CellRefValue`, becomes `ldloc fieldIndex;
call RowFor`) and `PerUserDatabase.GetDatabase(string, Credential, bool)`
`894b8b3dcdcdd2f8aa24ddca106d75c284a4e895b8f3b4bd682439f13413b958` (its one `Action<DatabaseLoadedArgs>.Invoke`, after `new
Database()`, `databases[key] = …` and `new DatabaseLoadedArgs`, becomes `call RaiseLoaded`, the same stack). The Changer
setter (fingerprint unchanged, `6e201fcb…`) gets the batch's branch before build 30's prefix. Database gets four internal
fields (`mcvsBatch`, `mcvsBatchReload`, `mcvsBatchStopped`, `mcvsBatchSets`) and `McvsFlushBatch`; the helper
`McvsCrmTables` gets `RaiseLoaded`, `RowFor`, `SideEffects` and latched `BatchBegin`, `BatchEnd`, `ApplyBegin`, `ApplyEnd`,
`TableApplyBegin`, `Scanned`: every hook goes through the patch's existing `hooksMissing` latch (a missing hook disables all of
them and the game's code runs; it never breaks the game). ILVerify: the same findings before and after on the whole
assembly, none in the changed methods. Android output pin: Gameloft.Engine.dll's file, method and reference-table hashes moved
(`AndroidOutputUnchangedTests`, reason in the comment); the other files are unchanged. Report notes: `crmtables` 2 → 4.

**Log lines (new or changed):** the room line's `CRM applies … , changer sets …, new per-user databases …, per bot …;
embedded.crm.batchNewDatabase …, embedded.crm.indexedApply …` and `…, under 0.05 ms: …`; `crm tables: CloseRoom N: … lines
not written (…); this room: …`; `crm tables: <file>: a new per-user database's DatabaseLoaded handlers ran as one batch: N
changer sets stored, the last changer is applied once now (embedded.crm.batchNewDatabase)` (or `nothing to apply`, or `ended early
(a changer with a GamepadAimAssist table: the game's setter from there on)`) and `… run one by one (not batched: <reason>)
(…)`, at most 20 per start and only with the setting on; the status's `crm applies: …`; the start line `settings
embedded.crm.batchNewDatabase false, embedded.crm.indexedApply false (the game's CRM sequence and row scan; every CRM apply
is timed on the 'bots: CloseRoom' line)`; the watchdog's context names the generated profile.

**Tests:** `RealCrmSpeedupTests` (new; the real Gameloft.Engine.dll of Android and of Steam, the shipped engine next to the
patched one with the switch off, on and without the server; the engine's file read, the File setter's `GlfStream.Exists` and
the Database constructor's `GameApplication.Instance` read replaced in every copy by stand-ins; Steam's engine runs with the
Android game's Newtonsoft.Json, which this net8 host can load):
- `ABatchedNewDatabaseHasTheShippedRowsChangerAndOrderWithOneRestoreAndOneApply`: 7 credentials, four handlers (none, A, B, A
  again as a new object; look-alikes of `CRMComponent`'s handler, the first watching `TablesLoaded`): the same rows, the
  last handler's Changer object, the order h1-h4, `TablesLoaded` 3 times shipped and once batched, both after the final
  state; file reads 28 → 2 and full applies 21 → 7 with the switch on, the batch line per database, no "other CRM cells" line;
- `AThrowingHandlerLeavesTheStateOfTheLastCompletedSet`: h3 throws: the same exception, A's object and rows, h4 never ran;
- `AWatchingControllerAnUnknownHandlerOrAnAimAssistTableKeepTheGamesSequence`: a real `ScheduleDataTableController` of this
  file refuses the batch (its line), one of another file does not; an unknown handler refuses it; a GamepadAimAssist table
  ends it early; the shipped results every time (on Steam the GamepadAimAssist apply throws in the shipped and the patched
  engine alike: `GameApplication.Instance` is null outside the game);
- `TheIndexedLookupGivesTheShippedRowsOnGeneratedTables`: 400 generated tables and changers (duplicate keys, empty strings,
  numbers and booleans as keys, a duplicated field name, changers writing into their own or another changer's index column,
  missing fields, null cells, short rows, a JSON array cell), applied through `Database.Changer`: the same rows, or the same
  exception (the game's scan threw in 58), with the map on, off and without the server; 838 cells answered by the map;
- `TheBuild39IlIsTheVerifiedChange`, `IlVerifyAcceptsTheBuild39Methods`.
`RealHitchPatchTests` (the fingerprints of the three methods on both builds; build 30-31's scenarios still give the shipped
tables with the new IL; the setter's prefix order), `GameDataHooksTests` (the indexed lookup's rules; only known handlers may
batch; the status part), `BotSpawnHookTests` (the room line's CRM part per room and per bot, work on another thread not
counted; a room whose crm lines hit the limit gets the summary; the context's generated-profile name; the FedId phase named
under 0.05 ms), `PcHookContractTests` (seven more imports), `AndroidOutputUnchangedTests` (the Engine pin), `RealGameTests`
(notes), `SettingsLayoutTests` (the experimental rows in Match loading, members of no master, Faster match start's state
unchanged by them), `SettingsSchemaTests`, `page-smoke.js` (the two rows marked "Experimental" and off; turning one on leaves
Faster match start on, with no Unsaved mark; Faster match start off and on leaves them as they are; fixture and live server).
All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`,
`/tmp/mcvs-embed-tests` removed between runs:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1717 | 1701 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1719 (201 / 372 / 1146) | 1716 (199 / 372 / 1145) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `c78cadb`: 13 need the Android data pack, 2 real-client end-to-end
tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`;
the PC install's data view). One intermediate run of "the rest" also failed `EmbeddedDllResolutionTests`: the batch's handler
check called `Type.GetGenericTypeDefinition`, which the game's trimmed mscorlib has only as a throwing stub (the hook's
try/catch would have made every batch "not batched" on a phone); it now compares the closed type's namespace and name, and
the runs above are after that fix. The three builds pass with no error.

**Device checklist (part 1): the A/B, in this order.**
1. *The start's first lines:* `settings embedded.crm.batchNewDatabase false, embedded.crm.indexedApply false (…)`. On the
   page, Settings › Bot behaviour › Match loading shows the two rows marked **Experimental**, both off; Faster match start on.
2. *Same map if automatch lets you choose it (tell us), Bot emote test off, 2-3 bot matches with both settings off.* Each
   match's `bots: CloseRoom` line now has `CRM applies N full (…)`, `changer sets …`, `new per-user databases …`, `per bot …`
   and the phase list ends with `under 0.05 ms: the profile's FedId (set by reflection) (7)` or similar. A third room in the
   same start now gets its CRM numbers too, and once the crm lines' per-start limits are reached a `crm tables: CloseRoom N:
   … lines not written …` line.
3. *Turn both on* (Bot behaviour › Match loading), **Save and restart**, a few minutes of cool-down (the status lines' thermal
   headroom and CPU caps back to about where they were), then *2-3 bot matches on the same map*.
4. *Compare the CloseRoom lines of the two halves:* the room's total, the three `GetSignature*List` calls, `CRM applies` (count
   and ms; with the batch about 1 apply per bot for MCVS_Meta instead of 3), `CRM table restores` (about 21 per room instead
   of 42 is the expectation), `changer sets … other cells` (14 per room before, 0 expected), `cells by index` (above 0 with
   the index on), `rows walked`, and the GC counts. Also look for `crm tables: …: a new per-user database's DatabaseLoaded
   handlers run one by one (not batched: …)`: if it appears, send it (a listener we do not know).
5. Then turn both off again (or keep them on if nothing looked wrong; tell us which).

**Open (part 1).** Nothing of it is tried on a phone or on Windows. The effect of either setting on the spawn pause is not
measured; the gain of the batch is inferred from the log's timeline (about 32-36 ms per bot), the index's not at all
(the applies were untimed until now). Which file the notification controllers watch is inferred from the log (the batch is
refused at run time if a controller watches the new database's file). The APK and the PC kit are not built for part 1. Items
3 to 9 of the report's list are part 2's (below); items 10-11 are left for later.

### Part 2: the diagnostics of the next A/B

**Why.** The rest of the device report's ranked list: item 3 (the page's lease), the rest of item 4 (the step gate summary,
the FPS cap, the status window and cadence, wordings), items 5 to 9 and the privacy follow-ups of its section 9. Each item was
checked against the code before it was changed. No IL change; nothing new is on by default; no default changed.

**What changed.**
- *The page's watchdog lease ends when the game clearly runs again* (item 3; `hosts/embedded/Diagnostics/GameThreadWatchdog.cs`,
  `EmbeddedHost.cs`). The tester's run 2: the lease began 24 s before match 1, its 854.7 ms spawn ran 4 s into the match and
  the watchdog resumed only 31 s into it (`AdminHost.PageLeaseMs` is 45 s from the last page request): no HITCH, no dump, match
  1's frames 31 s late. New watchdog properties `PageLeaseReason` (the host: `AdminHost.PageLeaseReason`)
  and `EndPageLeaseEarly` (the host: Android only). A lease whose reason is exactly the page's ends at the first paused poll
  where a match period has begun since the pause began (its GS World was created), or where the in-game browser is closed
  (`BrowserOpen` false) and the frame clock has moved at every poll for `LeaseGraceMs` (3 s). A frozen clock (the game in the
  background) or an open browser keeps the pause; a lease with another reason (the share target's) is never ended early; the
  lease is ended only if its reason is still the page's (`EndPauseIf`, under the lease's lock). One line replaces the plain
  `resumed`: `[watchdog] resumed: the page's pause ended early, match 1 began (its GS World was created); the page's last
  request was 14.2 s ago (its lease would have run 30.8 s more)` (or `the in-game browser is closed and the game has run frames
  for 3.0 s`). The hitch probe then measures from that moment. A page that is really open renews the lease with its next
  request. The match period is now followed while paused too, and each `frames:` line (and the status window) says when the
  watchdog was paused for part of it: `; the watchdog was paused for 31.2 s of it (MCVS Encore page open: no frame samples,
  hitches or stalls then)`. The status line counts `the page's pause ended early N times`. Windows: unchanged (there the
  page is in the player's browser, the game keeps running, and every request of the page renews the lease; ending it early
  would only pause and resume the watchdog again and again).
- *The step gate's summary in Stopwatch ticks, per thread, with a histogram* (item 4; `hosts/embedded/GameHooks.cs`). Build 30's
  summary measured each wait with `Environment.TickCount`, which moved in 4 ms steps on the tester's phone (r1's last status
  line: "1314 of 4 ms or more", total 5264 ms = 1312 × 4 + 2 × 8, against 5058 + 787 = 5845 ms in the per-thread Stopwatch
  totals). Now every number of the summary is Stopwatch ticks, under the gate's lock; `TickCount` only bounds the 2000 ms
  timeout loop: `N entries, M waited (Stopwatch: max X ms, total Y ms, on the game thread G ms, on other threads O ms; A of 1
  ms or more, B of 4 ms or more, C of 16 ms or more; by length: under 0.5 ms a, 0.5-1 ms b, 1-2 ms c, 2-4 ms d, 4-8 ms e, 8-16
  ms f, 16 ms or more g), T timeouts`. The timeout WARN gives its wait from Stopwatch too. `BotClock` (the bot lines' match
  gap and 30 s timer) was checked: its timers are 30 and 60 s, the 4 ms grain does not matter there.
- *Per-frame gate-wait attribution* (item 7, no default change; `GameHooks.GameThreadLongWaits`, the watchdog's `GateWaitMark`).
  Every game-thread gate wait of 1 ms or more moves a counter; each frame sample of the watchdog is put with the 100 ms polls
  that saw it move since the previous sample or with those that did not, and the frame lines say how many of each were late
  against the cap: `; game-thread gate waits of 1 ms or more (per 100 ms poll, not per frame): 120 samples after a poll with
  one, late vs the cap 31.2%; 1900 without, late 18.4%`. It is a poll, not an exact frame (said in the line). With this and
  the histogram a stepGateMode `auto` A/B can be judged; `always` stays the default.
- *The FPS cap in words* (item 4; `hosts/embedded/Graphics/PerformancePrefs.cs`). The start line says `index 3 (fps cap 120)
  kept` (`index 2 (no fps cap) -> 4 (no fps cap)` for a migration). The watchdog reads the cap (`PerformancePrefs.CurrentFpsCap`:
  the game's `MaxFramerate` index on its FPS list; on its own thread, at each period change and at most every 5 s; Android only,
  -1 on PC) and each frame line says `fps cap 120, late vs the cap (over 1.2 times its frame time) 19.7% (410 of 2077)`.
- *The status window and cadence* (item 4; `GameThreadWatchdog`, `EmbeddedHost.StatusLoop`). The status line's frames part
  counted from the match start while its CPU part covered the time since the last status line. The periodic and pause status
  lines (`Describe(true)`) now give `frames since the last status line (now in match 1): …` and start a new window (a second
  histogram under a small lock; crash reports and the page keep the period's text). After the first 10 minutes the status line
  came every 10 minutes, so run 2's Snow match had none and run 1's DogDays lost its last minute: now every interval (60 s)
  during a match and in the diagnostics mode, every 10 minutes otherwise (`StatusDue`). Since the review fixes also at the
  first minute after a match ends, and the diagnostics mode's every minute only while the game is in the foreground.
- *Wordings* (item 4 and 5.2): `1 hitch of 700 ms or more`, `1 match drawn`; a longest frame of 100.0 ms says `(the engine caps
  a frame's time at 100 ms; see the hitch lines for longer ones)` (since the review fixes `(100.0 ms looks like a cap on the
  engine's frame time (inferred, not checked); see the hitch lines for longer frames)`: the cap is native and not checked); the persona results' mood lives say `(a life can count in 0,
  1 or several moods, so their sum is not the bot lives)`; the slow bot calls line counts moments and lists a call inside
  another under it (`1 slow moment (2 timed calls of 8 ms or more; …): +13.6 s persona row/table/respawn site 10.1 ms (of which
  persona Apply (it drew the match's personas) 9.8 ms)`); the CPU window says `the game thread's CPU known in 9 of 11 reads, on
  cluster 7 in 1 of them (11%)`. Not done: naming the masters on the start lines (5.2 item 17).
- *The match-end repeated save, shadow mode only* (item 5; `hosts/embedded/GameDataHooks.cs` `ShadowReuse`). For every new
  gameProfile text of the GS World that follows an earlier one of the same section, the log says whether a reuse guard keyed on
  STATE would have reused the earlier text instead of a new FromObject, and whether that would have been right. The guard: the
  earlier text was a change that is not the saved text yet (its POST not answered: `SavedProfileString` is still the object
  it was compared with) and this save's FromObject began less than 1000 ms after it. Right means the two whole texts are the
  same characters (ordinal). Not keyed on the caller: the tester's log had CloseConnection first in 4 of 6 match ends. One line
  per candidate, at most 40: `profile: match-end reuse (shadow mode: nothing is skipped): the guard would reuse the previous
  text, and that would have been right: the texts are the same (161.0 ms of FromObject and ToString saved); guard: GS World, the
  same section; the previous text was a change not saved yet (its POST not answered); this FromObject began 251 ms after the
  previous text, under 1000 ms; compared: the whole new text with the previous save's, ordinally (N chars and N chars)` (or `… would have been WRONG: the new text differs at char N (a change would have been lost)`, or `the guard would not
  reuse (…)`); the status's repeated-saves part adds `match-end reuse (shadow mode, nothing skipped): N GS World candidates, the
  guard would reuse R (r right, … saved; w wrong), would not K (k of them the same text)`. Nothing is skipped and no answer
  changes. Not built: the report's fingerprint of the player's state before FromObject (XP, currencies, play time), which a real
  reuse would need; the text compare after the fact is what this shadow mode can measure without IL.
- *A leftover physics A/B, obvious and undoable* (item 6; `EmbeddedHost.ConfigurePhysics`, `GameHooks.DescribePhysics`,
  `server/Services/Admin/SettingsSchema.cs`, `SettingsApi.cs`, `index.html`). The WARN names only the keys that differ, in
  lowercase, with their defaults and the way back: `settings embedded.physics are not the defaults: serverMultithreaded true
  (default false). This is left from a physics test (an A/B run); it changes how the game runs (…) and makes bug reports hard
  to compare. Reset: the MCVS Encore page, Settings › Advanced › Reset physics to defaults, Save, restart (or remove the keys
  from settings.json). The step gate in effect: always`, once per start. Every status line's physics part starts with `(not the
  defaults: serverMultithreaded true (default false); reset them on the page: Settings › Advanced)` (the diagnostics mode's
  first status line included). The page: GET settings has `physicsReset` (the keys that differ with their values and defaults,
  and the five defaults; null when none differs); Home gets a "Physics settings left from a test" item; Advanced › Physics gets
  a note and **Reset physics to defaults** (`#physics-reset`), which stages the defaults of the differing keys as ordinary
  edits (the read-only rows show `Off (unsaved)` since the review fixes, `false (unsaved)` before); the normal Save writes them. The server accepts each physics key only with
  its default value (`SettingsSchema.FindResetOnly`, in `POST settings` and `settings/reset`; any other value stays
  `not_editable`); they are restart keys and count in `restartPending`. The page is 250,312 bytes (limit 262,144).
- *The mirror and the page report in bootstrap.log* (item 8; `EmbeddedHost.MirrorLine`, `DescribeState`, `AdminHost.HostLine`,
  new optional `IAdminHostLog` in `AdminContracts.cs`, `PageReportApi.cs`, `SettingsApi.cs`). Testers post bootstrap.log; the
  mirror wrote no line and the page's lines were in server.log only. Before each copy on demand: `[mirror] mirror: copying the
  logs to Download/MCVS-Offline now (the exit; copy request 1 of this start; active, 4 files, last copy 12 s ago, …)` (at most
  40 per start, then one line), so the copy holds it; the status line has `mirror: active, …` (Android; Windows has no mirror).
  The page report line and each settings save line also go to the host's log with `(also in server.log)` (it said `(a copy of
  server.log's line)` before the review fixes, which print a free-text setting value there as its length only), at most 100
  per start.
- *At most one diagnostics dump per start for a hitch inside a bot spawn room* (item 9; `GameThreadWatchdog.HitchInSpawnRoom`,
  `GameDataHooks.SpawnRoomActive`). Run 1 spent two of its three dumps on the same spawn stall, and a managed dump suspends every
  managed thread, which lengthens the hitch it records. A later hitch inside a room gets `not dumped (at most 1 dump per start for
  a hitch inside a bot spawn room, and this start has had it)` and takes no dump slot, so the budget stays for other hitches.
- *Privacy* (section 9). The boot line of the notification permission no longer has the date of the ask (`not allowed (asked
  once); …`; the page's Advanced still shows `notifications.requestedAt`). The boot trace prints a request path segment with a
  run of 6 or more digits or the word "division" as its length only (`BootTrace.SafePath`: `/leaderboards/desc/(a name, N
  chars)/me`), in the status, quiet, failure and CRM-config lines. A test checks that every value of a request summary prints
  only as a length (`RequestLogParameters`: names and lengths, never a value). Not complete (found by the review): the boot
  block's `[exit] how the last 5 game processes ended (… times in UTC)` still gives the date and time of earlier sessions'
  ends, the reinstall and force-stop times and their pids; kept by the owner's decision (see "Decided by the owner" under the
  review fixes). Since the review fixes a free-text setting value in bootstrap.log's copy of a save line prints as its length.

**Evidence.** The device report's sections 3.5 (items 1-5), 4, 5.2 (items 1, 2, 6-11, 13-16), 6.3, 7 and 8 (items 3-9) and 9;
the tester's two bootstrap logs (the lease and resume times of run 2, the 4 ms totals of the gate summary against the
per-thread totals, the missing status windows after 10 minutes, the two dumps of run 1 inside CloseRoom, the order of the
match-end saves, the leftover physics WARN, the notification and leaderboard lines); the code read at each site.

**Defaults.** None changed; no new setting. The physics keys stay read-only on the page except for their reset.

**Log lines (new or changed):** `[watchdog] resumed: the page's pause ended early, …`; `frames:` lines and the status window
with `; the watchdog was paused for N s of it (…)`, `fps cap N, late vs the cap …`, `game-thread gate waits of 1 ms or more (per
100 ms poll, not per frame): …` and `(100.0 ms looks like a cap on the engine's frame time (inferred, not checked); …)`; the status's `frames since the last status
line (…)`, `the page's pause ended early N times`, `mirror: …` and the physics part's `(not the defaults: …)`; the gate summary
`(Stopwatch: …; by length: …)`; `frame rate limits … index N (fps cap N) kept`; `profile: match-end reuse (shadow mode: nothing
is skipped): …` and its status part; `settings embedded.physics are not the defaults: …`; `[mirror] mirror: copying the logs to
Download/MCVS-Offline now (…)`; `admin: page report …` and `admin: settings …` in bootstrap.log with `(also in
server.log)`; `not dumped (at most 1 dump per start for a hitch inside a bot spawn room, …)`; `bots: slow hook calls match N: K slow
moments (…)`; the wordings above; the notification line without its date; request paths with `(a name, N chars)`.

**Tests:** `WatchdogLeaseEndTests` (new: a match that begins ends the page lease, one `resumed` line, a later 1 s block is a
HITCH and no STALL; a share lease survives a match start and the PC keeps the page lease; a closed browser ends it only once the
frame clock runs for the grace, an open browser or a frozen clock keep it; a frames line says how long the pause covered its
period; the status window with the cap, the gate split and the 100 ms note, and a new window after it; only the first hitch
inside a spawn room gets a dump and a later hitch outside one still gets its slot), `PhysicsHooksTests` (the summary's new
format; a 1.2 ms wait counts as 1 ms or more and not 4 ms or more, the summary's total equals the per-thread totals, only the
game thread's wait moves the mark), `RepeatedSaveHookTests.TheShadowReuseGuardIsKeyedOnStateAndSaysRightOrWrong` (both orders
give the same verdict, a change in between is "WRONG", an answered first save and a gap over 1 s are "would not", the TS World
is no candidate, the status counts; every answer the game's), `SettingsApiTests.LeftoverPhysicsKeysCanOnlyBeResetToTheirDefaults`,
`PageReportApiTests` (the line also reaches the host's log), `MirrorOnDemandTests` (the copy holds the mirror line of the exit
and of a settings save, the page's line in bootstrap.log, the status's `mirror:`), `EmbeddedHostTests` (`StatusDue`, the
physics differences and the status part), `PerformancePrefsTests` (the cap in words), `FastSaveHookTests.
EveryRequestSummaryValuePrintsOnlyAsALength`, `SafeLogFileTests.APathSegmentWithADateOrADivisionPrintsOnlyItsLength`,
`NotificationPermissionTests` (no date), `SlowHookCallsTests` and `BotPersonaHookTests` (moments), `DeviceStateTests` and
`WatchdogHitchTests` (the wordings), `page-smoke.js` (run 4e, fixtures: the Home item and the Advanced note, one tap stages one
restart change and shows `Off (unsaved)`, nothing written before Save, Save writes the default and the reset is gone).

**Device checklist (part 2):** see "Build 39 as a whole".

**Open (part 2).** Nothing of it is tried on a phone or on Windows. Whether the in-game browser closing through the game's own
UI really leaves `BrowserOpen` false at once (the lease's browser rule relies on it; since the review fixes the match rule
needs it false or frames running). The per-frame
split is per 100 ms poll, not per frame. The shadow reuse has no state fingerprint. Not done from the report's list: the
start lines naming the masters (5.2 item 17), the dump bodies' share of the log (item 18), items 10 and 11 (later).

### Review fixes (after part 2)

Two reviews of build 39 (`c977eb3` part 1 and `25cb6a4` part 2 against `c78cadb`): one of the CRM changes' correctness, one of
part 2's diagnostics and logging. Neither found a bug; every finding was checked against the code first. No IL change (the
patched assemblies and the Android pins are as in part 1), no new setting, no default changed.

**The CRM review.**
1. *Another thread setting a new database's Changer during a batch* (risk, low). Correct as stated: the new database is in
   `databases[key]` before `DatabaseLoaded` is raised and the batch's fields have no lock, so a set from another thread after
   the flush read `mcvsBatchReload` would be stored and never applied. No code of either build does that (the CRM components
   set only their own FedId's databases; the bots' databases are set on the spawning thread; the game's setter is not
   thread-safe either). Fixed in the docs: part 1's "why the result is the game's" no longer says nobody else holds the
   database; it names the assumption. The optional thread check would add a hook call to the setter's batch branch (IL) for a
   case no code has; not done.
2. *A failing final apply differs in more ways* (docs). Correct: the game would throw inside the handler whose set reloaded
   last; the batch runs every handler, holds the last handler's object and throws from its finally, replacing a handler's
   exception. Part 1's "One difference stays" now lists these too (only when the game's own apply fails, never seen). The
   batch's line is written before that apply, so it now says `the last changer is applied once now` (it said `applied once`).
   `BatchEnd` stays before the flush: after it, a throwing apply would lose the line and the counters.
3. *Counting a scan's rows costs inside the timed apply* (nit). Correct: `CrmRowScanned` walked the rows again with
   `Array.IndexOf` (an `Equals` call per row). It now uses a reference loop; measured on the development machine (.NET 8, a
   300-row table, 200,000 lookups, game-style scan with `FirstOrDefault` and `Convert.ChangeType`): about 5 % on top of the
   scan with `Array.IndexOf`, about 2-3 % with the loop (not Mono, not a phone). It is on the scan side only, so it favours
   the index a little; part 1's "Per call" note says so. The count stays exact on both sides (the A/B compares `rows walked`).
4. *The index keeps the last table alive* (nit). Correct: `ixRows` and `ixFields` kept the last applied table's arrays.
   `CrmApplyEnd` now drops them after each full apply, and a column's map that held more than 1024 rows and over 4 times the
   current table's is made anew instead of cleared (Clear costs the whole capacity). The maps keep only their keys between
   applies.
5. *`AssertSame` did not compare the `TablesLoaded` count* (test gap). Correct: it now compares the count for every run that
   takes the game's sequence (the switch off, no server); 3 per database in both, as the reviewer traced.

**The diagnostics review.**
1. *The `[exit]` history still prints absolute times* (privacy). Correct: the boot block gives the UTC time of earlier
   sessions' ends, the reinstall and force-stop times and the pids. The proposed fix, times relative to this start, would not
   hide them: every bootstrap.log line carries its absolute UTC time stamp, so a relative time gives the absolute one back.
   Hiding them means dropping or coarsening the history, which is what the times are for (matching a crash to its process).
   Not changed: left for the owner below; part 2's privacy part now says it is not complete.
2. *A free-text setting value in bootstrap.log* (nit). Correct: `admin: settings geo.country "US" -> "DE"` and a redeem code
   reached the posted log. The host's copy now prints a bool, a number, null or one of the key's fixed choices as before, any
   other text as `(text, N chars)` and a list or an object as its size (`SettingsApi.ShowForHost`); server.log keeps the value.
   The copy's suffix is now `(also in server.log)` (it said `(a copy of server.log's line)`, no longer exact).
3. *The match rule ends the lease with the browser open* (nit/risk). Correct: a GS World created behind the open in-game
   browser ended the lease, and 3 s later a false "still in the background … after the page's pause ended" followed. The
   proposed `&& !IsBrowserOpen()` alone would make the match rule depend on the browser flag too (the open item of part 2: not
   seen on a device yet), so the match rule now needs the browser closed **or** the frame clock moving: behind the open
   browser the game's activity is paused (no frames) and the pause stays; once frames run, a browser flag left set does not
   stop it. The tester's case (the browser closed through the game) still ends early.
4. *The last part of a match can land in a 10-minute window* (nit). Correct for the CPU and frames window after the first 10
   minutes. The status loop now also writes a line at its first tick after a match ended (`StatusDue`'s `matchEnded`), so the
   match's last minute is in a window that closes within a minute of its end.
5. *"The engine caps a frame's time at 100 ms" is stated as fact* (docs). Correct: the cap is inferred (native, not checked).
   The line now says `(100.0 ms looks like a cap on the engine's frame time (inferred, not checked); see the hitch lines for
   longer frames)`; PLAYER-SETUP says it is inferred.
6. *The staged physics value and quoted strings* (nit). Correct: the staged row read `false (unsaved)` next to rows that read
   `On`/`Off`, and a text physics key came quoted (`stepGateMode "auto"`). The staged row now uses the row's own format (`Off
   (unsaved)`), and `physicsReset` sends text values without JSON quotes, as the WARN writes them.
7. *The diagnostics mode's status line every minute in the background* (nit). Correct (about 6-7 KB a line, bounded by the
   5 MB rotation). The diagnostics mode now writes it every minute only while the game is in the foreground (the watchdog's
   last poll, `InBackgroundOrPaused`); in the background or paused it falls back to every 10 minutes. During a match it is still
   every minute, and the pause lines are unchanged.

**Tests.** `GameDataHooksTests.TheIndexKeepsNoTableAfterTheApplyAndDropsAnOversizeMap` (new: no table held after the apply, an
oversize map made anew, a near-size map reused, the rows a scan walked), `RealCrmSpeedupTests` (`AssertSame` compares the
`TablesLoaded` count for the game's sequence; the batch line's new wording), `WatchdogLeaseEndTests.
AMatchThatBeginsBehindTheOpenBrowserKeepsThePauseUntilFramesRun` (new: a match behind the open browser with no frames keeps the
pause and no background line; frames with the flag still set end it), `EmbeddedHostTests.TheStatusLineComesEveryIntervalDuringAMatch`
(a match just ended; the diagnostics mode in the background), `SettingsApiTests.TheHostCopyOfASaveLinePrintsFreeTextAsItsLength`
(new) and `LeftoverPhysicsKeysCanOnlyBeResetToTheirDefaults` (unquoted text), `AdminHostTests` (the suffix), `page-smoke.js` run
4e (`Off (unsaved)`), the frame-line wording in `WatchdogLeaseEndTests`. The page is 250,317 bytes (limit 262,144) and parses as
ES5; Playwright on the smoke fixtures with a leftover physics key at 800x330 and 390x844, light and dark: the Home item, the
Advanced note and its reset, the staged row `Off (unsaved)`, "1 unsaved change, It applies after a restart", no horizontal
overflow, no page error (one 401 console line from the fixture server, as before).

**Decided by the owner.**
- *The `[exit]` history's times* (diagnostics review, finding 1): the owner answered "Keep exit times" (December 2026). The
  boot block keeps the last 5 processes' end times in UTC with their reasons and pids: they match a crash file and a
  tombstone to their process. The cost, accepted: testers' posted logs show when earlier sessions ended, reinstalls and
  force-stops. No code change.

### Build 39 as a whole

**What it is.** Part 1: the bot spawn's CRM work timed and counted on the `bots: CloseRoom` line, and the owner's decision
on the CRM chain: two experimental settings, off by default, not turned on by the diagnostics mode and not members of Faster
match start, for an A/B (`crmtables` IL). Part 2: the diagnostics of that A/B and of the next ones: the page's lease, the
gate summary, the frame lines (cap, gate split, window), the status cadence, the match-end save's shadow mode, the leftover
physics A/B, the log copies and page lines in bootstrap.log, the dump budget, two privacy fixes. The review fixes (two
reviews, no bug found): docs of the batch's assumptions and of a failing final apply, a cheaper scan count, no table kept by
the index, the match rule of the page's lease waits behind an open browser with no frames, a status line just after a match,
the diagnostics mode's minute only in the foreground, free-text setting values as lengths in bootstrap.log, wordings. Nothing
posted on GitHub.

**Defaults.** Nothing new is on by default. New keys: `embedded.crm.batchNewDatabase` false and `embedded.crm.indexedApply`
false (part 1, experimental). Every other key keeps its default; Faster match start is on, Dynamic bots on, stepGateMode
`always`, serverMultithreaded false.

**IL.** Part 1 only (`crmtables`, Gameloft.Engine.dll, both builds): `Database.OnTableLoaded` (`454553878dc2…`),
`Database.Table.ApplyCRMTableChanges` (`d7c03ced4672…`), `PerUserDatabase.GetDatabase(string, Credential, bool)`
(`894b8b3dcdcd…`), the Changer setter's batch branch (fingerprint unchanged), Database's batch fields and `McvsFlushBatch`;
every hook through the `hooksMissing` latch; ILVerify the same findings before and after; the Android Engine pin moved. Part 2
has no IL change.

**Checks.** The three builds (the solution, the embedded DLL against `MCVS_REFS`, the PC server DLL against `MCVS_PC_REFS`)
pass with no error. The four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1
MCVS_REQUIRE_NODE=1`, `/tmp/mcvs-embed-tests` removed between runs (after the review fixes):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1720 | 1704 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1733 (201 / 372 / 1160) | 1730 (199 / 372 / 1159) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `c78cadb`): 13 need the Android data pack, 2 real-client end-to-end
tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`; the
PC install's data view.

**Checks (APK, PC kit, PC end to end):** after a `--no-incremental` rebuild of the solution, the embedded and PC server DLLs,
the patcher and the PC kit (0 errors):
- APK: `mcvs-offline-build39.apk`, sha256 `30bc8ca5f07a7d99087d6ff643d7c5983a46b5248c0ccc22d0346cbe1ad0fedc`, from the
  original 1.17.32 APK with the default patches (part 1's `crmtables` hooks are the only IL change; inactive with both
  settings off). Same key as builds 22-38 (certificate SHA-256 `fc0db84e…7357d16`), so it installs over build 38 and keeps the
  saves; apksigner verify OK. A second build gives the same bytes.
- PC kit: `McvsOffline.PcKit-build39.zip` (sha256 `8496fd8596f2ccc7ea7417bedcd8d307bede911ce92d380e5a484bab55e1471c`), the
  exe inside `f48b207aa59c62edf69fedf18a5b761ec514f559b4c9b576f30ed5b98006692d`, the PC server DLL
  `abf7b93621d036cd1208cd37f343cbdd80bbbc106d4ddca1cd6bbd07e1bbfa10`. Two publishes give the same bytes.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` ("MCVS Encore build 39 - PC kit", `installed, current`, "installed by: McvsOffline.PcKit build 39 (server
  build 39)", the same 28 patches as build 38). ILVerify of the six patched DLLs against their originals: the same findings
  before and after on all six (0, 1, 290, 3, 0, 0 errors; an empty diff with the paths normalized). `install --force` writes
  the same bytes (only `install.json` and the kit log change); `uninstall` leaves the folder identical to the original. Not
  run on Windows.

**Device checklist (build 39 as a whole), in this order:**
1. *Before anything else, reset a leftover physics setting.* If the start's first lines have `settings embedded.physics are not
   the defaults: …`, or the MCVS Encore page's Home shows "Physics settings left from a test": Settings › Advanced › Physics ›
   **Reset physics to defaults**, Save, restart. The status lines' `physics:` part should then have no `(not the defaults: …)`.
2. *The start's first lines:* `settings embedded.crm.batchNewDatabase false, embedded.crm.indexedApply false (…)` and the
   frame rate line with `(fps cap N)`. Settings › Bot behaviour › Match loading shows the two rows marked **Experimental**, off.
3. *The page lease:* open the MCVS Encore page from the game, look at a tab, close it with the game's own Close, and start a bot
   match within 30 s. Expect `[watchdog] resumed: the page's pause ended early, …` within a few seconds of the close (the
   browser closed and frames running) or at the latest when the match begins (`match N began`), not 45 s after the last page
   request; then the match's `bots: CloseRoom` gets its HITCH line and `frames:` line as any other. If the browser closed long
   before, no such line is needed (the lease ran out). Also: bootstrap.log now has the page's `admin: page report …` line and
   any settings save lines with `(also in server.log)`, and a `[mirror] mirror: copying …` line before each copy.
4. *The spawn A/B of part 1* (same map if automatch lets you choose it; tell us; Bot emote test off): 2-3 bot matches with both
   experimental settings off, then both on (Save and restart, a few minutes of cool-down: the status lines' thermal headroom
   and CPU caps about where they were), then 2-3 bot matches on the same map. Compare the `bots: CloseRoom` lines: the room's
   total, the three `GetSignature*List` calls, `CRM applies` (about 1 per bot for MCVS_Meta instead of 3 expected with the
   batch), `CRM table restores` (about 21 per room instead of 42 expected), `changer sets … other cells` (14 per room before, 0
   expected), `cells by index` (above 0 with the index on), `rows walked`, the GC counts. Send any `crm tables: … run one by
   one (not batched: …)` line. Same FPS cap in both halves.
5. *In each match:* a `[status]` line every minute (with `frames since the last status line …` and `fps cap N`), the
   `physics:` part's gate summary `(Stopwatch: …; by length: …)`, and at each match end the `profile: match-end reuse (shadow
   mode: nothing is skipped): …` line (tell us any `WRONG`; one match with a level-up and one quit from the pause menu help most).
6. *In the diagnostics mode* (if used): at most one `dumped` hitch inside a bot spawn per start; later spawn hitches say
   `not dumped (at most 1 dump per start for a hitch inside a bot spawn room, …)`.

**Open.** Nothing of build 39 is tried on a phone or on Windows; no device effect is claimed. The two experimental settings'
effect on the spawn pause is unmeasured (part 1's open items). Part 2's open items above. Still open from earlier builds: the
cause of build 36's slow DogDays minutes, a stepGateMode `auto` A/B (now measurable with the gate histogram and the per-frame
split; no default change before a device log), Glass against Frosted. The `[exit]` history keeps its times (the owner's decision, see
"Decided by the owner" under the review fixes).

## Build 38 (1.8.0, December 2026): Faster match start, a switch of its own, and the bot log fixes of the owner's build-37 log (part 1); the diagnostics of the next A/B, the Downloads copies at the exit, a save and a pause, and a page session report (part 2)

On `wip/b38` (`McvsVersion.Build` is `38`; it starts from `wip/b37` = build 37 at `eac6a43`, open as PR #27, stacked on #26,
#25, #24 and #23). Part 1 covers the bots, the switches and their log lines; part 2 the diagnostics, the Downloads copies and
the page session report. Nothing here is tried on a phone or on Windows yet.

**The owner's report on build 37's page.** The owner says the new settings page "looks fine and performs well" in the game.
This closes build 37's open "the blur's cost in the game's WebView" as far as the owner can feel it. No frame numbers of the
page were measured (the device log has WebView draw requests only, not presented frames).

### Part 1: the bots, the switches and their log lines

**Why.** The owner's build-37 log on the Galaxy S22 (two bot matches: one with Dynamic bots on, one with it off; the report
is kept outside the repository) and two owner decisions: "Keep spawn speedups on" (Dynamic bots must only control how bots
play), and Dynamic bots off should be a clean baseline. Each item below was checked against the code before it was changed.

**What changed.**
- *Faster match start, a master of its own* (owner decision; `server/Services/Admin/SettingsLayout.cs`). With Dynamic bots
  off, the build-37 log's second match spawned its 7 bots in 7007 ms with a 5080 ms STALL (3512 ms with it on). Most of the
  difference was the full copied profile (`generatedProfile` off: AddGameObject 1987 ms, the game's 7 reads 1969 ms,
  AllSignatures 1653 ms), not `fastSpawn` off. `embedded.bots.fastSpawn`, `generatedProfile` and `cheapUnlock` left
  Dynamic bots and form a new master, **Faster match start** (on by default; Gameplay's new **Matches** section with Instant
  bot matches; Dynamic bots, bot names and leaderboard opponents are in **Bots and rivals**). Its rows are in Bot behaviour's
  **Match loading** section; Loadouts keeps the two skin and weapon switches. `loadoutVariety` (the visible skins) stays in
  Dynamic bots. Faster match start off shows "Bots then wear what you equipped: their skins need the lighter bot profiles."
  No migration: a `settings.json` saved with Dynamic bots off in build 37 keeps its eight `false` values, and the page shows
  both masters off (the state is computed from the keys as always); one tap turns Faster match start on again.
- *Dynamic bots off is a clean baseline.* Its off side also stages `embedded.bots.emoteProbe` false, as an **off-only
  member**: `on` is null (turning Dynamic bots on leaves the test as it is), `counts` false (the test never decides the
  state). Chosen over a note on the row because the layout already had members that do not count (the diagnostics mode's
  detectors) and the page needed only one change (`setMaster` skips a member without an `on` value when turning on). The
  build-37 A/B ran with the test on, so its "off" match still ran the tick and the pump.
- *`bot lives` counts lives* (`hosts/embedded/BotPersonaHooks.cs`). The build-37 log read `OnRespawn hook calls 81; bot lives
  81` for 7 bots and 31 deaths (38 lives at most); the series of status lines showed the two counts were not the same. A life
  was keyed on the character and its `RespawnCount`, but the game raises `Respawned` before `RespawnCount++`
  (CharacterComponent.Respawn), so one respawn was seen under two keys. A life is now counted where the mood is decided, on a
  change of the game's death count: the first life of the match, then one per death (a jump of several deaths between two
  looks counts each).
- *The per-death key of `botmercs` was checked and kept* (`BotMercHooks.cs`, M2). M2 runs only while the bot is dead, when
  neither the character nor its `RespawnCount` changes (the game makes a new character only at a spawn:
  PlayerComponent.SpawnCharacter), so each death is one key. A test with double respawns and new characters confirms it.
- *The tick's cost with personalities off* (`BotPersonaHooks.cs`). With personalities off the tick still runs on every GS
  World BT_Root update to carry the emote pump (on when emotes or the emote test are), and its cost was printed only on the
  persona results line, which such a match never writes. A match that drew no personas now gets `bots: tick cost match N:
  tick … calls … ms (max …, … ms per second of the match) on the GS World (includes the emote pump), client World calls N,
  not timed; no persona results line this match (embedded.bots.personalities false) (patch 'botpersona')`.
- *The emote pump's lock wait is apart* (`BotEmoteHooks.cs`). The pump's timer started before `lock (gate)`, which the
  status thread's Describe also takes, so the build-37 log's 35 ms pump max could be a wait. The time now starts once the lock
  is held; the wait is on the line: `cost: pump … , lock wait X ms (max Y ms), handlers …`.
- *The operators line is one look at the match end* (`BotMercHooks.cs`). The list was the last look a hook took: with
  `distinctOperators` off the re-pick and swap hooks return before they look (so the PreBattle order's), with it on a dead
  bot's re-pick look, so the A/B's "distinct" counts were not comparable. At the match clock's period change the hook now
  reads every player of the match's GS World once (ConfirmedMercId, else the merc it is about to play), whatever the switch,
  and the line says when: `distinct 7/7 bots (an operator no other player plays; snapshot at +293.4 s, at the match end)`
  (or `the last look a hook took` for a match closed by a new World).
- *The probe names the bot's operator at the send* (`BotEmoteHooks.cs`). The merc was read at the match's first look, before
  the bots' first PreBattle choice (both build-37 probe lines named a merc the bot never played).
- *`embedded.bots.dataDiagnostics` is off by default* (`EmbeddedHost.cs`, `SettingsSchema.cs`, `BotMercHooks.cs`). The
  build-37 log showed the corrected component check (`profile yes, League yes, Divisions yes, Gears yes`), build 37's
  condition for turning it off. The line cost about 30 ms inside the hitch after every start's first bot spawn. Builds 36
  and 37 wrote `true` into every `settings.json` with this default, so a stored `true` without the new marker
  `embedded.bots.dataDiagnosticsVersion` is turned off once, with one line (the precedent: build 30's `crm.botNames`, build
  33's `logging.fileLevel`); turned on again in Developer it stays on. This is the one value build 38 changes in an existing
  file: the owner's "no migration" decision is about the Faster match start keys, which are not touched.
- *Two more marks in the bot spawn* (`patcher/Patches/BotSpawnPatch.cs`, IL; `GameDataHooks.cs`). "The rest of
  CreateBotWithProfile" was 1424 ms with generated profiles and 75 ms without; the likely cause is the bot's first
  `GetDatabase()` (the per-FedId Meta database and signature tables), which with generated profiles happens in the game's
  three `GetSignature*List()` calls after AllSignatures instead of inside AllSignatures. `botspawn` now marks the FedId set
  (`MarkFedId` 22, before `ldtoken PlayerProfileComponent` of `GetFieldOrProperty("FedId")`, the rest again after its
  `SetValue`) and the three lists with their picks (`MarkSignatureLists` 23 right after AllSignatures, in place of build 35's
  rest mark there; the rest again after `set_KillSignatureSoundId`). New phases on the `bots: CloseRoom` line: `the profile's
  FedId (set by reflection)` and `the three GetSignature*List calls and their picks`. CreateBotWithProfile is still checked
  as shipped (`CreateBotFingerprint` unchanged); the sites are found by operand and their order checked;
  `botloadout`'s `PatchedCreateBotFingerprint` (the method as 'botspawn' leaves it) is now
  `635d291341d5f45db281d61629961e263fa29a58cd3707603bc98c00966ae63b` on both builds. The marks go through the existing
  `McvsBotSpawn.Mark` and its `hooksMissing` latch.
- *A STALL or HITCH inside a bot spawn says so* (`GameThreadWatchdog.Context`, `GameDataHooks.SpawnContext`). Optional item
  of the report: the build-37 STALL inside CloseRoom read like a regression. Under the `server:` line: `context: inside
  CloseRoom 1's bot spawn (bot 5 so far, now in: AllSignatures; embedded.bots.fastSpawn false; no generated bot profile in
  this room so far (the player's full profile per bot)): the bots' spawn, timed on the room's 'bots: CloseRoom' line`.
- *Wordings* (report item 11, the bot lines): `per bot max N (probes not counted)`; `deaths without a killer K (bots and the
  player)`; the status part's `sent N (this match included)` (the other totals are the ended matches'); the status's `bot
  spawns: … (CloseRoom N in progress: its bots so far are counted, its time is not)`; one meaning for "copies": `copies of
  the shared read` (botspawn's TNode copies, CloseRoom line and status) and `the full profile` for botloadout's fallback
  (was "copied"; `profile: the full profile (reason)`, status `the full profile N`); `row/table/respawn sites (both entry
  points, every World)`.
- *Version:* `McvsVersion.Build` = "38", `<McvsBuild>38</McvsBuild>`: everything shows "build 38".
- *Page:* only what the layout needs: the off-only member (above) and the new master's icon. Smoke harness: the fixture has
  Faster match start, the Matches section and the emote test as an off-only member.

**Evidence.** The build-37 device report's section 6 items 1, 3, 4, 5, 6 and 7 and its sections 2.4, 4.1-4.4; the code paths
read again on `wip/b38` (BotPersonaHooks.ApplyCore's life key, CharacterComponent.Respawn's order in the b33 decompile,
PlayerComponent.SpawnCharacter's new character at a spawn, BotEmoteHooks.Pump's timer, BotMercHooks.Gather's callers,
BotEmoteHooks.BotFor's merc read, CreateBotWithProfile's IL on Android 1.17.32).

**Defaults:** `embedded.bots.dataDiagnostics` false (was true; a stored true of builds 36-37 turned off once). Every other
key keeps its default; Faster match start is on (its three keys default true).

**Log lines (new or changed):** `bots: tick cost match N: …`; the emotes line's `per bot max N (probes not counted)`,
`deaths without a killer K (bots and the player)`, `lock wait X ms (max Y ms)`; the status's `sent N (this match included)`;
the probe line's merc at the send; the operators line's `snapshot at +N s, at the match end`; the persona results line's
`bot lives` (first lives plus deaths) and `row/table/respawn sites (both entry points, every World)`; the CloseRoom line's
new phases and `copies of the shared read`; `profile: the full profile (…)`; the status's `CloseRoom N in progress` and
`copies of the shared read`; `bot loadouts: … the full profile N`; the watchdog's `context: inside CloseRoom …`; `settings:
embedded.bots.dataDiagnostics turned off once (build 38 …)`; the start line `embedded.bots.dataDiagnostics false`.

**Tests:** `BotPersonaHookTests` (7 bots and 31 deaths with Respawned before the increment, double OnRespawn and new
characters at merc changes give 38 lives; the tick cost line with personalities off, none with a draw or without ticks;
`bot lives 9` for 8 bots and one death), `BotMercHookTests` (31 deaths with double respawns and new characters: 31 re-picks;
the operators line is the end's look with the switch on and off; "snapshot at", "the last look a hook took"),
`BotEmoteHookTests` (the probe names the merc at the send; the new wordings and `lock wait` in the line's pattern),
`BotSpawnHookTests` (24 marks; the two new phases on the line; a mid-room status says "in progress"; `SpawnContext`),
`WatchdogHitchTests` (the context line), `EmbeddedHostTests` (dataDiagnostics: a stored true turned off once with one line,
kept with the marker, false kept, a new file false with the marker), `PcHostWiringTests`, `SettingsLayoutTests` (Faster
match start: members, state, sections; Dynamic bots' members; the off-only member; 10 masters; a build-37 "all off" file
shows both masters off), `SettingsApiTests`, `SettingsSchemaPlatformTests`, `RealBotSpawnPatchTests` (the marks in order on
both builds), `RealBotLoadoutPatchTests` (the new patched fingerprint), `AndroidOutputUnchangedTests` (Game.dll pins of
builds 35-36 moved: file and method fingerprints, the reference tables did not), `PageSmokeTests`/`page-smoke.js` (Dynamic
bots off leaves Faster match start on, off then on leaves the emote test off, Faster match start off with its note and the
Bot behaviour status rows; the live run checks settings.json keeps the three speedups and the test off). ILVerify: the same
findings before and after (the botspawn and botloadout IlVerify tests on both builds). All four suites in the foreground
with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`, `/tmp/mcvs-embed-tests` removed between runs:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1712 | 1696 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1694 (201 / 362 / 1131) | 1691 (199 / 362 / 1130) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `eac6a43`: 13 need the Android data pack, 2 real-client end-to-end
tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`;
the PC install's data view). The three builds pass with no error.

**Device checklist (part 1), in this order** (superseded by the list under "Build 38 as a whole", which adds part 2's):
1. *The start's first lines:* `embedded.bots.dataDiagnostics false` and, once, `settings: embedded.bots.dataDiagnostics
   turned off once (build 38 …)`; no `bots: data` line in the match.
2. *The page:* Settings › Gameplay shows **Matches** (Instant bot matches, Faster match start) and **Bots and rivals**
   (Dynamic bots, …). If build 37's last save left Dynamic bots off, both switches read off: turn Faster match start on.
3. *Turn Dynamic bots off and save* (Developer › Bot emote test on before it, if you like: it turns off with it), restart,
   one bot match: the `bots: CloseRoom` line should say `profile: generated` (Faster match start is still on); send it and
   any STALL line (a STALL inside the spawn now has a `context:` line). No `bots: tick cost match N` line is expected: with
   Dynamic bots off emotes and the test are off, so the tick does not run.
4. *2-3 bot matches in one start on the same map, Bot emote test off* (build 37's checklist item 2, still open): the
   `cost:` parts, `lock wait`, the operators line's `snapshot at`, `bot lives` against the deaths of the results line.
5. *The A/B for the frame times on the same map, Bot emote test off* (build 37's item 3, reworded): one match with Dynamic
   bots off, one with it on, close in time; note the CPU caps from the status lines. First tell us whether automatch lets you
   choose the map.
6. *The CloseRoom line's new phases:* `the three GetSignature*List calls and their picks` and `the profile's FedId` with
   generated profiles: is the 1.4 s of "the rest" now in the lists?

**Open (part 1):** nothing of it is tried on a device or on Windows. The APK and the PC kit are not built for part 1. Not
done from the report's list (later parts): the Downloads mirror's missing tail (item 2), frame-attribution logging (8), the
watchdog's background blind spot (9), a page session report (10), the status hitch count's `(1 in progress)` wording (11,
not a bot line), the cleanups (12). The page's look is the owner's report only; no page frame numbers were measured.


### Part 2: the diagnostics and the page report

**Why.** The rest of the build-37 device report's section 6 (items 2, 8, 9, 10, the last wording of 11, and 12). Each item
was checked against the code before it was changed. No IL change, no new setting, no changed default.

**What changed.**
- *The Downloads copies at the moments that matter* (item 2; `hosts/embedded/Android/PublicMirror.cs`, `EmbeddedHost.cs`,
  `Admin/AdminHost.cs`, `server/Services/Admin/SettingsApi.cs`). The copies in Download/MCVS-Offline ran on a 30 s timer only
  (`IntervalMs`), and the exit's "flush the logs" step only flushed the files, so every start's last seconds were missing
  there: in the build-37 log, start A's page save, restart and exit survived only in B's `.1` copies, and B's last save
  ("Dynamic bots on") was in the logcat only. New `PublicMirror.CopyNow(budgetMs)`: one copy cycle now, from any thread; it
  waits at most the budget for the periodic cycle's lock (the game's trimmed mscorlib has only `Monitor.TryEnter(object, ref
  bool)`, so it polls every 10 ms), never throws, and leaves a failure to the next periodic cycle (which recreates a folder
  that is gone or turns the mirror off). It is called:
  - at the exit, by `AdminHost.Exit`'s flush after its `admin: exit` line (`AdminHost.FlushLogs` = flush the three loggers,
    up to 2000 ms, then copy; ExitSequence's own "flush the logs" step flushes only the server logger). Corrected by the
    review fixes: the copy's wait for the mirror's lock now gets only what is left of the 2000 ms; the copy itself (a few
    small files) is not bounded. `AdminHost.Exit` also runs from the game's PERFORMANCE restart prompt, a Flash callback,
    most likely on the game thread;
  - after each saved settings POST, after its per-key lines (`SettingsApi` → `IAdminLogCopy.LogsChanged`, a new optional
    interface of the IAdminHost; the embedded host implements it);
  - at the start of each pause, after the pause status line (`EmbeddedHost.StatusAtPause`, the watchdog's `Paused`);
  - after each logged page report (below).
  The last three run on one worker thread (`mcvs-mirror-now`): one at a time, a request while it runs makes it copy once
  more; each flushes the logs (at most 1 s) and then copies. The mirror's status says `…, N copies at an exit, a settings save
  or a pause`. Windows has no mirror (the logs are plain files): nothing changes there.
- *The status line's frames part has the CPU of its window* (item 8; `hosts/embedded/Diagnostics/DeviceState.cs`,
  `GameThreadWatchdog.cs`, `EmbeddedHost.cs`). The caps were one reading per status line, so a window's frame times could not
  be put next to its clocks. The device monitor (which reads every 5 s, on the watchdog thread only) now also sums a window
  since the last status line; the periodic and the pause status lines take it (`DescribeState(true)`; crash reports and the
  page do not, so they do not reset it): `; cpu since the last status line (12 reads): MHz mean 1069/1643/1805, lowest cap
  1363/1555/1843, the game thread on cluster 7 in 9 of 12 reads (75%)` after the watchdog's frames part. The fastest cluster
  is the last one (cluster 7 on the S22). A short lock on the watchdog and status threads; nothing on the game thread.
- *The level on the match line* (item 8; `MatchClock.cs`). Map04's match had no level name in the log. When a match ends,
  its GS World's `World.CurrentLevelPath` is read once (at the World's creation no level is loaded yet): `match 1 ended (level
  Levels/Rooftop/Rooftop.level): the player left its GS World …` (`(level not known)` when it cannot be read); the status
  part says `matches: 1, now match 1 (its GS World created 35.2 s ago, level …)` once the level is loaded. `MatchClock.Verify`
  checks the property on the real assemblies (b33 Android and b35 PC decompiles: `public string CurrentLevelPath { get;
  private set; }`).
- *Single slow bot hook calls, when and which* (item 8; new `hosts/embedded/SlowHookCalls.cs`; `BotPersonaHooks.cs`,
  `BotMercHooks.cs`, `BotEmoteHooks.cs`). The cost counters gave each timer's max (21-35 ms single calls in build 37) but not
  when nor which call. Every timed call of 8 ms or more (the persona tick, Sample, Apply, the sites; the emote pump without its
  lock wait, the handlers; the operators order, re-pick check and cooldown swap) is noted with its kind and its Stopwatch
  start; Apply says whether it drew the match's personas. One line per match after the bot lines: `bots: slow hook calls match
  N: 2 single calls of 8 ms or more (time from the creation of the match's GS World; nested timers count apart: a site's call
  holds its Apply, the tick its Sample and the emote pump): +12.3 s persona Apply (it drew the match's personas) 21.2 ms; +12.3
  s persona row/table/respawn site 21.2 ms` (the first 8 listed, then `N more not listed; the longest: …`), or `no single
  timed bot hook call of 8 ms or more (…)`. Per call: one comparison with a field; a slow call takes a short lock and writes
  into fixed arrays (constant strings, no allocation). The hook files reach it through a `SlowCall` delegate the host sets
  (those files also compile alone in the tests' fixtures).
- *The watchdog's background during the page's lease* (item 9; `GameThreadWatchdog.cs`). During a lease the watchdog set
  `inBackground` and read nothing else, so a game that went to the background while the page was open and came back after the
  lease saw no transition: neither `back from the background` nor the background's status line. The background flags are now
  read during the lease too. When the lease ends with the game still in the background: `[watchdog] the game went to the
  background during the page's pause N s ago and is still there now that the pause ended`, and its return gets the usual
  `back from the background after N s` (counted from when the lease first saw it). A background that began and ended inside
  the lease: `[watchdog] the game was in the background for N s during the page's pause (1 time; back before the pause
  ended)`. No STALL either way. Changed by the review fixes: on Android not while the in-game browser is open (it pauses the
  game's activity, so these lines would have come with every page session); see "Review fixes (after part 2)".
- *A page session report* (item 10; `server/Content/admin/index.html`, new `server/Services/Admin/PageReportApi.cs`; design
  §4.8). Page script errors showed only as a toast and the page's requests are logged at Debug, so no log said how the page
  went. The page now sends `POST page/report` (session, 4 KiB, `X-MCVS: 1`, JSON) when it hides (`visibilitychange`), at most
  3 per page load, and once before `actions/restart` (then no more). The server writes one INFO line, at most 50 per start
  (then one line that says so), and asks for a copy of the logs:
  `admin: page report 1 of this start (the page hid; its report 1): boot 812 ms to the first settings render (status 290 ms;
  from the page script's start), open 23.4 s; layout phone portrait, viewport 409x689; look glass (blur @supports: yes), motion
  auto; page errors 0; frames: 512 gaps sampled (requestAnimationFrame, for a few seconds after the first render and each
  screen, tab or scroll), mean 16.9 ms, over 20 ms 3.1% (16), over 50 ms 0.4% (2), longest 120 ms` (with errors: `(the first:
  <message, 160 characters at most>)`). The frame gaps are sampled only for 5 s after the first settings render, 2 s after
  each screen or settings-tab change and 1 s after each scroll (at most 3000 per load; no loop otherwise, none while hidden).
  Numbers and known words only; nothing personal. ES5; the page's new surface (`requestAnimationFrame`, `innerWidth`,
  `innerHeight` tested with `in window`, `CSS.supports` with `typeof CSS`) is in §2.3. The page is 247,683 bytes (limit 256 KB).
- *Wording* (item 11's last one): the status's hitch count says `(1 in progress, its length not counted yet; …)` while a
  hitch is open.
- *Cleanups* (item 12): the `settings menu: R3-A spike: …` line is gone (`PerformancePage.Prepare` keeps the hide of
  `mc_content`; build 37's log answered the spike: `_arOptions not readable; alpha write inside the native ok`); a filtered
  task fault's line goes to logcat once (`CrashReporter.FaultLine`: through the host's log, which reaches logcat, and only
  through SelfLog when the host has no log yet; it was written twice); README and PLAYER-SETUP prefer the Downloads files and
  the page's Logs › Share for bug reports and say that logcat carries the game's lines unredacted (the local access token among
  them, 127.0.0.1 only).

**Evidence.** The build-37 device report's section 6 items 2, 8, 9, 10, 11 (the hitch count) and 12, with its sections 2.2,
2.5, 3, 5.3, 5.4, 5.7 and 5.8; the code read again on `wip/b38` (PublicMirror's timer and lock, ExitSequence's flush step,
the watchdog's lease branch, DeviceMonitor's period sums, World.CurrentLevelPath in the b33 and b35 decompiles, the page's
pageError and request logging).

**Defaults:** none changed; no new setting.

**Log lines (new or changed):** the mirror status's `N copies at an exit, a settings save or a pause`; the status's `cpu since
the last status line (…)`; `match N ended (level …)` and the status's `level …`; `bots: slow hook calls match N: …`;
`[watchdog] the game went to the background during the page's pause …` and `[watchdog] the game was in the background for N
s during the page's pause (…)`; the status's `(1 in progress, its length not counted yet; …)`; `admin: page report N of this
start (…)`, `admin: page reports: more than 50 this start: no more are logged`; gone: `settings menu: R3-A spike: …`; a
listener fault's line no longer twice in logcat.

**Tests:** `DiagnosticsTests` (CopyNow copies at once, gives up after its budget while the lock is held, does nothing while
off), `MirrorOnDemandTests` (the exit flush, a settings save through `IAdminLogCopy` and a pause each put the last line in the
copy; a burst of requests; no mirror: nothing), `SettingsApiTests` (a saved POST asks for one copy, a refused one does not),
`WatchdogHitchTests` (a background that began in the lease: the end-of-lease line, then `back from the background`, no
STALL; one within the lease: one line; the `1 in progress` count; the status window in `Describe(true)` only),
`DeviceStateTests` (the window's mean MHz, lowest cap and top-cluster share, taken from another thread, then empty),
`MatchClockTests` (the level on the closing line and the status part, `level not known`), `SlowHookCallsTests` (the
threshold, outside a match, the 8 listed, the longest, one line per match), `BotPersonaHookTests` (the slow-call line names
the Apply that drew), `PageReportApiTests` (the line; unknown words, numbers out of range and the error text; session, X-MCVS,
the body limit, 50 lines per start), `PageSmokeTests`/`page-smoke.js` (the hidden page sends one report with only the known
fields, the boot times, the phone-portrait layout, the frames; at most 3 per load, none after a restart's; the live run's
server log has the line), `PerformancePageTests` (no spike line). The tests' page harness now has `requestAnimationFrame`
(every 16 ms), a 409x689 window and a `document.hidden` it can turn on.

**Device checklist (part 2):** see "Build 38 as a whole".

**Open (part 2):** nothing of it is tried on a phone or on Windows. Whether the in-game browser's WebView fires
`visibilitychange` when it closes, and whether a POST it starts then arrives, is not known: the report before a restart is
sent on purpose before the browser closes; the line's absence after a plain Close would say so. The boot times count from
the page script's start, not from the browser's navigation.

### Review fixes (after part 2)

Two reviews of build 38 (`eac6a43..a920159`): one for correctness, one for part 2's diagnostics and the page report. Each
finding was checked against the code before it was changed. No IL change, no new setting, no changed default.

**Fixed.**
- *The page report renewed the watchdog's page lease after a Save now* (both reviews; `server/Services/Admin/AdminApi.cs`,
  `PageReportApi.cs`). Every session request calls `PageAlive`, and the report is sent while the page hides, which after a
  Save now comes after `CloseBrowser` ended the lease: it re-armed 45 s, so the watchdog was paused through the game's save
  (a second `paused: page` line, a second pause status line and copy). New route mode `SessionMode.RequiredNoLease`: the
  session is still required, but the request does not tell the host the page is alive. `page/report` uses it.
- *Every page session would have logged a false background* (review 2, finding 1; `hosts/embedded/Diagnostics/
  GameThreadWatchdog.cs`, `EmbeddedHost.cs`). Checked in the build-37 logcat: when the page opened, the game's
  `XamarinMainActivity` was stopped and its surface destroyed; the b33 decompile's `GameApplication.OnAppMinimized` sets
  `Interrupted`. So the flag is true for the whole page, and part 2's lease tracking would have written `the game was in the
  background … during the page's pause` after every page, and after a Save now (the lease ends before the activity resumes)
  `… is still there` plus a later false `back from the background`. Now: the watchdog gets `BrowserOpen` (the platform's
  `IsInGameBrowserOpen`; always false on Windows, so PC is unchanged) and does not track the flags under the lease while the
  browser is open; when a lease ends with the flags still set, they count as a background only after `LeaseGraceMs` (3 s):
  then `[watchdog] the game is still in the background N s after the page's pause ended (it went there while the page was
  open, or its activity did not resume)`, the pause's status line, and at the return `back from the background after N s`
  (from the lease's end). This also covers Home pressed while the page was open (the build-37 report's item 9). In the
  background the stall clock now restarts at every poll (it did only once the lag passed the first threshold), so a game
  that just came back is not measured from up to 400 ms (in the tests) before its return; a test caught that race.
- *The page report counted the hidden time as one frame gap* (review 2, finding 2; `server/Content/admin/index.html`). No
  animation frame runs while the page is hidden; the pending one ran after the page showed again with the old last frame.
  The reviewer's Playwright script gave report 2 `frameMaxMs 4000`. Now the hide ends the sampling window and forgets the last
  frame; the same script now gives `max 17` for both reports.
- *The exit copy's time* (both reviews; `EmbeddedHost.cs`). The copy at the exit runs in `AdminHost.Exit`'s flush (not in
  ExitSequence's "flush the logs" step, as part 2 said; corrected above), and could wait another 2000 ms for the mirror's
  lock after the flush's 2000 ms. `AdminHost.Exit` also runs from the game's PERFORMANCE restart prompt (a Flash callback,
  most likely the game thread; not confirmed). The lock wait now gets only what is left of the 2000 ms; the copy itself (a few
  small files) is not bounded.
- *A copy on demand could be dropped* (review 2, finding 8; `EmbeddedHost.CopyLogsSoon`). A copy that gave up because the
  periodic cycle held the lock for the whole 1 s wait is asked for again, at most `MirrorCopyRetries` (2) times per worker; a
  mirror that is off answers at once and is not retried.
- *The previous start's copies may never get their media scan* (review 2, finding 3; `hosts/embedded/Android/PublicMirror.cs`;
  design §7.5 point 6). The exit copy asks for its scan just before the process ends, and on Android 10 and later the scan only
  runs later on a thread of the app. `Open` now adds the newest other session's copies to the start's first scan request.
  Reasoned from Android's documented behaviour; not seen on a device.
- *The watchdog's snapshot waited for the bot hooks' lock* (review 1, finding 7; `hosts/embedded/BotLoadoutHooks.cs`).
  `RoomGenerated` (asked by the STALL and HITCH snapshot's spawn context) took `gate`, which the game thread holds during the
  one-time bind at the first room. It now reads a volatile room number set under the lock where a bot of the room is
  generated or faults, and cleared where the room is forgotten.
- *A match closed by the next match's World got no slow-hook line* (review 2, finding 7; `hosts/embedded/SlowHookCalls.cs`).
  Period 5 straight to 7 now writes match 3's line before the notes start again.
- *Unicode in the report's error text* (review 2, finding 9; `PageReportApi.Text`). Line and paragraph separators, format
  characters (the bidi controls), private-use and unassigned code points also become spaces.
- *The CPU window leaned toward blocked moments* (review 2, finding 10; `hosts/embedded/Diagnostics/DeviceState.cs`). A read
  only a HITCH snapshot asked for (the regular 5 s read not due) is left out of the status line's window; it still counts in
  the match's device part, as before build 38.
- *The page's off-only member* (review 1, finding 5; `index.html`). Developer › Bot emote test alone no longer shows
  "Unsaved" and its apply badge on the Dynamic bots row (`memberPending` and `masterApply` skip members with `on: null`).
- *No note for the missing skins at Custom* (review 1, finding 6; `SettingsLayout.cs`). Dynamic bots' skins need the lighter
  bot profiles, which are in Faster match start. `generatedProfile` now carries the same note as the master's off note, so
  Faster match start at Custom with that part off says "Bots then wear what you equipped: their skins need the lighter bot
  profiles."
- *Wording.* The emote test's help: "turning Dynamic bots on leaves it as it is" (review 1, finding 4); settings-page.md §4.8:
  "no … other setting values (only `look` and `motion`)" (review 2, finding 10); `CrashReporter`: `Unobserved`'s summary moved
  back above `Unobserved` (review 1, finding 8).
- *The device checklist* (review 2, finding 6): item 3 now says to Save and restart between the two matches; item 4 says what
  a missing report line means; "Glass against Frosted" says which part stays open.

**Decided by the owner.** Review 1, finding 3: the once-only turn-off of a stored `embedded.bots.dataDiagnostics: true`
(part 1). It is consistent and tested. Asked whether to keep it, the owner answered "Keep the switch-off" (December 2026):
a player who turned the data line on in build 36 or 37 loses it once, with one log line, and a later turn-on stays.

**Evidence.** The two review reports; the code read again at each site; the build-37 logcat (the activity stopped and its
surface destroyed at the page's open, the lifecycle lines only; nothing of it copied here); the b33 decompile of
`GameApplication` (`OnAppMinimized` sets `Interrupted`); the reviewer's Playwright script for the frame gap, before and after.

**Log lines (new or changed):** `[watchdog] the game is still in the background N s after the page's pause ended (it went
there while the page was open, or its activity did not resume)`; on Android the two lease lines of part 2 only when the
in-game browser was not open (in practice: not on Android); `bots: slow hook calls match N` also for a match closed by the
next one.

**Tests (new or changed):** `PageReportApiTests` (the report does not renew the lease, a ping does; the separators and bidi
controls become spaces), `AdminHostTests.TheExitCopyWaitsOnlyTheRestOfItsBudgetAndABusyCopyIsRetried` (the exit's budget;
busy once, then copied; always busy: 1 + 2 tries; off: one try), `WatchdogHitchTests.TheInGameBrowsersOwnPauseIsNotABackground`
(a Save now with the browser open and the activity resuming within the grace: no background line, one pause call, a later
block still a STALL) and `ABackgroundStillThereAfterTheGraceIsNotedSinceTheLeaseEnded` (Home under the page: the grace line,
the pause call, the return line, no STALL), `DiagnosticsTests` (the first scan lists the newest other session's copy),
`BotLoadoutHookTests` (`RoomGenerated` answers while another thread holds the hooks' lock), `SlowHookCallsTests.
AMatchClosedByTheNextMatchStillGetsItsLine`, `DeviceStateTests` (a forced read stays out of the window, a due one counts),
`SettingsLayoutTests` (the note on `generatedProfile`), `page-smoke.js` (the emote test alone does not mark Dynamic bots
Unsaved; Faster match start at Custom with the lighter profiles off shows the note; the fixture layout has `generatedProfile`).
The page was checked with Playwright at 800x330 and 390x844 against the smoke harness's fixtures: no horizontal scroll, no page
error (only the expected 401), one report per hide (270-275 bytes, at most 3 per load), the frame loop stops after each
window, the hide handler takes about 1 ms; the Gameplay tab shows the Custom note and no "Unsaved" on Dynamic bots. The page
is 248,193 bytes (limit 256 KB).

**Not verified.** Nothing on a phone or on Windows. Whether the WebView fires `visibilitychange` on close (both lease findings
assume it may); the thread of the PERFORMANCE prompt's callback; whether a pending media scan really is lost at the exit
(the rescan is cheap either way); whether 3 s is enough for the activity to resume after a Save now while the game saves (if
not, one false background line and its return line).

### Build 38 as a whole

**What it is.** Part 1: the owner's decision "Keep spawn speedups on" (Dynamic bots controls only how bots play; Faster match
start is a master of its own; Dynamic bots off also turns the emote test off), the build-37 log's bot fixes,
`embedded.bots.dataDiagnostics` off by default, two more marks in the bot spawn (`botspawn` IL). Part 2: the diagnostics of
the next A/B (the CPU per status window, the level, single slow hook calls), the Downloads copies at the exit, a settings save
and a pause, the watchdog's background during the page's lease, the page session report, cleanups. The review fixes after part 2 (see
there).

**The owner's report on build 37's page:** "looks fine and performs well" in the game. It closes the open "blur cost in the
WebView" as far as the owner can feel it; no frame numbers of the page were measured (the page report of part 2 is there to
give some).

**Defaults.** `embedded.bots.dataDiagnostics` false (true up to build 37; a stored true of builds 36-37 turned off once, with
one line). Every other key keeps its default; Faster match start is on (`fastSpawn`, `generatedProfile`, `cheapUnlock` true);
Dynamic bots' members keep theirs (`emoteProbe` false). No migration of the Faster match start keys: a `settings.json` saved
with Dynamic bots off in build 37 shows both masters off until Faster match start is turned on.

**IL.** Part 1 only: `botspawn`'s two marks (`CreateBotWithProfile` still checked as shipped; `botloadout`'s patched
fingerprint `635d2913…ae63b` on both builds; ILVerify the same findings). Part 2 has no IL change.

**Checks.** The three builds (the solution, the embedded DLL against `MCVS_REFS`, the PC server DLL against `MCVS_PC_REFS`)
pass with no error. The four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1
MCVS_REQUIRE_NODE=1`, `/tmp/mcvs-embed-tests` removed between runs:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1716 | 1700 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1704 (201 / 362 / 1141) | 1701 (199 / 362 / 1140) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

This is the run after the review fixes (four new Embed tests; the other new checks are in existing tests). Before them (part
2): Embed 1700 (201 / 362 / 1137), 1697 passed. One run of "the rest" (with the fixture compile errors of an intermediate state, since fixed) also failed
`DiagnosticsTests.WatchdogReportsAStalledGameThreadAndItsRecovery` once; it passed in the final run and in three more runs of
the watchdog tests.

The failures are the known environmental ones (as on `eac6a43`): 13 need the Android data pack, 2 real-client end-to-end
tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`, `TheDepotNamesAreTheRealOnes`; the
PC install's data view.

**Checks (APK, PC kit, PC end to end):** after a `--no-incremental` rebuild of the solution, the embedded and PC server DLLs,
the patcher and the PC kit (0 errors):
- APK: `mcvs-offline-build38.apk`, sha256 `504879e4ed07b7a3ba0d0634b65676db35608145c81201cd652cb095ec41700a`, from the
  original 1.17.32 APK with the default patches (part 1's two `botspawn` marks are the only IL change). Same key as builds
  22-37 (certificate SHA-256 `fc0db84e…7357d16`), so it installs over build 37 and keeps the saves; apksigner verify OK. A
  second build gives the same bytes.
- PC kit: `McvsOffline.PcKit-build38.zip` (sha256 `6a1a445df7d3f6f4aacf8ba04fc30d91f0e98977a62014ffc3fd52b231d1bc65`), the
  exe inside `7f5724bcc61ccca5983d4295be6266324578866933442c48cd82efe55fc5690b`, the PC server DLL
  `5ab2db11951690cc0ec8c8cefd748995c3550caf8467da94bdc4915c83b62574`. Two publishes give the same bytes.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` ("MCVS Encore build 38 - PC kit", `installed, current`, "installed by: McvsOffline.PcKit build 38 (server
  build 38)", the same 28 patches as build 37). ILVerify of the six patched DLLs against their originals: the same findings
  before and after on all six (0, 1, 290, 3, 0, 0 errors; an empty diff with the paths normalized). `install --force` writes
  the same bytes (only `install.json` and the kit log change); `uninstall` leaves the folder identical to the original. Not
  run on Windows.
- Cosmetic, open: `status` with `--game` prints the "game folder:" line twice.

**Device checklist (build 38 as a whole), in this order:**
1. *The start's first lines:* `embedded.bots.dataDiagnostics false` and, once, `settings: embedded.bots.dataDiagnostics
   turned off once (build 38 …)`. On the page, Settings › Gameplay shows **Matches** (Instant bot matches, **Faster match
   start**) and **Bots and rivals** (Dynamic bots, …); if build 37's last save left Dynamic bots off, both switches read off:
   turn Faster match start on and save.
2. *Developer › Bot emote test off* (save; it applies at the next start).
3. *One match on DogDays with Dynamic bots on*, then switch Dynamic bots off on the page, **Save and restart** (it applies at
   the next start), a few minutes of cool-down (the status lines' thermal back to where it was, or about the same phone
   temperature), then *one match on DogDays with Dynamic bots off*. Play both the same way. Tell
   us first whether automatch lets you choose DogDays. Each match should give: `bots: CloseRoom` with `profile: generated`
   (Faster match start on in both), the new phases (`the three GetSignature*List calls and their picks`, `the profile's
   FedId`), `match N ended (level …DogDays…)`, `bots: slow hook calls match N: …`, and status lines with `cpu since the last
   status line (…)`. With Dynamic bots off no `bots: tick cost match N` and no `bots: emotes` line are expected.
4. *Open the MCVS Encore page once more, look at a tab or two, close it:* the server log should have one `admin: page report
   … (the page hid; its report 1): …` line with the layout, the look, the blur's `@supports` result and the frames. No such
   line after a plain Close answers the open question: the in-game WebView does not fire `visibilitychange` when it closes
   (or its POST does not arrive). No `[watchdog] … background …` line is expected for the page itself.
5. *Then put the app in the background (Home, outside the page) for 10 s or more, come back, and put it in the background
   again before copying the logs* from Files › Downloads › MCVS-Offline (the newest start's files): expect `back from the
   background after N s`, no STALL, and the copies now end with the page's save, the report and the pause.
6. Part 1's other items (the operators line's `snapshot at`, `bot lives` against the deaths, `lock wait`) are in the same
   matches' lines.

**Open.** Nothing of build 38 is tried on a phone or on Windows. Still open from build
37: the cause of build 36's slow DogDays minutes (the checklist's A/B on DogDays), the 409 path of a PERFORMANCE change
followed by a page Save. Glass against Frosted: the owner's report closes the blur's cost as felt; what stays open is only
whether Frosted feels any different from Glass, and the page reports' frame numbers (a report with each look) can now say
it. Part 2's open items above; the review fixes' "Not verified".

## Build 37 (1.7.0, December 2026): the build number is the version (part 1); the settings page's new layout on the server (part 1); the redesigned settings page, "Liquid glass" (part 2); the build-36 log's fixes and the cost of the bot work per match (part 3)

(Build 40 replaced this section's version rule: the bare build number as the version was a misunderstanding of the owner's
wish for proper versions. Build 37 is version 1.7.0; since build 40 people see "MCVS Encore 1.10.0 (build 40)". See "Version
scheme (1.10.0)" under "Build 40" and `docs/RELEASING.md`.)

On `wip/b37` (`McvsVersion.Build` is `37`; it starts from `wip/b36` = build 36 at `4194b6d`, open as PR #26, stacked on #25,
#24 and #23). Build 37 is planned in three parts: (1) the release version and the settings schema for the new layout, (2)
the redesigned page, (3) the fixes from the build-36 device log. This section covers all three. Nothing here is tried
on a phone or on Windows yet.

### Part 1: the build number is the version, and the layout of the new settings page

**Why.** Owner decision: "the current builds are already release builds; from now on we're simply adding new stuff and
fixing problems". Up to build 36 the page said "MCVS Encore 0.1.0-dev (build 36)", the log "MCVS Encore 0.1.0-dev embedded
host starting" and the PC kit "kit 0.1.0". The owner also chose a redesign of the settings page ("Liquid glass,
redesigned"): main tabs with plain switches, master switches such as "Dynamic bots" that drive several keys, and the values
in separate fine-tune tabs. The layout (which tab and section each key lives in, the masters and their members) comes from
the information architecture the owner approved (kept outside the repository with the mockups).

**What changed: the version.**
- `server/Core/McvsConstants.cs`: `McvsVersion.Build` = "37"; `McvsVersion.Current` = `Build` (the machine version, "37";
  it was "0.1.0-dev"); new `Display` = "MCVS Encore build 37" (what people see), `LegacyVersion` = "0.1.0-dev" and
  `Describe(version)` ("37" → "build 37", anything else as it is).
- What people see: the page's Status heading and About ("MCVS Encore build 37", from the new `display` field of `GET
  status`; an older server's fields still work), the text report's status line, the export's first line ("…, made by
  MCVS Encore build 37."), the start lines `MCVS Encore build 37 embedded host starting (platform …)` (bootstrap.log) and
  `MCVS Encore server build 37, data directory …` (server.log), `starts.txt` (`<time> android build 37`), the port probe
  (`MCVS Encore build 37 answers`), the PC kit (menu `MCVS Encore build 37 - PC kit`, every `pc-kit.log` header and
  `summary.txt`: `kit build 37, sha256 …`; `status`: `installed by: McvsOffline.PcKit build 37 (server build 37)`), the PC
  spike's summary (`kit: McvsOffline.PcSpike of MCVS Encore build 37`).
- Machine fields carry the number: `GET status` `version` and `build`, `GET /` (`mcvs-offline/37`), `/_mcvs/status`, the
  `Server: McvsOffline/37` header (a valid product token), save bundles' `server.version`/`build`, install.json's
  `installer.version` and the server DLL's `serverVersion`.
- `Directory.Build.props`: `<Version>0.1.0</Version>` stays (the assembly versions do not change: the net8 server stays
  0.1.0.0 and the PC server DLL 0.0.0.0, which the patched PC game DLLs reference); new `<McvsBuild>37</McvsBuild>` is the
  tools' informational version (the PC kit, the patcher), so `KitServer.Version()` and `PcInstaller.ToolVersion()` say
  "37". A test checks `McvsBuild` equals `McvsVersion.Build`.
- Old labels still read: a save bundle of build 36 or older (`"version": "0.1.0-dev"`) imports as before (nothing checks
  the version; its `serverLabel` reads "MCVS Encore build 36"); install.json's `0.1.0` shows as it is; every log reader keys
  on ` embedded host starting` (`PcBootActivation.StartMarker`, the kit's `StallDumps`), which both start lines contain;
  `LogRetention` reads only the time token of a `starts.txt` line. Tests cover both forms.

**What changed: the settings layout** (`server/Services/Admin/SettingsLayout.cs`, served by `GET settings`; design:
docs/design/settings-page.md §3.4).
- Tabs: four feature tabs (Gameplay, Graphics & performance, Progress, System), six fine-tune tabs (Bot behaviour,
  Graphics details, Economy, Live ops, Menus & codes, Diagnostics), the Saves screen's backup settings, Advanced (read-only,
  in 12 sections) and Developer (collapsed: `devMenu`, the emote test, the bot data line, the game log levels and mutes,
  the unlock batch size). Every editable key the platform shows has exactly one home.
- Nine master switches: Dynamic bots (the eight bot features), Smoother matches (`gsMatchAutoSave` inverted, `fastSave`,
  `moveFromRest`), Tidy game menus, Rewards pace (the Standard/Relaxed/Fast presets, else Custom), Live events (=
  `liveops.enabled`), Special Events (`arenaEvents`, needs Live events), Redeem codes, Diagnostics for bug reports (the
  mode; on also makes sure of the cheap detectors, off touches only the mode), Automatic backups (`storage.backups.keep` > 0).
  Each lists its members with their on and off values, its value keys, its fine-tune tab, and its apply badge (the slowest
  member's). The state rule: On, Off, Custom, or On (tuned) when a member holds another on value or a value key differs from
  its default; the server sends each master's saved state.
- `GET settings` keeps every old field (`groups` with every key's old fields, `presets`, …) and adds `layout`, a one-line
  `summary` per key and `diagnosticsModeStartsLeft`. No key is renamed or removed; settings.json and saves stay compatible.
- New keys `admin.appearance` (glass, frosted, solid; default glass) and `admin.motion` (auto, full, reduced; default auto),
  apply live, in a new group "This page" (`page`, before Advanced: the current page shows them; they take effect with part
  2's page) and on the System tab. Not denied (`admin.enabled`, `openVia`, `restartVia` still are); nothing is added to
  settings.json until the player saves one.
- The inventory's inconsistencies: every editable key now has a help text (the seven Live ops keys, the Cosmetic crate's
  item count, the backup interval, `tracking.disable`; facts from docs/LIVEOPS.md §3, `ProfileBackups`, `MiscService`);
  `storage.backups.keep`'s help and confirmation now agree with the code (a lower number deletes the oldest automatic
  backups beyond it at the next automatic backup; 0 takes no new one and keeps the existing ones: `ProfileBackups.Create`
  does not prune the automatic pool at 0); the stale "calm emotes" comment in `EmbeddedHost.AddEmbeddedDefaults` now says
  normal (the real default since build 36).
- The page (`index.html`) changes only where the version needs it (Status heading, About); the smoke harness checks
  "MCVS Encore build N".

**Defaults:** unchanged for every existing key; `admin.appearance` glass, `admin.motion` auto. No IL change in part 1 (no
patch changed: fingerprints, ILVerify and the real-assembly tests are not affected); the PC server DLL's bytes change
(its version constants).

**Log lines (changed text only):** `MCVS Encore build 37 embedded host starting (platform …)`, `MCVS Encore server build 37,
data directory …`, `starts.txt`: `<time> <platform> build 37`, the port probe's `MCVS Encore build 37 answers (…)`.

**Tests:** new `SettingsLayoutTests` (every editable key has exactly one home on android, windows, directory and no host;
every read-only key one Advanced home; the tabs; every master's members exist, are editable, shown on the platform and
validate, no key in two masters, fine-tune tabs exist; the platform filter (Tidy game menus has 2 members on PC); the
defaults give On (Off for the diagnostics mode, Standard for the pace) and the presets are the defaults; the states of
every master; every key has a help and a short summary; the backups texts agree; the page keys; the layout JSON),
`VersionTests` (the build is the version, the product token, `Describe`, the assembly version unchanged, `McvsBuild` =
`McvsVersion.Build` = the patcher's version, `GET /`), `SettingsApiTests.TheOldFieldsStayAndTheLayoutIsAdded` (old fields,
layout, master states after a save, the page keys saved live, `diagnosticsModeStartsLeft`),
`SaveBundleTests.OldAndNewVersionLabelsBothImport`, `PcBootActivationTests.TheOldAndTheNewStartLinesAreBothStarts`,
`StallDumpTests.TheOldAndTheNewStartLinesBothEndAStall` (both lines), `LogRetentionTests.OldAndNewStartLabelsAreBothRead`,
and assertions for the status `display`, the export line, the text report, the port probe and the start lines. All four
suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1707 | 1691 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1675 (201 / 362 / 1112) | 1672 (199 / 362 / 1111) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `4194b6d`): the Android data pack, the real-client end-to-end
fallback, and the Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`,
`TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). The solution, the embedded DLL against the
APK's assemblies and the PC server DLL build with no error.

**Device checklist (part 1).**
1. Open the MCVS Encore page: Status's heading and About say "MCVS Encore build 37", no "dev".
2. bootstrap.log's first line of the start: `MCVS Encore build 37 embedded host starting`; server.log: `MCVS Encore server
   build 37`.
3. Saves › Export › Share as a file: the file's first line ends "made by MCVS Encore build 37."; import a save exported by
   build 36: it imports as before.
4. Settings: a new group "This page" with Appearance and Motion; saving them changes nothing visible yet (part 2).
5. PC: the kit's menu says `MCVS Encore build 37 - PC kit`; `status` says `installed by: McvsOffline.PcKit build 37 (server
   build 37)` after an install (an install of build 36 shows `McvsOffline.PcKit 0.1.0 (server build 36)` until reinstalled).

**Open (part 1):** the page is not redesigned yet (part 2), so the layout and the two page keys have no visible effect;
the build-36 device log's fixes are part 3; nothing is tried on a device or on Windows; the APK and the PC kit are not built
for part 1.

### Part 2: the redesigned settings page ("Liquid glass, redesigned")

**Why.** Owner decision 2: the page in the "Liquid glass, redesigned" look the owner approved (a mockup built with the
owner's Liquid Glass skills, its web translation of the rules and an independent review of the mockup, all kept outside
the repository), laid out from part 1's server layout: main feature tabs with plain switches, master switches that drive
several existing keys, the values on fine-tune tabs, Advanced read-only and grouped, Developer collapsed. Everything the
old page could do stays.

**What changed.**
- `server/Content/admin/index.html` is rewritten (one hand-written ES5 file, as before; 237 KB):
  - *Look.* Glass only on the functional layer (the header, the navigation, the Save bar, the dialogs); solid cards,
    rows, banners and the log viewer; a still backdrop that shifts once per screen change; the selection lens (one
    persistent fill per navigation group and per segmented control, moved by transform with a critically damped tap
    spring, 414 ms); a press squish on pointer-down and a switch thumb that turns into a small glass lens while pressed;
    the Save bar and the dialogs materialize (blur, tint and scale ramp; the element's opacity stays 1) instead of fading;
    concentric corners; the only tinted action is Save (or Restart now when nothing is pending). Light and dark follow the
    device; `prefers-reduced-motion`, `prefers-reduced-transparency`, `prefers-contrast: more` and `forced-colors` each
    have their translation.
  - *Layouts.* The game's landscape browser (600 px wide or more, at most 500 px high): a 48 px header holding the brand,
    the connection word, the settings tabs, the restart pill and Close, and a glass rail on the left (icons only under
    300 px of height, so all five fit at 254 px). A phone in portrait: a bottom tab bar and the settings tabs as a solid
    strip in the content. A desktop (900 × 501 or more): a glass sidebar with the settings tabs as a two-level list. Real
    settings show on the first screen of the 330 px landscape view.
  - *Screens.* Home replaces Status (the player, Needs attention, quick actions, and the old status under Details);
    Settings from the layout: feature tabs (icons, master switches with their state line, "N parts", "Fine-tune in …"
    links), fine-tune tabs (sections, a status row per master with a link back to its switch, every key's row with a
    one-line summary and the full help behind More, the apply badge, Unsaved / Changed and Reset, "Reset this tab to
    defaults" as pending edits), Advanced (read-only, in sections), Developer (collapsed each time it opens), the unlock
    codes on Menus & codes, the repair panel for a broken settings.json; Saves gains the backup settings (the layout's
    Saves screen) under one Save bar with the rest; Logs (View / Share as a segmented control); More = Actions + About.
  - *Master switches.* The state of §3.4 computed from pending edits too; on stages each member's on value (only where a
    member holds no on value), off each member's off value (`null` leaves it); a Custom master opens "<label> is partly
    on" with the changes listed and Turn all on / Turn all off / Keep; a value row whose master is off (or whose master
    needs another one that is off) dims with "No effect while … is off"; Rewards pace is a segmented choice (Standard,
    Relaxed, Fast, Custom; Custom opens Economy). Everything goes out in the usual single `POST settings`, with the per-key
    confirmations and backups.
  - *Appearance and Motion* (`admin.appearance`, `admin.motion`, System › This page) apply as body classes from the saved
    or pending value, so a choice previews at once and survives the activity re-creation; nothing is kept in the browser.
  - *Kept:* the boot and ticket sequence, view mode, the Back guard (one history entry while something is unsaved or
    open), the liveness ping (now also the header's word), banners, the confirmations, the restart dialog (it now lists
    what waits for a restart), save now, backups, restore, relink, the export and import wizards with every 413 path,
    staged operations, cancel and undo, the log viewer, filter, search, copy fallbacks and the zip and text shares, the
    Actions, the Windows wording. Element ids are kept where tests and docs used them; renamed: `nav-status`/
    `screen-status` → `nav-home`/`screen-home`, `nav-actions`/`nav-about` → `nav-more` (with `screen-actions` and
    `screen-about` as its sections), `grp-<group>` → `tab-<tab>` (plus `htab-`, `stab-`), the per-screen action bars →
    `#savebar` and buttons in the content; new: `feat-`, `sw-`, `mstat-`, `preset-custom`, `dev-open`.
- `server/Services/Admin/AdminPortal.cs`: the page screens `home` and `more` are accepted in `&s=` besides the old names
  (which the page maps: `status` → Home, `actions`/`about` → More).
- Page rules (docs/design/settings-page.md §2.3): the limit is 256 KB (was 200 KB: two palettes written out, the contrast
  and forced-colours overrides, three layouts, mask icons, the layout and master code); `@supports` is allowed only to
  feature-test `backdrop-filter` (outside it the Frosted look, so an old WebView gets working opaque bars); the DOM
  surface adds the layout reads (`offsetLeft/Width/Height/Parent`, `clientWidth/Height`, `scrollHeight`, `scrollLeft`,
  `getBoundingClientRect`) and the `scroll`, `resize` and `touchstart` listeners. No custom properties (every colour
  written out, light first, then each section's dark and contrast overrides), no grid, no sticky, no flex gap.

**Evidence.** The node smoke harness (`page-smoke.js`) drives the page with exactly that DOM surface against the fixture
API and against a live server with every module; Playwright (headless Chromium) at 800 × 330, 640 × 254, 960 × 330,
390 × 844 and 1280 × 800, light and dark, against a standalone server of this build and against the fixture API: no
horizontal scroll, no console error, no page error on any screen; the forced-colours, increased-contrast and
reduced-motion emulations looked at; the screenshots compared with the approved mockup's.

**Defaults:** no setting changes; the look is Glass and the motion Automatic until the player picks another.

**Log lines:** none new. (`POST actions/open-in-browser` now passes `screen: "more"`.)

**Tests:** `PageSmokeTests`: the new design ids and dynamic prefixes, the 256 KB limit, the `@supports` rule of the CSS
lint (a new reject case `@supports (display: grid)`, and the backdrop-filter form accepted), the live run also checks
settings.json for `admin.appearance` frosted, `admin.motion` reduced and Dynamic bots' members off. `page-smoke.js`: the
DOM surface above (layout reads answer 0; an element in `is-hidden`/`is-leaving` counts as hidden), a layout in the
fixture API (four masters, a preset choice, the Saves screen rows, Advanced, Developer), and the new scenario: every
destination and settings tab, Rewards pace Custom → Relaxed, Dynamic bots off → value row dimmed → one member on →
mixed → Turn all on, the Back guard and Save, Appearance and Motion previewed, saved and applied again at the re-creation
boot, the restart banner and pill after a restart setting, the collapsed Developer tab, Saves' backup settings, `s=status`
opening Home, view mode's "View only". All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1
MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1708 | 1692 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1675 (201 / 362 / 1112) | 1672 (199 / 362 / 1111) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `4194b6d` and part 1). No IL change in part 2 (fingerprints,
ILVerify and the real-assembly tests are not affected); the three builds pass with no error.

**Device checklist (part 2).**
1. Open the page from the game (landscape): the glass header with "MCVS Encore build 37", "Connected" and the settings
   tabs; the rail on the left; Gameplay's switches visible without scrolling. On a 320-dp phone (about 254 px) the rail
   shows icons only and all five fit.
2. Settings › Gameplay › Dynamic bots off: the Save bar shows the parts as unsaved; Bot behaviour's value rows say "No
   effect while Dynamic bots is off". Turn one part back on there: Dynamic bots shows a half switch and "Custom: …";
   tapping it asks Turn all on / Turn all off / Keep. Save, then the header shows "Restart · N" (on a desktop of at least 900 × 501: "Restart needed · N").
3. Scroll a long tab and switch tabs quickly: is it smooth with Glass? Then System › This page › Appearance Frosted and
   compare (if Glass stutters on the phone, Frosted becomes the advice; please send the WebView version from More ›
   About).
4. Motion Reduced, and the phone's Remove animations with Motion Automatic: the tab lens fades instead of sliding.
5. Hardware Back with an unsaved change asks "Discard your changes?"; with nothing unsaved it closes the browser.
6. Saves: Backup settings under the backups; export as text and import still work; Logs › Share builds and shares.
7. PC: the overlay and the system browser show the desktop layout at 900 × 501 or more; Open in the system browser is on
   More.

**Open (part 2):** not tried on a device or on Windows (whether the WebView draws the blur, and its cost while scrolling,
the spec's §5.4 measurement, are open; Frosted is the fallback the player can choose); the text-size checks of the mockup
review (200 % text) were not repeated on this page beyond the icons-only rail and the measured bar padding; the optional
Chromium rim-lens refraction and a theme override (the page follows the device's light or dark) are not built; a few
touch targets in the 254 px rail are 34 px high (the price of fitting five); the build-36 device log's fixes are part 3.

### Part 3: the build-36 device log's fixes, and the cost of the bot work per match

**Why.** Owner decision 3, from the owner's build-36 log on the Galaxy S22 (one bot match on DogDays; the report is kept
outside the repository) and from the owner in person: they saw the ally bots' Thanks and heard enemy voice lines, so the
log's "seen on the player's World 0" is a counter bug of ours. Combat frames were slower than in build 34 (about 25 ms
against 17 ms mean over the steady minutes; the prime core's cap was also cut during the first minute, so the cause is not
known) and nothing measured the new bot work. Each item below was checked against the code before it was changed.

**What changed.**
- *The emote "seen" counter* (`hosts/embedded/BotEmoteHooks.cs`, `EmbeddedHost.cs`). Build 36 subscribed the player's World
  for the emotes seen there only at a BT_Root's first tick on that World, and no line said whether it ever happened. The
  pump now also subscribes the World the host knows (`BotEmoteHooks.PlayerWorld` = `GameApplication.Instance.World`
  through `GameReflection`, read on the game thread) at the match's first once-per-second look, and again each second until
  it is found; never the GS World; once per World (whichever path comes first), removed at the match end as before.
  New lines and counts:
  - `bots: emotes: the player's World is subscribed for the emotes seen there (from the host's client World; match 1, +0.0
    s; subscription 1 of this start)` (or `from a BT_Root's first tick there`, or `before the match's first look`).
  - On the match line: `seen hook: subscribed at +N s (…)` / `subscribed before the match (…)` / `never (the player's World
    looked for N times, not found N)`; `client emote events N (not counted: the player's own N, no character N, no player
    N, unknown emote N)`; `client BT_Root first ticks N`.
  - `queued at the end N`; `per trigger (draws/won/sent/suppressed): KilledPlayer 5/2/1/1, …` (won = sent + suppressed +
    queued at the end; triggers without a draw left out); `player deaths N (by bots M), deaths without a killer K`.
  - `cost: pump N calls X ms (max Y ms, Z ms per second of the match), handlers …`.
  - The status part adds the subscriptions, the client events outside a match and the client BT_Root first ticks.
- *The cost of the bot work*, per match, on the existing match lines (Stopwatch ticks around each call; plain counters on
  the game thread, no allocation; the max is per match):
  - `bots: persona results match N`: `cost: tick … on the GS World (includes Sample and the emote pump; client World calls
    N, not timed), Sample …, Apply …, row/table/respawn sites …`. A client World root's call is counted, not timed (one
    cached lookup).
  - `bots: emotes match N`: the pump and the handlers (above).
  - `bots: operators match N`: `cost: order …, re-pick check …, cooldown swap …` (the order's time includes the
    once-per-start data line when it ran in that match).
- *The duplicate grant is logged* (`BotMercHooks.cs`): `bots: operators: the same-team duplicate of match 1 is granted: a
  bot of Arc may play merc 11, which a teammate bot plays (draw 0.0123 under the chance 0.02; at most one per match) (patch
  'botmercs')`. Team and merc only.
- *The data line's components* (`BotMercHooks.HasComponent`): DefaultProfile.tx declares its components with bare type
  names ("PlayerProfileComponent"); the check asked for a namespace dot and said "profile no, League no, Divisions no, Gears
  no" while all four were there. It now uses botloadout's rule (the bare name, or ".Name", an assembly part ignored).
- *No false STALL in the background* (`GameThreadWatchdog.cs`). The stall check skipped only `suspendUpdateInBackground`;
  Android sets only `Interrupted`, so the build-36 log had "STALL: no game-thread work item ran for 5028 ms" while the game
  was in the background. It now skips whenever the game is in the background, and the return gets one notice, `[watchdog]
  back from the background after N s`.
- *The Downloads copies recover a vanished folder* (`PublicMirror.cs`). Build 36 stopped for the session at
  "[mirror] copy failed, stopping: DirectoryNotFoundException" (why the folder vanished is not known). A folder that is gone
  is created again, every file copied again, at most 3 times per start (`[mirror] the folder was gone: recreated (1 of at
  most 3 per session); every file is copied again`); any other failure, or a 4th disappearance, still stops it.
- *No false "edited outside the page"* (`server/Core/Settings.cs`, `server/Services/Admin/SettingsApi.cs`, the page). The
  game's PERFORMANCE page saved `graphics.msaa` through the same `Settings` object, and the page's next Save got 409, a
  WARN and a needless `.bak`. `Settings` now records the stamp its own last save left (`LastSaveStamp`); the settings API
  takes such a file as the recorded one (one INFO line, `admin: settings.json was saved by the game … not a change outside
  the page`) and keeps the stamps it replaces valid as page fingerprints (the page sends only its changed keys, and the
  game's write is already in the same object, so nothing is lost). A file changed outside the process still gets 409. The
  page (part 2) also reads the settings again when it becomes visible with no edit pending.
- *A failed store purchase is a line, not a report* (`CrashReporter.cs`). A real-money purchase fails in the game's own store
  code (`PurchaseFailedException`, which the game shows) and reached `UnobservedTaskException` at the next GC as an
  exception file. An AggregateException whose every inner exception is the engine's `PurchaseFailedException` or
  `PurchaseCanceledException` (by full type name) is now one INFO line (`unobserved task fault: the game's store purchase
  failed (…), not reported (1 this start)`, at most 10) and a status count (`failed store purchases: N`); any mix with
  another exception is still reported.
- *Wording that misled.* The persona results line's `respawns` counted OnRespawn hook calls (69 for 28 bot deaths): it is
  now `OnRespawn hook calls`, next to `bot lives` (a character and its respawn count, counted once, whichever site saw it
  first). The CloseRoom line's phase "GetProfileTemplate's own work" is, with generated profiles, our own build: it is now
  `the generated profile (patch 'botloadout': the player's summary and each bot's build)`, and the template part says
  `replaced by the generated profile (N calls, patch 'botloadout'; no read of the player's profile text)` instead of three
  alternatives. The room part's "the player's summary X once" says `in N summaries` when the time covers more than one.
- *Docs:* build 36's part 3 no longer says the client is subscribed only at the first BT_Root tick, no longer calls every
  emote unreliable (`BroadcastEmote` is a reliable RPC; only the team-only emotes use an explicit unreliable channel), and its
  checklist no longer acts on "seen 0" (the "ally emotes only" fallback must not be chosen from that count).

**Evidence.** The report's ranked bugs and its instrumentation list; the code paths it names, read again on `wip/b37`:
`GameThreadWatchdog.cs` (`background` computed, `suspended` tested), `PublicMirror.Run` (any exception disables),
`BotMercHooks.DefaultProfile` (the namespace dot), `SettingsApi` (the stamp set only at boot and after its own saves;
`PerformanceSettingsStore` saves through `context.Settings`), `CrashReporter.Unobserved`, `BotPersonaHooks.BotPersonaAfter`
(the respawn counter before the IsAI and character checks). For the emotes, the game's `CharacterEmoteComponent
.BroadcastEmote` raises `World.RaiseEvent(CharacterEmoteEvent)` on the client after the voice line (the same routed event the
GS counter receives), and `GameApplication.Instance.World` is the client World for the whole start (the build-36 log's
"client World #1"). Why the build-36 subscription did not count (no client BT_Root tick, or the events filtered) is still
not known; the new lines will say which.

**`embedded.bots.dataDiagnostics` stays true.** The report suggests false (the data is known; 55 ms once per start inside
the 848 ms hitch after the spawn). Not now: the line's component check is fixed in this part and has not been seen right on
a device, the open questions on AgentSelectCooldown for every bot and the allowed mercs' classes still read from it, and it
costs nothing in combat (M2's emote-component check is once per character object). To be turned off once a build-37 log
shows the corrected line.

**Defaults:** no new setting, no changed default.

**Log lines (new or changed):** `bots: emotes: the player's World is subscribed …`; the emotes match line's `seen hook`,
`client emote events`, `client BT_Root first ticks`, `queued at the end`, `per trigger (draws/won/sent/suppressed)`,
`player deaths`, `cost:`; the persona results line's `OnRespawn hook calls`, `bot lives` and `cost:`; the operators line's
`cost:`; `bots: operators: the same-team duplicate of match N is granted …`; the CloseRoom line's template part and phase
name with generated profiles, and `in N summaries`; `[watchdog] back from the background after N s`; `[mirror] the folder
was gone: recreated …`; `admin: settings.json was saved by the game …`; `unobserved task fault: the game's store purchase
…`; the status line's `failed store purchases: N` and the emotes part's subscription counts.

**Tests:** `BotEmoteHookTests`: the player's World subscribed from the host when no client BT_Root ever ticks (two misses,
then found at +2 s; one line; once; the GS World never taken; raw events with their reasons; removed at the end and made
again for the next match), "never" without a World, per-trigger counts that add up over 900 s of a lively match (won = sent
+ suppressed + queued), the player's deaths and the cost part; the match-line regex; the tick test's call counters (still
no allocation). `BotPersonaHookTests`: `OnRespawn hook calls 1; bot lives 8` and the cost part. `BotMercHookTests`: bare and
full component names (and longer names that only end with the letters), the grant line before the match line, the cost
part. `BotLoadoutHookTests`: the template part with generated profiles, `in 2 summaries` and `once`. `WatchdogHitchTests`:
1.5 s with only `Interrupted` set and no work item is no STALL, one "back from the background" notice, a real block
afterwards still a STALL. `DiagnosticsTests`: the mirror recreated three times (the log copy and an exception copy back each
time), then off at the 4th with the reason; a failed and a cancelled purchase are lines and a count, a mix is a report.
`SettingsApiTests`: the game's own saves (before and after the page loaded) are no conflict, no `.bak`, no WARN, the game's
value kept; an outside edit still 409. All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1
MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`, `/tmp/mcvs-embed-tests` removed between runs:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1709 | 1693 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1683 (201 / 362 / 1120) | 1680 (199 / 362 / 1119) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `4194b6d` and parts 1 and 2: 13 tests that need the Android data
pack, 2 real-client end-to-end tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`,
`TheDepotNamesAreTheRealOnes`; the PC install's data view). No IL change in part 3 (no patch changed: fingerprints, the
hooksMissing latch, ILVerify and the real-assembly tests are not affected); the three builds pass with no error.

**Device checklist (part 3), in this order:**
1. *The emote probe first.* Settings › Developer (open it) › "Bot emote test" on, Save, restart the game, one bot match. Watch the first enemy bot at its
   first spawn (the wave) and at its first kill of you (the laugh). Send the `bots: emotes: the player's World is
   subscribed …` line, the `bots: emote probe match N` lines and the `bots: emotes match N` line: `seen hook` should say
   `subscribed`, and `client emote events` should be about `broadcast on the GS` for enemy emotes (ally team-only emotes
   reach only you). Tell us what you saw and heard.
2. *2-3 bot matches in one start on the same map,* the probe off: the `cost:` parts of the persona results, emotes and
   operators lines, the per-minute `[status]` frame windows and the CPU caps, `per trigger …` and `player deaths …`.
3. *An A/B for the frame times:* one match with Dynamic bots off (Settings › Gameplay), one with it on, same map, close in
   time (the phone's temperature and caps matter: note them from the status lines). Compare the frame windows.
4. *The new page in the game's landscape window:* open it from the game after changing something on the game's own
   PERFORMANCE page; Save on the page must not ask about an edited file. Then Glass against Frosted (System › This page):
   does scrolling and switching tabs feel the same?
5. If you go to the background and come back: `[watchdog] back from the background after N s`, no STALL.

**Open (part 3):** nothing of it is tried on a device or on Windows. Why the build-36 subscription counted nothing is not
known (the new lines will tell). The cause of the slower combat frames is not known; the cost counters measure only our
own hooks, not what the bots' different behaviour costs the game (the A/B does). Not done from the report's list: marks
inside the bot spawn's "rest of CreateBotWithProfile" and the profile FinishCreate, the CRM changer reloads, a cheaper
summary, the save body's encode, the GPU frequency, splitting the persona's "tables" by caller, and a server purchase
endpoint (not wanted: the game handles the failure).

### Review fixes (after part 3)

Two reviews of the three build-37 commits (`fda6378`, `cfef5a4`, `5303a2d`): one of correctness (no blocking bug, one
risk, four nits), one of the page (one small bug, four risks, docs and polish). Each finding was checked against the code;
all were taken except where said.

**Correctness review.**
1. *Stale fingerprints after a page save (risk; fixed).* The stamps remembered from the game's own settings saves (part 3's
   fix for the false 409) were never forgotten, so a page loaded before a game save could still save after another page
   session (a PC browser through the console's ticket, or the page reopened) and silently overwrite its values; the same
   with a page loaded before a Repair. `SettingsApi` now drops them whenever it writes the file itself (a Save, forced or
   not, or a Repair): only fingerprints made stale by in-process saves since the module's last write pass. Tests
   (`SettingsApiTests`): page A loads, the game saves, page B saves: A's fingerprint is a 409 `file_changed`, B's own
   value is kept and no `.bak` is made; after a Repair the old fingerprint is a 409 and the new one saves.
2. *The preset toast said "Rewards pace" for any preset master (nit; fixed).* It uses the master's label (smoke check).
3. *A master's apply badge was the slowest of all its members (nit; fixed in the page).* While a master stages edits the
   badge shows the slowest of the members it actually stages; without edits the server's badge (the slowest of all). No
   master today mixes live and restart members, so nothing changes on screen yet; not separately tested.
4. *The PC kit's `status` and `--help` did not name the build (nit; fixed).* Both now start with
   `MCVS Encore build 37 - PC kit`, `status` also without an install or a game folder (the menu already did). The
   `installed by:` line keeps the manifest's own words (`McvsOffline.PcKit build 37 (server build 37)`). Tests
   (`KitCommandTests`): the usage's first line, `status` with and without a game folder.
5. *A slow bot's line could not name the generated profile (nit; fixed).* The flag came only from the room's end, so a
   `bots: CloseRoom N, bot K took …` line written during the room fell back to "the profile template call (no read
   seen …)". The host now asks `botloadout` (`BotLoadoutHooks.RoomGenerated`, which does not take the room's part) before
   it writes such a line. Test (`BotLoadoutHookTests.ASlowBotsLineNamesTheGeneratedProfile`): the bot's line names the
   generated profile and the room line still carries `profile: generated`. Host code only, no IL change.

**Page review.**
1. *The settings tabs stayed live in repair mode (bug; fixed).* With a broken settings.json the header tabs, the phone strip
   and the sidebar's tabs are hidden (`body.repair`), the title (`#ptitle`, the landscape header's `#hscreen`) says
   Settings, and a tab reached anyway (a "Fine-tune" link) keeps the panel and selects nothing. Smoke run 4 checks the
   class, a tap on a tab, the title, and the class gone after the repair; Playwright at 800×330, 390×844 and 1280×800:
   no tab bar visible.
2. *A master that needs one that is off showed its switch on (risk; fixed).* Special Events with Live events off now reads
   `aria-checked="false"`, disabled, "Off because Live events is off"; its stored value is not touched. The smoke fixture
   gained Special Events (`requires: liveEvents`) and checks both directions.
3. *On short screens the bars covered too much (risk; partly fixed, documented).* When the header and the Save bar cover more
   than 35 % of the height, the bars get tight: a one-line Save bar of 44 px and 4 px margins (`body.tight`, measured by
   the script, undone once the loose bars fit or the Save bar goes). Measured with an edit pending: 640×254 covered
   102 px (40 %, 152 px of content) instead of 112 px (44 %); 640×286 36 %; 800×330 is not tight (34 %). The guidance's
   rule (bars over 35 % go into the page flow) is not followed further: the pane is a fixed scroller, and a Save bar in
   the flow would sit at the end of a long tab; the content's padding still follows the bars (settings-page.md §2.1).
4. *The import file's Check result appeared off-screen (risk; fixed).* After Check (and after its error) the pane scrolls
   `#import-parts` and the summary under the header. Playwright at 640×254 and 800×330: the result's top at 62 px.
5. *The desktop sidebar broke the glass rules (PC only; fixed).* Under a dialog it loses its blur like the other bars, and
   it has its own thicker tint (.86 light and dark; opaque with reduced transparency). Playwright 1280×800: `blur(20px)`,
   `rgba(248,250,255,.86)`; with a dialog open `none`, `rgb(246,248,253)`.
6. *The restart pill's wording in the docs (fixed).* STATUS, PLAYER-SETUP and settings-page.md say "Restart · N" ("Restart
   needed · N" only on a desktop of at least 900 × 501).
7. *Motion's first choice read "Auto" (fixed in the page).* It reads "Automatic", as decided and documented (smoke check).
8. *Old screen names in the docs (fixed).* PLAYER-SETUP's "Status says" and settings-page.md §11's C4, C6, C12 and C19 now
   name Home › Details and More › Actions.
9. *Logs › Share kept the tint on Build the zip (fixed).* Once the zip exists the tint moves to Share (or Save to
   Downloads when the host cannot share); smoke checks before and after.
10. *View mode showed a dangling separator (fixed).* No separator before an empty platform or build (smoke run 3); the
    header reads "View only · build –".
11. *The phone header dropped the build with the restart pill (fixed).* Under 480 px of width the pill now hides only the
    platform: "MCVS Encore / Connected · build N" with "Restart · N" (Playwright 390×844).
12. *Small touch targets (partly fixed).* The banners' × is 44×44. The rail's items stay 34 px under 300 px of height: five
    44 px items do not fit the rail's 182 px on a 254 px WebView without scrolling it, and 34 px is above WCAG 2.2's 24 px
    minimum (documented in settings-page.md §2.1; still open for a device look).

**Tests.** `SettingsApiTests` +2, `BotLoadoutHookTests` +1, `KitCommandTests` and page-smoke.js extended (repair tabs and
title, the dependent master, the preset toast, the Motion label, the logs tint, the view-mode separator). All four suites in
the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 MCVS_REQUIRE_NODE=1`, `/tmp/mcvs-embed-tests`
removed between runs:

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1711 | 1695 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1684 (201 / 362 / 1121) | 1681 (199 / 362 / 1120) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `4194b6d`: 13 need the Android data pack, 2 real-client
end-to-end tests, `RealPcDataPackDecodes`; `TheDepotTopLevelIsTheRealInstalls`, `RealPcGameLoadTests`,
`TheDepotNamesAreTheRealOnes`; the PC install's data view). The three builds pass with no error. No IL change (the slow-bot
fix is host code), so fingerprints, the hooksMissing latch, ILVerify and the real-assembly tests are not affected. The
page is 243,618 bytes (limit 262,144), parses as ES5, and was looked at with Playwright at 800×330, 640×254, 640×286 and
390×844 (light and dark) and 1280×800 against the smoke harness's fixture API: no page error (the one console 401 is the
fixture's, also on `5303a2d`).

**Device checklist (review fixes).** With the page in the game's landscape window: with an edit pending on a 254-286 px
WebView, the Save bar is one line and the content still scrolls clear of it; Settings › Progress with Live events off:
Special Events reads off and dimmed; a broken settings.json (edit it by hand) shows no tabs; Saves › Import › a file ›
Check shows its result. On the PC: `McvsOffline.PcKit.exe status` starts with `MCVS Encore build 37 - PC kit`.

**Not done or not verified.** Nothing tried on a device. The tight bars still cover 36-40 % at 254-286 px with an edit
pending; text zoom on a real WebView not tried. The master apply badge's mixed case has no master to show it yet.
`prefers-reduced-transparency` for the sidebar is read from the CSS only (Playwright cannot emulate it).

### Build 37 as a whole

**What it is.** Part 1: the build number is the version ("MCVS Encore build 37" wherever a person reads it, "37" in machine
fields, no "dev"; old labels still read) and the server's layout for the redesigned settings page. Part 2: the page itself,
"Liquid glass, redesigned". Part 3: the build-36 log's fixes and the per-match cost of the bot work.

**Defaults.** No changed default. New keys: `admin.appearance` (glass) and `admin.motion` (auto), both part 1. Every
build-36 bot setting keeps its default (`distinctOperators`, `avoidPlayerOperator`, `duplicateOperatorChance` 0.02,
`dataDiagnostics` true, `personalities`, `personalityJitter` 0.15, `bodyguard` false, `emotes` normal, `emoteProbe` false,
`generatedProfile`, `loadoutVariety`, `weaponVariety` false, `cheapUnlock`); in the new page Dynamic bots drives them.

**No IL change in build 37.** The patch set, the fingerprints, ILVerify and the real-assembly tests are those of build 36.
The assembly versions are unchanged (Directory.Build.props 0.1.0; the PC server DLL 0.0.0.0, which the patched PC game
DLLs reference).

**Checks.** The three builds (the solution, the embedded DLL against `MCVS_REFS`, the PC server DLL against
`MCVS_PC_REFS`) pass with no error; after the review fixes the four suites give (only the 20 environmental failures):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1711 | 1695 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1684 (201 / 362 / 1121) | 1681 (199 / 362 / 1120) | 3 |
| PcKit | 66 | 66 | 0 |
| PcSpike | 62 | 61 | 1 |


**Checks (APK, PC kit, PC end to end):** after a `--no-incremental` rebuild of the solution, the embedded and PC server DLLs,
the patcher and the PC kit (0 errors):
- APK: `mcvs-offline-build37.apk`, sha256 `f87f9b1144d884dcc9390b5b3d45b61e68a32169099d593622817808af7ba8ce`, from the
  original 1.17.32 APK with the default patches (no IL change since build 36). Same key as builds 22-36 (certificate SHA-256
  `fc0db84e…7357d16`), so it installs over build 36 and keeps the saves; apksigner verify OK. A second build gives the same
  bytes.
- PC kit: `McvsOffline.PcKit-build37.zip` (sha256 `47c3403c7797e591ff076b06708917d16bdca933de67e87d9afa614a0557fa76`), the
  exe inside `0472cb53b657a512a2e0445345b5c3c8e49bf8057f3594d52d6df14876e59929`, the PC server DLL
  `6e62063f751f2feabc15e33da613fee28870ac548c8f686e8a1593afadfa84bf`. Two publishes give the same bytes.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` (first line "MCVS Encore build 37 - PC kit", `installed, current`, "installed by: McvsOffline.PcKit build 37
  (server build 37)", the same 28 patches as build 36). ILVerify of the six patched DLLs against their originals: the same
  findings before and after on all six (an empty diff). `install --force` writes the same bytes (only `install.json`'s time and
  the kit log change); `uninstall` leaves the folder identical to the original. Not run on Windows.
- Cosmetic, open: `status` with `--game` prints the "game folder:" line twice.

**Device checklist (build 37 as a whole).** Part 3's list above, in that order (the emote probe first; 2-3 matches on one
map; the A/B with Dynamic bots off; the page in the game's landscape window after a PERFORMANCE change; Glass against
Frosted), then part 2's list (the page's layouts, master switches, Back, Saves and Logs), the review fixes' list, and part
1's (the version text on the page, in the logs and on the PC kit).

**Open.** Nothing of build 37 is tried on a phone or on Windows. Not run on Windows. Open from part 2: the blur's cost in the game's WebView,
the 200 % text check, the 34 px rail items at 254 px, the tight bars still covering 36-40 % of a 254-286 px WebView with an
edit pending. Open from part 3: the cause of the slower combat frames, why the
build-36 seen counter stayed 0, the report's items listed under part 3's "Open".

## Build 36 (1.6.0, December 2026): bots that play different operators, and one-time bot data diagnostics (part 1, patch `botmercs`); bot personalities (part 2, patch `botpersona`); bot emotes and taunts (part 3, patch `botemotes`); generated bot profiles (part 4, patch `botloadout`)

On `wip/b36` (`McvsVersion.Build` is `36`; it starts from `wip/b35` = build 35 at `a6c180d`, open as PR #25, stacked on #24 and
#23). Build 36 is planned in four parts (agreed with the owner; the plan and its two reviews are kept outside the repository):
(1) every bot a different operator, with a rare same-team duplicate, and one-time diagnostics of the data the later parts need,
(2) personalities, (3) emotes, (4) generated bot profiles instead of a copy of the player's. This section covers all four parts.
Nothing here is tried on a phone or on Windows yet; no effect on how the bots feel is claimed before a device log.

### Part 1: every bot prefers an operator no other player uses (patch `botmercs`), and the `bots: data` line

**What the game does (decompiled Game.dll of the APK 1.17.32 and of Steam 1.17.30, read in a scratch folder; the three changed
methods and `BT_Root.RefreshMercIdChoice` are the same IL on both builds, fingerprints equal).**

- `AiUtils.GetAllowedBotMercs(player)` builds a bot's choices: the AI database's `AllowedBots` rows, kept when the bot's profile
  has the merc unlocked and displayed, then the arena's `RestrictedAgents`, then (only when duplicates are not allowed, which is
  not the default) without the teammates' mercs; shuffled. One `ret`.
- The real pick is the bot's first `BT_Root.RefreshMercIdChoice` in PreBattle (`LastRefreshMercIdChoiceTime == -1000`), before
  its first spawn: `findFirstGoodMercId` takes the first merc of that array whose class is not full in the team (for a class
  other than the "present class", which the game passes as the merc id, it needs `composition + 1 < 3`). Later re-picks happen
  only when `SelectedMercIsUnbalanced` says the bot's class is held by 3 or more teammates, or its MercId is 0. The refresh
  runs every 2-5 s while the bot is dead, waiting to respawn, or in PreBattle (also with a live character there).
  `SelectedMercIsUnbalanced` is asked before `GetAllowedBotMercs` in the same call, and is skipped on the first refresh.
- Nothing kept two bots, or a bot and the player, from the same operator.
- When a character dies its merc goes on a cooldown (`PlayerComponent.AgentSelectCooldown`, 30 s by default, data may change
  it), and `SpawnCharacter` swaps a requested merc on cooldown for `FindNextAvailableMercId()` (the profile's displayed mercs
  ordered by Xp, the first one not on cooldown) when `multiplayer.IsOffline` is false, which it is on the headless GS World.
  Every bot has the same order there (a copy of the player's profile), so after their first deaths the bots would converge on
  the player's highest-Xp mercs.
- What a player actually plays: `ConfirmedMercId` is set at a spawn and set to 0 when its character dies (on the GS);
  `MercId` is a bot's pending pick; the player's pick while alive goes to `PreselectedMercId` (its next spawn).
- Bots are in `MultiplayerComponent.ActivePlayers` from their creation (`IsActive` is `IsAI` without a connection on the
  server), so even the team-blind pick at `InitBotPlayer` (in `CloseRoom`'s loop; the bot has no team yet) can avoid the
  earlier bots.

**The change.** New default patch `botmercs` (Game.dll, Android and PC, `patcher/Patches/BotMercsPatch.cs`; host
`hosts/embedded/BotMercHooks.cs`). Three stack-neutral sites, each `ldarg.0; call Game.McvsBotMercs.X` before a `ret` (the
method's result in, a result of the same type out), with one `hooksMissing` latch over three [NoInlining] forwarders
(without the server DLL, or after a failing call, the game's result):

1. **M1, `AiUtils.GetAllowedBotMercs`** (`Order(int[], PlayerComponent)` → `BotMercHooks.BotMercsOrder`): the host re-orders
   the game's array in place, a permutation that never adds or removes an id (the IL keeps the game's array unless the answer
   is an int[] of the same length). The order (`BotMercHooks.Arrange`, a stable sort, so equal mercs keep the game's shuffle):
   the bot's match duplicate first (below), then its own merc when no other player uses it (no re-pick churn), the mercs no one
   uses, the ones used only by the other team (least used first), the ones used in its own team (least used first), and its own
   mercs on cooldown last. "Used" counts `ConfirmedMercId` and the pending pick (`PreselectedMercId` for the player, `MercId`
   for a bot) of every other active player. The game's filters, its class cap and its three callers (InitBotPlayer, the
   refresh, the DuplicateMerc retry) are unchanged.
2. **M2, `BT_Root.SelectedMercIsUnbalanced`** (`Clash(bool, BT_Root)` → `BotMercsClash`): the game's true stays true. Otherwise
   true only when the bot is dead (`BB.Character == null || IsDead`; never while it plays: PreBattle and the respawn wait run the
   same branch with a live character), at most once per death (the character and its `RespawnCount`), and only when its merc
   clashes (another player uses it beyond the duplicate budget, or it is on its own cooldown) and a different merc that does
   not clash ranks better (`WantsRepick`, against the pool M1 last saw for that bot). The player switching to a bot's operator
   therefore makes that bot change at its next death.
3. **M3, `PlayerComponent.FindNextAvailableMercId`** (`Next(int, PlayerComponent)` → `BotMercsNext`): for a bot, the first merc
   of M1's order that is not on its cooldown, when it ranks better than the game's next merc by Xp; the player's call is the
   game's.

Why both M2 and M3 cover the cooldown swap (the code): at a death `OnCharacterUnspawned` restarts the bot's respawn countdown
(`respawnCountdown = TimeBeforeRespawning`, 7 s by default) and `OnPlayerCharacterDeath` puts the merc on cooldown; the
refresh fires when `seconds - LastRefreshMercIdChoiceTime > intervalToChangeMerc` (2-5 s) and runs before the spawn test in
the same tick. With a respawn delay above 5 s the refresh, and M2's re-pick, always come before the spawn request, so the swap
never happens. But the difficulty row writes `TimeBeforeRespawning` (`ApplyBotDifficulty`, column `TimeToRespawn`, data we
cannot see), so M3 routes the swap when a shorter delay lets it through; the operators line counts both.

The budgeted duplicate: `embedded.bots.duplicateOperatorChance` (0.02 per bot by default). Each bot draws once per match, at
its first ordering where it has a team and a bot of its team holds a merc of its pool (memoized; before that it stays
undecided); the first success takes the match's one duplicate (`DecideDuplicate`) and its target (the first such merc in the
game's shuffle) goes first for that bot from then on. Its use of that merc is invisible to the others (so neither bot is
pushed away; M2 exempts it while the player does not use that merc: review fix, see "Review fixes (after part 4)"). A merc the
player plays (on either team, since the review fixes) is never a duplicate target. The game's class cap can still refuse it, so the
realized rate is lower than the chance and is reported: in 10,000 simulated matches (4 classes over 21 mercs, the class cap
modelled as above) 13.4 % of matches drew a duplicate (1-0.98^7 = 13.2 %) and 5.0 % realized one (the class ids are data, so
the device line decides).

**How the host reads the game.** The game's trimmed mscorlib on Android has `Type.MakeGenericType`,
`MethodInfo.MakeGenericMethod` and `GetGenericArguments` only as throwing stubs (`EmbeddedDllResolutionTests` found them in a
first version), so no delegate over the game's own types can be made in the host. The patch therefore also emits 16 typed
accessors into `Game.McvsBotMercs` (`public static int MercId(object p) => ((PlayerComponent)p).MercId` and the like:
`Component.World`, `SceneExtentions.IsServer`, `MultiplayerExtension.GetMultiplayer`, `ActivePlayers`, `Squad`, `IsAI`, the
three merc ids, `IsMercInCooldown`, `BT_Root.BB`, `BB.Player`, `BB.Character`, `IsDead`, `RespawnCount`,
`AiUtils.GetAllowedBotMercs`), which the host binds once per process with `Delegate.CreateDelegate` over `Func<object, ...>`.
No reflection, LINQ or allocation of ours per call (`TheOrderAllocatesNothingPerCall`); the game's own `ActivePlayers`
enumerator is the only allocation. A missing accessor makes every hook the game's (one `bots: operators: the game's members
were not found ... (patch 'botmercs' inert)` line). Per-bot state is in a `ConditionalWeakTable` keyed by the bot's
PlayerComponent; the match is its GS World (a `WeakReference`), closed at the match clock's period change or when a new GS
World appears. Off the GS World (`IsServer` false) every hook returns the game's result. The hooks change only which merc a
bot asks for; nothing is saved or sent to the server (no profile is touched).

**The one-time data line** (settings `embedded.bots.dataDiagnostics`, default true; plain reflection, each part on its own,
timed): at the first M1 call of a start for a bot with a team outside `CloseRoom`'s loop (the PreBattle re-pick; the
`botspawn` room check and the bot's `Squad`), one line: the bot's pool size, the AI database's `AllowedBots` rows (and how many
allowed), `BotDifficulty` rows, columns and `TimeToRespawn` range, `PVPBots` steps (MMR:difficulty), the bot profile's merc
entries, unlocked and displayed counts, `AgentSelectCooldown`, `IsOffline` on the GS World, the bot's `TimeBeforeRespawning`,
the `LoadExcel` table's name and columns (`PropertyTableComponent.table` of the bot's blackboard), and `DefaultProfile.tx`
(`TObject.FromFile`, the TemplateManager's cached template, which the game itself uses for bots without a human): node count,
compact JSON length, whether a node declares a base, and the component nodes with their types (profile, League, Divisions and
Gears yes/no). Its time is in the line. The operators line also counts, per match, the bot characters seen dead whose children
carry a `CharacterEmoteComponent` (what the HUD looks for), for part 3.

- **Settings** (both platforms, applied at the next start; the host writes them into settings.json and logs `settings
  embedded.bots.distinctOperators true, embedded.bots.avoidPlayerOperator true, embedded.bots.duplicateOperatorChance 0.02,
  embedded.bots.dataDiagnostics true (...)` at every start): Settings › Gameplay "Bots play different operators"
  (`embedded.bots.distinctOperators`, true; false = the game's order, the operators line is still written), "Bots avoid your
  operator" (`embedded.bots.avoidPlayerOperator`, true), "Chance of a repeated operator in a team"
  (`embedded.bots.duplicateOperatorChance`, 0.02, 0 to 1), after "Faster bot spawn"; Settings › Diagnostics "Bot data line in
  the log" (`embedded.bots.dataDiagnostics`, true).
- **Log lines** (`[game]`, bootstrap.log): one per match, `bots: operators match N: Arc [4, 9, player merc 12, 17], Korp [2, 5,
  8, 21]; distinct 7/7 bots (an operator no other player plays); same-team duplicates 0 bots (chance 0.02 per bot, granted
  0); realized so far 1 of 3 matches (33.3 %); pool 21 (the game's allowed mercs per bot); re-picks while dead: clash 1,
  cooldown 0; cooldown swaps 0 (routed 0); orderings 23; CharacterEmoteComponent on 5 of 5 bot characters seen;
  embedded.bots.distinctOperators true (patch 'botmercs')` (made-up numbers; merc ids and team names only, the player's merc
  labelled `player merc`; the latest look at the match's players; at most 200 per process); once per start `bots: data (once
  per start, at the first bot's operator choice in PreBattle): ...` (a part that cannot be read says `not read
  (<exception>)`); the status line part `bot operators: 3 matches ended, all bots distinct in 3, same-team duplicates in 0
  (granted 0), re-picks while dead 1 (clash 1, cooldown 0), cooldown swaps 0 (routed 0); embedded.bots.distinctOperators true,
  ...` (`no bot match yet (or no 'botmercs' patch)` before the first); `[embedded] patch witnesses: ..., botmercs yes`.
- **PC.** Game.dll is already redirected, so the install still writes six game DLLs; the PC plan has 25 patches, `botmercs` last.

**Evidence (tests).** `RealBotMercsPatchTests` (real assemblies, both builds): the fingerprints of the three methods and of
`RefreshMercIdChoice`; the exact IL (each changed body is the shipped one plus `ldarg.0; call McvsBotMercs.X` before each ret,
branches and handlers kept; the helper's forwarders, latch and 16 accessors); an already patched Game.dll, a server without
each hook and the Steam file on Android are refused; both default sets end with it (25 on PC); ILVerify on Android (the three
methods verify before and after, `Methods verified: 3`; the whole Game.dll has its 237 shipped findings before and after, none
in a changed method or the helper) and on PC (`Methods verified: 3`; 1 shipped finding before and after); the helpers executed
on net8 with the real `BotMercHooks` and without the server DLL (the game's results, the latch set); the reflection contract on
both builds: the host and the patch name the same accessors, the host binds all 16 on the patched real Game.dll, a wrong
object is an InvalidCastException, and every member the data line reads exists with its type. `BotMercHookTests`: the order is
a permutation for 2,000 random inputs, never empty, its ranks, the short pool, seven bots picking in turn get eight distinct
operators with the player's (500 rounds), the duplicate decided once and at most once per match, the 10,000-match rate above,
`WantsRepick` (a better non-clashing merc only, the duplicate exempt, cooldowns), and on look-alike game objects (the same
names; the patch's accessors as C#): the array re-ordered in place, a simulated PreBattle where the bots re-pick in turn (all
distinct, the player's merc avoided, a second round keeps every bot: no churn), the switch off, the client World and missing
arguments give the game's result, a dead bot clashes once per death and never while alive, a cooldown merc re-picked while
dead and the game's swap routed (`cooldown swaps 2 (routed 1)`), the duplicate exempt for both bots and counted once, one
operators line per match and its limit, the data line once outside the spawn room with what it could not read, missing members
logged once, the settings clamped, no allocation. `EmbeddedDllResolutionTests`: no stub or missing member in the embedded DLL.
`AndroidOutputUnchangedTests` pins build 36's Game.dll (every other file is build 35's; the older pins leave `botmercs` out);
the patch lists (`PatchTests`, `ZipAndSigningTests`, `PatchPlanTests`, `RemovedPatchTests`, `PcBuild20UpgradeTests`,
`RealFpsLimitPatchTests`, `RealFastSavePatchTests`, `RealBotSpawnPatchTests`, `RealGameTests`' note counts);
`PcHookContractTests` (the three hooks in the stand-in and the real PC server); `GamePatchProbeTests` (the witness);
`SettingsSchemaTests`/`SettingsSchemaPlatformTests` (the four keys, both platforms); `EmbeddedHostTests` and
`PcHostWiringTests` (the keys written, the settings line, the status part, the wiring).

**Tests (part 1).** Tests 1674 (1658 passed), Embed 1588 (1585 passed), PcKit 64 (all passed), PcSpike 62 (61 passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built with no error. The 20 failures are the known environmental ones (as on build 35's `a6c180d`): 13 need the Android data pack, 2 real-client end-to-end tests fall back to the synthetic dump, and 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). The Embed suite ran in three foreground runs (Patcher.Pc 195, the other Patcher tests 333, the rest 1060). ILVerify ran (not skipped): `botmercs`' `Methods verified: 3` on Android (237 shipped findings before and after) and on PC (1 before and after), the whole default sets in `RealPcPatchTests`, and PcSpike's `MarkerPatchTests` (11/11). No APK or PC kit was built for this part, and no PC end to end was run.

**Defaults after this part:** build 35's, plus `embedded.bots.distinctOperators` true, `embedded.bots.avoidPlayerOperator` true,
`embedded.bots.duplicateOperatorChance` 0.02, `embedded.bots.dataDiagnostics` true and `botmercs` in the default patch sets
of the APK and of the PC install (25 patches on PC).

**Not checked:** on a phone or on Windows (the game was not run): that the bots' operators differ in a real match, the real
pool size (`AllowedBots` and the class ids are data), how often the class cap refuses the duplicate, whether the respawn delay
lets the game's cooldown swap through (the data line's `TimeToRespawn` and the operators line's `cooldown swaps` will say),
and whether `PlayerMercIdChangedEvent` updates the class composition for bots (not visible in the code; it only affects the
game's own class cap).

**Checklist (S22, part 1):** one session with the default settings, 3-5 bot matches: each match ends with one `bots: operators
match N` line: `distinct 7/7` in most matches, `player merc` on your team's list, `same-team duplicates` at most 2 bots
(granted 1) and rarely; watch the bots' operators across the matches (all different, yours not among them; a bot whose
operator you switch to changes at its next death). One `bots: data` line per start (send it whole: parts 2 to 4 depend on
`AllowedBots`, `TimeToRespawn`, `PVPBots`, the `LoadExcel` columns and DefaultProfile.tx's components, Gears in particular,
and its node count) and the `[embedded] patch witnesses: ..., botmercs yes` line. Optionally one match with "Bots play
different operators" off (restart) for the A/B: its operators line says `false: the game's own order`.

**Open (part 1):** the data line's answers (parts 2-4 wait on them); a `PcInstaller.Witnesses` entry for the later patches
(as build 35); parts 2 to 4.

### Part 2: bot personalities (patch `botpersona`)

**What the game does (decompiled Game.dll of the APK 1.17.32 and of Steam 1.17.30; the IL of the four changed methods was read
on both builds).**

- The only per-bot AI input is one `BotDifficulty` row: `BlackBoardComponent.ApplyBotDifficulty(difficulty, changeMercTier)`
  (5 `ret`s: three early returns, and the end) writes the three aim keys (`ImprecisionRatio`, `AdditiveError`, `RotationSpeed`,
  keep-on-respawn floats), `ZoomWhenShooting`, the headshot strategy, `CanUseAbility`, the cover on reload and heal,
  `BT_Root.TimeBeforeRespawning`, and only when the table has the column: `TargetStrategy`, `StrafeDelay` and `ModTier`. It runs
  at `InitBotPlayer` (from the bot's MMR) and again for an all-bot team in `GameServerComponent.BalanceTeams` when the other team
  averages `TerminatorThreshold` (2400) MMR or more ("Terminator": the top row). The other caller (`MultiplayerComponent` near
  1538) turns a leaving human into a bot.
- `BlackBoardComponent.LoadExcel()` (one `ret`) writes every column of the blackboard's table as a keep-on-respawn float. It runs
  from `LoadCharacterComponents` (a new character, and once at the BB's creation, before the bot has a team), from
  `OnMercLevelChanged` and from `OnTableRefreshed` (a table reload).
- A respawn on the same merc reuses the character (`CharacterComponent.Respawn`): it raises `Respawned`, and the BB's handler
  `OnRespawn` runs `ClearForRespawn`, which drops every blackboard key that is not keep-on-respawn. A new character goes through
  `LoadCharacterComponents`.
- Every bot starts as `FirstCaptureZoneThenHunt` (enum value 4). The enum is `Undefined 0, Hunter 1, FollowHuman 2,
  CaptureZone 3, FirstCaptureZoneThenHunt 4`; `SetBehavior(string)` maps "CaptureZone" 3, "FollowHuman" 2, "Hunter" 1,
  "CaptureZoneThenHunt" 4 and anything else (also "FirstCaptureZoneThenHunt") to 0 (read in its IL on both builds; the Android
  C# decompile of that method is empty, a decompiler artefact). A sniper is forced to Hunter when its behaviour is a zone one,
  and `FirstCaptureZoneThenHunt` hunts when its team holds an uncontested zone (or there is none) and captures otherwise;
  `Hunter` never captures.
- `BT_Root.OnUpdate` runs every frame on the GS World for every bot, and once on the client World before it disables itself.

**The change.** New default patch `botpersona` (Game.dll, Android and PC, `patcher/Patches/BotPersonaPatch.cs`; host
`hosts/embedded/BotPersonaHooks.cs`). Four methods change, each with stack-neutral calls into `Game.McvsBotPersona` (one
`hooksMissing` latch over four [NoInlining] forwarders; without the server DLL, or after a failing call, the game runs as
shipped):

1. `ApplyBotDifficulty`: `ldarg.0; ldc.i4.1; call Before(object, int)` as the first instructions, and `ldarg.0; ldc.i4.1;
   ldarg.1; call After(object, int, int)` before each of the 5 `ret`s.
2. `LoadExcel`: the same pair with site 2 (`ldc.i4.2`, and 0 as the value).
3. `OnRespawn`: `ldarg.0; ldc.i4.3; ldc.i4.0; call After` before its `ret` (after `ClearForRespawn`).
4. `BT_Root.OnUpdate`: `ldarg.0; call Tick(object)` as the first instructions.

How the base is kept (no compounding): `Before` puts the base back into every knob the persona wrote; the game's method then
writes what it writes over the game's own values; `After` reads every knob again as the new base and re-applies the persona.
So a column the row does not have (`TargetStrategy`, `StrafeDelay`) keeps the value put back, the aim keys follow the new row,
and the live value is always base × factor × mood, recomputed. The first contact for a bot (the BB's first table load) reads
the class defaults and whatever the game set before. The difficulty row is recorded per bot. `ModTier`, `ZoomWhenShooting`,
the headshot strategy, `CanUseAbility` and the respawn delay are not persona knobs, so they stay exactly the game's.

The persona knobs: the position behaviour (the `PositionBehavior` setter, values 1, 3 or 4; 2 only for a Bodyguard; never 0),
`DangerWeightMultiplier`, `ThreatWeightMultiplier`, `ProximityWeightMultiplier`, `CanSprint`, `SprintMinDistanceFromClosestEnemy`,
`Awareness.PathFindingCourage`, `PanicHealDamageThresholdSec` (a moved value kept within 1-6 s, or within its data value when
that lies outside), `TargetChoiceStrategy`,
`StrafeCombatExperience` (never `CannotStrafe`), `StrafeDelay`, `StrafeReloadExperience`, `StrafeHealingExperience`,
`ProtectAllyIfDeadInLessThanXsec` (Bodyguard only), and the blackboard floats `CombatMoveSpeedCoef` (factor 0.9-1.0; when the
game never wrote the key its reader's default 1 is the base; since the review fixes no style sets it) and the three aim keys, written with
`SetFloatValueKeepOnRespawn` (so `ClearForRespawn` keeps them).

When it applies: after every `ApplyBotDifficulty` and `LoadExcel` (all three callers) when the bot has a character, at every
reused character's respawn (`OnRespawn`), and from the tick when it sees a life it has not applied yet (a new character, or a
respawn count it has not seen). Re-applying is idempotent (tested over 10 rounds of respawns and table reloads).

The draw (once per match, `BotPersonaHooks.Draw`): when the first bot with a team (`Squad`) has a character, so after
`BalanceTeams` and its Terminator row, every AI player of `ActivePlayers` with a team gets a persona. Play styles are drawn
without replacement inside each team (weights: Steady 1, Rusher 1, Objective 1.2, Marksman 1, Survivor 0.8, Flanker 0.9, Hot-head
0.8; Bodyguard 0.25 only in the player's team and only with `embedded.bots.bodyguard`, at most one), temperaments (Stoic 30 %,
Friendly, Joker, Hype, Trash-talker; for part 3) with replacement, a 15 % "quirk" that takes a style's second choice of target
or strafe style, and every factor the style sets times U(1 - jitter, 1 + jitter) (`embedded.bots.personalityJitter`, 0.15).
Aim: each bot gets a deviation d drawn in ±0.1 (a Hot-head +0.08), centred on its team (mean exactly 0) and scaled back into
±0.1 when needed; the two error keys × (1 - d), the rotation speed × (1 + d), so each aim key's team mean is exactly 1 and no
bot's aim moves more than 10 % from the row. A team of one bot gets d = 0. A bot that joins later (a player replaced by a bot)
gets a style its team does not use yet and d = 0. The match's seed is in the personas line.

The styles (factors on the base before jitter; a blank keeps the game's value):

| Style | Behaviour | Target | Other |
|---|---|---|---|
| Rusher | Hunter | closest | proximity 1.3, danger 0.7, courage 1.5, sprint distance 0.5, panic 0.67, no cover on reload, strafe by closest |
| Objective | CaptureZone (defends a held zone; falls through when there is none) | | threat 0.8, sprint on, strafe by main threat |
| Marksman | Hunter | most dangerous | proximity 0.7, danger 1.3, courage 0.7, cover on reload, strafe by main threat |
| Survivor | | most dangerous | danger 1.5, courage 0.6, panic 1.5, cover on reload and heal, strafe delay 0.7 |
| Flanker | Hunter | | threat 0.6, proximity 0.8, danger 1.3, courage 0.8, sprint distance 1.33, strafe by main threat |
| Hot-head | | closest | proximity 1.2, courage 1.3, no cover on reload or heal, aim +0.08 inside the zero sum |
| Steady | | | the game's settings (a control group) |
| Bodyguard (ally, off by default) | FollowHuman | protect | protect time 1.4 |

Since the review fixes (after part 4): the Target column, the cover settings and the strafe delay apply only to a bot no
difficulty row was applied to; once a row applied (`ApplyBotDifficulty` with a real difficulty that set the aim key) they stay
the row's. Neither the Rusher (1.0) nor the Marksman (0.97) sets the strafe speed any more, and the jitter never touches it.

Zone modes stay playable: at most one Hunter-behaviour bot per team of up to 7 bots (`HunterCap`); a sniper counts, since the
game forces it to Hunter; a Hunter style beyond the cap plays `CaptureZoneThenHunt` that life (the cap is re-checked at each
apply, and a dead bot keeps its slot until it applies again). With one Objective at most per team, most bots stay on the
game's `CaptureZoneThenHunt`. In a mode without zones every behaviour hunts, as before.

The mood (decided once per life, from the game's death count `PlayerMatchStats.nbDeaths` and kills `NbKills`; governed by
`embedded.bots.personalities`): cautious after 2 or more lives in a row without a kill (danger × 1.2, courage × 0.8), confident
after 3 or more kills in the last life (courage × 1.2), push when the bot's team is far behind (its score at most 60 % of the
other's, the other at 5 or more: a Hunter plays `CaptureZoneThenHunt` that life). It lasts for that life (the plan said 60 s;
a life is simpler and needs no timer). The results line counts the lives with each mood.

The tick (`BotPersonaTick`): its first call per `BT_Root` caches whether the root is on the GS World (a `ConditionalWeakTable`);
off the GS it returns after that one lookup. On the GS it samples the bot at most once per second (a `Stopwatch` timestamp):
the kills, a death, and a life not applied yet. No reflection, LINQ or allocation per frame (`TheTickNotices...AllocatesNothingPerFrame`:
0 bytes over 40,000 calls). Part 3 will use this tick.

Never touched: health, damage, mod tier, `AiModPower`, elixir, `CanUseAbility`, `AiModulo`, the respawn delay, the headshot
strategy; nothing is saved or sent to the server (the knobs live on the GS World's bot components; `DisableSave` is unchanged).

How the host reads the game: as `botmercs`, the patch emits 55 typed accessors into `Game.McvsBotPersona` (getters and setters
of the knobs above, `World`, `IsServer`, `ActivePlayers`, `CurrentMatch`, `Squad`, `IsAI`, `BtRoot.BB`, the match stats, the
character's `IsDead`, `RespawnCount` and current weapon's `WeaponType`, the team scores, the capture event args) and the host
binds them once per process with `Delegate.CreateDelegate` over `Func`/`Action` of `object`, `int`, `float`, `bool` and `string`.
It also emits a static handler for `ZoneBasedMatchComponent.ZoneCapturedEvent` (an `EventHandler<ZoneCapturedEventArgs>` built in
IL, so no generic type is made at run time); the host subscribes it for the GS World's match at the draw when the match is
zone-based and unsubscribes it when the match ends. A capture counts for every bot among the zone's capturers whose team now
controls it. Per-bot state is weakly keyed by the blackboard; the match is its GS World (a `WeakReference`), closed at the match
clock's period change or when a new GS World appears; the World of an ended match is never reopened (its teardown). Off the GS
World every hook returns at once. A missing accessor makes every hook inert (one `bots: personas: the game's members were not
found (...)` line).

- **Settings** (both platforms, applied at the next start; written into settings.json; `settings embedded.bots.personalities
  true, embedded.bots.personalityJitter 0.15, embedded.bots.bodyguard false (each bot gets a play style and a temperament, its aim
  at the team's average; needs patch 'botpersona')` at every start; before the review fixes the end read "at the same average
  strength"): Settings › Gameplay "Bot personalities"
  (`embedded.bots.personalities`, true; false = every bot keeps the game's settings, no line), "How much bots of one style
  differ" (`embedded.bots.personalityJitter`, 0.15, 0 to 0.3), "A bodyguard bot in your team" (`embedded.bots.bodyguard`, false),
  after the operator keys.
- **Log lines** (`[game]`, bootstrap.log; style names, rows and counts only; at most 200 of each per process): at the draw,
  `bots: personas match 1: Arc (player's team) [Rusher/Stoic, Steady/Stoic, Objective/Stoic], Korp [Rusher/TrashTalker,
  Flanker/Joker, HotHead/Stoic, Survivor/Hype]; difficulty row Arc 2 (terminator no), Korp 9 (terminator yes); aim team mean
  (errors/rotation) Arc 1.00/1.00, Korp 1.00/1.00; Hunter cap 1 per team of up to 7 bots (snipers count); jitter 0.15;
  embedded.bots.bodyguard false; mood on (counts in the results line); seed 3636 (patch 'botpersona')` (from a test; "terminator
  yes" means every bot of that all-bot team got a second, identical row, which is BalanceTeams' signature: inferred, not read);
  at the match end, `bots: persona results match 2: Steady (1 bot) kills 3, deaths 4, captures 1; Rusher (2 bots) ...; mood
  lives: cautious 2, confident 1, push 0; persona applied after rows 9, tables 16, respawns 21 (patch 'botpersona'; captures
  count zone modes only)` (made-up numbers; a bot dead at the end counts that death); the status part `bot personas: 3 matches
  drawn (21 bots), applied after rows ..., tables ..., respawns ...; mood lives cautious ..., confident ..., push ...;
  embedded.bots.personalities true, ...` (`none drawn yet (or no 'botpersona' patch)` before the first);
  `[embedded] patch witnesses: ..., botmercs yes, botpersona yes`.
- **PC.** Game.dll is already redirected, so the install still writes six game DLLs; the PC plan has 26 patches, `botpersona`
  last. `BT_Root.OnUpdate` has a PC fingerprint of its own (only the source line number passed to `FireAndForgetTask` differs);
  the three blackboard methods are the same IL on both builds.

**Evidence (tests).** `RealBotPersonaPatchTests` (real assemblies, both builds): the four fingerprints; the exact IL (each
changed body is the shipped one plus exactly the calls above and their argument loads, nothing branching to the entry hooks or
past a ret hook; the helper's fields, forwarders, latch read first, capture handler and every accessor); an already patched
Game.dll, a server without each of the four hooks and the Steam file on Android are refused; both default sets end with it (26
on PC), and it applies together with `botmercs`; ILVerify on Android (`Methods verified: 4` before and after; the whole Game.dll
keeps its 237 shipped findings; the helper's 63 methods verify) and on PC (`Methods verified: 4`; 1 shipped finding before and
after; the helper's 63 methods verify); the helpers executed on net8 with the real `BotPersonaHooks` and without the server DLL
(no exception, the latch set); the reflection contract on both builds: the host and the patch name the same 55 accessors and
the same site numbers, the host binds all of them, a wrong object is an InvalidCastException, the enum names and values the host
writes (`AiPositionBehavior`, `TargetChoiceStrategyEnum`, `StrafeExperienceEnum`, the two cover enums, `WeaponCategory.Sniper` 4,
`Team.TeamA` 0 and `TeamB` 1), the four blackboard key names, `SetBehavior`'s string mapping read from its IL (above), and our
handler subscribed to and removed from a real `ControlPointMatchComponent`'s `ZoneCapturedEvent`. `BotPersonaHookTests` (a fake
game behind the same bindings): every persona of 3,000 random draws inside the guards; each aim key's team mean exactly 1 over
2,000 draws (a Hot-head above its team on average); styles distinct inside a team and the draw identical under a seed; no enemy
Bodyguard ever, at most one ally one and only with the switch; the Hunter cap over 20 rounds of spawns with random snipers; the
mood rules and `Compose` (cautious, confident, the absent strafe key, panic clamped); the persona drawn only when a bot with a
team has a character (after a Terminator row), the personas line, the live values equal to base × factor after 10 rounds of
respawns and table reloads; a row without the optional columns applied three times leaves the target and strafe delay alone and
the aim follows the new row × the same factor, a row with them makes them the base; nothing written off the GS World or with the
switch off; the tick applies a life the blackboard was not told about, reads the game at most once per second per bot and
allocates nothing per frame; the mood applied at the right respawns (the push behaviour); captures, kills and deaths per style
in the results line, the capture handler subscribed at the draw and removed at the match end, the ended match's World not
reopened. `EmbeddedDllResolutionTests`: no stub or missing member in the embedded DLL (the trimmed BCL has no `float.NaN`,
`int.MaxValue` or `long.MinValue` fields: constants instead). `AndroidOutputUnchangedTests` pins part 2's Game.dll
(`Build36Persona`; the older pins leave `botpersona` out); the patch lists (`PatchTests`, `ZipAndSigningTests`,
`PatchPlanTests`, `RemovedPatchTests`, `PcBuild20UpgradeTests`, `RealFpsLimitPatchTests`, `RealFastSavePatchTests`,
`RealBotSpawnPatchTests`, `RealBotMercsPatchTests`, `RealGameTests`' note counts: 132 and 137); `PcHookContractTests` (the four
hooks); `GamePatchProbeTests` (the witness); `SettingsSchemaTests`/`SettingsSchemaPlatformTests` (the three keys, both
platforms); `EmbeddedHostTests` and `PcHostWiringTests` (the keys written, the settings line, the status part, the clock).

**Tests (part 2).** Tests 1676 (1660 passed), Embed 1611 (1608 passed; three foreground runs: Patcher.Pc 196, the other Patcher tests 343, the rest 1072), PcKit 64 (all passed), PcSpike 62 (61 passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built with no error. The 20 failures are the known environmental ones (as on `a6c180d` and part 1): 13 need the Android data pack, 2 real-client end-to-end tests fall back to the synthetic dump, and 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). ILVerify ran (not skipped): `botpersona`'s `Methods verified: 4` on Android (237 shipped findings before and after) and on PC (1 before and after), the helper's 63 methods on both, and the whole default sets in `RealPcPatchTests`. No APK or PC kit was built for this part, and no PC end to end was run.

**Defaults after this part:** part 1's, plus `embedded.bots.personalities` true, `embedded.bots.personalityJitter` 0.15,
`embedded.bots.bodyguard` false and `botpersona` in the default patch sets of the APK and of the PC install (26 patches on PC).

**Not checked:** on a phone or on Windows (the game was not run): how much each knob changes what a bot does (the behaviour-tree
data that reads them is not here), whether the bots feel different or harder or easier than in build 35 (no claim before a
device log), the `LoadExcel` table's columns (part 1's data line says; if the table has aim columns, a table reload now resets
the base from them, which is the game's behaviour), whether "terminator yes" in the line matches the real Terminator rule (it is
inferred from a second identical row), and Uphold's captures (its token event is not counted).

**Checklist (S22, part 2):** one session with the default settings, 3-5 bot matches, each with its two lines: `bots: personas
match N` (every bot named, styles different inside a team, `aim team mean ... 1.00/1.00`, the difficulty row and whether the
Terminator row applied) and `bots: persona results match N` (kills, deaths and captures per style; the mood counts). In play:
do bots visibly differ (one rushing, one keeping its distance, one sitting on a zone)? Do zone matches still see both teams
capture? Did the matches feel harder or easier than build 35 (the owner's impression)? Optionally one match with "Bot
personalities" off (restart) for the A/B, and one with "A bodyguard bot in your team" on (an ally should follow you). Send the
lines whole, and the part-1 `bots: data` line of the same start.

**Open (part 2):** tuning the styles from the results lines; the "hold the ultimate" gate of the plan is not done (ability use
stays the game's); Uphold captures; parts 3 and 4.

### Part 3: bot emotes and taunts (patch `botemotes`)

**What the game does (decompiled Game.dll of the APK 1.17.32 and of Steam 1.17.30; nothing run).**

- No AI ever emotes: the only caller of `CharacterEmoteComponent.SendEmote` is the player's HUD. The `Emote` enum is GroupUp 0,
  AbilityStatus 1, Affirmative 2, Thanks 3, Hello 4, Laugh 5, VoiceLine 6 (`EmoteCount` 7); the first four are team-only.
- On the GS World `SendEmote` runs `SendEmoteRequest` locally (the server is its callee): it keeps the engine's limit (an
  attempt is queued for 2 s; more than 3 queued and nothing is sent), fills in the emitter's own ultimate charge for
  AbilityStatus (read at send time) and calls `BroadcastEmote`. That sends Hello, Laugh and VoiceLine to every client, and the
  team-only four only to the human players of the emitter's team (and spectators); then it raises the routed
  `CharacterEmoteEvent` on the GS World. The broadcast leaves the GS only when it is not called while the GS executes an RPC
  (`RemoteUtil.ShouldInvoke` checks `IsExecutingRPC`), so an emote sent from an event handler that runs inside an RPC would stay
  on the GS.
- On the player's client the emote event plays the emitter's voice line (`MercVOComponent`: the first-person line for
  GroupUp, AbilityStatus, Affirmative and Thanks; for Hello, Laugh and VoiceLine the first-person line for a teammate, the
  third-person line for an enemy), Hello also plays the wave animation, and every emote sound that plays pushes the
  `match_emote_duck` snapshot, which lowers other game sounds while the line plays (which sounds, and how much, is mixer data
  we cannot see). So an enemy bot's emote reaches the player only as Hello, Laugh or VoiceLine, and an ally's "ultimate
  charging" (AbilityStatus) only from ally bots. The wave is triggered by the same client emote event: if enemy emotes do not
  arrive at the player, the wave does not either, and the fallback is ally emotes only (`embedded.bots.emotes` would then stay
  as it is for allies; nothing to change in the code, the probe and the match line tell which case it is). Build 37: the
  build-36 log's "seen on the player's World 0" was a counter bug of ours (the owner saw the ally Thanks and heard enemy voice
  lines), so this fallback must not be chosen from that count; see "Build 37", part 3.
- The game plays its own kill voice line (and multi-kill, revenge, spree lines) at once when a kill happens; the
  `Taunt` character state is not usable (not replicated).
- `CharacterDeathEventArgs.Killer` is the victim's own player when there is no inflictor (a suicide); `ZoneCapturedEventArgs
  .Capturers` is every character in the zone, of both teams, dead or alive; `ElixirManagerComponent.ElixirAmountChangedEvent`
  fires every frame while the charge grows; `AwarenessComponent.NeedHealing` reads `BB.Health` (it throws while the bot has no
  character); `PanicHealthDamage` and `LastTimeSeenTarget` are public getters (the latter on the awareness's own clock).

**The change.** New default patch `botemotes` (Game.dll, Android and PC, `patcher/Patches/BotEmotesPatch.cs`; host
`hosts/embedded/BotEmoteHooks.cs`). It needs `botpersona` earlier in the same run (it refuses otherwise): the emotes are sent
from part 2's tick, and the temperaments come from part 2's draw. No game method changes. The patch adds the helper type
`Game.McvsBotEmotes`:

- eight handlers, each `if (hooksMissing) return; try { ForwardEvent(e, kind); } catch { hooksMissing = true; }` through one
  [NoInlining] forwarder to `BotEmoteHooks.BotEmoteEvent(object, int)` (without the server DLL the first event latches and the
  game runs as shipped): `OnDeath` (routed `CharacterComponent.CharacterDeathEvent`), `OnDamage` (routed
  `HealthComponent.DamageEvent`), `OnEmoteSpawned` / `OnEmoteUnspawned` (routed `CharacterEmoteComponent
  .CharacterEmoteSpawnedEvent` / `...UnspawnedEvent`), `OnZoneCaptured` (`ZoneBasedMatchComponent.ZoneCapturedEvent`),
  `OnTokenCaptured` (`UpholdMatchComponent.TokenCapturedEvent`), `OnEmoteBroadcast` (the routed `CharacterEmoteEvent` on the GS
  World) and `OnEmoteSeen` (the same event on the player's World);
- the subscriptions as accessors: `HookWorld` / `UnhookWorld` (the five routed GS events, `World.AddHandler<T>` /
  `RemoveHandler<T>` with `RoutedEventHandler<T>` built in IL: the trimmed Android mscorlib cannot make generic methods or types
  at run time), `HookSeen` / `UnhookSeen` (the emote event alone, for the player's World), `HookZone` / `UnhookZone` and
  `HookToken` / `UnhookToken` (per match);
- 39 typed accessors the host binds once as delegates (as parts 1 and 2): the World and players, `IsAI`, `IsMyPlayer`, `Squad`,
  `MercId`, the bot's blackboard, character, awareness, `IsDead`, `PanicHealthDamage`, `NeedHealing`, `LastTimeSeenTarget`,
  `ElixirCharge` (the player's `ElixirManagerComponent` amount / cost, -1 without one), the event args' fields,
  `EmoteCharacter` (the first `CharacterComponent` of the emote component's GameObject and its parents, as the game's own
  `OnStart` finds it), and `SendEmote(object, int)`, the only call of the game's `SendEmote`.

The three emote methods the host relies on are checked against their IL fingerprints: `SendEmote` (one fingerprint on both
builds), `SendEmoteRequest` and `BroadcastEmote` (the PC bodies differ only in the source file path passed to `RemoteCall`: two
fingerprints each).

How it runs (host):

- **Send only from the tick.** The handlers only record and queue. Part 2's tick (`BotPersonaHooks.BotPersonaTick`, the first
  instruction of `BT_Root.OnUpdate`) calls `BotPersonaHooks.Extension` = `BotEmoteHooks.Pump` on the GS World's game thread when
  the time the pump asked for has come (every 0.2 s while an emote is queued, else at the next poll); otherwise one compare
  of two longs per frame per bot, no allocation (`PartTwosTickCallsThePumpOnlyOnTheGsWorldWhenDueWithoutAllocating`: 0 bytes
  over 80,000 ticks). It runs whether or not the personalities are on; the host installs it only when `embedded.bots.emotes` is
  not off or the probe is on. `Send` refuses (and counts) any call outside the pump; `SendEmoteIsCalledOnlyFromThePump` checks
  the source (one call site, inside `Send`, whose only caller is the match's send callback, which only the pump passes) and
  the run (every event kind fired through the handler entry sends nothing; every send happens inside the pump).
- **The pump** subscribes the GS World's events at its first call for a match, the zone or token event once the match object
  exists, and polls once per second: the player (the only non-AI player, by weak reference) and each bot's life, first spawn,
  ultimate charge (polled: no per-frame elixir subscription) and whether its awareness saw a target (a change of
  `LastTimeSeenTarget`). Then it sends at most one due emote.
- **Events.** A death: a suicide (`Killer` is the victim's own player, or no killer) is ignored; a bot that killed the player
  reacts (`KilledPlayer`, with a revenge flag when the player had killed that bot last); a bot's third kill of a life is a
  `Streak`, another kill of a bot a `KilledBot`; when the player kills an enemy that hit an ally bot in the last 4 s, that ally
  may say Thanks (`Saved`). Damage: the player took or dealt damage (the player's combat time); an enemy bot hit an ally bot (for
  `Saved`). A capture: only the capturing team's bots among the capturers, alive, count; one of them, at random, reacts
  (`CaptureWithPlayer` when the player is among the capturers of the player's team, else `Capture`); Uphold: the token's
  capturer. The ultimate: an ally bot crossing 50 % (`UltCharging`) or 100 % (`UltReady`), an enemy reaching 100 %
  (`EnemyUltReady`). The match start: 3 s after the first bot is alive, one random bot (`MatchStart`). An emote component: kept
  per character in a weak table from its spawned event (found as the game does; removed at its unspawned event).
- **The reaction model** (`BotEmoteHooks.Director`, pure, seeded per match): one bot at most per event (the event picks it).
  It draws whether the bot emotes at all: base chance (KilledPlayer 0.35, Streak 0.25, KilledBot 0.04, Capture 0.15,
  CaptureWithPlayer 0.2, UltCharging 0.15, UltReady 0.2, EnemyUltReady 0.05, MatchStart 0.3, Saved 0.3) × the level (calm 0.5,
  normal 1, lively 1.6) × the temperament's talkativeness (Stoic 0.25, Friendly 1, Joker 1.1, Hype 1.1, Trash-talker 1;
  unknown, with the personalities off, 0.6) × a per-trigger fatigue (× 0.6 per fire, back to 1 over 60 s), × 1.4 for a
  revenge, at most 0.9; silence otherwise. Then, in order: one queued reaction per bot and two in all (`queue`), the match and
  per-bot budgets (`budget`), the per-bot cooldown and the ultimate callout's cooldown (`cooldown`). The emote: the trigger's
  candidates (KilledPlayer: Hello 1, Laugh 0.5, VoiceLine 0.15; Streak: Laugh, VoiceLine, a little Hello; KilledBot and
  EnemyUltReady: VoiceLine; an ally's Capture: GroupUp, Affirmative, a little VoiceLine; an enemy's: VoiceLine, a little
  Laugh; CaptureWithPlayer: Affirmative, a little GroupUp; the ultimate: AbilityStatus; MatchStart: Hello; Saved: Thanks;
  never a team-only emote for an enemy) × the temperament's weights (Friendly: Hello, Thanks, GroupUp × 2, Laugh × 0.3;
  Joker: Laugh, VoiceLine × 2; Hype: AbilityStatus, GroupUp × 2, VoiceLine × 1.5; Trash-talker: Laugh × 2.5 after killing the
  player, × 1.5 otherwise, VoiceLine × 1.3, Hello × 0.7) × 2 for Laugh on a revenge × 0.5 for the bot's last emote (a mild
  preference, not a rule: no forced alternation) × 0.3 when another bot used it in the last 10 s. The delay: 2 to 3.5 s after
  a kill (the game's own kill voice line plays at once; its length is data, so this is an estimate), 0.6 to 2.5 s otherwise;
  the reaction waits up to 4 s past its time (6 s after a kill of the player) for every gate, then is dropped.
- **At send time** (the gates): the bot is alive (checked first, before anything that reads its health), its emote component
  is known (`no emote component`), an AbilityStatus's charge is still at the level that triggered it (else `ultimate used`:
  the game would send the lower charge), the bot has no panic and no healing need and saw no target in the last 1.5 s
  (`danger`), the player took or dealt no damage in the last 4 s (`player fighting`; the reaction to killing the player is
  exempt while the player has not fought since that death: since the review fixes, damage more than 0.5 s after the death
  ends the exemption), at least the level's spacing since the last emote of the match (`spacing`), fewer than the
  level's cap in the last 60 s (`rate`).

| Level (`embedded.bots.emotes`) | Chance × | Per rolling minute (whole match) | Spacing | Match budget | Per bot | Per-bot cooldown × | Ultimate callout per ally bot |
|---|---|---|---|---|---|---|---|
| off | (no draw) | 0 | | | | | |
| calm | 0.5 | 1 | 20 s | 10 | 2 | 1.5 | once per 6 min |
| normal (default) | 1 | 3 | 8 s | 24 | 4 | 1 | once per 4 min |
| lively | 1.6 | 5 | 5 s | 40 | 7 | 0.7 | once per 2.5 min |

The per-bot cooldown is the temperament's (Stoic 90 s, Friendly 40, Joker 35, Hype 35, Trash-talker 40, unknown 50) × the
level's factor × a draw between 0.7 and 1.3. Every emote counts against the same cap (ally first-person lines included). In the
10-minute simulation (`TenMinutesOfEventsStayInsideEveryLimitAtEveryLevel`, 40 matches per level, a synthetic event stream
heavier than a real match: a kill of the player per minute, a bot kill every 8 s, the player fighting half the time) normal
sent 0.86 emotes per minute on average (calm 0.33, lively 1.41), never more than 3 in a minute; these are figures of the
simulation, not of a match.

- **The probe** (`embedded.bots.emoteProbe`, false): the first enemy bot seen alive in a match waves (Hello) 1.5 s after the
  once-per-second poll first sees it alive (its first spawn) and laughs 2 s after its first kill of the player, outside the model (no draw, budget, spacing, rate or danger
  gate; it still needs the bot alive and its emote component). One line per probe emote says whether it was sent and whether
  the GS broadcast it (the GS raises its emote event inside `SendEmote` when the engine's limit lets it through); the match
  line says how many emotes arrived on the player's World ("seen": the emote event there, from any character but the
  player's own). The device test then tells whether the icon, the voice line and the wave arrive.
- **Lifetimes.** Per-bot state is weakly keyed by the bot's PlayerComponent; the emote components by their character (weak);
  the match by its GS World (a WeakReference), closed at the match clock's period change or when a new GS World appears; then
  `UnhookWorld`, `UnhookZone`/`UnhookToken` and `UnhookSeen` run, the queue is cleared, and the World of an ended match is not
  reopened. The player's World's emote event is subscribed at the first BT_Root tick on that World (`BotPersonaHooks
  .WorldSeen`), once per World (build 37: also, and first, from the host's client World at the match's first look; see
  "Build 37", part 3). Nothing about the bots is saved or sent to the server. Emotes are the game's own messages to the
  clients: `BroadcastEmote` is a reliable RPC for Hello, Laugh and VoiceLine; only the team-only emotes (GroupUp,
  AbilityStatus, Affirmative, Thanks) are sent on an explicit unreliable channel (build 37 correction: this said all emotes
  were unreliable).

- **Settings** (both platforms, applied at the next start; written into settings.json; `settings embedded.bots.emotes normal,
  embedded.bots.emoteProbe false (bots wave, laugh and call out now and then, sent from patch 'botpersona''s tick; needs patch
  'botemotes')` at every start): Settings › Gameplay "Bot emotes" (`embedded.bots.emotes`: off, calm, normal, lively; normal)
  and "Bot emote test" (`embedded.bots.emoteProbe`, false), after the bodyguard key.
- **Log lines** (`[game]`, bootstrap.log; counts and merc ids only, never a player name or id; at most 200 lines per process):
  at the match end, `bots: emotes match 2: level normal; sent 10 (Hello 4, Laugh 1, VoiceLine 5), by enemy bots 7, by ally bots
  3, per bot max 3; broadcast on the GS 10, seen on the player's World 0; draws 133, silent 121; suppressed: cooldown 2, budget
  0, rate 0, spacing 0, danger 0, player fighting 0, dead 0, ultimate used 0, no emote component 0, queue 0, failed 0; emote
  component on 7 of 7 bots (patch 'botemotes')` (from a test on the fake game); with the probe, `bots: emote probe match 1:
  Hello sent by the first enemy bot (merc 13), broadcast on the GS at its first spawn; whether it was seen on the player's World
  is in the match's emotes line (embedded.bots.emoteProbe)` and the same for the Laugh, and the match line ends with `; probe:
  Hello ..., Laugh ...`; once if a member is missing, `bots: emotes: the game's members were not found (...): no bot emotes
  (patch 'botemotes' inert)`; the status part `bot emotes: N matches ended, sent ... (ended matches); embedded.bots.emotes
  normal, embedded.bots.emoteProbe false` (`no match yet (or no 'botemotes' patch)` before the first); `[embedded] patch
  witnesses: ..., botpersona yes, botemotes yes`.
- **PC.** Game.dll is already redirected, so the install still writes six game DLLs; the PC plan has 27 patches, `botemotes`
  last.

**Evidence (tests).** `RealBotEmotesPatchTests` (real assemblies, both builds): the three fingerprints; no game method changes
(every one of the 36,409 Android and 34,349 PC methods of the file patched with `botpersona` alone keeps its fingerprint; the
only new type is the helper); the helper's members, the latch read first in every handler with its kind, the forwarder's
target, the accessors (only the subscriptions take a handler's address, only `SendEmote` calls the game's `SendEmote`), the
five routed GS events and the one of the player's World; the refusals (an already patched Game.dll, `botemotes` without
`botpersona` before it, a server without `BotEmoteEvent`, the Steam file on Android); both default sets end with it (27 on PC)
and it applies with `botmercs` and `botpersona`; ILVerify on Android (the helper's 48 methods verify; the whole Game.dll has
237 findings with `botpersona` alone and with both) and on PC (the helper's 48 methods verify; 1 finding before and after);
the handlers executed on net8 with the real `BotEmoteHooks` and without the server DLL (no exception; the latch set without
it); the reflection contract on both builds: the host and the patch name the same 39 accessors and kinds, every accessor
binds, a wrong object is an InvalidCastException, the `Emote` enum's names and values, the event args' fields and their types,
every handler binds with `Delegate.CreateDelegate` to the real handler type of its event (`RoutedEventHandler<T>` of each
static `RoutedEvent<T>`, `EventHandler<T>` of the two match events), our handlers added to and removed from real
`ControlPointMatchComponent` and `UpholdMatchComponent` instances and a bare World, and `EmoteCharacter` of a component without
a GameObject is null. `BotEmoteHookTests` (the model and a fake game behind the same bindings): the 10-minute simulation at
every level over 40 seeds (the per-minute cap, the spacing, the budgets, the per-bot cooldowns, the ultimate callout at most
once per 4 minutes per bot on normal, silent draws more than twice the sends, at least 4 distinct emotes per normal match on
average, a bot may repeat an emote, nothing sent while the bot is dead or in danger or the player fights, no team-only emote
from an enemy, off sends nothing); the temperament weights (a Trash-talker that last laughed still laughs most after a
revenge kill, a Friendly enemy waves far more than it laughs, a Stoic reacts to about 9 % of the kills of the player, a kill
reaction starts 2 to 3.5 s after it); the send-only-from-the-pump rule (source and run); a suicide ignored, a kill of the
player answered by its killer at least 2 s later; the player fighting and the bot in danger hold a reaction until it is
dropped; a dead bot's reaction dropped without reading `NeedHealing`; a bot that saw a target waits 1.5 s; captures filtered
by the capturing team and alive, one bot per event, Affirmative or GroupUp with the player there; the ultimate polled and a
callout dropped when the ultimate was used before it was due; the probe (wave at the first spawn, laugh at the first kill of
the player by that bot only, its lines and the match line); the match line's format, every subscription removed at the end,
the ended World not reopened; a bot without an emote component counted; part 2's tick calling the pump only on the GS World,
when due, with the personalities off, without allocating, and a throwing pump never reaching the game. Updated: the patch
lists and their tests (`PatchTests`, `ZipAndSigningTests`, `PatchPlanTests`, `RemovedPatchTests`, `PcBuild20UpgradeTests`,
`RealFpsLimitPatchTests`, `RealFastSavePatchTests`, `RealBotSpawnPatchTests`, `RealBotMercsPatchTests`, `RealBotPersonaPatchTests`,
`RealPcPatchTests` (`botemotes` applies "alone" together with `botpersona`), `RealGameTests`' note counts: 139 and 134),
`AndroidOutputUnchangedTests` (a `Build36Emotes` pin; the older pins leave `botemotes` out), `PcHookContractTests` (the hook),
`GamePatchProbeTests` (the witness), `SettingsSchemaTests`/`SettingsSchemaPlatformTests` (the two keys, both platforms),
`EmbeddedHostTests` and `PcHostWiringTests` (the keys written, the settings line, the status part, the clock, the pump
installed), the server fixtures (they also compile BotEmoteHooks.cs).

**Tests (part 3).** All four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1`: Tests 1678 (1662
passed), Embed 1631 (1628 passed; three runs: Patcher.Pc 197, the other Patcher tests 351, the rest 1083), PcKit 64 (all
passed), PcSpike 62 (61 passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built with
no error. The 20 failures are the known environmental ones (as on `a6c180d` and parts 1 and 2): 13 need the Android data pack,
2 real-client end-to-end tests fall back to the synthetic dump, and 5 read Steam files this partial copy lacks (Tests
`RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`;
PcSpike the data view). ILVerify ran (not skipped): the helper's 48 methods on both builds, the whole Game.dll's findings
unchanged on both (237 on Android, 1 on PC). No APK or PC kit was built for this part, and no PC end to end was run.

**Defaults after this part:** parts 1 and 2's, plus `embedded.bots.emotes` normal, `embedded.bots.emoteProbe` false and
`botemotes` in the default patch sets of the APK and of the PC install (27 patches on PC).

**Not checked:** on a phone or on Windows (the game was not run): whether the player sees the icon of an enemy bot's emote,
hears its voice line and sees the wave (data: the merc templates' `MercVOComponent.EmoteComponent` and sound labels, and the
retail Flash UI); whether every merc's character has the emote component (the match line counts it); how often the danger
gate drops a reaction in real play (the `danger` count); whether the kill reaction's 2 s delay clears the game's kill voice
line (its length is data; estimate); whether the match-start greeting reaches anyone (it fires 3 s after the first bot is
alive, possibly still in the pre-battle phase); how loud the ducking is. No claim about how often emotes are heard or how they
feel before a device log.

**Checklist (S22, part 3):** first one session with "Bot emote test" on (`embedded.bots.emoteProbe` true), 2-3 bot matches:
does the first enemy bot wave at its first spawn (do you see the wave, hear its line, see an icon or a feed entry?), and when
it first kills you, do you hear and see it laugh? Send the `bots: emote probe match N` lines and the `bots: emotes match N`
lines (sent, broadcast on the GS, seen on the player's World, `emote component on N of 7 bots`). If enemy emotes are seen on
the player's World but neither heard nor shown, say so. (Build 37: the build-36 "seen 0" was our counter's bug, not a
verdict on enemy emotes; the owner heard enemy voice lines. Decide nothing from "seen" until build 37's `seen hook` part
says the player's World was subscribed.) Then the
probe off and the default level, 3-5 matches: did anything feel spammy or did a callout drown a fight? Do allies call out their
ultimate? The emotes lines of those matches.

**Open (part 3):** the "match won" reaction of the plan is not done (at the match end the results screen takes over; whether an
emote is still shown there is unknown); the "the player kills near the bot" variant of Thanks is reduced to "the player killed
an enemy that hit that bot in the last 4 s"; tuning the chances and limits from the device's emotes lines; part 4.

### Part 4: generated bot profiles (patch `botloadout`)

**Why (the owner's question, and build 35's line).** Build 35 makes each bot's profile object from a `TNode.Copy()` of one read of
the player's whole profile text (about 620,000 characters on an unlock-all profile), then `AllSignatures` (every owned
signature list, row by row) and, in `InitBotPlayer`, `CheatsComponent.UnlockAllMercs`, which builds every merc of the specs
(`MercsComponent.GetBuiltMerc`) only to unlock the displayed ones. A bot needs far less of the player's profile: its merc
entries (level, Xp, mods, weapons, accessories, skins, camos, gear slots), the gears those slots use, MMR (difficulty),
trophies, Xp (player level), division and league.

**What changed.** A new default patch, `botloadout` (Game.dll, Android and PC; it needs `botspawn` earlier in the same run), is
last in both default sets (the PC plan has 28 patches; no new PC DLL: Game.dll is already redirected). New files:
`patcher/Patches/BotLoadoutPatch.cs`, `hosts/embedded/BotLoadoutHooks.cs` (System only, C# 7.3),
`tests/McvsOffline.Embed.Tests/Embedded/BotLoadoutHookTests.cs`, `tests/McvsOffline.Embed.Tests/Patcher/RealBotLoadoutPatchTests.cs`.
`GameDataHooks` gets `BotRoomNumber` (the room running on this thread, 0 outside one) and `BotRoomProfile` (the room's part on its
line); the `no read seen` wording of the room line now names generated profiles.

**The three sites (code evidence).** `CreateBotWithProfile` is the method `botspawn` already changed (its marks), so the patch
refuses to run without `botspawn` before it (whose check of the shipped body, `de5dd8d3…`, ran in the same run), checks the body
as `botspawn` leaves it (`66cc4493…`, the same on both builds) and finds its two sites by operand; `InitBotPlayer` is checked as
shipped (`1f799834…`, the same on both builds). Each site keeps its stack shape:
- **L1**, `call instance MultiplayerComponent::GetProfileTemplate(profile)` (`A/MultiplayerComponent.cs:1209`) becomes `call
  McvsBotLoadout.Template(MultiplayerComponent, PlayerProfileComponent)`: the host's TObject when it gives one, else
  `GetProfileTemplate`'s own two lines (`TObject.FromFile("DefaultProfile.tx", null)` for no profile, else
  `McvsBotSpawn.ProfileTemplate(profile.GameProfileSection)`, build 35's kept read; `GetProfileTemplate` itself is private, so the
  helper repeats its lines rather than calling it).
- **L2**, `call CheatsComponent::AllSignatures(World, PlayerProfileComponent)` (`:1221`; after `botspawn`'s mark) becomes `ldarg.1;
  call McvsBotLoadout.Fill(World, PlayerProfileComponent, PlayerComponent)`: the game's `AllSignatures` unless the host filled a
  generated profile. Skipping it is safe: the bot's kill signature is drawn from the tables' `unlockable` rows
  (`:1222-1232`), and the displayed ids resolve by table lookup (`A/PlayerProfileComponent.cs:2100-2142, 6802-6830`).
- **L3**, `call int32 CheatsComponent::UnlockAllMercs(World, PlayerProfileComponent)` in `InitBotPlayer` (`:1170`) becomes `call
  McvsBotLoadout.UnlockAll(...)`: a negative answer is the game's call.
- One `hooksMissing` latch; without the server DLL, or after a failing call, every site runs the game's (build 35's) code. The
  helper also gets 52 typed accessors, bound once as delegates (as `botmercs`).

**How a generated bot is made.** Once per room (`CloseRoom`'s bot loop; the room number comes from `botspawn`'s marks):
- **The DefaultProfile check** on the TemplateManager's cached `DefaultProfile.tx`: no `DeclaredBase` anywhere, at most 20,000
  nodes (a full profile the game put in its place would be larger; there is no device value to calibrate against yet, see the
  components line), and the `PlayerProfileComponent`, `LeagueComponent`, `DivisionsComponent` and `GearsComponent` declared at
  its root or in a `$default` (without Gears the gear bonuses would vanish, `A/GearsComponent.cs:1377-1395`).
- **The player's summary**, from the live profile (the profile passed to L1): each merc entry, and each gear a slot of an entry
  uses (`GearSlotData.GetGear`), as a tree of the game's own converter (`TemplateActivator.CreateTemplate`, the writer of the
  profile text: `[TemplateIgnore(false)]` members included, so a gear's protected `Stats`, `Sub` and `Slt` and a slot's private
  `GearId` come with it, `Templates/DefaultConverter.cs` `KeepProperty`), plus MMR, gentle trophies, Xp, division trophies and the
  league id. The trees are never handed out.
- Any failure (switch off, no player profile, a failed check, no merc entries or no Gears, Divisions or League component on the
  player's profile, members missing) gives every bot of the room build 35's copy, with the reason on the room's line.

Per bot, in two phases:
- **Phase 1, at L1, before the profile object exists:** new merc entries and gears by `TemplateActivator.CreateInstance` from the
  summary's trees (new objects; strings are shared, nothing else), then the entries edited:
  - every entry other than "0" `Locked` (the game's unlock opens the displayed ones, `A/MercsComponent.cs:2452-2455`; a bot only
    picks displayed mercs, `A/AiUtils.cs:36`; the mastery loop skips locked entries, `:2271-2280`);
  - `AutoclaimMasteryLevel` 0 and `MasteryToClaim` emptied (no reward claim, `A/PlayerProfileComponent.cs:3850-3871`); merc
    `Level` and `Xp` come together from the converter (so `UpdateMercLevelAfterXpGained` has nothing to do, `:3873-3893`);
  - the New* lists and the weapon fragments emptied; the weapon trials kept (they decide whether a trial weapon is owned,
    `:3966-3980`); weapons without repeats (what `GetBuiltMerc` does, `A/MercsComponent.cs:545`);
  - with `embedded.bots.loadoutVariety` the equipped skin and weapon camo drawn from the entry's own `Skins` and `Camos` (the
    player's owned ones: everything on an unlock-all profile); with `embedded.bots.weaponVariety` (off) a weapon from its own
    `Weapons`; accessories as the player equipped them.
  Then `Copy()` of `DefaultProfile.tx` is returned. A fault here gives that bot build 35's copy.
- **Phase 2, at L2:** the profile object must be the one made from that template (`GameObject.Template`) and have its Divisions,
  League and Gears components (else a fault before anything is written); then the entries go into the existing `Mercs` list
  (cleared; the property is never assigned: its setter raises `PlayerProfileMercsChangedEvent`, `:1269-1281`; a null list is
  set through its field), the gears into the existing inventory (cleared), then the league id, gentle trophies (its setter lets
  the league follow the trophies, as the game's own jitter does next), MMR, division trophies and Xp (protected setter: cached
  reflection, once per bot). A fault here leaves that bot with DefaultProfile.tx's own values (the game's `AllSignatures` runs).
- A fault in either phase writes one line and turns the copy path on for the rest of the session.
- **Not written:** owned signatures, `MercsInTrial`, stats, CRM, IAP and subscription data. `DisableSave` follows in the game's
  code (`:1236`), unchanged; nothing about a bot is saved or sent.

**L3, the unlock without the builds (`embedded.bots.cheapUnlock`, default true).** For a generated profile the host does what
`CheatUnlockAllMercs` does to the entries: for every spec other than "0" that is displayed and whose entry (the first with the
id, as `GetMerc`) is locked, `UnlockMerc(id)`; the count is the game's. What it leaves out is `GetBuiltMerc` per spec: the
weapon dedupe (done at the fill), and the repair of an equipped weapon the entry does not own. Equivalence for what a bot uses:
the first spawn's `GetMercUpgraded` (`A/PlayerComponent.cs:842-844`) runs `GetBuiltMerc`'s inner checks before any weapon value is
read, and `GetWeaponConfig` (`:893-905`) runs the full `GetBuiltMerc` with the repair again; so the only difference would be an
entry whose equipped weapon is not in its `Weapons`, and such a bot gets the game's unlock (recorded at the fill). The fake-game
test checks the result against a model of `CheatUnlockAllMercs` over 500 random spec sets.

**Whether the profile initializes like a copied one.** The generated profile object is the same `PlayerProfileComponent` class,
made by the game's `AddGameObject` from a template; `IsInitialized` follows from a valid FedId (`UserComponentBase.Initialize`),
which the game sets before `FinishCreate` for both paths; `Level` is not serialized (private setter) and is computed from Xp in
`InitAsync` in both paths. Not run: whether `ProfileLoaded` (raised by `OnInitialized`, after `InitAsync`) runs before
`InitBotPlayer`. If it does, the locked entries spare its mastery loop's builds; if not, the loop runs after the unlock as in
build 35, and claims nothing (autoclaim 0, Level and Xp a pair). The room line counts `profiles initialized before InitBotPlayer`.

**Expected gain (an estimate against build 35, not measured).** The reviews put a bot at about 330-450 ms after this part, and
the bot-spawn stall at about 2.3-3.2 s (build 34's was 5.7 s; build 35's estimate 0.2-0.4 s less). A freeze of several seconds
remains: the Player object, the per-bot database restores (4 Meta, Gameplay, AI; about 70-100 ms per bot), `PlayerProfileComponent.Init`
and the remaining builds are untouched. Build 35's 7 full profile trees per match are no longer kept alive (less memory and GC
work, not measured). The room line's phases will say what is left.

**Settings and log lines.**
- Settings (Gameplay, after the emote probe, both platforms): `embedded.bots.generatedProfile` (true), `loadoutVariety` (true),
  `weaponVariety` (false), `cheapUnlock` (true). The host writes the defaults and logs `settings embedded.bots.generatedProfile
  true, embedded.bots.loadoutVariety true, embedded.bots.weaponVariety false, embedded.bots.cheapUnlock true (...)`.
- Build 35's `bots: CloseRoom` line gets one part per room, before `(patch 'botspawn')`: `profile: generated (DefaultProfile.tx
  412 nodes; 23 merc entries, locked until the unlock; 14 gears; 0 owned signatures; the player's summary 12.3 ms once, per bot
  3.1 ms to build and 0.4 ms to write on average; variety: skins changed on 120 of 161 entries, camos on 98; unlock: without
  the game's build of every merc for 7 bots, the game's for 0; profiles initialized before InitBotPlayer 0 of 7) (patch
  'botloadout')` (illustrative numbers), or `profile: copied (reason)`; a mixed room says `generated for 3 of 7 bots (...);
  copied 4 (reason)`. Counts only.
- Once per session, `bots: loadout components (first room of this session, type names only): DefaultProfile.tx [/<name> <type>,
  ...] (<n> nodes); the player's profile object [<type>, ...]`; once per session a fault line; once if members are missing.
- The status part `bot loadouts: N rooms, generated N bots, copied N (last: reason), faults N; unlock without the game's build
  N, the game's N; <the four settings>`; `[embedded] patch witnesses: ..., botloadout yes`.

**Evidence (tests).**
- `RealBotLoadoutPatchTests` (real assemblies, both builds, 10 cases):
  - the fingerprints;
  - the exact IL change against `botspawn` alone (two operands and one `ldarg.1` in `CreateBotWithProfile`, one operand in
    `InitBotPlayer`, the game's calls kept in the helpers);
  - the refusals (an already patched Game.dll, no `botspawn` before it, a server without each hook, the Steam file on Android),
    both default sets ending with it (28 on PC), and it applies with every build-36 patch;
  - ILVerify on Android (60 methods verify: the helper's 58 and the two changed ones; the whole Game.dll has 237 findings with
    `botspawn` alone and with both) and on PC (60 methods verify; 1 finding before and after);
  - the helpers executed on net8 with and without the server DLL (the game's calls run; the latch set without it);
  - the reflection contract (every accessor binds, the `Xp` setter is protected, the `mercs` field and the inventory setter
    exist, the required components are game types);
  - the equivalence on real game objects (real `Merc.ShortDef`, `ModData`, `GearSlotData`, `GearData` and inventory, the real
    converter and the real template reader): every field of every generated entry equals the same entry written as text and
    read back (build 35's path) and the player's live entry, except the fields the fill changes on purpose (each checked), every
    gear equals the player's in every field (the protected ones included), the slots point at the same gear ids, and no entry,
    list, mod, slot, gear or dictionary is shared with the player's objects or between two bots; the variety draws come from the
    entry's own lists.
- `BotLoadoutHookTests` (a fake game behind the same bindings, 19 cases): a room's 7 bots generated (the Mercs property never
  assigned, DefaultProfile's own entry and gear replaced, the player's objects untouched, the summary taken once); outside a
  room and with the switch off; the per-room checks with synthetic trees (a declared base, an oversized tree, no Gears, no
  League, no DefaultProfile) and the player's side (no Gears, no merc entries, no profile); the component name match; a fault in
  phase 1 (that bot copied, the session latched, one line, the next room copied), a fault in phase 2 (the game's signatures,
  the latch); a missing component on the bot or another profile object (nothing written); a null Mercs list (set by its field);
  the cheap unlock against the model; the game's unlock for another profile, the switch off and a weapon not owned; the room's
  part on build 35's CloseRoom line through `GameDataHooks`' marks.
- Updated: the patch lists and their tests, `RealGameTests`' note counts (141 and 136), `AndroidOutputUnchangedTests` (a
  `Build36Loadout` pin; the older pins leave `botloadout` out), `RealPcPatchTests` (`botloadout` applies "alone" with
  `botspawn`), `PcHookContractTests`, `GamePatchProbeTests`, `SettingsSchemaTests`/`SettingsSchemaPlatformTests`,
  `EmbeddedHostTests`, `PcHostWiringTests`, the server fixtures (they also compile BotLoadoutHooks.cs).
- Build 35's `RealBotSpawnPatchTests.ACopyCostsLessThanARead` (a timing comparison) failed in 2 of 3 full runs of the Patcher
  tests on this 4-core machine with the suite's other tests running in parallel (alone a copy took 66-70 % of a read); it now
  measures read and copy interleaved, best of 9, and passed in the final run.

**Defaults after this part:** parts 1 to 3's, plus `embedded.bots.generatedProfile` true (self-checked per room),
`loadoutVariety` true, `weaponVariety` false, `cheapUnlock` true and `botloadout` in the default patch sets of the APK and of the
PC install (28 patches on PC).

**Not checked:** on a phone or on Windows (the game was not run): `DefaultProfile.tx`'s contents (whether it declares the four
components with a `@type`; if not, every room is copied and the components line says so), its size, whether a generated
profile shows up right in the lobby, the scoreboard, the kill feed and the MVP screen, whether `ProfileLoaded` runs before
`InitBotPlayer`, the real stall. No claim about the stall time or how the bots look before a device log.

**Open (part 4):** the best mod power is still computed per bot in `SpawnBot` (from the player's profile; not one of this part's
sites); the per-bot database restores (a shared bot database key, rated high risk); a random accessory set (slot conflicts
unknown); persona-weighted weapons (whether the data marks a sniper is unknown); the node bound calibrated from a device line.

### Review fixes (after part 4)

Two independent reviews of the four parts (`a6c180d..1883291`). Each finding was checked against the code and the decompiled
game code (A/ = Android 1.17.32, P/ = Steam 1.17.30); the fixes are below, the two rejected points after them.

**Fixed (code):**
1. **The match's duplicate bot could keep, or take, the player's operator** (review 1, finding 1). `BotMercHooks.Key` gave the
   duplicate merc the best rank before looking at any use, and `WantsRepick` never flagged a key below "free"; the player's use
   was only looked at when the duplicate was decided, and only on the same team (`DuplicateTarget`: `Same == SameBots`). Now the
   use table counts the player's use apart (`UseTable.Human`, only with `avoidPlayerOperator`): the duplicate rank holds only
   while the player does not use that merc (once the player picks it, `PreselectedMercId` or `ConfirmedMercId`, the duplicate
   bot ranks it like any other merc, M2 flags it at its next death and M1 no longer puts it first), and a merc the player uses
   on either team is never a duplicate target. Tests: `ThePlayerTakingTheDuplicatesMercMovesTheDuplicateBotOffItAtItsNextDeath`
   (both teams), the pure order in `TheDuplicateIsDecidedOnceAndAtMostOnePerMatch`.
2. **M2 could allow only one re-pick per match for a bot without a character** (review 1, finding 2). With `BB.Character` null
   every death had episode 0. `BB.Character` follows `PlayerComponent.CurrentCharacter` (the active character, A/
   `PlayerComponent.cs:776`), so whether it is null while dead depends on the game's deactivation. Now a death without a
   character is new when nothing was flagged yet or the bot was seen playing since the last flag (`BotState.SeenAlive`: its
   `ConfirmedMercId` above 0 in any bot's look at the match, set at the spawn (A/`PlayerComponent.cs:1017`) and 0 after a death
   (`:1154`), or a live character in M2); with a character the rule is unchanged (its identity and respawn count). Tests:
   `TheEpisodeRuleWithAndWithoutACharacter`, `ADeadBotClashesAtMostOncePerDeathAndNeverWhileAlive` (two deaths without a
   character).
3. **A phantom operators line after a match ended** (review 2, finding 4). After `MatchPeriodChanged` closed the match, a dead
   bot's refresh on the old GS World ran M2 or M3, and `Gather` opened a new match for that World (the same number, logged at the
   next match). `BotMercHooks` now remembers the closed World (`closedWorld`, as the persona and emote hooks do; every match has
   a GS World of its own, `MatchClock`): its calls get the game's results and open nothing. Test:
   `ADeadBotsRefreshAfterTheMatchEndedOpensNoPhantomMatch`.
4. **Part 4's DefaultProfile check failed open when it threw** (review 1, finding 3). `Checked` was set before
   `CheckDefaultProfile`; an exception escaped to the template's outer catch, the bot was copied uncounted, and the room's next
   bot skipped the check. Now the check is caught: the room is refused with `DefaultProfile.tx could not be checked (type)` and
   every bot of it is copied and counted (the components line is written separately). Test: the `checkthrows` case of
   `AFailedCheckGivesTheRoomBuild35sCopyWithTheReason`.
5. **Personas moved knobs the difficulty row owns** (review 2, finding 1). `ApplyBotDifficulty` always writes
   `StrafeReloadExperience` and `StrafeHealingExperience` and, when the table has the columns, `TargetStrategy` and `StrafeDelay`
   (A/`BlackBoardComponent.cs:1955-1975`); Survivor and Marksman took cover on a row without it, Rusher and Hot-head dropped it on
   a row with it. Now, once a row applied (`BotState.RowSeen`: a real difficulty and the aim key the row always writes is set),
   these four stay the row's (`KeepRowKnobs`; which optional columns exist is not known here, so both are kept). Without a row
   the style's values apply as before. Tests: `TheRowsKnobsStayTheRowsForEveryStyle` (a low row without cover and a high one
   with it, all seven styles in each team, also after a respawn), `ARowReApplyThatWritesOnlySomeColumnsDoesNotCompound`
   (updated: the target and the strafe delay are the row's).
6. **The strafe speed could only go down** (review 1, finding 4; review 2, finding 2). The factor was jittered U(1-j, 1+j) and
   then capped at 1.0, so the Rusher's 1.0 averaged about 0.967 and the Marksman's 0.97 about 0.95. Now no style sets
   `CombatMoveSpeedCoef` and the jitter never touches it (`Jittered`); the clamp stays as a guard. Test:
   `NoPersonaChangesTheStrafeSpeedAndTheJitterNeverTouchesIt`.
7. **A game write between two persona sites was overwritten** (review 2, finding 5). `Before` put the stale base back over every
   knob the persona wrote, also over a value the game wrote since (its fast access, A/`BlackBoardComponent.cs:2355-2376`, or the
   cheat command). Now the persona remembers the values it wrote and puts the base back only into a knob that still holds one;
   a changed knob keeps the game's value and becomes the base (also when the persona stops writing a knob at a spawn). Test:
   `AGameWriteBetweenTwoSitesIsKeptAndBecomesTheBase`.
8. **The "killed the player" emote could play while the player fought again** (review 2, finding 3). The reaction is due
   2-3.5 s after the kill and may wait until 6 s after that; it was always exempt from the player-fighting gate. Now it is exempt
   only while the player has not fought since that death (`PlayerDiedAt` from the death event; damage within 0.5 s after the
   death still counts as the kill shot, since the order of the two events is the game's). Test:
   `AReactionToAKillOfThePlayerWaitsWhenThePlayerFightsAgainAfterRespawning`.
9. **The persona's `PlayerBlackBoard` accessor was not null-safe** (review 2, finding 6). `PlayerComponent.BtRoot` is set from
   data and may be null; the accessor is now emitted null-safe, as the emote patch's (a new Game.dll IL in the helper only: the
   `AndroidOutputUnchangedTests` pins of parts 2-4 are updated). `DrawMatch` no longer lists a bot twice when it joined late
   before a draw that found no team. Test: `EveryMemberTheHostReadsResolvesInTheRealAssemblies` (an uninitialized real
   `PlayerComponent` gives null on both builds).
10. **Early returns counted as rows** (review 2, finding 7). `ApplyBotDifficulty` returns at once for a negative difficulty;
    only a real difficulty is now recorded and counted (the personas line no longer prints "row -1"). Test in
    `ARowReApplyThatWritesOnlySomeColumnsDoesNotCompound`.
11. **The panic clamp moved data values** (review 2, finding 9). A moved panic time is now kept within 1-6 s or within its data
    value when that lies outside (a base of 10 s is no longer pulled to 6 s, nor pushed above 10 s). Tests in
    `TheMoodFollowsTheLastLivesAndTheScore`.
12. **Patch prerequisites checked only at the site** (review 1, finding 10). The run did abort (a `PatchException`, "nothing was
    written"), but with the "patch site does not match" heading. `PatchPlan.CheckNeeds` now refuses `botloadout` without
    `botspawn` and `botemotes` without `botpersona` when the plan is made (`PatchPlan.For` on both platforms and
    `ApkPatcher.SelectPatches`), with a plain message. Test: `APatchWithoutItsPrerequisiteIsRefusedWhenSelected`.
13. **`unlockAllMercs` was a silent dependency of the generated profile** (review 1, finding 8). A comment in
    `BotLoadoutHooks`, and a real-assembly test: every caller of `CreateBotWithProfile` passes `ldc.i4.1` for `unlockAllMercs`
    and `unlockAllSkins` on both builds (two callers each: A/`GameMatchmakingComponent.cs:785`, A/`MultiplayerComponent.cs:745`,
    P/ the same): `EveryCallerOfCreateBotWithProfileUnlocksAllMercsOnBothBuilds`. The third `InitBotPlayer` caller (a human who
    left becomes a bot, `unlockAllMercs: false`, A/`MultiplayerComponent.cs:1544`) keeps that player's own profile, not a
    generated one.

**Fixed (docs and log text):** "the same average strength" held for the aim only (review 1, finding 4; review 2, finding 11): the
settings help, the start line `settings embedded.bots.personalities ...`, the patcher's usage texts and the docs now say the aim
keeps each team's average, the row's own knobs are kept, and the behaviour knobs' effect on strength is not measured. The Hunter
cap applies in every mode (review 1, finding 5; in a mode without zones the capped bots' `CaptureZoneThenHunt` falls through to
hunting, A/`TacticalPositioningComponent.cs:2697-2706`). The README and the STATUS header say "prefers" for the operators
(review 1, finding 6). The operators line shows each player's merc at the last bot event of the match, not at its end
(review 1, finding 9; documented in ARCHITECTURE). The emotes line says the probe emotes are not held by the limits but later
emotes wait for them (review 2, finding 8).

**Not changed, with the reason:** review 1, finding 7 (test gaps) is covered by the tests above; its point that the 10,000-match
duplicate-rate test reuses the code's own `Arranged`/`DuplicateTarget` stands (it checks the class-cap model, not the ordering).
Review 2, finding 10's note on `SendEmoteIsCalledOnlyFromThePump`: its runtime assertion (`InPump` for every send) is the guard;
the source regexes stay as an extra check. The CS0649 warnings of `BotLoadoutHooks.Bindings` (fields set by reflection) are
harmless and left. Review 2's one ILVerify failure (an argument-parsing crash of the tool, passing on its rerun) came from a parallel run sharing
`/tmp/mcvs-embed-tests`, an environment issue; the final runs below ran one suite at a time.

**Log lines changed:** `settings embedded.bots.personalities ... (each bot gets a play style and a temperament, its aim at the
team's average; needs patch 'botpersona')`; the emotes line's probe part `(probe emotes n, counted in sent; not held by the
limits, but later emotes wait for them as for any other)`; a refused part-4 room can say `profile: copied (DefaultProfile.tx
could not be checked (type))`. No new log line, no new setting.

**Not checked:** on a phone or on Windows. Whether `BB.Character` is null while a bot is dead (finding 2 now works either way),
whether the game writes a persona knob between two sites on a device (finding 7), how often the "killed the player" reaction is
now held back.

### Build 36 as a whole

**What it contains:** four new default patches on Game.dll, Android and PC, each with its own switches and log lines, and
`McvsVersion.Build` 36:
1. `botmercs` (part 1): every bot prefers an operator no other player of the match plays (the player's included), a dead bot
   re-picks at most once per death, the cooldown swap follows the same order, a rare budgeted same-team duplicate; the
   once-per-start `bots: data` line.
2. `botpersona` (part 2): a play style and a temperament per bot with the aim at each team's average and the difficulty row's
   own knobs kept (the behaviour knobs' effect on strength is not measured), a mood per life.
3. `botemotes` (part 3): calm emotes sent from part 2's tick.
4. `botloadout` (part 4): generated bot profiles, self-checked per room, with build 35's copy as the fallback.

**All defaults (build 36):** `embedded.bots.distinctOperators` true, `avoidPlayerOperator` true, `duplicateOperatorChance` 0.02,
`dataDiagnostics` true, `personalities` true, `personalityJitter` 0.15, `bodyguard` false, `emotes` normal, `emoteProbe` false,
`generatedProfile` true, `loadoutVariety` true, `weaponVariety` false, `cheapUnlock` true; build 35's defaults unchanged
(`embedded.bots.fastSpawn` true among them). The APK's default patch set ends `botspawn,botmercs,botpersona,botemotes,botloadout`;
the PC plan has 28 patches.

**Tests (final, after the review fixes):** all four suites in the foreground with `MCVS_REQUIRE_EMBEDDED=1
MCVS_REQUIRE_REAL_CLIENT=1` (after part 4 Embed was 1661: 198 / 361 / 1102; the review fixes add 12 tests: 2 / 1 / 9):

| Suite | Total | Passed | Failed |
|---|---|---|---|
| Tests | 1680 | 1664 | 16 |
| Embed (Patcher.Pc / other Patcher / the rest) | 1673 (200 / 362 / 1111) | 1670 (198 / 362 / 1110) | 3 |
| PcKit | 64 | 64 | 0 |
| PcSpike | 62 | 61 | 1 |

The 20 failures are the known environmental ones (as on `a6c180d`): 13 need the Android data pack, 2 real-client end-to-end
tests fall back to the synthetic dump, 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed
`TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). ILVerify ran
(not skipped) for each part on both builds. The solution, the embedded DLL against the APK's assemblies and the PC server DLL
build with no error.

**Checks (APK, PC kit, PC end to end):** after a `--no-incremental` rebuild of the solution, the embedded and PC server DLLs,
the patcher and the PC kit (0 errors):
- APK: `mcvs-offline-build36.apk`, sha256 `60b4c702376c7ef6b0d72822db2aa3012d6e9331f7af6142319ae269de58f0c1`, from the
  original 1.17.32 APK with the default patches (the log names `botspawn`, `botmercs`, `botpersona`, `botemotes` and
  `botloadout`). Same key as builds 22-35 (certificate SHA-256 `fc0db84e…7357d16`), so it installs over build 35 and keeps the
  saves; apksigner verify OK. A second build gives the same bytes. Built without `--art-extra art/local`, as builds 33-35.
- PC kit: `McvsOffline.PcKit-build36.zip` (sha256 `6862755e86bf3377fe1ff423a3b66b369bb1460de33bb7e327093928b78fa440`), the
  exe inside `3af5b8b1917fafd93c0513ff912ed45174abf6054a5f280fb0e1898135a933b1`, the PC server DLL
  `a8b297401720fd6adb1226018833cf4cd61891973e5f68a7f0b6bd4d22670e24`. Two publishes give the same bytes.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` (`installed, current`, server build 36, 28 patches ending
  `botspawn,botmercs,botpersona,botemotes,botloadout`). ILVerify of the six patched DLLs against their originals (the patched
  EngineBridge with the patched DLLs and `McvsOffline.Server.dll` among its references): the same findings before and after
  on all six (an empty diff). `install --force` writes the same bytes (only `install.json`'s time and the kit log change);
  `uninstall` leaves the folder identical to the original. No new DLL is redirected in build 36, so an install over build 35
  rewrites only the same six DLLs, the server DLL and the config (not run on Windows).
- The build-36 tests run again on the built tree (BotMerc, BotPersona, BotEmote, BotLoadout, BotSpawn, GamePatchProbe,
  MatchClock, AndroidOutputUnchanged): 200 of 200 passed.

**Device checklist (the next S22 session).** Start from a cool phone; the default settings unless said.
1. **Build 35's checks, if not run yet:** its device checklist above (the `bots: CloseRoom` line, the repeated-save line, the
   pause line, the witnesses, the fastSpawn A/B).
2. **Part 1:** 5 bot matches: send each match's `bots: operators match N` line and the once-per-start `bots: data` line. Did the
   bots visibly play different operators (and different from yours)? A same-team duplicate should be rare (about 1 match in 8
   at most).
3. **Part 2:** in the same matches, the `bots: personas` and `bots: persona results` lines. Did the bots feel different from one
   another (rushers, campers, objective players)? Did they feel easier or harder than in build 35?
4. **Part 3:** first 2-3 matches with "Bot emote test" on (`embedded.bots.emoteProbe` true): do you see and hear the first enemy
   bot's wave and laugh? The `bots: emote probe` and `bots: emotes match N` lines. Then the probe off, 3-5 matches at the
   default level: did anything feel spammy?
5. **Part 4:** each match start's `bots: CloseRoom` line: `profile: generated (...)` or `profile: copied (reason)`, its total
   time against build 35's, and the session's `bots: loadout components` line. Do the bots' skins vary? Do the bots still
   feel as strong? Look at the lobby, the kill feed, the scoreboard and the MVP screen for anything wrong with the bots.
6. **The A/B, one match each (restart after each change):** "Lighter bot profiles" off (`generatedProfile` false: the room line
   says `copied (embedded.bots.generatedProfile false)`), then back on with "Quicker bot operator unlock" off (`cheapUnlock`
   false), then "Bots wear different skins" off; also one match each with "Bots play different operators", "Bot personalities"
   and "Bot emotes" off, for the same comparison.
7. Before copying the logs, put the app in the background (Home): the `[status] at a pause` line closes the session's counts
   and flushes the files. Send the logs.

**Open (build 36):** everything above is unconfirmed on a device; the per-part open items above; the review fixes' "Not
checked" items; `PcInstaller.Witnesses` still
lacks the patches added since build 30; not run on Windows.

## Build 35 (1.5.0, December 2026): the bot spawn reads the human's profile once per room and is timed per phase, patch `botspawn` (part 1); the match-end saves: no change could be proven safe, a diagnostic line instead (part 2); the diagnostics and docs fixes of the build-34 log (part 3)

On `wip/b35` (`McvsVersion.Build` is `35`; it starts from `wip/b34`, open as PR #24, which is stacked on build 33's PR #23).
Build 35 is planned in three parts (agreed with the owner after the build-34 log of the Galaxy S22): (1) a cheaper bot spawn,
timed so that the next log explains the whole stall (below), (2) a cheaper match-end save that never loses progress, (3) the
diagnostics and docs fixes of the build-34 log. Out of scope: the speed of `FromObject` itself, the step gate (still
`always`), the frame rate, LAN, and any change to what is saved or when the game decides to save (part 2 changes a save only
where it proves the result the same). Nothing here is claimed to fix a stall or a hitch before a device log.

### Part 1: the bot spawn reads the human's profile once per room, and every phase of it is timed (patch `botspawn`)

**Why (the owner's build-34 log, Galaxy S22, one bot match; the analysis is kept outside the repository, it holds player
names).** The GS World spawned its 7 bots in one stall of the game thread: a 5716 ms hitch (the STALL line: no game-thread
work item for 5096 ms, the frame clock stood for 4260 ms; the game thread was running in user space at about 97 % of a CPU,
so it was computing, not waiting). From the hitch's start to the first request after it: 5694 ms (build 33: 4602 ms; why it
got slower is not known, see build 34's open items). Logged inside: 7 template reads of `DefaultProfile.tx` (163.6-274.3
ms each, 1336.4 ms in all; their JSON parts 632.4 ms), every one for `GameProfileSection.GetTemplate <- MultiplayerComponent.
GetProfileTemplate <- MultiplayerComponent.CreateBotWithProfile <- GameMatchmakingComponent.SpawnBot <- GameServerComponent.
CloseRoom`, and 28 restores of `MCVS_Meta.xlsx` from memory (4 per bot, 7.4-154.2 ms each, 481.7 ms in all), plus one
`MCVS_Gameplay.xlsx` and one `MCVS_AI.xlsx` restore per bot. About 3.8 s is not logged, and it is spread through every bot,
not one block: one bot of the log, from the end of its template read: 241 ms to its first Meta restore, the 4 restores and
2 "other CRM cells" reloads in 84 ms, 185 ms to the Gameplay restore, 131 ms to the AI restore, 58 ms to the start of the
next bot's read (about 810 ms per bot in all).

**What the decompiled code shows** (Game, Gameloft.Engine and Gameloft.Templates of the APK 1.17.32 and of Steam 1.17.30,
read in a scratch folder, nothing of it in the repository; the four changed methods and `GameProfileSection.GetTemplate` are
the same IL on both builds, fingerprints equal):

- `GameServerComponent.CloseRoom` is an async method; after its `GetRoomInfo` its continuation (on the game thread) runs
  `RemoveExtraHumans(); n = UpdateBotsWithRoomInfo(); while (multiplayer.Bots.Count() < max - members + n)
  gameMatchmakingComponent.SpawnBot(); BalanceTeams();` with no await in between: one synchronous loop.
- `SpawnBot` picks a random connected human, reads its mods power (`ModsMetaComponent.GetBestPowerValue`) and calls
  `CreateBotWithProfile(human, ...)`, which builds the bot's Player object from its template file (`AddGameObjectFromFile`),
  then its profile object `BotProfilesRoot.AddGameObject(GetProfileTemplate(human.Profile), ...)`, then `InitPlayer`, the name,
  `CheatsComponent.AllSignatures`, the three signature lists, the MMR and trophies, `DisableSave`, two `AddCommander`, the two
  `FinishCreate`, `InitBotPlayer` and `OnPlayerListChanged`.
- `GetProfileTemplate(profile)` is `profile.GameProfileSection.GetTemplate()` = `TemplateReader.FromStream(new
  MemoryStream(UTF8.GetBytes(ProfileString)), "DefaultProfile.tx").ReadDefaultTemplate()` (null for an empty, `null` or `{}`
  text): a fresh read of the human's whole profile text for every bot. "DefaultProfile.tx" in the log is only the reader's
  source name; the text is the human's ~620,000-character gameProfile.
- The new `TObject` becomes the bot's profile object: `GameObject.Create` → `template.ToObject<GameObject>(context)`, and the
  object keeps it as its `Template` (and its components their nodes). So every bot needs a tree of its own; sharing one is
  not safe.
- What a read depends on besides the text (`JsonTemplateReader.Load`): a property `@base` binds a node's `DeclaredBase` to a
  template of the TemplateManager (cached, shared; no reference count) or to the read's own local template, and with hot
  reloading (`TemplateManager.SupportsHotReloading` = the engine's `SupportsDataChanged`, a development setting) subscribes
  to its events; a root `@layers` directive makes the read load layer files, merge them into the templates after it and
  release them from the TemplateManager. Everything else in the tree is new nodes, interned names and immutable values.
- The 4 Meta restores per bot are not a bot's own work: `PerUserDatabase.GetDatabase(MCVS_Meta, bot)` creates the bot's
  database (a load), then raises `DatabaseLoaded`, whose handlers in our single process are those of all three Worlds
  (`CRMComponent` and `GameplayCRMComponent` of the client, TS and GS Worlds), each setting a new changer (the "other CRM
  cells (tables 26 -> 25)" and "25 -> 26" lines) and so a reload with `TablesLoaded`. Which changer object the database keeps
  and what the listeners (the typed tables, `ScheduleDataTableController`) did depend on every one of them, so they are not
  provably no-ops: not changed, only timed.

**The change.** New default patch `botspawn` (Game.dll, Android and PC, `patcher/Patches/BotSpawnPatch.cs`):

1. **One read per room.** In `GetProfileTemplate` the `callvirt GameProfileSection::GetTemplate()` becomes `call
   McvsBotSpawn.ProfileTemplate(section)` (the same stack shape). The helper asks `GameDataHooks.BotProfileKey(section)`,
   which returns the section's `ProfileString` (by reflection: the very string object `GetTemplate` reads) only inside a room's
   spawns on the room's thread, with `embedded.bots.fastSpawn` true and a text that cannot declare `@layers` (a scan: a
   literal `@layers"`, an escape inside a name after an `@`, or a `\u0040`; conservative); else null. With a key it reads once
   with the game's own `GetTemplate()`, walks the tree (an IL walk over `DeclaredBase` and the children), keeps the read when
   no node has a declared base, and hands every bot, the first included, `TNode.Copy()` of it, the game's own deep copy (a
   `MemberwiseClone` per node with a new child list and a new annotations dictionary; 'templates' makes it linear for
   objects). The next bot with the same key and section gets a copy without a read. The kept read is never handed out, and
   it is dropped at the start and at the end of every room, so a later room (a new match, a profile saved or loaded since:
   a new string) reads again. A read with a declared base is not kept (every bot of that room reads, and the hook remembers
   the text), as is anything without a key: the switch off, no room (a bot spawned outside `CloseRoom`'s loop:
   `FillWithBots`, a training room), another thread, a text with `@layers`, an empty text, and a missing server DLL (the
   `hooksMissing` latch).
   Why a copy is the same as a read of its own: with no declared base and no layers, a read is a function of its text alone
   (new nodes; names and values are immutable strings, most of them interned by the game's own table, and boxed
   primitives), and `Copy` gives the same nodes, names, types, values, order, parents and annotations; no node is shared
   with another bot or with the kept read (a copy may share an immutable string a read would have made anew). The only other differences are our own log lines: one `templates:
   DefaultProfile.tx read` line per room instead of one per bot.
2. **Timing.** `ldc.i4.s point; call McvsBotSpawn.Mark(int32)` (stack-neutral) in `CloseRoom`'s state machine before
   `RemoveExtraHumans` (the room begins), before the spawn loop, before `BalanceTeams` and after it (the room ends); at
   `SpawnBot`'s first instruction and after its `CreateBotWithProfile` call; in `CreateBotWithProfile` at its first
   instruction and around its calls. `GameDataHooks.BotSpawnMark` charges the time from one mark of the room's thread to the
   next to the phase the first one started (two `Stopwatch` reads and a few array writes per mark, no allocation; marks of
   another thread or without a room are ignored), counts the CRM table restores and parses that ran inside the room, and
   writes one line per room (made-up numbers):
   `[game] bots: CloseRoom 1 spawned 7 bots in 5694.3 ms on thread 'Thread-30' #23 (the game thread); profile template: 1 read
   of a 621276-char text (175.2 ms), 1 check (4.1 ms), 7 copies (810.3 ms); embedded.bots.fastSpawn: the bots share one read,
   each gets its own copy; per phase, all bots together (5690.0 ms): the profile object (AddGameObject from the template)
   2100.4 ms (7), ..., InitBotPlayer 600.0 ms (7), ... (longest first); outside the bots: before the loop (RemoveExtraHumans,
   UpdateBotsWithRoomInfo) 2.1 ms, the loop itself (Bots.Count) 0.3 ms, BalanceTeams 1.0 ms; inside these: CRM table restores
   28 (481.7 ms), CRM file parses 1 (17.5 ms); GC gen0 +12, gen1 +1 during it; a bot 812.9 ms on average, the slowest bot 3
   (920.4 ms) (patch 'botspawn')`. The bot phases: SpawnBot's player pick and mods power, the bot's name and credential, the
   Player object (AddGameObjectFromFile), GetProfileTemplate's own work, the game's reads of the profile text, the checks of a
   read for a declared base, copies of the kept read, the profile object (AddGameObject from the template), InitPlayer,
   AllSignatures, the Player object's FinishCreate, the profile object's FinishCreate, InitBotPlayer, OnPlayerListChanged,
   the rest of CreateBotWithProfile. At most 50 room lines per process; a room that never ended (an exception in the loop)
   gets its line at the next room, up to its last mark. A bot of 1.5 s or more gets its own line with its phases (at most 3
   per room, 20 per process). The `[status]` data-hooks part ends with `; bot spawns: 1 CloseRoom, 7 bots, 5694.3 ms (the
   longest room 5694.3 ms); profile template reads 1, copies 7; embedded.bots.fastSpawn true` (`none timed yet (no CloseRoom
   yet, or no 'botspawn' patch)` before the first).

- **Setting** `embedded.bots.fastSpawn` (default true, both platforms, Settings › Gameplay, "Faster bot spawn", after "Faster
  profile saves", applied at the next start; the host writes it into settings.json and logs `settings embedded.bots.fastSpawn
  true (...)` at every start). Off gives every bot the game's own read (the A/B on the same phone); the timing stays.
- **How much it saves (an estimate, not measured on a phone).** On the development machine (net8, the real assemblies with
  'templates', the 611,274-character unlock-all-shaped test profile) a read takes 32.5-37.4 ms and a copy 21.5-24.0 ms (57-74 %
  of a read, best of 5, two runs). A copy is cheaper but not free: the arrays of more than 1,000 elements (the kill-signature
  lists, the gears) are about half of it, because `TArray.Add` still scans its elements for a conflicting name (the
  'templates' patch makes only `TObject` copies linear). On the S22, where a read took 164-274 ms, 7 reads (1336 ms) would
  become 1 read and 7 copies. With the mean S22 read (191 ms) and the net8 ratio (57-74 %) that is 0.95-1.18 s: about 0.2-0.4
  s less of the 5.7 s stall (an estimate; the check walk of the one read is not counted in it; corrected by the review fixes,
  which found the earlier "0.3-0.5 s" too high). Every bot, the first included, gets a copy, so a room of one bot costs a read,
  the check and a copy: more than the game's one read (about 1.6-1.7 reads by the net8 ratio, plus the walk; offline a room has one human, so
  the key does not change between bots). The device line will say.
- **PC.** Game.dll is already redirected, so the install still writes six game DLLs and seven codeBases; the PC plan has 24
  patches, `botspawn` last. Like the other patches since build 30, `botspawn` has no witness in the `patches:` line (open).

**Evidence (tests).** `RealBotSpawnPatchTests` (real assemblies): the fingerprints of the five methods on both builds and of
the Gameloft.Templates methods the equivalence reads (`TemplatesReliedOnFingerprint`: the reader's `Load`, `ReadTemplate`,
`BindNodes`, `BindBase`; TNode's `Copy`, `CopyNode`, `Add`, `DeclaredBase`, `Nodes`, its `IEnumerable`; `TArray.Add`;
`TValue.Value`'s setter); the exact IL on both builds (the marks 0-3, 4-5 and the 16 of `CreateBotWithProfile` in order, and
the three bodies without them equal to the shipped ones, branches and handlers included; the null-profile branch now runs the
template mark too; `GetProfileTemplate` differs only in its one call; the helper's shape); a patched Game.dll, a server without
either hook and the Steam original on Android are refused; the patch is last in both default plans; ILVerify (Android): the
four changed methods verify before and after (`Methods verified: 4`), and the whole Game.dll has the same 237 findings before
and after, none in a changed method or in the helper. Executed on net8 (Android assemblies, 'templates' applied, the real
`GameDataHooks` as the server, sections built from uninitialised game objects): inside a room 7 bots and one more get trees
equal, node for node, to the shipped code's read of the 611,274-character profile, with one read (`TemplateReads` 1) and no
node shared between them or with the kept read; a bot changing its tree changes no other; the kept read is dropped at the
room's end and a new room reads again; the room line and the status part; 236 documents (the 'templates' edge cases, 200
random ones, an empty `@layers`, `null`, `{}`, a blank text) give every bot of a room the shipped tree or the shipped
exception (217 kept, the local `@base` and the `@layers` one read by every bot); outside a room, a room on another thread,
the switch off (its line says so), a changed text and another section: the game's read; without the server DLL every bot
gets the game's read and the marks do nothing. `ACopyCostsLessThanARead` (the measure above). `BotSpawnHookTests`: the
patch's points equal the hooks' (21), a room of 7 bots gets one line with every phase (longest first, the slowest bot), marks
without a room or of another thread are ignored, a room that never ended, slow-bot lines and their limit, the per-process line
limit, CRM restores and parses counted for the room on its thread only, the key (a look-alike section with the game's protected
`ProfileString`: no room, another thread, no text, a changed text, a refused text, `@layers`, the switch off), 12 spellings of
`@layers` (literal, escaped, in a value, `@layersX`, `@Layers`), 5,000 marks allocate nothing. `AndroidOutputUnchangedTests`
pins build 35's Game.dll (every other file is build 34's); `RealPcPatchTests` has the five PC sites; `RealGameTests` (2 more
notes); `PcHookContractTests` (the two new server members, in the stand-in and the real PC server); the patch lists
(`PatchTests`, `ZipAndSigningTests`, `PatchPlanTests`, `RemovedPatchTests`, `PcBuild20UpgradeTests`, `RealFpsLimitPatchTests`,
`RealFastSavePatchTests`); `SettingsSchemaTests`/`SettingsSchemaPlatformTests` (the key, after `fastSave`, default true, both
platforms); `EmbeddedHostTests` and `PcHostWiringTests` (the key written, the settings line, the status part); the player docs
list the default set.

**Checks.** PC end to end on a temp copy of this machine's partial Steam copy with the real PC server DLL: install (24 patches,
`botspawn` last; six DLLs, the server, install.json, the config). ILVerify of the PC Game.dll (the net452 reference assemblies,
the other game DLLs and the PC server): the four changed methods verify before and after (`Methods verified: 4`), and the
whole assembly has the same single finding before and after (`GameClientComponent.GetHashCodeOfString`, shipped). No APK or PC
kit was built for this part.

**Tests (part 1).** Tests 1671 (1655 passed), Embed 1535 (1532 passed), PcKit 64 (all passed), PcSpike 62 (61 passed); the
solution, the embedded DLL against the APK's assemblies and the PC server DLL built with no error. The 20 failures are the
known environmental ones (also on build 34's `ce4aee8`): 13 need the Android data pack, 2 real-client end-to-end tests fall
back to the synthetic dump, and 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed
`TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). The Embed
suite ran in three foreground runs (Patcher.Pc 194, the other Patcher tests 322, the rest 1019), as one run takes longer than
the 10-minute limit of a foreground command. ILVerify ran (not skipped: Embed's ILVerify tests, `botspawn`'s included, and
PcSpike's `MarkerPatchTests`, 11/11).

**Defaults after this part:** build 34's, plus `embedded.bots.fastSpawn` true and `botspawn` in the default patch sets of the
APK and of the PC install (24 patches on PC).

**Not checked:** on a phone or on Windows (the game was not run). In particular: the cost of a copy against a read on the
phone's Mono (only measured on net8), the cost of the check walk, how often a room spawns a single bot (slower than the game's
read, above), that the human's `ProfileString` is the same string object for every bot of a room (no
save or load runs inside the synchronous loop, by the code; if it changed, the next bot reads again), and where the unlogged
3.8 s goes (the line is the tool for that).

**Checklist (phone, part 1):** one session with the default settings, one bot match: right after the match's single `templates:
DefaultProfile.tx read` line (its callers now name `McvsBotSpawn.ProfileTemplate`), one `[game] bots: CloseRoom 1 spawned 7
bots in … ms` line: `1 read`, `1 check`, `7 copies`, the phases longest first, the CRM restores (28 expected) and the GCs inside
it; compare the bot-spawn hitch and STALL with build 34's 5716 ms, and the read and copy times with the estimate above. Then
one match with "Faster bot spawn" off: 7 `templates: DefaultProfile.tx read` lines, `7 reads … 0 copies … embedded.bots.fastSpawn
false`. A bot of 1.5 s or more gets a `bots: CloseRoom N, bot K took …` line. Send the logs.

**Open (part 1):** the 3.8 s not logged until the device line splits it; copies of large arrays keep the game's conflict scan (a
linear `TArray` copy in 'templates' would roughly halve a copy, by the net8 measure; not done: it changes another patch's
output and every copy of the game); the 4 Meta restores per bot (not provably no-ops); parts 2 and 3; the PC witness lists
(`crmtables`, `jsonnorm`, `templates`, `gsautosave`, `fastsave`, `botspawn`).

### Part 2: the match-end saves: no cheaper save could be proven safe, a diagnostic line instead

**Why (the owner's build-34 log, Galaxy S22).** At the end of the bot match the GS World saved the profile twice in one 2,552 ms
hitch: the match-over save (`GameplayComponent.OnMatchOverAsync`: `FromObject` 791.7 ms, `ToString("j")` 109.9 ms, its
gameProfile POST #122 sent about 1.0 s into the hitch) and, 22 ms later, the CloseConnection save (`GameServerComponent.CloseConnection`
→ `SaveAndReleaseProfile`: `FromObject` 1000.3 ms, `ToString("j")` 115.5 ms). The second made the same 622,242 characters as the
first, but its check compared them with the text saved before the match (617,068 characters) and answered "modified": the server
had answered #122 (in 348 ms) while the second `FromObject` ran, and the game thread had not handled that answer yet. Its own save
(`SaveImplementation`) then found the first save's text saved ("the same text", no gameProfile POST), and its `DoSaveProfile`
went on to a second merge of the standard, snapshot and matchers sections (#127, 18,665 characters, sent 16 ms after #126). Build 33
did the same (#135 and #136; both texts 621,276 characters, the second a `jsonnorm` cache hit).

**What the decompiled code shows** (Game, Gameloft.Engine, Gameloft.OnlinePlatform and Gameloft.Util of the APK 1.17.32, read in a
scratch folder, nothing of it in the repository):

- `PlayerProfileComponent.DoSaveProfile`: `ResetAutoSaveTimer()`; `GameProfileSection.FromGameObject` (`FromObject`, then
  `ToString("j")` into `ProfileString`); `UpdateLoginStats` (it returns at once outside the TS World); then, only if
  `GameProfileSection.IsModified`: `await Save(...)`, `GetStandardProfile`, `PrepareStandard`, the snapshot section and
  `PrepareSnapshot`, `PrepareMatchers`, `ProfileSection.SaveSections` (one merge of the sections whose text changed); then, whatever
  the answer, `ProfileSaved` and the CRM refresh.
- `ProfileSection.Save` runs `SaveImplementation` through the section's `NonConcurrentTask` (a semaphore of one): one save at a
  time, in order. `SaveImplementation` checks `IsModified` again, sends the POST and sets `SavedProfileString` to the text it sent
  only after a 200; a non-200 throws (`GameProfileSection.SaveImplementation` catches only a 412, and reloads), a cancellation is
  swallowed; in both cases `SavedProfileString` keeps the older text.
- `MainProfileComponent.PrepareStandard` (the base of `PlayerProfileComponent`'s) adds the play time since the last save to the
  standard section's `total_playtime` and starts the clock again (`Reset`: `TotalPlayTimeSaved +=` that time). So each
  `DoSaveProfile`'s merge carries the play time up to its own `PrepareStandard`.

**Why the CloseConnection save is not made to see the match-over save's text as the saved one (option a).**

1. When the CloseConnection check runs, the match-over POST is in flight. Counting its text as saved at that point answers "not
   modified" before anyone knows whether it succeeds. If that POST fails, the CloseConnection save is today exactly the retry: its
   own `SaveImplementation` still sees the older saved text, answers "modified" and sends its text (the same characters). With the
   change nothing would send it again, and the match's result would be lost. Waiting for the answer before deciding is what the
   game already does in `SaveImplementation` (it runs after the match-over save, in order), so the gameProfile is not sent twice
   today: both logs show "the same text" there and no second gameProfile POST.
2. The second merge is not a duplicate. #127 carried a `total_playtime` 0.21 s higher than #126's (build 33: 0.24 s higher in #136
   than in #135; the rest of the first ~4,700 characters the logs show was the same, the rest of the bodies is not in the logs).
   That is the play time between the two `PrepareStandard` calls, and the TS World built on it: its resume merge (#136 of the
   build-34 log) sent #127's value plus the TS's own time (16.9 s more). A "not modified" answer at the CloseConnection check also leaves
   out that save's merge, so the server's `total_playtime` would lose that time for good at every match end (and any field
   `PrepareMatchers` fills differently at the CloseConnection, for example `LastMatchAvgPing` from a connection being closed;
   not visible in the logs). That changes what is saved, so it is not done.
3. Ordering the CloseConnection save after the match-over save's end does not help: its `FromObject` would then run after the
   match-over save's `PrepareStandard` has changed `TotalPlayTimeSaved` (a property of the profile component), so its text would
   very likely differ and it would send a second full gameProfile POST, with the same `FromObject` cost.

**Why the CloseConnection `FromObject` is not skipped (option b).** A skip is safe only if nothing that `FromObject` reads can
change between the two saves. `FromObject` (`TemplateActivator.CreateTemplate`) converts the whole profile GameObject through the
template converters: its components and their properties, lists, dictionaries and nested objects. Between the two saves the game
thread runs the rest of the match-over work item, the other work items of that frame and the CloseConnection handler
(`RemovePlayerConnection(..., replaceByBot: true, ...)` and more) before `SaveAndReleaseProfile`. The engine's change notification
(`NotifySet`) covers only the synced properties that use it; a list or dictionary changed in place, or a plain setter, raises
nothing, so there is no dirty signal that proves "no write". Both logs had the same text at the CloseConnection save (build 33
621,276 characters, build 34 622,242): a skip would have been right twice, which does not show it is always right. What would be
needed: a write barrier over every member the converters read (an IL probe on the setters and collections of every component type
of the profile, out of scope), or a proof that no game-thread work between the two saves can touch the profile; until then the
cost stays (about 1.1 s per match end on the S22: `FromObject` 1000.3 ms and `ToString` 115.5 ms in this log), and only a faster
`FromObject` (out of scope for build 35) would reduce it.

**The change: a diagnostic line, nothing else.** `GameDataHooks.ProfileModified` (the `fastsave` hook, Android and PC, with the
switch on or off) now hands every check of a gameProfile text of 16,384 characters or more to `RepeatedText`, which remembers per
section (a `ConditionalWeakTable`: forgotten with the section) its last new text, the identity of the saved text that text was
first compared with and whether the two differed. A save's first check (`DoSaveProfile`, right after `FromGameObject`) brings a
new text object; its second (`SaveImplementation`) the same object again. A new text is compared with the section's previous one
(ordinal: 0.07 ms for 622,242 characters on the development machine; corrected by the review fixes: a new text of the same
length as the saved one gets up to three full ordinal compares at its first check, `fastsave`'s own, the diagnostic's change
check against the saved text and its compare with the previous text, estimated at a few ms on the phone in all), and the line says
whether a skip of its `FromObject` would have kept the same text and whether it was compared before the previous save's text had
become the saved one (the saved text is still the very object the previous text was compared with, and that one was a change).
Made-up numbers:

`[game] profile: repeated save in the GS World: its new gameProfile text is the same as the previous save's (622242 chars; FromObject
1000.3 ms, ToString 115.5 ms; 1223.8 ms after the previous one): a skip of this FromObject would have kept the same text; the previous
save's text was not the saved one yet (its POST not answered yet, or it failed), so this save compared with the older saved text
(617068 chars); its own save checks again once the previous one is done (diagnostic only: nothing is skipped)`

A new text that differs gets a line only when it was compared that way (`... is not the same as the previous save's (N chars, the
previous M chars, first difference at char K; ...): a skip of this FromObject would have lost a change; ...`); a text the same as
the previous one compared with an up-to-date saved text ends with `the previous save's text was already the saved one`. Ordinary
saves (a new text after a saved one) get no line. At most 20 lines per process. The `[status]` data-hooks part gets, after the
`fastsave` part: `; repeated saves: 1 new gameProfile text after an earlier one of the same section: 1 the same as the previous
(1115.8 ms of FromObject and ToString), 0 other; 1 checked before the previous save's text was the saved one (then 1 found it saved,
0 sent again)` (`found it saved`: the save's own check found the previous save's text saved, so no gameProfile POST; `sent again`:
it did not, so the save was sent, the game's retry); `none yet (no second large gameProfile text of a section, or no 'fastsave'
patch)` before the first. The memory it keeps: one profile text per gameProfile section (a reference, no copy; the section usually
still holds it as its saved text). Without the `fastsave` patch there is no line.

**What changes on the wire: nothing.** No request appears or disappears, and every `IsModified` answer is the one the code without
the diagnostic gives (tests below). No IL change, no new setting, no change on PC beyond the same lines.

**Evidence (tests).** `RepeatedSaveHookTests` (look-alikes, 5): the match-end sequence (the match-over save's two checks, the
CloseConnection save's text the same characters in a new string, compared with the same old saved text: "modified", one line with
its World, `FromObject` and `ToString` times, then its own check after the first save was answered: "the same text", `1 found it
saved`); the failure path (the first save failed, the saved text did not move: the second save's own check is still "modified",
`1 sent again`; with the switch off the same line and the game's compare for every check); an ordinary save gets no line, the same
text as a saved one says `already the saved one`, another text compared too early says `would have lost a change` with the first
differing character; only large gameProfile texts count, the 20-line limit, `Reset`; each section has its own history.
`RealFastSavePatchTests.TheMatchEndSequenceKeepsTheShippedAnswers` (the game's own `GameProfileSection` and `ProfileSection.IsModified`,
patched and shipped): the same sequence gives the shipped answers at every step (`True, True, True, False` when the first POST was
answered, `True` four times when it failed), with the switch on and off; four lines and the status counts. `FastSaveHookTests`'
first test now counts only its `json normalize` lines (its one section repeats texts, so it also gets `profile: repeated save` lines).

**Tests (part 2).** Tests 1671 (1655 passed), Embed 1541 (1538 passed; 6 new), PcKit 64 (all passed), PcSpike 62 (61 passed);
the solution, the embedded DLL against the APK's assemblies and the PC server DLL built with no error. The 20 failures are the
known environmental ones (as in part 1): 13 need the Android data pack, 2 real-client end-to-end tests fall back to the synthetic
dump, and 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`,
`TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). The Embed suite ran in three foreground runs
(Patcher.Pc 194, the other Patcher tests 323, the rest 1024). ILVerify ran (not skipped: the `IlVerifyAcceptsThePatchedMethods`
tests, `fastsave`'s `Methods verified: 3` among them, and PcSpike's `MarkerPatchTests`); no patched IL changed in this part.

**Defaults after this part:** part 1's (no new patch, no new setting).

**Not checked:** on a phone or on Windows. The cost of the compare on the phone's Mono (estimated). Whether the CloseConnection
save's text is the same as the match-over save's at every match end (the new line says, per match).

**Checklist (phone, part 2):** one bot match with the default settings, back to the menu. In bootstrap.log, right after the GS
CloseConnection save's `json normalize: skipped: ... the lengths differ: modified` line, one `profile: repeated save in the GS World:
its new gameProfile text is the same as the previous save's (...): a skip of this FromObject would have kept the same text; the
previous save's text was not the saved one yet (...)` line, then the `the same text: not modified` line of its `SaveImplementation`;
the `[status]` part `repeated saves: 1 new gameProfile text ...: 1 the same as the previous (...), 0 other; 1 checked before ...
(then 1 found it saved, 0 sent again)`. The TS World's saves (handshake, pause, resume) normally get no line. A `... is not the same
as the previous save's ...: a skip of this FromObject would have lost a change` line at a match end would show that a skip is not
safe; a `sent again` count would show a failed save retried as before. Several matches with `the same` at every match end support,
but do not prove, a later skip.

**Open (part 2):** the CloseConnection save's `FromObject` and `ToString` (about 1.1 s per match end) until a write barrier or a
faster `FromObject` makes a skip provable; the docs of build 34 part 3 still expect one `the same text` line for the CloseConnection
save where the log shows `modified` then `the same text` (corrected in part 3).

### Part 3: the diagnostics and docs fixes of the build-34 log

**Why (the owner's build-34 log, Galaxy S22, one bot match; the analysis is kept outside the repository, it holds player
names).** The log answered most of build 34's questions but left some of its own: the last `[status]` line came 26 s before
the log ended, so 2 hitches (2,456 ms in the menu among them), the resume save, a listener fault, 2 `fastsave` decisions and 4
summarized request lines were in no counter, and how the session ended could not be told; the first HITCH snapshot of the
start (the TS's pause save at Play) had an empty list of busiest threads, as in build 33; the `[exit]` history printed times
without a zone that were UTC (read as local times they were hours off); build 33 had written an exception file
that no bootstrap.log line named; the Android patch probe named only `store` and `inbox`, so `gsautosave` and `fastsave` were
seen only from their hook lines; in combat at thermal "moderate" the big cores read 1324/1401 MHz, after the match at the same
status up to 2112/2284, and nothing said whether a cap or low demand held them there or which core the game thread ran on; the
status line's `json normalize 3 large ones computed` did not say which sections; and some wording was wrong or unclear (below).

**The changes (no IL change, no new setting; both platforms unless said):**

- **A status line at each pause** (`GameThreadWatchdog.Paused`, `EmbeddedHost.StatusAtPause`). The watchdog already read
  `GameApplication.Interrupted` (set by the game's `OnAppMinimized`: Android's onPause) and `suspendUpdateInBackground` (the
  same on PC, a minimized window) for its hitch probe; it now reads them every poll and, at the poll that first sees the game
  go to the background, calls `Paused` once, on its own thread; staying in the background calls it no more, coming back and
  going again calls it again. A lease (the MCVS Encore page opened: the game loop paused on purpose) calls it once too, and
  counts as the same pause when the activity is in the background under it. The host then writes the status line with its
  reason and flushes the log files (at most 1 s, on the watchdog thread): `[status] at a pause (the game went to the
  background): boot: ...; watchdog: ...` (the same parts as every status line) or `[status] at a pause (paused: MCVS Encore page
  open): ...`. At most 100 per process. So a session closed from the background (the swipe away is the usual end) has its last
  minutes counted, and its logs on disk. The regular status lines are unchanged (every 60 s for 10 minutes, then every 10
  minutes). Not done: a line on a long quiet period (a match is quiet too, so quiet is no end; the pause line covers the end of a
  session) and on PC at exit (nothing runs at a normal exit of the PC game: `WindowsExit`; a minimized window gives the pause
  line, and the settings page's restart opens the page first, which gives it too).
- **The first HITCH snapshot's busiest threads** (`GameThreadWatchdog.Baseline`). The busiest threads are the CPU time each
  thread used since the previous snapshot; the first snapshot had no previous one, so its list was empty. The watchdog now
  reads every thread's CPU time once without a line (`IThreadSnapshot.Busiest` for 0 lines) at its start and when the hitch
  probe is armed (the first GS lobbyconfigs request), so the first snapshot lists the threads busy since the arming (the TS
  pause save at Play, about 0.7 s later in the build-34 log). Linux `/proc` and the Windows thread list alike; for 0 lines the
  `/proc` snapshot reads each thread's `stat` only (no `comm`, `wchan` or `syscall`).
- **The `[exit]` history in UTC** (`LogRetention.ExitTime`, `Android/ExitReasons.cs`): `[exit] how the last 5 game processes ended
  (newest first; times in UTC):` and `pid 12345 2026-12-16T22:10:05Z OTHER ...` (made-up numbers), the same form as the stamp of
  every bootstrap.log line. Build 34 called `ToLocalTime()` and printed no zone; the game's Mono on the owner's phone gave UTC.
- **Exception reports in bootstrap.log** (`CrashReporter`). A written report (`crash-*.txt`, `exception-*.txt`) gets
  `[crash] report written: exception-20261217-043512-123-1.txt in the logs folder (not fatal; 1 this start)` (or `fatal`), before
  the logs are flushed, so it is in the file; a report that cannot be written gets `[crash] cannot write a report file in the
  logs folder: IOException`. The status line's `native online SDK init calls: ...` part now always ends with `, exception reports
  written: 0` (`1 (the last exception-....txt)`, `, 1 could not be written`), so a log without a report line shows that none was
  written. The text still goes to logcat as before.
- **Patch witnesses** (`GamePatchProbe.LaterWitnesses`, `DescribeWitnesses`, `EmbeddedHost.ProbeLaterPatches`). One line names
  the patches no boot line named, from the classes they add to the loaded assemblies: `[embedded] patch witnesses: botmove no,
  crmtables yes, jsonnorm yes, templates yes, gsautosave yes, fastsave yes, botspawn yes` (Android's default APK: `botmove` is
  not in it). It is written once, from the status thread before a status line (or at a pause), when every assembly they live in
  is loaded (Gameloft.OnlinePlatform loads with the first profile, so normally before the first status line), or with what is
  loaded at the 10th try (`unknown (Gameloft.OnlinePlatform not loaded yet)`). On PC install.json's list applies:
  `off (not applied)` for a patch the install did not apply, `NO` (and the line is a WARN) for one it applied whose class is
  missing; the `[boot] patches:` line and its NOT ACTIVE check are unchanged, and `PcInstaller.Witnesses` (the kit's install and
  verify) do not have these seven (open). The `store` and `inbox` line of the Android boot is unchanged.
- **The bots status part says which case applies** (`GameHooks.NoRampCallReason`, by the `botmove` witness): `bots: no MoveTo
  ramp calls: no 'botmove' patch in this install (optional in the APK, a default on PC)` (review fix: it said "in this build
  (optional, not in the default APK)", wrong on PC), `bots: no MoveTo ramp call yet (the 'botmove'
  patch is in; no bot has started from rest yet)`, or, before the witness line, `bots: no MoveTo ramp call yet (no bot match yet,
  or no 'botmove' patch: its witness is not read yet)`. The build-34 log said "no bot match, or no 'botmove' patch" all through its
  7-bot match: the first case.
- **The device lines (Android)** (`DeviceState.cs`, read by the watchdog thread only, as before):
  - each cluster's `scaling_max_freq` (the cap the kernel's governor and the thermal and power drivers set now), from the same
    folder as its `scaling_cur_freq`, tried at the start like the rest: the first line says `..., their caps now from
    scaling_max_freq` (or `the caps now of 2 from scaling_max_freq (...: permission denied)`, or `caps not readable (...)`);
  - the CPU the game thread last ran on: field 39 (`processor`) of `/proc/self/task/<tid>/stat` (the watchdog gives the monitor
    the game thread's tid; the fields are counted after the last `)`): `; the game thread's CPU from /proc/self/task/<tid>/stat
    (field 39)` in the first line;
  - the `[status]` part and each HITCH snapshot's `device:` line: `device: thermal moderate, headroom 0.93 (read 3.2 s ago); cpu
    MHz 844/1324/1401 of 1785/2496/2995, cap 1785/1324/1401; game thread on cpu 5 (cluster 4-6) (read 0.4 s ago)` (made-up
    numbers). A cap under the highest says the cluster is held down; a frequency under a cap at the highest says low demand.
    `cpu ?` when the game thread's stat was not readable, `-` for a cap not readable this time. The headroom is read at most
    every 5 s (Android answers NaN when asked faster): when it is a second or more older than the rest of the reading, it gets
    its own age (the build-34 checklist's "read 0.0 s ago" for a HITCH line was wrong: a hitch reads the device again only when
    the cached reading is over a second old, so the build-34 log's first one said 0.3 s, and its headroom could be up to 5 s
    old);
  - each `frames:` line's `device:` part: `..., lowest cap 1785/1324/1401; the game thread's CPU per read: cluster 4-6 30,
    cluster 7 21, not known 2 (53 reads)`.
  Bounded: one more small sysfs read per cluster and one `/proc` read per reading (every 5 s and at each hitch).
- **The large normalizes by section** (`GameDataHooks.ProfileModified`, `CountNormalize`). When `IsModified` hands its two texts
  to the game's compare (the `fastsave` hook's answer 2, the switch on or off), the large normalizes (16 K characters or more)
  of those very strings on that thread count for the section's type: `json normalize 3 large ones computed (59.4 ms), 5 from the
  cache (texts of 16 K chars or more, only those of 64 K or more get a line; by the section whose ProfileSection.IsModified asked:
  MatchersSection 2 computed, 3 from the cache, StandardProfileSection 1 computed, 2 from the cache; other strings 0 computed, 0
  from the cache (no 'fastsave' patch, or not from IsModified))` (made-up section names: the log will give the real ones; at most
  16 names).
- **Wording.**
  - `[game] match 1 began: a GS World was created (World #3 of this start, its headless World 2, server type gs)`: numbered like
    the `physics: server (headless) World #3` line just before it (build 34 said `headless World 2` for that same World).
  - GameObject's default template: `[game] templates: GameObject's default template, not a profile save: TObject.FromObject(GameObject)
    in the ? World, for ...; FromObject 47.4 ms; built once per process, not counted as a save` (it used `profile:`, the prefix
    of the per-match closing lines).
  - The quiet line: `[boot] +66.264 s quiet: no request for 10 s since ...; last milestone '...' (normal in the main menu and during
    a match, which makes few requests; during the loading screen it means the game waits for something: see the watchdog lines)`.
  - `MatchClock`'s doc comments now quote the text it writes (`Span`: "from the creation of its GS World until ...", `Describe`:
    "matches: 2, now match 2 (its GS World created 35.2 s ago)").
- **Docs.** Build 34's checklists corrected in place, each marked: the GS CloseConnection save gives a `the lengths differ:
  modified` line (its `DoSaveProfile`) and then a `the same text: not modified` line (its `SaveImplementation`), not one `the same
  text` line (part 2 changed nothing there; see its section); the closing lines come `profile:`, then `physics:` (the same
  millisecond), then `frames:`; a HITCH line's device reading is under about a second old, not 0.0.

**Evidence (tests).** `WatchdogHitchTests`: `EachPauseOfTheGameLoopCallsPausedOnceOnTheWatchdogThread` (a running watchdog on a
look-alike game loop: going to the background calls it once with "the game went to the background", six polls more in the
background none, back and away again once more, a lease once however often renewed, every call on `mcvs-watchdog`, no HITCH
while in the background), `TheBusiestThreadsGetABaselineAtTheStartAndWhenTheProbeIsArmed` (the calls for 0 lines at the start
and at the arming, then the first snapshot's 12 and its line), `TheProcSnapshotsBaselineGivesTheNextCallItsBusiestThreads` (the
real `/proc` snapshot: a baseline call gives nothing, the next call lists a busy thread), and the device test with caps and the
game thread's CPU (a synthetic stat for the fake game thread's tid: `game thread on cpu 7 (cluster 7)` in the HITCH line, the
headroom's own age when older, `lowest cap` and `the game thread's CPU per read` in the `frames:` line). `DeviceStateTests`:
`TheGameThreadsCpuIsField39OfItsStat` (synthetic stat lines, a name with spaces and parentheses, short and malformed lines),
`TheCapsAndTheGameThreadsCpuAreReadWithTheFrequencies` (the first line, no tid yet `cpu ?`, a throttled phone `cap
1785/1324/1401; game thread on cpu 5 (cluster 4-6)`, a cap not readable `-`, the period's lowest cap and clusters, a stat not
readable `not known`), `APhoneWithoutReadableCapsShowsNoCap` (some caps denied, none at all), the headroom's age, and the
first-line expectations with `caps not readable`. `FastSaveHookTests.TheLargeNormalizesAreCountedBySectionInTheStatusLine` (a
`MatchersSection` look-alike: 2 computed and 2 from the cache for it, another string apart, the same characters after a "not
modified" answer not the section's); `GameDataHooksTests` (no section: all "other strings"). `DiagnosticsTests.
AWrittenReportGetsALineInBootstrapLogAndACountInTheStatus` (the line before the flush, the count and the last file's name, a
folder that cannot be written). `GamePatchProbeTests`: `TheLaterWitnessesAreTheClassesThePatchesAdd` (the seven ids, assemblies
and classes equal the patch classes' constants) and `TheLaterWitnessesAreReadFromTheLoadedAssemblies` (fixture assemblies: yes,
no, not loaded yet; install.json's list: `off (not applied)`, `NO` and the problem flag; the answers kept for the bots' part).
`BotHooksTests.TheBotsPartSaysWhetherTheBotMovePatchIsIn`. `EmbeddedHostTests` (the host wires `Paused`, a pause writes `[status]
at a pause (the game went to the background): boot: ...` into bootstrap.log, the witnesses line is written once, `exception reports
written:` in the status). `LogRetentionTests` (`ExitTime` of a UTC, a local and an unspecified time). `BootTraceTests.
TheQuietLineSaysAMatchIsQuietToo`. `MatchClockTests` and `ProfileSaveLineTests` (the new texts); `PcHostWiringTests` (the bots part).

**Tests (part 3).** Tests 1672 (1656 passed; 1 new), Embed 1552 (1549 passed; 11 new), PcKit 64 (all passed), PcSpike 62 (61 passed);
the solution, the embedded DLL against the APK's assemblies and the PC server DLL built with no error. The 20 failures are the
known environmental ones (as in parts 1 and 2): 13 need the Android data pack, 2 real-client end-to-end tests fall back to the
synthetic dump, and 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed
`TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). The Embed suite
ran in three foreground runs (Patcher.Pc 194, the other Patcher tests 323, the rest 1035). ILVerify ran (not skipped: the
`IlVerifyAcceptsThePatchedMethods` tests print `Methods verified` for every patch, and PcSpike's `MarkerPatchTests` passed); no
patched IL changed in this part.

**Defaults after this part:** part 2's (no new patch, no new setting).

**Not checked:** on a phone or on Windows. In particular: that the game's `OnAppMinimized` sets `Interrupted` when the app goes
to the background on the S22 (the watchdog's hitch probe has relied on it since build 30, not seen in a log yet) and that the
pause line reaches the file before Android freezes the process (the flush waits at most 1 s); that the S22 lets the game read
`scaling_max_freq` (SELinux; `scaling_cur_freq` of the same folder was readable in the build-34 log); the section names the
normalize counter will show.

**Checklist (phone, part 3):** in one session: the `[embedded] patch witnesses: botmove no, crmtables yes, jsonnorm yes, templates
yes, gsautosave yes, fastsave yes, botspawn yes` line before the first status line; the first `[watchdog] device:` line with
`their caps now from scaling_max_freq` (or why not) and `the game thread's CPU from /proc/self/task/<tid>/stat (field 39)`; the
first HITCH snapshot after the probe is armed (the pause save at Play) lists busiest threads; every `device:` part has `cap
.../.../...` and `game thread on cpu N (cluster ...)`; in combat compare the big clusters' MHz with their cap (a cap under the
highest: throttled; a cap at the highest: low demand); `match 1 began: a GS World was created (World #3 of this start, its
headless World 2, ...)` right after `physics: server (headless) World #3`; the boot's `templates: GameObject's default template,
not a profile save` line; the `[status]` lines' `exception reports written: 0` and `bots: no MoveTo ramp calls: no 'botmove'
patch in this install`; the `json normalize ... large ones computed (...)` part names the sections. Put the app in the background
before copying the logs: one `[status] at a pause (the game went to the background): ...` line, with the session's last hitches
and saves counted; at the next start the `[exit]` lines in `...Z` form. Opening the MCVS Encore page gives one `[status] at a
pause (paused: MCVS Encore page open)` line. Send the logs.

**Open (part 3):** the seven later witnesses in `PcInstaller.Witnesses` (the kit's install and verify: they change the install
check and its real-files tests, left for a PC round); a status line at a long quiet period or at the PC's exit (no hook); the
GPU frequency and the battery temperature (as in build 34).

### Review fixes (after part 3)

Two reviews of parts 1 to 3 (`ce4aee8..d00d63d`) found no correctness bug in the bot spawn's equivalence or in the match-end
saves (both re-checked the decompiled code, the fingerprints on both builds and the device log's numbers). What they found, and
what was done (each finding checked against the code, the decompiled game code and the logs first):

- **An exception in the bot loop left the room open** (both reviews; real). `CloseRoom` wraps its whole body in `try { ... }
  catch (Exception) {}` (decompiled `GameServerComponent.CloseRoom`; in its state machine the handler is `pop; leave`). An
  exception in `SpawnBot`, `CreateBotWithProfile` or `BalanceTeams` skipped the room's end mark: the hook's room stayed active
  on the game thread and the IL kept the whole profile read (40,000+ nodes) and the GS World's section until the next
  `CloseRoom`; a later bot of that thread (`FillWithBots`) was counted into that room and got a key. Fixed with a new mark,
  `RoomFailed` (21), right after the catch's `pop` (`patcher/Patches/BotSpawnPatch.cs`; the catch is found as the innermost
  `catch (System.Exception)` around the loop and must be `pop; leave`, or the patch refuses): `Mark` now empties the cache on 0,
  3 and 21, and `GameDataHooks.BotSpawnMark` ends the room there with its line, `... up to an exception the game caught in
  CloseRoom (its catch ran before the room's end: the loop or BalanceTeams threw) ...`. A catch without a room on that thread
  (an exception before the bot spawns, or after the room ended) does nothing. The game's own handling is unchanged (the
  handler still swallows the exception). The other suggestion (clear the cache whenever the key is null) is not needed with it.
- **The cache hit read the static `master` twice** (both reviews; real, theoretical today). `ldsfld master; brfalse ...;
  ldsfld master; callvirt Copy`: a `Mark(0)` or `Mark(3)` on another thread between the two loads would have thrown a
  NullReferenceException into the bot spawn (swallowed by `CloseRoom`'s catch: the rest of the room not spawned). Now the field
  is loaded once into a third local, tested and copied from there. The cache still assumes one room thread at a time (the hook
  hands keys only to the thread whose `RoomBegin` started the room; there is one GS World).
- **The gain estimate did not match its own numbers** (both reviews; real). 7 reads (1336 ms, a mean of 191 ms) becoming 1 read
  and 7 copies at 57-74 % is 0.95-1.18 s: about 0.2-0.4 s less, not 0.3-0.5 s (that needed the fastest read as the per-read
  cost), and the check walk is not counted. Corrected in the header, part 1, "Build 35 as a whole", PLAYER-SETUP.md ("57 to 74
  %", "0.2 to 0.4 s") and PLAYER-SETUP-PC.md; part 1's commit message keeps the old figure (no history rewrite).
- **A room of one bot is now slower than the game's read** (both reviews; real, by design). Every bot, the first included, gets a
  copy (the bot owns its tree, and the read must be kept unchanged for the next bot), so one bot costs a read, the check walk
  and a copy (about 1.6-1.7 reads by the net8 ratio, plus the walk). Said in part 1, ARCHITECTURE.md and the player docs. Not
  changed: the alternative of handing the first bot the read and keeping a read from the second bot on costs 2 reads and 6
  copies for 7 bots (more than now, by the net8 ratio), and the hook cannot know a room's bot count in advance. Offline a room
  has one human, so the key does not change between bots and the cache is not thrashed.
- **No test that `RoomBegin` alone empties the cache** (review 1; real gap). New `RealBotSpawnPatchTests.
  ARoomBeginAloneOrCloseRoomsCatchEmptiesTheKeptRead`: a room that never ended, then `Mark(0)`: the kept read is gone, the next
  bot reads again (`TemplateReads` 2) and a new object is kept; then `Mark(21)`: the cache is empty, the line says so, a later
  bot of that thread gets the game's read and nothing is kept; a catch without a room writes nothing.
- **`@layers` in a single-quoted name was missed** (review 2; real, negligible in practice). Newtonsoft's `JsonTextReader`, the
  reader of a `.tx` text (decompiled `JsonTemplateReader`: `new JsonTextReader(...)` for the JSON format; `TemplateReader`
  registers it for `.tx`), takes `'...'` names too (`ParseProperty`: `"` or `'`; an unquoted name cannot start with `@`).
  `GameDataHooks.DeclaresLayers` now stops at the next quote of either kind; the theory has 3 more cases and the real-reader
  edge cases a single-quoted `@layers` document (never kept, every bot gets the shipped tree).
- **The pause lines are not always on** (both reviews; real, docs). They come from the watchdog thread (`GameThreadWatchdog.Paused`
  is set only where the watchdog is created, and no watchdog is created with `diagnostics.watchdog` false). "Defaults" now says so.
- **A save's own check after the next save's first check counted as a new text** (review 2; real, diagnostic only). In the order
  A1, B1, A2 (A's `SaveImplementation` queued behind B's `DoSaveProfile`), A2 was compared with B as a "new" text: a spurious
  `... is not the same ... would have lost a change` line and inflated counts. `RepeatedText` now also remembers (weakly) the text
  before the last one, and a recheck of it is neither new nor counted. New `RepeatedSaveHookTests.ARecheckOfTheTextBeforeTheLastIsNeitherNewNorCounted`.
- **No ILVerify test of the PC Game.dll with `botspawn` alone** (review 2; partly real). `RealPcPatchTests.
  IlVerifyFindsWhatTheOriginalsHaveAndNothingMore` already verifies the whole PC Game.dll patched with every PC patch
  (`botspawn` included) against the shipped findings; the per-method check was manual. New `RealBotSpawnPatchTests.
  IlVerifyAcceptsThePatchedMethodsOnPc`: the four changed methods verify before and after (`Methods verified: 4`), and the whole
  assembly has its one shipped finding before and after, none in a changed method or in the helper.
- **Wording and comments** (real, fixed): the bots status part said "no 'botmove' patch in this build (optional, not in the
  default APK)" on PC too, where `botmove` is a default the install may leave out; it now says `no 'botmove' patch in this install
  (optional in the APK, a default on PC)`. `DescribeBots` got its summary back (it had been put above `NoRampCallReason`).
  `BotSpawnPatch`'s class comment said 'templates' makes `Copy` linear: only for objects, arrays keep `TArray.Add`'s scan.
  README.md, ARCHITECTURE.md and ROADMAP.md called the CloseConnection save "the game's retry": it is an independent save that
  acts as the retry when the first one fails. Part 2's compare cost said one ordinal compare: a new text of the saved text's
  length gets up to three (`fastsave`'s own, the change check, the compare with the previous text). `WindowsThreads.Busiest`
  with 0 lines still returned the game thread's line (harmless, the result was ignored): it now returns no line, as
  `IThreadSnapshot` says (`WindowsThreadsTests.ZeroLinesOnlyTakesTheBaseline`).

**Changed output.** Game.dll (Android and PC) differs from part 3's: the `RoomFailed` mark in `CloseRoom`'s catch, the third
case in `Mark`, the third local of `ProfileTemplate`; `AndroidOutputUnchangedTests` pins the new file and method values (the
reference tables are unchanged). The fingerprints of the original methods are unchanged. Every other file is part 3's.

**Tests (review fixes).** Tests 1672 (1656 passed), Embed 1560 (1557 passed; 8 new: 2 in `RealBotSpawnPatchTests`, 1 test and 3
theory cases in `BotSpawnHookTests`, 1 in `RepeatedSaveHookTests`, 1 in `WindowsThreadsTests`), PcKit 64 (all passed), PcSpike 62
(61 passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built with no error. The 20
failures are the known environmental ones (as in parts 1-3, and on build 34's `ce4aee8`). The Embed suite ran in three
foreground runs (Patcher.Pc 194, the other Patcher tests 325, the rest 1041). ILVerify ran (not skipped): `botspawn`'s
`Methods verified: 4` on Android (237 shipped findings before and after) and on PC (1 before and after), and PcSpike's
`MarkerPatchTests` (11/11).

**Checklist (phone, review fixes):** nothing new to do; in the bot match's `bots: CloseRoom` line, no `up to an exception` (that
would mean the game's own bot loop threw, which build 34's log did not show) and the `bots: no MoveTo ramp calls: no 'botmove'
patch in this install ...` wording in the status lines.

**Not checked:** on a phone or on Windows. A real exception in the bot loop (only simulated by the marks in the tests).

### Build 35 as a whole

**What it contains:** part 1 (patch `botspawn`, Android and PC: the bots of one `CloseRoom` share one read of the human's
profile text, each with its own copy, and every phase of the bot spawn is timed in one `bots: CloseRoom` line per room, which
ends at `CloseRoom`'s own catch when the loop throws (review fix); switch `embedded.bots.fastSpawn`), part 2 (no change to the match-end saves could be proven safe; a `profile: repeated save` diagnostic
line and status part instead; no IL change, no setting) and part 3 (the diagnostics and docs fixes above; no IL change, no
setting). `McvsVersion.Build` 35. The speed of `FromObject`, the step gate (`always`), the frame rate, LAN and any change to what
is saved or when are out of scope; nothing here is claimed to fix a stall or a hitch before a device log. Expected gain:
about 0.2-0.4 s of the 5.7 s bot-spawn stall (an estimate from the development machine and the build-34 read times, the check
walk not counted, part 1 and the review fixes; a room of one bot gets slower); none from parts 2 and 3.

**Tests (final, after the review fixes):** Tests 1672 (1656 passed), Embed 1560 (1557 passed), PcKit 64 (all passed), PcSpike 62
(61 passed); after part 3 they were Tests 1672 (1656), Embed 1552 (1549), PcKit 64, PcSpike 62 (61). The 20 failures are the known environmental ones, the same as on build 34's `ce4aee8`: 13 need the Android data pack, 2
real-client end-to-end tests fall back to the synthetic dump, 5 read Steam files this partial copy lacks. ILVerify ran (not
skipped) in Embed (`botspawn`'s 4 methods on Android and, since the review fixes, on PC among them) and in PcSpike. The solution, the embedded DLL against the APK's assemblies
and the PC server DLL build with no error.

**Checks (APK, PC kit, PC end to end):**

- APK: `mcvs-offline-build35.apk`, sha256 `4c23807701840d4367164c04b027f4a09f895c9070a9efe68f4366ebae87a57e`, from the
  original 1.17.32 APK with the default patches (`botspawn` included: `MultiplayerComponent.GetProfileTemplate` and the timing
  marks in `GameServerComponent.CloseRoom`, `GameMatchmakingComponent.SpawnBot` and `MultiplayerComponent.CreateBotWithProfile`
  patched in `assemblies/Game.dll`; `fastsave` as in build 34). Same key as builds 22-34 (certificate SHA-256
  `fc0db84e…7357d16`), so it installs over build 34 and keeps the saves; apksigner verify OK. A second build gives the same
  bytes. Built **without** `--art-extra art/local`, as builds 33 and 34: the data installer shows the game's stock background.
- PC kit: `McvsOffline.PcKit-build35.zip` (sha256 `b2dcfed7430e35a4625fbe49603b6b8a94370ff007b022e462fa5c0a5e3b53f2`), the
  exe inside `29cffe352bc3a4b390213481a0308c0676b958830d5cef7f3641eccc8622f40e`, the PC server DLL
  `140b33ffb03845e8cd0000657457f1af9be65248ae5d082f1c0aac6fe647c433`. Two publishes give the same bytes.
- PC end to end on a temp copy of the Steam 1.17.30 files: `install`, `verify` (every written file, witness and the config read
  back), `status` (`installed, current`, server build 35, 24 patches ending `fastsave,botspawn`). ILVerify of the six patched
  DLLs against their originals, the same findings before and after: EngineBridge 0, Game 1, Gameloft.Engine 290,
  Gameloft.Util 3, Gameloft.Templates 0, Gameloft.OnlinePlatform 0 (the patched EngineBridge needs `McvsOffline.Server.dll`
  among its references, else one unresolved-reference finding). `install --force` writes the same bytes; `uninstall` leaves
  the folder identical to the original. No new DLL is redirected in build 35, so an install over build 34 only rewrites the
  same six DLLs, the server DLL and the config (not run on Windows).
- The build-35 tests run again on the built tree (BotSpawn, RepeatedSave, FastSave, WatchdogHitch, DeviceState,
  GamePatchProbe, MatchClock): 143 of 143 passed.

**Defaults:** build 34's (`diagnostics.watchdog` true, `diagnostics.threadDump` true, `diagnostics.hitchDumps` 0,
`diagnostics.mode` false, `logging.fileLevel` info, `embedded.profile.gsMatchAutoSave` false, `embedded.profile.fastSave` true,
`embedded.physics.stepGate` true, `embedded.physics.stepGateMode` always, `embedded.physics.stepGateTimeoutMs` 2000), plus
`embedded.bots.fastSpawn` true and `botspawn` in the default patch sets of the APK and of the PC install (24 patches on PC). The
device readings (caps and the game thread's CPU included) and the pause status lines are on with the watchdog
(`diagnostics.watchdog`, on by default; the pause lines come from the watchdog's `Paused` hook, so with the watchdog off a
session sent to the background gets no closing status line); the witnesses line and the report lines are always on.

**Device checklist (the next S22 session):** start from a cool phone and note the time; the default settings:

1. Play 2-3 bot matches in a row (the `after match N` closing lines are written when the next match starts; whether "moderate"
   carries into match 2 and how much the frame rate drops), one of them longer than 5 minutes, one left from the pause menu
   (`match N ended: the player left its GS World`), and open the firing range once (no match line).
2. Each match: part 1's `[game] bots: CloseRoom N spawned 7 bots in … ms` line (`1 read`, `7 copies`, the phases longest first,
   28 CRM restores) against build 34's 5,716 ms hitch and STALL; part 2's `profile: repeated save in the GS World: ... the same
   as the previous save's ...` line at each match end (a `would have lost a change` line or a `sent again` count would be news);
   part 3's checklist above (caps and the game thread's CPU in combat, the busiest threads of the first HITCH, the witnesses,
   the section names of the normalizes).
3. The A/B: one match with "Faster bot spawn" off (`embedded.bots.fastSpawn` false, restart: 7 `templates: DefaultProfile.tx read`
   lines and `7 reads … 0 copies` in the room line) to compare the bot-spawn stall with the same phone; optionally one with
   "Faster profile saves" off (build 34's A/B, not run yet). Parts 2 and 3 have no switch.
4. Optionally one start with `diagnostics.hitchDumps` 2 (Settings › Diagnostics), for stacks of the first two hitches after the
   probe is armed (the hitches after the bot spawn and the menu hitch had no cause in the build-34 log).
5. Before copying the logs, put the app in the background (Home): one `[status] at a pause (the game went to the background)`
   line closes the session's counts and flushes the files; the next start's `[exit]` lines (in UTC, `…Z`) say how it ended.
   Send the logs.

On PC (when a Windows round comes): install the build-35 kit, one match, `status` current and active, the `[boot] patches:` line as
before and the `[embedded] patch witnesses: botmove yes, crmtables yes, ..., botspawn yes` line; minimizing the game gives a
`[status] at a pause` line.

**Open (build 35):** the 3.8 s of the bot spawn that no log explains yet (part 1's line will split it); a linear copy of large
arrays in 'templates' (would roughly halve a copy; not done); the 4 Meta restores per bot (not provably no-ops); the CloseConnection
save's `FromObject` and `ToString` (about 1.1 s per match end) until a write barrier or a faster `FromObject` makes a skip provable;
the later witnesses in `PcInstaller.Witnesses`; per-World update times and the TS/GS split of the step times (an IL probe); the
GPU frequency and the battery temperature; whether a training match or a reconnect counts as a match; the JIT cost of the dropped
Gameloft.OnlinePlatform AOT image; LAN in the match clock; nothing confirmed on a phone or on Windows.

## Build 34 (1.4.0, December 2026): issue #21 follow-up after the owner's build-33 log: one count per match, closing lines for the last match, thread names, the listener NRE filtered (part 1); thermal status and CPU frequency in the logs (part 2); profile saves without the needless normalize and log encodes, patch `fastsave` (part 3)

On `wip/b34` (`McvsVersion.Build` is `34`; it starts from `wip/b33`, open as PR #23). Build 34 is planned in three parts
(agreed with the owner): (1) the build-33 log bugs and the listener filter (below), (2) thermal status and CPU frequency in
the status, HITCH and per-match lines (Android; "Part 2" below), (3) cheaper profile saves with one new IL patch ("Part 3"
below; "Build 34 as a whole" has the final counts, defaults, checklist and open items). Out of scope: the step gate (still
`always`), `FromObject` speed, the bot spawn, leaving out any save, LAN. Nothing here is claimed to fix a dip or a hitch.

**The evidence (the owner's Galaxy S22, build 33, one start with one bot match; and a build-32 start, same phone).** The log
analysis is kept outside the repository (it holds player names); what it showed, in short:

- **Two "matches" per match.** Each automatch makes two GS lobbyconfigs requests: the first about 35 ms after the automatch
  (the Finder's `AutomatchSettings.Parse` → `GameConfig.FindGame`), the second 2.1 s later, after the TS's pause save,
  from the controller's `DoConnectGame` (`GameConfig.FindGame`, then `ServerManager.AddClientAsync`, which creates the GS
  World: build 33's `physics: server (headless) World #3` line 30 ms after the second request). Build 33 counted a match at
  every one of them (`BootTrace.GsLobbyConfigs`), so `frames: match 1` was the 2.1 s hand-off (8 samples) and match 2 the
  real one; the build-32 start shows the same pair (about 1.95 s apart). The TS has the same pair at boot (QuickLaunch, then
  the controller), which the boot trace already named apart.
- **No closing lines for the last match.** The `frames:` and `physics:` lines of a match were written when the next match
  began; the log ends about 40 s after the only match, so its lines are not there (the last `[status]` line has `match 2 so
  far`).
- **The game thread's name**: `''` in the `json normalize` lines and `'?'` in the status line (Mono leaves the native thread
  it attached without a managed name), while the HITCH snapshot reads `'Thread-31'` from `/proc`.
- **`profile saves by World: ? 1, ...`**: the `?` entry is the first GameObject of the process building GameObject's static
  default template (`GameObject.InitTemplate` → `TObject.FromObject(this)`, from `World..ctor` in `GameApplication..ctor`;
  48.6 ms), not a save.
- **The exception file** (non-fatal, from the finalizer about 277 s into the start): an AggregateException whose only inner
  exception is a NullReferenceException with the frames `System.IO.StreamReader.ReadBufferAsync () [0x0023a]` ←
  `ReadLineAsyncInternal () [0x00093]` and nothing else. The game's listeners read with `ReadLineAsync().WithCancellation`
  (Gameloft.Util `MoreStreamReader`) inside a `using` of the reader (`ChatRoom`, `AlertListener`): a stop cancels the wait and
  disposes the reader while its read is still pending, and `Dispose` sets the decoder that `ReadBufferAsync` uses next to null.
  Build 30's filter accepted only the IOException "Operation aborted" kind of the same listeners, and its lines went to logcat
  only, so the logs cannot say how many build 32 had.

**The changes (part 1, no IL change, both platforms):**

- **One match per GS World** (`hosts/embedded/Diagnostics/MatchClock.cs`). The decompiled 1.17.32 Gameloft.Engine (the Steam
  1.17.30 one has the same members, checked by a test): every match runs in a GS World of its own (`_AddClientAsync` creates a
  headless World for each new room's slot, automatch and private room alike), the TS World is the first headless World of a
  process, and `GameApplication` raises `WorldAdded` and `WorldRemoved` for every `Worlds.Add`/`Remove`. The clock subscribes
  both by reflection at the first World's physics hook (`GameHooks.PhysicsMultithreading`, where `GameApplication.Instance`
  is already set; at most 8 tries, then one `matches: not counted (...)` line). A headless World whose `Server.ServerType` is
  `gs` (when the type cannot be read: any headless World after the first) begins a match; it ends at the first of: its
  server's last connection closed (`ServerComponent.ConnectionClosed` with `IsConnected` false: the player left it from the
  results screen or the pause menu), the World removed (the game removes an empty GS World 10 s after its last player left:
  `EmptyConnectionsGracePeriodInSeconds`), or the next GS World created (`no end seen`). An old GS World that goes away after
  the next match began never ends the new one. Handlers are `(object, object)` methods bound to the events' own delegate types
  (Mono's `Delegate.arg_type_match` in the game's mscorlib accepts a reference-type parameter it is assignable to;
  `MethodInfo.MakeGenericMethod`, the exact-signature way, is a linker stub there, which `EmbeddedDllResolutionTests`
  caught). The result is one volatile int, the **period**: 0 before the first match, 2k-1 during match k, 2k after it (results
  left, the menu, the firing range) until the next match; it only goes up, and the physics step hooks read it under the step
  gate's lock without any other lock (as build 33's review required for the lobbyconfigs count).
- Lines (build 35 numbers the World like the physics lines: `World #4 of this start, its headless World 3`): `[game] match 2 began: a GS World was created (headless World 3 of this start, server type gs); the per-match lines
  and counters start again` and `[game] match 2 ended: the player left its GS World (the results screen or the pause menu),
  185.2 s after its GS World was created; its closing lines follow, and the counters count 'after match 2' until the next
  match` (or `its GS World was removed`; at most 200 per process). The `[status]` lines have a `matches: 2, now match 2 (its GS
  World created 35.2 s ago)` / `matches: 2, now after match 2 (until the next match's GS World)` line.
- **Closing lines at the match end, every period its own.** `[watchdog] frames: match 2 (from the creation of its GS World
  until the player left it): ...` (the watchdog thread, within one 100 ms poll of the end), `[game] physics: match 2 (...):
  steps ...` (at once, from the clock's callback on the game thread; a step writes it when the callback did not run, never
  twice) and a new `[game] profile: match 2 (...): profile saves by World GS 3; periodic autosaves due GS 1 (GS left out 1;
  gsMatchAutoSave false)` (the saves of the match and the autosaves due in it, the closing line build 33 did not have). The time
  after a match gets its own `frames:` and `physics:` lines (`after match 2 (until the next match's GS World): ...`) when the
  next match begins, as `before the first match` before. So "match N" covers its GS World from its creation (lobby, agent
  select, battle, results screen) until the player leaves it; the menu, the TS's reload and save on the return and the firing
  range are "after match N". The status line's parts follow the same periods: `match 2 so far: ...` during a match, `after
  match 2 so far: ...` after it (physics steps, saves by World), `GS left out 3, 1 this match` / `1 in match 2` (autosaves),
  `frames in match 2` / `frames after match 2` (watchdog).
- Kept as it was: the hitch probe is still armed at the first GS lobbyconfigs request (the automatch's, about 2 s before the GS
  World; the TS's pause save at Play, build 33's first armed hitch of 1.5 s, stays in it); the boot trace's milestone is now
  `GS lobbyconfigs #n (two or more per match: the automatch or room, then the connect that creates its GS World)`
  (`BootTrace.GsLobbyConfigs` still counts them, only for the arming). The bots' `bots: (match ended)` lines keep their own
  match (the ramp calls of a GS World; its bots can go on for the 10 s before an empty GS World is removed, so the clock's end
  would start a false bot match).
- **The game thread's name.** The watchdog reads the game thread's native name once, on its own thread, after the first
  heartbeat (`IThreadSnapshot.Name`: `/proc/self/task/<tid>/comm` on Android; `WindowsThreads.Name` is null and the host turns
  the fallback off on Windows, so nothing changes on PC) and publishes it (`GameThreadWatchdog.GameThreadName`); no file is
  read on the game thread or per normalize. One rendering everywhere: `'Thread-31'`, or `(no name)` when there is none:
  `[watchdog] game thread is tid 4321 'Thread-31' (its native name: the managed one is not set)`, `watchdog: game thread tid
  4321 'Thread-31', last work item ...` (a made-up tid) and `json normalize: ...; thread 'Thread-31' #23 (the game thread)` (another thread
  without a managed name: `thread (no name) #41`).
- **Not a save.** A `FromObject` of a GameObject whose `DefaultTemplate` is still null (exactly GameObject's own
  `InitTemplate`: the static field is set after its `FromObject` returns, and every later GameObject, the saves among them,
  sees it set) gets `profile: TObject.FromObject(GameObject) in the ? World, for GameObject.InitTemplate <- ...; FromObject
  48.6 ms; not a profile save (GameObject's default template, built once per process), not counted as one`, is not the "last
  save" of the normalize lines, and the status line says `; 1 FromObject(GameObject) not a save (GameObject's default
  template)` after `profile saves by World`.
- **The listener's NullReferenceException filtered** (`CrashReporter.IsDisposedListenerRead`): only a NullReferenceException
  (not a subclass) with no inner exception whose stack's innermost frame is `System.IO.StreamReader.ReadBufferAsync` (or its
  state machine) and every frame `System.IO.StreamReader` or async plumbing (`System.Runtime.CompilerServices`,
  `System.Runtime.ExceptionServices`, `System.Threading.Tasks`, `System.Threading.ExecutionContext`; separator lines allowed),
  in an AggregateException whose every inner exception is that (or every one build 30's IOException kind; since the review
  fixes a mix of the two kinds is filtered too, with one line naming both). Not an ObjectDisposedException, not with a game, project or wrapper frame. A filtered fault (either kind) now
  also writes `[crash] unobserved task fault: a listener's abandoned read whose StreamReader was disposed under it
  (NullReferenceException in StreamReader.ReadBufferAsync; probably the game's chat/alert listener:
  ReadLineAsync().WithCancellation in a using), not reported (1 this start)` into bootstrap.log (the first 10; still logcat
  too), and the status line's `native online SDK init calls: ...` line ends with `, listener reads filtered: N (unobserved
  task faults of listener reads, probably the game's chat/alert listeners, not reported)` (the wording of the review fixes:
  the filter cannot tell the game's listener from another abandoned StreamReader read).
- `McvsVersion.Build` 34.

**Evidence (tests).** `MatchClockTests` (look-alikes of the game's events): the boot (client and TS Worlds) is no match; the
GS World begins match 1, the last connection closing ends it, the World's removal 10 s later ends nothing more and drops the
handler; a GS World removed while its match is on ends it; a GS World without an end before the next closes the one before
(`no end seen`), and an old World closing or going away later does not end the new match; a connection that closes while
another is open is no end; without a readable server type the first headless World is the TS; an application or events of
another shape are not counted and say so once; a callback that throws changes nothing. `RealGameReflectionTests` on the real
assemblies of both builds: every member the clock reads exists with the expected type, a handler of each event's own
delegate type is made (`ItemEventHandler<World>`, `EventHandler<Connection>`), and `GameObject.DefaultTemplate` is there.
`PhysicsHooksTests.EachMatchGetsItsOwnLineAndCountersWhenItEnds` (through the clock: `before the first match`, the match's
line when the player leaves, then `after match 1`, written at once by the callback and not again by the next step) and the
stale-period test; `WatchdogHitchTests.FrameTimesGetAHistogramPerMatch` (the match's `frames:` line when the player leaves,
with no next match, then the `after match 1` line) and `AnUnnamedGameThreadGetsItsNativeNameOnce` (native name read once; off:
`(no name)`, no read); `ProfileAutoSaveHookTests.AMatchGetsItsClosingLineWhenItEnds` (the closing line at the change, once;
written by the next autosave when the change was not passed), the autosave counts per match during and after it;
`ProfileSaveLineTests` (the game thread's native name in the normalize line, `(no name)` for another thread, the saves per
period; `TheDefaultTemplateBuildIsNotCountedAsASave` on a fixture `Game` assembly); `DiagnosticsTests.
TheDisposedReaderFaultOfAListenerIsALineAndEveryLookAlikeAReport` (the device's two frames as Mono prints them, synthetic, no
names: .NET 8's StreamReader completes the same race without a fault, so the frames are given; also with .NET's async
plumbing; reported: a `Gameloft.Util.MoreStreamReader` frame, a project frame, a wrapper frame, an inner exception, an
ObjectDisposedException, another type, a subclass, another innermost frame, no frames, an IOException ConnectionReset with the
same frames, a mix with the IOException kind or with another fault; the INFO line through `CrashReporter.InfoLine`, the first
10 only, the status count); `EmbeddedHostTests` (the host wires the clock, the status line's `matches:` part, the crash line's
sink, the native name on); `BootTraceTests` (the milestone's new text).

**Tests (part 1).** Tests 1667 (1651 passed), Embed 1462 (1459 passed), PcKit 63 (all passed), PcSpike 62 (61 passed); the
solution, the embedded DLL against the APK's assemblies and the PC server DLL built; ILVerify ran (`ilverify` installed:
the PC server DLL, 646 types, all verified; Embed's 10 ILVerify tests and PcSpike's `MarkerPatchTests` passed, none
skipped). The 20 failures are the environmental ones of build 33 (they fail the same way on `ceaa68c` and `829abed`): 13 need
the Android data pack, 2 real-client end-to-end tests fall back to the synthetic dump with a too-large `Profile.Big`, and 5
read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`,
`TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). No APK or PC kit was built for this part.

**Defaults after this part:** unchanged from build 33 (no setting added or changed).

**Not checked:** on a phone or on Windows (the game was not run). In particular: that `ServerComponent.ConnectionClosed`
fires with `IsConnected` false when the player leaves the results screen and the pause menu (from the decompiled
`RemoveConnectionAsync`; if it does not, the match ends 10 s later with `its GS World was removed`, the TS's return work then
counted in the match), and that a private match, a training match or a reconnect behave as described (a reconnect to the
same GS World after its match ended is counted in `after match N`). A connection that drops in the middle of a match also
closes the server's last connection: the match then ends early in the logs (its closing lines written, the rest of it
counted as `after match N`, the line saying the player left), whether or not the game reconnects to the same GS World;
diagnostics only, no gameplay effect (found in the review; not changed).

**Checklist (phone, part 1):** play 2 bot matches and go back to the menu after the second: one `[game] match N began: a GS
World was created (headless World …, server type gs)` line per match right after the second `GS lobbyconfigs #` milestone of
that match, and one `match N ended: the player left its GS World` line when you tap continue on the results screen (not 10 s
later); after it, at once, `[game] profile: match N (...)`, `[game] physics: match N (...)` (in that order, the same millisecond;
corrected in build 35, this said physics first) and, within a tenth of a second,
`[watchdog] frames: match N (...)`, also for the last match, with no next match started; the next match's start writes the
`after match N` lines and no second line for match N; `frames: match 1` is the real match (thousands of samples at 120 Hz in a
5-minute match), no 2 s match; the `[status]` lines say `matches: N, now match N ...` during a match and `now after match N`
in the menu, and `match N so far` / `after match N so far` in their `physics:` and `profile saves by World` parts. Leave a
match from the pause menu once: `match N ended: the player left its GS World`. Open the firing range: no match line. The
watchdog line `game thread is tid N 'Thread-NN' (its native name: ...)`, the status `game thread tid N 'Thread-NN'` and the
normalize lines `thread 'Thread-NN' #...` (no `''`, no `'?'`). The status line's `profile saves by World` has no `?` entry
and one `profile: TObject.FromObject(GameObject) in the ? World ... not a profile save` line at the boot. Change screens a few
times (the chat and alert listeners stop): no new `exception-*.txt` with `StreamReader.ReadBufferAsync`; `[crash] unobserved
task fault: a listener's ...` lines in bootstrap.log and `listener reads filtered: N` in the status line instead. Send the
logs.

**Open (part 1):** parts 2 and 3; the bots' lines keep their own matches; whether a training match runs in a GS World (it
would count as a match) is not checked; LAN is not covered by the clock (a LAN guest's GS World is in the host's process).

### Part 2: the phone's thermal status and CPU frequencies in the logs (Android only)

**Why.** On the owner's S22 the saves after the match were 1.5-1.66 times slower in build 33 than in build 32 with the same
code (`FromObject` of the GS match-end save 832.8 ms against 538.8 ms, of the GS CloseConnection save 860.6 against 543.3, of
the TS resume save 837.9 against 505.2), and the work before the match 17-19 % slower (the TS pause save's `FromObject` 509.2
against 436.3 ms, its normalize 259.6 against 218.1 ms). Heat is a guess: no line said how hot the phone was or how fast its
CPUs ran. Part 2 adds that, and changes nothing else (no IL change, no setting).

**What is read, by whom.** A new `DeviceMonitor` (`hosts/embedded/Diagnostics/DeviceState.cs`, platform-independent) is
given to the watchdog by the Android host only (`AndroidPlatform` is the only `IDevicePlatform`); the watchdog binds it to its
own thread at its start, and only that thread reads (a call from any other thread reads nothing and is counted; the status
thread and the crash reports only show the cached reading). It reads every 5 s, again at each HITCH or STALL snapshot when the
cached reading is over a second old, and at each change of the match period:

- **Thermal status**: `PowerManager.getCurrentThermalStatus()` (Android 10, API 29; `none`, `light`, `moderate`, `severe`,
  `critical`, `emergency`, `shutdown`) and, on Android 11 (API 30) and later, `getThermalHeadroom(0)` (1.0 is the point of
  severe throttling), at most every 5 s (Android answers NaN when it is asked much faster than once a second). Through raw JNI
  (`hosts/embedded/Android/AndroidThermal.cs`, the trimmed Mono.Android has no PowerManager binding), like
  `AndroidDiagnostics`: `Context.getSystemService("power")` once, kept as a global reference, the method ids once, every local
  reference deleted. Java.Interop attaches the watchdog thread to the VM at its first JNI call (a thread-local
  `JniEnvironmentInfo`, checked in the game's Java.Interop) and it stays attached for the process (the watchdog never ends);
  the stall snapshot's Java stacks already called Java from that thread. Below API 29, or when the call fails, one line says so
  and it is not tried again; three NaN headrooms in a row stop the headroom the same way.
- **CPU frequency per cluster**: `/sys/devices/system/cpu/cpufreq/policy*/` (`related_cpus` for the cluster's CPUs,
  `scaling_cur_freq` every read, `cpuinfo_max_freq` once); when a policy's own file is denied, its first CPU's
  `cpu<N>/cpufreq/`; when no policy is readable, each CPU's `cpufreq/` grouped by its `related_cpus`. The folder listing is
  not needed (policy<N> is tried for each possible CPU). Under SELinux an untrusted app may not read these files on Android
  16: they are tried once, the first line says what was readable (and which cluster was not), and nothing more is tried.
  MHz are kHz / 1000, cut (1785600 is 1785). A cluster whose file fails later (its CPUs offline) shows `-`. Since the review
  fixes, a cluster whose files exist but do not answer when the reader opens (an offline cluster's policy answers "busy"; any
  error but "permission denied" and "not found") is kept and read again each time (`-` until it answers, its highest
  frequency at its first answer; the first line adds `; not answering now, read again each time (its CPUs offline?): cpu 7
  (IOException)`), instead of being left out for the whole start.

**The lines** (Android; the numbers here are made up):

- once, at the watchdog's first poll: `[watchdog] device: thermal status from PowerManager.getCurrentThermalStatus (API 36),
  headroom (1.0: severe throttling) from getThermalHeadroom(0); CPU frequencies of 3 clusters (cpu 0-3, 4-6, 7; at most
  1785/2496/2995 MHz) from cpufreq/policy*/scaling_cur_freq; read every 5 s and at each hitch, by the watchdog thread only`;
  or `thermal status not available (...)`, `CPU frequencies not readable (/sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq:
  permission denied)`, `...; nothing is shown`. Later, at most once each: `[watchdog] device: getCurrentThermalStatus failed
  (...): the thermal status is not read any more`, `getThermalHeadroom gave no value 3 times in a row (not supported on this
  device): the headroom is not read any more`.
- the `[status]` lines, after the `watchdog:` part: `device: thermal light, headroom 0.62; cpu MHz 1785/2400/2995 of
  1785/2496/2995 (read 2.1 s ago); highest thermal status this start: moderate` (before the first reading: `device: not read yet
  (the watchdog reads it every 5 s)`; with the watchdog off: `device: not read (the watchdog is off or not started: it is the
  only reader)`; on PC: `device: not measured on this platform`).
- each HITCH (and STALL) snapshot, after its `server:` line: `  device: thermal moderate, headroom 0.71; cpu MHz 1785/1478/1209
  of 1785/2496/2995 (read 0.0 s ago)`. Since the review fixes the device is read after the game thread's state, the busiest
  threads and the Java stacks (a slow Binder call or sysfs read on a hot phone must not delay them); the line keeps its place.
- each match period's closing `[watchdog] frames:` line (the match's, and the `before the first match` / `after match N`
  ones), before `; the next histogram starts now`: `device: thermal none at the start, light at the end, highest light,
  headroom 0.55 at the end; cpu MHz mean 1601/2104/2510, lowest 1209/1478/1478 of 1785/2496/2995 (37 reads)` (the
  `physics:` and `profile:` closing lines are written on the game thread and have no device part). Nothing when no source is
  readable (the first line said why).

Bounded: one first line, at most two "not read any more" lines, one part per status line, one line per HITCH snapshot (at most
8 per start) and one part per `frames:` line (at most 200). Cost: three small sysfs reads and one Binder call every 5 s on the
watchdog thread, nothing on the game thread.

**PC.** Nothing is read (the Windows platform is no `IDevicePlatform`); the status line has one `device: not measured on this
platform` part; the HITCH and `frames:` lines are unchanged. The shared code compiles into the PC server DLL (built).

**Evidence (tests).** `DeviceStateTests`: the parsers (`related_cpus` as a list or ranges, kHz to MHz, labels, `-` for a
cluster not read, the error texts), the real sysfs reader on a temp folder, the policy grouping of a synthetic 4+3+1 phone
(`0-3`, `4-6`, `7`; `1785/2400/2995 of 1785/2496/3000`), without a folder listing and without `possible`, a policy whose own
file is denied (its first CPU's file), all policies denied (each CPU's folder grouped by `related_cpus`, or alone), one cluster
unreadable (named in the first line), nothing readable (the first file and its error, tried once); the monitor: the first
line, the 5 s cache and the fresh read at a hitch, the headroom at most every 5 s, the exact `device:` line, the status part,
only the bound thread reads (unbound, another thread: nothing read, counted; the status line reads no file), no thermal source
(below API 29, an Open that throws like a missing JNI), a status call that fails (one line, never called again, the headroom
with it), three NaN headrooms (one line), no headroom below API 30, and the per-period part (start, end, highest, mean and
lowest MHz, the next period starting from the last reading). `WatchdogHitchTests.
TheDeviceIsReadByTheWatchdogThreadOnlyAndShownInTheHitchAndFramesLines` (a running watchdog: the first line, the HITCH line read
fresh, the `frames:` lines of `before the first match` and match 1 with their device parts, every read on `mcvs-watchdog`,
none from the test's thread). `EmbeddedHostTests` (a device platform gets the monitor; with the watchdog off nothing is read
and the status line says why; the directory host says `not measured on this platform`), `WindowsEmbeddedHostTests.
APcHostWritesOnlyThePcDefaults` (the PC host: `device: not measured on this platform`, no monitor). `JniTableTests.
TheThermalMembersExistInAndroidJar`: `PowerManager.getCurrentThermalStatus()I` public and not static in android.jar (API 29),
the seven `THERMAL_STATUS_*` constants equal to the names' indexes, `Context.POWER_SERVICE` is `"power"`, `getThermalHeadroom`
not in API 29 (it is API 30; checked in an API 30+ jar when one is installed: none on this machine, so it is not checked here).

**Tests (part 2).** Tests 1667 (1651 passed), Embed 1480 (1477 passed; 18 new), PcKit 63 (all passed), PcSpike 62 (61
passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built; ILVerify ran (Embed's 10
ILVerify tests and PcSpike's `MarkerPatchTests` passed, none skipped). The 20 failures are part 1's environmental ones: 13 need
the Android data pack, 2 real-client end-to-end tests fall back to the synthetic dump with a too-large `Profile.Big`, and 5
read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`,
`TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). No APK or PC kit was built for this part.

**Defaults after this part:** unchanged (no setting added or changed). The device readings are always on with the watchdog
(`diagnostics.watchdog`, default true) on Android.

**Not checked:** on a phone (the game was not run; no APK built for this part). In particular: whether the S22 on Android 16
lets the game read `scaling_cur_freq` (SELinux; if not, the first line says `CPU frequencies not readable (...)` and only the
thermal status is shown), that `getCurrentThermalStatus` answers from the watchdog thread (expected: a plain Binder call), and
the headroom's values on this phone (some phones give NaN: three in a row stop it).

**Checklist (phone, part 2):** one `[watchdog] device: ...` line near the start of bootstrap.log: note whether it says `thermal
status from PowerManager...` and `CPU frequencies of 3 clusters (cpu 0-3, 4-6, 7; at most ... MHz)`, or what was not readable;
every `[status]` line has a `device: thermal ..., cpu MHz .../.../... of .../.../... (read N s ago)` part with N at most about 5;
each `HITCH:` snapshot has a `  device: ... (read N s ago)` line with N under about 1 (a reading is fresh at a hitch only when
the cached one is over a second old, so the build-34 log's first one said 0.3 s; corrected in build 35); each `frames:` line ends with `device: thermal X at the
start, Y at the end, highest Z, ...; cpu MHz mean ..., lowest ... of ... (N reads)` (about one read per 5 s of the period).
Play 2-3 bot matches in a row and compare: the thermal status and the big cores' mean MHz in each match's `frames:` line, and
the save times after each match (`FromObject` in the `profile:` lines). If the saves slow down as the status rises or the mean
MHz falls, heat explains the build-33 slowdown; if they slow down at the same status and MHz, it does not. No `getCurrentThermalStatus
failed` line is expected. Send the logs.

**Open (part 2):** part 3; the CPU frequency may be unreadable on the owner's phone (then only the thermal status shows); the
GPU frequency and the battery temperature are not read (no public API for the first; the second would need a sticky broadcast
through JNI); the `physics:` and `profile:` closing lines have no device part.
### Part 3: profile saves without the needless normalize and log encodes (patch `fastsave`)

**Why (the owner's build-33 log, Galaxy S22).** Every save of the ~620,000-character unlock-all gameProfile spent, on the game
thread: `FromObject` 509-861 ms, `ToString("j")` 116-148 ms, one or two `json normalize` of 259.6-384.3 ms each (the 7 lines
of that start, 2,429 ms in all, every one inside `ProfileSection.get_IsModified`, 6 from `PlayerProfileComponent.DoSaveProfile`
and 1 from `ProfileSection.SaveImplementation`; two at the handshake save, 298.3 + 349.5 ms, and two at the season save,
377.3 + 377.1 ms, whose saved text was not, or no longer, in the cache: the review fixes corrected "one per save"), then 488-762 ms from the end of that normalize to the game's "Send POST request" line.
Every computed pair differed in length (the handshake 622,503 → 624,321 characters, the season save 624,321 → 624,478, the
pause save 624,478 → 617,825, the GS match-end save → 621,276, the resume save 621,276 → 621,796); the GS CloseConnection
save wrote the same text (a `jsonnorm` cache hit, no gameProfile POST). In game.log the two log lines of each big save are
8,249 characters long (the 8,192-character cut plus the prefix): the "Send http request" line 171-342 ms after the
normalize line, the "Send POST request" line 317-423 ms after it (handshake 229 + 420 ms, season 192 + 327, pause 171 +
317, match end 339 + 423, resume 342 + 412).

**What the decompiled code shows** (Gameloft.OnlinePlatform of the APK 1.17.32 and of Steam 1.17.30, read in a scratch folder,
nothing of it in the repository; the methods below are the same on both builds except for source path strings and the error
paths' IL):

- `ProfileSection.IsModified` is `Json.NormalizeJsonString(SavedProfileString) != Json.NormalizeJsonString(ProfileString)`;
  `NormalizeJsonString` (Gameloft.Util) is `null` for a null or empty text, else a parse, a sort of every object's properties
  by name and a compact write: a pure function of its string. `GameProfileSection.ProfileString` is a stored string (the
  writer's `TObject.ToString("j")`), the other sections' is `JsonProfile?.ToCompactString()`. Its callers: `DoSaveProfile`
  (every profile save of every World: the TS's handshake, season, pause and resume saves, the GS's match-end and
  CloseConnection saves, the periodic autosaves), `ProfileSection.SaveImplementation` (the same save, a second time),
  `BinaryProfileSection.SaveImplementation` (no such section in Game or Gameloft.Engine) and the `IsModified` filter of
  `ProfileSection.SaveSections` (the standard, snapshot and matchers sections, small texts). After a successful save
  `SavedProfileString` is the text just sent.
- A POST's parameters are URL-encoded three times: `RequestParameters.Content` (`new StringContent(ToString(), ...)`, the body)
  and twice only for log lines: `Federation.SendRequest` ("[{0}] Send http request: [{1}]/{2} with parameters {3}\n") and
  `FedRequestMessage.PrepareToSend` ("[{0}] Send POST request {1} with parameters {2}", and the same line for DELETE).
  `RequestParameters.ToString()` is `ToUrlEncodedString()` (`MoreUri.EscapeLongDataString` of every value: about twice the
  profile's length once encoded), and `Gameloft.Log.Info` takes a string (Gameloft.Logs `Log.cs:283`), so the encode and the
  formatting run whatever the level; `AddEntry` then prefixes the file and member (another copy) and hands the entry to the
  game's `ConsoleLogger` (logcat) and to our game.log bridge. `ToString()` has no side effect, so the body does not depend on
  the log lines. The error paths (`SendRequest failed ... with parameters`, Federation.cs ~211/229/230) and the GET/DELETE
  query strings use `ToString()` for real and are not touched.

**The change.** New default patch `fastsave` (Gameloft.OnlinePlatform.dll, Android and PC, `patcher/Patches/FastSavePatch.cs`;
the first patch of that DLL):

1. `ProfileSection.get_IsModified` reads `SavedProfileString` and `ProfileString` once each (the game's virtual getters; none
   has a side effect, the order of the two reads changes) and asks `McvsFastSave.IsModified(this, saved, current)`;
   `McvsOffline.GameDataHooks.ProfileModified` answers 0 (not modified), 1 (modified) or 2 (the game's compare, on the same two
   strings):
   - 0 for the same text (the same object or the same characters, both null): exact, since the game's two normalized
     texts would be equal too;
   - 1 when the section is the gameProfile (a `GameProfileSection`, or a type derived from it; since the review fixes), both
     texts are non-empty, their lengths differ and the longer has at least 16,384 characters. The other sections (the
     standard, snapshot and matchers sections of `SaveSections`) keep the game's compare whatever their length: on the owner's
     profile some are 16 K to 64 K characters (the build-33 log computed 13 normalizes of 16 K or more, 2,556.8 ms; the 7 of
     64 K or more were the gameProfile's, the other 6, 127.5 ms, these sections'), which build 34 part 3 answered by the
     lengths too. Normalized texts that are equal can come from raw texts of other lengths only through formatting
     (whitespace, escapes, number or date spellings) that the game's writers do not produce for the same data; the logs had
     none (every pair differed in length and was a real change). If it happens, the answer adds one save of the same data
     (followed, as every gameProfile save, by `DoSaveProfile`'s standard and snapshot requests and `SaveSections`' merge
     request) and never leaves one out;
   - 2 otherwise: equal lengths with other characters (a number changed to another of the same length is a real change the
     length cannot see; a different key order of the same data is not, and the game's compare tells the two apart), a null or
     empty text, small texts, every other section of other text, the switch off, any failure in the hook, or no server DLL
     (the `hooksMissing` latch).
   The one difference besides that: a text the game's Newtonsoft cannot read makes the game's compare throw (`DoSaveProfile`
   catches it: no save); answered 0 or 1 here, the save goes ahead (the gameProfile is read back with the game's
   `TemplateReader`, not with Newtonsoft). The rule never makes a save slower in the common case (other lengths: no normalize
   instead of one or two); a save of the same length after a save that took the fast path normalizes both texts (two, where
   build 33 often found the saved text's normalize in the cache), which the build-33 log never had.
2. In the two log lines (three sites: Federation's, PrepareToSend's POST and DELETE) the `callvirt Object::ToString()` on the
   parameters becomes `call McvsFastSave.LogParameters(parameters)` (the same stack shape, nothing else in either method
   changes). `GameDataHooks.RequestLogParameters` answers null (the game's own text, `parameters.ToString()`) for parameters of at
   most 4,096 characters of names and values, with the switch off, or for anything it cannot read; for longer ones a bounded
   summary: `(not URL-encoded for this log line by MCVS Encore: 3 parameters, 624361 chars: data 624321 chars, operation 3 chars,
   visibility 10 chars)` (at most 12 names, a name cut at 64 characters; the values through `RequestValue.StringValue`, never
   encoded). The request itself is byte for byte the same.

Both go through [NoInlining] forwarders into McvsOffline.Server.dll with one `hooksMissing` latch (the game's code when the DLL
is missing or a call fails). Pure IL was possible for the decisions, but the log lines and the status counters need the hook,
and so does the switch. Fingerprints: one for `get_IsModified` (the same on both builds), one per build for
`Federation.<SendRequest>d__70.MoveNext` and `FedRequestMessage.<PrepareToSend>d__12.MoveNext` (found through their
`AsyncStateMachine` attributes); each site is checked (exactly one parameters `ToString` between the line's format string and
its `Log.Info`); a second application and the other build's original are refused.

- **Setting** `embedded.profile.fastSave` (default true, both platforms, Settings › Gameplay, "Faster profile saves", applied at
  the next start; the host writes it into settings.json and logs `settings embedded.profile.fastSave true (...)` at every
  start). Why a switch: the patch changes when a save is sent in one corner (texts of other lengths with the same data) and
  what the game's log lines say; off gives the game's code for both without reinstalling the APK, and an A/B on the same phone
  measures the gain. Without the patch the key changes nothing.
- **Log:** `[game] json normalize: skipped: ProfileSection.IsModified of a GameProfileSection, 624478 chars saved and 617825 chars
  now: the lengths differ: modified, no normalize (fastsave); thread 'Thread-31' #23 (the game thread); for <callers>; the last
  profile save: the TS World's, 138.1 ms before` (or `the same text: not modified, no normalize (fastsave)`, or `json normalize:
  ProfileSection.IsModified of a ..., ...: the same length, other text: the game's compare (...)`, then the game's normalize
  lines; texts of 64 K characters or more, at most 60 lines, callers for the first 40 lines with the normalize lines; two
  lines per modified save, the first from `DoSaveProfile`, the second from `ProfileSection.SaveImplementation`, which also
  uses two of the 40 caller walks; one for a save that is not modified, as `DoSaveProfile` then does not call `Save`);
  `[game] fastsave: a game log line got a summary of its request parameters instead of their URL encoding (...; N this start;
  the request body is encoded as before)` (the first 10). The `[status]` data-hooks part ends with (made-up numbers) `; fastsave: IsModified of
  large gameProfile texts: 3 the same text, 6 other lengths (no normalize), 0 the game's compare; request log lines: 12
  summarized (7496000 chars not URL-encoded)` (`off (embedded.profile.fastSave false): ...` with the switch off; `no IsModified
  of a large gameProfile text yet (or no 'fastsave' patch)` before the first; the label says "gameProfile" since the review
  fixes, and only the gameProfile's calls of 16 K characters or more count). In game.log the two lines of a big save end with the summary.
- **The jsonnorm cache** keeps working as before for what is still normalized (equal lengths, small texts, the switch off); it
  gets no profile-size entries in the common case, and the second `IsModified` of a save (`SaveImplementation`) takes the same
  fast answer as the first.
- **AOT and JIT (Android).** The patcher drops the AOT images of every modified assembly; with `fastsave` that includes
  `lib/<abi>/libaot-Gameloft.OnlinePlatform.dll.so` (1,097,568 bytes for arm64-v8a, 1,031,136 for armeabi-v7a, before
  compression). That image is expected to have been useless already: build 33's APK kept it and the patcher's note said `AOT
  image of Gameloft.OnlinePlatform.dll references modified Gameloft.Util: Mono will reject it and JIT
  Gameloft.OnlinePlatform.dll`. So the JIT cost is expected to be close to build 33's. This is an inference, not seen on a
  device (corrected in the review fixes): Mono checks a referenced image's GUID lazily and marks the AOT module out of date
  only when a method first needs the changed Gameloft.Util, so the methods that ran before that point used AOT code in build
  33 and are JIT'd in build 34; the device checklist compares the boot and the first save with build 33's. The APK is
  smaller, and no other kept image goes stale: the dry runs of the default set before and after list the same two notes (XaLaunchANMP, Gameloft.Sequences; checked
  by `RealGameTests`).
- **PC.** `Gameloft.OnlinePlatform.dll` moves from the build's unchanged witnesses to its patched originals: the install
  writes a sixth patched DLL to `McvsOffline\bin\` and a seventh codeBase (`PatchedFiles`, `InstallCheck.Originals`, the
  `[boot] assemblies:` lines of `GamePatchProbe.WatchedAssemblies`; a load from the game folder is NOT ACTIVE). An install made
  by a build-33 kit says `DAMAGED: McvsOffline/bin/Gameloft.OnlinePlatform.dll is not in install.json: run install again` until
  the build-34 kit installs again. The `patches:` witness line and `PcInstaller.Witnesses` are unchanged: like `crmtables`,
  `jsonnorm`, `templates` and `gsautosave` before it, `fastsave` has no witness there (open, as in build 33). The kit's usage
  says "6 game DLLs" (it still said 4, though build 32 had made them 5).

**Evidence (tests).** `RealFastSavePatchTests` (real assemblies, Android executed on net8 with the real `GameDataHooks`):
the fingerprints of both builds; the exact patched IL on both builds (the 20 instructions of `get_IsModified`, one changed
call per log-only site and nothing else in the two state machines, the error-path and query `ToString` calls kept, the
helper's shape, the rest of `ProfileSection` as shipped); `IsModified` run on the game's own `GameProfileSection` next to the
shipped code for 14 pairs (the same object or characters, a longer number, a same-length number, another key order of the
same length, whitespace, null and empty, small texts): the same answers, except the documented one (whitespace: the same
data in a text of another length, "modified"), and texts the game's Newtonsoft cannot read prove that no normalize ran (the
shipped code throws `JsonReaderException`; the patched code answers for the same text and other lengths, and throws like the
shipped one for equal lengths); the lines and the status counts; the switch off gives the shipped answer for every pair; the
game's `MatchersSection` keeps the game's compare; the game's own POST through `FedRequestMessage.PrepareToSend` (via
`ResolveUri`, the game's `MemoryLogger` catching the line): the same body as the shipped code, the same line for short
parameters, the summary for a 28,657-character profile (the shipped line held the whole 49,558-character encoding), the switch
off gives the game's line; without the server DLL the game's compare and the game's text (the latch set); a patched DLL, the
Steam original on Android and a server without either hook are refused; the patch is in both default plans (last on PC);
ILVerify: the three patched methods verify before and after (`Methods verified: 3`), the whole assembly has 0 findings before and
after. `FastSaveHookTests` (look-alikes): the decision table, the 16,384-character threshold, the lines and their limits (60;
10), the callers' limit, the summary's format (names, lengths, the 12-name cap, a cut name, null values, a value without
`StringValue` → the game's text), the switch, the counters from 4 threads. `AndroidOutputUnchangedTests` pins build 34's
Gameloft.OnlinePlatform.dll (every other file is build 33's); `RealGameTests` (2 more notes, Gameloft.OnlinePlatform.dll
modified, 6 AOT images per ABI, no new stale AOT note); `PcHookContractTests` (the two new server members, in the stand-in and
the real PC server); the PC lists (`PatchPlanTests`, `BuildProfileTests`, `PcExeConfigTests` seven codeBases,
`PcInstallerTests` and `PcInstallerFaultTests` the written tree and order, `PcActivationEvidenceTests`,
`GamePatchProbeWatchTests` and `WindowsPlatformTests` for the sixth DLL); `SettingsSchemaTests`/`SettingsSchemaPlatformTests`
(the key, its place after `gsMatchAutoSave`, default true, both platforms); `EmbeddedHostTests` and `PcHostWiringTests` (the key
written, the settings line, the status part); PcKit `KitCommandTests` (the usage's count, a build-33 install is DAMAGED → run
install again).

**Checks.** The APK patcher's dry run of the default set on the original 1.17.32 APK: `modified assemblies/Gameloft.OnlinePlatform.dll`,
both `libaot-Gameloft.OnlinePlatform.dll.so` removed, the stale-AOT notes XaLaunchANMP and Gameloft.Sequences only (before:
those two and Gameloft.OnlinePlatform's). PC end to end on a temp copy of this machine's partial Steam copy with the real PC
server DLL: install (23 patches, `fastsave` last; six DLLs, the server, install.json, the config with seven codeBases),
verify (every written file, witness and the config read back), status `installed, current`, uninstall restores the folder
byte for byte; ILVerify of the Steam Gameloft.OnlinePlatform.dll before and after the install: all classes and methods
verified both times. No APK or PC kit was built for this part.

**Tests (part 3).** Tests 1669 (1653 passed), Embed 1498 (1495 passed; 18 new), PcKit 64 (all passed), PcSpike 62 (61
passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built; ILVerify ran (none skipped:
Embed's ILVerify tests, the new one included, and PcSpike's `MarkerPatchTests` 11/11). The 20 failures are part 1's
environmental ones: 13 need the Android data pack, 2 real-client end-to-end tests fall back to the synthetic dump with a
too-large `Profile.Big`, and 5 read Steam files this partial copy lacks (Tests `RealPcDataPackDecodes`; Embed
`TheDepotTopLevelIsTheRealInstalls`, `TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view).

**Defaults after this part:** part 2's, plus `fastsave` in the default patch sets of the APK and of the PC install and
`embedded.profile.fastSave` true.

**Not checked:** on a phone or on Windows (the game was not run; no APK or kit built for this part). How much shorter a save
gets on the S22 (the two log encodes are estimated from the gaps between the log lines, not measured alone); whether any save
on a device has texts of equal length (then two normalizes; the line says `the same length, other text`); whether the game ever
writes the same data in a text of another length (one more save; the logs had none). The JIT cost of the
Gameloft.OnlinePlatform.dll methods that ran from its AOT image in build 33 before Mono marked that image out of date (an
inference from Mono's lazy check, not measured; added in the review fixes).

**Checklist (phone, part 3):** after the APK update, `settings embedded.profile.fastSave true (...)` in bootstrap.log. Play one
bot match and go back to the menu. For every profile save (the handshake at start, the season save if a new season began,
the pause save at Play, the GS match-end save, the resume save in the menu): two `json normalize: skipped: ProfileSection.IsModified
of a GameProfileSection, N chars saved and M chars now: the lengths differ: modified, no normalize (fastsave)` lines (the
first from `DoSaveProfile`, the second from `SaveImplementation`; their `for <callers>` say which) and no `json normalize:
6xxxxx chars in ... ms` line; for the GS CloseConnection save a `the lengths differ: modified` line (its `DoSaveProfile`, which
checks before the game thread has handled the answer to the match-over save's POST, so against the text saved before the match)
and then one `the same text: not modified, no normalize` line (its `SaveImplementation`, after that answer: no second gameProfile
POST) (corrected in build 35: this said one `the same text` line; the build-34 log showed this pattern, and build 33's did the
same, see "Build 35", part 2). Note
any `the same length, other text: the game's compare` line (with the normalize lines that follow it). In game.log the "Send
http request" and "Send POST request" lines of those saves end with `(not URL-encoded for this log line by MCVS Encore: ...)`
and are short; compare the time from the `skipped` line (bootstrap.log) to the "Send POST request" line (game.log) with build
33's 488-762 ms from the normalize line, and the hitch lengths of the saves (H1 1,496 ms at Play, H4 3,548 ms at the match
end, H5 2,664 ms in the menu in build 33). After the match the profile has its result (XP, wins); after a restart too. The
`[status]` line's `fastsave: IsModified of large gameProfile texts: ...; request log lines: N summarized (...)`. The JIT cost
(an inference, see "Not checked"): compare the boot milestones of bootstrap.log (the time to the menu) and the first save's
timing (the handshake save: `FromObject` to the "Send POST request" line) with build 33's on the same phone. Then turn
"Faster profile saves" off, restart, play one match: the normalize lines and the long game.log lines are back (`fastsave:
off (...)` in the status line): the A/B.

**Checklist (PC, part 3):** run `install` with the build-34 kit over a build-33 install (status before it: `DAMAGED: ...
Gameloft.OnlinePlatform.dll is not in install.json: run install again`); after a start, `[boot] assemblies: Gameloft.OnlinePlatform
...\McvsOffline\bin\Gameloft.OnlinePlatform.dll (McvsOffline\bin)` and `status`: `installed, current`, `activation: active`;
the same `json normalize: skipped ...` lines as on the phone (game.log on PC keeps only the levels in `gameLog.levels`, so the
summarized lines may not be there).

**Open (part 3):** a `fastsave` witness in the PC `patches:` line and `PcInstaller.Witnesses` (with `crmtables`, `jsonnorm`,
`templates`, `gsautosave`); the `FromObject` and `ToString("j")` of each save (509-861 ms and 116-148 ms, out of scope); a
digest instead of the equal-length normalize; the GS CloseConnection save (already no normalize and no POST: only its
`FromObject` is left).

### Review fixes (after part 3)

Two independent reviews of the three commits found no blocker and no major issue. Each finding was checked against the code
and, where it mattered, the decompiled game code and the build-33 log; all but one were confirmed and fixed (one in the docs
only). What changed:

- **`fastsave` answers "modified" by the lengths for the gameProfile only** (`GameDataHooks.ProfileModified`,
  `GameProfileSectionType`). Only Gameloft.OnlinePlatform calls `NormalizeJsonString` (in `ProfileSection.IsModified`), and
  the build-33 log computed 13 normalizes of 16 K characters or more (2,556.8 ms): the 7 lines of 64 K or more were the
  gameProfile's (2,429.3 ms), the other 6 (127.5 ms) the `IsModified` filter of `SaveSections` (the standard, snapshot and
  matchers sections). With part 3's threshold alone those sections were answered by the lengths too, unlike what the docs
  said. Now every section but a `GameProfileSection` (or a type derived from it) keeps the game's compare whatever its length
  (the same text is still "not modified" for every section: exact), and the status counters count the gameProfile only: the
  label is now `fastsave: IsModified of large gameProfile texts: ...`. The gameProfile still gets no normalize in the common case.
- **Per-match autosave counts only during a match** (`GameDataHooks.ProfileAutoSave`). An autosave due after match k (period
  2k) went into match k's counters: its closing line was already written, and the status line's `1 in match k` counted it.
  Now only one due during a match counts for it (the period counted is the highest seen, so a stale or failed read counts
  where the clock is); one due after it counts in the totals only, and its line ends with `after match k: not counted for a
  match)`.
- **HITCH and STALL snapshots read the device last** (`GameThreadWatchdog.Snapshot`): the game thread's state, the busiest
  threads and the Java stacks are captured first, then the device is sampled (a Binder call and sysfs reads) and its line is
  put in its place under the server line. The log text is unchanged.
- **The game thread's name: no race at the first heartbeat** (`GameThreadWatchdog.Beat`): the names are written first and
  the tid last (volatile), and an empty managed name no longer clears the shared one, so the watchdog thread, which names
  the thread once it sees the tid, can no longer have its native name overwritten (the window was a few instructions).
- **The listener filter** (`CrashReporter`): the disposed-reader kind says `probably the game's chat/alert listener` (the
  filter cannot tell it from another abandoned StreamReader read), the status count says `unobserved task faults of listener
  reads, probably the game's chat/alert listeners`, and an AggregateException of both listener kinds is filtered too (one
  line naming both; each kind is benign on its own). A listener fault with any other fault is still reported.
- **A CPU cluster offline at the start** (`CpuFreqReader`): a cluster whose files exist but do not answer when the reader
  opens (any error but "permission denied" and "not found"; an offline cluster's policy answers "busy") is kept and read
  again each time (`-` until it answers, its highest frequency at its first answer) instead of being left out for the whole
  start; the first line says `not answering now, read again each time (its CPUs offline?): cpu 7 (IOException)`. With
  nothing readable nothing is kept, as before.
- **Request log lines: one pass for a short request** (`GameDataHooks.RequestLogParameters`): the lengths are summed first
  and the names listed only for a long request (every request comes here twice), so a short one builds no list.
- **Docs:** the JIT cost of the dropped Gameloft.OnlinePlatform AOT image is an inference, not a fact (Mono marks a stale
  image out of date lazily, at the first method that needs the changed Gameloft.Util): now in "Not checked" and the part-3
  checklist (boot and first save against build 33). Saves normalized once or twice in build 33 (two at the handshake and
  season saves), not once. A modified save gives two `skipped` lines (`DoSaveProfile`, then `SaveImplementation`). The extra
  save of the different-length corner is followed by `DoSaveProfile`'s standard, snapshot and `SaveSections` requests. A
  connection dropped in the middle of a match ends that match early in the logs (diagnostics only; in part 1's "Not checked"
  and "Open"). The player docs and the setting's text: "roughly, estimated", "treated as a change", "known or safely
  assumed", "a save it would make is never left out". A thread id from the owner's log in part 1 is replaced by a made-up one.
- **Rejected:** none. Reviewer 2's optional fix for a mid-match disconnect (end a match on a removal only when no re-add to
  the same server follows) was not made: it needs the game's reconnect path, which no log has shown yet; it is documented.

**Evidence (tests, all new or changed in this step):** `FastSaveHookTests.OnlyTheGameProfileIsAnsweredByTheLengths` (a
look-alike `MatchersSection` of 16 K-64 K and of 64 K+ characters: the game's compare, not counted; the same text: not
modified; a type derived from `GameProfileSection` counts, one whose base only looks alike does not) and
`AShortRequestIsAnsweredAfterOnePassOverItsValues` (each value's text read once for a short request, twice for a long one);
`RealFastSavePatchTests.ALargeJsonSectionKeepsTheGamesCompare` (the game's own `MatchersSection` with a 30,000-character
field: the same data in a saved text of another length is "not modified", as shipped; a change is "modified"; no count);
`ProfileAutoSaveHookTests` (autosaves after match 1 and after match 4 not counted for them, their line);
`WatchdogHitchTests.AHitchReadsTheGameThreadBeforeTheDevice` (the order: game thread, busiest threads, then the thermal
status; the device line under the server line); `DeviceStateTests.AClusterOfflineAtTheStartIsReadAgainEachTime` (a busy
policy kept and read again, its highest frequency at its first answer, the first line, the monitor's lines; denied still out;
all busy keeps nothing); `DiagnosticsTests` (both listener kinds filtered with one line, a listener fault with another fault
reported, the new wording); `PcInstallerTests.ABuild33InstallIsInstalledOverAndUninstalled` (on a temp copy of the Steam
files: a build-34 install turned into build 33's five-DLL layout is DAMAGED and fails verify; `install` over it gives the
fresh build-34 tree, status current and verify ok; uninstall gives back the game folder byte for byte; uninstall straight from
the build-33 layout does too); `SettingsSchemaPlatformTests` (the setting's new wording).

**Tests (review fixes):** Tests 1669 (1653 passed), Embed 1504 (1501 passed; 6 new), PcKit 64 (all passed), PcSpike 62 (61
passed). The 20 failures are the known environmental ones (13 Android data pack, 2 real-client end-to-end tests on the
synthetic dump, 5 Steam files missing from the partial copy: Tests `RealPcDataPackDecodes`; Embed `TheDepotTopLevelIsTheRealInstalls`,
`TheDepotNamesAreTheRealOnes`, `RealPcGameLoadTests`; PcSpike the data view). The Embed suite ran in two foreground runs (the
Patcher tests, 505, then the rest, 999), as one run takes longer than the 10-minute limit of a foreground command. ILVerify
ran (not skipped: `Methods verified: 3` for `fastsave`; PcSpike's `MarkerPatchTests` 11/11). The solution, the embedded DLL
against the APK's assemblies and the PC server DLL build with no error.

**Not checked (review fixes):** on a phone or on Windows; the busy-policy error text on the S22 (an IOException on Mono is
expected from the kernel's EBUSY for an inactive cpufreq policy; not seen); a real build-33 PC install (the test makes the
layout from a build-34 install).

### Build 34 as a whole

**What it contains:** part 1 (one match per GS World, the closing lines of every match at its end, the game thread's
native name, the game definition's `FromObject` not counted as a save, the listeners' disposed-reader NullReferenceException
filtered with a line in bootstrap.log; no IL change), part 2 (thermal status and CPU frequencies in the `[status]`, HITCH and
`frames:` lines, Android only; no IL change), part 3 (patch `fastsave`, Android and PC: no normalize when the saved and new
profile texts are the same or, for the gameProfile, differ in length, no URL encoding of long request parameters only for two
log lines), and the review fixes (above). `McvsVersion.Build` 34. The step gate (`always`), `FromObject`'s speed, the bot spawn, leaving out any save and LAN are out
of scope; nothing here is claimed to fix a dip or a hitch before a device log.

**Tests (final, after the review fixes):** Tests 1669 (1653 passed), Embed 1504 (1501 passed), PcKit 64 (all passed), PcSpike
62 (61 passed). The 20 failures are environmental and fail the same way on `ceaa68c` and `829abed`: 13 need the Android data pack, 2 real-client
end-to-end tests fall back to the synthetic dump with a too-large `Profile.Big`, 5 read Steam files this partial copy lacks.
ILVerify ran (not skipped) in Embed (the patched methods of every IL patch with an ILVerify test, `fastsave` included) and in
PcSpike (`MarkerPatchTests`, 11/11). The solution, the embedded DLL against the APK's assemblies and the PC server DLL build
with no error; a rerun of the new FastSave, MatchClock, DeviceState and WatchdogHitch tests passed 56/56.

**Checks (APK, PC kit, PC end to end):**

- APK: `mcvs-offline-build34.apk`, sha256 `b21f9ae7072c2fb7109ac1e33a9d8d85cbdd715d22b8da2cf3cc54c649779175`, from the
  original 1.17.32 APK with the default patches (`fastsave` included: `ProfileSection.get_IsModified` and the three log sites
  of `Federation.SendRequest`/`FedRequestMessage.PrepareToSend` patched in `assemblies/Gameloft.OnlinePlatform.dll`, and its
  AOT images `lib/{arm64-v8a,armeabi-v7a}/libaot-Gameloft.OnlinePlatform.dll.so` removed; the stale-AOT notes are only
  XaLaunchANMP and Gameloft.Sequences, as before). Same key as builds 22-33 (certificate SHA-256 `fc0db84e…7357d16`), so it
  installs over build 33 and keeps the saves; zipalign and apksigner verify OK. A second build gives the same bytes. Built
  **without** `--art-extra art/local` (not in this build's machine), as build 33: the data installer shows the game's stock
  background.
- PC kit: `McvsOffline.PcKit.exe` sha256 `3f34e37352bb6da9b39174e7dbd5e806fd4356f0429af91b67dd0c66c311f5ef` (two
  publishes, same bytes; embeds the PC server DLL `b302b0ee…d83474`, server build 34), zipped as
  `McvsOffline.PcKit-build34.zip` (sha256 `612cbc73…d82102`).
- PC end to end on a temp copy of the Steam files (build 6372049): install (23 patches, `fastsave` last; six patched DLLs in
  `McvsOffline\bin`, Gameloft.OnlinePlatform the new one), verify (every written file, witness and the config read back),
  status `installed, current` (server build 34); ILVerify on the six patched DLLs gives the same findings before and after
  (EngineBridge 0, Game 1, Gameloft.Engine 290, Gameloft.Util 3, Gameloft.Templates 0, Gameloft.OnlinePlatform 0, offsets
  and paths stripped); a second install writes the same bytes; uninstall restores every Steam file and removes
  `McvsOffline\`.

**Defaults:** build 33's (`diagnostics.watchdog` true, `diagnostics.threadDump` true, `diagnostics.hitchDumps` 0,
`diagnostics.mode` false, `logging.fileLevel` info, `embedded.profile.gsMatchAutoSave` false, `embedded.physics.stepGate`
true, `embedded.physics.stepGateMode` always, `embedded.physics.stepGateTimeoutMs` 2000), plus `embedded.profile.fastSave` true
and `fastsave` in the default patch sets of the APK and of the PC install (23 patches on PC). The device readings of part 2
are on with the watchdog (Android).

**Device checklist:** one session on the S22 with the default settings, 2-3 bot matches in a row (one longer than 5 minutes,
one left from the pause menu), back to the menu after the last, then the checklists of part 1 (one `match N began/ended` pair
per match, the closing `frames:`/`physics:`/`profile:` lines at each end, the last match included, the native thread name, no
false exception file), part 2 (the `device:` first line and parts; the thermal status and the big cores' MHz per match
against the save times) and part 3 (two `skipped` normalize lines per modified save, the short game.log lines, the time from
a save's decision to its POST and the save hitches against build 33's, the boot and the first save against build 33's for
the JIT cost); then the part-3 A/B with "Faster profile saves" off for one match. On
PC: install over build 33, one match, `status` current and active. Send the logs.

**Open (build 34):** per-World update times and the TS/GS split of the step times (both need an IL probe); the `FromObject`
and `ToString("j")` cost of every save; the GPU frequency and the battery temperature; the PC witness lists (`crmtables`,
`jsonnorm`, `templates`, `gsautosave`, `fastsave`); whether a training match or a reconnect counts as a match (a connection
dropped in the middle of a match ends it early in the logs); the JIT cost of the dropped Gameloft.OnlinePlatform AOT image;
LAN in the match clock; nothing confirmed on a phone or on Windows.

## Build 33 (1.3.0, December 2026): issue #21, FPS dips in combat: the heavy diagnostics opt-in, a diagnostics mode for bug reports, frame-time and normalize diagnostics (part 1), no GS autosave during a match (part 2), the physics steps timed by thread and the step gate's modes (part 3)

On `wip/b33` (`McvsVersion.Build` is `33`). This section covers the first part of build 33 (the diagnostics and settings
changes), below under "Part 2" the GS World's mid-match autosave, under "Part 3" the physics step gate's counters and
modes, and under "Build 33 as a whole" the final test counts, defaults, checklist and open items.
The test counts in the next sentence are part 1's; parts 2 and 3 have their own. Tests: Tests 1664 (1648 passed), Embed 1423 (1420 passed), PcKit 63 (all passed), PcSpike 62 (61 passed); the solution, the embedded DLL against the APK's assemblies and the PC server DLL built. The 20 failures are all environmental and fail the same way on the base commit (`ceaa68c`): 13 need the Android data pack (`MCVS_DATAPACK`, not present here: the collector conformance tests, the bot-name and rival-emblem checks), 2 real-client end-to-end tests stop on a Newtonsoft "JSON integer too large" error, and 5 read Steam files this environment's copy lacks (no `Assets` folder, an incomplete `Data` folder: `RealPcDataPackDecodes`, the two depot-listing tests, `RealPcGameLoadTests`, the PcSpike data view). No APK or PC kit was built for this part.
Not yet tested on a phone or on Steam. Nothing here is claimed to fix a dip or a hitch: what changes on a device is to be
confirmed by a device log.

**Issue #21** (a player, build 30, Galaxy S26 Ultra at 120 Hz, unlock-all profile): the frame rate drops by 15-20% in
combat; the log has `json normalize` lines of 85-432 ms in the middle of matches (on the game thread, by the player's
reading); the player suspected the hitch probe of making hitches longer; the step gate's status line counted 9,856 waits in
20 minutes (the longest 8 ms).

What the code says about the suspicions:

- The HITCH snapshot itself reads `/proc/self/task` from the watchdog's own thread (no game-thread work), but the hitch
  dumps do not stay off the game thread: Mono's managed dump (build 32, the first 3 hitches of a start) suspends every
  managed thread, the game thread included, while it runs, and the native view reads every thread's `/proc` files and
  stacks and allocates while the hitch lasts. So a dumped hitch can be longer than it would have been; the other hitches are
  not affected by the probe.
- `logging.fileLevel` was `debug` by default: every request and response body went to `server.log`, mid-match too (the
  profile saves' bodies are hundreds of KB with an unlock-all profile). Written by the server's threads, not the game
  thread, but it costs CPU and garbage on a phone where the game shares the cores.
- The normalizes: build 30 cached the result per input text, so each one logged is a new text (a new save). Which World
  saves mid-match and why is the subject of the autosave part; this part makes the log say it.

**The changes (part 1):**

- **Hitch dumps opt-in.** New key `diagnostics.hitchDumps` (default 0, 0-10, Android only; on the settings page as "Thread
  dumps of hitches per start"): how many hitches of a start get a thread dump, managed (Mono's dump, at least 5 s apart)
  or else native, both kinds counted together. `diagnostics.threadDump` now covers only the STALL dumps (15 s and 180 s)
  and stays on. The watchdog itself stays on: STALL reports, `HITCH:` lines with the cheap `/proc/self/task` snapshot and
  `hitch over` lines, which now end with `dumped: a managed thread dump`, `dumped: a native thread dump`, `not dumped
  (hitch dumps are off)` or `not dumped (only the first N of a start)`. One `[watchdog] hitch probe on (...)` line per start
  says what this start dumps.
- **server.log at `info`.** The default of `logging.fileLevel` is `info` (one line per request, no bodies). A settings.json
  without the new marker `logging.fileLevelVersion` (33) that stored `debug` (every file written before build 33) gets
  `info` once, with one `settings: logging.fileLevel changed once from debug to info ...` line; `debug` chosen afterwards is
  kept, other stored levels are never touched (`Settings.MigrateDefaults`, the same pattern as build 30's
  `crm.botNamesVersion`).
- **Diagnostics mode (for bug reports).** New switch `diagnostics.mode` (default off; Android and PC): while it is on, each
  start runs with `server.log` at debug detail (`ServerOptions.FileLevelAtLeast`, so the stored `logging.fileLevel` stays
  as it is and the settings page shows it unchanged) and at least 3 hitch dumps (Android); the embedded host counts the
  starts in `diagnostics.modeStartsLeft` (`Settings.BeginDiagnosticsModeStart`, once per start, before the server loads
  its copy) and the third start turns the switch off for the next one. Off clears a leftover count, so turning it on again
  gives a new run of 3. A broken settings.json is never written. The `[status]` lines have a `diagnostics:` part (`mode on,
  start 2 of 3 (server.log at debug detail); 3 hitch dumps per start` or `mode off; 0 hitch dumps per start`). The standalone
  server ignores the switch.
- **Help texts** for `logging.fileLevel`, `gameLog.file`, `diagnostics.watchdog` and `diagnostics.threadDump` (they were
  empty), and for the two new keys.
- **Frame times per match** (watchdog, no IL change, nothing on the game thread): every 100 ms poll of the hitch probe
  reads the game's last frame time (`GameApplication.time`, the dt `UpdateWorlds` adds to `totalTime`; the same field in the
  Steam 1.17.30 `Gameloft.Engine.dll`) when the frame clock moved, and counts it in a histogram: samples, mean, longest, and
  how many were over 10.0, 13.3, 20.0 and 40.0 ms (1.2 times the frame time of 120, 90, 60 and 30 FPS; the review moved
  them up from 8.3, 11.1, 16.7 and 33.3 ms, at which a steady 120 FPS, whose dt jitters around 8.3 ms, counted about half
  its frames as late). It restarts at every match (the GS lobbyconfigs requests) with one line for the one that ended:
  `[watchdog] frames: match 3 (from its GS lobbyconfigs to the next match's): 1520 frame-time samples (the game's last
  frame, one per 100 ms poll): mean 9.1 ms, longest 52.0 ms; over 10.0 ms 6.1% (93), ...; 1 hitch of 700 ms or more` (also
  `before the first match`); the `[status]` lines show the current one. Whether the engine clamps or smooths that dt
  before it reaches `time` is not checked.
  These are samples (about one frame in 12 at 120 FPS), not every frame; a per-frame count would need a hook in every
  frame, which this part does not add.
- **The `json normalize` line** now says on which thread it ran (`thread 'name' #id (the game thread)` or `(not the game
  thread)`, from the watchdog's first heartbeat, which now records the game thread's managed id:
  `GameThreadWatchdog.GameManagedThreadId`, also for the step gate's per-waiter counters of the other part), the garbage
  collections during it (`GC gen0 +a, gen1 +b`), the game methods that asked for it (the same caller chain as the
  `profile:` lines), and the last profile save's World with how long before the normalize it started (`the last profile
  save: the GS World's, 12.3 ms before`).
- **Profile saves per World**: the `[status]` line's data-hooks part ends with `profile saves by World: GS 5, TS 3, client
  2 (match 4 so far: GS 2)` (every `TObject.FromObject` of a `GameObject`, counted past the 40-line limit of the `profile:`
  lines; the last save's World and time are kept past it too).
- **Dump headers**: the native view's and the managed dump's header lines end with `; N ms into the capture, GC gen0 +a,
  gen1 +b since it started`, so a dump's own cost can be told from the hitch.
- `McvsVersion.Build` 33.

**Defaults after this part:** `diagnostics.watchdog` true, `diagnostics.threadDump` true (STALL only),
`diagnostics.hitchDumps` 0, `diagnostics.mode` false, `logging.fileLevel` info. The embedded host writes
`diagnostics.mode` (both platforms) and `diagnostics.hitchDumps` (Android) into settings.json for the page.

**Not checked:** on a phone (all of it); on Steam: the PC suites ran against the Steam files in this environment, but the
game was not started on Windows (the `frames:` lines, the `diagnostics:` status part and the diagnostics mode's debug
server.log are not checked there); the Steam files here have no `Assets` folder and an incomplete `Data` folder, and the
Android data pack is not present, so the tests that need them failed for that reason only (listed under Tests above).

**Not done in this part (open):**

- The per-World update time on the game thread: there is no existing hook around `World.Update(dt)` (the loop in
  `GameApplication.UpdateWorlds`); measuring it would need an IL probe there (a clock read before and after each
  `item.Update(dt)`, fingerprinted with the game's code as fallback).
- An allocation-light native view (the hitch dumps are off by default now instead).
- The step gate's counters per waiter and the step gate's modes: done in part 3 (below), by thread rather than by World
  kind (why: part 3). The GS World's mid-match autosave is part 2, below.

**Checklist (phone):** a start with the default settings: one `[watchdog] hitch probe on (...); no hitch dumps
(settings diagnostics.hitchDumps 0); stall dumps on` line; no `threaddump-hitch-*.txt` file; every `hitch over` line ends
with `not dumped (hitch dumps are off)`; `server.log` without request bodies, and, on a settings.json from build 32, one
`settings: logging.fileLevel changed once from debug to info` line in bootstrap.log (not at the next start); play 2-3
matches on the 120 Hz screen: one `frames: match N` line per match (how many samples over 10.0 and 20.0 ms in combat), the
`json normalize` lines (thread, GC counts, callers, the last save's World and how long before) and the `[status]` line's
`profile saves by World` part; whether the dips feel different from build 32. Then turn on **Diagnostics mode (for bug
reports)**, restart: `settings: diagnostics mode, start 1 of 3`, `diagnostics: mode on, start 1 of 3` in the status line,
request bodies in server.log, the first 3 hitches dumped (`dumped: ...`, the dump headers' `N ms into the capture, GC ...`);
after the third start the switch is off on the page. Send the logs.

### Part 2: the GS World's periodic autosave left out during a match (patch `gsautosave`)

**Why.** Part 1 made the log say which World saves the profile; the code already says that the match server inside the
game (the GS World) saves every player's profile every 5 minutes during a match, and with an unlock-all profile each save
is a few hundred milliseconds of work, probably on the game thread (part 1's `json normalize` lines will say; those of
issue #21 are 85-432 ms; the
build-30 cache leaves one normalization per save, and the save still writes the whole profile). What the decompiled Android 1.17.32 `Game.dll` shows (read
in a scratch folder, nothing of it in the repository; the Steam `Game.dll` has the same code):

- `PlayerProfileComponent.OnConstantUpdate` (every frame, every profile of every World) calls `OnUpdateOnline`, which starts
  `AutoSaveAsync` when `World.IsServer() && AutoSave && DateTime.Now > nextSaveDate`. `nextSaveDate` is
  `Now + AutoSaveIntervalMinutes` (5 by default in `ProfileComponent`), reset when the profile section is set, when
  `AutoSave` changes and after every save (`DoSaveProfile` starts with `ResetAutoSaveTimer()`).
- The GS World sets `AutoSave = true` in its handshake (`GameServerComponent`, for TS and GS alike: only the profile lock is
  TS-only), so a match longer than about 5 minutes after the handshake gets a GS save in the middle, and another every 5
  minutes. The client World never autosaves (`IsServer()`), the TS World turns `AutoSave` off when it pauses for a match.
- What changes the GS World's profile during a match: the match result (wins, kills, deaths, headshots, MVPs, XP, Glicko,
  trophies, mercenary counts) is applied only at the match end (`GameplayComponent.OnMatchOverAsync`); achievement and
  time-limited contract progress is counted live from the kill events (`BaseAchievementsComponent`, server Worlds only),
  and a contract milestone reached mid-match claims its rewards into the profile then (`TimeLimitedAchievementsComponent`).
  A level-up (`ComputeLevel`), an IAP tracking ack, a daily-shop refresh and the TS's saves call `SaveProfile` themselves and
  are not the periodic autosave.
- What saves it anyway: `OnMatchOverAsync` saves every connected player's whole profile and then disables its saves
  (`SaveProfile`, then `DisableSave`), after the result is applied; a player who leaves or loses the connection is saved by
  `CloseConnection`/`CloseConnectionAsync` → `SaveAndReleaseProfile`. A save writes the whole profile, not a delta.
- So what only the periodic autosave writes is the in-progress match state (that match's live achievement and contract
  progress and a milestone reward claimed mid-match), and it matters only when neither save runs: the process killed in the
  middle of a match (the game closed, the phone ending it in the background; `DoPauseServer` does not save the GS). Then
  the match result is lost in both cases; with the autosave left out, that match's progress since the handshake is lost
  too. That is the condition the plan set for default false, so the default is false.

**The change.** New default patch `gsautosave` (Game.dll, Android and PC: one fingerprint for `ResetAutoSaveTimer`, one per
build for `OnUpdateOnline`, whose bodies differ only in the source path given to `FireAndForgetTask`). Once the game's
condition holds, `OnUpdateOnline` asks `Game.McvsProfileAutoSave.Allow(this)` first; on false it calls the game's own
`ResetAutoSaveTimer()` and returns, so the hook is asked once per due autosave (at most once per 5 minutes per profile),
not every frame. `Allow` forwards to `McvsOffline.GameDataHooks.ProfileAutoSave` and answers true (the game's autosave)
when McvsOffline.Server.dll is missing or throws (the `hooksMissing` latch). The hook answers false only for a profile
whose World's `Server.ServerType` is GS while `embedded.profile.gsMatchAutoSave` is false; the TS World's autosave, every
other save and everything when the setting is true are the game's. The GS World only hosts a match (lobby, battle,
results), and after the match end its saves are disabled anyway, so "the GS World" is "during a match".

- New key `embedded.profile.gsMatchAutoSave` (default false, both platforms, Gameplay group, "Save the profile during a
  match", applied at the next start); the embedded host writes it into settings.json and logs `settings
  embedded.profile.gsMatchAutoSave false (...)` at every start. Without the patch (an older APK or kit) it changes nothing.
- Log: `[game] profile: the GS World's periodic autosave is due: left out (embedded.profile.gsMatchAutoSave false; ...;
  N left out this match)` or `... the TS World's periodic autosave is due: the game's save (...)`, at most 20 per process;
  the `[status]` data-hooks part ends with `periodic autosaves due: GS 2, TS 1 (GS left out 2, 1 this match;
  gsMatchAutoSave false)` (or `none yet (gsMatchAutoSave false)`), next to part 1's `profile saves by World`.
- The part-1 counter of saves per World kind (total and this match) covers the P0 item; part 2 adds only the autosave one.

**Evidence (real assemblies, net8).** `RealGsAutoSavePatchTests`: the fingerprints of both builds; the exact patched IL on
both builds (six instructions after the condition's last `brfalse.s`, the rest as shipped, `ResetAutoSaveTimer` and
`OnConstantUpdate` unchanged); `OnUpdateOnline` itself run on a `PlayerProfileComponent` whose World is made of the game's
own objects (a `SynchronizationComponent` with an enabled `ServerComponent` of type GS or TS): the shipped code takes the
autosave path, the patched code with the real `GameDataHooks` leaves the GS one out and restarts the timer (`Now + 5
min`), does not ask again until it is due, takes the game's path for the TS World and for the GS World with the setting
true (the whole path runs and restarts the timer), and does nothing for a profile that is not due, has AutoSave off or
lives in a client World; without the server DLL the game autosaves and the latch is set; a server without the hook and a
patched Game.dll are refused; ILVerify accepts the patched method and the helper (the whole assembly keeps its 237 shipped
findings, none new). `ProfileAutoSaveHookTests` (look-alike types): only GS with the setting false is left out, unknown
objects answer true, the per-match count, the line limit. `AndroidOutputUnchangedTests` pins build 33's Game.dll (every
other file is build 32's); the patch lists, help texts, note counts and PC plan tests are updated.

**Tests (part 2).** Tests 1666 (1650 passed), Embed 1434 (1431 passed), PcKit 63 (all passed), PcSpike 62 (61 passed); the
solution, the embedded DLL against the APK's assemblies and the PC server DLL built; ILVerify ran (`dotnet-ilverify` 8.0.0
installed outside the repository, `MCVS_ILVERIFY`). The 20 failures are the same environmental ones as in part 1. No APK
or PC kit was built.

**Defaults after part 2:** part 1's, plus `embedded.profile.gsMatchAutoSave` false and `gsautosave` in the default patch
set of the APK and of the PC install.

**Not checked:** on a phone or on Windows (the game was not run). Whether leaving out the mid-match save removes a hitch
that a player can see is not confirmed: the log will say how many GS autosaves a match had (`periodic autosaves due`) and
the `json normalize` lines will say what is left. The data pack was not available, so whether a template changes
`AutoSaveIntervalMinutes` for the profile was not checked (the code's default is 5).

**Checklist (phone, part 2):** after the APK update, `settings embedded.profile.gsMatchAutoSave false (...)` in
bootstrap.log; play a match longer than 5 minutes: one `profile: the GS World's periodic autosave is due: left out` line
per 5 minutes of it, no `profile: save in the GS World` line in the middle of the match (one at its end), the status
line's `periodic autosaves due: GS n (GS left out n, ...)`; after the match the profile has the match's result, XP and
contract progress; with the switch on (restart): the GS saves are back in the middle of a long match. Close the game in
the middle of a match once with the switch off: the next start has the profile of before that match (expected). Leave a
match that ran longer than 5 minutes from the pause menu with the switch off, after a contract step was reached in it:
the contract progress is kept (the leave's save; `GameServerComponent.CloseConnectionAsync` returns without saving if the
GS `GameObject` is already disposed, which the code alone does not rule out).

### Part 3: the physics steps timed by thread, and the step gate's modes

**Why.** Issue #21's `[status]` line counted 9,856 waits at the physics step gate in 20 minutes (the longest 8 ms), but
not who waited (the game thread, which then has less of its frame left, or the client's deferred step on a pool thread),
how long each step held the gate, or what a match looked like on its own. What the decompiled Android 1.17.32
`Gameloft.Engine.dll` shows (read in a scratch folder, nothing of it in the repository):

- `World.UpdatePhysicsSimulation` calls `PhysicsComponent.UpdateSimulation(count, dt)`, which first waits for the previous
  frame's deferred step (`WaitDeferred`), then runs `UpdateSimulationSteps` (the patched method, inside the gate) on a
  loading-pool thread for a client World (`Deferred = !World.Headless && DefaultDeferred`, `World.RunTask`) and on the game
  thread for the TS and GS Worlds. `WaitDeferred` is `WaitAndWork(ExecuteNativeTasks | ExecuteTask)`: when the client's
  task has not started by the next frame, the game thread runs it itself. So the stepping thread tells the game thread
  from the pool, not the World: the game thread steps the TS and GS Worlds, and sometimes the client's.
- The hooks get no World: `McvsPhysics.EnterStep()` and `ExitStep()` take no argument. Times per World kind (client, TS,
  GS) would need an IL change (the `PhysicsComponent` passed to the hook); this part changes no IL, as planned, and counts
  by thread. The plan's "per World kind" item is therefore done per thread only (open, below).
- `LevelArguments.ReloadSceneComponents` is never set to true in the shipped assemblies, so a `PhysicsComponent` that is a
  scene component is built once per World. But `World.ExecuteLoadLevel` uncreates the level's components and builds them
  again at every level load, and whether `PhysicsComponent` is a scene or a level component is decided by data (.tx) that
  was not checked here (review). So with the default settings the client World's Havok world is expected to be the only
  multithreaded one in the process (the TS and GS Worlds are single-threaded since device test 2; on PC every World is),
  to be confirmed by a device log (the `[status]` line's `physics: N Havok worlds built (..., M multithreaded)`).

**The change (no IL change).**

- `GameHooks.EnterPhysicsStep` answers true for every step that is not a re-entry, so the patched `finally` always calls
  `ExitPhysicsStep`. The exit releases the gate only when its thread holds it (as before) and counts the step. A step that
  timed out at the gate still steps without it, as before; it now exits too, which does not release the holder's gate.
- New `embedded.physics.stepGateMode`: `always` (the default: every step through the gate, the same waits and timeouts as
  builds 2-32, and a step that timed out is not waited for), `auto` (the gate only once two multithreaded Havok worlds were
  built; then a step still running without the gate is waited for, within the timeout, before the next one takes the
  gate) or `off`. `embedded.physics.stepGate` false still means off, whatever the mode; an unknown value is `always`, with
  a warning. The count of multithreaded Havok worlds comes from `PhysicsMultithreading` and never goes down (the hook does
  not see a World go away); when `auto` starts gating, one `[boot] physics: step gate auto: a second multithreaded Havok
  world was built ...` line says so. With the default settings `auto` is expected never to gate (one multithreaded Havok
  world; if the client's `PhysicsComponent` is rebuilt at each map, `auto` starts gating at the second match, the safe
  direction), and on PC it never does. The embedded host writes `always` into settings.json on both platforms and logs any value other than
  the defaults in its A/B warning; the settings page shows it read-only ("Physics step gate mode", Advanced).
- Counters, with any mode (one `Stopwatch` read at the enter and at the exit, under the gate's short lock): per stepping
  thread (the game thread, known from the watchdog's heartbeat, `GameHooks.GameThreadId`; other threads; or, before the
  first heartbeat, "a thread not known yet", shown only when it has steps): the steps, the time they held (total, longest,
  how many 4 ms or more), the gate's waits by the waiting thread (count, total, longest), and the overlaps (a step began
  while another World's step was running: with `always` only after a timeout; with `auto` before it gates, and with `off`,
  it is what the gate would have kept apart).
- `[status]` line: `physics: 2 Havok worlds built (1 server Worlds made single-threaded, 1 multithreaded), step gate
  always: N entries, M waited (...), T timeouts; steps on the game thread N (held X ms in all, max Y ms, A of 4 ms or more;
  W gate waits, T ms in all, max Z ms), on other threads ...; O overlaps (a step began while another World's step ran: on
  the game thread a, on other threads b); match K so far: ...` (the build-30 part is unchanged; with `auto`: `step gate auto
  (not gating: 1 multithreaded Havok world built)`).
- Per match (the GS lobbyconfigs requests, as the `frames:` lines of part 1): the counters restart, with one `[game]
  physics: (match N ended, from its GS lobbyconfigs to the next match's) steps ...; step gate always` line (or `(before the
  first match)`) written by the first step after the next match began; at most 200 per process.

**Evidence.** `RealPhysicsPatchTests.TheRealStepsAreCountedInEveryGateModeAndNeverLeftInFlight`: the real
`UpdateSimulationSteps` of the APK's `Gameloft.Engine.dll`, patched, runs against the real `GameHooks` (through a stand-in
server that forwards to them) in `always`, `off` and `auto`: each step, also one that throws, enters and exits, none is
left in flight, `always` counts gate entries and leaves the gate free, `off` and `auto` with the client's multithreaded
Havok world (built through the patched `UseMultithreading`) take no gate. The existing real tests (fingerprints, exact IL,
Exit exactly when Enter answered true, ILVerify) are unchanged and pass: the 'physics' patch output is the same, so the PC
fingerprints and output pins are untouched. `PhysicsHooksTests` (threads on net8): the mode parsing and `stepGate` false;
`auto` lets two steps run together with one multithreaded world (an overlap, no gate entry); `auto` with a second one
waits for the step already running, then serializes; `always` does not wait for a step that timed out (unchanged); `off`
still counts and times the steps by thread; the waits are split by the waiting thread; one line and fresh counters per
match. The existing gate tests pass (the timeout test now expects true and an exit). `EmbeddedHostTests` (the host writes
`always`, reads `auto`, warns on an unknown value), `PcHostWiringTests` (PC writes `always`), `SettingsSchemaTests` (the
read-only key between the gate and its timeout).

**Tests (part 3).** Tests 1667 (1651 passed), Embed 1445 (1442 passed), PcKit 63 (all passed), PcSpike 62 (61 passed);
the solution, the embedded DLL against the APK's assemblies and the PC server DLL built; ILVerify ran. The 20 failures are
the same environmental ones as in parts 1 and 2. The new physics tests also passed 5 runs in a row. No APK or PC kit was
built.

**Defaults after part 3:** `embedded.physics.stepGate` true, `embedded.physics.stepGateMode` always (the gate behaves as
in build 32), `embedded.physics.stepGateTimeoutMs` 2000.

**Not checked:** on a phone or on Windows (the game was not run). Whether `auto` or `off` changes the dips is not known:
with the default settings `auto` means no gate at all on the phone, the client's multithreaded step running next to the
single-threaded TS/GS steps. Device test 2's hypothesis says that is safe (only multithreaded worlds share the job queue),
but the gate was part of that fix and the hypothesis is not confirmed on a device, so `auto` and `off` are A/B runs that
could bring the device-test-2 freeze back.

**Checklist (phone, part 3):** with the default settings, play 2-3 matches: the `[status]` lines' `physics:` part (`steps
on the game thread`, `on other threads`, the gate waits of each, the longest hold, the overlaps, which stay 0 or at the
timeouts with `always`) and one `[game] physics: (match N ended ...)` line per match; compare the game thread's waits per
match with issue #21's 9,856 in 20 minutes. Only if the owner agrees (it can bring back the device-test-2 freeze): set
`embedded.physics.stepGateMode` to `auto` in settings.json, restart, check `step gate auto (not gating: 1 multithreaded
Havok world built)`, play 2-3 matches (the overlaps count up, the game thread's gate waits stay 0); on any freeze, wait
60 s, send the logs and go back to `always`. Either way, read `M multithreaded` in the `[status]` line's `physics: N Havok
worlds built (...)` after 2-3 matches: 1 means `auto` does not gate with the defaults; one more per match means it gates
from the second.

### Review fixes (after part 3)

Two code reviews of parts 1-3 found no blocker; what was confirmed is fixed, with tests:

- **Hitch dumps over the limit.** A managed dump was given to any hitch at least 5 s after the last one while managed dumps
  were left, whatever its number, so N = 3 could dump 5 hitches (up to 2N - 1). Now only the first N hitches of a start get
  a dump, managed and native counted together, as documented (`GameThreadWatchdog.CheckHitch`;
  `OnlyTheFirstHitchesGetADumpWhateverItsKind`, which fails without the fix). The default (0) was not affected.
- **The diagnostics mode turned off and on between two starts** continued the old count. A settings save that turns
  `diagnostics.mode` on or off now clears `diagnostics.modeStartsLeft` (`Settings.SetAndSave`); saving it unchanged keeps
  the run going (`TheDiagnosticsModeCountsItsStartsThenTurnsItselfOff`).
- **Stale match numbers.** The physics step counters and the profile save and autosave counters read the match number
  before their lock, so a step on another thread could bring the number of a match that had just ended and start that
  match again (a false `physics: (match N ended)` line, the new match's first steps lost); a match number that could not
  be read cleared the current match's save counts. Match numbers only go up now, and a failed read is ignored
  (`AStaleOrFailedMatchNumberDoesNotSwitchMatches`, `AStaleOrFailedMatchNumberKeepsTheMatchCount`). Log lines and counters
  only; no gameplay effect.
- **No BootTrace lock per physics step.** The match number came from `BootTrace.GsLobbyConfigs`, which took the lock every
  server request's start and end also takes, on every physics step's exit on the game thread. It is now a volatile copy
  written under that lock and read without it.
- **The step gate's short lock** no longer builds text: `ExitPhysicsStep` copies the ended match's counters under the lock and
  writes the line after it, and releases the gate and the in-flight counts in a `finally`; the status line copies the
  counters and formats them outside the lock; `EnterPhysicsStep` answers true once a step is in flight, whatever its
  logging does.
- **Frame-time thresholds** moved from 8.3, 11.1, 16.7 and 33.3 ms to 10.0, 13.3, 20.0 and 40.0 ms (above, part 1): at
  120 FPS the dt jitters around 8.3 ms, so a smooth match could look like a 40% dip (`FrameTimesGetAHistogramPerMatch`
  now samples 9.5 ms frames and counts none of them).
- **The `json normalize` line's stack walk** is limited to the first 40 lines of a process (`NormalizeCallerLines`; the
  later lines say `callers not walked`); the lines themselves have no limit (`OnlyTheFirstNormalizeLinesWalkTheStack`).
- **Docs and help texts:** "auto never gates with the defaults" is now "expected", with a device check (part 3); the GS
  autosave's work is "probably on the game thread" until the normalize lines say; "Save the profile during a match" says
  contract and achievement progress (a match's kills are part of its result, applied only at its end); the diagnostics
  mode's help says the dumps can make hitches noticeably longer; part 2's checklist adds leaving a long match from the pause
  menu (`CloseConnectionAsync` returns without saving when the GS `GameObject` is already disposed, which the code alone
  does not rule out).

Not changed: nothing found by the reviews touched the defaults' behaviour (the `always` gate, `gsautosave`, the
`logging.fileLevel` migration). The `physics:` lines and counters of the PC host run the same code (not run on Windows).

**Tests (review fixes).** Tests 1667 (1651 passed), Embed 1449 (1446 passed), PcKit 63 (all passed), PcSpike 62 (61
passed); the solution and the embedded DLL against the APK's assemblies built. The 20 failures are the same environmental
ones as in parts 1-3. The changed watchdog, physics, autosave and normalize tests passed 3 more runs in a row. No APK or PC
kit was built.

### Build 33 as a whole

**Tests (final, after the review fixes):** Tests 1667 (1651 passed), Embed 1449 (1446 passed), PcKit 63 (all passed),
PcSpike 62 (61 passed). The 20 failures are environmental and fail the same way on the base commit `ceaa68c`: 13 need the Android
data pack, 2 real-client end-to-end tests stop on a Newtonsoft "JSON integer too large" error (without the data pack they
fall back to the storage tests' synthetic dump, whose `Profile.Big` is deliberately larger than an Int64, and the real
client's normalize cannot read it), 5 read Steam files this copy lacks (it holds only the root DLLs, the exe and
`Data/MCVS.game`). These counts were taken without `ilverify` installed, so the ILVerify tests skipped; with it installed
afterwards, Embed ran again (1449, 1446 passed, the same 3 Steam-copy failures, no ILVerify skip), and the ILVerify tests of
Tests (`PcEmbeddedAssemblyTests`, 7/7) and PcSpike (`MarkerPatchTests`, 11/11) passed.

**Checks (APK, PC kit, PC end to end):**

- APK: `mcvs-offline-build33.apk`, sha256 `f26ae9d87e672e01df7f98653e80c0ddf158755250f78ffca1e60eec7d8850bc`, from the
  original 1.17.32 APK (sha256 `99c4f70f…8028b`, Gameloft's signature verified) with the default patches (`gsautosave`
  included; `Game.McvsProfileAutoSave` is in its `Game.dll`). Same key as builds 22-32 (certificate SHA-256
  `fc0db84e…7357d16`), so it installs over build 32 and keeps the saves; zipalign and apksigner verify OK. A second
  build gives the same bytes. Built **without** `--art-extra art/local` (that folder was not in this build's machine):
  the launcher icon and launch screen are the project's own as before, but the data installer shows the game's stock
  background instead of the Marketing Detail B one; rebuild with `--art-extra` to put it back (the build is reproducible).
- PC kit: `McvsOffline.PcKit.exe` sha256 `9aad4151a7ef0e880ccadff5cddd7d60eb38d94a8a71607d17575b720a2524e9` (two
  publishes, same bytes; embeds the PC server DLL `837d8ca9…8fc964`, server build 33), zipped as
  `McvsOffline.PcKit-build33.zip` (sha256 `879915bc…d9f6fe`).
- PC end to end on a temp copy of the Steam files (build 6372049): install (22 patches, `gsautosave` included), verify
  (every written file, witness and the config read back), status `installed, current` (server build 33); ILVerify on the
  five patched DLLs gives the same findings before and after (EngineBridge 0, Game 1, Gameloft.Engine 290, Gameloft.Util 3,
  Gameloft.Templates 0, offsets and paths stripped); a second install writes the same bytes; uninstall restores every
  Steam file and removes `McvsOffline\`.

**Defaults:** `diagnostics.watchdog` true, `diagnostics.threadDump` true (STALL dumps only), `diagnostics.hitchDumps` 0,
`diagnostics.mode` false, `logging.fileLevel` info (a stored `debug` becomes `info` once), `embedded.profile.gsMatchAutoSave`
false with `gsautosave` in the default patch sets, `embedded.physics.stepGate` true, `embedded.physics.stepGateMode`
always, `embedded.physics.stepGateTimeoutMs` 2000.

**Device checklist:** the checklists of part 1, part 2 and part 3 above, in one session with the default settings and 2-3
matches on the 120 Hz screen (one longer than 5 minutes, and one longer than 5 minutes left from the pause menu), then the
diagnostics mode (turn it off and on again once: the next start is `start 1 of 3`); the multithreaded Havok worlds
counted (part 3); the `auto` run only if the owner agrees. Nothing in build 33 is claimed to fix a dip or a hitch: the logs of that session decide.

**Open (not in build 33):**

- Per-World update time on the game thread: needs an IL probe around `item.Update(dt)` in `GameApplication.UpdateWorlds`.
- The step times per World kind (client, TS, GS) instead of per thread: needs the `PhysicsComponent` passed to the step
  hook (an IL change of the 'physics' patch).
- An allocation-light native view (hitch dumps are off by default instead).
- Out of scope by plan: an `IsModified` digest, a capped update rate for the server Worlds, a faster normalizer, moving
  `IsModified` off the game thread, the watchdog off by default.
- Whether the data pack changes `AutoSaveIntervalMinutes`; the `GamePatchProbe` and `PcInstaller` witness lists (they also
  leave out `crmtables`, `jsonnorm` and `templates`).
- Whether the client's `PhysicsComponent` is rebuilt at each level load (data-driven; decides when `auto` starts gating),
  and whether the engine clamps or smooths the dt the `frames:` lines sample.
- Nothing is confirmed on a phone or on Windows (the game was not started on Windows; activation is not checked).

## Build 32 (1.2.0, November 2026): the template reader without its quadratic name scan (the 27.7 s agent-select freeze), the same for the saves' writer and the loads' merge, a profile lock left by an earlier start answered as released, managed dumps at the first hitches

On `wip/b32` (`McvsVersion.Build` is `32`). Tests: 1655, Embed 1418, PcKit 63, PcSpike 62, all passed (the solution, the embedded and the PC server DLLs built). The APK (same key, zipalign and apksigner OK;
`Gameloft.Templates.dll` patched and its AOT images dropped) and the PC kit are built; the PC end to end on the Steam files
passed (install, verify and status `installed, current`, six codeBases, ILVerify findings unchanged on all five patched DLLs
and none in the server, a second install writes the same bytes, uninstall restores every file). Not yet tested on a phone or
on Steam.

**The owner's build-31 log** (Galaxy S25 Ultra SM-S938B, unlock-all profile of ~611 KB; session `20261111-182001`, watchdog
and hitch probe on):

- Build 31's restore works: per bot the `MCVS_Meta` loads are 8-20 ms restores, about 40 ms of database work per bot.
- **One frozen agent select:** a single hitch of 27,656 ms (18:21:22.5 to 18:21:50.1, no frame at all) while the GS added its
  bots about every 4 s (crm lines at 26.07, 30.09, 34.05, 38.17, 42.13, 45.84). The managed dump of the 15 s STALL at 18:21:37
  has the game thread in `GameServerComponent.<CloseRoom>d__86.MoveNext` [0x549] → `GameMatchmakingComponent.SpawnBot` →
  `MultiplayerComponent.CreateBotWithProfile` [0x70] → `GetProfileTemplate` → `GameProfileSection.GetTemplate` →
  `JsonTemplateReader` `ReadTemplate` → `ReadObject` ×4 → `BindNodes` [0x2f] → `TNode.HasName` → `TNode.Node` →
  `TName.op_Equality` → `string.Equals`: `$default` → `/Profile` → `CrmStandardData` → `Inventory`.
- **Why:** with instant bots (MinPlayers 1, MaxOpenTimeInSeconds 0) `CloseRoom` spawns all 7 bots in one `MoveNext`
  (`while (Bots.Count() < n) SpawnBot();`, IL_0549-0566), and each bot's template is the human's profile read again from
  its text (`GetTemplate` has no cache). The reader binds each property with `HasName` and then `Add`'s conflict scan, two
  linear scans of the children: k² name comparisons for an object of k properties. The unlock-all
  `CrmStandardData.Inventory` has one key per ledger key, 11,368: about 129 million comparisons per read, about 3.6-4 s
  on the phone. `OnConstantUpdate`'s `FillWithBots` adds no bot here (with MinPlayers 1 its target is at most 1).
  **Correction to build 31's text:** the build-30 log's "one bot every 5.2 s" was most likely this same `CloseRoom` loop
  (one frozen lobby), not `OnConstantUpdate` (an inference; the build-30 log was not read again).
- **The other hitches of the start** (from game.log and server.log around each; about 76 s frozen in all):
  the TS's first profile load at boot (8.4 s, STALL 18:20:33.8) and the GS World's (18:21:09.1-16.2, 7.1 s): each a template
  read plus the profile's game-object creation; two profile reloads at boot (3.7 s each), because the profile still carried
  `ProfileOwnerRoomId` from the previous process (`TakeProfileLock` → `MakeSureProfileIsUnlocked`: kick, reload every 1 s for
  5 s); the reload back in the menu (18:26:18.2-22.5, 4.3 s); the saves (Play 3.2 s, results 7.3 s with two overlapping
  `DoSaveProfile`, menu 4.1 s, boot ~3.7 s): the template **writer** (`TObject.FromObject`, ~2.3-3 s), the normalize
  (375-636 ms) and ~0.4 s to build the request; the match start (1.06 s) and 3 hitches before the probe was armed: not
  determined (no lines, no dump).

**The changes:**

- New default patch `templates` (`Gameloft.Templates.dll`, Android 1.17.32 and Steam 1.17.30, the same fingerprints;
  `patcher/Patches/TemplatesPatch.cs`): `JsonTemplateReader.ReadObject` gives an object of 8 properties or more a
  `Dictionary<TName, TNode>` of the children it has bound, and binds each property with `McvsBind`: found → the game's
  `MergeWith` on that child, not found → `Add(child, false)` and into the dictionary; attribute names (`@base` among them) and
  a null name go to the game's `BindNodes`. `ReadArray` adds each element with `Add(node, false)` (`TArray.Add` names a new
  element `[Count]`, which no earlier one has). Why the result is the shipped one: the parent is the reader's own new
  `TObject`, its children change only through this loop, a merge changes the found child's subtree and keeps its name, so the
  dictionary always holds the node `Node(name)` finds first and the conflict check after a negative `HasName` can never fire.
  Every bot still gets a tree of its own (nothing cached, nothing shared). Pure IL, no server needed; the patcher drops
  `Gameloft.Templates.dll`'s AOT image (JIT) like the other patched assemblies', and the PC install redirects it as a fifth DLL.
  Every changed method and every game method the argument relies on (BindNodes, the two ReadNode, ReadValue, TNode's Add, Node,
  HasName, MergeWith, ChangeName, TArray's and TValue's Add/MergeWith, TName's equality and hash) is checked against its
  fingerprint first.
- **Tests on the real assemblies of both builds** (shipped vs patched vs patched without the server DLL): an unlock-all-shaped
  profile (the 11,368 keys of `server/Content/unlocks.json`, the kill-signature lists, 21 mercs, 611,274 chars) gives the
  shipped tree line for line (47,117 nodes: types, names and name types, values and value types, order, parent links,
  annotations, bases); 32 edge cases (`a`/`.a`/`'a'`, path merges, `@value`, a local `@base`, a null value merged with an
  object, attributes, child and quoted names, odd names, errors) and 400 random documents give the same tree or the same
  exception type and message; two reads share no node and changing one leaves the other unchanged; ILVerify: no finding
  before or after (0 shipped findings in the assembly). **Timing** of `GetTemplate`'s body on that profile (best of 3, this
  4-core machine): Android DLLs shipped 392-564 ms, patched 29-40 ms (10-20×); Steam DLLs shipped 345 ms, patched 40 ms
  (9×). On the phone, about 0.15-0.3 s per read instead of ~4 s is an estimate, not a measurement.
- **What it should change on the phone** (to be confirmed by a device log): the agent-select freeze (7 template reads), the
  template-read part of the first profile load of each World and of every reload (boot, the ownership loop, the menu); with
  the second part below, the writer part of every save and the default-profile merge of every load.
- **Second part, the writer, `Copy` and `MergeWith`** (the same `templates` patch, the same fingerprints on both builds):
  `DefaultConverter.ConvertToTemplate` (the writer behind `TObject.FromObject` of every profile save:
  `GameProfileSection.FromGameObject`), `TNode.Copy` and `TNode.MergeWith` (`ProfileManagerComponent.ValidateProfileVersion`:
  `LoadDefaultProfile().MergeWith(template)` at every profile load; also the reader's own merges) added each child with
  `Add(child)`, whose conflict scan made the 11,368-key Inventory cost about 65 million name comparisons per save, and
  `MergeWith` scanned with `Node(name)` per child too. Now:
  - the writer: when `CreateTemplateNode` gave a new, empty, exactly-`TObject` node (`McvsConvertBegin`), each child goes
    through `McvsConvertAdd`: from the 8th child a `HashSet<TName>` of the node's children's names (built from them once, then
    kept): a name not in it → `Add(child, false)`; a name in it (a duplicate: the game's check throws) and a null name → the
    game's `Add(child)`. Why it is exact: the node is the method's local, every child came through this call, and every
    converter of the game (Gameloft.Templates, Engine, Game; both builds read) returns a node it has just created and keeps no
    reference to it. A child that already has a parent (a converter that returns a node of another tree; none does) turns the
    set off for the whole process (`TNode.mcvsShared`), every later conversion takes the game's checks.
  - `Copy`: the same set (`McvsCopyAdd`) when the copy is exactly a `TObject`: the copy is new (`CopyNode` empties its list),
    each child is a new copy, and copying the next child only reads the source.
  - `MergeWith`: its loop starts at `McvsMergeFrom(list)`'s index instead of 0. For an exactly-`TObject` node with all names
    different, a source of 8 children or more that is not the node itself, it runs the game's loop with a
    `Dictionary<TName, TNode>` of the node's children instead of `Node(name)`, `Add(copy, false)` for a name not there, the
    game's own `SetNode` for a null value, the game's `MergeWith` into a found child (only TObject, TArray, TValue: the only
    node types of the game). After each merge into a child it checks that the node's child list is the same list with the
    same count and the same last child; anything else (only possible when the tree is not a tree: a node in two lists, a node
    that is its own descendant) and a null name hand the loop back to the game at the next element, on the state as it is.
  - `TObject.ToString("j")` reports its time (`TemplateToJson`).
  - Not changed: `TArray` parents (lists; at most 1,512 elements in the unlock-all profile: about 1 million comparisons), the
    reader's arrays were done in the first part.
- **Tests of the second part on the real assemblies of both builds** (`RealTemplatesWriterTests`, shipped vs patched vs
  patched without the server DLL): a profile-save-shaped object graph (a GameObject-like `ITemplatable` root with 15 component
  children, the 11,368-key Inventory dictionary, lists, an int-keyed dictionary of 400 gears, enums, dates, nulls, a value
  declared as object; 26,044 nodes) gives the same tree and a byte-identical `ToString("j")` (381,430 chars); 13 child-name
  cases (duplicates before, at and after the 8th child, empty, odd and case-different names) and a converter that returns one
  node for three properties give the same tree or the same exception type and message (`Conflict with name ...`);
  `Copy` of the unlock-all profile, `DefaultProfile.MergeWith(profile)` and a second merge into a copy of the result give
  the same trees; 8 hand-made trees that are not trees (a node in two lists whose array merge removes it from the object
  being merged, duplicate names on either side, an object merged with itself, a source that contains the target, an object
  that is its own child, duplicates in a copy) and 300 random tree pairs (900 Copy/MergeWith outcomes, 349 of them throw)
  give the same results. ILVerify: no finding in the changed and new methods; whole assembly unchanged (0 findings).
  **Timings** (best of 3, this 4-core machine; Android DLLs / Steam DLLs): `FromObject` of the save shape shipped 241 / 244 ms,
  patched 21 / 17 ms (12-15×); `Copy` of the unlock-all profile 180 / 158 ms → 18 / 17 ms; `DefaultProfile.MergeWith(profile)`
  with the read of the default 331 / 301 ms → 24 / 23 ms; `ToString("j")` 10 ms, unchanged (linear). On the phone the save's
  `FromObject` was 2.3-3 s in the build-31 log; how much of it is left is for the next device log (the `templates:
  TObject.FromObject(...)` and new `templates: TObject.ToString("j") wrote N chars in X ms` lines).
- **Diagnostics:** `[game] templates: DefaultProfile.tx read in X ms (JSON A ms, nodes B ms); N objects of 8+ names indexed,
  the largest M names (patch 'templates')` for a read of 100 ms or more or with an object of 1,000 names or more, and
  `templates: TObject.FromObject(GameObject) took X ms` for a FromObject of 100 ms or more (the save's writer), at most 60
  lines per start; a template read inside another on the same thread (a base template not cached yet) has its own line and
  is left out of the outer read's time and of the status totals (`not counting X ms in N templates read inside it`); the `[status]` line's data hooks end with `templates: N read (total, longest; slow or large ones), N objects
  indexed (largest M names); FromObject N (of 100 ms or more, total, longest)`. Watchdog: the first 3 hitches after arming
  (at least 5 s apart) also take Mono's managed thread dump, off the game thread (every thread in
  `logs/threaddump-hitch-*.txt`; in the log only the threads native code entered, the game thread among them; the STALL dump of
  the build-31 log finished within about 55 ms: its "after 4 ms" was taken before the last 50 ms poll, which build 32 fixes); each of the first 20 hitches before arming gets one `[watchdog] hitch before the probe was armed:
  the frame clock stood about N ms` line. Both under the existing `diagnostics.watchdog` / `diagnostics.threadDump` switches;
  no default changed.
- PC: `Gameloft.Templates` is also in the host's boot checks: the `install:` file check compares `Gameloft.Templates.dll`
  with install.json (a Steam update of that file alone says `stale`), and the watcher writes its `[boot] assemblies:` line and
  reports NOT ACTIVE when it loads from the game folder. The kit's `verify` message names the number of codeBases it expects (6).
- **Third part, the profile lock left by an earlier start** (server only; no game code changed; `StaleProfileOwner`,
  docs/protocol/storage.md, Decisions). The build-31 log, both starts of session `20261111-182001`, in `server.log`: the
  boot's `GET _mcvs.gameProfile`, the TS's `POST messages/secured … type=multipleConnectionDetected roomId=LocalAnubis-Room-…`,
  the reloads 1 s apart (3.7 s each on the phone), then `TakeProfileLock`'s save (first start: #30, #43, #44, save #47 8.7 s
  after the notice; second start: #31, #43, #44 and #47, save #50 13.8 s after the notice). The dump the earlier start left is exactly 51 characters longer than a released one
  (`"LocalAnubis-Room-<GUID>"` instead of `null`): the earlier start ended without `SaveAndReleaseProfile`. The Play sequence
  in the same log is the in-process order the change must keep: the TS's release save (611,299 chars, the lock `null`), the
  GS's `LoadPlayerProfile` reads it, the GS's results save, the TS's reload in the menu (`ResumeServer`), the TS's lock save
  (+51 chars). The lock is a TS-only thing (`TakeProfileLock` and `ResumeServer` return early on the GS); room ids are
  `LocalAnubis-Room-` + a new GUID made in the game's process (`LocalAnubis.Lobby.GenerateRoomId`); the game writes the
  dump only through our storage endpoints. So the embedded host now tells the server it starts with the game that the
  game client of its process is the only one using it (`ClientCapabilities.InProcessClient`; not a server that took the
  port over from another copy of the game mid-session, and not while LAN mode is or has been on in the process: guests'
  rooms are made in their own processes), and the storage module remembers per account the lock the stored dump held before
  the game's first request of this start (its first read of `_mcvs.gameProfile`, or before its first write to the account,
  whichever comes first). While the stored lock is still exactly that id, a `GET _mcvs.gameProfile` is answered with it
  replaced by `null` (the same text with the lock written as null, as the writer writes a released lock), the file is not changed, and the server log
  says once `profile: cleared a room owner left by an earlier start: LocalAnubis-Room-… (<account>; ProfileOwnerRoomId
  answered as null, the stored profile is unchanged)`. The TS's `MakeSureProfileIsUnlocked` then finds no owner: no notice,
  no kick, no reloads, and `TakeProfileLock` saves its own room as before. A lock the game wrote in this start (every
  `TakeProfileLock`/`ResumeServer` of this process), an absent one, a dump of another shape (a key twice, a look-alike
  key, an owner that is not a string, a `/Profile` of another `@type`), a selector deeper than `_mcvs.gameProfile`, the
  whole document, a LAN-forwarded account, LAN mode, a server that took the port over and the standalone host are
  answered as stored, i.e. the game's own behaviour. Once nothing can be cleared for an account (no lock inherited, the
  setting off, or a dump with no backslash that does not contain the inherited id), a read answers the dump without
  scanning it (the ~611 KB dump was scanned about three times per read before).
  `storage.clearStaleProfileOwner: false` turns it off (the lock is still remembered, so turning it on later in the same
  start never takes this start's room for an old one).
- **Tests of the third part:** `StaleProfileOwnerTests` (37: the game's shape found and released to the exact released
  text, pretty-printed/escaped/BOM text, 22 shapes that are not a lock, the first read or the first write captures, the
  setting off, accounts apart; over the storage endpoints with a restart between starts: start 1 locks and is killed, start
  2 reads it released, then locks, releases (Play), the GS's save, locks again, all answered as stored, start 3 reads start
  2's lock released; a write to another section or the game server's `currentMatch` write before the first read; the
  standalone server and the setting off serve the lock as stored; the read without the scan answers exactly as the
  always-scanning read for 400 random orders of reads over 11 dumps, both settings and an id written with escapes; LAN mode
  on, or turned on and off in the same start, serves the lock as stored); `RealProfileOwnerTests` on the real Gameloft.Templates.dll
  of both builds, shipped and with the 'templates' patch, on the unlock-all-shaped profile: the answered text reads to the
  stale tree with exactly one difference (the lock's `TValue` is `Null`), the game's writer writes the stale tree with that
  value set to null as `"ProfileOwnerRoomId":null` and reads back to the same tree, and `DefaultConverter.ConvertFromTemplate`
  gives a null string for it; `EmbeddedHostTests.TheNextStartAnswersALockLeftByTheEarlierStartAsReleased`: two real embedded
  host starts over HTTP, the second answers the first one's lock released and logs the line;
  `WhenTheOtherCopysServerStopsThisGamesOwnServerTakesThePortOver`: the takeover server does not follow locks.
- **Review of the second and third parts** (no change in what the game gets on the paths already tested): the takeover
  server and LAN mode no longer follow locks (above); a read with nothing to clear no longer scans the dump (about 1.3 ms
  per read for a 455 KB dump on the build machine before, nothing now; more on a phone); the 'templates' patch resolves
  its HashSet/Dictionary/GetTypeFromHandle references in its checks, before the reader change is applied (the patched IL
  is unchanged); the writer tests' tree comparison also prints each name's kind, each value's `ValueType`, `DeclaredBase`
  and the annotations; a caller chain holds 8 game methods (was 6).
- **The results screen's two saves, from the code** (behaviour unchanged): the build-31 results screen has one
  `gameProfile` POST (18:25:12.5) and two sections merges (`DoSaveProfile:807` at 15.887 and 15.914), so a second
  `DoSaveProfile` ran while the first one's request was in flight (`ProfileSection.Save` goes through a
  `NonConcurrentTask`). In a GS match `OfflineBotsGameplayComponent`'s `forceSaveIfPaused` save does not run (it is the TS's
  save for a bot match the client runs itself, reported by `OfflineMatchAgainstBotsOver`); the GS's own candidates are
  `GameplayComponent.OnMatchOverAsync`'s per-player save (then `DisableSave`) and `SaveAndReleaseProfile` from the
  client's `CloseConnection`, which can start before that `DisableSave`. Not provably redundant: a later save carries what
  changed after the first one's `FromObject`. So only diagnostics: every profile save now gets a `[game] profile: save in
  the TS|GS|client World, for GameProfileSection.FromGameObject <- PlayerProfileComponent.DoSaveProfile <-
  ProfileComponent.SaveProfile <- <caller>; FromObject X ms; N ms after the previous one (<its World>: <its callers>)` line
  (from `TObject.FromObject` of a GameObject, which runs before `DoSaveProfile`'s first await, so the stack still holds the
  callers; at most 40 per start; no IL change, host code only), and the `templates: DefaultProfile.tx read in …` line of a
  profile-text read ends with `; for <the game methods that read it>` (a World's first load, a bot's template, a reload).
  `ReloadProfileAsync` has only two callers, both on the TS (`ResumeServer`, `MakeSureProfileIsUnlocked`); after an await
  the stack no longer shows which, so its read line names `ReloadProfileAsync` and the server log's order tells the rest.
  Tested on a fixture assembly named `Game` with the game's type names and async shapes (`ProfileSaveLineTests`).
- **The match start's 1.06 s** (hitch 4 of the build-31 start, 1.5 s after the frozen agent select): no line, no dump
  (only the first 3 hitches after arming take one, 5 s apart). Diagnostics only: if a save or a profile read is in it, the
  new lines say so; with the agent-select freeze shorter it may be one of the first three dumped hitches now.
- `McvsVersion.Build` 32.

**Not changed (open):**

- The saves (3-7 s each in the build-31 log): the writer's scan is gone (second part, not yet confirmed on a device); the
  rest of `FromObject` (reflection over the components), `ToString("j")`, the normalize (0.3-0.6 s) and the request build
  (~0.4 s) are unchanged; the two overlapping saves on the results screen stay two (their callers are logged now).
- The profile's game-object creation at a World's first load (the rest of the 7-8 s); the per-bot apply of the
  template (`AddGameObject`, about 0.25 s per bot in the log); the 7 bots are still spawned in one frame (spreading them would
  change the order against `BalanceTeams`, `RoomClosed` and the saves).
- The boot's ownership loop (7.4 s in the build-31 log) is expected to be skipped after a start that ended without a
  release (third part); to be confirmed on a device. It stays for a lock the server cannot tell is old (another shape of
  dump, the setting off, LAN mode, a server that took the port over, the standalone host).
- Which two callers make the results screen's overlapping saves, what the match start's 1.06 s is, the 3 early boot
  hitches: not determined (the new `profile:` lines and the hitch dumps should tell).

**Checklist (phone), third part:** close the game from the recent-apps list (or restart it from the settings page)
in the menu, start it again: `server.log` has `profile: cleared a room owner left by an earlier start: LocalAnubis-Room-…`
right after the boot's `GET …/_mcvs.gameProfile`, no `type=multipleConnectionDetected` POST, no second `_mcvs.gameProfile`
GET before the lock save, and the boot's hitch lines are shorter than build 31's (two reloads of 3.7 s each before); the
inbox has no new message; play a match and go back to the menu (no `cleared` line then); the results screen's two
`profile: save in the … World, for …` lines with their callers, and the lines at the match start. Send the log.

**Checklist (phone):** agent select with an unlock-all profile: how long the lobby freezes (the `hitch over` line), and
`templates: DefaultProfile.tx read in ...` lines, one per bot plus the profile loads, with their times; the boot and the
menu return (their hitch lines and the reload's `templates:` line); the `threaddump-hitch-*.txt` files and the
`hitch before the probe was armed` lines; the `[status]` line's `templates:` part (`FromObject` and `ToString(j)` counts and
longest); a save (Play, the results screen, back in the menu): its hitch line next to `templates: TObject.FromObject(GameObject)
took X ms` (a line only from 100 ms) and the save's `json normalize` line; the boot's reload hitches; send the log. PC: the install writes five
DLLs into `McvsOffline\bin` and the game starts; `bootstrap.log` has `[boot] assemblies: Gameloft.Templates …\McvsOffline\bin\Gameloft.Templates.dll
(McvsOffline\bin)` and `install: current`.

## Build 31 (1.1.1, November 2026): no more `MCVS_Meta.xlsx` parses per bot at agent selection, and a visible watchdog switch

On `wip/b31` (`McvsVersion.Build` is `31`). Tests: 1618, Embed 1391, PcKit 63, PcSpike 62, all passed. The APK (same key, zipalign and apksigner OK) and the PC kit are built; the PC end to end on the Steam files passed (install, verify, a second install with the same bytes, an uninstall that restores every file, the same ILVerify findings before and after). Not yet tested on a phone or on Steam.

**The owner's build-30 log** (Galaxy S25 Ultra class, unlock-all profile; `20261111-142707-*`):

- The build-30 `crmtables` patch works in the menu: every refresh with the same cells logs `kept, no reload from disk`.
- During agent selection (14:28:43 to 14:29:22, no HTTP request at all) `Design/MCVS_Meta.xlsx` was reloaded in pairs
  about every 5.2 s: `got other CRM cells (tables 26 -> 25)`, then 250 to 280 ms later `(tables 25 -> 26)`, 8 pairs (7
  in the lobby, one at the match load). The time between the two lines of a pair is the first reload itself, on the game
  thread; the build-29 logcat shows matching bursts with two bridged GCs about 1.2 s apart each. That is the stutter
  players reported.
- The cause (read in the decompiled Gameloft.Engine and Game, identical on Android 1.17.32 and Steam 1.17.30): the GS lobby
  adds one bot about every 5.2 s (`GameMatchmakingComponent.OnConstantUpdate` → `FillWithBots` → `SpawnBot` →
  `CreateBotWithProfile`). Each bot gets new per-user databases (`PerUserDatabase.GetDatabase`: a new `Database`, its
  file parsed, a first parse that logs nothing). `DatabaseLoaded` is a static event, so in our single process the handlers
  of all three Worlds run on the bot's new database one after the other: the TS's GameplayCRM (the 26-table GS set, in
  place), the TS's `CRMComponent` with the human's per-player document (25 tables, a full reload, line 1 of a pair), the
  GS's GameplayCRM (26 tables, a full reload, line 2). Gameloft's GS ran in its own process, where a bot's database got
  only the GS handler: one parse, on a server. The 25-cell state between the two reloads is never read; the bot database
  ends on the GS set, as on Gameloft's servers.
- The two cell sets really differ (the GS set has the 75 `KillsignatureAvatars` `ID@Unlockable` "false" cells and the
  static `Crate_Event_Special` weights; the unlock-all client has its own weights), so build 30's "same cells" check could
  not help.
- No `[watchdog]` line in the build-29 and build-30 logs (build 24 still logged `game thread is tid`): the code path is
  unchanged, so the switch `diagnostics.watchdog` was most likely off on the phone, which also turns off build 30's hitch
  probe (no `HITCH:` lines). Nothing in the log said so.

**The changes:**

- Patch `crmtables` (`Gameloft.Engine.dll`, Android and Steam, one fingerprint) now also changes the private
  `Database.Load(path)`: the second time a new database parses a file, its freshly parsed rows (before any CRM cell) are
  copied and kept in memory; every later load of that file, by any database (a new bot database, a reload after other
  cells, the human's database at the match start and on the return to the menu), gets new copies of those arrays (the same
  interned strings and values a parse gives) instead of reading and parsing the file, then the game's own `OnTableLoaded`
  applies the cells and raises `TablesLoaded` as before. The game's behaviour is unchanged: a test on the real assemblies
  runs the agent-selection sequence (new bot databases, the three handlers' cell sets, someone writing into a database's
  rows, a reload to no cells, a changed data file) on the shipped and on the patched engine and compares every table, cell
  type and value and every `TablesLoaded` after every step; the patched one reads the file 5 times instead of 14. A second
  test gives a new database its cells before its first parse (the `File` setter's reload of a database with cells): the
  kept copy has none of them. On the
  real `MCVS_Meta.xlsx` (541 tables, 18,497 rows) a restore takes 2 to 4 ms on the test machine where a parse takes 55 to 60 ms;
  with the cells applied, a reload of the owner's shape went from about 60 ms to about 3 to 11 ms there. Files with a cell
  that is not a plain value (a JSON object or array) are never kept; a file loaded only once is never copied;
  `Database.Game_DataChanged` (development builds) forgets everything kept; a missing server DLL makes the method the game's.
- Log lines (bootstrap.log, `[game]`, at most 80 per start): `crm tables: <file> read from disk and parsed in X ms (a new
  database|a reload)`, once `...; its rows are kept in memory for the next loads (N tables, R rows, C cells)`, then
  `crm tables: <file> restored from memory (N tables, R rows) in X ms, no read from disk`. The status line adds
  `database files N parsed (X ms), M restored from memory (Y ms), K files kept`. At agent selection each pair is now
  `got other CRM cells ...: the game reloads it` followed by `restored from memory`.
- Watchdog: when `diagnostics.watchdog` is false, one INFO line at the start, `[watchdog] off: settings
  diagnostics.watchdog is false (...)`, says that there is no game-thread tid, no stall report, no thread dump and no hitch
  probe; the `[status]` line now always has a `watchdog:` part (`off: settings diagnostics.watchdog is false ...` when
  off), and so does the page's Status (host › watchdog). The default stays on.
- `McvsVersion.Build` 31.

**Not changed (open):** the per-bot work that is not a database load is still on the game thread at every bot: the
human's 612 KB unlock-all profile template parsed again for each bot (`GetProfileTemplate`), the three `DatabaseLoaded`
handlers' cell applies and the `TablesLoaded` listeners; each restore of `MCVS_Meta.xlsx` still allocates its ~18,500 row
arrays (about 1.7 MB), so garbage collections at agent selection get rarer but do not stop. Whether a smaller hitch is
left every 5 s needs the device log. The cross-World handler order itself is unchanged (a bot-only
guard in `CRMComponent`, identical cells in both documents and per-World statics were considered and not done: each
changes what runs, this change does not). The log's lobbies lasted 41 to 45 s although the bootstrap log says "instant
bots on" (MinPlayers 1, MaxOpenTimeInSeconds 0 should close the room at once): not investigated in this build.

**Checklist:** agent selection without a stutter every 5 s; in bootstrap.log `its rows are kept in memory` once per file
and `restored from memory` lines at agent selection (send that log); a `watchdog:` part in every `[status]` line (and
`[watchdog] off: ...` if the switch is off; turn it on for the next match log so `HITCH:` lines show what is left).

## Build 30 (1.1.0, November 2026): fewer hitches at match start and on the results screen, in-match bot names off

`9787ec8` on `wip/b30` (`McvsVersion.Build` is `30`). APK `mcvs-offline-9787ec8.apk` (SHA-256 `aad9af5d5bb56fe243405bd2ee3e32724433d8284abd957e46b61677b4138c6f`). PC kit SHA-256
`865b48e49164fdb6b361768ff204b5d3a6070d86c09f01949c3fed7b6d306af1` (build 29's kept as `McvsOffline.PcKit-e66ca2e.exe`); PC end to end as before (install, verify, a second install with the same bytes, uninstall restores every file; ILVerify findings unchanged). Tests: 1618, Embed 1384, PcKit 63, PcSpike 62, all passed.

**The owner's report:** players saw small hitches when a match ends (the results screen) and when it starts (agent
selection), and the owner sent the logs of one full match. The Cosmetic crate works (the last open check of build 29).

**What the logs showed:**

- Each save of the unlock-all game profile (about 611 KB) blocks the game thread for 3 to 5 s: the game's own
  `DoSaveProfile` normalizes the whole JSON four times per save and URL-encodes it three times. A session saves about four
  times (the first menu, Play, the match end, the return to the menu).
- Our CRM cells made the game re-read and re-parse `MCVS_Meta.xlsx` (1.6 MB) at every match start and on the return to
  the menu: every CRM refresh hands `Database.Changer` a new object, so the game's "same changer" check never matched.
- A 0.9 s block at the match start and a 3 s block on the results screen right after the save is sent log nothing; they
  are the game's own work, not yet attributed.
- The unobserved task exceptions at a menu change are the game's chat and alert listeners aborted by `StopListening`
  (harmless).

**The changes:**

- New patch `crmtables` (`Gameloft.Engine.dll`, Android and Steam): a database that gets exactly the same CRM cells
  again keeps its tables and raises `TablesLoaded` without reading its file. Any other change, or a missing server DLL,
  runs the game's own setter. Log line: `crm tables: <file> got the same CRM cells again ... kept, no reload from disk`.
- New patch `jsonnorm` (`Gameloft.Util.dll`): `Json.NormalizeJsonString` keeps its results for its 4 most recent large
  inputs (16K+ characters, matched exactly), so a profile save normalizes once instead of four times. Log line:
  `json normalize: N chars in X ms`.
- `crm.botNames` is off by default: the in-match bots use the game's own names; the leaderboard rivals keep their names
  and emblems. A `true` stored by builds 28 and 29 is turned off once (marker `crm.botNamesVersion`); a player who turns
  it on again in build 30 keeps it.
- Diagnostics: the watchdog has a hitch probe on the frame clock (a hitch is 700 ms without a frame), armed at the first
  match so boot does not count; each hitch logs one `HITCH:` line with a native thread view (no file, nothing suspended),
  then `hitch over ... after N ms`. The next match log should name the 0.9 s and 3 s blocks. The listener aborts log one
  INFO line instead of an exception report. The step-gate status shows how many waits passed 4 and 16 ms. The log copy to
  Downloads streams through one 64 KB buffer.
- Tests: the timing-dependent port, watchdog and save-wait tests that failed on slow CI runners have wider time limits
  with the same checks.

**Not changed:** the game still serializes and URL-encodes the 611 KB profile on every save (the encodes are in
`Gameloft.OnlinePlatform.dll`, which is not patched), and `--game-log all` still copies each save's text into the game's
log (about 1 MB per save).

**Checklist:** match start and the results screen feel smoother; `crm tables:` and `json normalize:` lines in the log;
`HITCH:` lines at the match start and on the results screen (send that log); in-match bots have the game's own names,
leaderboard rivals keep theirs; turning Generated bot names on still works.

## Build 29 (1.0.0, November 2026): hand-written names for rivals and bots

`e66ca2e` on `wip/pc-port` (`McvsVersion.Build` is `29`; the merge of `wip/b29-names`). APK `mcvs-offline-e66ca2e.apk`
(SHA-256 `8111a70f68077d1bd479cc8bd2f3d5a6473da4984bfc20356e416145d132f3a2`): against build 28 only the server DLL, the MVID
spans and the signatures differ. PC kit SHA-256 `348a88a4963a09b8a089c2fc49a0ccdf71c05741c2b329b93ac106e6a760c076`
(build 28's kept as `McvsOffline.PcKit-cce0971.exe`); PC end to end as before. Tests: 1615 (one timing-dependent exit
sequence test failed once under load and passed three times alone), Embed 1365, PcKit 63, PcSpike 62.

**The owner's verdict on build 28:** too many names were generic, like auto-picked account names; they wanted creative,
rare names, and allowed brands, other games' characters and streamers.

**The change:** six themed writers (puns, memes and pop culture, other games and streamers, absurd and wholesome,
clan-style and short handles, a dozen languages) wrote about 2,500 names using online lists only as inspiration, editors
cut the generic and offensive ones, and a reviewer read the whole list (it removed, among others, a Thai obscenity, profanity
puns, political names and handles tied to real misconduct cases). About 2,000 remain in
`tools/content-gen/names_curated.txt` (the inspiration URLs are in its header). Rivals and bots use this list first
(deterministic per rival id and per 10-minute bot window, no duplicates or read-alikes); the build-28 generator, without
its most generic templates, only fills a board once the list is used up. Names may now hold spaces, some signs and
Latin-1 letters, which the game's font and parsers accept (checked in the client code). The blocklist now allows brands,
streamers and other games' characters, and still blocks slurs, sexual words, hate, politics, religion, drugs and real
tragedies. Everyone gets a new name once with this build.

**Checklist:** rival boards and bot matches show the new names; names with spaces, brackets or accents render normally
in the leaderboard rows, the kill feed and the scoreboard.

## Build 28 (0.24.0, November 2026): gamer-tag names and emblems for the rivals, more names for the bots

`cce0971` on `wip/pc-port` (`McvsVersion.Build` is `28`; the code is the merge of `wip/b28-names`: `a6494dd` and the
review fixes `b6f832d`). APK `mcvs-offline-cce0971.apk` (SHA-256
`181200a5be7f051910adef0b89b65ed41536465a68ea0aff3feefdbc65bc223c`, with `--art-extra art/local`): against build 27 only
the server DLL, the MVID spans and the signature files differ (server-only change, no new IL on either platform). PC kit
SHA-256 `7fe66eeb79a5885be8f5989d5cf031185f94cf419f3a21df5a041545debe32f5` (two publishes, same bytes; build 27's kept as
`McvsOffline.PcKit-251f8c9.exe`); PC end to end as before. Tests: 1607/1607, Embed 1365/1365, PcKit 63/63, PcSpike 62/62,
content-gen 36/36.

**The owner's confirmation (build 27, Steam):** the bot fix works.

**The owner's request:** leaderboard rivals with names that feel like real players, random emblems, and more names for
the bots in a match.

* **Gamer tags** (`server/Content/names.json` from `tools/content-gen`, our own word lists; `GamerTags`): word combos,
  leetspeak, clan-style and country tags, numbers and separators, a few non-English words and some default
  `agent-<9 digits>` names; 2-16 characters of `[A-Za-z0-9_.-]` (the game's name limits; no `<`, `>`, `&`, which its
  text formatter treats as markup). A blocklist (with leet, case and separator forms) refuses offensive words, brands,
  other games' characters and streamer handles; no word twice in one name; no rough noun next to a country tag.
  `content_gen.py --name-pairs FILE` writes every two-word name for a person to read (about 101,800; not yet read by a
  person).
* **Leaderboard rivals** (division season rivals and the other boards): the name and emblem now come from the rival's id
  alone, so a rival keeps them for good, on both platforms (a byte-based hash, no runtime-dependent hashing). No two
  rivals on a board read as the same player, and none reads like a real player's name on it. Each row now carries
  `_killSignatureEmblem` and `_killSignatureBg` (230 unlockable profile emblems and the 35 backgrounds the client can
  show; no season-placement, collab or agent emblems), so rivals no longer show the player's own emblem. Existing rivals
  get the new names from this build on (scores and season progress unchanged).
* **In-match bots:** the game reads its bot names from the data pack's `MCVS_AI.BotNames` table (291 names). The server
  now sends rename cells for it in the CRM answer each match server fetches before its level loads: every 10 minutes a
  new window renames about three quarters of the stock names, so a day of play meets the stock names and thousands of
  ours, never a name twice in one window. Setting `crm.botNames` ("Generated bot names", Gameplay, default on).

**Checklist:** a division leaderboard shows varied names and emblems (not your own emblem on every row), the same after a
restart; a few bot matches: new names each time, some stock ones too; settings `crm.botNames` off: only the stock names.

## Build 27 (0.23.0, November 2026): the Steam bots, and the Steam frame rate

`251f8c9` on `wip/pc-port` (`McvsVersion.Build` is `27`; the code is the merge of `wip/b27-bots`: `0fd3f4f`, `69be58a`
and the review fix `74f0e31`). APK `mcvs-offline-251f8c9.apk` (SHA-256
`73dcf29caad757e7e18a8f1b01cbcce42077e3fe0eb151c813663a62ba92f99d`, with `--art-extra art/local`; same key, apksigner and
zipalign OK): against build 26's `mcvs-offline-3bc93a6.apk` only the server DLL, the four MVID spans and the signature
files differ (`botmove` is optional on Android, so the default APK's game code is unchanged). PC kit SHA-256
`b9f51d113d7c835614ee09a9ee15c0991614da11367c360f9f52100de62a2e9e` (two publishes, same bytes; embeds the PC server DLL;
build 26's kept as `McvsOffline.PcKit-3bc93a6.exe`); PC end to end as before, the install now lists `botmove` and
`fpslimit`. Not run: the upgrade over a build-26 install. Tests: 1588/1588, Embed 1365/1365 (one earlier full run had two
timing-dependent port-fallback tests fail under load; they pass alone, three times, and in the next full run), PcKit
63/63, PcSpike 62/62.

**The owner's report:** on Steam the bots idled at spawn until the player reached the middle, and sometimes stopped
moving for good while still aiming and shooting; doubling the AI rate helped only a little. The diagnosis
(five investigations, three skeptics; [design/pc-port.md](design/pc-port.md) §8.10, research 07 §15) found it in the game's
own bot code, the same on both platforms: a bot at rest starts with a step of 3 x the frame time, and a step of 0.05 or
less stops it again, so it can only start on frames of at least 1/60 s. Steam's frame limiter ends each frame about
0.1 ms early, so at FPS 60 every frame is about 16.57 ms and a resting bot never starts on its long paths (it moves only
on the short combat paths it takes once it sees someone); the phone's limiter never ends a frame early. **The owner
confirmed it: at FPS 30 the bots behave.**

**The fixes:**
* `botmove` (Game.dll, `BT_Action_MoveTo.adaptSpeed`, one fingerprint for both builds): a blocked first step is raised to
  0.051, so a resting bot always starts; on frames of 1/60 s or longer the result is bit for bit the game's. Default on
  Steam; optional on Android (`--patch ...,botmove`), since the phone's bots are fine. Setting
  `embedded.bots.moveFromRest` (Gameplay, "Bots start moving at any frame rate", default on). The PC-only reset of every
  character's movement input when an input device disconnects (`CharacterComponent.ResetInputsWin`, server bots included)
  is now logged. `bots:` lines per match: blocked starts, the frame period, input resets, headless-World exceptions.
* `fpslimit` (Game.dll, PC only) and the setting `graphics.pcFpsLimit` ("Frame rate limit", Graphics, applied at once):
  `game` (default: the in-game FPS LIMIT row, which already offers 30, 60, 90 and 120), 30, 60, 90, 120, 144, 165, 240
  or `unlimited` (a cap of 1000 FPS: Android's -1 cannot be passed on Steam, the limiter would run at 1 FPS). Every value
  is sanitised before it reaches the limiter. One `graphics: frame rate limit ...` line names the effective limit and
  VSYNC. Seeing 60 at most with the in-game 90 or 120 is most likely VSYNC ON on a 60 Hz screen (not traced natively).

**Checklist (Steam):** at FPS 60, then 120 or unlimited (VSYNC off), a bot match: bots leave spawn at once and do not
stay stuck; `server.log` has the `bots:` lines (blocked starts counted) and the frame rate line. Optional: set
`embedded.bots.moveFromRest` off to see the old behaviour at 60. Note the FPS actually shown at 144/unlimited with VSYNC
on and off.

## Build 26 (0.22.0, November 2026): the port fallback

`3bc93a6` on `wip/pc-port` (`McvsVersion.Build` is `26`; the code is the merge of `wip/b26-port`: `a222818` and the
review fixes `fc52863`). APK `mcvs-offline-3bc93a6.apk` (SHA-256
`367fcfe690f9e6f65717b17a97cad132e37baf6ea87c5850b735e7d5a2ee9442`, with `--art-extra art/local`; same key, apksigner
and zipalign OK). Against build 25's `mcvs-offline-f868b10.apk`: the same 952 entries; changed the server DLL,
`Gameloft.Engine.dll` and `Gameloft.Util.dll` (the `geo` hook and the new mandatory `finderport` patch), the MVIDs of
`Game.dll` and `NicePlaySDK.dll`, and the signature files. PC kit SHA-256
`c1d293833767b316cfbbac074eadc1427fd53681e36c14a18338315917efb380` (two publishes, same bytes; embeds the PC server DLL;
build 25's kept as `McvsOffline.PcKit-f868b10.exe`); PC end to end as before. Not run: the upgrade over a build-25
install. Tests: 1584/1584, Embed 1336/1336, PcKit 63/63, PcSpike 62/62; 0 skipped (three earlier full Embed runs each had
one or two timing-dependent tests fail under load: they pass alone and in the final full run).

**The owner's report (build 24):** a long boot and a loading screen that never ended. The log: `port 51780 is busy`
15 times, then `cannot listen on port 51780`; the game's first Federation request went to whatever held the port. A phone
restart fixed it (most likely a frozen earlier copy of the game).

**The fix** ([design/port-fallback.md](design/port-fallback.md)): the host binds the port before the game starts reading
its arguments. If the port is busy it asks the holder: a working MCVS Offline server is used as it is (the adb-reverse dev
loop; a second copy of the game, watched and taken over once it lets the port go); anything else (silent, closed,
refused, foreign) gets two quick retries, then the next free port of 51781-51789 (else any free one). One WARN line names
the busy port, what the probe saw and the port used. args.txt, the eve URLs, the settings page, the inbox marker, the geo
lookup (an IL hook) and the game's LocalAnubis Finder (its fixed port 51750 moves the same way, with the client side
following through the `finderport` hook) all follow. The worst case costs about 1 s instead of 30 s and a dead game.
`settings.json` keeps 51780 (the next start tries it first); `embedded.portFallback` (file-only, default on) set to
false gives build 25's behaviour. Known limits: no data-folder lock yet (a frozen copy that thaws could still save through
its own server), Windows' `ExclusiveAddressUse` unchecked on a real PC, the PC kit's probe still checks 51780 only.

**Checklist:** normal starts look as before (no new WARN lines). To see the fallback without waiting for a frozen copy:
any app that listens on 127.0.0.1:51780 (or a second phone with `adb reverse` and nothing behind it) and start the game:
it reaches the menu, and `server.log` has one `port 51780 is held by ...; this start uses port 51781` line; the settings
page opens and shows the note; a bot match works (the Finder line if 51750 was busy too).

## Build 25 (0.21.0, November 2026): the launcher icon, the launch screen colour, the data installer's background

`f868b10` on `wip/pc-port` (`McvsVersion.Build` is `25`). APK `mcvs-offline-f868b10.apk` (SHA-256
`ea226b71c5563a9bca0560b856e8ee9640a896b1a10d642bc8b8d595ec315f74`, built with `--art-extra art/local`; a second build
gave the same bytes; same key, apksigner and zipalign OK). Against build 24's `mcvs-offline-2259991.apk`: the same 952
entries in the same order; changed the 20 launcher icon PNGs, `resources.arsc` (the v31 launch screen style), the three
`res/drawable/installing_splash_bg*.png`, the server DLL (the build number), the signature files and the MVID spans. PC kit
SHA-256 `ea5fac33191f17d54ecaf7a0952f9429b8d152b2d319dc09e37a6e90da72ed70` (two publishes, same bytes; build 24's kept as
`McvsOffline.PcKit-2259991.exe`); PC end to end as before. Tests: 1578/1578, Embed 1299/1299, PcKit 63/63, PcSpike
62/62; 0 skipped.

* **Launcher icon** (`art/android/icon/`, the owner's own art, committed): the pink cat-helmet picture as the adaptive
  icon's background layer (1728 px master; the picture fills the 74 dp centre and its blurred edges the bleed; a light
  blur before the patcher's resampling, so the launcher's own minification does not shimmer), a transparent foreground,
  and the rounded-square legacy icon for Android 5-7. In a circle mask the "encore" sticker's right end is cut; One UI's
  squircle shows all of it. A launcher may keep the old icon until its cache refreshes (reboot).
* **Launch screen** (`art/android/art.json`): `#3B1210`, the deep red of Marketing Detail B's band, day and night, with
  the icon. Android 12+ draws only a colour and the icon there; a full picture is not possible on that screen.
* **The game's data installer** (Gameloft's download and data-check screens): Marketing Detail B, with the VERSUS logo
  moved up onto the black band (a wide phone shows only the middle 61 % of the picture's height) and the owner's "encore"
  logo under VERSUS. The picture is Gameloft's promotional art, so it is **not in the repository**: the files live in
  `art/local/installer/` (git-ignored), made by `tools/art/installer-background.py`, and the patcher takes them with the
  new `--art-extra <folder>`, which lays a folder over the built-in art. The patcher checks them against the shipped
  files' fingerprints and sizes (800x600, two 512x768 halves that come together). art/android/README.md §5.

**Owner's check (S22, November 2026): everything works as intended** (icon, launch screen, installer background; build 24's centred ABOUT too).

**Checklist:** the launcher shows the pink icon (after a reboot if the old one stays); a cold start shows the dark red
screen with the icon, then the black installer with its spinner, then the new background with VERSUS and encore at the
bottom right, nothing cut; the settings page and the game look as before.

## Build 24 (0.20.1, November 2026): ABOUT stays centred on the return from a tab

`2259991` on `wip/pc-port` (`McvsVersion.Build` is `24`). APK `mcvs-offline-2259991.apk` (SHA-256
`2ffa1cb939c576052e4a08e033ee17c30f3ce992d6705d5afac47df2be6952cf`; same key, apksigner and zipalign OK); against build
23's `mcvs-offline-3c2115f.apk` the same 952 entries, changed only the server DLL, the signature files and the 16-byte MVID
span of the four patched game DLLs. PC kit SHA-256 `e5f1ce8c6c9dc6410f59f3c8e41afd4f6afa1297d31f09f30104b001d43617f7`
(two publishes, same bytes; embeds the PC server DLL; build 23's kept as `McvsOffline.PcKit-3c2115f.exe`); PC end to end
on a temp copy as in build 23 (install, verify, second install same bytes, uninstall exact, ILVerify unchanged). Tests:
1578/1578, Embed 1296/1296, PcKit 63/63, PcSpike 62/62; 0 skipped.

**The owner's report and log (build 23, S22):** the stutter is gone and the grid is right, but ABOUT shifts to the right.
The log's returns say `before setup: not dressed (btn_general is 454 wide)` (and `btn_language is 454 wide`): the tile
just tapped is still in its focus or pressed animation on the return from its tab (sprite 6716 scales to 0.97 there), and
the width check (465.35 ± 2, there to stop on a game update that changed the tiles) refused the whole panel. So nothing was
dressed before `setup()`, the MORE GAMES remap (taken out when Settings was left) was not put back, and the run laid out
build 22's row 5 frames later: ABOUT at the right. The first entry of the log was right (`ABOUT on MORE GAMES (-177)`,
`same frame: not needed`, our EnterSection 37.8 ms on the first tap of the process, 1-2 ms after).

**The fix (both platforms):** a tile reads as a tile from 0.97 of its width (less the 2 of tolerance) to its full width;
the in-match 0.8 panel and a ThinBtn still stop the layout. Tests: the return from GAMEPLAY SETTINGS and LANGUAGES with
the tapped tile 454 wide keeps one centred ABOUT in every render; width cases 454, 449.5 (accepted) and 449.2 (refused);
they fail on build 23's check.

**Checklist:** open each tab and press Back (twice each): ABOUT stays centred, no MORE GAMES; the focus-in lines say
`dressed`/`kept` with `ABOUT on MORE GAMES (-177)`, never `is 454 wide`.

## Build 23 (0.20.0, November 2026): the PERFORMANCE title, ABOUT centred, the gear-tap timings

### What build 23 contains

`3c2115f` on `wip/pc-port` (`McvsVersion.Build` is `23`; the code is the merge of `wip/b23-phone`: `abf0ad6`,
`e084f97`, its docs `4130d4e` and the review fixes `dc07845`). APK: `mcvs-offline-3c2115f.apk` (SHA-256
`84cdeb826ec4b1fef83649255ba64a089602d4ff9bd5f590befbbff7fa48df8a`; the default patch set; the same key as every build;
apksigner v1+v2+v3 and zipalign OK); it installs over build 22 as usual. Compared entry by entry with build 22's
`mcvs-offline-e1bb9b9.apk`: the same 952 entries in the same order; changed only the server DLL (2,678,272 → 2,703,872
bytes), the signature files and one 16-byte span (the MVID) in each of `Game.dll`, `Gameloft.Engine.dll`,
`Gameloft.Util.dll` and `NicePlaySDK.dll`. PC kit `McvsOffline.PcKit.exe` (SHA-256
`f5b6c4844fce013d834fa8f6f1a6b16bb39b2c58503ed43bb08281d1ece962ea`, two publishes gave the same bytes; it embeds the PC
server DLL byte for byte) replaces build 22's (kept as `McvsOffline.PcKit-e1bb9b9.exe`). PC end to end on a temp copy of
the Steam files: install, verify and status `installed, current`, a second install wrote the same bytes, uninstall
restored the exact listing and every SHA-256, ILVerify the same as build 22's. Not run this time: the upgrade over a
build-22 install (the installer did not change). Tests at `3c2115f`, every `MCVS_REQUIRE_*` = 1: McvsOffline.Tests
1578/1578, McvsOffline.Embed.Tests 1290/1290, PcKit 63/63, PcSpike 62/62; 0 skipped. The design is
[design/settings-menu.md](design/settings-menu.md) §3.2 ("Build 23"), §5 risks 11-17 and §6.

**The owner's report (build 22, S22, screenshot):** the grid no longer flashes, but the PERFORMANCE title sits in the
middle of its tile over the icon, ABOUT sits right of centre on the bottom row, and the game stutters a little on the
gear tap.

**The fixes (phone; Steam only gains log text):**

* **The PERFORMANCE title.** The tiles centre their title unless `needAlign` is off, and the game turns it off just
  before each tile's own setup. Build 22's dress before `setup()` ran on brand-new tiles first, so the title was centred
  and stayed there. Build 23 turns `needAlign` off first (and reads it back), and puts the title back at the tiles'
  height only when it is clearly centred; a refused write logs one line and leaves build 22's title.
* **ABOUT centred.** The game itself writes MORE GAMES at the row's centre (-177) on every return, so MORE GAMES now is
  the ABOUT button: a text remap (`setting.FreeGamesButton` → `setting.CreditButton`) titles it ABOUT, its tap opens
  About (the `GoToFreeGames` native is replaced like `GoToForum`, and the top bar's Gameloft button keeps its own
  behaviour), and the real ABOUT goes off the panel like the other removed tiles. The remap is taken out again when
  any step fails or Settings is left. It sits about 5 px right of builds 19-21's centre (Gameloft's own centre). Switch:
  **ABOUT centred** (`admin.settingsMenu.aboutCentre`, phone only, default on); off gives build 22's row exactly.
* **The stutter (not measured yet).** Every gear tap builds a new Settings menu. On the phone build 23 skips the
  same-frame look when the dress before `setup()` proved everything is in place (`same frame: not needed (dressed before
  setup)`), which removes most of our Flash calls in that frame. The `settings menu:` lines now carry timings (`ms`):
  our time per step, the focus-in frame's length with the frame before it as a baseline, and our time over the run.

**Bots on Steam (open).** The owner reports that on Steam bots wait at spawn until a player reaches the middle of the
map, and sometimes stop moving for good while still aiming and shooting; on the phone they are lively. An investigation
(the AI, the level layers the match servers load, timing, our PC patches, logs) was stopped before any result to save
usage. One lead to check first: on PC our MEM rule keeps the levels' Physics layer (`embedded.physics.keepPhysicsLayer`),
which the phone's Mid profile leaves out, and the match servers in the game share that setting.

### Checklist (phone, then PC)

1. Open Settings from the gear five times: the PERFORMANCE title sits under the speedometer at the same height as the
   other titles every time, and shrinks with the tile when pressed.
2. The bottom row shows one ABOUT, centred, no MORE GAMES and no second ABOUT. Tap it: About opens; Back: the same row.
3. With Settings open, the Gameloft logo in the top bar (if shown) does what it did in build 22.
4. Stutter: every gear tap or only the first after a start? Which FRAME RATE LIMIT? Send `server.log` with the
   `settings menu:` lines (with their `ms` parts).
5. Switch **ABOUT centred** off: build 22's row (ABOUT at the right); back on: step 2 again.
6. In a match: pause, Settings: the stock in-match panel as before.
7. Steam: Settings exactly as in build 22; send one return's `settings menu:` lines (now with `ms`).

## Build 22 (0.19.0, November 2026): the stock Settings writes draw nothing, and a switch with an automatic fallback

### What build 22 contains

`e1bb9b9` on `wip/pc-port` (`McvsVersion.Build` is `22`; the code is the merge of `wip/b22-switch`, `4a6d19a`:
`9617e34`, `05a2028`, its docs `47c880a` and the review fixes `dd73b81`). APK: `mcvs-offline-e1bb9b9.apk` (SHA-256
`45a67e8976d4ced03787fc69472610efbb3fab2f256eb5adc78599c9a09f66ed`; the default patch set; the same key as every build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35,
both ABIs, `isGame` and `appCategory`, zipalign OK); it installs over build 21 as usual. Compared entry by entry with
build 21's `mcvs-offline-d74a07a.apk`: the same 952 entries in the same order; changed only the server DLL (2,661,376 → 2,678,272 bytes, byte for byte the built
one), the signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`, `Gameloft.Util.dll` and
`NicePlaySDK.dll` (each difference lies inside the MVID; the patch set and the patches are build 21's). The PC kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256
`d147c06af47f1cd9f8d06109837f4234dcbf5aae3bb5e954315a6435a5662ea4`) replaces build 21's (kept as `McvsOffline.PcKit-d74a07a.exe`). The design is
[design/settings-menu.md](design/settings-menu.md) §1.2, §3.2 ("Build 22") and §5 risks 2 and 11.

**The owner's report (build 21, S22).** Back to Settings still showed MORE GAMES and the FORUM tile for a moment ("it
flashes the more games and the forum button after, the trim remains"), then the shorter grid stayed. No device log
came with it.

**What the diagnosis established** (read only, five investigations against the decompiled C# and the exported
ActionScript of both games):

* What the owner saw is exactly the state Android's `setup()` leaves before any write of ours: on a return it writes
  only the FORUM dress of `btn_forum` (title and icon), `btn_more.visible = true` and the bottom row's x (CUSTOMER CARE
  -564, MORE GAMES -177, ABOUT 208); it never shows SOCIAL MEDIA or CUSTOMER CARE again, which matches the report.
* **The render thread is ruled out.** In every render mode the menu draw waits for the update signal, which is set
  after the managers' update, and natively Flash's advance and display hold the same gameswf mutex: no render can draw
  the menu half way through `setup()`.
* **The likely cause:** on the phone build 21's same-frame step did not land, or landed too early (about 70 %, by
  elimination: the managed chain holds in the code and in the 61 tests). The candidates, in order: the look throwing
  inside the `GetPlatformId` native, the observer never being called, the gate never matching, or the gate opening
  early when ABOUT could not be read (build 21's gate then looked four times before the FORUM dress). Which one it was
  only a device log can say.
* **Why the fix does not depend on it:** build 22 no longer races `setup()`. Every visible effect of `setup()` goes
  through a property it writes, so what we need moves onto properties it never writes, and its own writes produce our
  state. However early or late a render comes, it cannot show MORE GAMES or FORUM.

**The fix (phone)**:

* **The title:** the engine's own text remap. `setting.ForumButton → setting.Performance` goes into the client
  World's localisation remap table (a copy of the table with the entry replaces it; never changed in place), while
  `admin.settingsMenu.performance` is on. `setup()`'s own FORUM dress then writes the translated PERFORMANCE, in the
  same call, on every return, and a language change re-formats it the same way. A tap on the tile opens our page from
  the first frame. One line: `settings menu: FORUM remap installed` (or `removed`, or `not installed (<why>)`; without
  it build 21's re-dress stands).
* **The icon:** once per tile it is dressed with PERFORMANCE's icon, then put out of `setup()`'s reach (the `mc_image`
  slot set to null and the container renamed), so `setup()` skips its FORUM icon write and the icon neither changes nor
  reloads. If gameswf still reaches the container, both are put back and the icon is re-dressed inside `setup()`'s own
  call, after its write, as in build 21 (`icon slot kept (<why>)`).
* **MORE GAMES, SOCIAL MEDIA, CUSTOMER CARE: off the panel** (y 4000, alpha 0, no mouse, hidden; MORE GAMES' x 0 as a
  marker). `setup()` never writes y, alpha or the mouse flags, so its `btn_more.visible = true` and x writes draw
  nothing, and the hidden MORE GAMES (above ABOUT) catches no tap.
* **ABOUT stays at 208**, where `setup()` itself puts it, so its last write draws nothing new. That is a visible change:
  **ABOUT now sits right of centre on the bottom row, its stock place**, not centred as in builds 19 to 21. Centring it
  against that write would mean moving its children, and ABOUT's own button timeline moves them on every state (focus,
  press), so the plate would snap back or freeze its press animation; that fallback (ABOUT at 208 by design) is what
  build 22 does.
* **When: before `setup()`.** All of it runs inside our `EnterSection("settings_main_screen")` delegate, which the game
  calls before `setup()` in the same call stack (`before setup:` on the focus-in line). On a return the tiles are the
  ones written before, so it only reads them back (`kept`); on the first entry the panel is still on frame 1, so it goes
  to frame 3 first and dresses the new tiles (`dressed now`). The writes persist, so later returns draw nothing stock
  whatever the timing.
* Build 21's **same-frame step** stays, with a new gate: MORE GAMES back at -177 (`setup()`'s write), false whenever
  something cannot be read. It only tidies now (MORE GAMES hidden again) or re-dresses an icon left within reach.
  Build 20's **run per focus-in** stays as read-back and safety net.
* **Steam:** unchanged (build 21's `GetLanguage` step; Steam's `setup()` writes every tile's x, so these per-tile tricks
  would not survive there), now behind the switch and the breadcrumb below.

**The switch: Lay out Settings before it is drawn** (`admin.settingsMenu.sameFrame`; the settings page, Settings ›
Gameplay, right under **Shorter Settings menu**; on by default; both platforms; applies the next time Settings opens).
It covers all our Flash work inside the game's natives: the dress before `setup()` (inside `EnterSection`) and the
same-frame step (inside `GetPlatformId` on the phone, `GetLanguage` on Steam). Both are covered because both run
ActionScript from inside a native, the one thing a device fault could come from; the text remap is plain C# and stays
on. **Off** means build 20's path: the menu is still trimmed and PERFORMANCE is still there, laid out by the run from
the next frame, so the first opening can show the stock menu for one frame; later returns still draw nothing stock,
because the run's writes persist and the remap stays.

**The breadcrumb.** Right before the first Flash work inside a native in a process, MCVS Offline writes
`settings-menu-same-frame.txt` into its log folder (phone: `McvsOffline/logs/`, else the internal log folder the logs move
to when that one cannot be written; PC: `McvsOffline\logs\`, else `%TEMP%\McvsOffline\logs\`, never a Steam folder that
cannot be written), and deletes it one frame after the run's first frame (about two frames later, the return's render
included). A normal exit, the watchdog (it only reports) and going to the background at any other moment never leave it. If the game dies inside that
window, the next start finds the marker, switches `admin.settingsMenu.sameFrame` off in `settings.json` and logs one
WARN line (also under "Recent problems" on the status page):
`settings menu: same frame skipped: the last start ended during it (marker <path>); admin.settingsMenu.sameFrame is now
off; switch it back on to retry`. If `settings.json` cannot be saved, the step stays off while the marker is there and
the line ends `… could not be saved as off, so it stays off while the marker is there; delete <path> to retry`. A
marker that cannot be written is said once on the focus-in line (`; breadcrumb not written (<why>)`) and changes
nothing else; marker I/O never throws into the game.

**If Settings ever crashes** (the game closes while opening Settings or right after a Back to it): start the game
again. The `same frame skipped` line should then be in "Recent problems", the switch is off, and Settings opens
trimmed (perhaps with one frame of the stock menu on the first opening). Send the crash start's logs (Downloads ›
MCVS-Offline: the previous start's `-server.log.txt`, `-game.log.txt` and any `crash-*.txt`; on PC the `.1` logs in
`McvsOffline\logs\`) and the new start's `server.log`. Switching it back on retries once; if it crashes again, leave it
off and say so.

**What the log says now** (`server.log`), per return to Settings on the phone:

* `settings menu: focus-in N (layouts so far: L): on top menu_settings, …, panel frame 3, btn_social hidden; before
  setup: kept (FORUM remap on, icon slot null, MORE GAMES off the panel, ABOUT 208); same frame: laid out (GetPlatformId
  calls 40, looks 1)`; the first entry says `before setup: dressed now (panel frame 1 to 3, …)`;
* `settings menu: frame 3, 7 tiles + ABOUT laid out in the focus-in frame; stock grid drawn 0 frames`;
* if the phone still cannot run ActionScript from inside `GetPlatformId`, the tail reads `same frame: not laid out,
  <why>` or `no look (…)` and the run line `… in the focus-in frame; MORE GAMES shown off the panel 1 frame; stock grid
  drawn 0 frames`: shown off the panel means drawn as nothing, so still no flash;
* `same frame: off (admin.settingsMenu.sameFrame off)`, or `off (a breadcrumb of the last start is still there)`;
* once per start: `settings menu: FORUM remap installed`; on Steam the lines are build 21's (`same frame: laid out
  (GetLanguage calls N, looks 1)`, `frame 1, 6 tiles + ABOUT laid out in the focus-in frame; stock grid drawn 0
  frames`).

**Known limits** (settings-menu.md §3.2, §5): whether gameswf accepts the icon rename (the read-back decides, and the
fallback re-dresses inside `setup()`) and the S22's real render-thread mode are still to be confirmed from a device
log. If `admin.settingsMenu.trim` is switched off while the same Settings screen stays open, the tiles already removed
stay off the panel until Settings is next opened (build 21 had the same limit).

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`, at `e1bb9b9`: **McvsOffline.Tests 1578/1578, McvsOffline.Embed.Tests
1252/1252, McvsOffline.PcKit.Tests 63/63, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,955; build 21's was 2,910). New
tests: `SettingsMenuBuild22Tests` (36 cases on fakes that model `setup()`'s gotoAndStop, BtnBase's icon branch in three
resolution models, the image reload, the remap and a language reload, a refused icon rename, what each render draws
and a pipelined render thread: nothing stock drawable at the end of the return's update with the observer refused or
throwing, the first entry, the trim off with PERFORMANCE on, the early gate, the R4 rows hidden in the focus-in frame,
the tile kept again after PERFORMANCE was off: of the first 24, 21 fail on build 21's code and three are regression
checks; the 12 of the review fail on the first cut `05a2028` but one regression check),
`SameFrameBreadcrumbTests` (the marker's folders and fallback, written once, deleted one frame after the run's first
frame, a leftover marker switching the key off with the one line, the line naming the marker when the save fails,
nothing thrown) and the remap's real members (`RealSettingsMenuMembersTests`). The APK was built with `--build-tools`
and verified as above; its server DLL is the built one byte for byte. The kit published three times (the first right after the full build) from the same build
output with the same bytes, its `check-server` passed on the PC server DLL (every PC hook (17), `Gameloft.Logs`, only
allowed references), and its assembly carries that DLL byte for byte. The PC end to end on Linux (§12.6) on a temp
copy of the Steam files: `install`, `verify`, `status` (`installed, current`, `activation: NOT VERIFIED` before a
start), a second install with the same bytes, `uninstall` restoring the exact listing and every SHA-256; ILVerify the
same findings as the stock files, the server DLL clean. The upgrade over a build-21 install (made by a `d74a07a`
patcher built in a separate folder) on another temp copy: the kit said `OLDER BUILD (21; this kit installs build 22)` and `verify` exit 1;
`install` wrote the fresh install's bytes, then `verify` and `status` said `installed, current`. The expected `verify`
values are re-recorded in [design/pc-port.md](design/pc-port.md) §13.1 and [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7
(build 21's are in §13.2): the four game DLLs differ from a build-21 install's only in their MVID bytes (they change
with the server DLL, as in every build; no patch changed), the config is build 16's (`3ebe99b3…f94c`),
`serverBuild` is `22`.

**Not tested** on a phone or on Windows.

### Checklist (phone and PC)

Phone:

1. Open Settings from the main menu (the first entry of the start): the shorter grid with PERFORMANCE, no MORE GAMES,
   FORUM, SOCIAL MEDIA or CUSTOMER CARE at any moment, ABOUT right of centre on the bottom row.
2. Open each tile and press Back, each at least twice: GAMEPLAY SETTINGS, AUDIO, CUSTOMIZE CONTROLS, ACCOUNTS, HELP,
   LANGUAGES, ABOUT and PERFORMANCE (our page). After every Back: **no MORE GAMES, no FORUM, and ABOUT does not jump**
   (it stays where it was). Film at least a few of the returns in slow motion and say whether any frame shows MORE
   GAMES or FORUM, and whether the PERFORMANCE icon blinks.
3. Play a match, return to the main menu, open Settings, then a tab and Back: the same, each time.
4. Change the language (LANGUAGES), then come back: the tile still reads PERFORMANCE (in the new language) with its
   icon.
5. Tap PERFORMANCE: our page opens (not the forum); change GRAPHICS SETTINGS and press Back: the restart prompt and,
   behind it, the shorter grid with no flash; then No, and the grid stays.
6. On the settings page (Settings › Gameplay) switch **Lay out Settings before it is drawn** off, then open Settings
   and a tab and Back a few times: still the shorter grid with PERFORMANCE (the first opening may show the stock menu
   for one frame). Switch it back on.
7. Send `server.log` with every `settings menu:` line of the session (the `FORUM remap installed` line, and for each
   return the `focus-in N … before setup: … ; same frame: …` line and the `… laid out in the focus-in frame; stock grid
   drawn 0 frames` line, or whatever they say instead), and say for which return anything flashed or was wrong. If
   Settings ever crashed, see "If Settings ever crashes" above.

PC: unchanged from build 21 (the shorter grid with no flash after every tab and Back, no drift after five round
trips). Send the `settings menu:` lines of one return from `McvsOffline\logs\server.log` (expected `same frame: laid
out (GetLanguage calls N, looks 1)` and `… laid out in the focus-in frame; stock grid drawn 0 frames`).

## Build 21 (0.18.0, November 2026): the Settings grid in the same frame as the return, and no Practice tile

### What build 21 contains

`d74a07a` on `wip/pc-port` (`McvsVersion.Build` is `21`; the code is the merges of `wip/b21-flicker`, `6f39e42`:
`9b865c0` and its docs `1095c5e`, and of `wip/b21-practice`, `3c4373e`: `6c4083c`). APK: `mcvs-offline-d74a07a.apk`
(SHA-256 `56af2e0c07ea1325ad7f6552ca7f352d61a02d577fce6670a2c4ea06bec283b5`; the default patch set less `bottile`; the
same key as every build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35, both ABIs, `isGame` and `appCategory`,
zipalign OK); it installs over build 20 as usual. Compared entry by entry with build 20's `mcvs-offline-4079f39.apk`: the
same 952 entries in the same order; changed only the server DLL (2,656,768 → 2,661,376 bytes), the signature files, the
16 MVID bytes of `Gameloft.Engine.dll`, `Gameloft.Util.dll` and `NicePlaySDK.dll`, and `Game.dll`, whose only
difference, member by member, is `bottile`'s one instruction put back to the game's own (its bytes move by 16 after that
method body; [design/pc-port.md](design/pc-port.md) §13.1). The PC kit `McvsOffline.PcKit.exe` (win-x64, one file,
SHA-256 `4c2f42010941d910d6745616c4958cc3be29177e89ea73122433da16ef6fab26`) replaces build 20's. The design is
[design/settings-menu.md](design/settings-menu.md) §3.2 ("Build 21").

**The owner's report (build 20).** Back from a tab now returns to the shorter Settings menu (build 20 fixed build 19's
stock menu after a return), but "the normal menu flashes for a split second before being set to our layout again".

**What the investigation established: the frame order** (decompiled C# of both games, line for line the same here). Each
frame `GameApplication.UpdateWorlds` runs (1) the managers' pre-update, (2) `GameApplication.Context`'s posted work (where
our step ran), (3) each World's update: the client World's `MenuComponent` advances Flash, which delivers the input and
runs every ActionScript handler; the Back runs `popMenu`, the focus-in, `EnterSection` and `MenuSettings.setup()` in one
synchronous call stack there, (4) the managers' update and the render signal, (5) the render. Build 20's run was posted
from `EnterSection`, after that frame's (2), so it ran at the start of the next frame, and the render of the return's own
frame drew what `setup()` left: the stock grid for one frame (33 ms at 30 fps). Nothing else covers that frame (Settings
has no fade or transition). On Steam this is the whole stock grid (new tile instances); on the phone FORUM's dress, MORE
GAMES and the stock bottom row. So the only way never to draw the stock grid is to lay it out inside step (3), after
`setup()`'s last stock write.

**The hook, per platform.** At `EnterSection("settings_main_screen")` MCVS Offline now appends an observer to a Flash
native that `setup()` calls after its last stock write; the game's own delegate still answers (the observer returns
nothing), and the run's first frame removes it again, so no other menu pays for it:

* **Steam: `GetLanguage`**, which `setup()` calls right after the last tile write; there the observer reads the grid and
  lays it out when it is not.
* **Phone: `GetPlatformId`**, called by `setup()`'s button listeners after the last stock write (Android's `setup()` has
  no `GetLanguage`). The game calls it about 40 times per return (every label), so the observer only looks once ABOUT
  stands where `setup()`'s last write puts it, which is after the FORUM dress and every other stock write.
* The run per focus-in (build 20) stays unchanged as the safety net: it reads the grid back for its frames and lays it out
  again when needed, and when the same-frame step could not lay it out, it does so on the next frame as in build 20.
  Rejected: an IL hook in the engine's frame loop (a new patch of `Gameloft.Engine` on both platforms), a post to a later
  World or the render context (not always there, or on the render thread).

**What the log says now** (`server.log`; on the phone via the MCVS Offline page's Logs, on PC in
`McvsOffline\logs\`), per return to Settings:

* the focus-in line ends with what the same-frame step did: `settings menu: focus-in N (layouts so far: K): on top
  menu_settings, …; same frame: laid out (GetPlatformId calls N, looks 1)` (Steam: `GetLanguage calls N`), or `; same
  frame: not laid out, <why> (…)`, `; same frame: no look (…)`, `; same frame: not watched (<why>)`, `; same frame: off
  (trim off)`;
* every laid-out line ends with how many renders drew a grid that was not ours: **same frame** reads `settings menu:
  frame 3, 7 tiles + ABOUT laid out in the focus-in frame; stock grid drawn 0 frames` (Steam: `frame 1, 6 tiles`);
  **the safety net** reads `… laid out; stock grid drawn 1 frame` (no `in the focus-in frame`; build 20's path, a
  one-frame flash) or `… laid out after N frames (<why>); stock grid drawn N frames`; `laid out again Kx after the stock
  grid came back` still says the stock grid returned after the layout.

**Not covered** (settings-menu.md §3.2): with the trim off and PERFORMANCE on (phone) only the re-dress runs, and it
stays one frame late; a first read that has to wait is left to the run as before. The phone's PERFORMANCE icon may still
blink: the stock `setup()` sets the FORUM icon and our re-dress sets PERFORMANCE back in the same frame, but the game's
image container reloads on every change; that cannot be avoided while the stock `setup()` re-dresses FORUM. Only a device
can confirm that ActionScript can be re-entered from inside these two natives (the game itself does it with
`MoveToCamera`, so this is inferred) and that the S22's render-thread mode behaves as analysed.

**The Practice tile is gone.** The owner reported that the tile never showed even with its setting on, and it is not
needed (the full-reward bot match is Battle › Classic multiplayer). Removed: the setting **Practice tile in the main
menu** (`crm.practiceTile`, no longer on the settings page) and the `bottile` patch (on both platforms; `Game.dll`'s
bot-match lambda keeps the game's own value). An old `settings.json` that still has `crm.practiceTile` loads as it is
(the key is kept and ignored; saving another setting keeps it), and the CRM document is build 20's byte for byte with
the default settings and with the old key on or off. A saved command line with `bottile` in `--patch` (APK, `pc
install`, the kit) still works: the id is left out with a warning (`patch 'bottile' was removed in build 21 (…):
ignored`); unknown ids are still errors. On PC a build-20 install (which lists `bottile`) shows as `OLDER BUILD (20; this
kit installs build 21)`, never DAMAGED, and the install over it writes exactly a fresh build-21 install's bytes.

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`, at `d74a07a`: **McvsOffline.Tests 1578/1578,
McvsOffline.Embed.Tests 1207/1207, McvsOffline.PcKit.Tests 63/63, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,910;
build 20's was 2,879). New tests: `SettingsMenuRenderTests` (the fake host now renders between frames, as the game's
frame order does, and checks that no render draws the stock grid on the first entry, after every tab and Back, after the
PERFORMANCE page and its restart prompt and after a match, on both platforms, while the game still gets its own platform
and language; they fail on build 20's code) and `SettingsMenuSameFrameTests` (the observer after the game's delegate
only until the next frame, other menus and the in-match panel untouched, Android's one look at the button listeners,
Steam's look at every armed `GetLanguage`, a throwing step or write that reaches no Flash, a native without the game's
delegate left to the run, the trim off, the log parts);
`PracticeTileRemovedTests` (old `settings.json` with the key, the CRM document's bytes), `RemovedPatchTests` (the stale
id's warning on every path, unknown ids still refused), `PcBuild20UpgradeTests` (a build-20 install on a copy of the real
Steam files, then build 21 over it) and `AndroidOutputUnchangedTests` (build 21's `Game.dll` pinned). The APK was built
with `--build-tools` and verified as above; its server DLL is the built one byte for byte. The kit published three times
from the same build output with the same bytes, its `check-server` passed on the PC server DLL (every PC hook (17),
`Gameloft.Logs`, only allowed references), and its assembly carries that DLL byte for byte. The PC end to end on Linux
(§12.6) on a temp copy of the Steam files: `install`, `verify`, `status` (`installed, current`, `activation: NOT
VERIFIED` before a start), a second install with the same bytes, `uninstall` restoring the exact listing and every
SHA-256; ILVerify the same findings as the stock files, the server DLL clean. The upgrade over a build-20 install (made by
a `4079f39` patcher) on another temp copy: the kit said `OLDER BUILD (20; this kit installs build 21)` and `verify` exit
1; `install` wrote the fresh install's bytes, then `verify` and `status` said `installed, current`; an install with
build 20's default `--patch` list gave the warning and the same bytes. The expected `verify` values are re-recorded in
[design/pc-port.md](design/pc-port.md) §13.1 and [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7 (build 20's are in §13.2):
every DLL changed with the server DLL, `Game.dll` also by `bottile`, the config is build 16's (`3ebe99b3…f94c`),
`serverBuild` is `21`.

**Not tested** on a phone or on Windows.

### Checklist (phone and PC)

1. Open Settings from the main menu: the shorter grid, with no flash of the stock grid (a slow-motion video helps).
2. Open each tile and press Back, each one at least twice: GAMEPLAY SETTINGS, AUDIO, ACCOUNTS, HELP, LANGUAGES, ABOUT,
   CUSTOMIZE CONTROLS (phone), PERFORMANCE (phone: our page; PC: Steam's). After every Back the shorter grid **with no
   visible flash of the stock menu**, no SOCIAL MEDIA, FORUM, CUSTOMER CARE or MORE GAMES, ABOUT in its place (no drift
   on PC after five round trips). On the phone, say whether the PERFORMANCE icon blinks.
3. On the phone, change GRAPHICS SETTINGS on the PERFORMANCE page and press Back: the restart prompt and, behind it,
   the shorter grid with no flash; then No, and the grid stays.
4. Play a match, return to the main menu, open Settings, then a tab and Back: the shorter grid each time, no flash.
5. The MCVS Offline settings page (Settings › Gameplay) has no "Practice tile in the main menu" option any more; the
   main menu is the game's usual one.
6. Send `server.log` with every `settings menu:` line of the session (for each return the `focus-in N … ; same frame:
   …` line and the `… laid out in the focus-in frame; stock grid drawn 0 frames` line, or whatever it says instead), and
   say for which return the screen flashed or was wrong, if any.

## Build 20 (0.17.1, November 2026): the Settings grid after a return to Settings (a mitigation and a diagnostic)

### What build 20 contains

`4079f39` on `wip/pc-port` (`McvsVersion.Build` is `20`; the code is the merge of `wip/b20-back`, `d07f861`: `ccfab84`,
its review `a533ed9` and the test fix `383e54c`). APK: `mcvs-offline-4079f39.apk` (SHA-256
`2946029d8b8ebad632bfb8d3765996c0a85d6cb0839a0888a09a807c23b4da1e`; default patch set, unchanged since build 17; the
same key as every build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35, both ABIs, `isGame` and `appCategory`,
zipalign OK); it installs over build 19 as usual. Compared entry by entry with build 19's `mcvs-offline-41c1407.apk`: the
same 952 entries in the same order; changed only the server DLL (2,650,112 → 2,656,768 bytes), the signature files and
the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`, `Gameloft.Util.dll` and `NicePlaySDK.dll`
([design/pc-port.md](design/pc-port.md) §13.1). The PC kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256
`f17e017ffede038b730876b7df7c93cf635633885bec067878983e87740252bc`) replaces build 19's. Only the server DLL changed:
no patch, no installer code, no game file. The design is [design/settings-menu.md](design/settings-menu.md) §3.2.

**The owner's report (build 19, phone and Steam).** The shorter Settings menu appears on the first entry, but after a
tab (for example GAMEPLAY SETTINGS) and Back the game's original Settings menu is there again.

**The cause: what is established and what is not.** Established, from the exported ActionScript of both games:
`MenuBase.onFocusIn` calls `EnterSection("settings_main_screen")` on every focus-in, the first entry and every return,
and `MenuSettings.setup()` runs right after it and puts the stock grid back each time (on the phone it re-dresses FORUM,
shows MORE GAMES and moves ABOUT and CUSTOMER CARE; on Steam it goes to panel frame 3 and back to 1, which places new tile
instances, and sets the four-column positions). So the screen after a return is only what our step makes of it, and
build 19 had one step, posted to the next frame, with no second chance: if that one step did not lay the grid out, the
stock menu stayed. **Not established: why that step did not lay the grid out on the device.** The two likely-looking
causes do not match the game's code: gluic's `MenusStack.popMenu` pops the submenu before it gives Settings the focus
(so Settings is on top when `EnterSection` runs, not the closing submenu), and nothing in the ActionScript positions the
panel again after `setup()`. In that order build 19's step works in the tests too. The device failure is not reproduced.

**The change (a mitigation plus a diagnostic).** Each focus-in now starts a run instead of one step
(`SettingsMenuLayout.Schedule`):

* every frame it looks for `menu_settings` on top of `MenusStack` or, below another menu, by name in the stack, reads the
  panel as before and lays the grid out when it is not; a failed read is tried again on the next frame;
* once laid out it reads the grid back every frame and lays it out again if the stock grid came back, until it has stayed
  laid out for 2 frames after a 45-frame settle window (about 0.75 s); it stops at 120 frames (about 2 s) at the latest;
  the next focus-in's run replaces it; Back to the main menu before it could lay the grid out ends it at once;
* phone: a tap on the PERFORMANCE tile opens our page while the tile is ours (if the game puts a stock FORUM tile back,
  the tap is the game's forum until the run has re-dressed it); a run that never laid the grid out keeps the two
  Gameplay rows (GRAPHICS SETTINGS, FRAME RATE LIMIT), as in build 19, since PERFORMANCE may then be out of reach.

**The log lines to look for** (`server.log`; on the phone via the MCVS Offline page's Logs, on PC in
`McvsOffline\logs\`), per return to Settings:

* `settings menu: focus-in N (layouts so far: K): on top <menu>, menu_settings at I in the stack, panel frame F, btn_social
  shown|hidden`, the diagnostic: what the run's first frame (after `setup()`) found. `btn_social shown` after a layout
  means the game made new tile instances; `hidden` means the ones written before;
* then one of: `settings menu: frame 3, 7 tiles + ABOUT laid out` (phone; Steam: `frame 1, 6 tiles`), with `after N
  frames (<why it waited>)` when the first frames could not lay it out, `; laid out again Kx after the stock grid came
  back` when the stock grid came back after it was laid out; or `settings menu: not laid out (<reason>; gave up after N
  frames)` or `(<reason>; Settings left after N frames)`;
* no `focus-in` line at all for a return means `EnterSection` never reached MCVS Offline on that return.

Whatever the menu shows, these lines say which precondition failed on the device; send them with the report.

**Flicker.** When the first frame lays the grid out (the order the game's code shows) the stock grid can show for one
frame, as in build 19 (design risk 2). When the run had to wait, the stock grid shows for the N frames of `after N
frames` (60 frames are about 1 s); when the stock grid came back after the layout, it shows until the next frame's
read-back puts it right.

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`, at `4079f39`: **McvsOffline.Tests 1577/1577,
McvsOffline.Embed.Tests 1177/1177, McvsOffline.PcKit.Tests 63/63, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,879;
build 19's was 2,844). New tests (`SettingsMenuReturnTests` and additions to the layout, contract, registry and
member tests): the fake host now runs frames as the game does (the context drain, delayed posts, the Flash frame), and
the fake Flash tree models a return: `setup()` restocking the grid after `EnterSection`, Steam's new instances, a popped
submenu still answering `getMenuOnTopOfStack` for K frames and the stock grid coming back K frames after the return
(the last two have no source in the game's code; they pin what the run does if the device does that). They check the
grid after the first entry and after every return (each tab, PERFORMANCE, ABOUT/HELP/LANGUAGES/ACCOUNTS, the restart
prompt, after a match) on both platforms, the one line per run, the tile and the Gameplay rows across retries; 23 of
the first set fail on build 19's code, and the review's 7 on the code before the review. The test
`UninstallGivesBackTheOriginalTreePlusTheData` no longer depends on the date (it failed after 2026-11-02T18:00Z). The
real Android and Steam assemblies have `GameSynchronizationContext.DelayedPost`, which the run uses for its later frames.
The APK was built with `--build-tools` and verified as above; its server DLL is the built one byte for byte. The kit
published, its `check-server` passed on the PC server DLL (every PC hook (17), `Gameloft.Logs`, only allowed references),
and its assembly carries that DLL byte for byte. The PC end to end on Linux (§12.6) on a temp copy of the Steam files:
`install`, `verify`, `status` (`installed, current`, `activation: NOT VERIFIED` before a start), a second install with
the same bytes, `uninstall` restoring the exact listing and every SHA-256; ILVerify the same findings as the stock files,
the server DLL clean. Not run in build 20 (no installer code changed): the upgrade over an older install (build 19's run
over build 18 stands). The expected `verify` values are re-recorded in [design/pc-port.md](design/pc-port.md) §13.1 and
[PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7 (build 19's are in §13.2): every DLL changed with the server DLL, the config
is build 16's (`3ebe99b3…f94c`), `serverBuild` is `20`.

**Not tested** on a phone or on Windows, like build 19 itself (every build-19 check below still applies).

### Checklist (phone and PC)

1. Open Settings from the main menu: the shorter grid (build 19's layout), with no visible flash of the stock grid, or
   say how long it shows.
2. Open each tile and press Back, each one at least twice: GAMEPLAY SETTINGS, AUDIO, ACCOUNTS, HELP, LANGUAGES, ABOUT,
   CUSTOMIZE CONTROLS (phone), PERFORMANCE (phone: our page; PC: Steam's). After every Back the shorter grid, with no
   SOCIAL MEDIA, FORUM, CUSTOMER CARE or MORE GAMES, and ABOUT in its place (no drift on PC after five round trips).
3. On the phone, change GRAPHICS SETTINGS on the PERFORMANCE page and press Back: the restart prompt and, behind it,
   the shorter grid; then No, and the grid stays.
4. Play a match, return to the main menu, open Settings, then a tab and Back: the shorter grid each time.
5. Phone: Gameplay Settings (main menu and in a match) still without GRAPHICS SETTINGS and FRAME RATE LIMIT; the
   PERFORMANCE tile opens the PERFORMANCE page after every return.
6. Send `server.log` with every `settings menu:` line of the session, and say for which return the screen was wrong,
   if any.

## Build 19 (0.17.0, October 2026): a shorter Settings menu, and Steam's PERFORMANCE page on the phone

### What build 19 contains

`41c1407` on `wip/pc-port` (`McvsVersion.Build` is `19`; the code is the merges of `wip/b19-contracts`, `-registry`,
`-grid`, `-page` and `-backend`, the integration commit `6d02c28` and the review fixes `41c1407`, below; the first
build-19 APK `mcvs-offline-922ce02.apk` and kit `effcc07a…0aef` are replaced, and either installs over them). APK: `mcvs-offline-41c1407.apk` (SHA-256
`72a40d9c50933492f0b4ad1a574c3ac5024b84e4aefff05341205ad74d38bde6`; default patch set, unchanged since build 17; the same key as every build: certificate SHA-256
`fc0db84e…7d16`, targetSdk 35, both ABIs, `isGame` and `appCategory`, zipalign OK); it installs over build 18 as
usual. Compared entry by entry with build 18's `mcvs-offline-9e21ead.apk`: the same 952 entries in the same order; changed only the server DLL (2,562,560 → 2,650,112 bytes), the signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`, `Gameloft.Util.dll` and `NicePlaySDK.dll` ([design/pc-port.md](design/pc-port.md) §13.1). The PC kit
`McvsOffline.PcKit.exe` (win-x64, one file, SHA-256 `9f7302dde8bc829df1346989a81d1d947ad2e99b7a20d220dabb29dbcdf56089`) replaces build 18's; build 18's Windows checks (whether
`Game` now comes from `McvsOffline\bin`) still stand and come first. The design is
[design/settings-menu.md](design/settings-menu.md).

**The owner's request.** The game's Settings menu shows tiles that cannot work offline (SOCIAL MEDIA, FORUM, CUSTOMER
CARE, and MORE GAMES on the phone); remove them and centre what is left. On the phone, add the Steam version's
PERFORMANCE tile with its options, less those that mean nothing on a phone, and take GRAPHICS SETTINGS and FRAME RATE
LIMIT out of Gameplay Settings. Nothing in the game's files changes: MCVS Offline puts its own handlers on the game's
menu functions while the game runs (no new patch; the APK's game files are build 18's except for their MVIDs).

**What each Settings screen now looks like.**

* **PC (Steam), main-menu Settings:** two centred rows of three, GAMEPLAY SETTINGS, AUDIO, ACCOUNTS / HELP, LANGUAGES,
  PERFORMANCE, and ABOUT alone, centred, below them. SOCIAL MEDIA, FORUM and CUSTOMER CARE are hidden. Every page
  behind the tiles is Steam's own and unchanged (PERFORMANCE keeps its nine rows), and so is the in-match Settings
  panel. ABOUT no longer drifts sideways after visits to a submenu (Steam moved it relative to its last place).
* **Phone, main-menu Settings:** GAMEPLAY SETTINGS, AUDIO, CUSTOMIZE CONTROLS, ACCOUNTS in the first row (where the
  stock row 1 was), HELP, LANGUAGES, **PERFORMANCE** centred under it, ABOUT alone at the bottom. FORUM, SOCIAL MEDIA,
  CUSTOMER CARE and MORE GAMES are hidden; the PERFORMANCE tile is the game's own FORUM tile with the game's own
  PERFORMANCE title (translated) and icon. The in-match Settings panel (AUDIO, GAMEPLAY, CUSTOMIZE) is unchanged: it
  cannot get a PERFORMANCE tile without editing the game's files.
* **Phone, PERFORMANCE page** (the main menu only; no category headers, as on Steam):

  | Row | Choices | What it changes | When |
  |---|---|---|---|
  | GRAPHICS SETTINGS | AUTO, MID, HIGH, ULTRA | `graphics.profile` (the same as the settings page's Graphics profile; also resets the game's own relative step so AUTO is the phone's choice) | next start: back on the Settings grid a confirm popup (the game's own texts) offers to restart now |
  | ANTIALIASING (English) | OFF, 2x, 4x, 8x | `graphics.msaa` → GameOptions `renderTargetMSAA` | next start, same popup |
  | SCREEN SCALE (English) | slider 0-100 % | `graphics.renderScale` → `RenderTargetSizeScale` (Steam's formula: 0 is 40 %, above 97 is full) | at once while dragging; stored when the page closes |
  | FRAME RATE LIMIT (the game's own row, translated, with its battery 'i') | 30, 60, 90, 120, UNLIMITED | the game's `MaxFramerate`; 90 and 120 are new, and a stored choice is carried over to the longer list once (`graphics.fpsListVersion`) | at once |
  | LOW RESOLUTION MAPS (English) | OFF, ON | `graphics.lowResMaps` → the levels' low-end layers | next level load (next match) |

  Until a row is changed it shows what the game uses now (`auto`); SCREEN SCALE shows the scale matches render at (the
  menu itself renders at full scale). FULLSCREEN, SCREEN RESOLUTION and VSYNC are left out (nothing to switch on a phone:
  the game's VSync and Steam's frame limiter are empty functions in the Android engine); FIELD OF VIEW stays in Gameplay
  Settings, where the phone already has it.
* **Phone, Gameplay Settings** (main menu and in a match): GRAPHICS SETTINGS and FRAME RATE LIMIT (with its 'i') are
  gone, with no gap and no empty header; every other row is where it was. FRAME RATE LIMIT is therefore changed only on
  the main-menu PERFORMANCE page (the owner's choice); the stored limit keeps applying at every start.

**The settings to turn it off** (settings page, or `settings.json`; both apply the next time Settings opens):
`admin.settingsMenu.trim` (Settings › Gameplay › **Shorter Settings menu**, both platforms: off brings the stock grid
back) and `admin.settingsMenu.performance` (Settings › Gameplay › **PERFORMANCE in the Settings menu**, phone only: off
removes the tile, puts the two Gameplay rows back, and from the next start the game's own 30/60/UNLIMITED list with the
stored choice mapped back). The values themselves are on the phone's settings page under Graphics: `graphics.msaa`,
`graphics.renderScale`, `graphics.lowResMaps` (`auto` = the profile's own; a change there applies at the next start); a bad value can be fixed there. When the
grid cannot be laid out, it stays as the game draws it, the two Gameplay rows stay, and `server.log` says why in a
`settings menu: … not laid out (…)` line; a page that cannot be built shows the stock rows and logs `performance page
not built (…)`.

**How it works, in short.** The game's Flash menus call C# "native functions"; the engine lets anyone add a delegate
to one, and the last answer wins. A timer puts ours back every 2 s if the game re-registers its own. `EnterSection` on
the Settings grid posts the layout step (it reads every tile first and writes nothing unless all are there);
`GoToForum` opens the PERFORMANCE page while the tile is ours (otherwise it is the game's forum again);
`CanChangeGraphicSetting`/`CanChangeMaxFramerate` answer `false` outside the page, so the game never builds the two
Gameplay rows; on the page they let the game build its rows, and a posted step turns them into the five Performance
rows. That step's own writes fire the menu's change handlers; while it runs, every preference write is ignored (the
design review's E1), so opening the page never stores anything.

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`, at `922ce02`: **McvsOffline.Tests 1576/1576, McvsOffline.Embed.Tests 1141/1141, McvsOffline.PcKit.Tests 63/63, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,842; build 18's run was 2,623); after the review fixes, at `41c1407`: 1577/1577, 1142/1142, 63/63, 62/62 (2,844). New tests: the native registry on a
fake native table with the engine's dispatch rules (re-registration, one delegate per name, a throwing step, the forum
tap, no host), every game member used resolved by signature in the real Android and Steam assemblies, the grid plans
and their all-or-nothing writes on a fake Flash tree of both panels, the page transform on the real row order (the
exact five rows, the write order, nothing stored by the transform although every change handler runs, no donor
preference written), the writes (SCREEN SCALE live and stored once whatever order the saves run in), the restart prompt,
and the back end on the real `GameOptions_android.json` (MSAA, the 90/120 list, the index migration including a
VeryLowGPU phone, the scale and the low-end layers). The integration tests were checked to fail on the code they guard. The APK was built with `--build-tools` and verified
as above. The kit published, its `check-server` passed on the PC server DLL (every PC hook (17), `Gameloft.Logs`, only
allowed references), and its assembly carries that DLL byte for byte. The PC end to end on Linux (§12.6) with the kit's
Linux build on temp copies of the Steam files: `install`, `verify`, `status` (`installed, current`, `activation: NOT
VERIFIED` before a start), a second install with the same bytes, `uninstall` restoring the exact listing. Upgrade: over
a build-18 install (a `ce90194` patcher), `status` says `installed, OLDER BUILD - OLDER BUILD (18; this kit installs
build 19): run install …` and `verify` fails (exit 1); `install` over it writes exactly the bytes of §13.1, then
`installed, current`. The expected `verify` values are re-recorded in [design/pc-port.md](design/pc-port.md) §13.1 and
[PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7 (build 18's are in §13.2): every DLL changed with the server DLL, the config
is build 16's (`3ebe99b3…f94c`), `serverBuild` is `19`.

**Review fixes (`41c1407`).** (1) On the settings page, Screen scale and Low resolution maps were marked `live` and
`menu`, but nothing applies a save of the page's copy of `settings.json` to the running engine: the host reads its own
copy at start, and only the game's PERFORMANCE page applies its own changes live. Both are `restart` keys now, with help
saying so (a test pins every Graphics key to `restart`; the game's page still applies SCREEN SCALE at once and LOW
RESOLUTION MAPS from the next match). (2) The restart prompt now follows the values the game started with: a GRAPHICS
or ANTIALIASING change put back before leaving the page asks for no restart (it used to stay pending and restart for
nothing). Both new tests fail on the code before the fix. The APK, the kit and the §13.1 values were rebuilt and
re-recorded from the same runs as above (APK compared entry by entry with build 18's and with `922ce02`'s: only the
server DLL, the signature files and the four MVIDs differ; the PC end to end, fresh install, ILVerify, second install
and uninstall repeated; the upgrade run from build 18 was not repeated, no installer code changed). Integrator note:
the five build-19 package merges (`3fc37a4`, `54e247f`, `3c4175d`, `0836cae`, `3dc44ea`) lack the `Co-Authored-By` and
`Claude-Session` trailers; the branch is pushed, so history is not rewritten, and later `--no-ff` merges carry them.

**Not checked (untested)**: **nothing ran on a phone or on Windows.** In particular: the layout and centring on real
screens and whether the stock grid flashes for one frame before ours; whether the hidden tiles can still be reached (a
tap on their place; on PC the keyboard and a gamepad); whether gameswf accepts the page transform as the fakes do
(the first PERFORMANCE visit logs one `spike` line that says so); whether SCREEN SCALE and ANTIALIASING change the
picture on the S22's Mid profile, whether 8x works on its GPU, and whether 90/120 FPS go above 60 on its 120 Hz panel
(Samsung may hold a game at 60; then the list falls back to 30/60/UNLIMITED in a later build); the restart on Android
13+ (it may only close the game; the choice is kept either way).

### What to check on the PC and the phone (build 19)

**PC first** (build 18's steps 1-4 first if they have not been done: `Game` from `McvsOffline\bin`, `store yes, inbox
yes`):

1. Close the game, run this kit's `status` over the build-18 install: `installed, OLDER BUILD - OLDER BUILD (18; this
   kit installs build 19): run install …`. Run `install`, then `verify` (the six values of
   [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7, exactly).
2. Start the game, open Settings from the main menu at 1920×1080: two rows of three tiles, centred (GAMEPLAY SETTINGS,
   AUDIO, ACCOUNTS / HELP, LANGUAGES, PERFORMANCE), ABOUT alone and centred below; no SOCIAL MEDIA, FORUM, CUSTOMER
   CARE. `server.log`: `settings menu: frame 1, 6 tiles + ABOUT laid out`. Once more in a windowed 16:10 size.
3. Every tile opens its own page (PERFORMANCE: Steam's nine rows); after each, Back: the grid is the same, ABOUT has not
   moved (five round trips).
4. The hidden tiles: click where SOCIAL MEDIA, FORUM and CUSTOMER CARE were: nothing. With the **keyboard** (arrows,
   Tab, Enter) and a **gamepad** (d-pad, A), walk the whole grid: focus never lands on an invisible tile and never
   opens one. Report any step where focus disappears.
5. In a match: Settings shows Steam's in-match panel, unchanged.
6. Settings page › Gameplay › Shorter Settings menu off, reopen Settings: the stock grid; back on.

**Phone (S22), install build 19 over build 18:**

1. Main menu › Settings: row 1 GAMEPLAY SETTINGS, AUDIO, CUSTOMIZE CONTROLS, ACCOUNTS; row 2 HELP, LANGUAGES,
   PERFORMANCE, centred under it; ABOUT alone and centred. No FORUM, SOCIAL MEDIA, CUSTOMER CARE, MORE GAMES; a slow-motion
   video of opening Settings and of returning from a submenu (does the stock grid flash for a frame?). `server.log`:
   `settings menu: frame 3, 7 tiles + ABOUT laid out`.
2. Tap where each hidden tile and button was: nothing happens. Every visible tile opens its own page, Back returns to
   the same grid.
3. PERFORMANCE opens a page titled PERFORMANCE with exactly GRAPHICS SETTINGS, ANTIALIASING, SCREEN SCALE, FRAME RATE
   LIMIT, LOW RESOLUTION MAPS, no headers. `server.log`: `performance page: 5 rows` and the one `spike` line (copy it).
   Opening it must not change any value: the settings page's Graphics values still say `auto`.
4. Each row:
   * GRAPHICS SETTINGS to HIGH, Back: the restart popup; **Yes** restarts (on Android 13+ it may only close: start it
     again), and the `[boot] graphics:` line says `HighGPU`. Back to AUTO the same way, once answering **No** (the
     next start applies it).
   * ANTIALIASING 4x (then 8x), restart: the `[boot] graphics:` line has `renderTargetMSAA 4` (8); edges in a match look
     smoother; note any glitch or crash at 8x.
   * SCREEN SCALE: drag to 0 and back up while watching the background: the picture gets blurrier and sharper at once.
     Leave it at 50, Back, start a match: still at 50 (blurrier than before); the settings page shows `50`.
   * FRAME RATE LIMIT: 90, then 120, then UNLIMITED, each in a match with an FPS counter (Game Booster or the developer
     options' frame rate overlay): the frame rate you see at each. If 90/120 never go above 60, say so (and whether
     Game Booster's own frame rate setting was on).
   * LOW RESOLUTION MAPS ON, start a match: plainer level geometry/textures; OFF again: back to normal.
5. Gameplay Settings from the main menu: no GRAPHICS SETTINGS row, no FRAME RATE LIMIT row and no 'i' button at the
   bottom, no empty header; FIELD OF VIEW is still there. The same in a match (Settings › GAMEPLAY), also in a match
   started before opening Settings from the main menu.
6. Settings page › Gameplay › **PERFORMANCE in the Settings menu** off, reopen Settings: FORUM gone, no PERFORMANCE,
   row 2 is HELP and LANGUAGES; Gameplay Settings has both rows again; after a restart FRAME RATE LIMIT lists 30, 60,
   UNLIMITED with your choice kept. Back on. Then **Shorter Settings menu** off: the stock grid with the PERFORMANCE
   tile in FORUM's place. Back on.
7. As always: boot to the menu, one Classic bot match, the shop, the MCVS Offline page.

## Build 18 (0.16.1, October 2026): MCVS Offline itself loaded the game's own Game.dll at start

### What build 18 contains

`9e21ead` on `wip/pc-port` (`McvsVersion.Build` is `18`; the code is the merge `ef0057c` of `wip/b18-gameload`). APK:
`mcvs-offline-9e21ead.apk` (SHA-256 `5981f1098151f61a8a3d9204514e2351a510fe9f70490521f0c6354c861023b8`; default
patch set, unchanged since build 17; the same key as every build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35,
both ABIs, `isGame` and `appCategory`, zipalign OK); it installs over build 17 as usual. Compared entry by entry with
build 17's `mcvs-offline-a8742ab.apk`: the same 952 entries in the same order; changed only the server DLL, the
signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`, `Gameloft.Util.dll` and `NicePlaySDK.dll`
([design/pc-port.md](design/pc-port.md) §13.1). The PC kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256
`186c1bcb21b46aea633aea888fc6eae531bcdcad73d5027ab660269cd117b28e`) replaces build 17's.

**The owner's build-17 log** (Windows, 2026-10-30, with build 16's config in effect). Every redirected file but one
came from `McvsOffline\bin`, and the boot line said `gameload yes`, yet:

```
[boot] +0.109 s assemblies: EngineBridge …\McvsOffline\bin\EngineBridge.dll (McvsOffline\bin)       (and Gameloft.Engine, McvsOffline.Server)
[game] Game is not loaded yet: the client's patches are probed when it loads
[boot] +0.125 s assemblies: Gameloft.Util …\McvsOffline\bin\Gameloft.Util.dll (McvsOffline\bin)
[boot] +0.140 s install: current
[boot] +0.187 s assemblies: Game …\Modern Combat Versus\Game.dll (GAME FOLDER): the .exe.config redirect did not apply
[boot] +0.187 s patches: hook-pc yes, quicklaunch yes, headless-diag yes, graphics yes, gameload yes, store NO, inbox NO
[boot] +0.187 s install: installed, NOT ACTIVE (Game loaded from the game folder; the 'store' patch is missing; …)
[boot] +0.250 s offline server listening at http://127.0.0.1:51780/
```

The game then ran its own `Game.dll`: none of the fixes in that file (store, signatures, inbox, the settings-page
button, the bot match) were active.

**Cause (found by reading the code; the timing in both Windows logs fits; not yet confirmed on Windows).** `Game`
was loaded between `install: current` and `server listening`, which is the host's start thread
(`EmbeddedHost.RunServer`). On that thread `CreateAdminHost` called `GameReflection.Load()`, which looked up
`Type.GetType("Game.PlayerProfileComponent, Game", false)` and `Type.GetType("Game.UISceneExtentions, Game", false)`
for the settings page's "save now". `"Game"` there is a **partial** assembly name: .NET applies no application-config
policy to it, so the `<codeBase>` of `ModernCombatVersus.exe.config` was ignored, the loader probed the exe folder and
loaded the **stock** `Game.dll` next to the exe. When the engine later loaded `Game` by its full name (the `gameload`
patch), the `Game` already loaded was what it got. The same call ran in every WR2 start (build 13 had it), so it most
likely also explains **WR2's F1** (`Game` from the game folder in 15/15 starts), which was put down to the engine's
bare-name load. So `gameload` has never had a chance to run first: whether its full name gets the codeBase is still
open ([design/pc-port.md](design/pc-port.md) §8.9, Q1, Q15). The start thread runs beside the game thread, so the
timing alone cannot rule out an engine load that also missed the codeBase; the load stack below settles it.

**The fix.** MCVS Offline's own code never makes the runtime load a game assembly:

* `GameReflection.Load` binds lazily, only from assemblies that are **already loaded** (`LoadedTypes.Find`:
  `AppDomain.GetAssemblies()` by simple name, never a load), and binds what is still missing on the next use (the
  settings page's save now, the notification prompt, the exit post). On PC it is unbound at boot and bound once the
  engine has loaded `Game`. On Android `Game` and `Gameloft.Engine` are loaded from the APK before our start, so
  nothing changes there.
* The other lookups by name (watchdog, threading line, graphics, IAP status, `WindowsExit`'s `MenuManager`) take
  `LoadedTypes.EngineType`: the loaded `Gameloft.Engine` (on PC always loaded before our start); only on Android, when
  it is not loaded yet, the old partial-name lookup (the APK has one copy and no redirect).
* Tests with teeth: `GameLoadOrderTests` runs the shipped `GameReflection.cs` and `LoadedTypes.cs` in a load context
  that serves a look-alike `Game` by partial name and records every request (no request and no load of `Game` before
  the engine loads it, whatever member is used; bound once it is loaded; a control shows build 17's call is caught);
  a source scan fails on any `"…, Game"`-style literal of a redirected assembly, any bare-name `Assembly.Load` or
  `LoadWithPartialName`, and any `Type.GetType` in `hosts/` or `server/` outside `LoadedTypes` and `RuntimeInfo`;
  `PcEmbeddedAssemblyTests.OnlyRuntimeInfoLoadsByName` checks the built PC DLL's IL the same way.

**The load-stack diagnostic.** When a redirected assembly comes from the game folder, `bootstrap.log` now says who
loaded it, right under the `GAME FOLDER` line: `[boot] load stack: Game (GAME FOLDER) was loaded by (innermost first):`
and up to 25 indented `at …` frames (the managed stack inside the `AssemblyLoad` event, our handler's and the
loader's own frames cut), or `… already loaded when the host started watching, so its loader is unknown`. A second
signature has no stack: `assemblies: Game (no file) (elsewhere)` means the stock `Gameloft.Sequences` read `Game.dll`
from bytes because the engine's `gameload` bind itself failed ([design/pc-port.md](design/pc-port.md) §8.9). As the
spec says, the stack is not widened to that case (a redirected assembly with no `Location`); the docs describe its
signature instead, and widening it needs the owner's agreement.

**What the next Windows start must show** ([PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7 step 4):
`assemblies: Game …\McvsOffline\bin\Game.dll (McvsOffline\bin)` and `patches: … gameload yes, store yes, inbox yes`,
then `status`: `installed, current`, `activation: active at the last start`. If `Game` still comes from the game
folder, the `[boot] load stack:` lines name the loader (send them with `bootstrap.log`); `Game (no file) (elsewhere)`
means the `gameload` bind failed (send `collect`).

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`, at `9e21ead`: **McvsOffline.Tests 1565/1565,
McvsOffline.Embed.Tests 933/933, McvsOffline.PcKit.Tests 63/63, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,623;
build 17's run was 2,613). The APK was built with `--build-tools` and verified as above. The kit published, its
`check-server` passed on the embedded DLL (every PC hook (17), `Gameloft.Logs`, only allowed references), and its
assembly carries that DLL byte for byte. The PC end to end on Linux (§12.6) on a temp copy of the Steam files: `pc
install`, `verify`, `status` (`installed, current`, `activation: NOT VERIFIED` before a start), a second install with
the same bytes, `uninstall` restoring the exact listing, ILVerify as the stock files; the owner's build-17 start as the
last start gives `installed, NOT ACTIVE (Game loaded from the game folder; the 'store' patch is missing; the 'inbox'
patch is missing)`. Upgrade: a build-17 install (the `b20d12b` patcher), on which this kit's `status` says
`installed, OLDER BUILD - OLDER BUILD (17; this kit installs build 18): run install …` and its `verify` fails (exit
1); build 18's `install` over it writes exactly the bytes of §13.1, then `installed, current`. The expected `verify`
values are re-recorded in [design/pc-port.md](design/pc-port.md) §13.1 and [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md)
§7 (build 17's are in §13.2): every DLL changed with the server DLL, the config is build 16's (`3ebe99b3…f94c`),
`serverBuild` is `18`.

**Not checked**: **nothing ran on Windows.** The cause is confirmed only by reading the code and by the timing in the
owner's build-17 log and WR2's log, until the next Windows start shows `Game` from `McvsOffline\bin` (`store yes,
inbox yes`) or the new load-stack lines. Nothing on a phone either.

### What to check on the PC and the phone (build 18)

1. **PC, first:** close the game, run this kit's `status` over the build-17 install: `installed, OLDER BUILD - OLDER
   BUILD (17; this kit installs build 18): run install …`. Run `install`, then `verify` (the six values of
   [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7, exactly).
2. Start the game from Steam once. In `McvsOffline\logs\bootstrap.log`: `[boot] assemblies: Game
   …\McvsOffline\bin\Game.dll (McvsOffline\bin)` and `[boot] patches: hook-pc yes, quicklaunch yes, headless-diag yes, graphics yes, gameload yes,
   store yes, inbox yes`; no `NOT ACTIVE`. After closing the game, `status`: `installed, current`, `activation: active
   at the last start`.
3. If `Game` still says `(GAME FOLDER)`: copy the `[boot] load stack:` line and all its `at …` lines, send them with
   `bootstrap.log` and `collect`; stop there. If it says `Game (no file) (elsewhere)`: send `collect`; stop there.
4. With `Game` from `McvsOffline\bin`: the rest of WR3 as written ([PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7; build
   17's PC step 7 in "Build 17" below), in particular Settings › Account › **MCVS Offline** (the button lives in our
   `Game.dll`) and the settings page's Saves › **Save the game now** (it uses the lazily bound `GameReflection`).
5. **Phone** (install build 18 over build 17): the settings page still works: open it from Settings › Account › MCVS
   Offline and from the inbox message; Status loads; Saves › Save the game now finishes; Restart works. As always: boot
   to the menu, one Classic bot match, the shop.

## Build 17 (0.16.0, October 2026): big unlock codes froze the inbox; the codes now go through the ledger, and the inbox is bounded

### What build 17 contains

`a8742ab` on `wip/pc-port` (`McvsVersion.Build` is `17`; after the review fixes below, which replaced the first cut
`80378cf`/`96801b4`). APK: `mcvs-offline-a8742ab.apk` (SHA-256 `d4d332f1…16a4`;
default patch set, now with `inbox`; the same key as every build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35,
both ABIs, `isGame` and `appCategory`, zipalign OK); it installs over build 15 as usual (build 16 had no APK).
Compared entry by entry with build 15 (`mcvs-offline-1a70a5b.apk`): the same 952 entries in the same order; changed
only the server DLL, `Game.dll` (the `inbox` patch), the signature files and the 16 MVID bytes of
`Gameloft.Engine.dll`, `Gameloft.Util.dll` and `NicePlaySDK.dll` ([design/pc-port.md](design/pc-port.md) §13.1). The
PC kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256 `804dd546825a27af92712062a3ec8603e114c9c4bc34ebb016b7fcee64fc3ec2`)
replaces build 16's for WR3. The first cut's APK (`mcvs-offline-80378cf.apk`, `b6bcb82b…2219`) and kit (`ba8a977f…50e5`)
are superseded: use these.

**The owner's report.** "The game simply freezes when I go to the inbox, but only after redeeming specific codes, not
all of them."

**Cause.** A redeem code became **one** inbox message holding every reward of the code. Opening the inbox makes the
game build every reward of every unclaimed message on the game thread (`InboxComponent.GetMessagesObject` →
`GetObject` → `GenerateRewardsObjects` → `RewardItem.GetObject`; for a camo or a jersey that builds a whole merc or
scans the accessory table), copies all of it into Flash several times and draws one card per reward of the selected
message. While the inbox stays open the C# part runs again on every constant frame of every 10th second
(`RefreshUI`, whose `lastRefreshUIDone` was written and never read). The code's size is the whole difference. The
right column is predicted from the code ([research/inbox-freeze.md](research/inbox-freeze.md) §2): only the owner's
report and WR2's freeze with stacked codes (below) were observed, nothing was measured per code:

| code | rewards | predicted on inbox open (build 16, from the code) |
|---|---|---|
| `UNLOCKALL` (and `UNLOCKALL2`, case variants) | 11,368 | freezes, practically for good (PC: may end in a crash) |
| `UNLOCKPAID`, `UNLOCKACCESSORIES`, `UNLOCKCAMOS` | 4,450-5,644 | freezes for minutes, again every 10 s |
| `UNLOCKPAIDACCESSORIES`, `UNLOCKPAIDCAMOS` | 2,704-2,960 | freezes, shorter |
| `UNLOCKSIGNATURES` | 1,549 | likely stalls for seconds, every 10 s |
| `UNLOCKGEARSLOTS`, `UNLOCKSKINS`, `UNLOCKWEAPONS`, `UNLOCKMERCS`, `UNLOCKUNRELEASED` | 6-150 | no freeze |

An unclaimed big message stays in the profile (saved with it) for 7 days, so after one big code **every** later
inbox visit froze, even after a small code: "the code I just redeemed" was not always the one to blame. WR2's 180 s
freeze at 19:01 (UNLOCKCAMOS and UNLOCKPAIDCAMOS on top of an unclaimed UNLOCKPAID, 12,798 rewards) is this.

**Direct grant (the owner's choice).** Every `UNLOCK*` code (the built-in ones, numbered repeats, any letter case, and
own codes whose name starts with `UNLOCK`) is now delivered through the inventory ledger, like `"unlockAll": true`
(`UnlockGranter.GrantKeys`, [protocol/unlocks.md](protocol/unlocks.md) "Unlock codes"): a backup of the profile
first (reason `unlockcode`), the agents alone in the first batch, then the rest in batches of `unlocks.batchSize`
(400) with a `set_profile` alert each, `unlocks.batchDelaySeconds` (10) apart. The redeem answer is an empty list.
What the player sees:

* the game says the code was redeemed, at once;
* **one empty "Coupon" message** in the inbox: nothing to claim, it goes after 7 days;
* the items arrive in batches with a rewards popup each: about 30 popups over a few minutes for `UNLOCKALL`; stay in
  the menus until they stop. A code not finished when the game closes carries on after the next start
  (`<data>/unlocks/codes.json`);
* a repeat (`UNLOCKALL2`, or `UNLOCKCAMOS` after `UNLOCKALL`) writes only keys the ledger lacks, so usually nothing; the
  duplicate compensation the old inbox claim paid for owned agents is gone. Items owned from play, crates, the store or
  an old inbox claim are not in the ledger and count as new once (the game pays its usual duplicate gear for an agent);
* in LAN mode (a guest's code would arrive on this device's menu server) and when the server cannot tell whose profile
  it is, the code is refused: the game says it does not exist, nothing changes, and `server.log` says why.

`server.log`: `unlock code <CODE>: granting <n> of <m> unlock keys to <account> ...` and `... done, <n> keys written in
<b> batch(es) (<k> already in the inventory ledger)`. A code that is **not** a ledger code still goes to the inbox
as one message and may hold at most 300 rewards: a bigger one is refused with a WARN line ("would freeze the game's
inbox"). The settings page (Settings › Unlocks & codes) says the codes arrive in batches, not through the inbox, and
its code list warns about an own inbox code above 300 rewards and about a ledger code with rewards the ledger cannot
give (quantity other than 1); the page's `GET /_mcvs/api/v1/codes` carries each code's delivery and reward count. Details:
[ECONOMY.md](ECONOMY.md), [protocol/content.md](protocol/content.md) "Coupons".

**The `inbox` patch (Game.dll, Android 1.17.32 and PC 1.17.30, default on both).** It bounds the inbox's cost
whatever a profile holds, so it also **rescues profiles that already hold a giant message** from build 16 or earlier
(and any other big message):

* the inbox list shows at most the **first 30 rewards** of a message, plus every Gear reward (the game's
  "gear inventory full" warning looks for them); the rewards past 30 are never built. `GetObject` adds
  `RewardsTotal` (the message's reward count);
* the claim popup lists the first 30, but **Claim still grants every reward** of the message and removes it
  (`ClaimRewardsForMessageRequest` is not touched);
* `RefreshUI` refreshes once per 10 s window instead of on every frame of every 10th second;
* each reward is built in a try/catch: one that throws is logged (`inbox reward <id> is left out of the inbox list`)
  and left out instead of ending the process;
* PC only: `KillSignatureRewardItem.IsRandom` gets the null check Android already has (an own coupon with a kill
  signature and no id).

On PC the boot line names it (`[boot] patches: … store yes, inbox yes`); on Android the server log's Debug line
`Game.dll: … 'inbox' patch present` and the settings page's Status show it (Android writes no `[boot] patches:` line).
The settings page's Status warns when the running Game.dll lacks it (a banner, "The game was patched without MCVS Offline's 'inbox' patch: opening the inbox freezes the
game while a big redeem-code message … is unclaimed", and `Game patches: missing: inbox`).
[PLAYER-SETUP.md](PLAYER-SETUP.md) §4, [design/pc-port.md](design/pc-port.md) §8.1.

**PC kit.** `inbox` is a witness of the kit now (`PcInstaller.Witnesses["inbox"]`, `Game.McvsInbox`; §3.9 is no
longer open): `verify` and `status` re-read it in `McvsOffline\bin\Game.dll` like `store`, and the contract test
holds the three copies equal. The expected WR3 values are re-recorded ([design/pc-port.md](design/pc-port.md) §13.1,
[PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7): `Game.dll` changed with the patch; EngineBridge, Gameloft.Engine,
Gameloft.Util with the server DLL; the config is build 16's (`3ebe99b3…f94c`); `serverBuild` is `17`.

**Review fixes (`2ce6ee4`, `a8742ab` and the docs after them).**

* The kit's `status` and `verify` call an install of an older build `installed, OLDER BUILD - OLDER BUILD (16; this
  kit installs build 17): run install to update it (your saves and settings stay)`, and `verify` fails on it (exit 1).
  Before, build 17's kit called a build-16 install `installed, current`: it records only build 16's patches, so the
  missing `inbox` had no witness to miss, and a build-16 server still sends the unlock codes to the inbox as one
  message (the freeze). The kit compares `install.json`'s `serverBuild` with `McvsVersion.Build` of the server DLL it
  carries (`PcInstaller.ServerBuildOf`, or `--server`'s); DAMAGED, STALE and NOT ACTIVE keep their state and get the
  same problem line ([design/pc-port.md](design/pc-port.md) §7.6). Tests: `PcOlderBuildTests`,
  `KitCommandTests.StatusAndVerifyCallAnInstallOfAnOlderBuildOlder`.
* The settings page's code list: a numbered repeat "gives only what an earlier code or unlockAll did not already give
  (items from play, crates, the store or an old coupon message count as new once)", instead of "only what is still
  missing" (the ledger does not know what an old inbox claim gave). This changed the server DLL, so the APK, the kit
  and every expected WR3 value were rebuilt and re-recorded.
* Docs: the checklist below gained step 3 (a code on items an old message gave) and PLAYER-SETUP-PC step 8a (WR2's
  old coupon messages on the PC); the per-code table says it is predicted; the boot line is PC only;
  [ARCHITECTURE.md](ARCHITECTURE.md) and [protocol/content.md](protocol/content.md)'s device checklist no longer
  describe the codes as one inbox message; the investigation is in the repo now,
  [research/inbox-freeze.md](research/inbox-freeze.md); PLAYER-SETUP-PC step 1 had kept build 16's kit hash.

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`, at `a8742ab`: **McvsOffline.Tests 1564/1564,
McvsOffline.Embed.Tests 924/924, McvsOffline.PcKit.Tests 63/63, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,613;
the first cut's run was 2,599, and its first Embed run found three tests the `inbox` branch had not updated for the
real APK, the note totals and P5's Android output, fixed in `80378cf`). `PcInstallerTests.RealFolderEndToEnd` ran
with `inbox` in the PC set: every recorded witness present, ILVerify findings equal to the stock files'. The
content-gen tests: 32/32. The PC end to end on Linux (§12.6) on a temp copy of the Steam files: `pc install`,
`verify`, `status` (`installed, current`, `activation: NOT VERIFIED` before a start), a second install with the same
bytes, `uninstall` restoring the exact listing; a build-16 install (the `c2b5076` patcher) upgraded by build 17's
`install` to exactly the bytes of §13.1 (before that, the build-17 kit's `status` says `installed, OLDER BUILD` and its
`verify` fails; the patcher CLI, which does not compare, says `installed, current`). The APK compared with the first
cut's: only the server DLL, the signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`,
`Gameloft.Util.dll` and `NicePlaySDK.dll` differ. Not checked: anything on a phone or on Windows; the timing of the
batches and popups in the real game.

### What to check on the phone and the PC (build 17)

Install build 17 over build 15 (no uninstall); the PC: `install` over build 16. Use a **copy** of a profile for the
code tests (settings page › Saves › Export first, or a fresh profile).

1. **UNLOCKALL on a profile copy.** Settings › Account › Redeem code `UNLOCKALL`: the game says the code was redeemed
   at once. Open the inbox: it opens **at once** and shows one empty "Coupon" message with nothing to claim. Stay in
   the menus: rewards popups arrive about every 10 s (about 30), then `server.log` says `unlock code UNLOCKALL: … done,
   … keys written in … batch(es)`. Afterwards the agents, camos, jerseys and signatures are owned (Agents screen,
   loadout, kill-signature screen). No `[watchdog] STALL` of more than a few seconds during the popups.
2. **A profile that already holds an old giant message** (one redeemed on build 16 or earlier and never claimed, for
   example the owner's stuck profile, or a save from before build 17 with an unclaimed `UNLOCKCAMOS`): open the inbox:
   it opens **within seconds**, the message shows 30 rewards; staying in the inbox does not freeze every 10 s. Press
   **Claim**: the popup lists 30, and afterwards **everything** of the message is owned (camos and jerseys of every
   agent); the message is gone. Repeat with UNLOCKALL's old message if one is at hand.
3. **A code on what step 2 claimed.** On the same profile copy, which now owns the old message's items from the
   inbox (not in the ledger): redeem `UNLOCKCAMOS2` (or `UNLOCKPAIDCAMOS` after an old `UNLOCKPAIDCAMOS`). The code
   writes those keys again and the game claims them again: the one path nobody has seen
   ([protocol/unlocks.md](protocol/unlocks.md), open items). Record the batches, the popups, any `[watchdog] STALL`,
   what the duplicate camos and jerseys turn into (nothing, a second copy, gear or currency) and the gear inventory
   (full?).
4. **Small codes.** `UNLOCKMERCS`, `UNLOCKSKINS` (fresh profile copy): redeemed, items arrive (ledger, a popup or
   two); a repeat (`UNLOCKMERCS2`) gives nothing new and no error. `MCVSOFFLINE` still opens the settings page.
5. **Settings page.** Settings › Unlocks & codes: the text says the codes arrive in batches, not in the inbox; an
   own inbox code with more than 300 rewards in `settings.json` `assets.coupons` shows its warning in the code list
   and is refused when redeemed (WARN "would freeze the game's inbox"). Status: no `inbox` warning with build 17; a
   Game.dll without the patch (an APK patched with `--patch` without `inbox`) shows the banner and `Game patches:
   missing: inbox`.
6. **LAN mode on**: redeem `UNLOCKSKINS`: the game says the code does not exist; `server.log` says why. Turn LAN off.
7. **PC (WR3)**: before `install`, the build-17 kit's `status` over the build-16 install says `installed, OLDER
   BUILD - OLDER BUILD (16; this kit installs build 17): run install …`; after it, PLAYER-SETUP-PC step 4's
   `[boot] patches:` line ends `store yes, inbox yes`; `verify` prints the values of
   [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7; steps 8a (WR2's old coupon messages: 30 shown, Claim gives all) and 8b
   as written there (one empty Coupon message, the batches with a popup each, the `done` line).
8. As always: boot to the menu, one Classic bot match, the shop, the page (Status, Settings, Saves › Save now).

## Build 16 (0.15.0, PC only, October 2026): the config that kept MCVS Offline from starting, and start diagnostics

### What build 16 contains

`McvsVersion.Build` is `16` on `wip/pc-port`. **PC only**: no server code changed for Android, so there is no new APK
(build 15's `mcvs-offline-1a70a5b.apk` stays current on the phone). The kit `McvsOffline.PcKit.exe` (win-x64, one file,
SHA-256 `06235ac9f0cf6339bb201ffb32b9c9b14fb3c98453d0a2604a16470c0c31ae41`) replaces build 15's for WR3.

**The regression (builds 14 and 15).** Build 14 added one `<qualifyAssembly partialName="X" fullName="X, Version=…,
Culture=neutral, PublicKeyToken=null" />` per redirected assembly to `ModernCombatVersus.exe.config` (§7.4; config
SHA-256 `fda12aef…c4b6`, unchanged in build 15). The owner installed build 14 on the PC and the game "fails to connect":
our server never started. Copying the files of `McvsOffline\bin` next to `ModernCombatVersus.exe` made it work. While a
`<codeBase>` applies, .NET never uses a copy next to the exe, so the copy can only have mattered if .NET was **not using
our config at all**: the stock `EngineBridge.dll` loaded, and none of our code ran (no server, no `bootstrap.log`). The
kit could not see this: with no `bootstrap.log`, `status` still said `installed, current`.

**Cause (H-A, confirmed on Windows by the owner).** The .NET Framework assembly loader (fusion) parses the whole
`<assemblyBinding>` section at once. In the only published fusion source (SSCLI 2.0), a `<qualifyAssembly>` whose
`fullName` has `PublicKeyToken=null` (every game assembly: none is strong-named) fails the parse with `E_UNEXPECTED`, and
the loader then throws away everything it parsed, the five `<codeBase>` entries included, and runs with no app policy.
Build 13's config (no `<qualifyAssembly>`) was proven on WR2: 4 of 5 assemblies came from `McvsOffline\bin`. The CLR 4
loader in `clr.dll` is not public, but the owner's A/B test on Windows settles it: with build 14's installed config,
deleting only the five `<qualifyAssembly>` lines (nothing else changed, the stock DLLs back after Steam › Verify) made
the server start. Which file `Game` itself bound from in that run was not reported, so the gameload claim below stays
open.

**The fix.** The config is back to build 13's codeBase-only shape, byte for byte the one WR2 ran (SHA-256
`3ebe99b3c93a9540cd7f7b03da55fc048a544501c17e8621457884eae456f94c`). `Game` no longer needs `<qualifyAssembly>`: the
`gameload` IL patch (Gameloft.Engine.dll, `GameAssemblyLoadPatch.cs`) inserts `McvsGameLoad.Qualify(name)` before the
engine's `new AssemblyName(name)`, so the engine's `Assembly.Load` for `Game` gets
`Game, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null`, a full reference, to which the config's `<codeBase>`
should apply as it does for the static references. That too is expected, not proven (gameload has never run with a
config in effect; WR3 step 4 settles it). An install over build 14 or 15 rewrites their config (checked on Linux: the
`feb1684` patcher's install, then build 16's `install` over it, gives exactly build 16's bytes, with no `<qualifyAssembly>`
line).

**New diagnostics** ([design/pc-port.md](design/pc-port.md) §7.6, §8.2; [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §4-5):

* **hook.txt marker**: our `EngineBridge.dll` (`hook-pc`) appends one line to `%TEMP%\McvsOffline\hook.txt` per start
  (mscorlib only, before it calls into the server DLL) and the exception if starting the server fails. So "our
  EngineBridge never ran" and "it ran, but the server did not start" can be told apart without the server DLL.
* **`status`/`verify` activation**: `NOT VERIFIED: no start of MCVS Offline since the install` until the first start;
  `NOT ACTIVE: the game started without MCVS Offline; Windows did not use …\ModernCombatVersus.exe.config` when the game
  wrote its own files (`dr0.bin`, `OF_PP.bin`, `GameVersion`) after the install with no start of ours; `NOT ACTIVE: MCVS
  Offline's EngineBridge ran at … but the server did not start: …` from the marker; a `hook:` line. While the game is
  running none of these is a NOT ACTIVE verdict.
* **A leftover build-14/15 config** is `DAMAGED: … has <qualifyAssembly> entries …: an old build-14/15 config: run
  install again` (`verify` exits 1); `install` replaces it.
* **The manual copy is recognised**: a game DLL with the same SHA-256 as its `McvsOffline\bin` copy is named
  (`… is MCVS Offline's copy from McvsOffline\bin (copied over the game's own file)`), with the advice "Steam > Verify
  integrity of game files restores them, then run install"; `install` and `uninstall` refuse until then, instead of
  calling it a Steam update.
* **Install output**: the end of `install` names the exe and the config Windows must read and says to start the game
  once and run `status`; a failed config write says the game will start WITHOUT MCVS Offline; the double-click menu
  shows `INSTALL FAILED`.

**The owner's manual copy** must be undone before installing build 16: Steam › Properties › Installed Files › Verify
integrity of game files (puts back the four game DLLs), delete the `McvsOffline.Server.dll` next to the exe, then
`install` ([PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §5).

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`: **McvsOffline.Tests 1551/1551, McvsOffline.Embed.Tests 897/897,
McvsOffline.PcKit.Tests 62/62, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,572). The PC end to end on Linux
(§12.6) on a temp copy of the Steam files: `pc install`, `verify`, `status` (`installed, current`, `activation: NOT
VERIFIED` before a start), a second install with the same bytes, `uninstall` restoring the exact listing, ILVerify as the
stock files; the build-15-then-16 upgrade above; WR2's first start as the last start gives `installed, NOT ACTIVE (Game
loaded from the game folder; …)`. The new expected `verify` values are in [design/pc-port.md](design/pc-port.md) §13.1
and [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7. Not checked here: anything that runs only on Windows. On the
owner's PC the build-14 config without its `<qualifyAssembly>` lines (the build-16 shape) started the server (H-A
confirmed); whether `Game` follows the codeBase (gameload) is not yet reported.

### What WR3 must check first

* **Step 4** of [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7: `McvsOffline\logs\bootstrap.log` exists after the first
  start, and its `[boot] assemblies:` lines name **all five** assemblies from `McvsOffline\bin`: EngineBridge,
  Gameloft.Engine, Gameloft.Util, McvsOffline.Server **and Game** (`Game …\McvsOffline\bin\Game.dll`); `[boot] patches:`
  every witness `yes` (`gameload yes`, `store yes`).
* `status` after closing the game: `installed, current` and `activation: active at the last start`. Any `NOT ACTIVE` or
  `NOT VERIFIED` after a start: stop, `collect`, send it (with `%TEMP%\McvsOffline\hook.txt`).
* H-A is already confirmed (the owner's A/B test above). If all five come from `McvsOffline\bin`, so is the gameload
  full-reference claim; if `Game` still comes from the game folder (`(GAME FOLDER)`, `store NO`), gameload does not
  qualify the load on Windows and needs another way (an `AssemblyResolve` handler or an in-place `Game.dll`).

## Build 15 (0.14.0, October 2026): rotating Special Events, an optional Practice tile, the match-mode doc corrections

### What build 15 contains

`1a70a5b` on `wip/pc-port` (`McvsVersion.Build` is `15`). APK: `mcvs-offline-1a70a5b.apk` (SHA-256 `424f7351…04d4`; default patch set, the same key as every
build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35, both ABIs, `isGame` and `appCategory`, zipalign OK); it
installs over build 14 as usual. Compared entry by entry with build 14 (`mcvs-offline-0b90763.apk`) it changes only
the server DLL, the signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`,
`Gameloft.Util.dll` and `NicePlaySDK.dll` ([design/pc-port.md](design/pc-port.md) §13.1). All of build 15 is in the server: no patch's code changed (only the `bottile` description text), and
the PC kit changes by its embedded server DLL (and that text).

**Special Events: the Battle menu's second box, generated offline** ([LIVEOPS.md](LIVEOPS.md) §8a). The Battle popup's
**Special Event** box is the game's Arena mode; it unlocks only while an `ArenaModeEvent` is in progress, and before
build 15 the server never served one, so the box was always locked. Live ops now generates them from the clock:

* **Rotation**: a new mode every window (`liveops.arenaHours`, default 24 h, on a grid from the daily reset hour, so
  by default a new mode every day with the daily missions). 22 rotating modes built from the data pack's Arena
  variants: Havoc, Override, Ambush, Grand Bounty, Bountiful, Blitz and Scorecharge in the four modes, Competitive
  (best of 3, no duplicate agents) in the four modes and with a random mode per map, and the four plain modes. Each
  mode once per cycle, never the same twice in a row; the rotation is a function of the window alone (nothing is
  stored). `tripleElixir` runs only when pinned.
* **Rewards**: a Special Event match is a public PvP match like Classic (trophies, division, Credits, VersusCoins, MVP,
  agent XP, daily and weekly objectives), and wins pay ×1.25 Credits and VersusCoins (×1.5 in the Competitive modes),
  within the daily caps ([ECONOMY.md](ECONOMY.md) §4). The bots fill it exactly as in Classic (`instantBots`); every
  event allows all 21 agents and plays on a random PvP map.
* **Pin**: `liveops.arenaRotation` set to a mode id (for example `competitiveWarzone`, or `tdm` with
  `liveops.arenaMap`) always runs that mode: a "pick your mode" bot match with full rewards. `off` shows no Special
  Event.
* **Settings** (page: Live ops): `Special Events` (`liveops.arenaEvents`, on), `Special Event mode`
  (`liveops.arenaRotation`, `rotate`), `Special Event length (hours)` (`liveops.arenaHours`, 24, 1–168), `Special
  Event map` (`liveops.arenaMap`, `Random`); applied at the next CRM fetch. Once the game has been handed a Special
  Event, switching them off keeps the current mode until the game restarts (the game never clears its Arena event, and
  a gap would leave the match without its parameters; the log says `Special Events are switched off, but the game
  already has one`).
* **Safety**: every Arena event passes `TleTemplateValidator` (the client's three traps: `img` mandatory, a non-empty
  agent list without "Any", no gap between windows); the CRM always lists the window in progress and the next one as a
  contiguous chain (three in a window's last 2 s), so the box switches to the next mode on its own timer. Hand-written
  Arena events in `content/social/events.json` get the same per-event checks and a log line where their chain ends.
  `GET /_mcvs/liveops` shows the current, next and upcoming modes.
* Checked through the real client's code (`LiveOpsArenaConformanceTests`: 14 days of events through `ArenaModeEvent`
  parsing, `GetArenaUIInfo` for the Battle popup's box, the TS's choice of the event for a room and the TS to GS
  hand-over), **not yet on a device**.

**The Practice tile (optional, off by default)**. The game has its own bot-match tile, "PRACTICE" (MCVS_Meta
`MainMenuElements` row 13), hidden in Gameloft's shipped data. The new setting **Practice tile in the main menu**
(`crm.practiceTile`, page: Settings › Gameplay, default off) adds two CRM cells that show it as the sixth and last
tile of the main menu; with the default `bottile` patch it starts the same bot-filled, full-reward match as Battle ›
Classic multiplayer, without the mode and group screens (without `bottile`: the game's free bot match, 5 Credits per
win). It applies at the next CRM fetch (after a match, or at the next start). The served documents go through the
real `StandardCrm.Data` in `PracticeTileConformanceTests`; where the tile sits and how it looks are **untested**. To
try it: turn it on on the page, play one match (or restart), look at the main menu; turn it off again if the menu
looks wrong.

**Doc corrections**. The docs said Battle had a visible "bot-match tile" and that the `bottile` patch drove it. In fact
the game shows no bot-match tile: the full-reward bot match is **Battle › Classic multiplayer** (7 bots at once with
`instantBots`), `bottile` only affects the hidden PRACTICE tile (so it changes nothing unless `crm.practiceTile` is
on), and "BOTMATCH" is only a `MenuMatchInfos` row with the confirm popup's text. Corrected in README, PLAYER-SETUP
(a new "Match modes" list), PLAYER-SETUP-PC (WR3 step 8 starts the bot match from Battle › Classic), ARCHITECTURE,
ECONOMY ("What each match mode pays": Classic, Special Event, tournaments, the Practice tile with its payout before and
after PvP activation), LIVEOPS (`ArenaModeEvent` needs no LocalAnubis change: it already copies the room kwargs),
PROTOCOL, the PC-port design and research notes, research 07 and verify-C4, and the `bottile` patch's description.
Tournaments are stated as they are: private matches, never filled with bots and without trophies or currency by the
game's design; they need other players (LAN is experimental). Not built, by decision: bots in tournaments.

**PC**: no PC-specific change. The kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256 `34131809abd25515bd0ff791f3ebc82f337d906e7598ca0c3d4176b3ae1baabb`) was republished
because its embedded server DLL changed; the expected `verify` values of WR3 ([design/pc-port.md](design/pc-port.md)
§13.1, [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7) were re-recorded: the server DLL and, with it, the four patched
DLLs' hashes and MVIDs changed; the config is build 14's, and `install.json` says `serverBuild` 15. WR3 runs with
this kit.

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`: **McvsOffline.Tests 1551/1551, McvsOffline.Embed.Tests 878/878,
McvsOffline.PcKit.Tests 59/59, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,550). The content-gen tests (`python3 -I tools/content-gen/test_content_gen.py`): 32/32.
The PC end to end on Linux (§12.6): `pc install` on a temp copy of the Steam files, `verify`, `status`, a second install with the same bytes, `uninstall` restoring every original SHA-256. Not checked: anything on a phone or on Windows.

### What to check on the phone (build 15)

Install build 15 over build 14 (no uninstall); the save and settings stay. Build 14's checks still apply.

1. **Special Event unlocked.** Battle › "Select game mode": the second box, **Special Event**, is unlocked and shows the
   mode's title and match type (e.g. "TEAM DEATHMATCH: HAVOC") and a countdown to its end. In `server.log` the TS's
   `GET events?event_ids=…` lists two `mcvs_arena_…` ids. The page's Live ops shows the four Special Event settings.
2. **A Special Event match.** Open the box: the lobby shows the rules text and the 21 agent icons; Start fills the
   room with 7 bots at once, as in Classic, and the match is the event's mode on a valid map. No GS exception about
   `_arenaParams` in the logs, no `[watchdog] STALL`, no `AndroidRuntime: FATAL EXCEPTION`.
3. **Its rewards.** The end screen pays trophies, Credits and VersusCoins; a win pays more than the same win in
   Classic (×1.25, ×1.5 in a Competitive mode, up to the daily cap); the daily and weekly objectives advance.
4. **The next window.** Set `Special Event length (hours)` to 1 on the page (or play across the daily reset): when the
   countdown ends the box switches to the next mode without a restart, and a match started after the change still
   plays. Put it back to 24.
5. **Pin.** Set `Special Event mode` to `competitiveWarzone`: after the next match (or a restart) the box shows it;
   the match has three rounds and no duplicate agents in a team. Put it back to `rotate`.
6. **Off.** Turn `Special Events` off while the game runs: the box stays usable (the log says `Special Events are
   switched off, but the game already has one`); after a restart it is locked. Turn it on again.
7. **Practice tile (optional).** Turn on **Practice tile in the main menu** (Settings › Gameplay), play one match or
   restart: does a PRACTICE tile appear in the main menu, where, and does it look right? Tap it, confirm: a bot match
   that pays like Classic. Turn the setting off: the tile is gone after the next match or start.
8. As always: boot to the menu, one Classic bot match, the shop, the page (Status, Settings, Saves › Save now).

## Build 14 (0.13.0, October 2026): the PC port's WR2 fixes, ready for the third Windows round

### What build 14 contains

`0b90763` on `wip/pc-port` (`McvsVersion.Build` is `14`). APK: `mcvs-offline-0b90763.apk` (default patch set, the same key as every
build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35, both ABIs, `isGame` and `appCategory`, zipalign OK); it
installs over build 13 as usual. Compared entry by entry with build 13 (`mcvs-offline-f158cb9.apk`) it changes only
the server DLL, the signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`, `Gameloft.Util.dll`
and `NicePlaySDK.dll` ([design/pc-port.md](design/pc-port.md) §13.1).

**PC (Steam): what WR2 showed.** The owner's second Windows round (2026-10-29, the build-13 preview kit, Windows build
26200, .NET 4.8.1) installed exactly the tested bytes, started the game 15 times to the main menu with our server,
played two matches with their rewards saved, and opened the settings page in the Steam overlay twice. But **the game
loaded its own `Game.dll` from the game folder in every start**: the engine loads `Game` by its bare name, and such a
load ignores the `<codeBase>` redirect in `ModernCombatVersus.exe.config`. The other four redirected assemblies were
ours. So every fix that lives in `Game.dll` was missing: the inbox crashed twice after unlock codes (a stock-game bug
our `store` patch fixes), the bot match ran the game's old offline mode instead of our in-process server, Settings ›
Account had no "MCVS Offline" button, and long game-thread freezes of 60-180 s followed the big unlock codes (most likely
the stock code without our `signatures` fix). A third crash was a native access violation in the engine during the
unlock-all grant at the in-game High graphics; its cause is unknown, because no crash dump was kept. The kit still said
"installed, current", and our crash reporter wrote nothing for the three crashes. Settled by WR2: http.sys works for a
normal user (no extra server mode needed), the quicklaunch continuations run on the game thread, the memory rule keeps
Physics, the game log bridge attaches, and there is no tracker traffic with the defaults
([design/pc-port.md](design/pc-port.md) §13.0 and §14 have the step-by-step results and the open questions).

**PC: the fixes in build 14** ([design/pc-port.md](design/pc-port.md)):

* **`Game.dll` is ours** (WR2 F1): the new mandatory PC patch `gameload` (Gameloft.Engine.dll, fingerprint-guarded,
  §8.9) makes the engine load `Game` by its full name, which does follow the redirect; the config also gets one
  `<qualifyAssembly>` per redirected assembly (§7.4; build 16 removes them again: most likely they made .NET ignore the
  whole config, so the game ran without MCVS Offline). `[boot] patches:` reports `gameload`.
* **"installed, NOT ACTIVE"** (F2): a start that loaded a redirected assembly from outside `McvsOffline\bin`, or ran
  without the witness of an applied patch, is an error: a `[boot] ERROR` line, `install: installed, NOT ACTIVE (…)` in
  the `[status]` line, a red banner on the settings page, and the kit's `status` and `verify` read the last start's
  boot lines (`activation:`), §7.6.
* **Crash capture on the game thread** (F3): the game's exe replaces the crash handler without chaining, so the host
  now installs a native top-level filter over it (compiled ahead while the process is healthy, no allocation in the
  report): `logs\crash-<time>-native.txt` with the code, the address and module, the thread and the game's last Fatal
  line, then the game's own filter runs as before. The game's Fatal lines before a rethrow into native code become one
  `exception-*.txt` headed `PROBABLY FATAL`. The pid is in the start and STALL lines (§6.4).
* **Freeze and crash dumps** (F4): the kit's `watch` follows `bootstrap.log` and takes one full dump of the game per
  STALL of 60 s or more (at most 3 per run, 6 in `%LOCALAPPDATA%\McvsOffline\dumps`, only with 5 GB free); `collect`
  lists these and Windows' LocalDumps with path and size and never zips them. The player guide has the one-time WER
  LocalDumps setup ([PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §6).
* **game.log** (F5, F6): on PC the game enables every log level itself, so `game.log` was 4 MB of online chatter; it now
  keeps Fatal plus `gameLog.levels`. Lines carry UTC ISO times, and the game's own access tokens are redacted.
* **Graphics** (F7): the `[boot] graphics:` and `[status]` lines read the in-game Graphics options (`Performance`,
  render scale, FPS, Vsync, full screen) from the game's `GamePreferencesComponent`, not the Android key; the PC help
  texts of `graphics.profile` and `graphics.fullProfile` say what they do there; the player guide points to the in-game
  menu and says High costs memory.
* **The kit's capture** (F9): Windows events with UTC times and in the ANSI code page (no more `Informaþ§es`), each
  event parsed on its own; the debug-output capture in the ANSI code page; `MyLocalStorage` files listed; `probe` lists
  the GPU adapters, displays, physical memory and the firewall rules for the game; the kit's own SHA-256 in
  `summary.txt` and every log header; `GameVersion` and `core.dmp` counted as the game's own files (`core.dmp` with size
  and time, never zipped); process memory in every `[status]` line.
* **Smaller** (F8, F10, F11): the settings page's first 401 is no longer a boot milestone, an overlay tab from an
  earlier start says so, `/favicon.ico` answers 204, and `DataCenter` is a managed `args.txt` key.
* **Memory** (not changed in build 14): WR2 peaked at 84 % of the 2 GB address space with three Worlds during a stall.
  The recommendation, if WR3 confirms the pressure, is an opt-in LAA-flagged copy of the exe in `McvsOffline\bin`
  started by a Steam launch option ([design/pc-port.md](design/pc-port.md) §17).

The kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256 `0aa37f249bb57661e49d50af50596e2765052a2f37390e23073156a9d7f6a7be`) and the
owner's guide for **WR3**: [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) (design §13). The expected `verify` values were
re-recorded for build 14 (the config and all five DLLs changed). WR3 repeats the steps WR2 could not reach with
`Game.dll` active, and does the untested ones (the page's actions, a bot match from Battle › Classic multiplayer, minimise and fullscreen, Steam
achievements, Restart, uninstall).

**Android: the shared changes.** Android's behaviour changes only where the code is shared, all small:

* Access tokens (`mcvs` + 8 hex + `.` + 32 hex) are redacted anywhere in a log line, in every log (server.log,
  game.log, the share text). The 401 diagnosis line shows the token redacted too.
* `game.log` lines carry UTC ISO times (`2026-10-28T17:53:25.781Z`) instead of the local `HH:mm:ss.fff`; the page's log
  view reads both forms and shows local time. Android's `game.log` still keeps every entry the game logs.
* The settings page: a tab whose ticket was refused (a used ticket without its cookie) shows "This tab is from an earlier
  start of the game: close it and open the page from the game again"; the pages carry an empty icon, and
  `/favicon.ico` answers 204 (logged at DEBUG) instead of an unknown endpoint.
* The boot trace no longer records the page's routes (its first 401 by design) as the last milestone.
* `DataCenter` is a managed `args.txt` key: with the end marker deleted by hand, the line no longer survives as a player
  line.
* The admin status payload is unchanged on Android (the new `client` object appears only while the PC host reports NOT
  ACTIVE).

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`: **McvsOffline.Tests 1521/1521, McvsOffline.Embed.Tests 878/878,
McvsOffline.PcKit.Tests 59/59, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,520). The PC end to end on Linux (§12.6): `pc install` on a
temp copy of the Steam files, `verify`, `status`, a second install with the same bytes, `uninstall` restoring the exact
listing, ILVerify as the stock files (§13.1). Not checked: anything that runs only on Windows (the native crash filter
through a real crash, the kit's dumps, the Windows event capture end to end) or only on a phone.

### What to check

* **PC: WR3**, the checklist in [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) §7. First of all step 4: `[boot] assemblies:`
  with `Game …\McvsOffline\bin\Game.dll`, `gameload yes`, `store yes`, and `status` saying `activation: active at the
  last start`.
* **Phone**: build 13's checks still apply (Game Mode flags, the Account menu, log cleanup; "What to check on the phone
  (build 13)" below). For build 14 also: in `McvsOffline/logs/game.log` the lines start with UTC ISO times; no
  `mcvs<8 hex>.<32 hex>` token appears unredacted in any log; the page's Logs view still shows `game.log` lines with
  their times.

## Build 13 (0.12.0, October 2026): Game Mode flags, a two-button Account menu, log cleanup; the PC port ready for WR2

### What build 13 contains

`f158cb9` on `wip/pc-port` (`McvsVersion.Build` is `13`). APK: `mcvs-offline-f158cb9.apk` (default patch set, the
same key as every build: certificate SHA-256 `fc0db84e…7d16`, targetSdk 35, both ABIs, zipalign OK); it installs over
build 12 as usual. Compared entry by entry with build 12 it changes only `AndroidManifest.xml` (the two `game`
attributes), the server DLL, the signature files and the 16 MVID bytes of `Game.dll`, `Gameloft.Engine.dll`,
`Gameloft.Util.dll` and `NicePlaySDK.dll` ([design/pc-port.md](design/pc-port.md) §13.1).

**Android**

* **The 'game' manifest flags** (new default patch `game`, [design/pc-port.md](design/pc-port.md) §10,
  [PLAYER-SETUP.md](PLAYER-SETUP.md) §4 and §6): `<application>` gets `android:isGame="true"` and
  `android:appCategory="game"`, so Android's Game Mode (Android 12+) and the phone maker's game tools can treat MCVS as
  a game. Samsung's Gaming Hub and Game Booster go mostly by their own package list, so the APK can only help; adding
  the game by hand (Gaming Hub › My games › Add game) always works. Side effects, all from Android: GameManager reports a
  mode, the chip may get a game power hint while the game is in front, and a phone may cap the screen at 60 Hz for it
  (the game runs at 30 fps). Nothing in the game reads the flags.
* **Settings › Account shows only Redeem code and MCVS Offline**, side by side in the middle of the screen (patch
  `adminpage`; `hosts/embedded/Admin/AccountMenuLayout.cs`). Facebook, Google Play Games and Restore (the in-app purchase
  restore) are hidden, since none of them can work offline. The setting `admin.accountMenu.hideDeadButtons` (Settings ›
  Unlocks & codes, on by default) brings them back at the next opening of the menu. Every opening writes one
  `[admin] account menu:` line in `server.log`: `2 buttons centred (vpX=…, vpW=…, x0=…, x1=…)`, or `not centred (<why>)`
  when the buttons stay where the game puts them ([PLAYER-SETUP.md](PLAYER-SETUP.md) §7).
* **Log cleanup at every start** (`hosts/embedded/Diagnostics/LogRetention.cs`, [design/settings-page.md](design/settings-page.md)
  §7.7, [PLAYER-SETUP.md](PLAYER-SETUP.md) §6 and §8): each start begins new `bootstrap.log`, `server.log`, `game.log` and
  `unknown-endpoints.jsonl` files (the previous start's are usually the `.1` files), records itself in
  `logs/starts.txt`, and the thread `mcvs-log-retention` deletes the log, crash, exception, thread-dump and exit files
  of older starts in `McvsOffline/logs/` (at most 5 s, the rest at the next start). The Downloads/MCVS-Offline copies
  follow the same starts. Setting `logging.keepStarts` (Settings › Diagnostics, 0–10, default 1: this start and the
  previous one; applies at the next start). Saves, settings and the logs zips are never deleted. Log lines: one
  `[logs]` line in `bootstrap.log`, e.g. `keeping this start and 1 previous (since 2026-10-28T19:02:11Z): deleted 23
  files, 41.6 MB (server.log.2-5, game.log.1, crash 1, exit 2; fallback 3)` (WARN when a file could not be deleted; on
  the first starts of build 13, before enough starts are recorded, `…: only 0 starts recorded so far, nothing deleted
  this time`), and `[mirror] keeping 2 starts:
  deleted N copies (… MB)` for Downloads. The share text's "previous start" section now reads the previous start's
  files.
* **CRM inbox**: our MCVS Offline item comes first among the newsfeed items of its asset key (items without an asset
  share the key ""), so an overlay item cannot give it its dates.

**PC (Steam)**

* The port is **ready for the second Windows round (WR2)**: the kit `McvsOffline.PcKit.exe` (win-x64, one file, SHA-256
  `c608fd1903b83763657646482a0c7aee6ec8282e10f63aa237dcb753b2e8715d`) and the owner's guide with the checklist and the
  expected `verify` values, [PLAYER-SETUP-PC.md](PLAYER-SETUP-PC.md) (design: [design/pc-port.md](design/pc-port.md)
  §13). The values were re-recorded for build 13 (the server DLL changed); `ModernCombatVersus.exe.config` is unchanged.
* New in build 13: `install --port n` also sets `"port"` in `McvsOffline\settings.json` (the port the server listens
  on), and without `--port` the installer keeps the port already there; the installer retries a `.mcvs-tmp` rename on a
  file a virus scanner briefly holds; the log cleanup works the same way in `McvsOffline\logs` and
  `%TEMP%\McvsOffline\logs`. The Account menu setting is not on the PC's settings page (the Steam build has no
  Facebook, Google or Restore button).

**Checked**: `McvsOffline.sln` (Release), the Android embedded DLL against the APK's assemblies and the PC DLL with
`Gameloft.Logs`; all four test projects with `MCVS_REFS`, `MCVS_PC_REFS`, `MCVS_APK`, `MCVS_DATAPACK`,
`MCVS_BUILD_TOOLS`, `MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_PC=1`, `MCVS_REQUIRE_PC_E2E=1`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_BUILD_TOOLS=1` and `MCVS_REQUIRE_NODE=1`: **McvsOffline.Tests 1501/1501, McvsOffline.Embed.Tests 827/827,
McvsOffline.PcKit.Tests 40/40, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (2,430). Not checked: the JNI and
MediaStore side of the log cleanup (`ExitReasons`, the Downloads copies) and the menu layout run only on a phone.

### What to check on the phone (build 13)

1. **Before installing**, with a PC: `adb shell cmd game list-modes com.gameloft.android.ANMP.GloftMVHM` on build 12.
   Android 16 prints `Package com.gameloft.android.ANMP.GloftMVHM is not of game type, …` (Android 12–15: `current
   mode: unsupported, available game modes: []`).
2. Install build 13 over build 12 (no uninstall); the save and settings stay. Run the same command again: expected
   `current mode: standard, available game modes: [standard,custom]`; `adb shell dumpsys game` lists the game.
3. Settings › Storage (or Settings › Apps › MCVS › Storage): is the game counted under **Games** instead of **Apps**?
   (Only on Settings that follow Android's own; One UI may not show it.) Gaming Hub › My games: is MCVS listed without
   adding it? Does the Game Booster panel appear in a match?
4. Settings › Account: only **Redeem code** and **MCVS Offline**, side by side in the middle; both work. In `server.log`:
   `[admin] account menu: 2 buttons centred (…)` once per opening. Then turn off **Only Redeem code and MCVS Offline in
   Settings › Account** on the page, reopen Settings › Account: the game's own buttons are back (stacked on the left);
   turn it on again.
5. Logs: after three starts of build 13, `McvsOffline/logs/` (Files app or `adb shell ls`) holds only the last two starts' files;
   `bootstrap.log` has one `[logs] keeping this start and 1 previous …` line and no WARN after it; Downloads/MCVS-Offline
   holds the copies of two starts (`[mirror] keeping 2 starts: …`). Set `logging.keepStarts` to 0, restart twice: only
   the current start remains. Put it back to 1. The saves, `settings.json` and any saved `mcvs-logs-*.zip` are untouched.
6. The inbox: the MCVS Offline message is still there and its button opens the page (where it sits in the list was
   not checked in a running game).
7. As always: boot to the menu, one bot match, the shop, the page (Status, Settings, Saves › Save now) and the
   graphics profile; no `AndroidRuntime: FATAL EXCEPTION` and no `[watchdog] STALL` in the log.

## Build 12 (0.11.0) and device test 9 (October 2026): ASTC HD textures and graphics profiles work

### What build 12 contains

`7f24f82` (`McvsVersion.Build` is `12`) adds to build 11:

* **The HD installer writes only in folders it owns** (`wip/hd-writable`; see "Build 11 device test" below).
* **The ASTC HD data pack** (`tools/hd-textures astc-pack`, [design/hd-textures.md](design/hd-textures.md) §6,
  [INSTALL-OFFLINE.md](INSTALL-OFFLINE.md), "The ASTC HD data pack"): Gameloft's whole 1.17.32 ASTC `files/` tree in
  which 2,215 textures are the PC textures re-encoded to ASTC at the PC resolution, in 8 parts below 380 MiB, with its
  own installer index (`McvsOffline/install/pack.info`) and `McvsOffline/install/replaced.tsv` (the replaced files with
  Gameloft's size and CRC32 of each).
* **No Clear storage with build 12**: `InstallerData` recognises the pack by `replaced.tsv` and, when the installer still
  holds the index of the data that was there before (the ETC pack), switches it to the pushed saved index (`installer
  data: index switched to the saved index (ASTC with 2215 replaced files, ...)`). The switch now runs before the
  damaged-list recheck, and a `damaged.txt` left by the old data is removed, since it says nothing about the new data.
  Build 11 and older keep the old ETC index, so with them the pack needs Clear storage and the profile pushed back.
* **ASTC pack fixes**: originals whose size is not a power of two ("stretched", five in the ASTC pack) are compared with
  the PC texture at a reduced size, so the 200x200 3D-menu emblem `Data/d/1a57284.f` is replaced too (2,215 files; the
  first parts of 2026-10-28 replaced 2,214). The `README.txt` of the last part has a step that puts the profile back
  after Clear storage on build 11 and older; the ETC `files/` for going back are kept on the computer, not moved aside
  on the phone, where Clear storage would delete them.

**Checked**: `AstcPackTests` (the stretched originals; `TheReadmeStepsInstallThePackAndKeepTheProfile` runs the
`README.txt` command lines on a stand-in for the phone, for an APK after build 11 and for build 11 with Clear
storage); `TheRealPackIsACompleteAstcInstallForTheHost` on the rebuilt parts (15,747 files, 2,215 replaced, a fresh install and a
switch from the ETC index, every CRC). No full `scripts/build.sh` count was recorded for build 12; the last one is under
"Build 11 device test".

### What the owner saw (device test 9)

Owner's Galaxy S22 (Android 16), October 2026. No logs were sent; the results are the owner's report.

* **Install**: builds 10, 11 and 12 (targetSdk 35) installed and played fine.
* **ASTC HD data pack**: works. The game "looks crazy good" and runs "at the same framerate as before, zero performance
  loss". Which parts were installed (the first parts of 2026-10-28 with 2,214 replaced files, or the rebuilt parts with
  2,215) was not reported.
* **Graphics profiles**: work.

### What stays open

* The Cosmetic crate (starts on 2026-11-09).
* The ETC HD packs (`McvsOffline/hd/mcvs-hd-*.zip`) on a phone: the S22 runs the ASTC pack now ("What to check on the
  phone (build 11)").
* From build 10: the Restart question (does the game come back by itself on Android 13+?), the page layout at target 35
  with both navigation modes, the notification prompt, reminders, the share sheet, the logcat greps and the
  data-download notification ("What to check on the phone (build 10)", items 3-5 and 8-11).
* The logcat checks of build-10 items 1 and 6, which need a log: no `AndroidRuntime: FATAL EXCEPTION` in the first hour
  after the install; the `[boot] graphics:` line for each profile, no `[watchdog] STALL` and a bot match with
  `graphics.fullProfile` at `ultra`.
* The PC port and the Android 'game' manifest flags (Game Mode and Samsung's Game Booster): in build 13 ("Build 13").

## Build 11 (0.10.0) device test: the HD installer could not write in `McvsOffline/hd/` (fixed on `wip/hd-writable`)

Owner's Galaxy S22 (Android 16, build 11, targetSdk 35), first start with a pack in `McvsOffline/hd/`:

```
W McvsOffline: [hd] hd: cannot back up Data/9/705cf.f to .../files/McvsOffline/hd/backup/Data/9/705cf.f
  System.UnauthorizedAccessException: Access to the path '.../files/McvsOffline/hd/backup/Data/9' is denied. ---> System.IO.IOException: Permission denied
I McvsOffline: [boot] +0.204 s hd: none installed; 906 files at the next start; 1 failed (see the log)
```

**Cause**: the owner made `McvsOffline/hd/` with adb (Shizuku). On Android 11+ a folder under `Android/data/<package>/`
made by another tool belongs to that uid (`shell`, `media`): the app reads the pack in it but cannot create anything
inside. `McvsOffline/` and `Data/` were made by the app and are writable. Nothing in `Data/` had changed (the backup is
the first step), so the phone was left as it was.

**Fix** ([design/hd-install.md](design/hd-install.md), "Where the installer writes"; `hosts/embedded/Hd/HdPlaces.cs`):

* `McvsOffline/hd/` is a read-only drop folder: the installer never creates, writes, renames or deletes anything in it.
* `installed.json`, the backups and `imported.txt` go to `McvsOffline/hd-install/`, made by the app; when it does not take
  a probe file, `getFilesDir()/McvsOffline/hd-install/` (logged as a warning; Status adds "backups in the app's internal
  storage"). The folder with the current `installed.json` is used first; when both hold one, `imported.txt` tells the
  newer state from the stale copy `McvsOffline/hd-install` keeps while it cannot be written.
* Before anything is removed or installed, our folder, `Data/` and every `Data/<h>/` to be touched take a probe file; when
  one does not, nothing in `Data/` changes and Status and `[boot] hd:` give one reason, e.g. `none installed; cannot write
  McvsOffline/hd-install: permission denied (nor the app's internal storage: permission denied); nothing changed`. The
  installer's index, our saved copy and the journal are still made to match `Data/` (also after `InstallerData` replaced
  the index at that start).
* Build 11's `McvsOffline/hd/installed.json` (on phones where the app made `hd/` itself) is taken over once (checked,
  copied byte for byte, noted in `imported.txt`); its backups are used where they are for removal and are never
  deleted; once nothing is installed Status says they may be deleted. A state of another place beside ours is taken
  over when it is newer (it took ours over), else merged into ours (no record is dropped); the other `hd-install`
  folder's taken-over state and backups are deleted once nothing is installed.
* Every guarantee stays: originals checked, atomic writes, index/journal consistent with `Data/` after every start, a
  start cut short completed by the next, removal byte-identical (from our backups or the old ones).

**Checked**: `HdInstallerTests`: every start of every test now runs with `McvsOffline/hd/` read only through a fake
(`HdInstallerOptions.WriteDenied`, called before every create/write/rename/delete; the tests run as root, where chmod
denies nothing) and fails on any write attempt there (with the old folder layout two tests fail); new: the device case
(install, removal, drop folder byte-identical), the folder mode 0555 on disk without the fake, `hd-install` not
writable (internal storage used, kept while it holds the state, removal byte-identical, the next install back in
`hd-install`), nothing writable (the exact Status line; `Data/`, index and journal unchanged, no folder created),
`Data/8` not writable (nothing installed; with HD files installed, removal changes nothing and the files stay
consistent), build 11's state taken over with `hd-install` writable and not (no new writes, removal byte-identical from
the old backups, index and journal pristine, not taken again, reinstall backs up into our folder), an unreadable old
state not taken over and nothing changed until it can be read; review fixes: `hd-install` denied for one start and
writable again (the newer state in internal storage stays in use, removal puts all 5 originals back, no "may be deleted"
for our own folders, the stale copy and its backups cleaned up), two unrelated states merged (removal puts every
original back), `Data/8` denied right after `InstallerData` restored Gameloft's index from `files/pack.info` (the index
still matches the HD file; the installer accepts it). The `scripts/build.sh` steps with the same environment as
below: **McvsOffline.Tests 1345/1345, McvsOffline.Embed.Tests 506/506, McvsOffline.PcSpike.Tests 62/62, 0 skipped**.

**On the phone**: no new step: with the pack in `McvsOffline/hd/` (made with adb as before) the next start installs
(`[boot] hd: <name>, N files installed ...`); `McvsOffline/hd-install/` appears next to it.

## Build 11 (plan, 0.10.0): HD textures from the Steam version

Branches: `feat/hd-install` (the phone side, this section) and `wf/hd-converter` (`tools/hd-textures`: the PC side that
converts the Steam textures into an HD pack). Their contract is the converter's
[design/hd-textures.md](design/hd-textures.md) (the pack, its manifest, the rules), identical on both branches; the
installer's side is [design/hd-install.md](design/hd-install.md). Owner's decisions after the build-10 probe: route A (replace the files in
`Data/`); ETC1 for the ETC pack the S22 runs (not ASTC); scope = map surfaces, lightmaps (all of a level at once),
third-person characters, grenades and equipment (research/pc-textures.md §7 tiers 1 and 2, about 1,750 files); the zip
mount of route B removed entirely.

### What is new (phone side)

* **The zip mount is gone**: `hosts/embedded/Hd/HdTextures.cs` and `EngineFiles.cs`, the `[boot] hd textures:` probe
  lines, `hd.mount`, GraphicsHooks' first-engine hook and their tests. Patch `graphics` is unchanged.
* **HD pack installer** (`hosts/embedded/Hd/HdInstaller.cs`, [design/hd-install.md](design/hd-install.md); the pack as
  the converter writes it, [design/hd-textures.md](design/hd-textures.md)): `McvsOffline/hd/mcvs-hd-*.zip` (stored
  entries `Data/<h>/<rest>.f` plus `mcvs-hd.json`, format 1, with each file's original and replacement size and CRC32) is installed at start-up, before the Java
  installer runs: originals checked and backed up to `McvsOffline/hd-install/backup/` (`McvsOffline/hd/` is only read;
  see the device test above), `installed.json` written before any file
  changes, each new file written beside the original and renamed over it, then the installer's `pack.info`, the saved
  copy and the journal of split pieces rewritten for those files, so the installer's size check passes at every start
  **without `SKIP_VALIDATION`**. At most 8 s per start, installing or removing (a level's lightmaps always together); the
  rest at the next start.
  An index reset (reinstall, `gl_ver`, CDN re-sync, no index at all) is repaired at the next start; with no usable index
  the originals go back until there is one (INSTALL-OFFLINE.md, "HD textures in `Data/`").
* **Settings and status**: `hd.enabled` (default true) now means "install the pack" and false removes it at the next
  start; Actions › **Remove HD textures** turns it off and offers the restart; Status › Game host › HD textures shows the
  pack, files and size; the start-up log has one `[boot] hd: ...` line.

### Checked (feat/hd-install)

`HdInstallerTests` (synthetic data pack and index in Gameloft's form, the host's order Prepare → InstallerData → Apply):
install with the installer's checks (sizes, journal, every CRC) passing; second start writes nothing; removal gives
byte-identical originals, index, saved copy and journal; a crash at five points of an install and one of a removal,
each completed by the next start; the 8 s budget over four starts, consistent after each, for installing, removing
(a level's lightmaps never mixed), a new pack (removals first) and putting originals back without an index; reinstall, `gl_ver` mismatch,
no index anywhere (rebuilt with the HD sizes, the pack recognised by the original sizes), Gameloft's index over an
installed pack, no usable index (originals back, pack back with the index); originals that do not match, a lightmap
group with one bad file, broken manifests (also the installer's first-draft schema), unsafe paths; packs in the
converter's exact shape (aligned entries, every manifest field of design/hd-textures.md §3). With the converter in the
tree (`MCVS_HD_CONVERTER`, defined when `tools/hd-textures/PackBuilder.cs` exists) a pack written by its `PackBuilder` is
installed and removed; checked on a scratch merge with `wf/hd-converter` (87/87 HD tests), and a real
`mcvs-hd-equipment.zip` (33 files) the converter built from the PC install and the ETC pack installed on the real ETC
`pack.info` (`Gameloft index in place (ETC, 15747 files, 16218 entries)`, every index CRC that of the HD bytes) and
removed to the original bytes and index. On the real ETC `pack.info` (`MCVS_DATAPACK`): written back
byte for byte (it has an empty `.\` section), two real files (the probe texture and a split file) swapped and restored to
Gameloft's exact bytes, a pack labelled ASTC refused. page-smoke: the Remove action. The `scripts/build.sh` steps with `MCVS_REFS`, `MCVS_REQUIRE_EMBEDDED=1`,
`MCVS_REQUIRE_REAL_CLIENT=1`, `MCVS_REQUIRE_NODE=1`, `MCVS_REQUIRE_PC=1` and `MCVS_DATAPACK` (ETC): **McvsOffline.Tests
1345/1345, McvsOffline.Embed.Tests 442/442, McvsOffline.PcSpike.Tests 62/62, 0 skipped**.

### What to check on the phone (build 11)

Needs an HD pack from `tools/hd-textures` (the converter branch) for the ETC pack. Keep
`adb logcat -s McvsOffline mono mono-stdout AndroidRuntime > b11.txt` running.

**Device test 9 (build 12):** the S22 moved to the ASTC HD data pack instead of an ETC HD pack, and the HD textures are
confirmed with it: item 3 as a whole (the owner: the game "looks crazy good") and the frame rate of item 5 (the same as
before; no heat or `meminfo` figures were sent). The ASTC install steps (INSTALL-OFFLINE.md) take the place of item 1.
Items 2, 4, 6 and 7 are for an ETC HD pack and were not run.

1. **Undo the build-10 probe first.** The 13 recoloured probe files are still in `Data/` and `qaTestingConfigs.txt` still
   says `SKIP_VALIDATION=1`. With `SKIP_VALIDATION` gone the installer would delete those 13 files (their size is not the
   index's) and try Gameloft's CDN. Game closed: push the 13 originals back (the same `Data/<h>/<rest>.f` paths from
   the PC copy of the ETC pack, which is byte-identical to the phone's), then
   `adb shell rm /sdcard/Android/data/com.gameloft.android.ANMP.GloftMVHM/files/qaTestingConfigs.txt`. Start once: the
   game must start without downloading anything (`[boot] installer data: Gameloft index in place ...`).
2. **Install**: game closed, `adb push mcvs-hd-<name>.zip .../files/McvsOffline/hd/`. Start: `[boot] hd: <name>, N files
   installed (...); N written now` and, for a large pack, "M files at the next start"; restart until that part is gone.
   Note how long each of these starts takes to reach the menu.
3. **In a match**: Port (the probe's map) and two others: surfaces, characters, grenades sharper; lightmaps of a level
   all HD or all not; no black or magenta surfaces, no missing textures. Screenshots next to build 10's.
4. **No validation trouble**: close and start again twice: `[boot] hd: ... installed (...)` without "written now", no
   download screen, no `[installer]` line about downloading, with Wi-Fi and mobile data off.
5. **Memory and heat** (research §6, WP4): a 10-minute bot match at `graphics.profile` auto and at high; frame rate,
   heat, `adb shell dumpsys meminfo com.gameloft.android.ANMP.GloftMVHM` during the match.
6. **Remove**: Actions › Remove HD textures, restart: `[boot] hd: off (settings hd.enabled false); N originals put back`,
   textures as before, no download. Turn HD textures on again, restart: installed again from the pack.
7. **A backup** of the whole `files/` folder now includes `McvsOffline/hd/` (the pack) and `McvsOffline/hd-install/` (the
   originals); restoring it on a
   reinstall gives the HD textures back without reinstalling them (`installer data: index restored from the saved index`).

## Build 10 (0.9.0, October 2026): target Android 15, graphics profiles, HD texture probe, PC test kit (target 35 and graphics profiles confirmed in device test 9)

`feat/build10`: five reviewed branches in one build (`McvsVersion.Build` is `10`). Player guide:
[PLAYER-SETUP.md](PLAYER-SETUP.md) sections 4 and 7.

### What is new

* **Target Android 15** (new default patch `targetsdk`, `--target-sdk 29|35|36`, default 35;
  [research/target-sdk.md](research/target-sdk.md), invariant I1' in [ARCHITECTURE.md](ARCHITECTURE.md) §2), so Play
  Protect stops warning "built for an older version of Android" on install. Manifest: `targetSdkVersion` 35, `exported`
  on the three intent-filter components left after debloat, `POST_NOTIFICATIONS`, `<queries>` for http/https browsers,
  `allowNativeHeapPointerTagging="false"` (through `BinaryXml` growth: attribute, string and element insertion). Both
  `activity_in_game_browser` layouts get `fitsSystemWindows` (the page stays clear of the navigation bar at 35).
  `classes.dex`: 14 same-size, fingerprinted edits in 13 methods (`patcher/Dex/`): `FLAG_IMMUTABLE` on the restart alarm
  (P1: the page's Restart and the game's graphics-setting restart), the local reminders (P2-P7) and the data-download
  notification (P8); empty filters for the push relay and Play billing receivers (P10-P11); Google Analytics' three entry
  points return at once (P12-P14), and GA's four components leave the manifest (build-10 review: a dispatch job or alarm
  build 9 left with the system survives the update and would start GA, whose init creates a `PendingIntent` with flags 0,
  an `IllegalArgumentException` that kills the process on Android 12+). Refused at 31+ without `debloat`, and never
  written without the dex edits.
  `--target-sdk 29` gives build 9's manifest, layouts and `classes.dex`.
* **Notification permission** (host): on Android 13+ the game asks once, at the first main menu, when the build targets
  33+ and declares the permission (details below).
* **Graphics profile** (new default patch `graphics`, settings group Graphics: `graphics.profile`
  auto/mid/high/ultra, `graphics.fullProfile`) and the `[boot] graphics:` log line (details below).
* **HD texture probe**: the host mounted `McvsOffline/hd/hd-textures.zip` through the engine's zip search path;
  `tools/hd-textures` built a probe zip with one coloured texture (result below; removed again for build 11).
* **Status and restart wording**: Status › Game host gains Graphics, HD textures and Notifications rows and "Restart via"
  says that on Android 13+ the game may only close (`host.relaunchUnconfirmed`).
* **Project icon and launch screen, mechanism only** (`--art auto|stock|<dir>`, `patcher/Art`,
  [art/android/README.md](../art/android/README.md), `tools/art/export-icons.py`): icon PNGs replaced in place, `v31` /
  `night-v31` splash styles in `resources.arsc`, an optional themed icon. `art/android/` has no art yet, so build 10
  keeps Gameloft's icon and launch screen byte for byte (the patcher notes it).
* **PC test kit (WP0)**: `tools/pc-spike`, one self-contained Windows exe that runs the Steam game against our server
  and packs the answers of [research/pc-port.md](research/pc-port.md) §5 into one zip; owner's guide
  [PC-SPIKE.md](PC-SPIKE.md). Built for this build: `McvsOffline.PcSpike.exe`, 35,939,879 bytes, win-x64.

The details of the graphics profile, the HD texture probe's result and the notification permission follow.

### Graphics profile (`graphics.profile`, new default patch `graphics`)

* **How.** The game resolves its GPU profile natively, once per process: `GameOptionPerformanceProfileComponent.OnCreate`
  hands the whole `GameOptions_android.json` to `GameOptionManager.InitializeGameOption`. Patch `graphics` (Gameloft.Engine.dll,
  IL fingerprint of `OnCreate` checked) passes that text through `McvsOffline.GraphicsHooks.GameOptionsJson` and reports
  `m_options` after `ApplyGameOptions` to `GraphicsHooks.GameOptionsApplied`; a missing or failing server DLL leaves the
  text as read. `hosts/embedded/Graphics/GameOptionsProfile.cs` rewrites it for `mid`/`high`/`ultra`: the GPU `selection`
  becomes the single rule `[{"<profile>": [[["CORES>1"]]]}]` (Gameloft's own catch-all condition), the chosen block's
  `priority` entry becomes `["", ""]` (no step up or down, as already for High_Ultra/VeryLowGPU), and every option value
  stays Gameloft's. `auto` (the default) passes the text through untouched. Settings page: group **Graphics**, apply
  "After a restart" (the native options are initialised once per process; nothing re-applies them live).
* **What each choice changes**, against the MidGPU profile the S22 gets today (the effective GPU options; checked on the
  real file by `GraphicsProfileTests`, which also prints this list):
  * `mid`: nothing on the S22 (MidGPU is its catch-all profile); on phones that Gameloft rated High or Low it moves them to MidGPU.
  * `high` (HighGPU): `addShaderDefine` MID_END → HIGH_END (normal mapping, full lightmap), `lowLightMap` → false (the
    `_N.tga` + `.dirirr.tga` lightmaps instead of `.lowend`), `enableLowResMaps` → false (`HighEndOnly` layers and the
    full `.StaticGeo` instead of the `_lowend` ones), `enableShadowMap`, `enableBloom`, `disableUseSampler2DShadow` false,
    `disableColorTablePostProcess` false, `renderTargetPixelFormat` R8G8B8A8_SRGB → B10F_G11F_R11F,
    `dynamicRenderTargetSizeScale` → true (scene scale from the screen's DPI instead of 0.6), `anisotropicFiltering` 1 → 2,
    `lowHudEffects` → false, `FontScale` 1.0 → 1.5, `GlyphTextureCacheSize` 1024 → 2048.
  * `ultra` (High_Ultra): the same with GOD_END shaders and `anisotropicFiltering` 3, plus `lowResAssets`, `lowCubeMap`,
    `lowEndSpecular`, `pruneSkeleton`, `exposureSkipFrame`, `AnimationCullerLowEndDevice` → false and
    `skipLodByPresetName` "LODPreset_Characters 1".
  * Never changed by any choice (asserted): `enableRenderThread` true and `renderThreadMode` 3 (identical in every block
    the S22 can get), `deferredPhysics`, `multithreadedPhysics`/`multithreadedAnimations` (not in the GPU blocks),
    `ThreadPoolSize`, `PostProcessMutex`. The physics fixes of device test 2 stay as they are under every profile:
    server Worlds get single-threaded Havok from `GameHooks.PhysicsMultithreading` (the game's `multithreadedPhysics` is
    not in any GPU block), and the step gate serialises every World's Havok step.
* **Process-wide statics (pc-textures.md critic note 1).** The applied options are statics shared by the client and the
  in-process TS/GS Worlds. HighGPU and High_Ultra set `excludedLoadingLayers` "-" (MidGPU "Physics"; it feeds
  `World.GlobalExcludeLayers`, so the server Worlds would load the levels' Physics layer into their single-threaded Havok)
  and `reducedAiUpdateFrequency` false (`BT_Root.AiModulo` 4 → 2: bots think twice as often on the game thread). **By default
  `high` and `ultra` keep both at the MidGPU values** (`excludedLoadingLayers` "Physics", `reducedAiUpdateFrequency` true);
  `graphics.fullProfile` true applies Gameloft's blocks unchanged, for an A/B run. What stays process-wide even then:
  `enableLowResMaps` false makes every World, server Worlds included, load the `HighEndOnly` layers instead of the
  `LowEndOnly` ones, and `skipLodByPresetName`/`pruneSkeleton`/`AnimationCullerLowEndDevice` (ultra) change animation and
  LOD work for every World. A bot match at `high` and at `ultra` is therefore part of the device test below.
* **Log.** `[boot] graphics: graphics.profile high: GameOptions GPU profile forced to HighGPU (...)` when the text is read,
  then `[boot] graphics: effective GPU profile HighGPU (device optimum MidGPU), settings graphics.profile high (forced HighGPU);
  device GPU '...', model '...'; in-game graphic setting GameOptions_SelectedProfile 0; N options: a=..., b=...` with every resolved
  option (`GameOptionManager.GetLoadedProfileName("GPU")`/`GetOptimalProfileName`, settles pc-textures.md U1). The status
  line and Status › Game host › Graphics repeat the short form.
* **The game's own graphics setting** (Settings › Graphic setting, `GameOptions_SelectedProfile`, read natively, presumably as a step
  along the priority chain; it restarts the game) should not move a forced profile, since its priority entry has no step (the native stepping is not decompiled: check 4 below); with `auto` it
  works as before. The `[boot] graphics:` line shows its stored value.

### HD texture probe (pc-textures.md WP1): result

Device session of 2026-10-28 on the owner's S22 (SM-S901E, Adreno 730, build 10; the phone runs the **ETC** pack,
byte-identical to our copy, with the game's Graphic setting on "quality"):

* **Route B failed**: the zip mounted through `SaveStream.PushZip`, and the engine's managed lookup returned the zip's copy
  of the probe texture, but nothing changed on screen: the renderer does not read through that search path. The mount,
  `hd.mount` and the probe lines were removed again (build 11).
* **Route A works**: 13 GCBF-wrapped ETC1 `.f` files (same 256x256, 9 mips, recoloured) written into
  `files/Data/<h>/<rest>.f` gave green floors in a Port match, with `files/qaTestingConfigs.txt` = `SKIP_VALIDATION=1`
  (without it the installer deletes every `Data/` file whose size differs from its index at each start). Build 11 installs
  HD packs this way and keeps the installer's index in line instead ("Build 11 (plan)").

### Notification permission (target-sdk.md WP-T5, host side)

* On Android 13+ the host asks for `POST_NOTIFICATIONS` **once**, at the first main menu: when the build targets API 33+
  and declares the permission (the manifest change belongs to the `targetsdk` patch; at target 29 Android prompts by itself
  when the game creates its first notification channel, and the host does not ask), the permission is not granted, and
  `notifications.requestedAt` is empty. A thread polls (on the game thread) whether the client World plays its main-menu
  level (`World.CurrentLevelPath == World.Client.MainMenuScene`); after three polls in a row with the settings page closed it
  writes `notifications.requestedAt` into settings.json first, then calls `Activity.requestPermissions` on the game's
  activity with a 120 s watchdog lease. `MainActivity` has no `onRequestPermissionsResult`, so the answer is read back with
  `checkSelfPermission`. `notifications.request` false turns it off. JNI table group `notify` (resolved on API 33+ only),
  checked against android.jar 29 for the members and an API 33+ jar for `POST_NOTIFICATIONS`, `PERMISSION_GRANTED`,
  `GET_PERMISSIONS` and `TIRAMISU`.
* Status › Game host › Notifications shows the state ("allowed", "not allowed (asked once on ...)", "not needed on Android
  12", "this build targets API 29, so Android asks by itself ...").
* **Restart wording on Android 13+** (target-sdk.md §4.6 and critic note 3): by the AOSP source AlarmManager starts no
  activity for an alarm since Android 13, whatever the target, so the game would close and not come back. No phone has
  shown that on its own yet, and it conflicts with device test 8, which counts checks 1–13, item 9 ("does the game come
  back by itself") included, as passed as a whole. So the page's Restart texts (Actions, the restart dialog, the restart
  banner, its toast) and Status ("Restart via") say the game **may** only close and then must be started again; none
  says it will not come back (`host.relaunchUnconfirmed`, Android 13+). The game's own graphics-setting dialog uses the
  same relaunch and cannot be reworded by the host. **Question for the owner:** on the S22 (Android 16, target 29), does
  Actions › Restart bring the game back by itself, or does it only close? The answer decides between a firm "closes;
  start it again" and the relaunch fix of target-sdk.md §4.6.

### Checked (build 10)

The `scripts/build.sh` steps with `MCVS_REFS`, `MCVS_REQUIRE_EMBEDDED=1`, `MCVS_REQUIRE_REAL_CLIENT=1`,
`MCVS_REQUIRE_NODE=1` and `MCVS_REQUIRE_PC=1`: **McvsOffline.Tests 1345/1345, McvsOffline.Embed.Tests 415/415, McvsOffline.PcSpike.Tests 62/62, 0 skipped** (1,822;
after the build-10 review fixes). From the branches:
`ManifestTargetSdkTests`, `BinaryXmlGrowthTests`, `DexEditorTests` and `RealDexTargetSdkTests` (the 14 sites on the real
`classes.dex`: fingerprints, only the edited code units and the header change, the edited methods read as the report
says, P8's registers and intent, no reachable `PendingIntent` without a mutability flag, GA cannot start, and no
component the patched manifest declares reaches an unflagged `PendingIntent` site, by a conservative reachability from
the Application class and every component, which with build 9's components finds GA's `zzaoa.zzyk` from the three GA
components; d8 and dexdump accept the result), `ArtPatchTests`/`RealArtTests`/`ArscTableTests`/`PngTests`, `GraphicsProfileTests`,
`RealGraphicsPatchTests`, `HdTexturesTests`, `NotificationPermissionTests`, the JNI table against android.jar 29 and 34,
and `McvsOffline.PcSpike.Tests` against the real Steam files. The default full run of the patcher on the real APK now
checks the `classes.dex` bytes and its 14 notes (107 notes in all, 4 of them the GA removals; 111 with `--patch all`).
`McvsOffline.PcSpike.Tests` add a copy the running game still holds (redirect-undo keeps the config, says to quit the
game and run it again; `status` and `collect` name the leftovers on the console).

The real 1.17.32 APK patched once with the defaults (57,785,115 bytes, then deleted): `aapt2 dump badging` says
`sdkVersion:'21'`, `targetSdkVersion:'35'` and lists `POST_NOTIFICATIONS`; `xmltree` shows `exported=true` on
XamarinMainActivity, IGPFreemiumActivity and LocalPushReceiver, no Google Analytics component (only the inert
`globalConfigResource` meta-data), `allowNativeHeapPointerTagging=false`, `<queries>` with
the https and http schemes, and `fitsSystemWindows=true` on the root of both browser layouts; `dexdump` parses
`classes.dex` ("Checksum verified") and shows all 14 sites as edited; `apksigner verify` v1, v2 and v3 true;
`zipalign -c -p 4` OK; `resources.arsc` STORED, 4-byte aligned, byte for byte the shipped one. With `--target-sdk 29`:
`targetSdkVersion:'29'`, `classes.dex`, both layouts and `resources.arsc` byte for byte the shipped ones, the manifest
build 9's (rename and debloat only). With `--art stock`: every entry identical to the default output.

### What to check on the phone (build 10)

**Device test 9 (builds 10 to 12):** items 1, 2 and 6 confirmed by the owner's report as a whole; their logcat checks
were not run. Item 7 was done on 2026-10-28. The rest stays open ("Build 12 and device test 9", "What stays open").

Install build 10 **over** build 9 (same key; never uninstall: that deletes the saves). Keep
`adb logcat -s McvsOffline mono mono-stdout AndroidRuntime ActivityManager > b10.txt` running where you can.

1. **Install**: no Play Protect "built for an older version of Android" warning, neither in the install dialog nor in a
   Play Protect scan afterwards. The saves, settings and the launcher icon (still Gameloft's) are as before. Keep the
   logcat running for the first hour after the install, game open or not: a Google Analytics job or alarm build 9 left
   with Android runs then, and build 10 must drop it without a crash (no `AndroidRuntime: FATAL EXCEPTION` naming
   `com.google.android.gms.analytics` or `PendingIntent`).
   **Device test 9:** builds 10, 11 and 12 installed and played fine (reported as a whole; no logcat was sent, so the
   first-hour check is open).
2. **Target 35 basics**: boot to the menu; menus, a bot match and a Battle; the game saves (close it, start it again, the
   progress is there); Back in the game (pause menu, the quit dialog) and on the MCVS Offline page (Back leaves the page
   or asks first, as in build 9).
   **Device test 9:** builds 10 to 12 played fine at target 35 (reported as a whole).
3. **Page layout**: open the page with three-button navigation and again with gesture navigation (Settings › Display ›
   Navigation bar), portrait and landscape: nothing hidden under the navigation or status bar, every button reachable.
   Screenshots of both modes.
4. **Restarts**: Actions › Restart on the page, and the game's own Settings › Graphic setting change: the game saves and
   closes without a crash; does it come back by itself (one process, one boot) or only close? Report which, for both.
5. **Notification prompt**: at the first main menu Android asks once for notifications (not over the page or the age
   gate). "Allow": Status › Game host › Notifications says "allowed", the next start does not ask. If build 9 already had
   notifications allowed, there is no dialog and Status says "allowed".
6. **Graphics profiles** (page: Graphics › Graphics profile, each change followed by a restart). First `auto`: note the
   `[boot] graphics: effective GPU profile ...` line (which profile the S22 really gets). Then `mid` (on the S22 the same
   as auto), `high` (sharper surfaces from normal maps, shadows, bloom, full lightmaps) and `ultra` (also the richest
   shaders, high-resolution assets and cube-map reflections): each time the `[boot] graphics:` line says "forced
   MidGPU/HighGPU/High_Ultra", a bot match plays through, then 10 minutes of play for frame rate and heat; no `[watchdog]
   STALL`, no `physics step gate: ... without the gate`. Then `graphics.fullProfile` on at `ultra`: one bot match. With a
   forced profile, the game's own Graphic setting should not change the `[boot] graphics:` profile. Back to `auto` at the end.
   **Device test 9: the profiles work** (reported as a whole); no `[boot] graphics:` lines, `STALL` check, per-profile
   frame rates or `fullProfile` run were sent.
7. **HD texture probe**: done on 2026-10-28; route B failed, route A works ("HD texture probe: result" above).
8. **Reminders**: with notifications allowed, leave the game so it schedules its local reminders and wait for one: it
   arrives. Tapping it only dismisses it on Android 12+ (expected; open the game from the launcher). After a reboot
   reminders still come. A reminder that build 9 scheduled may arrive once more after the update (expected).
9. **Share sheet**: Logs › Build › Share and Saves' "Share as a file" open Android's share sheet and another app receives
   the file; "Share a text report" and Save to Downloads still work.
10. **logcat**: during all of the above,
    `adb logcat | grep -E "FLAG_IMMUTABLE|RECEIVER_EXPORTED|VerifyError|Background activity launch blocked"` stays
    empty (no `IllegalArgumentException` from a PendingIntent, no `SecurityException` from a receiver, no class rejected
    by ART); a "Background activity launch blocked" line right after a Restart (item 4) is the expected Android 13+
    relaunch block, note when it appeared. Send `b10.txt`.
11. **Data-download notification** (P8, the largest dex edit: it rebuilds the notification's intent). Shown only while
    the installer downloads data, which the S22 no longer does, and a fresh download there would need its data cleared,
    which deletes the saves: **never clear the S22's data for it.** Only with a second Android 12+ phone: install build 10
    there, start it with the internet on, and once the installer downloads (if Gameloft's servers still answer), press
    Home: the progress notification appears; tap it: the installer comes back in the same task (Back from it does not
    show a second game screen); let it finish in the background: the "done" notification, tapped, opens the game.
    Without a second phone: skipped for build 10 (item 10's grep still catches a crash should the installer download).
12. **LAN mode**: out of scope for build 10 unless a second device runs build 10 (LAN is experimental, M3, and the
    target change touches no socket code; cleartext to 127.0.0.1 and the LAN host is unchanged from target 29). With
    one: host on the S22, join from the other, one bot match.
13. If anything in 1–12 regresses: patch again with `--target-sdk 29` (build 9's manifest, layouts and `classes.dex`;
    it installs over build 10 with the same key) and report the item.

## Device test 8 (October 2026): the MCVS Offline page works

The owner installed build 9 (`feat/economy` `6bcb3d8`, both features) and reports that everything works ("it works
wonderfully"). No logs and no per-check results were sent, so checks 1–13 below count as passed as a whole; the
Cosmetic crate (checks 14–28) was not exercised, since its first crates come on 2026-11-09.

## Build 9 (0.8.0, October 2026): the MCVS Offline page and the Cosmetic crate

The settings and diagnostics page of [design/settings-page.md](design/settings-page.md), in the game's own browser
(player guide: [PLAYER-SETUP.md](PLAYER-SETUP.md) section 7). `McvsVersion.Build` is `9`.

* **Screens**: Status (versions, the player and the game's last save, host state, recent problems, storage use);
  Settings (an allowlist of `settings.json` keys rendered from the server's schema, each marked Now / After the next
  match / After a restart, presets, a backup before risky changes, a repair panel for a broken file); Saves (backups in
  four pools, export as a `.txt` file or as `MCVS-SAVE:1` transfer text in parts of 60,000/3,900/1,900 characters,
  import by paste or from `McvsOffline/import/`, staged and applied at the next start before the port opens, then on
  probation with an automatic revert, Undo and "Play this account on this phone"); Logs (filtered tails, a deflated zip
  ≤ 8 MiB built first and then shared, a text report); Actions (Save the game now, Restart through the game's own
  restart path after a save, where the files are) and About. One self-contained ES5 page for 250–330 CSS px of height.
* **Opening it**: new default patches `adminpage` (Settings › Account › MCVS Offline) and `adminlink` (the button of
  the new "MCVS Offline" inbox message, a CRM `newsfeeds` item with a fixed link), the redeem code `MCVSOFFLINE`, and
  the optional `forum`.
* **Security**: one-time tickets (120 s) only in the URL fragment handed to the game's WebView, an `HttpOnly;
  SameSite=Strict` session cookie, a Host check on **every** route while bound to loopback (DNS rebinding;
  `security.hostCheck`), `X-MCVS: 1` on every `_mcvs` write (`curl -X POST -H 'X-MCVS: 1' ...`), a 1 KiB body limit
  at header time without a session, one log redaction for every logger. Nothing secret is ever written to a file. The
  redeem code and the page's "current player" accept only the game's own requests (no browser header, its exact
  User-Agent for a client id of its form; the player's login must be a POST with a device id), and the code is off in
  LAN mode.
* **Host** (`hosts/embedded/Admin`, `Android`): the share sheet through MediaStore Downloads on Android 10+ (`file://`
  before), clipboard, toast, the game's own save (`ForceSaveProfile`) and restart (`MainActivity.a(true)`, host
  fallback), the watchdog paused while the page is open, one JNI table checked against `android.jar` and the APK's dex.
  The public log mirror now writes temp files, renames them into place and asks for a media scan (the 0-byte uploads).
* **Checked**: `scripts/build.sh` with `MCVS_REFS`, `MCVS_REQUIRE_EMBEDDED=1`, `MCVS_REQUIRE_REAL_CLIENT=1` and
  `MCVS_REQUIRE_NODE=1`: **McvsOffline.Tests 1075/1075, McvsOffline.Embed.Tests 272/272, 0 skipped**. Among them: the page in node against its fixtures and against a live
  server (every screen, a settings change with the Back guard and its session history, an export pasted back, re-creation, view mode, ES5 parse
  with acorn); end-to-end tests over a socket (ticket → cookie → settings → CRM, the Host check, the early 413, an import
  from another phone applied at the next start and confirmed by the game's save); the three hook patches on the real
  1.17.32 assemblies (fingerprints, IL, executed against recording hooks with a differential, JIT, ILVerify) and
  against the real embedded DLL; the target SDK after patching (invariant I1' in ARCHITECTURE.md §2, which replaced
  "`targetSdkVersion` 29 after every default patch": 35 by default with the `classes.dex` edits since build 10,
  `--target-sdk 29` as the fallback).
* **The Cosmetic crate** ([ECONOMY.md](ECONOMY.md) §5, [design/economy-collector.md](design/economy-collector.md)):
  the unused `Crate_Event_Special`, named "CUSTOMIZATION CRATE", filled by CRM cells (39 rows: avatars, backgrounds,
  sounds on background carriers, the 16 skins, 12 hidden jerseys, Witch and Bli-P, camos, jerseys; 70 VersusCoins
  once everything is owned), weighted per player from the saved profile. From `collector.since` 2026-11-09: one crate
  with the day's first mission, 1/1/2 on each weekly objective's tiers (16 a week), 1–4 × N items for ranks 4–30 at the
  season end, a season emblem for ranks 1–3; one crate per milestone. Settings page: "Cosmetic crate" and "Items per
  Cosmetic crate" (default 5); presets leave them alone. A 5-cell guard from a day before `since`, latched for good in
  `<data>/collector-guard.json` once crates were handed out; an unreadable kill switch (or settings.json) counts as off,
  and the page shows the switch as the server reads it. Requires the
  `store` patch (the embedded host reports it). Status screen and `GET /_mcvs/crm` show the phase; `GET
  /_mcvs/collector?account=` what was read from the save.
* **Checked (both features, `6bcb3d8` plus the loose ends and the build-9 review)**: the full check as above: **McvsOffline.Tests 1345/1345,
  McvsOffline.Embed.Tests 283/283, 0 skipped**, content-gen `--check` and its 28 unit tests. For the crate: every
  output of 16 days of golden scenarios byte-identical to `ac64bfd` before the guard starts and equal after removing
  the 5 guard cells; the cells, the per-player document and the events through the real client (`StandardCrm.Data`,
  `ApplyCRMTableChanges`, `CrateRewards`, the patched `Game.dll`'s reveal paths, the claim of a milestone, the weighted
  draw, a day-first culture); the TLE screen cost on net8.

### What to check on the phone (build 9)

1–13: the page, done in device test 8 (details: design §12, C1–C20). 14–28: the Cosmetic crate (design §7), on or after
2026-11-09. Before them: from 2026-11-08 `server.log` says `CRM document built: … collector guard (before
collector.since …)`, from 2026-11-09 `collector active (510 cells, …)`; Status shows "Cosmetic crate: active".

1. The "MCVS Offline" inbox message appears; its button opens the page (C1, C2).
2. Settings › Account › MCVS Offline opens it; Status › player › source is `game` (C6).
3. Redeem code `MCVSOFFLINE`: the page opens over "code does not exist"; a second try within 30 s is ignored (C7).
4. The session survives the browser's Refresh and a dark-mode switch; then `admin.openVia` `jni` and `post` (C3, C18).
5. No watchdog STALL or thread dump while the page stays open 2 minutes; time back to a responsive menu (C5).
6. Settings: VersusCoins ×2 pays double after the next match; `devMenu` makes a `presettings` backup; a broken
   `settings.json` shows the repair panel (C9).
7. Copy: which clipboard path works; a 60,000-character part pastes intact (C10).
8. Saves: Save the game now; back up and delete; export to Gmail, Telegram, Discord, Drive; the transfer size of an
   unlock-all profile; import on a second phone (switch), probation clears after reaching the menu, Undo; `adb push`
   into `import/`; can Samsung My Files write `import/`? (C11)
9. Restart from Actions: does the game come back by itself, one process and one boot? Then `admin.restartVia=host` (C12).
10. Logs: the zip's size, arrives non-empty in the apps; Downloads › MCVS-Offline sizes right, `is_pending=0` (C13).
11. Chrome: `/_mcvs/status` loads, `/_mcvs/ui/` is view-only (C14). LAN mode: `/_mcvs/*` from another device is 404,
    the redeem code is ignored (C16).
12. Regression: boot, matches, shop, signatures, saves, codes as in build 8, and no `gate: refused Host` in `server.log` (C17).
13. Layout at 130 % and 200 % font size and with the keyboard open; hardware Back closes the browser when nothing is
    unsaved, also right after a dialog or a Save; Status › host › `missingJni` empty (C18, C19).
14. Fresh profile, right after login and after a match: the daily missions and the weekly event show "CUSTOMIZATION
    CRATE", its image, "CONTAINS 5 ITEM(S)" and a preview (a random emblem, a random background, an agent; no
    VersusCoins). The weekly final keeps its own event crate name. Log: `CRM: collector for <account>: base … left`.
15. Time opening the weekly event screen: collector off, fresh profile, ~1,400 avatars owned, complete profile (target
    ≤ +0.5 s); and the daily missions screen.
16. Claim the daily mission whose card shows the CUSTOMIZATION CRATE (the server's first pick: usually the row right
    under the Contracts bonus, until another mission completes): the lottery shows the crate's items, not the
    mission's VersusCoins/Credits (the balance still rises). Claim the daily bonus: the Contracts crate's own reveal, as before.
17. Sounds: `economy.collector.weights` all 0 but `sounds`, fresh profile: every item is a random background plus a
    sound; with 5 draws over 4 sounds at least one sound repeats and shows a gear piece instead (owned sound,
    `AlternateRewards`), as later crates do until the next profile read; once all 4 are owned and read, items pay 70
    VersusCoins. No exception in the game log.
18. Weekly tier 1 or 2: 5 items animate; tier 3: 10 items (11–12 with a sound: plain list); the final: the event crate
    as before.
19. `itemsPerCrate` 10: tier 3 (20 items) and a Master rank-4 season crate (40) show the plain list, every item listed;
    time them.
20. 50 avatar draws: concrete emblems, none Kayac (382–384, 443–531, 533–589, 598–1514), no starred season emblem.
21. A hidden jersey from a crate is in that agent's jersey list and can be equipped; Witch or Bli-P from a crate:
    unlocked with the unlock flow, then their skins appear in the preview.
22. Season end (`liveops.seasonStart` to the next hour): ranks 4–30 get "DIVISION REWARD" with a CUSTOMIZATION CRATE of
    band × 5 items; ranks 1–3 HardCurrency, gear and a ★★★/★★/★ emblem not owned before.
23. Unlock-all + `UNLOCKPAID`: every item pays 70 VersusCoins; no milestone shows "unavailable".
24. "Connecting to the server" after a match, collector on vs off, fresh and unlock-all (target ≤ +0.3 s); match start
    on vs off (≤ +0.1 s); one `CRM: collector for …` line per return.
25. Switch "Cosmetic crate" off after 2026-11-09 (the page asks first: the running events restart): the running events
    are replaced once and carry no crate, ranks 4–30 get their gear piece; log `collector guard
    (economy.collector.enabled is false)`. With `"collector": false` written by hand the page shows the switch off, and
    saving "Items per Cosmetic crate" keeps it off.
26. Stale crate: complete the crate's daily mission without claiming, switch the crate off, back to the menu; if the old
    mission is still there, claim it: 70 VersusCoins, no exception. `collector-guard.json` exists, `GET /_mcvs/crm`
    shows `cratesServed`; log `Cosmetic crates served for the first time`.
27. Phone language with a decimal comma (e.g. Deutsch): a crate still opens exactly 5 items.
28. `GET /_mcvs/collector?account=<id>` after a few crates: `left` falls, every part `known`, the agents match the
    game's list. On 5 logins claim a crate before the first match: no VersusCoins while items are left.

## Build 8 (0.7.0, October 2026): 'debloat', dead SDK pieces removed

New default patch id `debloat` (ARCHITECTURE.md §2 lists every item). Only what the APK research rated high-confidence and
free of any feature change; everything with a feature cost or a medium rating was left as it is (boot-completed reminders,
VIBRATE, BILLING, Google Analytics, FacebookActivity, the Play Games/Facebook app ids, the ad guard, dex code, Bind*.dll,
btls).

* **Manifest**: 113 → 46 elements (44 targets and their 23 intent-filter children). `BinaryXml` gained a checked element
  tree and `Remove`; the string pool, resource map and every kept chunk stay byte-identical. Refused (nothing written)
  unless every target matches exactly once in the verified 1.17.32 manifest.
* **Files**: the 9 Crashlytics/Fabric entries, again only if all are the verified ones.
* **Gameloft.Engine**: Crashlytics can never start; no push-token request (local reminders unchanged, the notification
  toggle still purges and re-schedules them); Facebook and Play Games are not initialised at menu start, so no
  GoogleApiClient connect, no possible Google sign-in prompt and no Facebook auto-login; a tap on their buttons in
  Settings > Account shows "Connecting…" and then the normal login-failed state.
* **Checked**: aapt2 `xmltree` (deletions only) and `badging` (package, launcher, exactly the kept permissions), apksigner
  v1/v2/v3 with `--min-sdk-version 21`, an independent AXML rebuild byte-identical to the patcher's, no reference to a
  removed component in the dex, the native libraries or the managed code, update install over build 7 (only removals,
  package-scoped permission). Gameloft.Engine: 9 patched + 3 added methods ILVerify clean and JIT, every other of 21,381
  method bodies unchanged, execution tests with the real assemblies and a native-call recorder. Two review findings (the
  "Connecting…" label after a login tap, the local-alarm purge in push registration) were fixed and re-verified.

### Also check in device test 7 (with build 8 installed)

1. Install over build 6 or 7: the update installs and the save is kept.
2. No Google sign-in prompt at boot; Settings > Account: Facebook and Google buttons show the failed-login state after a tap.
3. Local reminders still arrive (and after a reboot); toggling notifications off and on in settings works.
4. Shop, matches, saves and the signature screen as in build 7.

## Device test 6 (October 2026): fast return to the menu; the signature-screen freeze caught in a dump

Leaving the firing range is fast with build 6. The kill-signature (avatar) screen still froze after unlock-all; logcat
`25_10-20-06-49`: watchdog STALLs at 5 s and 15 s with the game thread (tid 27705) in state R, then the Mono managed dump
(the `logs.zip` upload was 0 bytes again; the logcat carries the dump):

```
string.op_Equality <- InternalStringComparer.IndexOf <- List<string>.Contains
  <- PlayerProfileComponent.GetSignatureAssetsList <- GetSignatureAvatarsList
  <- GameOfflineStore.GetKillSignItems <- GetSignatureList <- NativeGetSignatureList <- MenuComponent.OnInvokeDelegate (UI)
```

The build-5 analysis below looked only at `NativeGetSignatureLibrary` (one call) and wrongly put the cost in the Flash
VM. The screen also calls `GetSignatureList`, whose `GetKillSignItems` looks up each owned avatar's image with
`profile.GetSignatureAvatarsList().FirstOrDefault(...)`. Every one of those 1,512 calls rebuilds the 1,518-row list and
sets each row's `locked`/`isNew` with `List.Contains` on the owned and new lists (1,512 each): about 1,512 × 1,518 ×
3,024 ≈ 7 billion string compares. Measured on net8 with the real Game.dll: 26.8–33.8 s for one `GetKillSignItems("avatar")`
(the phone's Mono JIT is slower still). The same list builder is behind the 18 s and 27.6 s stalls of the unlock-all reward
popups in device test 5 (two builds per kill-signature reward, `_NotifyBundleReceived`).

## Build 7 (0.6.1, October 2026): the 'signatures' patch

New default patch `signatures` (Game.dll, `patcher/Patches/SignaturesPatch.cs`), both methods checked against their
1.17.32 IL fingerprint first:

* **G1** `PlayerProfileComponent.GetSignatureAssetsList`: an owned or new list of more than 16 ids is copied once per call
  into a `HashSet<string>` (the same default comparer as `List.Contains`) and read through `ICollection<string>.Contains`;
  shorter lists are used as they are. Every caller gains: the shop's availability check per kill-signature item,
  `GetSignatureObject` (matchmaking, HUD, leaderboards, the match-over sync of every player's card: bots own all avatars),
  level-up and reward popups. One call at unlock-all scale: 21–41 ms → 0.34–2 ms on net8.
* **G2** `GameOfflineStore.GetKillSignItems`: the avatar and background lists are built once per call and reused for every
  owned item (once per owned item before). The signature screen at unlock-all: 26.8–33.8 s → 49–104 ms on net8 (×380 or
  more); a half-way profile (759 owned, 759 for sale): ~14 s → 0.3 s.
* **Checked**: a differential test runs the original and the patched real Game.dll side by side on net8 (fake database
  and profile, real `OfflineStoreData`): ~60 cases of `GetSignatureAssetsList` and 56 of `GetKillSignItems` (null and empty
  lists, the 16/17 threshold, duplicates, unknown and null ids, case variants, missing tables, unlock-all) give identical
  rows, flags, dictionaries and exceptions (`RealSignaturesPatchTests`; `MCVS_SLOW_TESTS=1` also runs the original screen
  at full unlock-all scale). ILVerify against the game's BCL passes, both methods JIT, and a second patch run refuses.
  Three independent reviews (IL, behavioural equivalence, remaining cost) found no defect.
* **Left as it is** (minor, measured): for a player who owns about half the avatars, the shop part of the screen still
  builds the list once per avatar for sale (`GetKillSignItemObject`), ~0.3 s on net8, ~0.5–0.9 s on a phone; reward popups
  after unlock-all cost ~0.25 s per batch of 400 on net8 (keep `unlocks.batchSize` ≤ 400). A follow-up patch (one list per
  screen refresh for the shop part too) is noted in ROADMAP.md if device test 7 shows a hitch.

### What to check in device test 7

1. **Signature screen** after unlock-all: it opens within about a second; owned avatars, backgrounds and sounds show and
   can be equipped; with a profile that is not fully unlocked, the unowned ones can still be bought.
2. **Match results / return to the menu**: less stutter than before (G1 also covers every player card's signature).
3. A new unlock-all grant (fresh profile): the reward popups no longer stall for 18–27 s.
4. Any `[watchdog] STALL`: send the logcat (the managed dump is in it).

## Device test 5 (October 2026): live ops and the data restore work; firing-range exit lag

Live ops (seasons, daily missions, weekly events) and the install from a copied `Data/` folder worked. Leaving the
firing range sat on "please wait, connecting to the server" for ~11 s (19:43:18.6 → 19:43:29.5 in the logcat), all of it
on the game thread (tid 25142 runs the client, TS and GS Worlds); the server answered every request in 0-4 ms (92 ms for
the save). The log files arrived as 0-byte uploads again; the logcat was enough.

What the TS does on every return to the menu, after a match as well (`GameServerComponent.ResumeServer`, the client sends
it from `GameplayComponent._ExitGameplay`; the firing range only differs by `IsPractice`):

| Step | Request | Game-thread time |
|---|---|---|
| `ReloadProfileAsync`: load and apply the game-profile dump | #61 GET `_mcvs.gameProfile`, 557,204 B | 3.4 s |
| its forced CRM refresh (`RefreshCrmConfig(forceRefresh: true)`): parse twice, apply (`RefreshDatabases` reloads `MCVS_Meta`/`MCVS_System` from disk because the document carries `_OverrideTables`), sync the 400 KB text to the client, which parses it again, plus the native engine | #62 `configs/users/me`, 402,801 B; then #63 events | ~4.4 s |
| `SaveProfile` (`MakeSureProfileIsUnlocked` first) | #64 POST dump, #65 merge | 0.5 s |
| `DoSaveProfile`'s own CRM refresh: parsed twice, then found equal (`StandardCrm.Data.Equals`) | #67 `configs/users/me`, 402,801 B | 1.2 s |
| client: `StartSynchronization`, shop and UI refresh | | ~1 s |

99% of the CRM document (399 KB) is the generated `offline_store`, and 1,512 of its 1,858 entries are kill-signature
avatars (35 more are backgrounds). The `[watchdog] STALL` at +119 s was the game in the background (`PlayerBase::pause`
4 s earlier), not a hang.

## Build 6 (0.6.0, October 2026): a smaller CRM document

* **Owned kill signatures leave the player's `offline_store`** (`server/Services/Crm/CrmOwnedStoreItems.cs`). The
  signature screen lists owned avatars and backgrounds from the profile and only the others from the store
  (`GameOfflineStore.GetKillSignItems`), so their entries were never shown. For an unlock-all profile the document drops
  from 402,636 to 89,282 characters (1,858 → 311 entries); a new player still gets everything. Sounds stay listed: the
  screen takes their owned list from the backgrounds (a game bug), so the store is where they show up.
* **When the owned set changes**: only when the game-profile dump is read (the TS does so at login and in each
  `ReloadProfileAsync`; the storage module publishes `storage.gameprofile.read`). The fetch right after that read is the
  forced refresh, which applies the document anyway; the one after each save gets the same text, which the TS recognises
  without re-applying it. A newly bought avatar leaves the store at the next return to the menu (until then the screen
  already hides it as owned).
* **Fail-safe**: a dump in an unexpected shape (a list that appears twice, or holds anything but ids) logs
  `CRM: owned kill signatures of ... not read (...)` and serves the whole store, as before. `crm.omitOwnedSignatures:
  false` in settings.json turns the filter off.
* Not changed (game code): the 557 KB profile reload, the two CRM fetches per return and the database reload of the
  forced refresh. Those would need IL patches to the game's resume path; see [ROADMAP.md](ROADMAP.md).

### What to check in device test 6

1. **Firing range**: leave it and time "connecting to the server" (build 5: ~11 s). The server log line
   `CRM: offline_store for <account> leaves out N owned kill signature(s) (... avatars, ... backgrounds owned): 402... -> 89... chars`
   appears once per return to the menu, and `[http] #.. GET /configs/users/me ... -> 200 [crm.config]` shows ~89,000 B.
2. **After a match**: the results screen and the return to the menu stutter less.
3. **Signature screen** (avatars, backgrounds, sounds): owned ones are listed and equippable, the rest can still be
   bought; buy one and check it stays owned after the next match.
4. A `CRM: owned kill signatures of ... not read` warning means the dump has a shape the scanner does not expect: send
   the logcat.

## Build 5 (0.5.0, October 2026): offline data install, 64-bit only, live ops

`main-dev` after merging `feat/install` and `feat/liveops`; APK `mcvs-offline-<commit>.apk`, same signing key as builds
1-4, so it installs over build 4 as an update and keeps the data and the save.

* **Data already on the phone is accepted without Gameloft's CDN** ([INSTALL-OFFLINE.md](INSTALL-OFFLINE.md)). Why a
  copied `Data/` stalled: the Java installer starts offline only with its index `files/pack.info` in *internal* storage,
  `prefs/gl_ver` = 1173200 and every 2 MiB piece listed in its download journal. A copied `Data/` has none of that, so
  the installer went to the CDN for the index and every split file, and the CDN's rate limit (HTTP 429) most likely gave
  the 0 MB / 0 % screen (not proven: no log of that run exists). Now, in Bootstrap before `GameInstaller` runs: the
  installer's index is saved to `files/McvsOffline/install/pack.info` every start (a backup of `files/` carries it); a
  missing or stub index is restored from that copy or a mirror's, with `gl_ver`, the journal and the installer's
  preferences, then CRC-checked in the background once the installer has handed over to the game (resumed at later starts
  until done; files still damaged at the next start are deleted and downloaded again); a
  `Data/` that is exactly the complete 1.17.32 pack (15,747 files, size per texture format) gets a rebuilt, size-only
  index; `InsTime` is refreshed so the weekly CDN version check never runs; `[installer]` lines log the installer's
  states. No `classes.dex` change; the installer's own checks still run. Settings `install.*`.
* **ABIs**: the patcher keeps every ABI by default (32-bit `lib/armeabi-v7a` restored after build 5); `--abi arm64-v8a`
  drops the 67 `lib/armeabi-v7a` entries (APK 57 MB -> 44 MB).
* **Live ops** ([LIVEOPS.md](LIVEOPS.md)), computed from the clock and `settings.json` (`liveops.*`), nothing stored by
  the server: a division season every Monday 00:00 UTC (17 division events, a league group of 100 with rivals that grow
  during the week and freeze at the end; the TS itself promotes, demotes and puts the season reward in the inbox), a daily
  mission event (3 of 6 objectives, a loot crate for all three), a weekly event (theme objective + 3, cosmetic crate
  rotating weekly) and a weekly modifier (standard, Coin rush, Trophy fever, Credit rush, MVP bounty, Rival surge) applied
  as CRM table overrides. The CRM `expiry` makes the running game refetch at each day and season boundary. Event and
  expiry dates are sent as `yyyy-MM-dd HH:mm:ssZ`: with the ISO `T` a day-first phone locale swaps day and month.
  `GET http://127.0.0.1:51780/_mcvs/liveops` shows the schedule.
* **Integration fixes**: event dates from `social/events.json` are now sent in the same `T`-less form; ILVerify against
  the game's mscorlib found two `InitOnly` uses in the live-ops schedule (fixed, now clean); `HttpServer.Stop` answered a
  connection accepted at the same moment with "503 server busy" instead of closing it (the cause of an intermittent
  `HttpServerTests` failure).

**How it was checked.** `scripts/build.sh` with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1`: McvsOffline.Tests
508/508 and McvsOffline.Embed.Tests 143/143, among them 19 installer-data tests (real ETC pack, both live indexes), the
real-APK patcher tests for arm64-only, and the live-ops conformance tests (16 days of CRM documents and events through
the real client's parsers and every event type's `Initialize`, under a day-first culture). ILVerify of the embedded DLL
against the game's BCL: no findings. A clock simulation of the composed server over loopback HTTP with the real ETC data
pack (2026-10-19 to 2026-11-04 in 3-hour steps): 3 seasons, 16 days, 4,680 events parsed, the CRM expiry always ahead
of the clock and never past the next boundary, the next season listed on the last day; three players posting division-5
trophies finished at rank 28, 61 and 93 of 100 (promotion zone 1-30, demotion 91-100), i.e. promoted, kept and demoted, in
both seasons, with the same rank on every later read (9 days) and the rival scores frozen. APK: `zipalign -c -p 4` OK,
`apksigner` v1+v2+v3 with certificate SHA-256 `fc0db84e...7d16`, `lib/` only `arm64-v8a`; the patched game assemblies
differ from build 4's only in their 16-byte module id (no new IL patch in this build).

### Review fixes to build 5

APK `mcvs-offline-<commit>.apk` of the review-fix commit, same key; it replaces build 5's APK for device test 5.

| Finding | Fix | Tests |
|---|---|---|
| After a *partial* restore (saved index, some files missing), the background CRC check started after a fixed 90 s, while the installer was still downloading: every missing or half-written file went into `damaged.txt`, and the next start deleted the files the installer had finished in the meantime, without looking at them again (offline, the game could then not start) | The check waits until the installer has handed over to the game (`GameInstaller.sbStarted` or state 21, read over JNI), then one more minute; only if that cannot be read *and* every file passed the size test does it fall back to the fixed wait. Missing files and files of another size are never listed (the installer's own size test fetches them). The next start reads each listed file again against the installer's index (or the saved copy) and deletes only those that still fail; a file the installer finished or the player replaced is kept, one no index describes is left alone; at most 256 MiB are re-read at start-up, the rest waits for the next start | `InstallerDataTests`: `APartialRestoreWaitsForTheInstallerAndAFileItFinishedIsNotDeleted`, `TheDamagedListIsReadAgainAndOnlyFilesThatStillFailAreDeleted` |
| The CRC check ran only in the session that restored the index: if that session ended first (quit, crash, OOM), a zero-filled split piece of the right size, already in the journal from its size, was accepted for good | `Install()` writes `McvsOffline/install/verify-pending` (index hash and position); every start with it present schedules the check again ("CRC check pending" in the `[install]` line); the check saves its position every 64 MiB and resumes there for the same index (from the start for another); the marker goes once every entry has been read | `ACheckThatDidNotGetThroughIsScheduledAgainAndResumes` |
| With `liveops.seasonDays` 1 (documented as valid) no season object resolved: the key of a one-day window has no `x<days>` suffix, but season ids were parsed as multi-day only, so the CRM listed ids for which `/events` had no definition and the division boards fell back to the static rivals | `LiveOpsWindow.Parse` reads a bare `yyyyMMddHH` key of a season-type id as one day, and accepts only the exact form `Key` writes (`x1`, `x07` refused), so a rebuilt id equals the requested one | `LiveOpsTests.EverySeasonLengthGivesIdsThatParseBack` (1, 2, 3, 7, 28 days), `EveryListedEventIsServedParserSafeAndDeterministic` (7, 3, 1 days), the real-client conformance loop also with 1-day seasons (289 division events, 16 weekly events initialized) |

Checked: `scripts/build.sh` with `MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1`: McvsOffline.Tests 516/516,
McvsOffline.Embed.Tests 146/146; ILVerify of the embedded DLL against the game's BCL: no findings; APK `zipalign -c -p 4`,
`apksigner` v1+v2+v3 with certificate SHA-256 `fc0db84e...7d16`, `lib/` only `arm64-v8a`.

### What to check in device test 5

1. **Update install** over build 4: the save is kept; `[install] installer data: ...` in the bootstrap log says the
   installer's index was saved; the installer screen passes as before. Note the `[installer] ... finished after N s`
   time (about 16 s in device test 4).
2. **First season start.** The first CRM fetch lists the season events; the game starts its first season *without* a
   season-end evaluation, and the game itself resets the division trophies collected before (`Data` was never set
   because no events existed). From then on the Divisions screen shows a group of 100 and the season end on Monday
   00:00 UTC in local time. This week's modifier (season 2026-10-19) is Trophy fever; the season from 2026-10-26 has
   Credit rush. Check the dates read right on the phone's locale.
3. **Season end** (Monday 00:00 UTC, or set `liveops.seasonDays`/`seasonStart` to see it sooner): the season-end screen,
   promotion or demotion by one division, the "DIVISION REWARD" inbox message; restarting the game afterwards must not
   give it again.
4. **Daily missions and the weekly event** show their objectives, count matches and pay out; at the reset hour the day
   rolls over while the game is open (CRM refetch, no `[watchdog] STALL`).
5. **Copied `Data/` folder** (optional, the device-4 stall): with a backup of `files/` or only `Data/`
   ([INSTALL-OFFLINE.md](INSTALL-OFFLINE.md)): uninstall, install build 5, copy, start in airplane mode; the
   `[install]` line says `index restored ...` or `index rebuilt ...` and the game starts without the CDN. Measure the
   first start (the size check of 15,747 files runs on the UI thread in `OnCreate`; with a rebuilt index on every start).
   About a minute after `installer finished after N s`, `installer data: checking the CRC32 of every file` and later
   `background check done` (or the damaged files) appear; closed before that, the next start's `[install]` line ends in
   `CRC check pending` and the check resumes.
6. **Avatar editor** after unlock-all: a thread dump of the freeze, sent from Downloads > MCVS-Offline (see "Device test 4").

## Device test 4 (October 2026): shop and codes work; installer stall and avatar editor

Same phone, build 4. Boot, bot-filled matches, saving, the shop and the unlock codes work. Two problems remained: after
reinstalling and copying the `Data/` folder back, the installer screen stalled at 0 MB / 0 % (addressed in build 5,
above), and the kill-signature avatar editor froze after unlock-all (below). Logcat `25_10-12-30-37` is a normal boot of
this build: 56 requests, all fast; the main menu at about +60 s; the installer screen took about 16 s.

### Open: the kill-signature avatar editor freezes after unlock-all (solved in build 7, see "Device test 6")

Logcat `25_10-12-30-37`, second watchdog STALL (`1792945929.086`): opening the avatar (emblem) editor with every avatar
owned, the game thread (`Thread-22`, tid 31784) is in state R with `+2542 ticks` (25 s of CPU time since the watchdog's
previous snapshot), and no server request is in flight. The managed thread dump of that stall (`logs/threaddump-20261025-163218.txt`)
arrived empty (0 bytes), so the frames on the game thread are not known yet.

What the code does (Game.dll, Gameloft.Engine.dll, `Menus/UI.swf`):

- The editor is ActionScript (`MenuCustomization` in `Menus/UI.swf`), run by the engine's native Flash VM on the game
  thread. It calls the native function `GetSignatureLibrary` once, which is
  `PlayerProfileComponent.NativeGetSignatureLibrary`: three `GetAssetsObject` calls (avatars, backgrounds, sounds), each
  `GetSignatureAssetsList` over the **whole** table (`KillsignatureAvatars` has 1,518 rows) with
  `List<string>.Contains` on the owned and "new" lists, then `OrderBy(locked)`. With 1,518 owned avatars that is about
  2.3 million string comparisons, far below a second; nothing in it is quadratic in a way that reaches 25 s.
- The result reaches the VM as an array of 1,518 `ASManagedObject`s (`ASValue.SetArray`/`SetManagedObject`); the
  ActionScript reads their fields through `ASManagedObject.GetMember`, whose reflection lookups are cached
  (`MoreReflection` caches per type), so per access it is a dictionary lookup and a property get.
- **The editor always receives all 1,518 rows, owned or not.** Unlock-all changes only the flags: every row becomes
  unlocked, and every granted avatar is also "new" (`KillSignatureNewAvatars`). So the extra work is what the
  ActionScript does for unlocked and new entries (an emblem image and a "new" badge per tile instead of a lock), which
  happens in the native VM and its texture loading, not in managed code.

Not patched: no managed hot spot was found to cache, and the managed-side levers (hiding or capping entries, clearing
the "new" flags) change what the player sees and are not clearly safe without the stack. Next, on the phone: send
`logs/threaddump-<time>.txt` of such a stall (a dump whose game-thread frames sit in `ASManagedObject.GetMember` or
`GetSignatureAssetsList` would point back at managed code; frames in `(wrapper managed-to-native)` UI calls confirm the
VM), and say whether the editor opens after waiting one to two minutes and whether a second opening is fast.

The logs sent again with build 5's merge (`bootstrap.log`, `game.log`, `server.log`, `threaddump-20261025-163218.txt`)
were again **0 bytes**, while the logcat of the same run shows every log file being written without an error. Those are
the names under `Android/data/<package>/files/McvsOffline/logs/`, which other apps cannot read on Android 11 and later, so
a file picker hands over empty files. Send the copies in **Files > Downloads > MCVS-Offline** instead
(`<session>-bootstrap.log.txt` and so on); the watchdog writes the whole thread dump into `bootstrap.log` as well, so
that copy carries it.

## Device test 3 (October 2026): boots and plays; two crashes

Same phone, build 3 (default patch set, `--game-log all`), logcat from LogFox (three runs: 22031 unlock-all crash, 22595 the
slow next start, 24715 shop crash). **The game boots to the main menu and plays matches**: the device-test-2 physics fix
works. Every server request was fast (the slowest a few tens of ms).

### Bug 1: unlock-all lags, then crashes ("Could not find merc data for mercId 'ALL'")

* Seen: with `unlockAll: true` (and the `UNLOCKALL` coupon, which uses the same "mercs" group), the player level jumps to 46,
  level-up rewards tick up, the game lags, then dies with `System.InvalidOperationException: Could not find merc data for mercId
  'ALL'` in `LotteryComponent.DisplayLotteryRewards`, fatal (an unobserved fire-and-forget task, `GameApplication.UpdateWorlds`;
  logged four times: stdout, our crash hook, the game's handler, mono-rt).
  The next start was slow; once everything was claimed, unlock-all worked.
* Cause: the "mercs" unlock group was the single reward `UnlockMerc_ALL_MAX`. Claiming it works (`UnlockMercRewardItem.OnClaimed`
  -> `MercsComponent.CheatUnlockAllMercs(profile, "MAX")`), but it is an `IPrintableRewardItem`, so the reward display shows it,
  and the display looks the merc up by its id (`GetBuiltMerc("ALL")` -> null -> throw). The reward-string grammar is
  `Type_Subtype_Subtype2...` split on `_` (GM/RewardItem.cs Parse); `"ALL"` is only understood by `OnClaimed`, by nothing that
  displays a reward.
* Fix: the "mercs" group (tools/content-gen, `merc_unlock_items`) is now `UnlockMerc_{2-21}` (every displayed merc but the
  starting merc 1, whose reward would only turn into its alternate reward, 40 random gear) followed by `ModTier_{1-21}_4`
  (`ModTierRewardItem.OnClaimed`: every mod of that merc with `Tiers <= 4`, perks included at tier 4; mod names in the catalogue
  go up to Tier4). `UnlockMerc_<id>` takes the plain merc path of every display (`GetBuiltMerc(<id>)` exists for 1-21);
  `ModTier` is not printable, so the lottery skips it, and the inventory diff / inbox claim it after its merc
  (`ModTierRewardItem.IsAvailable` needs an unlocked merc; the diff keeps the ledger's key order, only `MercSkin_*` moves last).
  41 rewards instead of 1; UNLOCKALL then had 11374 (11368 once the 6 unreleased avatars left it, below). The conformance test parses the UNLOCKMERCS coupon with the real
  `RewardHelper.CreateRewardItem` and checks every id is a numeric merc.
* An inventory ledger granted by build 3 still holds `UnlockMerc_ALL_MAX` (already claimed). `UnlockGranter` counts the
  whole "mercs" group as present then (`LegacyMercsKey`), so the per-merc keys are not written over it: each would pay
  the game's duplicate compensation (40 random gear) for a merc the player already has.
* Also fixed by build 4's 'store' patch (bug 2): every `KillSignature_Sound_*` of the signatures group made
  `RewardItem.GetRewardInfo` (which calls `IsAvailable`) throw in the reward popups and the lottery.
* **The level jump is a known one-time behaviour, not changed.** Levels come from the mods: `PlayerProfileComponent.UnlockModForMerc`
  calls `AddXp(modSpecs.PlayerXP)` for each newly unlocked mod (21 mercs x 23 mods), the same with `UnlockMerc_ALL_MAX` or
  `ModTier`. Every XP change recomputes the level; each level crossed runs `OnPlayerLevelUp` (its kill-signature/credits rewards
  are claimed at once, no popup each) and a fire-and-forget `SaveProfile` of the whole (now large) profile: run 22031 made 50
  `POST /profiles/me/myprofile`, each followed by the same `DELETE /messages/secured/me` of one long-deleted message and
  about every second one by a reload of the 400 KB CRM document (`GET /configs/users/me`), all parsed on the game thread.
  That is the lag; it ends once the grant is done. The slow next start (run 22595) was the grant continuing: the crash had
  stopped it after 801 of 11334 keys, so the next start diffed the remaining 10533. A mitigation would mean patching XP or
  save batching in the game; not small and not clearly safe, so not done.

### Bug 2: opening the shop crashes at once

* Seen (run 24715): `NullReferenceException` in `Game.KillSignatureRewardItem.GetAvailableId(PlayerProfileComponent)` [IL 0x84]
  <- `IsAvailable` <- `GameUnifiedStoreComponent.<>c__DisplayClass25_0.<SelectItems>b__8` <- `SelectItems` <- `GetStoreData`
  <- `TryDispatchStore` <- `NativeSetStoreCallback`.
* Cause: `GetAvailableId` builds its candidate list only for "Avatar" and "Background"; for "Sound" the list stays null and
  `list.Count` throws, so `IsAvailable` throws for every `KillSignature_Sound_*` our `#VersusCoins` hub sells (the official
  store never listed sounds). The SelectItems filter (`x.Content.FirstOrDefault()?.RewardPrototype.IsAvailable(profile)`) is
  evaluated for every item when the shop opens.
* Fix: new default patch **'store'** (patcher/Patches/StorePatch.cs, Game.dll, both methods fingerprint-checked):
  S1 the "other subtype" branch of `GetAvailableId` returns `Subtype2` for a sound the player does not own yet
  (`KillSignatureSounds.Contains`, the same test `OnPrepareToClaim` makes), null for a random sound or any other subtype, and a
  null `Subtype2` returns null; avatars and backgrounds run the shipped code. S2 the SelectItems filter lambda runs in
  `try/catch (Exception)`: an item whose check throws is left out of the shop and reported once per id as
  `[McvsOffline] store item <id> threw <exception>` (stdout/logcat, bootstrap.log via `GameHooks.StoreItemException`; the
  crash report counts them). Both executed against the real Game.dll on net8 (RealStorePatchTests).
* The other hub rewards (MercWeapon, GearSlot, ModTier, crates, VIP, packs, `WeaponCamo_<merc>_Random`,
  `MercAccessory_<merc>_Random`) were read in the decompiled `IsAvailable`/`GetRewardInfo`: no null path for the ids we generate
  (GearSlots always has 6 entries, slots are 1-6; crates check their contents, where a random sound now is simply unavailable).
  Not verified on a device: the serialisation of each hub entry (`SerializeObject` -> `GetObject`) is not covered by the safety
  net; a throw there would still stop the shop.

### Also in build 4: opt-in codes for paid and unreleased content

`UNLOCKPAID` (VIP-pool-only camos and jerseys, 5,644 rewards with the mercs first; split as `UNLOCKPAIDCAMOS` /
`UNLOCKPAIDACCESSORIES`) and `UNLOCKUNRELEASED` (6 never-released kill-signature avatars, 1513-1518). The unreleased set
is no longer sold or part of UNLOCKALL/`unlockAll` (UNLOCKALL: 11,368 rewards). How the sets are decided, the caveats
("no shipped source" alone would wrongly catch Witch and Bli-P, which the live server sold) and every exclusion:
docs/ECONOMY.md "Paid and unreleased content". Not tried on a device yet.

## Device test 2 (October 2026): "connecting" forever

Same phone (Samsung Galaxy S22, Android 16), build 2 (`d9a433f`: hook, headless, headless-engine, nativeonline, geo, bottile,
finder; `--game-log all`), **internet on**, installed over build 1 (same key). One run, logcat from LogFox.

### What worked

Everything up to the TS handshake, as predicted. Hook at +0.008 s, `args.txt is up to date` (with `-DataCenter mcvs`), server
on 127.0.0.1:51780, CRM document built; the native online SDK was skipped twice (client World and TS World). Requests #1-#25
in the predicted order with no `datacenters` request: client session, LocalAnubis super session, QuickLaunch,
`lobbyconfigs ts`, Controller login, `connect game` (TS World created), the TS World's own Federation, CRM
`configs/users/me/game` 596 ms after the TS session, TS lobby login. **The TS World loaded `Levels/Menus.level` with no
`Fatal` and no `[McvsOffline] headless world:` line**: the device-test-1 headless fixes work. The native IAP library reports
`initialized: yes` without GaiaInit (this answers the open question of device test 1).

### The hang

* `#26 POST /authorize` on behalf of the player (the TS handshake: `Connection.ProcessHandshake` ->
  `OpenSessionForUser`), answered 200 in 0.0 ms. The game logged `[w2] {FedRequestHandler.cs}.SendAsync:48 | Request
  .../authorize took 5 ms` on the game thread at 953.755 and then **nothing at all, on any thread**, for 60 s (logs/game.log
  has exactly the logcat entries). For every earlier request a second line, `{RequestHandler.cs}.SendAsync:73 ... returned
  completed with code : OK`, followed; for #26 it never came.
* Watchdog: `STALL: no game-thread work item ran for 5940 ms; frame clock (totalTime) unchanged for 5004 ms`, then at 15 s
  `game thread 26748: 'Thread-22' state S wchan futex_wait_queue_me syscall ?`: the game thread was **asleep in a futex**
  (a lock or condition wait), not spinning, not in the network. Java stack: `"Thread-22" RUNNABLE` with no Java frames.
* The heartbeat says where: the last beat ran at 952.916, the frame clock last moved by 953.85, and the beat posted at
  about 953.86 (to `GameApplication.Context`, which raises `WorkItemAdded`) never ran. So the game thread blocked **in the
  frame that ran the TS handshake continuation, after the TS World's work items** (`World.UpdateUnhandled`: `ExecuteItems`,
  then `_Update`), in a wait that does not pump contexts. The #26 continuation had gone asynchronous and was queued on the
  TS World's context, which only that thread drains: hence the missing second line.

### Cause (leading hypothesis, not yet confirmed on a device)

The facts below are verified in the decompiled engine, the IL and libnativeengine.so
(`/home/user/mcvs-work/reports/device2-deadlock.md`, tags [V]); that this overlap is what put the game thread to sleep is an
inference (that report's [I], likelihood high): no device run has shown the game thread inside a Havok wait yet.

* `GameOptions_android.json` (profile `Specific`) turns on **multithreaded Havok physics** for the whole process
  (`PhysicsComponent.PhysicsMultithreaded = true`, the only override that turns it off is never selected), and GPU defaults
  turn on **deferred physics** (`DefaultDeferred = true`). The options are applied in `LoadGameDefinition`, before the client
  World exists. Every World's `PhysicsComponent` constructor passes `PhysicsMultithreaded` to the native constructor.
  `Deferred = !World.Headless && DefaultDeferred`: the client steps on a `LoadingThreadPool` thread
  (`PhysicsComponent.UpdateSimulation` -> `World.RunTask`), a headless World steps on the calling thread (the game thread).
* Native side: the `hkCpuThreadPool` and the `hkJobQueue` are **process globals**, created once (NE 0x37fab4, `[0x16ff440]`,
  `[0x16ff448]`); every multithreaded hkpWorld registers with that one queue and `PhysicsComponent_UpdateStep_private`
  calls `hkpWorld::stepMultithreaded(world, queue, pool, dt)`. The pool's `processJobQueue` and `waitForCompletion` take no
  lock and share one "processing" flag, one worker callback slot and one completion semaphore: **one stepping thread at a
  time**. The waits are `hkSemaphore::acquire` = `pthread_cond_wait`, i.e. `futex_wait_queue_me`.
* A World steps physics only while it plays a level. The TS World started playing `Menus.level` just before the handshake
  (about 53.7). From then on, every frame the client's step ran on a pool thread **while** the TS World's step ran on the
  game thread inside `w2._Update`, through the same pool and queue, with nothing serializing them (`WaitDeferred` only orders a
  World's step against its own previous one). Within a few frames a thread waits for a completion that never comes.
* Gameloft never ran this mix: their dedicated servers ran one World per Linux process and skip GameOptions entirely
  (`GameOptionPerformanceProfileComponent.OnCreate` returns on Linux), i.e. single-threaded, non-deferred Havok; the Android
  client has one World.

Which Havok wait the game thread sits in, and whether it sits in one at all, cannot be settled statically (the build 3
thread dump will show it); that the two steps overlap with no synchronisation is verified. **Ruled out** (same report and
`/home/user/mcvs-work/reports/device2-ourcode.md`): the context-pump mechanism (no game-thread wait in the frame loop pumps
contexts; `Join`, `WaitLoading` and `Send` have no callers; `DelayedPost` has none either), the HTTP continuation chain (no
blocking call), the loggers (`DeviceLogger_Log` is a bare `ret`; our bridge only enqueues), MenuComponent/SWF in the TS
World (both `[KeepInHeadlessMode(false)]`), the network (futex, not poll/recv), and **our own code**: everything of ours on
the game thread is bounded and was idle, our IAP P/Invoke first ran 33 s after the hang and takes no lock, and after the
hang our threads still JIT-compiled, allocated and made JNI calls (no runtime-global lock held). The headless patches are
not wrong; they let the TS reach code that had never run on Android.

**Not ruled out: the render path.** In `RenderThreadMode.Full` there is no managed cycle (the render thread waits for
`UpdateSignal`, which the game thread sets before its own wait) and the native render-queue lock is a spinlock, but it is
not verified that this phone runs Full. The GPU defaults in `GameOptions_android.json` are `enableRenderThread false`,
`renderThreadMode 0` (None); only the named GPU profiles (VeryLowGPU to High_Ultra) set `true`/`3` (Full). The S22
(SM-S901E, Adreno 730 per the device-test-2 logcat) is named by no rule (they list Adreno 3xx-6xx, Mali, PowerVR, Tegra and
a few models); it gets MidGPU only through the last rule, `MidGPU: CORES>1`, a catch-all whose evaluation is native and was
not checked. In None mode `Render()` runs on the game thread (`GameApplication.cs:883-895`), a path that was not analysed.
The build-3 `[boot] physics:` line prints `RenderThreadEnabled`/`RenderThreadMode` and settles it.

### Fix (build 3)

* **`physics`, a new mandatory patch** (Gameloft.Engine.dll), each site checked against an IL fingerprint of the whole
  verified method first:
  * P2: the `PhysicsComponent` constructor passes `McvsPhysics.UseMultithreading(this)` to `ConstructNative` instead of
    `PhysicsMultithreaded`. Headless (TS/GS) Worlds get a **single-threaded hkpWorld** (simulation type 2, `stepDeltaTime`,
    never registered with the global queue: `tbz w19` at NE 0x37fa8c), as on Gameloft's servers; the client keeps
    multithreaded, deferred physics. The final answer comes from `GameHooks.PhysicsMultithreading`, which also logs it
    (`[boot] physics: ...`); without McvsOffline.Server.dll the IL alone picks "multithreaded only for client Worlds".
  * P1: `PhysicsComponent.UpdateSimulationSteps` (the only caller of `UpdateStep_private`) runs inside
    `McvsPhysics.EnterStep()`/`ExitStep()`, a **process-wide gate**: no two Worlds ever step Havok at the same time. The
    wait is bounded (2 s, then the step goes ahead without the gate and a warning is logged), so the gate can never hang the
    game itself; `WaitDeferred` is always called outside it, and nothing that runs inside a step waits for the game thread
    (contact callbacks post to the World's context).
  * Settings for A/B runs (defaults = the fix): `embedded.physics.serverMultithreaded` (false), `clientMultithreaded`
    (true), `stepGate` (true), `stepGateTimeoutMs` (2000).
* **`waits`, a new default patch, hardening with no observed trigger** (Gameloft.Engine.dll): both
  `TaskExtension.WaitAndWork` overloads wait in 100 ms slices (`WaitAny(handles)` -> `WaitAny(handles, 100)`). `Post`,
  `Send` and `EnqueueDelayedItems` raise `WorkItemAdded` and native tasks call `NativeTaskAdded`, so ordinary work always
  wakes these waits. The slices bound the two state changes in the shipped code that raise no event: a context re-enabled
  by `World.OnLoadedScene` (`Context.Enabled = true`; only `World_Disposing` waits with contexts), and the native wake-up
  callback, which the `NativeTaskAdded` accessors install and remove with an unlocked check-then-act. They do **not** cover
  a context registered to the thread after the wait began (`Currents` is a snapshot, re-drained every slice), and
  `DelayedPost` has no caller in the game. Every call site pumps exactly what it pumped before (the non-pumping
  `task.Wait()`/`signal.Wait()` paths are unchanged), so no work runs where or in an order it did not run before. Not
  related to this hang: no pumping wait was active.
* Our code: the IAP status read now waits for the first heartbeat and stops after the first "yes"; the watchdog reports a
  heartbeat that ever runs on another thread than the game thread. No interference was found.

### Diagnostics added for device test 3

| What | Where to find it |
|---|---|
| **Thread dump** at the 15 s and 180 s STALL (`diagnostics.threadDump`, default true), on its own thread `mcvs-threaddump`, never waited for: (1) native view, no suspension: every thread's state, wchan and `/proc/self/task/<tid>/syscall` (futex address, mapping, words, timeout, pc), read with `PR_SET_DUMPABLE` raised and restored (the reason for "syscall ?"), plus a stack scan (64-bit installs; the S22 runs arm64) of the game thread and the threads that share its name and the Finalizer, through `/proc/self/mem` (a bad address is an error, never a crash), raw `lib+0x...` first, then named (`dladdr`, `mono_pmip` for managed code); (2) Mono's own managed dump of every thread (`mono_threads_request_thread_dump`, printed by the finalizer thread to fd 1, which points at a file for at most 10 s) | logcat `McvsOffline` lines `[threaddump] ...`, the header `Full thread dump:` on tag `mono` (priority E), `logs/bootstrap.log` (copied to Download/MCVS-Offline), `logs/threaddump-<time>.txt` |
| The STALL snapshot's game-thread line now reads the syscall too (`syscall 98 0x... (futex: waiting for a lock or condition)`) | logcat `[watchdog] STALL` |
| Physics decisions and the engine's threading choices, once per World | `[boot] physics: client World #1: Havok multithreaded ...; engine threading: PhysicsComponent.DefaultDeferred ..., GameApplication.RenderThreadEnabled ..., RenderThreadMode ...`, `[boot] physics: server (headless) World #2: Havok single-threaded ...` |
| Step-gate counters (entries, waits, longest wait, timeouts) | the `[status]` line, `physics: ...` |

### Expected log sequence in device test 3 (up to the main menu)

`adb logcat -s McvsOffline mono mono-stdout` or LogFox filtered on the game. Lines 1-8 are as in device test 2 (request
numbers included), plus the physics milestones.

1. `[embedded] MCVS Offline 0.1.0-dev embedded host starting`, `[crash] hooks: ...`, `[boot] +0.0 s MCVS Offline host
   started by the game`, `[logfile] ... exists, N bytes before this run` (bootstrap.log, game.log, server.log), `[gamelog]
   Gameloft.Logs levels: ...`, `args.txt is up to date`, `[boot] offline server listening at http://127.0.0.1:51780/`,
   `[diag] [mirror] ...`, `[crm] CRM document built: 1864 offline_store items ...`, `[diag] [exit] how the last 5 game
   processes ended`.
2. **New, before #1:** `[boot] physics: client World #1: Havok multithreaded (GameOptions multithreadedPhysics true,
   settings embedded.physics.clientMultithreaded true; step gate on); engine threading: PhysicsComponent.DefaultDeferred True
   (client physics on a loading-pool thread), GameApplication.RenderThreadEnabled True, RenderThreadMode Full` (the values are
   whatever the phone's GameOptions profile says: True/Full if the S22 gets MidGPU through the `CORES>1` rule, False/None
   if it keeps the GPU defaults; nothing has shown which yet).
3. `#1 .../datacenters/mcvs/urls` -> `[boot] client Federation: eve config (#1)`, `[watchdog] game thread is tid N ''`, `#2
   locate/auth`, `[boot] native online SDK init requested (... call 1): skipped`, `#3 POST /authorize` -> `[boot] client
   anonymous session`, `#4 users/me`.
4. `#5 .../mcvs/urls` -> `[boot] second Federation: eve config (LocalAnubis)`, `#6`, `#7` -> `[boot] LocalAnubisManager.Start:
   super session`, `#8`.
5. `#9 verify`, `#10 locate/matchmaker`, `#11` -> `[boot] QuickLaunch: Finder session`, `#12` -> `[boot] QuickLaunch:
   lobbyconfigs ts`, `#13 encrypt_token`, `#14` -> `[boot] Controller login of the client`, `#15` -> `[boot] Controller
   'connect game': creating the TS World`.
6. **New:** `[boot] physics: server (headless) World #2: Havok single-threaded (GameOptions multithreadedPhysics true,
   settings embedded.physics.serverMultithreaded false; step gate on)`.
7. `#16` -> `[boot] third Federation: eve config (TS World)`, `#17`, `native online SDK init requested (... call 2): skipped`,
   `#18` -> `[boot] TS World: game-server session`, `#19`-`#22`, `#23 configs/users/me/game` -> `[boot] first CRM config ...
   N ms after the TS session`, `#24 encrypt_token`, `#25 verify` -> `[boot] TS lobby login: the TS World now loads
   Levels/Menus.level`. About 1.5 s of silence while the TS loads its level (normal).
8. `#26 POST /authorize` on behalf of the player -> `[boot] TS handshake: session on behalf of the player (#26)`, and on
   mono-stdout `[w2] ... FedRequestHandler.cs}.SendAsync:48 | Request .../authorize took N ms`. **This is where device test
   2 stopped.**
9. **The test:** `[w2] ... {RequestHandler.cs}.SendAsync:73 ... /authorize returned completed with code : OK`, then the rest
   of the TS handshake, roughly in this order: `#27 users/me`, `alerts/me` -> `[boot] alert stream open (the TS handshake
   reached the player's session)`, the first `profiles/...` read -> `[boot] TS handshake: first profile read (Seshat)` (a new
   player: the root is `{}` and the sections are created), `users?device_id=` -> `[boot] TS handshake: accounts for this
   device`, the section creations and the game-profile save -> `[boot] first profile write (Seshat)`, `location/?ip=` ->
   `[boot] TS handshake: geolocation lookup answered locally`, `games/mygame/alias` -> `[boot] TS handshake:
   games/mygame/alias`, `configs/users/me`. No `[watchdog] STALL` line, no `physics step gate: ... stepping without the gate`
   warning.
10. The client loads Menus.level (no requests), shows the language prompt and the age gate, then the main menu; `[boot] quiet:
    no request for 10 s ...` once the menu is idle is normal. Within a minute: `[status] boot: ...; watchdog: ... N beats; ...
    physics: 2 Havok worlds built (1 server Worlds made single-threaded), step gate on: N entries, M waited (max X ms), 0
    timeouts; native IAP library initialized: yes`.

**If it still hangs** at step 9: `[watchdog] STALL` at 5 s (now with the futex syscall), at 15 s the Java stacks and then the
`[threaddump]` sections: `native view: dumpable 0 (raised to 1 for the reads), /proc/self/mem open, ...` with one line per
thread, `native stack of <game tid> (raw)` / `(named)`, the same for the `Thread-22` siblings and the Finalizer, then `Mono
managed thread dump via libmonosgen-2.0.so: complete after N ms` and one `[threaddump] "<thread name>"` block per thread. The
game thread is the `"<unnamed thread>"` block whose frames contain `Gameloft.Engine.GameApplication:UpdateWorlds`. Its top
frames name the wait (a `(wrapper managed-to-native) ..._private` engine call, `Monitor.Enter`, `ManualResetEventSlim.Wait`,
...); see `/home/user/mcvs-work/reports/device2-threaddump.md` §5 for how to read it. Then one A/B run with
`"embedded": {"physics": {"serverMultithreaded": true, "stepGate": false}}` in settings.json should reproduce the
device-test-2 hang (and confirms the cause); a hang **with** the defaults is something else, which the dump names. If the
`[boot] physics:` line says `RenderThreadMode None`, `Render()` runs on the game thread and the render path is the first
suspect.

## Device test 1 (October 2026)

Samsung Galaxy S22 (SM-S901E, Snapdragon 8 Gen 1), Android 16 (SDK 36), patched APK at `eb50af6` (default patches), the
original game uninstalled first, the data pack downloaded again by the game's own installer. Two runs, logcat captured
with LogFox, plus one tombstone.

### What worked

The hook ran at +0.4 s, `args.txt is up to date`, the server bound 127.0.0.1:51780, the CRM document was built from the
player's data pack, and every request that reached the server was answered 200 in under 8 ms. The game's own Fatal log
lines reach logcat as `mono-stdout` (Gameloft.Logs' ConsoleLogger); the shipped `res/raw/args.txt` (`-LogCategoryFilter
Fatal`) mutes everything below Fatal.

### RUN 1, internet on: "loading" forever

Requests #1-#5 only: eve urls (client Federation, datacenter known from the saved `datacenter` file), locate auth,
authorize anonymous, users/me, then `GET config/<cid>/datacenters` on a new connection (the LocalAnubis Federation, no
`-DataCenter` in the args), answered 200 at 793.607 s, and then nothing for 20 s (no Fatal, no ANR). In RUN 2 the next
request (#6, eve urls of the same Federation) came 73 ms later.

* **Cause, verified part.** Every hop between two Federation requests is a `GameSynchronizationContext` continuation
  (no `ConfigureAwait(false)` on the request path), drained by the game thread once per frame in
  `GameApplication.UpdateWorlds`. So after #5 the game thread stopped draining its queue, and only with the network up.
  `OnlinePlatformComponent.Init_private` (posted to the game thread right after #1, for every World that knows its
  datacenter) is the managed entry of the native online SDK: `OnlinePlatformComponent_Init_private` posts the native
  `GaiaInit` event, whose handler starts the native "Gaia Thread" (Gaia::Update over 18 service slots, each under a
  pthread mutex, glwebtools/libcurl work) against hard-coded Gameloft hosts (`eve.gameloft.com:20001`, gameoptions,
  sink, ingameads, igp). It returned (the #2-#5 continuations ran after it), so it does not itself block.
* **Cause, inference (medium-high).** A game-thread call into the native SDK waits for a lock or a network timeout that
  the Gaia/curl threads hold while they talk to the real, half-dead hosts; in airplane mode DNS fails at once and
  nothing waits. The exact waiting call is not known (the release build has no logging of its own there); the next
  build's watchdog names it if the stall survives (see below).
* **Fix.** Patch `nativeonline` (default): `Init_private` calls the native SDK only when
  `McvsOffline.GameHooks.AllowNativeOnlineInit` says so, which answers `settings.json` `embedded.nativeOnlineSdk`
  (default **false**) and logs each request as a boot milestone. If our DLL cannot load, the native call is skipped.
  The managed args now carry `-DataCenter mcvs`, so no Federation asks eve for the datacenter list (#5 disappears, and
  a first run no longer goes through `SetDatacenter` -> a second `InitFederation`); `lobbyconfigs` `cmd_args` already
  carry it. `Federation.WaitForConfig` (no timeout when `GetConfig` fails) only feeds `Init_private`, so with the patch
  it can no longer hold anything up, and eve always answers 200.
* **What the native SDK did and what offline play loses.** Everything the game does with Federation is managed C#
  (report 09 §1). The singletons the per-frame native calls read are created by `MainLoop.Start`, not by GaiaInit (checked
  in libnativeengine.so: `IapStoreComponent_IsInitialized_private` reads `[0x16ff078]+0x40`, set at `MainLoop_Start`
  0x3d518c), so skipping GaiaInit dereferences nothing null. Lost, all dead offline anyway: native Gaia sessions
  (Janus, Seshat, Osiris, Hermes clients), ETS tracking (sink), ads (glads, ingameads), IGP cross-promotion and news, the
  Iris GameOptions download (the bundled `GameOptions_*.json` stay in use), native CRM point-cut popups. Not affected:
  crash reporting (Crashlytics, a separate path). **Open:** whether the native IAP library initialises offline, with or
  without GaiaInit; `IapStoreComponent` waits for it (no timeout) before it registers, and the unified shop, including the
  VersusCoins items, waits for that registration. The status line now reports it (`native IAP library initialized:
  yes/no`, also a boot milestone). The real-money shop cannot work offline in any case (empty CRM `iap`).

### RUN 2, airplane mode: crash when the TS World loads its level

Requests #5-#26 went through LocalAnubis, the QuickLaunch Finder, the Controller and the TS World's own Federation, CRM
`configs/users/me/game` and the TS lobby login; 1.7 s later the TS World's level load failed:
`Fatal: {World.Loading.cs}.ExecuteLoadLevel:399` with `NullReferenceException at Game.InputSettingsComponent.OnStart
[0x00011]`, rethrown by `MoreAsync.FireAndForgetTask` on the game thread, `UpdateWorlds:1048`,
`CurrentDomain_UnhandledException:852`, then Mono's `exit()` (the tombstone is the Adreno driver crashing in `exit()`:
noise, not a separate fault).

* **Cause (verified in code and IL).** The in-process TS/GS are headless Worlds built from the same SceneComponents.tx as
  the client. A component is created in a headless World unless it is `[KeepInHeadlessMode(false)]`; `InputSettingsComponent`
  has no attribute, and its `OnStart` dereferences `World.LocalStorage`, which is null in every headless World
  (`LocalStorageComponent` is `[KeepInHeadlessMode(false)]`). In this release build `Component.Events.GetSafeAction` is
  `ldarg.0; ret` (the server build's try/catch wrapper was stripped), so one exception in any lifecycle event of any
  server-World component ends the player's process. `ErrorHandler(Args.Headless)`, `-Headless` and `-Server` play no
  part (template diagnostics only; read once in the GameApplication constructor).
* **Fix: mandatory patches `headless` (Game.dll) and `headless-engine` (Gameloft.Engine.dll)**, every site verified against
  the 1.17.32 IL first:
  * `InputSettingsComponent` gets `[KeepInHeadlessMode(false)]` (it would also reset the player's process-wide input
    sensitivity and invert settings from a server World);
  * `GameplayComponent`: the four `OfType<HudGamepadComponent>().FirstOrDefault().BindingTo*Preset()` calls (OnStart on
    every GS map load, OnStop at teardown, the two pause handlers) are null-safe (HudGamepad is dropped headless);
  * `FlameZoneComponent.BroadcastEnd` and `BacktrackTimeDistortionExplosion.FadeOutEffect`: `GetComponent<VfxAnimatorComponent>().TriggerEnd()`
    null-safe (BroadcastEnd would throw, and send its RPC, every frame);
  * `SoundManagerGameComponent` and `SoundGroupSnapshotComponent`, `GameInputManagerComponent`: server Worlds no longer touch
    the player's VoxManager (OnStop stopped every sound group but six) or poll the gamepad a second time per frame;
  * the safety net: `GetSafeAction` returns `McvsHeadlessSafeAction.Invoke`, which calls the event directly for client
    Worlds (unchanged, fail-fast) and, for headless Worlds only, catches the exception and reports
    `[McvsOffline] headless world: <Type>.<Event> threw, the rest of it is skipped: <exception>` (logcat mono-stdout, first
    200) and to `GameHooks.HeadlessComponentException` (bootstrap.log, boot trace). Each such line names a component that
    needs a precise fix.

  The headless audit (all 70 TS scene components, Menus.level, every PvP map minus ClientSide, all 877 templates) found
  no other definite crasher in the TS; the GS ones are the GameplayComponent and Vfx sites above. Not changed:
  `ChangeGraphicQuality` on headless level loads and `FireAndForgetTask` for headless loads (low impact; reconsider if
  device logs show them).

### The 0-byte bootstrap.log and server.log

Both files existed with 0 bytes although logcat had every line. The old `RotatingFile` set a `failed` flag on its first
exception and never said anything again, and it kept the file open for the whole process: Android's MTP server refreshes
a file's size for a connected PC only on `IN_CLOSE_WRITE` (AOSP `MtpStorageManager`: `sendObjectInfoChanged` is sent on
CLOSE_WRITE only), so a PC that saw the file created kept showing, and copying, 0 bytes. Static analysis cannot tell
which of the two happened; the replacement settles both: `SafeLogFile` queues lines (no I/O on the caller's thread) and
writes each batch with open, seek, write, flush and **close**; every failure names its stage and goes straight to logcat;
after 3 failures it continues in internal storage; at start it logs `exists, N bytes before this run`.

### Diagnostics added for device test 2

| What | Where to find it |
|---|---|
| The game's own log at every level (`--game-log all`, default for now: `res/raw/args.txt` without `-LogCategoryFilter`) | logcat `mono-stdout`; copy in `logs/game.log` (settings `gameLog.mute`, default `profile:debug`) |
| Unhandled-exception reporter, installed first in `Bootstrap.Init` (AppDomain, AndroidEnvironment, unobserved tasks). Separate budgets: up to 3 fatal reports (the first always) and up to 5 non-fatal ones, so unobserved task faults can never use up the crash report | logcat `F McvsOffline: FATAL unhandled exception ...`; `logs/crash-*.txt` (fsync'ed); unobserved task faults: `E McvsOffline: NON-FATAL ...`, `logs/exception-*.txt` |
| Boot trace: one `[boot] +12.345 s` line per milestone of the boot chain (recognised from the requests), the native-init and headless-World hook calls, failed requests, a `quiet: no request for N s` line during boot | logcat `McvsOffline`, `logs/bootstrap.log` |
| Game-thread watchdog: one heartbeat a second through the game's work queue; on a stall of 5/15/60/180 s, the game thread's kernel state, wchan and syscall, the busiest threads, the Java stacks of the game and UI threads (at 15 s), the server's last request | logcat `W McvsOffline: [watchdog] STALL ...`, `logs/bootstrap.log` |
| Status line every 60 s for 10 minutes: boot trace, watchdog, every log file's size, bytes written, drops and last error, native IAP state | logcat `[status]`, `logs/bootstrap.log` |
| How the previous processes ended (`ApplicationExitInfo`, Android 11+; ANR traces and tombstones saved) | logcat `[exit]` 3 s after start, `logs/exit-*` |
| A phone-readable copy of bootstrap.log, server.log, game.log and the crash files (Android 11+) | Files app > Downloads > `MCVS-Offline` |

All of it uses only members of the game's trimmed assemblies (a Cecil test resolves the 170 type references, 751 member
references and 8,256 body operands of the built DLL against `MCVS_REFS`, none missing, no linker stubs), never throws
into the game, and does no I/O on the game or UI thread beyond what the host did before.

### Expected log sequence in device test 2

Superseded by the device-test-3 sequence above (steps 1-8 are what device test 2 showed).

## 1. Implemented

| Area | What | Code | Protocol note |
|---|---|---|---|
| Core | HTTP/1.1 server on raw sockets (keep-alive, chunked, `Expect: 100-continue`, streams), router with re-dispatch, MiniJson, accounts and self-describing tokens, atomic writes with file and directory fsync, settings with merge-overrides, request/unknown-endpoint logging, GCBF/LZ4 data-pack reader | `server/Core` | [MODULES.md](MODULES.md) |
| AUTH | eve, pandora (locate, service-prefix aliases), authorize (anonymous, game server, on-behalf, transfer code), users, compliance, aliases, credential links, `encrypt_token`/`verify`, `IAuthenticator` | `server/Services/{Eve,Pandora,Auth}` | [auth.md](protocol/auth.md) |
| STORAGE | Seshat profiles with verbatim values, nested `include_fields`, deep merge, no ETag, 401-never-403, arrival-order lock, cache, backups, corrupt-file recovery (503, never "missing"), batch/backups/visibility/data endpoints, `IProfileAccess`, LAN seam | `server/Services/Storage` | [storage.md](protocol/storage.md) |
| CONTENT | CRM over the player's own preconfiguration (validated against every client cast), matchmaker `lobbyconfigs`, unlock coupons, local Iris assets, generated VersusCoins economy (1,864 entries), the Cosmetic crate (build 9: CRM cells per player, guard and latch) | `server/Services/{Crm,Matchmaker,Assets}`, `server/Content`, `tools/content-gen` | [content.md](protocol/content.md), [ECONOMY.md](ECONOMY.md) |
| MISC | Hermes mailboxes, Kairos alert stream, Olympus leaderboards with league groups, Osiris events/profiles, clans, wall, group chat, profanity, game_stats, BanTool, geolocation, tracking/marketing catch-alls | `server/Services/{Social,Messaging,Alerts,...,Misc}` | [misc.md](protocol/misc.md) |
| LIVE OPS | Weekly division seasons (17 division events, 100-entry season boards with rivals that grow and freeze), daily missions, weekly events, weekly modifier as CRM table overrides, CRM `expiry` for the client's refresh, culture-safe dates | `server/Services/Social/LiveOps`, `server/Services/Leaderboards/SeasonRivals.cs`, `tools/content-gen/liveops_tuning.json` | [LIVEOPS.md](LIVEOPS.md), [misc.md](protocol/misc.md) |
| Unlocks | `settings.unlockAll` through the inventory ledger (starts only once the game profile and the inventory section are stored, waits for the player's alert stream, backup, ordered batches with the merc unlock re-checked before each, `set_profile` alerts) | `server/Services/Unlocks` | [unlocks.md](protocol/unlocks.md) |
| EMBED | In-game bootstrap (game root via the game's own Java helpers, `args.txt` managed block with `-DataCenter`, device id, logcat, server thread); diagnostics (crash reporter, self-reporting log files, boot trace, game-thread watchdog with managed and native thread dump, game-log bridge, phone-readable copy, exit reasons); patcher (hook, headless, headless-engine, physics, nativeonline, waits, geo, bottile, finder, lan; `res/raw/args.txt` for `--game-log`; vendor-wide manifest permission renamed into the package namespace; AOT strip; ABI selection (every ABI by default, `--abi arm64-v8a` for 64-bit only); signatures (build 7); debloat (build 8: 44 dead manifest elements, Crashlytics/Fabric files, SDK start-up calls); raw zip rewrite; v1/v2/v3 signing); installer-data restore (saved CDN index, journal and preferences, size-only index for a complete `Data/`, background CRC pass, installer monitor) | `hosts/embedded`, `patcher` | [PLAYER-SETUP.md](PLAYER-SETUP.md), [INSTALL-OFFLINE.md](INSTALL-OFFLINE.md) |
| ADMIN | The in-game settings page (build 9): `LocalAccessGate` on every route, tickets and sessions, header-time body limits, log redaction; settings allowlist and schema, status, save-then-exit; backups in four pools, save bundle and transfer text, staged operations with probation; logs tail, zip and share; the page; the Android host side (share sheet, clipboard, restart, JNI table, mirror fix) and the `adminpage`/`adminlink`/`forum` patches | `server/Core/Http`, `server/Services/Admin`, `server/Content/admin`, `hosts/embedded/Admin`, `patcher/Patches` | [design/settings-page.md](design/settings-page.md), [PLAYER-SETUP.md](PLAYER-SETUP.md) |
| Hosts | Standalone net8 console host (prints the settings page's link at start); embedded DLL compiled against the game's trimmed Mono BCL (ILVerify-clean) | `hosts/standalone`, `server/McvsOffline.Server.Embedded.csproj` | [DEV-LOOP.md](DEV-LOOP.md) |

### How it was checked

`MCVS_REFS=<apk assemblies> MCVS_REQUIRE_EMBEDDED=1 MCVS_REQUIRE_REAL_CLIENT=1 scripts/build.sh`: net8 solution, embedded
build against the game's own BCL, then all tests. Result after the device-test-2 fixes and their review: **McvsOffline.Tests
485/485, McvsOffline.Embed.Tests 119/119, 0 skipped**:

| Tests | Count |
|---|---|
| Core (HTTP, router, JSON, accounts, settings, storage helpers, data pack, embedded-DLL references, libc SO_REUSEADDR, log files, boot trace) | 145 |
| AUTH | 64 |
| STORAGE | 83 |
| CONTENT (including the generator's own Python tests and the real data pack) | 73 |
| MISC | 110 |
| Unlocks | 8 |
| End-to-end conformance (real client) | 2 |
| Embedded host (including the crash reporter and its separate fatal/non-fatal budgets, the watchdog, the thread dump, the physics hooks and step gate, a Cecil resolution of every reference of the built DLL against the game's assemblies, and every P/Invoke typed for both shipped ABIs: no 32-bit `off_t`/`ssize_t` mismatch on armeabi-v7a) | 65 |
| Patcher (including the binary manifest rewrite, `res/raw/args.txt`, the device-1 and device-2 patches applied to the real Game.dll and Gameloft.Engine.dll, then executed and JIT-compiled on net8, and the IL fingerprints of the verified methods) | 54 |

**Real-client conformance** (the player's Gameloft.OnlinePlatform, Gameloft.Engine, Game, Gameloft.Templates and
Gameloft.Util loaded from `MCVS_REFS` into net8; mandatory in `build.sh` when the folder has them). Flows that ran
through the game's own code against the complete server, over HTTP:

- **Boot** (`Conformance/EndToEndConformanceTests`): eve `GetConfig` (status None, 7 urls); `LocateService` for 18
  services; anonymous `OpenSession`; `GetAccountInfo`; game-server `OpenSession` and on-behalf `OpenSessionForUser`;
  `GetAccountsForDeviceId` (`[]`); `CreateAlias`/`LookupAlias`; `AddCompliances`; CRM `GetCrmConfig("game")` on the GS
  session (`IsDevelopment=false`, `Matchmaking 1/0`, `RedeemCoupons=1`); `Crm.GetStandardConfiguration` +
  `StandardCrm.Data` (every client parser: 1,864 `OfflineStoreData` items, `IapStoreData`, point-cuts, fatigue
  groups, events, ads, game parameters) and the `iap` selector; R1 `GameProfileSection.Load` (new profile, null
  template); R2/R3 `ProfileSection.LoadSections` of the five TS sections; R4 `GameProfileSection.Save` with a dump
  written by the game's own Templates writer from the game's `DefaultProfile.tx`, then again at 1.4 MB; R5
  `SaveSections`; R11 language; R8/R9 currentMatch with the GS's own token; `EncryptedAccessToken` → `Verify` →
  `RoomUser.FromAccountInfo` on an HTTPS-forced LocalAnubis Federation; `lobbyconfigs` ts/gs through LocalAnubis
  `GameConfig.FindGame`, `Controller.GetConfigArgs` and `GameApplication.Arguments.FromString`; coupon
  `AssetsService.RedeemCoupon` → `Json.LoadArray` → `RewardHelper.CreateRewardItem`; **server restart** with a new
  client: same account and alias, R1 byte-exact at 1.4 MB, read back identically by the game's `TemplateReader`,
  sections persisted; `GetReadOnlySessionForUser` reading the player's profile from another game-server session.
  80 requests, all 200 on known routes.
- **unlockAll**: the grant starts after the real `LoadSections` (R3 creations) and `GameProfileSection.Save` (R4),
  once the real `AlertListener` is open (the granter's own readiness signal, checked); 11,334 ledger keys read by the
  TS's `IapStoreComponent.InventorySection`, all JValue integers in order, 4 `set_profile` alerts received by the real
  `AlertListener`, every key accepted by `RewardItem.Parse`.
- **AUTH** (`Auth/RealClientConformanceTests`): anonymous, game-server, on-behalf and LocalAnubis sessions; first-run
  calls; transfer codes; recovery through the client's own 401 handling after the server lost its tokens and accounts.
- **MISC** (`Misc/ClientConformanceTests`, now against the real AUTH): Hermes gifts and deletion, the Kairos stream,
  `LeaderboardData`, `SocialEvent`, social profiles, clans and the clan wall, the chat room stream, profanity,
  game_stats; the time-limited-event validator agrees with the game's `ParseTemplate` on 36 templates.
- **Embed**: our `args.txt` block through the native flattening and the game's real `GameApplication.Arguments`
  parser (`Embedded` / `QuickLaunch` / URL / super credential / device id / LAN host); the `geo` patch applied to the
  real Gameloft.Util and its `GetRegion` answered by our server; patches checked on the real APK (dry run); the real
  manifest round-trips byte for byte through the patcher's binary-XML code, and after the permission rename
  `aapt2 dump xmltree` is the original dump with exactly the three `glshare` uses renamed.

Also checked by hand: the standalone host with curl (boot sequence, byte-exact storage, CRM, `lobbyconfigs`,
lobby hand-off, coupons, geo, alerts with a pushed gift, unknown-endpoint logging, `unlockAll` after a restart, and a
new player's first load replayed request by request: R1, R2, the four R3 creations, R4, the alert stream, then a late
R3 `inventory` reset mid-grant); the patcher on the real APK: `apksigner verify`, `zipalign -c`, `aapt2 dump xmltree`
(every declared permission package-scoped) and `aapt2 dump badging` of the output; ILVerify on the embedded DLL
against the game's BCL (no findings).

### Review fixes (October 2026)

| Finding | Fix | Tests |
|---|---|---|
| unlockAll started at the first write under `_mcvs` (a new player's first R3), so the R3 `inventory` Set could erase `UnlockMerc_ALL_MAX` after it was written and the merc-dependent keys became alternate rewards | Trigger on the game-profile section Sets only, and grant only when the stored profile holds the game profile and the inventory section; not-ready accounts are retried at the next save; the ledger is re-read before each batch and the merc unlock rewritten first if it is gone (and heads every merge); the first batch waits for the player's alert stream; the backup now holds the game profile | `Unlocks/UnlockGranterTests` (first-load sequence, mid-grant reset, stream wait, selectors), conformance |
| The re-signed APK redeclared the vendor-wide signature permission `glshare.permission.ACCESS_SHARED_DATA`: `INSTALL_FAILED_DUPLICATE_PERMISSION` next to any official Gameloft game | `patcher/Manifest`: the pool string is renamed to `<package>.mcvs.glshare.permission.ACCESS_SHARED_DATA` (permission, uses-permission and the KeyProvider's `android:permission` together); report 08 §L corrected | `Patcher/ManifestPatchTests`, pipeline and real-APK tests |
| A `settings.json` with a syntax error was replaced by the defaults when the embedded host added its keys | `Settings.IsFallback`; `Save()` refuses for it; the host skips its save; an unreadable file is never written back | `SettingsTests`, `EmbeddedHostTests` |
| Mono's `SetSocketOption(ReuseAddress)` also sets SO_REUSEPORT, so a same-UID second listener could share 51780 | The embedded listener sets SO_REUSEADDR alone through libc (`SocketReuse`) | `SocketReuseTests`, `EmbeddedAssemblyTests` (libc imports) |

What the harness cannot show: Mono's HTTP stack (the client ran on net8's `SocketsHttpHandler`), anything native
(Gaia, JNI, the engine's GameObjects), the Worlds themselves (no TS/GS World ran), timing on a phone. Device test 1 covered
the first part of the boot on a real phone (see above).

## 2. Known gaps (by design or not yet built)

- **LAN (M3)** is experimental: guests must use the host's server for everything (topology A). Tokens issued by a
  guest's own server are unknown to the host (401, the log names the issuer); storage, mailboxes and alerts are not
  forwarded between devices (`IProfileStoreLocator` is the seam).
- **Live ops** use our own tuning: the original season length and rival strength are not in the client
  ([LIVEOPS.md](LIVEOPS.md)); permanent achievements are switched off in 1.17.32 itself; shard "mega events" are not
  generated (Arena-mode events are, as the rotating Special Events of build 15, [LIVEOPS.md](LIVEOPS.md) §8a). Changing
  the live-ops content while an event runs resets that event's progress.
- **Special Events** (build 15) are checked through the real client's code (event parsing, the Battle popup's box, the
  TS's choice for a room, the TS to GS hand-over) but not yet on a device: a Special Event match with bots, its rewards
  and the box's timers are on the device checklist ([LIVEOPS.md](LIVEOPS.md) §8a).
- The CRM `iap` catalogue is empty on purpose (it would start real Google Play purchases nothing can fulfil).
- A brand-new account's root GET is `{}` without the server-maintained fields (`credential`, `datacenter`,
  `created`) until its first save; every game reader defaults them (checked in the conformance harness).
- Scopes are recorded but not enforced; `auth.requireSuperPassword` is off by default (any `game:` credential may act
  on behalf of players).
- Native SDK calls (global device id, ads, ecommerce) have unknown formats: they reach the unknown-endpoint log.
- The DLC download path (inactive, `UseDlc=false`) cannot work with our `http://` locate answers.
- `tools/cdn-mirror` (mirror, verify, offline install) is in the repository; a separate data-pack decoder tool
  (`tools/datapack`, research report 11) is not, the server's own data-pack reader is in `server/Core/Content`.
- A rebuilt installer index (a `Data/` folder without Gameloft's index) checks sizes only; damaged content of the right
  size is accepted (run `tools/cdn-mirror/verify.py` on such a backup, or add a mirror's `pack.info`).
- Internet P2P (M4) is not started; of the preservation extras (M5) the CDN mirror and offline install exist.

## 3. Device-test checklist (priority order)

Run the dev loop first ([DEV-LOOP.md](DEV-LOOP.md)): it needs no patch, and the server log on the PC shows every
request. Then the player build ([PLAYER-SETUP.md](PLAYER-SETUP.md)). Sources: the `remaining_risks` of
[verify-C1](research/verify-C1-args-redirect.md) to [verify-C7](research/verify-C7-integrity-patching.md) and the
modules' open issues.

### P0: does it boot to the menu

1. **args.txt is read** (dev loop). `adb push` to `Android/data/<pkg>/files/` works and the game reads a shell-owned
   file on Android 11-15; the native VFS opens the absolute path; the first `GET /config/.../datacenters` reaches the
   PC (verify-C1 §5). If nothing arrives: BOM, tabs, `Embedded` spelling, `SDFolder` on another volume.
2. **The embedded server starts** (player build). Confirmed on the S22 in device test 1 (hook at +0.4 s, server on
   127.0.0.1:51780, CRM built, args.txt block in place). Still to see: `[logfile] ... exists, N bytes` with N > 0 and the
   copies in Download/MCVS-Offline; a quick kill-and-restart binds 51780 again (no "SO_REUSEADDR not set" warning).
3. **The TS World loads within the timeouts.** Device test 1 (RUN 2): the TS reached its level load 3 s after the first
   request and failed 1.7 s later (the headless crash, fixed). Device test 2: the level load works, no headless-world line;
   the game thread then hung in the TS handshake frame (the physics race, fixed in build 3). Check the device-test-3
   sequence above from step 8 on: `RequestHandler.SendAsync:73` after #26, the rest of the handshake, the menu, no
   `[watchdog] STALL`. With the internet on, steps 3-7 must follow without a `[boot] quiet` line (true in device test 2).
4. **The 1 s CRM window.** The TS's first `GET /configs/users/me/game` must be answered within 1 s of the TS starting,
   or `IsDevelopment=true` leaks into that session (verify-C5). The document is pre-built at startup; compare the
   request's timestamp with the server's "CRM document built" line on a slow phone. Device test 1: 229 ms after the TS
   session (the boot trace now prints this and warns above 1000 ms).
5. **Mono transport.** `Expect: 100-continue` on the large R4 save; `fed_id%3A` vs `fed_id:` in paths (both accepted;
   the log shows which); the chunked `text/event-stream` read line by line (`GET /alerts/me` stays open); no HTTPS
   anywhere (all our URLs are `http://` with an explicit port) (verify-C3 §8, MISC notes).
6. **Native IAP and online SDK.** The native online SDK (GaiaInit) is off by default now (`nativeonline`; turn it back on
   with `embedded.nativeOnlineSdk: true` to compare). Device test 2: `native IAP library initialized: yes` without
   GaiaInit. Still to see: the shop and the VersusCoins tab once the menu is reached. With "no", `IapStoreComponent` never registers and the unified shop (VersusCoins items included) cannot load: open the
   shop and the VersusCoins tab. If it hangs, the fallbacks are the report 04 §14.5 patch (raise LibInitialized and
   StoreRefreshed with an empty store) or `crm.iap=preconfig`. Also look for `service-prefixed path`, `locate of unknown
   service` and unknown endpoints such as `/users/me/approvals/` (verify-C2 §4.4-4.5, AUTH and CONTENT notes).
7. **First-boot gates.** Language prompt and age gate (`crm.skipAgeGate`); after the forced uninstall of the original
   game, the Java installer's data validation: build 5 restores or rebuilds its index from data on the phone
   ([INSTALL-OFFLINE.md](INSTALL-OFFLINE.md)); `qaTestingConfigs.txt SKIP_VALIDATION=1` stays the untested last resort
   (report 10 §4.3) (verify-C2 §4.6-4.7, EMBED notes).
8. **No 4xx on the first-install load path**, in particular none on `profiles/...` (a 403/404 there resets the profile).

### P1: progression is kept

9. **Save and reload.** Play, wait for the 5-minute autosave or a match end (R4 then R5 `200` in the log), kill the
   app, start again: same profile. `data/storage/profiles/<account>.json` grows; backups appear every 30 minutes.
10. **Match end on the GS** saves the result; the bot-match resume race (verify-C3 §4): a match result followed
    quickly by a resume GET must not restore the pre-match state.
11. **Bot matches.** Battle › Classic multiplayer goes to the GS and pays full rewards (trophies, MVP, merc XP) once
    PvP is activated; it starts at once, filled with 7 bots (`instantBots`) (verify-C4). There is no visible
    bot-match tile: `bottile` only affects the hidden PRACTICE tile (MainMenuElements row 13, `Displayed=false`), which
    the opt-in `crm.practiceTile` shows (placement and art untested). Tournaments (custom matches) are private matches:
    the GS never fills them with bots and they give no trophies, currency, MVP, agent XP or stats, by design; they
    need other human players (LAN is experimental and does not work end to end yet, PLAYER-SETUP §9), so use Classic
    for bots. Special Event is the game's Arena mode: live ops generates a rotating one (build 15, LIVEOPS §8a),
    filled with bots like Classic.
12. **The GS's Lobby round-trips** (`encrypt_token`/`verify` for its own super session, `GetRoomInfo`) never fail: a
    failure there plays the match and grants nothing (verify-C4 §4.1). Fed ids must match on both paths (§4.3).
13. **Matchmaking after a network change** (Wi-Fi or airplane mode toggled while the game runs), fixed by the default
    `finder` patch; drop it with `--patch nativeonline,geo,bottile` if it misbehaves (verify-C6 §2.2, EMBED notes).
14. **Divisions and leaderboards.** `SelfData` gives a rank in a 100-entry league group; the season end promotes or
    demotes once and the reward reaches the inbox; the rivals' pace is plausible against real trophy gains (build 5:
    "What to check in device test 5", [LIVEOPS.md](LIVEOPS.md)).

### P2: everything obtainable

15. **unlockAll.** On a brand-new player the log shows `waiting: no game profile saved yet` for the R3s, then the
    grant after R4 once the alert stream is open (no "no alert stream" warning); the TS receives `set_profile` on the
    player's alert stream and claims each batch, the mercs first; reward popups with 400 keys are acceptable; check
    whether the GS also diffs and double-grants ([unlocks.md](protocol/unlocks.md)).
16. **Coupons.** "Redeem code" shows under Settings → Account (`RedeemCoupons=1`); `UNLOCKALL` gives one inbox
    message of about 11.3k rewards (UI and save size untested; the split codes `UNLOCKMERCS`, `UNLOCKCAMOS`, ... are
    the fallback) (verify-C5 (b), CONTENT notes).
17. **The VersusCoins hub tab** renders the reward types we sell there (weapons, gear slots, mod tier 4, crates, VIP,
    packs) and pack names localise (verify-C5, CONTENT notes).
18. **Economy multipliers** sent as `*x` cells come back as integers in the game's typed tables;
    `DailyShop_Cosmetics.Type` really is the price currency (verify-C5).
19. **Developer menu** (`devMenu: true`): the 6-tap gesture opens `menu_cheats`; the TS sees `127.0.0.1` as IPv4 so
    the handshake reports a developer (verify-C5).
20. **Inbox.** A gift posted to the secured mailbox shows up and can be claimed and deleted; after a forced kill the
    `multipleConnectionDetected` notice does not kick the player (MISC notes).

### P3: performance and LAN

21. Startup and first-use time with JIT instead of the deleted AOT images (`--patch none` keeps the most AOT code);
    the cold 1.4 MB profile read (about 200 ms on a desktop) on the phone (EMBED notes, verify-C7 §8).
22. LAN (experimental): `gethostname()`/interface order and the `PublicHost` the `lan` patch picks; UDP 50034
    broadcasts without a MulticastLock; inbound TCP/UDP to a foreground host under Doze; CPU/RAM of one TS World per
    guest; template-injected Finder host (verify-C6 §7).
