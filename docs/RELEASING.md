# Versions and releases

How MCVS Encore is versioned, what a version promises, and how builds and releases are named.
The history of every version is in [CHANGELOG.md](../CHANGELOG.md).

## The scheme

MCVS Encore uses [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html): MAJOR.MINOR.PATCH.

- **1.0.0 is build 29**, the 1.0 release (the README's badge said "release 1.0 (build 29)" from then on).
- Builds 1 to 28 are 0.1.0 to 0.24.0. Build 30 is 1.1.0, build 31 is 1.1.1, builds 32 to 39 are 1.2.0 to 1.9.0.
- **Build 40 is 1.10.0.** The owner decided it (December 2026). Asked "Ship build 40 as 1.10.0, with build 29 as 1.0.0?",
  they answered "Use 1.10.0".
- Builds 37 to 39 used the bare build number as the version ("MCVS Encore build 37"). That was a misunderstanding of the
  owner's wish for proper versions. Builds 1 to 36 said "0.1.0-dev". Old saves, logs and PC installs that carry either
  label still read and import as before. Where the build is known, they are shown with its version: a save of build 37
  reads "MCVS Encore 1.7.0 (build 37)", one of build 36 "MCVS Encore 1.6.0 (build 36)". The table of old builds is in
  `McvsConstants.cs` and the patcher's `PcReportText.cs`; a test checks both against CHANGELOG.md. Since build 41 it also
  lists build 40 (1.10.0), for the places that store only a build number.

The table of every build and its version is in [CHANGELOG.md](../CHANGELOG.md): each entry reads "## [version] - build N".

## The build number

The build number stays. It goes up by one for every APK or PC kit handed to a device test, and is never reused.
Two builds that were handed out never share a version: a released version's contents do not change (SemVer item 3).

- People see **"MCVS Encore 1.10.0 (build 40)"**: the settings page (header, Home, About), the log's start lines, save
  exports, the PC kit's menu and `status`.
- Machine fields carry **"1.10.0+40"**: the build is SemVer build metadata, which version precedence ignores. This is the
  `version` of `GET /`, the status API and save bundles (`server.version`), the `Server: McvsOffline/1.10.0+40` header
  (`+` is a valid token character), and the PC kit's `install.json` (`installer.version`, the server's `serverVersion`).
  The status API also sends `semantic` ("1.10.0") and `build` ("40"); `install.json` keeps `serverBuild` ("40").
- The PC kit compares installs by build number only (`serverBuild`, a whole number): an install of an older build shows
  OLDER BUILD. An install made by the build-39 kit ("39") is OLDER BUILD for the 1.10.0 kit; install over it as usual.

## One source

- `Directory.Build.props`: `McvsVersion` (MAJOR.MINOR.PATCH: 1.10.0 in build 40, 1.10.1 in build 41), `McvsPrerelease`
  (empty for a release; "rc.1" for a release candidate, as in build 41) and `McvsBuild` (40, then 41). The tools' informational version is the version, "+" and the build ("1.10.0+40", a
  release candidate "1.10.1-rc.1+41"; no git commit after it). Their file version is `1.10.0.40` (`1.10.1.41` for build 41):
  a Windows file version is four numbers, so it never carries the pre-release.
