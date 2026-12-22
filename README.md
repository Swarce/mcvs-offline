<div align="center">

<img src="art/branding/encore-logo.png" alt="MCVS Encore" width="460">

# MCVS Encore

**Modern Combat Versus, playable offline on Android and Steam, with your progress kept on your device.**

A preservation project for Gameloft's Modern Combat Versus (Android APK 1.17.32 and the Steam version).

No download: you turn your own copy of the game into the offline version on your PC.
[Android →](docs/PLAYER-SETUP.md) · [Steam →](docs/PLAYER-SETUP-PC.md)

![Platform: Android](https://img.shields.io/badge/platform-Android-3DDC84?logo=android&logoColor=white)
![Platform: Steam](https://img.shields.io/badge/platform-Steam%20(Windows)-1b2838?logo=steam&logoColor=white)
![Game: 1.17.32](https://img.shields.io/badge/game-1.17.32-555555)
[![Release: 1.10.1-rc.1](https://img.shields.io/badge/release-1.10.1--rc.1%20(build%2041)-brightgreen)](CHANGELOG.md)
[![CI](https://github.com/Swarce/mcvs-offline/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Swarce/mcvs-offline/actions/workflows/ci.yml)
[![License: MPL 2.0](https://img.shields.io/badge/license-MPL--2.0-brightgreen)](LICENSE)

[Quick start](#getting-started) · [How to play offline](docs/PLAYER-SETUP.md) · [Status](#status) · [Changelog](CHANGELOG.md) · [Architecture](docs/ARCHITECTURE.md) · [Roadmap](docs/ROADMAP.md)

</div>

---

## What is this

Modern Combat Versus needs Gameloft's online services to start, and those services are gone. The game itself still
ships everything else: its own match and menu servers, the bots, the rules and the rewards. Only the backend it talks
to, Gameloft's **Federation** service, is missing.

MCVS Encore reimplements that backend as a small C# server that runs **inside the game process**. A patcher adds it to
**your own** copy of the game, on your own computer. The result is an APK that plays fully offline: bot matches with
full rewards, progression saved on the device, and every item obtainable.

The repository contains no game files. You bring your own APK; the project brings the server and the patcher.

## Features

**Play offline**

- Boots to the menu and plays with no internet connection and no Gameloft servers.
- Bot-filled PvP matches that start at once, with full rewards and progression: **Battle › Classic multiplayer**.
  The game has no visible bot-match tile: its own "Practice" tile is hidden in the shipped data.
- **Special Event** in the Battle menu is the game's Arena mode (Havoc, Blitz, Competitive and other twists). Live
  ops generates one: a new mode every day at the daily reset, filled with bots like Classic, wins pay a Credits and
  VersusCoins bonus; the box shows the countdown to the next mode ([LIVEOPS §8a](docs/LIVEOPS.md)).
- Tournaments are the game's private matches: no bots fill them and they give no trophies, currency or agent XP, by
  the game's design. They need other human players, and LAN play is experimental and does not work end to end yet
  ([PLAYER-SETUP §9](docs/PLAYER-SETUP.md#9-lan-play-experimental-not-working-end-to-end-yet)); use Classic for bot
  matches.
- Live ops generated from the clock: weekly division seasons, daily missions and weekly events.
- Installs the game data from a backup, a copied `Data/` folder or a mirror, without Gameloft's download servers.

**Your progress**

- Progression, inventory and currencies saved on the device, with atomic writes, automatic backups and recovery from a
  corrupt file.
- An in-game **MCVS Encore page** for settings, save backups, logs you can share, and save export and import between
  phones without a PC.

**Everything obtainable**

- A VersusCoins shop for every item category.
- Unlock codes: `UNLOCKALL`, smaller split codes, `UNLOCKPAID`, and the opt-in `UNLOCKUNRELEASED`.
- The **Cosmetic crate**: a play path for the ~600 released items that never had a source in the game.

**Looks and compatibility**

- Graphics profiles (`auto`, `mid`, `high`, `ultra`), using Gameloft's own GPU profiles.
- A Settings menu without the tiles that cannot work offline, and on phones the Steam version's **PERFORMANCE** page
  (graphics, antialiasing, screen scale, frame rate limit up to 120, low resolution maps).
- **HD textures** from the PC (Steam) version, which has many textures at twice the phone's resolution: an ASTC pack
  for most recent phones (Galaxy S22 and newer), ETC packs for older GPUs. You build them yourself from your own Steam
  files; see [tools/hd-textures](tools/hd-textures/README.md).
- Targets Android 15, so Play Protect does not warn that the app was built for an older version of Android.
- The project's own launcher icon and a dark launch screen; optionally your own background for the game's data
  installer, kept outside the repository ([art/android](art/android/README.md)).

**Steam (PC)**

- The same offline server and patches on the Steam version, installed by one Windows program
  (`McvsOffline.PcKit.exe`): install, verify, status, uninstall back to the original files
  ([PLAYER-SETUP-PC.md](docs/PLAYER-SETUP-PC.md)).
- Bots that leave spawn and stay competitive at any frame rate (the game's own bots could not start moving on frames
  shorter than 1/60 s), and a frame rate setting from 30 FPS to unlimited.

**Opponents**

- Division leaderboards filled with rivals that keep their own names, emblems and progress for the whole season.
- About 2,000 hand-written player names for rivals and in-match bots ([names_curated.txt](tools/content-gen/names_curated.txt)).

**For tinkerers**

- A standalone server for a PC: run the unmodified game against it and watch every request.
- `settings.json` for the economy multipliers, unlock-all, the game's developer menu and more.
- Per-service protocol notes, a module guide and the full device-test history.
- Robust start: if another program holds the server's port, the game moves to a free one instead of hanging.

## Status

Current player build: **12**. The game works offline on a Samsung Galaxy S22 (Android 16): boot, bot matches, saves,
the shop, the MCVS Encore page and the HD textures. A few newer features are built and waiting for a phone test. Expect rough edges and keep your backups.
[docs/STATUS.md](docs/STATUS.md) has the detailed history of every build and device test.

| Goal | Status |
|---|---|
| Fully offline boot to the menu | Works (tested on a phone) |
| Bot matches with full rewards | Works (tested on a phone) |
| Progression saved on the device | Works (tested on a phone) |
| Shop and unlock codes | Works (tested on a phone) |
| Offline data install from a backup or copied data | Works (tested on a phone) |
| Live ops from the clock | Works (tested on a phone) |
| MCVS Encore page: settings, saves, logs | Works (tested on a phone) |
| Cosmetic crate | Built, waiting for a phone test (crates start on 2026-11-09) |
| Target Android 15 | Works (builds 10 to 12 installed and played on a phone) |
| Graphics profiles | Works (tested on a phone) |
| HD textures (ASTC and ETC packs) | Works: the ASTC pack on a Galaxy S22, at the same frame rate as the stock textures |
| Game Mode flags (Android 'game' patch) | Works (approved) |
| Project icon, launch screen, installer background | Works (build 25, tested on a phone) |
| Leaderboard rivals' names and emblems; generated bot names (optional) | Works (builds 28 and 29, approved); since build 30 the in-match bots use the game's own names unless `crm.botNames` is on (the first build-30 start turns a stored on off once; turn it on again to keep it) |
| Port fallback (busy port) | Works (build 26, approved) |
| Shorter Settings menu, Android PERFORMANCE page | Works (builds 19 to 24; no flash of the stock menu, tested on a phone) |
| PC (Steam) port | Works: install kit, offline start, bot matches with competitive bots at any frame rate (builds 13 to 27, tested on the owner's PC) |
| LAN multiplayer | Experimental: guests use the host's server for everything |
| Internet multiplayer | Planned: Epic Online Services P2P after LAN ([ROADMAP](docs/ROADMAP.md)) |
| Preservation extras | In progress: CDN mirror and backup verifier done; missing maps not started |

## Versions

MCVS Encore uses [Semantic Versioning](https://semver.org/spec/v2.0.0.html). Build 29 was the 1.0 release, 1.0.0; the
current version is **1.10.1-rc.1 (build 41)**, a release candidate of a fix for 1.10.0, not yet released. Every build handed
to a device test also gets a build number, shown next to the version: "MCVS Encore 1.10.1-rc.1 (build 41)". A new MAJOR version would mean that something you rely on
breaks: an APK that cannot install over the previous one, saves or settings that no longer read, a setting removed
without a migration, the settings page's API losing a field, or a PC kit that cannot install over or uninstall an older
install. That has not happened since 1.0.0. Every version and what it changed: [CHANGELOG.md](CHANGELOG.md). The rules,
the build number and the tags: [docs/RELEASING.md](docs/RELEASING.md).

## How it works

The game ships its own match and menu servers (Gameloft calls them the **Game Server** and the **Transaction Server**)
and can run them inside the app. What died is the online account backend, **Federation**: login, cloud saves, offers,
matchmaking and more. Because those servers load and save your profile through Federation, a local Federation server
gives full saves without changing the game's logic.

```mermaid
flowchart LR
  subgraph proc["The game process on the phone (no network needed)"]
    client["Game client<br/>(your patched APK)"]
    subgraph worlds["Gameloft's own servers, inside the app"]
      ts["Menu server<br/>(Transaction Server)"]
      gs["Match server<br/>(Game Server)"]
    end
    fed["MCVS Encore server<br/>(replaces Gameloft's Federation)"]
  end
  disk[("McvsOffline/ folder<br/>profile, settings, logs")]

  client <-->|local TCP and UDP| worlds
  client -->|HTTP| fed
  worlds -->|HTTP: load and save the profile| fed
  fed --> disk
```

The patcher adds the server DLL to your APK, hooks the game so the server starts first, applies a set of fixes, and
re-signs the APK with your key. Every patch site is checked against the exact code of 1.17.32 first; if anything
differs, the patcher stops without writing.

More: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (normative design) and the research notes in
[docs/research/](docs/research/).

## Getting started

### For players

The full guide, with every command: **[docs/PLAYER-SETUP.md](docs/PLAYER-SETUP.md)**.

You need:

- an Android phone with the original game (APK 1.17.32, a single APK, not split);
- a PC with the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0): Linux or macOS, or Windows with WSL
  (the build scripts are bash scripts);
- `adb`, with USB debugging on.

1. **Back up.** Pull your APK and the game's data folder (about 1.5 GB) to the PC. Android deletes the data when the
   original game is uninstalled.
2. **Build and patch.** Build the server against the libraries in your own APK, then let the patcher turn your APK into
   the offline APK. Back up the signing key it creates: updates must use the same key.
3. **Install.** Uninstall the original, install the offline APK, and restore your data backup before the first launch.
4. **Optional: HD textures.** Build an HD pack from your own Steam copy with
   [tools/hd-textures](tools/hd-textures/README.md) and push it to the phone
   ([PLAYER-SETUP.md](docs/PLAYER-SETUP.md) section 7, [INSTALL-OFFLINE.md](docs/INSTALL-OFFLINE.md)).

Keep your original APK unmodified. It is the only source for future patches.

### For developers

Requirements: the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and a bash shell. The embedded build
and the real-client conformance tests also need the `assemblies/` folder of your own 1.17.32 APK.

```sh
unzip -o mcvs.apk 'assemblies/*' -d mcvs-apk
MCVS_REFS="$PWD/mcvs-apk/assemblies" scripts/build.sh   # solution, embedded server DLL, all tests
scripts/run-standalone.sh --log-level debug             # Federation server on http://127.0.0.1:51780/
```

Without `MCVS_REFS`, `build.sh` builds and tests the net8 projects and skips the embedded build. The other test
switches are listed in `scripts/build.sh` and [docs/DEV-LOOP.md](docs/DEV-LOOP.md).

**Development loop.** The unmodified game on a phone, the server on a PC, one USB cable. Nothing is patched; every
request shows up in the PC's log. Step by step, including the `args.txt` the game needs:
[docs/DEV-LOOP.md](docs/DEV-LOOP.md).

Shared server code is C# 7.3 and must also compile against the game's trimmed Mono class library: no `async`/`await`,
no `HttpListener`, no Newtonsoft. The rules are in [docs/MODULES.md](docs/MODULES.md) and
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) §2.1.

## Configuration

Most settings can be changed on the phone, on the **MCVS Encore page** (Settings › Account › MCVS Encore, or the
MCVS Encore message in the inbox). Each setting there says when it applies.

Underneath, everything lives in `settings.json` (in the game:
`/sdcard/Android/data/com.gameloft.android.ANMP.GloftMVHM/files/McvsOffline/`; standalone: `./data/`). A few keys:

| Key | Default | Meaning |
|---|---|---|
| `unlockAll` | `false` | Grant every merc, weapon, gear slot, signature, camo, accessory and skin through your inventory |
| `economy.*Multiplier` | `1.0` | Credits, VersusCoins, XP and store-price multipliers |
| `graphics.profile` | `auto` | Graphics profile: `auto`, `mid`, `high` or `ultra` (after a restart) |
| `hd.enabled` | `true` | Install the HD pack in `McvsOffline/hd/`; `false` removes it at the next start |
| `admin.settingsMenu.trim` | `true` | The game's Settings menu without SOCIAL MEDIA, FORUM, CUSTOMER CARE (and MORE GAMES), centred |
| `admin.settingsMenu.performance` | `true` | Phones: the PERFORMANCE tile and page; Gameplay Settings without GRAPHICS SETTINGS and FRAME RATE LIMIT |

All keys: [docs/PLAYER-SETUP.md](docs/PLAYER-SETUP.md) section 8 (the in-game host) and the per-module protocol notes
in [docs/PROTOCOL.md](docs/PROTOCOL.md).

## Project layout

<details>
<summary>Folders and what they hold</summary>

```
server/              McvsOffline.Server: one source tree compiled twice (net8, and the game's trimmed Mono BCL)
  Core/              HTTP/1.1 server on raw sockets, router, MiniJson, accounts and tokens, durable storage,
                     settings, logging, data-pack reader (GCBF/LZ4)
  Services/          one folder per Federation service (Eve, Pandora, Auth, Storage, Crm, Matchmaker, Assets,
                     Social, Messaging, Alerts, Leaderboards, GameStats, ...), plus Unlocks and Admin (the in-game page)
  Content/           generated store catalogue, economy, live ops, unlock groups (ids and prices only); the page
hosts/standalone/    net8 console host: dev loop, LAN host, conformance target
hosts/embedded/      the in-game host: start-up, args.txt, diagnostics, page hooks, offline data install, HD installer
patcher/             McvsOffline.Patcher (net8 + Mono.Cecil): your APK -> the offline APK
tests/               McvsOffline.Tests (server, real-client conformance), McvsOffline.Embed.Tests (embedded host,
                     patcher, HD installer), McvsOffline.PcSpike.Tests (PC test kit)
tools/content-gen/   generator for server/Content from the decoded data pack (Python, standard library only)
tools/cdn-mirror/    mirror Gameloft's data CDN and verify backups against its CRC index (Python, standard library only)
tools/hd-textures/   PC textures to HD packs for the phone: the ASTC data pack or ETC packs (net8)
tools/pc-spike/      Windows test kit for the Steam version (one exe)
tools/art/           icon exporter and previews for the project's own art (Python, Pillow)
art/android/         the project's own launcher icon and launch-screen art (empty until drawn)
scripts/             build.sh, run-standalone.sh
docs/                architecture, status, guides, protocol notes, designs, research
```

</details>

## Documentation

| Document | What it covers |
|---|---|
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | The design (normative) and the build constraints |
| [STATUS.md](docs/STATUS.md) | What is implemented, how it was checked, every device test, the next checklist |
| [CHANGELOG.md](CHANGELOG.md) | Every version (1.0.0 is build 29) and what it changed |
| [RELEASING.md](docs/RELEASING.md) | The version scheme, what a version promises, the build number, tags and file names |
| [PLAYER-SETUP.md](docs/PLAYER-SETUP.md) | Building and installing the offline APK; the MCVS Encore page; logs |
| [PLAYER-SETUP-PC.md](docs/PLAYER-SETUP-PC.md) | Installing MCVS Encore into the Steam version with the PC kit; settings; logs |
| [INSTALL-OFFLINE.md](docs/INSTALL-OFFLINE.md) | Installing the game data without Gameloft's servers; the HD packs |
| [DEV-LOOP.md](docs/DEV-LOOP.md) | The unmodified game against the standalone server |
| [ECONOMY.md](docs/ECONOMY.md) | The offline economy, unlock codes, the Cosmetic crate, tuning |
| [LIVEOPS.md](docs/LIVEOPS.md) | Division seasons, daily missions and weekly events |
| [MODULES.md](docs/MODULES.md) | Module ownership, the module seam, core APIs, rules for code that runs in the game |
| [PROTOCOL.md](docs/PROTOCOL.md) | Index of the per-service protocol notes in [protocol/](docs/protocol/) |
| [ROADMAP.md](docs/ROADMAP.md) | Done, next and later |
| [PC-SPIKE.md](docs/PC-SPIKE.md) | The Windows test kit for the Steam version |
| [design/](docs/design/) | [Settings page](docs/design/settings-page.md), [Settings menu](docs/design/settings-menu.md), [Steam port](docs/design/pc-port.md), [Port fallback](docs/design/port-fallback.md), [Cosmetic crate](docs/design/economy-collector.md), [HD texture packs](docs/design/hd-textures.md), [HD installer](docs/design/hd-install.md) |
| [research/](docs/research/) | Reverse-engineering reports; where they disagree, the `verify-C*` notes are the checked result |

## Roadmap

Build 29 is the **1.0 release**. Build 30 smooths the match start and the results screen and ships the in-match bot
names off (the leaderboard rivals keep theirs). Build 31 removes the three `MCVS_Meta.xlsx` parses per bot during agent
selection, the main cost of the stutter every 5 s there (to be confirmed on a device). Build 32 makes the template reader
find a JSON object's properties with a dictionary: each bot's copy of the unlock-all profile at agent selection (about 4 s
each on the owner's phone, 27.7 s for 7 bots) and every profile load and reload (to be confirmed on a device). Build 33
(issue #21, FPS dips in combat on a 120 Hz phone) makes the heavy diagnostics opt-in (no thread dumps at hitches,
server.log at `info` instead of `debug`), adds a **Diagnostics mode (for bug reports)** switch that turns them on for 3
starts, logs a frame-time summary per match, more about the mid-match JSON normalizes and the physics steps' timing
by thread, and leaves out the match
server's periodic save of the profile during a match (the match end still saves it; setting "Save the profile during a
match", off by default). Whether the dips change is not confirmed on a device yet. Build 34 fixes the
per-match log lines of build 33 (one match per match server World instead of two, the last match's lines written when it
ends, the game thread's name), stops reporting a second harmless fault of the game's chat and alert listeners, and on
Android logs the phone's thermal status and CPU speed in the status lines, at each hitch and per match (to see whether heat
slows the saves down), and makes every profile save cheaper on both platforms: no sorted comparison of the whole profile
when the old and new texts are the same or differ in length, and no web encoding of the whole profile just for the game's
own log lines (setting "Faster profile saves", on by default; how much it saves on a phone is not measured yet). Build 35
(in progress) makes the bot spawn of a match cheaper: the bots that fill a match share one read of your profile, each with
its own copy, instead of reading it again for every bot (setting "Faster bot spawn", on by default; estimated at a few
tenths of a second of the 5.7 s pause in the owner's log, not measured on a phone yet), and times every step of the bot
spawn in the log to find where the rest of that pause goes. Its second part looked for a cheaper save at the end of a
match (the match server saves the whole profile twice there) and found no change that is safe for every match: the second
save is an independent save that acts as the retry when the first one fails, and it also saves the play time since the
first; so both saves stay,
and a new log line says at each match end whether the second save's profile was the same as the first's. Its third part
fixes the logs the owner's build-34 log found wanting: a status line when the game goes to the background (so the end of a
session is counted), thread lists in the first hitch report, UTC times with their zone in the exit history, a log line for
every error report written, one line naming every patch of the build that no other line named, and on Android each CPU
cluster's speed cap and the core the game ran on (to tell a phone holding its CPUs down from a game that does not need more).
Build 36 (in progress) works on the bots. Its first part makes every bot prefer an operator no other player of the match
plays, yours included, within the game's own rules (a short pool or the game's class rule can still give a shared one) (settings "Bots play different operators" and "Bots avoid your operator", on
by default): a bot changes its operator only while it is dead, and rarely one bot of a match repeats an operator of its own
team (setting "Chance of a repeated operator in a team", 0.02 per bot). The log gets one line per match with the bots'
operators, and once per start a line about the game's bot data, which the next parts (personalities, emotes, cheaper bot
profiles) depend on. Its second part gives every bot a play style and a temperament (setting "Bot personalities", on by
default): bots of one match behave differently from one another (aim still follows the game's difficulty for your level, only
spread a little inside each team with the team's average unchanged, and that difficulty's cover and target choices are kept;
how much the play styles change the bots' strength is not measured yet), and react to how the match goes. Its third part lets
bots use the game's emotes now and then (setting "Bot emotes", normal by default): an enemy bot may wave or sometimes laugh
after it killed you, ally bots may call out their ultimate, a capture or a thank-you; silence is the usual outcome, never
while you are fighting, and at most 3 emotes per minute for the whole match on "normal". The log gets one line per match
with the emote counts. Its fourth part makes each bot's profile from the game's own starter profile plus only what a bot uses
of yours (your operators with their levels, upgrades, weapons and gear, your rating and trophies) instead of a copy of your
whole profile (setting "Lighter bot profiles", on by default; checked at every match start, and build 35's copy when a check
fails). Bots stay as strong as before and wear skins and camos you own for their operator (setting "Bots wear different
skins", on); a different weapon is off by default (setting "Bots use different weapons"). This should shorten the pause when
a match with bots starts, but a pause of a few seconds remains. Not tried on a phone or on Windows yet.
Build 37 (in progress) showed the build number as the version: the page, the logs, the PC kit and save exports said
"MCVS Encore build 37" (no more "0.1.0-dev"); since build 40 they show a proper version, "MCVS Encore 1.10.0 (build 40)"
(see [Versions](#versions)). Saves and logs of older builds still import and read as before. Its first part
also prepares a redesigned settings page (the owner's choice, "Liquid glass"): main tabs with plain switches such as
**Dynamic bots**, which turns all the bot features on or off at once, and separate tabs for the fine values. No setting is
renamed or removed, so `settings.json` and saves stay compatible. The new page itself came in the second part. The third
part fixes what the owner's build-36 log showed: the emote "seen" counter (the owner saw the allies' Thanks, the log said 0),
a false freeze report while the game was in the background, the log copies in Downloads stopping for the session, a false
"edited outside the page" after the game's own settings save, a failed shop purchase reported as a crash, and misleading
counters; it adds the per-match cost of the bot features to the log, to find why combat frames were slower than in build 34.
Not tried on a phone or on Windows yet. The owner reports that the new page looks fine and performs well in the game.
Build 38 (in progress): the owner decided to keep the faster match start on. **Dynamic bots** now controls only how bots
play (operators, personalities, emotes, skins; off also turns the emote test off); the three spawn speedups moved to their
own switch, **Faster match start** (Gameplay, on by default): turning Dynamic bots off no longer brings back the
multi-second freeze when a match starts. A settings file saved with Dynamic bots off keeps its values: both switches show off
and one tap turns Faster match start on again. Its first part also fixes the bot log lines of the owner's build-37 log (the
"bot lives" count, the operators line taken at the match end, the probe's operator, the cost of the bot work with
personalities off), turns the once-per-start bot data line off by default, and times two more steps of the bot spawn. Its
second part makes the next bug report more useful: the log copies in Downloads are also made at once when the page restarts
the game, after each Save on the page and when the game goes to the background (each start's last seconds were missing);
the status lines carry the CPU speed of their window, a match's closing line names its map, one line per match gives the
time of any slow bot calculation, and the page sends one short report of how it ran (load time, layout, look, frame gaps;
nothing personal) when it closes. Not tried on a phone or on Windows yet.
Build 39 follows a tester's build-38 logs (a Galaxy S26 Ultra at 120 Hz, issue 21). More than half of each
bot spawn's pause was the game rebuilding each new bot's copy of its design tables several times: every part of the game in
this app gives that copy its own server cells one after the other. Its first part times and counts that work on the
`bots: CloseRoom` line, so the next log shows it, and adds two **experimental** settings, off by default, for a comparison
in the next bug report (Settings › Bot behaviour › Match loading): **Apply a new bot's CRM cells once** and **Find server cell
rows through an index**. Both give the same tables as the game in the tests; whether they shorten the pause on a phone is not
known until someone sends logs with them off and then on. Faster match start and the diagnostics mode do not turn them on.
Its second part fixes the logs that report found wanting: the watchdog no longer stays paused for up to 45 s after the
settings page closes (it missed a whole bot spawn and half a minute of a match), the physics step numbers are measured to the
microsecond instead of in 4 ms steps, the frame lines name the FPS cap, the status line comes every minute during a match (and once just after it),
the log copies and the page's report reach bootstrap.log, and a physics setting left over from an earlier test is named
plainly, with a one-tap **Reset physics to defaults** on the page (Settings › Advanced). A log line per match end says
whether a cheaper second save would have been right (nothing is skipped). Two small items that were in the public logs are
gone: the date the game asked for the notification permission, and the leaderboard bucket in request paths. Nothing new is on
by default. Not tried on a phone or on Windows yet.
Build 40 is version 1.10.0 (in progress). On Android it turns build 39's two CRM settings on by default, after a tester's
comparison on a phone (the bot spawn took about 510 ms instead of 890 ms, with no spawn hitch in 3 matches, against 3 of 3); a stored "off" of build 39 is
turned on once, and turning them off again stays. On PC they stay off and experimental. The log gets a short fingerprint of
each new design database, and the fixes of the tester's build-39 log report. Every version since the first build is now in
[CHANGELOG.md](CHANGELOG.md). Not tried on a phone or on Windows yet.
Build 41 is version 1.10.1-rc.1 (in progress), log fixes only after a tester's build-40 logs: the slowest CRM apply of a
match is shown with what came before it, and the fingerprints of design databases without server cells say that they only
count tables. The other fixes from that report are in too: clearer pause, resume and batching wording, the game thread marked
in hitch dumps, the databases after a bot spawn named the player's or a bot's, and singulars for 1. No setting or default
changes. Not tried on a phone or on Windows yet.

- **Next:** LAN multiplayer, then internet multiplayer through Epic Online Services P2P with join codes, and polish
  (quieter logs, GitHub Releases with the patcher and the PC kit, made from [CHANGELOG.md](CHANGELOG.md)).
- **Later:** more live content (seasonal events, store rotations), moving a save between phone and PC in one step, a
  match history page, and preservation extras (a full CDN mirror, maps from older builds).

Details: [docs/ROADMAP.md](docs/ROADMAP.md).

## Reporting issues

Bug reports from real devices are the most useful contribution. Please include:

- the player build (on the MCVS Encore page: the header, and Home), your phone model and Android version;
- what you did and what happened; for a hang, wait at least 60 seconds before closing the game, so the watchdog can log
  what it waits for;
- for stutters or freezes, turn on **Diagnostics mode (for bug reports)** (MCVS Encore page › Settings › System › **Diagnostics for bug reports**,
  build 33 and later) first, restart the game and play until it happens: for 3 starts the logs carry the request bodies
  and thread dumps of the first hitches;
- the logs. On the phone: MCVS Encore page › Logs › **Build**, then **Share** (the "Recent" scope stays under 8 MB).
  Without the page: Files › Downloads › MCVS-Offline, the files of the newest start. Prefer these files to a logcat: the
  system log carries the game's lines unredacted (the local access token among them). With a PC, only when asked:
  `adb logcat -s McvsOffline mono-stdout`.

Never attach your APK, game data, an HD pack or a signing key. More on logs: [PLAYER-SETUP.md](docs/PLAYER-SETUP.md)
section 6.

## Legal

This repository contains **no Gameloft files**: no APK, no assemblies, no decompiled code, no game data and nothing
derived from them, except generated item ids and prices. The build compiles against the libraries in the player's own
APK, the patcher modifies the player's own APK on the player's machine, and the server reads the player's own data pack
at runtime. HD packs are converted on the player's computer from the player's own files and must not be shared. The
`.gitignore` refuses binaries, data-pack and texture files (`*.f`, `*.ktx`), ETC HD packs (`mcvs-hd-*.zip`),
decompiled sources and signing keys.

Modern Combat Versus and all related names are trademarks of Gameloft. This is an unofficial, non-commercial
preservation project with no affiliation to Gameloft.

The project's own code and documentation are licensed under the [Mozilla Public License 2.0](LICENSE). The license
covers only this repository: it grants no rights to Modern Combat Versus or any Gameloft file, name or asset.

## Acknowledgements

- **Gameloft**, the original developer of Modern Combat Versus.
- [Mono.Cecil](https://github.com/jbevain/cecil), which the patcher uses to read and rewrite the game's assemblies.
- [ARM astc-encoder](https://github.com/ARM-software/astc-encoder) (Apache License 2.0), which `tools/hd-textures`
  runs to encode the ASTC data pack. It is not part of this repository.
- [ILSpy](https://github.com/icsharpcode/ILSpy), used in the reverse-engineering research.
