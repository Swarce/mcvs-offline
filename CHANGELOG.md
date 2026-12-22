# Changelog

All notable changes to MCVS Encore (formerly MCVS Offline) are listed here, newest first.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
Every version also has a build number, for example "1.10.0 (build 40)". Build 29 was the 1.0 release, so it is 1.0.0.
Builds 1-36 called themselves "0.1.0-dev" and builds 37-39 called themselves "build N". Their real versions are given below.
Every build installs over the previous one with the same signing key and keeps your saves and settings.
What counts as a breaking change, the build number and the tags: [docs/RELEASING.md](docs/RELEASING.md).

## [1.10.1-rc.1] - build 41 - not yet released

A release candidate of a fix for 1.10.0, on the `wip/b41` branch. Not merged to main and not tagged yet. Log fixes only: no
setting, no default and no game patch changes. Not tried on a phone or on Windows yet.

### Fixed
- Match logs now show the slowest CRM apply of each bot spawn and of the session: its time, its database, which bot, how
  many cells it looked up, whether it used the index, and the garbage collections during it. An apply of 20 ms or more gets
  a line of its own, with what ran right before it (at most 8 per start, and after that only a new slowest one). A
  tester's build-40 logs each had one such apply that the old lines could not explain. Inside a bot spawn these lines are
  written after the spawn's own line, so they do not add to its times, and an apply that a thread dump ran into says so.
- The CRM fingerprint lines of databases without server cells now say "table count only ..., nothing to compare". The bot
  spawn line lists them apart, and the status line counts how many were compared by content. The fingerprint values are
  unchanged, so they still compare with build 40's.
- The status line's fingerprint cells are the total, no longer shown as if they were the longest one's.
- The frame lines' count of samples taken before the FPS cap was known was one short: the first sample of a start has no
  gate reading and was in no count. It is now counted, and the line says how many of those samples had no gate reading.