- `server/Core/McvsConstants.cs`: `McvsVersion.Core`, `.Prerelease`, `.Build`, and from them `.Semantic` ("1.10.0"),
  `.Current` ("1.10.0+40") and `.Display`. The server DLLs cannot carry assembly attributes (the game's trimmed BCL), so
  the version lives there as constants. A test checks that both files agree, and that CHANGELOG.md's newest entry and the
  README badge name the same version.
- **The assembly version never changes.** The two server DLLs that ship (Android's and the PC one) are 0.0.0.0: the
  patched game DLLs and the PC `exe.config` name `McvsOffline.Server, Version=0.0.0.0`. The tools (the patcher, the PC
  kit) are 0.1.0.0, pinned in `Directory.Build.props`. A test checks both.
- The APK's `versionCode` and `versionName` are the game's (1173200, 1.17.32) and stay so.

## What a version promises (the public API)

The users are players and the people who install MCVS Encore on a phone or a PC. MAJOR goes up only when one of these
breaks:

1. **The APK installs over the previous one and keeps saves.** Same package name, same signing key. A new key would force
   an uninstall, and an uninstall deletes the saves.
2. **Saves and settings read as before.** The profiles in the `McvsOffline/` data folder, the backups, the save export
   file and the `MCVS-SAVE:1` text, and `settings.json` all read in every later version.
3. **No setting is removed or renamed without a migration.** A changed default that overrides a stored value has a
   documented once-only migration, and the player can turn it back.
4. **The settings page's HTTP API keeps its fields.** `/_mcvs/api/v1/` only adds fields, so an older page still works.
5. **The PC kit installs over the old install and uninstalls cleanly.** `install` updates any older install in place;
   `uninstall` restores the game folder byte for byte; the `status` and `verify` verdicts keep their meaning.

Also kept: the unlock codes and the in-game entry points (Settings > Account > MCVS Encore, the inbox link), the
supported game builds (Android 1.17.32, Steam 1.17.30), and the phones the APK runs on: minSdk 21 and both ABIs
(arm64-v8a and armeabi-v7a). Dropping one of these is a MAJOR change.

Not public API: log line formats and diagnostics output, internal patch ids, experimental or owner-only probes, the
developer tools, and the page's element ids.

**MINOR** is a new feature, a new setting, or a default change that can be turned off. **PATCH** is a fix only, with no
new setting and no default change.

## Tags and release candidates

- A release is an annotated tag `vX.Y.Z` on the merged commit on main.
- **1.10.0 (build 40) is handed out as it is**, by the owner's "Use 1.10.0": its version has no pre-release, though its
  branch is not merged yet. Release candidates start with the next version. A fix of build 40 is 1.10.1 (1.11.0 if
  it adds a setting or changes a default).
- From then on, a build handed out before its branch is merged is a release candidate: `McvsPrerelease` is `rc.1`, the
  version reads "1.10.1-rc.1 (build 41)" (machine fields "1.10.1-rc.1+41"), and it may be tagged `v1.10.1-rc.1`.
- **Build 41 is 1.10.1-rc.1.** It is a fix-only build after the handed-out 1.10.0 (log lines and their wording; no setting,
  no default change), handed out before `wip/b41` is merged. A later fix on the same open branch is 1.10.1-rc.2.
- A fix build after a handed-out build always gets a new version: the next `rc.N` while the branch is still open
  (1.10.1-rc.2 after 1.10.1-rc.1), or the next PATCH once the version was released (1.10.1, for a fix after 1.10.0). Its
  build number goes up as always.
- The final release of a release candidate clears `McvsPrerelease` ("1.10.1") under a new build number, even when its
  code is otherwise the same.
- No release tags (`vX.Y.Z`) are pushed yet; the stray `test` tag on the remote is not a release. Whether to tag the
  releases already on main (v1.0.0 for build 29 to v1.2.0 for build 32) is the owner's call. Builds 33 to 41 are on
  stacked branches (PRs #23 to #29, `wip/b40` and `wip/b41`); merge them with merge commits, not squash, so the commits they were
  built from stay in main's history and can be tagged.

## Names of the deliverables

From build 40 on, the files handed out are named by version:

- the APK: `mcvs-encore-1.10.0.apk`;
- the PC kit: `mcvs-encore-pc-kit-1.10.0.zip`, with `McvsOffline.PcKit.exe` inside.

A release candidate's files carry its pre-release: build 41's are `mcvs-encore-1.10.1-rc.1.apk` and
`mcvs-encore-pc-kit-1.10.1-rc.1.zip`. As no two handed-out
builds share a version, no two files share a name. Builds 33 to 39 were named `mcvs-offline-buildN.apk` and
`McvsOffline.PcKit-buildN.zip`; earlier builds by commit (`mcvs-offline-<commit>.apk`, `McvsOffline.PcKit-<commit>.exe`).

## For each new build

1. Bump `McvsBuild` in `Directory.Build.props` and `McvsVersion.Build` in `McvsConstants.cs`.
2. If the last version was handed out, set a new one in both places (`McvsVersion` and `McvsPrerelease`, `Core` and
   `Prerelease`): MINOR for a feature, a setting or a default change, PATCH for fixes only, MAJOR only for a break of the
   list above; on an open branch, the next `rc.N` (see release candidates above).
3. Add its entry at the top of CHANGELOG.md and update the README badge (in a shields.io badge a "-" is written "--", so
   a release candidate's badge reads `release-1.10.1--rc.1%20(build%2041)`).
4. Name the deliverables by version.