- The status line kept the paused time of the MCVS Encore page but lost its reason after a match start ("paused: no frame
  samples"). It now keeps the page as the reason.
- The page's early resume line said "the page's last request was N s ago", but it measured the last lease renewal, which the
  page's report does not renew. It now says "the page's last lease renewal".
- With batching off, the bot spawn line and the status line say "(batching off)" instead of "batched 0, not batched 0".
- A hitch dump marks the game thread's block "(the game thread)" in the log, and its closing lines say whether that block was
  recognised.
- A new database after a bot spawn (a pair after every room in the tester's logs) now says whether it is the player's or a
  bot's, by comparing the game's own key of the database with the ones seen at the start and in the rooms. The key is never
  written to the log.
- "1 GS World candidates", "1 slow or large ones", "0 of 1 matches" and a few other counts now use the singular for 1.
- The settings line says whether each CRM value is the platform default. The once-only turn-on line no longer names build
  39 as the build before (any earlier build may have stored false).

## [1.10.0] - build 40 - not yet released

The version on the `wip/b40` branch. Not merged to main and not tagged yet. Not tried on a phone or on Windows yet.

### Changed
- Android: the two faster-match-start CRM options ("batch new databases" and "indexed apply") are on by default. In a tester's comparison on a phone (build 39) a match's bot spawn took about 510 ms instead of 890 ms, with no spawn hitch in 3 matches, against 3 of 3.
- Android: if build 39 stored them as off, they are turned on once. You can turn them off again on the settings page, and that choice stays.
- PC: the two options stay off and are marked experimental. They are untested on PC.
- The help texts of the two options now differ per platform.
- The version now shows as "MCVS Encore 1.10.0 (build 40)" in place of "build N" (builds 37-39). Machine fields carry "1.10.0+40".
- Saves, PC installs and logs of older builds are shown with their version, for example "MCVS Encore 1.7.0 (build 37)".
- The deliverables are named `mcvs-encore-1.10.0.apk` and `mcvs-encore-pc-kit-1.10.0.zip`.

### Added
- Log lines that fingerprint the CRM tables of each new database, to check that both modes give the same tables. The player's tables are always fingerprinted; the bots' only in diagnostics mode.
- More detail in match logs: the TS World's lifetime and its callers, and a count of TS Worlds in the status line.

### Fixed
- Log fixes from the tester's build-39 report: the frame-gate split counts only the samples that knew the FPS cap, one background line per page pause, clearer hitch-dump closing lines, every line limit counted, dump file names in UTC, plurals.

## [1.9.0] - build 39 - 2026-12-19

Not yet merged to main (PR #29).

### Added
- Two experimental options, "batch new databases" and "indexed apply". They are meant to speed up the CRM work of the bot spawn. Both are off by default and have not been tested on a device.
- A "Reset physics to defaults" action on the settings page.
- More detail in match logs: frame-rate cap, physics gate timings, a status line every minute.

### Fixed
- The watchdog pause for the settings page now ends as soon as the game runs again (Android).

### Security
- Logs no longer contain notification dates, leaderboard buckets, or free-text setting and request values (lengths only).

## [1.8.0] - build 38 - 2026-12-18

Not yet merged to main (PR #28).

### Added
- A "Faster match start" switch (on by default), separate from Dynamic bots. Turning Dynamic bots off no longer slows the spawn.
- Log copies in Downloads are now refreshed at exit, after a save and at a pause.
- Logging: when the settings page is hidden, it writes one session report line to the log (boot times, layout, errors, frame gaps).

### Changed
- The bots' data diagnostics line is off by default. It is turned off once if it was on; you can turn it back on.

### Fixed
- Correct "bot lives" count, emote and operator log lines, and several wordings.

## [1.7.0] - build 37 - 2026-12-18

Not yet merged to main (PR #27).

### Added
- A redesigned "Liquid glass" settings page: Home, feature tabs, fine-tune tabs, master switches.
- Appearance setting (glass, frosted, solid) and Motion setting (auto, full, reduced).
- Per-match cost counters for bot work.

### Changed
- The version label "0.1.0-dev" was replaced by "build 37". It is now replaced by proper versions.

### Fixed
- No false "edited outside the page" error after changing PERFORMANCE in game.
- A failed store purchase is logged instead of producing a crash report.
- No false freeze report while the game is in the background.

## [1.6.0] - build 36 - 2026-12-17

Not yet merged to main (PR #26).

### Added
- Dynamic bots: bots pick operators nobody else plays, have play styles and moods, send emotes, and use varied generated loadouts. Each part has its own switch and is on by default.
- A bots data diagnostics log line (`embedded.bots.dataDiagnostics`, on by default).

## [1.5.0] - build 35 - 2026-12-17

Not yet merged to main (PR #25).

### Added
- Faster bot spawn (on by default): the bots of one room share one read of your profile.

### Fixed
- Exit history (`[exit]`) times are now in UTC, marked with `Z`.

## [1.4.0] - build 34 - 2026-12-16

Not yet merged to main (PR #24).

### Added
- Faster profile saves (on by default): unchanged saves skip a slow step.
- Phone temperature and CPU speed in the logs.

### Fixed
- Each automatch was counted as two matches.
- A false exception report from the chat listener.

### Changed
- PC: the kit now redirects a sixth game DLL. Install over the previous build as usual.

## [1.3.0] - build 33 - 2026-12-16

Not yet merged to main (PR #23).

### Added
- "Diagnostics mode" for bug reports: detailed logs for 3 starts, then it turns itself off.
- Frame-time histograms per match.

### Changed
- The log file level defaults to info. A stored "debug" is changed once; you can set debug again.
- Thread dumps at hitches are off by default.
- The mid-match autosave is off by default. Progress is still saved at match end and when you leave, but a match in progress is lost if the game is killed. Turn "GS match autosave" on to restore the old behaviour.

## [1.2.0] - build 32 - 2026-11-11

### Added
- A stale profile lock left by a killed start is treated as released (on by default, can be turned off).
- Managed thread dumps at the first hitches, for diagnosis (on by default).

### Fixed
- The 27-second freeze on agent select and slow saves and loads.
- The 7-second wait at boot after a killed start.

### Changed
- PC: the kit now redirects a fifth game DLL. Install over the previous build as usual.

## [1.1.1] - build 31 - 2026-11-11

### Fixed
- Agent select: the game no longer parses `MCVS_Meta.xlsx` again for every bot; it is restored from memory. The agent-select freeze itself was fixed in 1.2.0.

## [1.1.0] - build 30 - 2026-11-11

First build named "MCVS Encore".

### Changed
- The game's page, button, inbox and texts now say "MCVS Encore". Folders, settings, codes and the package are unchanged.
- Bots in matches use the game's own names again. Leaderboard rivals keep generated names. A stored "on" is turned off once; you can turn it back on.

### Fixed
- Fewer hitches at match start and on the results screen.

## [1.0.0] - build 29 - 2026-11-07

The 1.0 release: the owner approved the open device checks on phone and Steam, except the Cosmetic crate, which they confirmed later with their build-30 report.

### Changed
- Rivals and bots use about 2,000 hand-written names. Every rival is renamed once.

## [0.24.0] - build 28 - 2026-11-07

### Added
- Gamer-tag names and emblems for leaderboard rivals; generated bot names.

### Fixed
- Rivals no longer show your own emblem.

## [0.23.0] - build 27 - 2026-11-06

### Added
- PC frame-rate limit setting.

### Fixed
- Steam: bots stood still at spawn at 60 FPS.

## [0.22.0] - build 26 - 2026-11-05

### Added
- Port fallback: if port 51780 is busy, another port is used.

### Fixed
- Endless loading screen when another program held port 51780.

## [0.21.0] - build 25 - 2026-11-04

### Added
- The project's own launcher icon and a dark red launch screen.

## [0.20.1] - build 24 - 2026-11-04

### Fixed
- ABOUT shifted right after returning from a tab.

## [0.20.0] - build 23 - 2026-11-04

### Changed
- ABOUT is centred on the phone (can be turned off).

### Fixed
- The PERFORMANCE title was drawn over its icon.

## [0.19.0] - build 22 - 2026-11-04

### Added
- "Lay out Settings before it is drawn" option, turned off automatically after a crash.

### Fixed
- MORE GAMES and FORUM flashed on return to Settings.

## [0.18.0] - build 21 - 2026-11-04

### Removed
- The Practice tile option. Old settings files still load.

### Fixed
- The one-frame flash of the stock Settings menu.

## [0.17.1] - build 20 - 2026-11-04

### Fixed
- The stock Settings menu came back after pressing Back.

## [0.17.0] - build 19 - 2026-10-30

### Added
- Phone PERFORMANCE page: graphics, antialiasing, screen scale, 90/120 FPS, low-resolution maps.

### Changed
- Shorter in-game Settings menu (can be turned off).

## [0.16.1] - build 18 - 2026-10-30

### Fixed
- PC: the PC game fixes were not active because the stock Game.dll was loaded.

## [0.16.0] - build 17 - 2026-10-30

### Changed
- Unlock codes arrive in batches instead of one huge inbox message. Own codes with more than 300 rewards are refused.

### Fixed
- Big unlock codes froze the inbox.

## [0.15.0] - build 16 - 2026-10-30

PC only.

### Added
- PC kit: a new `NOT VERIFIED` status (no start of MCVS since the install).
- PC kit: a leftover build-14/15 config is reported as `DAMAGED`.
- PC kit: `install` and `uninstall` refuse when a game DLL is a manually copied MCVS file.
- PC: a start marker file, `%TEMP%\McvsOffline\hook.txt`.

### Fixed
- PC: MCVS did not start after builds 14-15. Running install repairs it.

## [0.14.0] - build 15 - 2026-10-29

### Added
- Rotating Special Events in the Battle menu (on by default).
- Optional Practice tile.

## [0.13.0] - build 14 - 2026-10-29

### Added
- PC: clearer install status, crash capture, freeze dumps.

### Security
- Access tokens are redacted in every log.

## [0.12.0] - build 13 - 2026-10-29

### Added
- Android Game Mode support.
- Per-start log cleanup.
- PC kit for the Windows test round.

### Changed
- The Account menu shows only Redeem code and MCVS Offline (can be turned off).

## [0.11.0] - build 12 - 2026-10-29

### Added
- ASTC HD texture pack; the installer switches to it without Clear storage.
- The code is licensed under MPL-2.0.

### Fixed
- The HD installer no longer writes into the read-only hd/ folder.

## [0.10.0] - build 11 - 2026-10-28

### Added
- HD texture pack installer, with an action to remove it.

### Removed
- The experimental HD zip-mount probe.

## [0.9.0] - build 10 - 2026-10-28

### Added
- Graphics profiles.
- One-time notification prompt.

### Changed
- Targets Android 15.

### Fixed
- Play Protect "older Android" warning.

## [0.8.0] - build 9 - 2026-10-28

### Added
- The MCVS Offline settings page: status, settings, saves (backups, export, import), logs.
- The MCVSOFFLINE code.
- The Cosmetic crate (can be turned off).

## [0.7.0] - build 8 - 2026-10-26

### Removed
- Dead ads, Google and Facebook sign-in at boot, and the location permission.

## [0.6.1] - build 7 - 2026-10-26

### Fixed
- The kill-signature screen froze for 30 seconds after unlock-all.

## [0.6.0] - build 6 - 2026-10-25

### Changed
- 32-bit phones are supported again.

### Fixed
- Slow exit from the firing range.

## [0.5.0] - build 5 - 2026-10-25

### Added
- Offline data install.
- Live ops: seasons, daily missions, weekly events.

### Removed
- 32-bit (armeabi-v7a) support by default. It came back in 0.6.0.

## [0.4.0] - build 4 - 2026-10-25

### Added
- UNLOCKPAID and UNLOCKUNRELEASED codes.

### Fixed
- Unlock-all and shop crashes.

## [0.3.0] - build 3 - 2026-10-25

### Fixed
- Endless "connecting" (physics deadlock).

## [0.2.0] - build 2 - 2026-10-25

### Fixed
- Crash in airplane mode.

### Changed
- The dead online SDK no longer starts.

## [0.1.0] - build 1 - 2026-10-25

### Added
- First test build: offline server inside the game, APK patcher, unlock codes, settings file.
