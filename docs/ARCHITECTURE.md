# MCVS Encore — Architecture

Preservation project for **Modern Combat Versus** (Gameloft, Android, APK 1.17.32,
`com.gameloft.android.ANMP.GloftMVHM`). Gameloft's backend is gone; the content CDN still works.

Goals: fully offline play · full progression saved on the device · every item obtainable through
progression plus an optional unlock-all · bot matches · LAN/internet P2P.

All claims below are backed by `docs/research/` (reports `01`–`11`, plus the adversarial
`verify-C1`…`verify-C7` notes, which take precedence where they correct a report).

## 1. What the game already has (and what is dead)

| Layer | Status | Notes |
|---|---|---|
| Authoritative game logic: Transaction Server (TS: menus, meta, rewards, profile) and Game Server (GS: matches) | **Ships in the APK** | The same C# `GameServerComponent`, run as headless Worlds. |
| `ServerLocation.Embedded` dev mode (`Gameloft.Engine.LocalAnubis`) | **Ships, works in-process** | Lobby/Controller (TCP) + Finder (HTTP `localhost:51750`); `connect game` spawns TS/GS Worlds in the same process. |
| Netcode | **Ships** | TCP control frames + ENet UDP, 20 Hz, bots fill GS matches. |
| Game data | **CDN still alive** | Archived and verified with `tools/cdn-mirror` (report 10); the embedded host restores the installer's index from data already on the phone ([INSTALL-OFFLINE.md](INSTALL-OFFLINE.md)); decoder in `server/Core/Content` (GCBF/LZ4, crc32 names; report 11). |
| Gameloft "Federation" backend (eve, pandora, auth, Seshat storage, CRM, matchmaker `lobbyconfigs`, social/events, messaging, alerts, leaderboards, assets/coupons) | **Dead** (eve returns 404 for our client id) | **This is the only thing we reimplement.** |

The game saves **no** progression on the device. The TS/GS Worlds load and save the profile through
Federation storage, so a Federation emulator with correct storage semantics gives full persistence
with no game patch.

## 2. Components

```
server/        McvsOffline.Server — the Federation emulator (C#; one source tree, two builds)
  Core/        HTTP/1.1 server on TcpListener, router, MiniJson, accounts/tokens, storage engine, settings, logging
  Services/    one file/folder per Gameloft service (Eve, Pandora, Auth, Storage, Crm, Matchmaker, Social,
               Messaging, Alerts, Leaderboards, Assets, GameStats, Profanity, Misc catch-all), plus Unlocks and
               Admin (the in-game settings page: admin, admin-logs, admin-saves; design/settings-page.md)
  Content/     generated JSON (store catalogue, economy) produced by tools/content-gen; admin/index.html (the page)
hosts/
  standalone/  net8 console host: dev loop against a stock APK, LAN/community host, conformance target
  embedded/    Bootstrap compiled into McvsOffline.Server.dll for the game's Mono runtime
patcher/       McvsOffline.Patcher (net8 + Mono.Cecil): turns the player's own APK into the offline APK
tests/         unit tests, protocol tests, and a conformance harness that drives the REAL
               Gameloft.OnlinePlatform.dll (taken from the player's APK, never committed) against the server
tools/         content-gen (tables -> Content/), cdn-mirror (archive and verify the CDN data, offline install), pc-spike (WP0 Windows
               test kit for the Steam build, docs/PC-SPIKE.md), hd-textures (PC textures to an HD pack for the phone,
               docs/design/hd-textures.md), art (icon exporter);
               planned: datapack (decode GCBF/LZ4 + names)
art/android/   the project's own launcher icon and launch-screen art, embedded in the patcher (empty until drawn)
docs/          this file, protocol spec, setup guides, research/
```

### 2.1 Build constraints (important)

- **Shared code must compile for both targets**: `net8.0` (standalone, tests) and the game's
  **trimmed Xamarin.Android 10.3 / Mono BCL** (embedded). The embedded build references the
  shipped `mscorlib.dll`, `System.dll`, `System.Core.dll`, … from the player's APK (path given by
  `MCVS_REFS`; never committed) with `NoStdLib`.
- C# **7.3**. **No `async`/`await`** (does not compile against the shipped mscorlib; use threads,
  blocking I/O, `Task.FromResult`). Avoid APIs that the linker may have trimmed; prefer basic
  `System.Net.Sockets`, `System.IO`, `System.Threading`, `System.Text`, collections.
- **No Newtonsoft dependency** in shared code (the shipped copy is trimmed): use `Core/MiniJson`.
- **No HttpListener**: Mono's `HttpListener` rejects non-`localhost` Host headers for `localhost`
  prefixes (see verify-C6). Use our own minimal HTTP/1.1 server on `TcpListener`.

### 2.2 How the game reaches the server

Federation base URL: `http://127.0.0.1:51780/` (any non-80/443 port; `FormatUri` rewrites scheme
on default ports). One host at the root serves every service; `pandora/locate/{svc}` returns
`http://127.0.0.1:51780/<svc>/` (explicit `http://`, trailing slash: relative storage paths replace
the last segment of the located URL). The server must also answer `GET /` and tolerate `//config/...`.
51780 is the configured port (`settings.json` `port`); when it is busy at start, the embedded host binds another one
before it writes args.txt and every URL above follows it for that start (port fallback, `docs/design/port-fallback.md`).

Client boot arguments (`<GlfRootPath>/args.txt` = the folder that contains `Data/`; see verify-C1 for
the exact format — space/CR/LF delimited, no tabs, no BOM, case-sensitive enum values):

```
-ServerLocation Embedded
-AnubisCommand QuickLaunch
-EnvironmentSwitcherUrl http://127.0.0.1:51780/
-SuperCredential game:mcvsoffline
-SuperPassword mcvsoffline
-DeviceId <stable per-device id>
-DataCenter mcvs
```

`-DataCenter` makes every Federation (client, LocalAnubis, and through `cmd_args` the TS/GS Worlds) skip eve's datacenter
list (device test 1, STATUS.md).

The in-process TS/GS Worlds are built while `GameApplication.Args` = the **`cmd_args` from our
`matchmaker lobbyconfigs` response**, so those must repeat the eve URL and super credential:

- `lobbyconfigs/{cid}/ts` → `game.server_type = "ts"`, `cmd_args = "-Level Levels/Menus.level -ServerType ts -EnvironmentSwitcherUrl http://127.0.0.1:51780/ -SuperCredential game:mcvsoffline -SuperPassword mcvsoffline"`
- `lobbyconfigs/{cid}/gs` → `game.server_type = "gs"`, `cmd_args` **without** `-Level`.
- Values inside `cmd_args` must contain **no `-` and no spaces** (the Controller splits on `-`).

### 2.3 Two ways to run

| Mode | APK | Server | Use |
|---|---|---|---|
| **Dev loop** | stock, unmodified | standalone host on a PC; `adb reverse tcp:51780 tcp:51780`; `args.txt` pushed with adb | protocol work, logging every request |
| **Player build** | patched by `patcher/` | embedded in the game process | the actual offline game |

Embedded wiring (verify-C7): add `McvsOffline.Server.dll` to `assemblies/`; IL-patch
`NicePlaySDKDLL.OnInitialize` (reflectively invoked by `XamarinMainActivity.OnCreate` *before*
`MainLoop.Start`, Java `GameInstaller` and native init) to call `McvsOffline.Bootstrap.Init()`.
`Init()` starts the server thread and writes/merges the managed block of `args.txt` (native reads it
later, at `JNIBridge.NativeInit`). Delete `libaot-NicePlaySDK.dll.so` for each ABI kept (default: every ABI; `--abi arm64-v8a` drops the 32-bit `lib/armeabi-v7a`) (Mono "normal"
AOT mode falls back to JIT). Re-sign (zipalign + apksigner v1+v2). The native signature check has no
local effect; neutralising it is optional.

Mandatory IL patches for the in-process servers (device test 1, STATUS.md): `headless` (Game.dll) and `headless-engine`
(Gameloft.Engine.dll) keep client-only components out of the headless TS/GS Worlds (`InputSettingsComponent`,
`SoundGroupSnapshotComponent` get `[KeepInHeadlessMode(false)]`; null-safe HudGamepad and VfxAnimator calls; audio and
input singletons left alone) and turn `Component.Events.GetSafeAction` into a try/catch that applies to headless Worlds
only, reporting instead of ending the player's process. Mandatory `physics` (Gameloft.Engine.dll; addresses the leading,
not yet confirmed hypothesis for the device-test-2 hang): every multithreaded Havok world in the process steps through one
process-wide hkCpuThreadPool/hkJobQueue that serves one stepping thread at a time, and GameOptions_android.json makes every
World multithreaded (client physics deferred to a loading-pool thread). Server Worlds therefore get single-threaded Havok,
as on Gameloft's servers (`PhysicsComponent` constructor -> `McvsPhysics.UseMultithreading`), and every World's step runs
inside a process-wide, time-bounded gate (`UpdateSimulationSteps`); settings `embedded.physics.*` revert each part for A/B
runs. Since build 33 (issue #21) `embedded.physics.stepGateMode` is `always` (the default, the gate as before), `auto` (the
gate only once two multithreaded Havok worlds were built, a monotonic count from `PhysicsMultithreading`, so a client
`PhysicsComponent` rebuilt at a level load would start it; a step already running without the gate is waited for) or `off` (as `stepGate` false); no IL change: `EnterPhysicsStep` now answers true
for every step that is not a re-entry, so the patched `finally` always calls `ExitPhysicsStep`, which releases the gate
only when its thread holds it and counts the steps in flight, their hold time and the gate's waits by thread (the game
thread from the watchdog's heartbeat, or another thread), the overlaps, and per match (`physics: match N (...): ...`; since
build 34 written when the match ends, see Diagnostics in §3).

Recommended extra patches (all optional, `--patch`; the default set is `nativeonline`, `waits`, `geo`,
`finder`, `store`, `signatures`, `inbox`, `debloat`, `adminpage`, `adminlink`, `graphics`, `targetsdk`, `game`, since build 30
`crmtables` and `jsonnorm`, since build 32 `templates`, since build 33 `gsautosave` and since build 34 `fastsave`; `lan`, `forum` and `botmove` only on request; `--art` is a separate option):
- `crmtables` (default, build 30, Android and PC, one fingerprint for both, `patcher/Patches/CrmTablesPatch.cs`): every CRM
  refresh hands `Gameloft.Engine.Database.Changer` a new `CRMDatabaseChanger`, so the setter's reference test never held and a
  database with CRM cells re-read and re-parsed its whole file each time (MCVS_Meta.xlsx, 1.6 MB of JSON, ~34 MB of garbage per
  load): at the GS creation and the client's handshake reply of every match and on every return to the menu, because our CRM
  document always has MCVS_Meta cells. When the new changer holds the same cells in the same order
  (`McvsOffline.GameDataHooks.SameCrmChanges`), the setter stores it and raises `TablesLoaded` without `Load(File)`: the
  tables already are the file's rows plus those cells, and the typed tables and listeners rebuild as before. Any other case,
  and a missing server DLL, is the game's setter. Log: `[game] crm tables: <file> got the same CRM cells again (...)`.
  Build 31 also changes the private `Database.Load(path)` (`GameDataHooks.RestoreDatabaseFile`, `DatabaseFileParsed`):
  at the second parse of a file by a new database (empty `Tables`) its freshly parsed `Fields`/`Rows` are copied and kept
  (only plain cell values: string, number, bool, null); every later `Load` of that file, by any database, gets new copies
  of those arrays and goes on with the game's `OnTableLoaded(null)` (cells, `TablesLoaded`) instead of `AssetStream` +
  `Json.LoadObject` + `Populate`. The owner's build-30 agent selection parsed MCVS_Meta three times per bot: the GS adds a
  bot about every 5 s, the bot's new per-user database is parsed, and the static `PerUserDatabase.DatabaseLoaded` runs the
  handlers of all three Worlds on it in our single process (TS GameplayCRM, TS `CRMComponent` with the client's cells, GS
  GameplayCRM). `Database.Game_DataChanged` first forgets the kept files. Log: `crm tables: <file> restored from memory
  (...)`; status `database files N parsed, M restored from memory, K files kept`.
  Build 39 (a tester's build-38 logs: per bot 4 Meta restores and 3 full applies, the applies timed nowhere): three more
  methods, the same fingerprints on both builds. `Database.OnTableLoaded` calls `McvsCrmTables.ApplyBegin()`/`ApplyEnd()`
  around its `ApplyCRMTableChanges(Changer)` (`GameDataHooks.CrmApplyBegin/End`: count and Stopwatch time);
  `Database.Table.ApplyCRMTableChanges` starts with `TableApplyBegin()` and its `GetRowByFieldValue<string>(IndexField,
  CellRefValue)` becomes `McvsCrmTables.RowFor(this, IndexField, CellRefValue, fieldIndex)`: `GameDataHooks.CrmRowFor` answers
  from a per-thread map of the index column with `embedded.crm.indexedApply` (the first row per key, the key converted as
  the game's `TryConvert<string>` does, `Convert.ChangeType(cell, typeof(string), InvariantCulture)`; the second lookup of a
  column in a table apply builds it; a column the apply writes into, a null key or a short row: the game's scan), otherwise
  -2 and the game's `GetRowByFieldValue`, whose rows walked `CrmRowScanned` counts. `PerUserDatabase.GetDatabase(string,
  Credential, bool)`'s `DatabaseLoaded?.Invoke(args)` (the new-database branch) becomes `McvsCrmTables.RaiseLoaded(handlers,
  args)`: with `embedded.crm.batchNewDatabase` and `GameDataHooks.CrmBatchBegin`'s yes (every handler is
  `CRMComponent`'s or `GameplayCRMComponent`'s `PerUserDatabase_DatabaseLoaded`, which only set `Changer`, or a
  `ScheduleDataTableController` whose own database has another file) the database's new `mcvsBatch` field is set while the
  handlers run, and the Changer setter's new first branch stores each changer (the game's identity test kept), counts it and
  notes whether the game would have reloaded, without the reload; in a finally `Database.McvsFlushBatch` (new) applies the
  last changer once (`OnTableLoaded(null)` on the new database's untouched file rows, which raises `TablesLoaded`). A
  changer with a table named like `GamepadAimAssist` (the PC build's `Database.ApplyCRMTableChanges` sets a global flag from
  such a table) first applies what is pending and ends the batch. Settings both false by default in build 39 (an A/B; not
  members of Faster match start; the diagnostics mode does not touch them); since build 40 true on Android and false on PC
  (`SettingsSchema.ForPlatform`/`DefaultFor`, the host's `AddEmbeddedDefaults` writes the platform's value; on Android a stored
  false without `embedded.crm.defaultsVersion` is turned on once). Build 40: `RaiseLoaded` ends both its paths with
  `McvsCrmTables.Loaded(database)` (`GameDataHooks.CrmDatabaseLoaded`): a deterministic hash of the new database's final CRM
  tables (the ones its final `Changer` names: names, fields, row counts, cells in order; and the table count), one line per
  database outside a bot room (the player's), the bots' (on the `bots: CloseRoom` line, per kind with how many bots share
  each fingerprint) only in the diagnostics mode, a status part `crm fingerprints: …`; build 41: a database without CRM cells
  is marked `table count only` (its own group on the room line, counted apart on the status line). Build 41: each full apply's
  record (its time, the database named by the restore, parse or batch right before it on the same thread, where it ran, its
  cells and rows, indexed or scanned, the GC count change), read outside the timed bracket; the longest per room, per status
  window and per start, and a line per apply of 20 ms or more (at most 8 per start; past that, only a new longest of the
  start; inside a room written after the room's line, so its cost is not in the room's times). Build 41 review: a database's
  first Changer (the game's setter applies it right away, no Load) names that database; a fingerprint or a batch with no
  apply of its own names none; an apply that a thread dump capture overlapped says so. Log: the `bots: CloseRoom` line's `CRM applies N full (…;
  cells, rows walked, cells by index), the longest … (…), changer sets …, new per-user databases … (batched …, not batched …), per bot …`
  (build 41: `(batching off)` with the switch off); build 41: a fingerprint line after a room says `the player's (…)` or `a
  bot's (…)` by the game's key of the database (`PerUserDatabase.databases`, read by reflection; the credential is never
  logged), else `whose is not known`;
  `crm tables: <file>: a new per-user database's DatabaseLoaded handlers ran as one batch: …` or `… run one by one (not
  batched: <reason>)` (at most 20 per start); `crm tables: CloseRoom N: <n> lines not written (…); this room: …` when the
  per-start limits of the other crm lines hid some; status `crm applies: …`.
- `jsonnorm` (default, build 30, Android and PC, `patcher/Patches/JsonNormPatch.cs`): `ProfileSection.IsModified`
  normalizes the saved and the current profile text (parse, recursive sort, re-serialization) and a save evaluates it twice:
  four normalizations of the ~611 KB unlock-all gameProfile per save on the game thread (3-5 s blocks on the results screen,
  when Play is pressed and back in the menu). `Gameloft.Util.Json.NormalizeJsonString` is pure, so the last 4 results of
  inputs of 16 K characters or more are kept (`GameDataHooks.CachedNormalizedJson`/`RememberNormalizedJson`) and the same
  characters get the same string back: one normalization per save instead of four. Log: `[game] json normalize: N chars in X ms`.
- `templates` (default, build 32, Android and PC, one fingerprint for both, `patcher/Patches/TemplatesPatch.cs`; the first patch
  of `Gameloft.Templates.dll`, whose AOT image the patcher then drops like the others'): `JsonTemplateReader.ReadObject` bound each
  property with `BindNodes` (`HasName`, then `Add`'s conflict scan): k² name comparisons for an object of k properties. The
  unlock-all profile's `CrmStandardData.Inventory` has 11,368 keys (~129 million comparisons per read), and every bot at agent
  select reads the human's profile again (`MultiplayerComponent.CreateBotWithProfile` → `GetProfileTemplate` →
  `GameProfileSection.GetTemplate`), as does every profile load and reload. An object of 8 properties or more now keeps a
  `Dictionary<TName, TNode>` of its children (`McvsBind`: found → `MergeWith`, else `Add(child, false)`; attribute and null names
  take the game's `BindNodes`), and `ReadArray` adds without the conflict scan (`TArray.Add` names a new element `[Count]`).
  The tree is the shipped one node for node; every bot still gets its own. Pure IL; `ReadDefaultTemplate`, `LoadRoot` and
  `TObject.FromObject` also report their times (`GameDataHooks.TemplateRead`/`TemplateFromObject`, a `hooksMissing` latch). Log:
  `[game] templates: DefaultProfile.tx read in X ms (JSON A ms, nodes B ms); N objects of 8+ names indexed, the largest M names`,
  `templates: TObject.FromObject(GameObject) took X ms` (the save's writer), `templates: TObject.ToString("j") wrote N chars in
  X ms` (its text), and per profile save `[game] profile: save in the TS|GS|client World, for <the game methods on the stack>;
  FromObject X ms; N ms after the previous one, from its FromObject's end to this one's (...)` (build 40: it names its anchors; the read line of a profile text ends with `; for <callers>`);
  status `templates: N read (...)`; a template read inside another on the same thread (a base template) is
  left out of the outer read's time and counted once. Second part (build 32): the writer `DefaultConverter.ConvertToTemplate`
  (`McvsConvertBegin`/`McvsConvertAdd`), `TNode.Copy` (`McvsCopyAdd`) and `TNode.MergeWith` (`McvsMergeFrom`) no longer scan a
  `TObject`'s children per child: from the 8th child a `HashSet<TName>` (a `Dictionary<TName, TNode>` in MergeWith) of the
  children's names; a name in the set, a null name, any other node type and a merge whose child list changed under it (only
  possible when the tree is not a tree) take the game's code. A converter that returns a node already in a tree turns the
  writer's set off for the process (`TNode.mcvsShared`; none of the game's does). Tree-identical and `ToString("j")`
  byte-identical on the real DLLs of both builds (`RealTemplatesWriterTests`).
- `gsautosave` (default, build 33, Android and PC, `patcher/Patches/GsAutoSavePatch.cs`; issue #21): the match server's World
  (GS) gets `AutoSave = true` at its handshake, so `PlayerProfileComponent.OnUpdateOnline` saved every player's whole profile
  every `AutoSaveIntervalMinutes` (5) during a match, a few hundred ms of normalization and writing with an unlock-all
  profile, probably on the game thread (the build-33 `json normalize` lines name the thread). The match end (`GameplayComponent.OnMatchOverAsync`) and a player leaving (`SaveAndReleaseProfile`)
  save the whole profile anyway, after the result is applied (a close that finds the GS `GameObject` already disposed
  returns without saving: `GameServerComponent.CloseConnectionAsync`; to be checked on a device); what only the periodic save writes is the running match's
  live achievement and contract progress, lost only when the process dies mid-match. Once the game's condition holds,
  `Game.McvsProfileAutoSave.Allow(this)` asks `GameDataHooks.ProfileAutoSave`; on false the game's `ResetAutoSaveTimer()`
  restarts the 5 minutes and the method returns. False only for a GS World with `embedded.profile.gsMatchAutoSave` false
  (the default); the TS World's autosave and every other save are the game's, and a missing server DLL is the game's code
  (`hooksMissing` latch). One fingerprint per build for `OnUpdateOnline` (the bodies differ only in a source path string),
  one for `ResetAutoSaveTimer`. Log: `[game] profile: the GS World's periodic autosave is due: left out (...)`; status
  `periodic autosaves due: GS n, TS m (GS left out n, k this match; gsMatchAutoSave false)`.
- `fastsave` (default, build 34, Android and PC, `patcher/Patches/FastSavePatch.cs`; issue #21; the first patch of
  `Gameloft.OnlinePlatform.dll`): two kinds of work every profile save did whose result was known or never used. (1)
  `ProfileSection.IsModified` is `Json.NormalizeJsonString(SavedProfileString) != Json.NormalizeJsonString(ProfileString)`; with
  `jsonnorm` a save still computed one or two normalizations (260-384 ms each on the owner's S22 in build 33; two at the
  handshake and season saves, whose saved text was not, or no longer, in the cache). The patched
  getter reads the two texts once and asks `McvsFastSave.IsModified(this, saved, current)` → `GameDataHooks.ProfileModified`:
  0 (not modified) for the same text (ordinal; `NormalizeJsonString` is a pure function of its string, so the game's answer is
  false too), 1 (modified) for the gameProfile only (a `GameProfileSection`, or a type derived from it) when both are
  non-empty, their lengths differ and the longer has at least 16,384 characters, else 2: the game's compare on the same two
  strings (equal lengths with other characters, every other section whatever its length, small texts, a null or empty text,
  `embedded.profile.fastSave` false, a missing server DLL: `hooksMissing` latch). Normalized texts that are equal can differ in
  length only by formatting (whitespace, escapes, number or date spellings) the game's writers (`TObject.ToString("j")`,
  `ToCompactString`) do not produce for the same data; if it ever happens the answer adds a save of the same data (followed,
  as every gameProfile save, by `DoSaveProfile`'s standard, snapshot and matchers requests and `SaveSections`' merge) and
  never leaves one out. A text the game's Newtonsoft cannot read makes the game's compare throw (`DoSaveProfile` swallows it: no
  save); with the fast path a length change saves it (the game reads the gameProfile back with its `TemplateReader`, not
  Newtonsoft). Callers: `PlayerProfileComponent.DoSaveProfile` (every save of every World: TS, GS, the autosaves),
  `ProfileSection.SaveImplementation` (the second evaluation), `BinaryProfileSection.SaveImplementation` and the `SaveSections`
  filter (the standard, snapshot and matchers sections: the game's compare whatever their length; build 34 review: some are 16 K
  to 64 K characters on the owner's unlock-all profile). (2) The game URL-encodes the parameters
  of a POST three times: once for the body (`Parameters.Content`) and twice only for log lines (`Federation.SendRequest`'s "Send
  http request: ... with parameters {3}" and `FedRequestMessage.PrepareToSend`'s "Send POST request ... with parameters {2}",
  plus its DELETE twin), and `Gameloft.Log.Info` takes a string, so the encode, the formatting and the copy to logcat and
  game.log (cut at 8,192 characters) always ran: for a gameProfile save twice ~1.2 million characters. Those three
  `callvirt Object::ToString()` become `call McvsFastSave.LogParameters(parameters)` (same stack shape): the game's own text
  when `GameDataHooks.RequestLogParameters` answers null (at most 4,096 characters of names and values, the switch off),
  else `(not URL-encoded for this log line by MCVS Encore: 3 parameters, 624361 chars: data 624321 chars, ...)`, the names and
  lengths read through `RequestValue.StringValue`. The body, the GET and DELETE query strings and the error-path lines
  (`SendRequest failed ... with parameters`) keep the game's `ToString()`, so the request is the same byte for byte. One
  fingerprint for `get_IsModified` on both builds, one per build for the two state machines (`<SendRequest>d__70`,
  `<PrepareToSend>d__12`; source path strings and the error paths differ). The patched DLL loses its AOT image like every
  modified assembly. That image is expected to have been rejected already in build 33 (it references the modified
  Gameloft.Util; the patcher's note says Mono will reject it), so the JIT cost is expected to be close to build 33's; this is
  an inference, not seen on a device: Mono marks a stale image out of date lazily, when a method first needs the changed
  reference, so methods that ran before that point used AOT code in build 33 and are JIT'd now (on the device checklist). The
  APK no longer carries it (about 1.1 MB per ABI before compression). On PC `Gameloft.OnlinePlatform.dll` becomes the sixth redirected
  DLL (`McvsOffline\bin\`, a seventh codeBase; it was an unchanged witness of the build before). Log: `[game] json normalize:
  skipped: ProfileSection.IsModified of a GameProfileSection, 617825 chars saved and 624478 chars now: the lengths differ:
  modified, no normalize (fastsave); thread ...; for <callers>` (or `the same text: not modified, no normalize`, or `the same
  length, other text: the game's compare`; at most 60, texts of 64 K characters or more; two per modified save: `DoSaveProfile`'s,
  then `ProfileSection.SaveImplementation`'s), `[game] fastsave: a game log line got
  a summary of its request parameters instead of their URL encoding (...)` (the first 10); status `fastsave: IsModified of
  large gameProfile texts: a the same text, b other lengths (no normalize), c the game's compare; request log lines: n summarized (m chars
  not URL-encoded)`. Build 35 part 2 adds a diagnostic to the same hook, nothing else (no IL change, no answer changes): for each
  gameProfile section (a `ConditionalWeakTable`) `GameDataHooks.RepeatedText` keeps its last new text and compares the next one with
  it (ordinal), and notes when a save was checked against a saved text the previous save had not replaced yet (its POST not
  answered or failed: at the match end the GS World's CloseConnection save is checked before the match-over save's answer is
  handled). Log `[game] profile: repeated save in the GS World: its new gameProfile text is the same as the previous save's (...):
  a skip of this FromObject would have kept the same text; the previous save's text was not the saved one yet (...)` (at most 20);
  status `repeated saves: n new gameProfile texts after an earlier one of the same section: a the same as the previous (... of
  FromObject and ToString), b other; c checked before the previous save's text was the saved one (then d found it saved, e sent
  again)`. Neither that save's check nor its `FromObject` is changed: that save is an independent save that acts as the retry of a failed one and its
  merge carries the play time since the first save; no dirty signal proves the profile unchanged between the two (STATUS.md,
  "Build 35", part 2).
- `botspawn` (default, build 35, Android and PC, `patcher/Patches/BotSpawnPatch.cs`; the owner's build-34 log: the GS World
  spawned its 7 bots in one 5.7 s stall of the game thread, 1.9 s of it logged). `GameServerComponent.CloseRoom` (an async
  method whose continuation runs on the game thread) ends with `while (Bots.Count() < n) SpawnBot()`; `SpawnBot` picks a
  connected human and calls `MultiplayerComponent.CreateBotWithProfile`, which builds the bot's Player object from its
  template file and its profile object from `GetProfileTemplate(human.Profile)` = `GameProfileSection.GetTemplate()`, a fresh
  `JsonTemplateReader` read of the human's whole `ProfileString` (about 620,000 characters unlock-all) for every bot; the new
  tree becomes the bot's profile object's template (kept as its `Template`). (1) The patched `GetProfileTemplate` calls
  `Game.McvsBotSpawn.ProfileTemplate(section)` instead: `GameDataHooks.BotProfileKey` returns the section's `ProfileString`
  (the very string `GetTemplate` reads, by reflection) only inside a room's spawns on the room's thread, with
  `embedded.bots.fastSpawn` true and a text without an `@layers` directive (the reader would merge and release layer files);
  the helper then reads once with the game's `GetTemplate()`, keeps that read when no node of it has a `DeclaredBase` (an
  IL walk; a base would be a shared TemplateManager template or the read's own local template, with hot-reload events),
  and hands every bot, the first included, `TNode.Copy()` of it (the game's own deep copy; 'templates' makes it linear for
  objects, arrays keep the game's conflict scan). The kept read is never handed out, is loaded once per bot into a local
  (a `Mark` on another thread may clear the field meanwhile), and is dropped at the start and the end of every room and
  when `CloseRoom`'s own `catch (Exception) {}` runs (an exception in the loop: the room ends there, its line says so), so a
  new match or a changed profile (a new string) reads again. One bot costs a read, the check and a copy (more than the
  game's one read); 7 bots cost one read and 7 copies. A copy equals a new read of the same text
  node for node (names, types, values, order, parents, annotations); measured on net8 with the real assemblies a copy of a
  611,274-character unlock-all-shaped profile costs 57-74 % of a read (the arrays of more than 1,000 elements are about
  half of it). Without the server DLL, the switch off, outside a room or on another thread every bot gets the game's read.
  The Meta restores (4 per bot) are not touched: they are the three Worlds' `PerUserDatabase.DatabaseLoaded` handlers
  (`CRMComponent`, `GameplayCRMComponent`) setting their changer on the bot's new per-user database, each a load that raises
  `TablesLoaded`; which changer object the database keeps and the listeners' runs depend on them, so they are not provably
  no-ops. (2) Timing: `ldc.i4.s point; call McvsBotSpawn.Mark(int32)` (stack-neutral) in `CloseRoom`'s state machine (before
  `RemoveExtraHumans`, before the spawn loop, before and after `BalanceTeams`, and after the `pop` of its own `catch`), at `SpawnBot`'s start and after its
  `CreateBotWithProfile` call, and in `CreateBotWithProfile` at its start and around its calls (the Player object, the
  profile template, the profile object, `InitPlayer`, `AllSignatures`, the two `FinishCreate`, `InitBotPlayer`,
  `OnPlayerListChanged`); `GameDataHooks.BotSpawnMark` charges the time between two marks of the room's thread to the
  phase the first started (two `Stopwatch` reads, no allocation) and writes one line per room: `[game] bots: CloseRoom 1
  spawned 7 bots in 5694.3 ms on thread 'Thread-30' #23 (the game thread); profile template: 1 read of a 621276-char text
  (...), 1 check (...), 7 copies (...); embedded.bots.fastSpawn: ...; per phase, all bots together (...): <phase> <ms> (<entries>),
  ... (longest first); outside the bots: before the loop ..., the loop itself ..., BalanceTeams ...; inside these: CRM table
  restores 28 (...), CRM file parses 1 (...); GC gen0 +n, gen1 +m during it; a bot ... on average, the slowest bot 3 (...)
  (patch 'botspawn')` (at most 50 per process; a room an exception ended gets it at `CloseRoom`'s catch, `... up to an
  exception the game caught in CloseRoom ...`; a room that never ended at all gets it at the next room, up to its last mark);
  a bot of 1.5 s or more gets its own line with its phases (at most 3 per room, 20 per process); status `bot spawns: 1
  CloseRoom, 7 bots, 5694.3 ms (the longest room 5694.3 ms); profile template reads 1, copies 7; embedded.bots.fastSpawn true`. Fingerprints:
  the four changed methods and `GameProfileSection.GetTemplate` are the same IL on Android 1.17.32 and Steam 1.17.30; the
  Gameloft.Templates methods the equivalence reads are checked by the tests on both builds (`TemplatesReliedOnFingerprint`).
- `botmercs` (default, build 36 part 1, Android and PC, `patcher/Patches/BotMercsPatch.cs`, host `hosts/embedded/BotMercHooks.cs`;
  the owner asked for bots that each play a different operator). The game builds a bot's choices with
  `AiUtils.GetAllowedBotMercs` (the AI database's allowed bots the bot's profile has unlocked and displayed, arena
  restrictions, shuffled); `BT_Root.RefreshMercIdChoice` takes the first merc of that array whose class is not full in the team
  at the bot's first refresh in PreBattle and again only when `SelectedMercIsUnbalanced` says its class is held by 3 teammates;
  a dead character's merc goes on a cooldown (`AgentSelectCooldown`) and a spawn request for it is swapped for
  `FindNextAvailableMercId()` (the profile's displayed mercs by Xp) when the World is not offline (the headless GS is not).
  Three stack-neutral sites, each `ldarg.0; call Game.McvsBotMercs.X` before a `ret`: M1 at `GetAllowedBotMercs`' ret
  (`Order(int[], PlayerComponent)`: the host re-orders the game's array in place, a permutation that never adds or removes an
  id; the IL keeps the game's array unless the answer is an int[] of the same length), M2 at `SelectedMercIsUnbalanced`' two
  rets (`Clash(bool, BT_Root)`: the game's true stays true; the host may say true only while the bot is dead, once per death),
  M3 at `FindNextAvailableMercId`'s two rets (`Next(int, PlayerComponent)`: a bot's cooldown swap takes the first merc of M1's
  order not on cooldown when it is better than the game's; a human's call is unchanged). One `hooksMissing` latch for the
  three [NoInlining] forwarders. `BotMercHooks` reads what each player actually plays or is about to (`ConfirmedMercId`, set at
  a spawn and 0 after a death, and the pending pick: `PreselectedMercId` for the player, `MercId` for a bot) from
  `MultiplayerComponent.ActivePlayers` of the bot's World, and orders: the bot's own merc when no one else uses it, mercs no one
  uses, mercs used only by the other team, mercs used in its team (least used first), its own mercs on cooldown last (a stable
  sort, so equal mercs keep the game's shuffle). The match's one budgeted duplicate (`duplicateOperatorChance` per bot, decided
  once per bot when a bot of its team holds a merc of its pool and the player does not, memoized) goes first for the bot that
  drew it while the player does not use that merc (the use table counts the player's use apart), and its use is invisible to
  the others, so neither bot is pushed away; once the player takes that operator the duplicate bot ranks it like any other merc
  and re-picks at its next death. M2 asks `WantsRepick` against the pool M1 last saw for that bot: a
  re-pick only when its merc clashes (used by another player beyond the budget, or on its cooldown) and a different,
  non-clashing merc ranks better; never while the bot has a live character (PreBattle and the respawn wait run the same branch
  with a live one); at most once per death: a death is the character's identity and respawn count, or, when `BB.Character`
  is null, a new one once the bot was seen playing since the last re-pick (its `ConfirmedMercId` in any bot's look at the
  match, or a live character in M2). Why both M2 and M3: `OnCharacterUnspawned` restarts the respawn countdown (`TimeBeforeRespawning`, 7 s
  by default) at the death while the re-pick check runs every 2-5 s, so with the default the re-pick comes first; the
  difficulty row sets `TimeBeforeRespawning` (data), so M3 covers a shorter one. The game's members are bound once per process
  as cached delegates over 16 typed accessors the patch emits into `Game.McvsBotMercs` (`public static int MercId(object p)
  => ((PlayerComponent)p).MercId` and the like; `Delegate.CreateDelegate` over `Func<object, ...>`): the game's trimmed
  mscorlib on Android has `MakeGenericType`, `MakeGenericMethod` and `GetGenericArguments` only as throwing stubs
  (`EmbeddedDllResolutionTests`), so no delegate over the game's own types can be made in the host. No reflection, LINQ or
  allocation of ours per call; the game's own `ActivePlayers` enumerator is the only allocation. Per-bot state lives in a
  `ConditionalWeakTable` keyed by the bot's PlayerComponent; the match is the GS World (held by a `WeakReference`), closed
  at `MatchClock`'s period change or when a new GS World appears; a dead bot's refresh on a closed match's World gets the
  game's results and opens no new match. Since build 38 the operators line is one look at every player of the match's GS
  World at the match clock's period change (ConfirmedMercId, else the merc it is about to play), whatever the switch, with
  "snapshot at +N s"; a match closed by a new World keeps the last look a hook took. Off the GS World (`SceneExtentions.IsServer` false) every
  hook returns the game's result. Settings `embedded.bots.distinctOperators` (true; false = the game's order, the operators line
  still written), `embedded.bots.avoidPlayerOperator` (true), `embedded.bots.duplicateOperatorChance` (0.02, clamped 0-1),
  `embedded.bots.dataDiagnostics` (false since build 38; a stored true without `embedded.bots.dataDiagnosticsVersion` is
  turned off once by `EmbeddedHost.AddEmbeddedDefaults`). Log lines: one `bots: operators match N: Arc [...], Korp [...]; distinct n/7 bots;
  same-team duplicates ... (chance ..., granted ...); realized so far k of m matches (...); pool ...; re-picks while dead:
  clash j, cooldown k; cooldown swaps s (routed r); orderings ...` line per match (merc ids and team names only, the player's
  marked `player merc`; at most 200 per process), a status part `bot operators: ...`, and once per start a `bots: data` line
  at the first M1 call outside a `CloseRoom` loop for a bot with a team (the AllowedBots, BotDifficulty and PVPBots tables, the
  bot profile's merc counts, `AgentSelectCooldown`, `IsOffline` on the GS World, the bot's `TimeBeforeRespawning`, the
  `LoadExcel` table's columns, `DefaultProfile.tx`'s node count, text size, declared base and component types; plain
  reflection, each part on its own, timed). Fingerprints: the three methods and `RefreshMercIdChoice` are the same IL on both
  builds. `RealBotMercsPatchTests` checks every member the host reads on both builds' real assemblies.
- `botpersona` (default, build 36 part 2, Android and PC, `patcher/Patches/BotPersonaPatch.cs`, host
  `hosts/embedded/BotPersonaHooks.cs`; the owner asked for bots that feel different, at the same average strength: the aim keeps
  each team's average and the row's own knobs stay the row's; the behaviour knobs' effect on strength is not measured). The game's
  only per-bot AI input is its `BotDifficulty` row (`BlackBoardComponent.ApplyBotDifficulty`; BalanceTeams re-applies the top
  row to an all-bot team, the "Terminator" rule, kept); `LoadExcel` writes the blackboard table's columns as keep-on-respawn
  floats on a character change, a merc level change and a table refresh. Four methods change: `ApplyBotDifficulty` and
  `LoadExcel` call `Game.McvsBotPersona.Before(bb, site)` first and `After(bb, site, difficulty)` before every ret (5 and 1),
  `OnRespawn` (a reused character's respawn, after `ClearForRespawn`) calls `After(bb, 3, 0)`, and `BT_Root.OnUpdate` calls
  `Tick(root)` first. `Before` puts the game's own values back into the knobs the persona wrote and that still hold the
  persona's value (a knob the game wrote since, by its fast access or a cheat command, keeps the game's value and becomes the
  base), so the game's method writes over them; `After` reads every knob again as the base (a column the row does not have, such as the optional
  `TargetStrategy` or `StrafeDelay`, keeps the value put back: nothing compounds) and applies the persona: live = base ×
  factor × mood. The persona knobs: position behaviour (the `PositionBehavior` setter with the enum's values 1 Hunter, 2
  FollowHuman, 3 CaptureZone, 4 CaptureZoneThenHunt, never 0 Undefined; `SetBehavior`'s strings map to the same values, checked
  in its IL on both builds), danger/threat/proximity weights, sprint, sprint distance, path courage, panic threshold, target
  choice, strafe style and delay, cover on reload and heal, protect time, and the keep-on-respawn floats `CombatMoveSpeedCoef`
  (factor at most 1.0; no style sets it since the review fixes, as a capped factor could only slow a bot) and the three aim keys
  (written with `SetFloatValueKeepOnRespawn`). Once a difficulty row applied (a real difficulty and the aim key set), the knobs
  `ApplyBotDifficulty` owns stay the row's: cover on reload and heal (always written), target choice and strafe delay (written
  when the table has those columns, kept either way). A panic time the persona moves stays within 1-6 s or its data value,
  whichever range is wider. Personas are drawn once per match
  when the first bot with a team has a character (after BalanceTeams): styles without replacement inside each team,
  temperaments with replacement, a per-bot jitter (not on the aim or the strafe speed), an aim deviation within ±10 % whose team
  mean is exactly zero; at most one Hunter-behaviour bot per team of up to 7 bots in every mode (a sniper counts: the game forces
  it to Hunter; in a mode without zones the capped bots' CaptureZoneThenHunt falls through to hunting); the mood (cautious, confident,
  push) is decided once per life from the game's death count. Never touched: health, damage, mod tier, AiModPower, elixir,
  ability use, respawn delay; no CannotStrafe; FollowHuman and Protect only for an ally Bodyguard with
  `embedded.bots.bodyguard`. The patch also emits 55 typed accessors (bound once as delegates, as `botmercs`) and a static
  handler of `ZoneBasedMatchComponent.ZoneCapturedEvent` that the host subscribes for the GS World's match and unsubscribes at
  its end (captures per style). Per-bot state is keyed weakly by the blackboard; the tick caches per BT_Root whether it is on
  the GS World and otherwise samples a bot at most once per second (a new character, the kills), with no allocation per
  frame. Logs: `bots: personas match N` at the draw, `bots: persona results match N` at the match end, a status part.
  Build 36 part 3: the tick also runs part 3's pump (`BotPersonaHooks.Extension`, set by the host when `embedded.bots.emotes` is
  not off or the probe is on) when the time the pump asked for has come, whether or not the personalities are on, and reports
  each BT_Root's World at its first tick (`WorldSeen`); `TemperamentOf(bb)` gives part 3 a bot's temperament.
- `botemotes` (default, build 36 part 3, Android and PC, `patcher/Patches/BotEmotesPatch.cs`, host
  `hosts/embedded/BotEmoteHooks.cs`; needs `botpersona` earlier in the same run; a `--patch` selection without it is refused
  when the plan is made, `PatchPlan.CheckNeeds`). No AI uses emotes in the game (the HUD is the
  only caller of `CharacterEmoteComponent.SendEmote`). On the GS World `SendEmote` runs `SendEmoteRequest` locally (the server
  is its callee): the engine's limit of 3 per 2 s per character, the emitter's ultimate charge for AbilityStatus, then
  `BroadcastEmote`, which sends Hello, Laugh and VoiceLine to every client and GroupUp, AbilityStatus, Affirmative and Thanks
  only to the human players of the emitter's team; the broadcast leaves the GS only when it is not called while the GS
  executes an RPC (`RemoteUtil.ShouldInvoke`). No game method changes: the patch adds `Game.McvsBotEmotes` with eight latched
  handlers that forward the event args and a kind to `BotEmoteHooks.BotEmoteEvent` (the routed `CharacterComponent
  .CharacterDeathEvent`, `HealthComponent.DamageEvent`, `CharacterEmoteComponent`'s spawned, unspawned and emote events, built
  in IL with `World.AddHandler<T>`; `ZoneBasedMatchComponent.ZoneCapturedEvent` and `UpholdMatchComponent.TokenCapturedEvent`),
  the subscriptions (`HookWorld`/`UnhookWorld` on the GS World, `HookSeen`/`UnhookSeen` for the emote event alone on the
  player's World, `HookZone`/`HookToken` per match) and 39 typed accessors bound once as delegates; `SendEmote`,
  `SendEmoteRequest` and `BroadcastEmote` are fingerprinted (unchanged). The handlers only record and queue; the pump, called
  from part 2's tick on the GS World's game thread, polls the bots once per second (first spawn, ultimate charge, whether each
  bot's awareness saw a target) and sends at most one due emote; `Send` refuses outside the pump. The emote component is taken
  from its spawned event (the character found as the game does: the first `CharacterComponent` of its GameObject and its
  parents) and kept in a weak table. The reaction model (`BotEmoteHooks.Director`, pure, seeded): one bot at most per event; a
  silence-heavy draw (base chance × level × temperament × fatigue); per-bot cooldown and budget, match budget, a cap per
  rolling minute for the whole match (normal 3, ally first-person lines included), a minimum spacing, one ultimate callout per
  ally bot per 4 minutes; at send time alive first (`NeedHealing` reads the bot's health), no panic or healing need, no target
  seen in the last 1.5 s, the player without damage taken or dealt in the last 4 s (except a bot's reaction to killing the
  player, as long as the player has not fought since that death: damage within 0.5 s of the death still counts as the kill
  shot), a stale AbilityStatus (the ultimate used meanwhile) dropped; reactions to a kill start 2 to 3.5 s after it (the
  game's own kill voice line plays at once). Per-match state is keyed by the GS World (weakly) and closed at the match end or
  when a new GS World appears; every subscription is removed then. Logs: `bots: emotes match N` at the match end, the probe
  lines, a status part.
- `botloadout` (default, build 36 part 4, Android and PC, `patcher/Patches/BotLoadoutPatch.cs`, host
  `hosts/embedded/BotLoadoutHooks.cs`; needs `botspawn` earlier in the same run (a selection without it is refused when the
  plan is made), whose shipped-body fingerprint check it relies on;
  it checks `CreateBotWithProfile` as `botspawn` leaves it and `InitBotPlayer` as shipped, the same on both builds). Three call
  operands change, each with the same stack shape: `CreateBotWithProfile`'s `GetProfileTemplate` call becomes
  `McvsBotLoadout.Template` (the host's `Copy()` of the TemplateManager's `DefaultProfile.tx`, or `GetProfileTemplate`'s own
  two lines: `FromFile` for no profile, else `McvsBotSpawn.ProfileTemplate`, build 35's kept read); its `AllSignatures` call
  becomes `ldarg.1; McvsBotLoadout.Fill` (the host writes the bot built at L1, else the game's `AllSignatures`); `InitBotPlayer`'s
  `UnlockAllMercs` call becomes `McvsBotLoadout.UnlockAll` (for a generated profile, with `embedded.bots.cheapUnlock`, the host
  unlocks the displayed locked entries with `UnlockMerc` as `CheatUnlockAllMercs` does, without its `GetBuiltMerc` per spec; a
  negative answer is the game's call). One `hooksMissing` latch; 52 typed accessors bound once as delegates (as `botmercs`);
  three members set by cached reflection once per bot (the profile's protected `Xp` setter; only if DefaultProfile left them
  null, the profile's `mercs` field and the gears' inventory). Once per room (`GameDataHooks.BotRoomNumber`): the
  DefaultProfile check (no `DeclaredBase`, at most 20,000 nodes, PlayerProfile, League, Divisions and Gears components) and the
  player's summary (each merc entry and each gear a slot uses as a tree of the game's own converter,
  `TemplateActivator.CreateTemplate`, plus MMR, trophies, Xp, division trophies and league id); any failure: build 35's copy for
  the room, with the reason (a check that throws fails closed: `DefaultProfile.tx could not be checked (type)`). The fill locks
  every entry but "0" and relies on `InitBotPlayer`'s `unlockAllMercs` being true: both callers of `CreateBotWithProfile` pass
  `ldc.i4.1` on both builds (checked in the real-assembly tests). Per bot, phase 1 at L1 (before the profile object exists): new entries and gears by
  `TemplateActivator.CreateInstance` from the summary (nothing shared with the player's objects), each entry locked except "0",
  autoclaim 0, MasteryToClaim, New* and fragments emptied, weapons without repeats, skin and camo drawn from its own owned lists
  (`embedded.bots.loadoutVariety`), a weapon only with `embedded.bots.weaponVariety`; phase 2 at L2: the profile object's
  components checked, then the entries into the existing `Mercs` list (the property never assigned), the gears into the existing
  inventory, league, trophies, MMR, division trophies, Xp. A fault in phase 1 copies that bot; in phase 2 that bot keeps
  DefaultProfile's own values; either latches the session to the copy path, with one line. The room's part goes on build 35's
  `bots: CloseRoom` line (`GameDataHooks.BotRoomProfile`): `profile: generated (...)` or `profile: copied (reason)`; one
  components line for the first room of a session. `DisableSave` follows in the game's code, as before.
- `waits` (default, hardening with no observed trigger): the pumping `TaskExtension.WaitAndWork` helpers wait in 100 ms
  slices (`WaitAny(handles, 100)`). This bounds the two wake-up gaps in the shipped code: a context re-enabled by
  `World.OnLoadedScene` raises no `WorkItemAdded`, and the `NativeTaskAdded` accessors install and remove the native
  callback with an unlocked check-then-act. Not covered: contexts registered after the wait began, because `Currents`
  is a snapshot. `DelayedPost` has no caller.
- `nativeonline` (default): `OnlinePlatformComponent.Init_private` (the native "GaiaInit") runs only when
  `settings.json` `embedded.nativeOnlineSdk` is true; with the internet on, the native online SDK froze the boot.
- `geo`: point the hard-coded `http://ip.ecomapis.gameloft.org/location/` (TS handshake, 100 s timeout vs
  60 s handshake) at our server.
- No patch for the hidden SOLO/"PRACTICE" tile (MCVS_Meta `MainMenuElements` row 13, `Displayed=false`): build 21
  removed the dormant `bottile` (verify-C4 §6) and the CRM setting `crm.practiceTile`, which never made the tile visible.
  A stale `--patch bottile` is left out with a warning (`PatchPlan.Removed`). The full-reward bot match is Battle ›
  Classic multiplayer (GS quick match, 7 bots with `instantBots`).
- `store` (default, device test 3): `KillSignatureRewardItem.GetAvailableId` no longer dereferences its null list for
  sounds (unowned sound -> its id, random/other -> null), and the `GameUnifiedStoreComponent.SelectItems` availability
  filter runs in try/catch (an item that throws is skipped and reported through `GameHooks.StoreItemException`).
- `signatures` (default, build 7): `PlayerProfileComponent.GetSignatureAssetsList` looks owned/new ids up in a
  `HashSet<string>` (lists of more than 16 ids) instead of `List.Contains` per table row, and
  `GameOfflineStore.GetKillSignItems` builds the avatar/background list once per call instead of once per owned item
  (the kill-signature screen froze for minutes after unlock-all).
- `inbox` (default, build 17, Android and PC): up to build 16 a redeem code was one inbox message with all its rewards
  (UNLOCKALL 11,368); since build 17 the unlock codes go through the ledger, and the patch covers messages already in a
  profile and any other big message. Opening the inbox built every reward of every message on the game thread
  (`InboxComponent.GetObject` → `GenerateRewardsObjects` → `RewardItem.GetObject`), again on every constant frame of every 10th second. Now
  `GenerateRewardsObjects` (through the added `Game.McvsInbox`) builds at most 30 rewards plus every Gear reward (Flash's
  gear-inventory-full check), each in try/catch (a throwing reward is skipped and reported through
  `GameHooks.InboxRewardException`); `GetObject` adds `RewardsTotal`; the claim popup's `Concat(...).ToList()` in
  `ClaimRewardsForMessage` takes the first 30 (`ClaimRewardsForMessageRequest`, which claims every reward, is untouched);
  `RefreshUI` also needs 9 s since `lastRefreshUIDone` (one refresh per 10 s window); PC's
  `KillSignatureRewardItem.IsRandom` gets Android's null check. Witness `Game.McvsInbox` (`patches: … inbox yes`).
- `debloat` (default, build 8): third-party SDK pieces that are dead offline, without touching any game feature.
  Manifest (`patcher/Manifest/ManifestDebloat.cs`, binary-XML element removal in `BinaryXml`): 44 exact elements go
  (the 20 ad activities, dead Facebook/Google Sign-In/AppInvite/AppLinks/GMP activities, GCM receiver/service/permissions,
  install-referrer and boot/network/ApplicationSetUp receivers, the Crashlytics and Facebook init providers,
  `io.fabric.ApiKey`, the location and maxSdk-18 storage permissions, `<library moat-mobile-app-kit>`); every target must
  match exactly once or nothing is written. Files: `lib/*/libcrashlytics.so`, `fabric/*.properties`,
  `assets/crashlytics-build.properties`. Gameloft.Engine (`DebloatEnginePatch`): `Crashlytics.Start` returns at once;
  no push-token request (`ShouldRegister` false; `RegisterForRemoteNotifications` keeps only its local-alarm purge);
  Facebook and Play Games are not initialised at menu start (`SocialLib_private.Init` -> NotSent like an unsupported
  Sns; a login tap fails one frame later through `GameApplication.Context`, like a failed login). Kept on purpose: the
  IAP code, KeyProvider, local push and `RECEIVE_BOOT_COMPLETED`, FacebookActivity and the app-id meta-data, Google
  Analytics, VIBRATE/BILLING, all dex code and Bind*.dll (`targetsdk` later turns GA off in `classes.dex` and, from 31,
  takes its four components out of the manifest).
- `adminpage` (default, build 9): Settings › Account gets an "MCVS Encore" button. Game.dll
  `PlayerProfileComponent.GetAccountMenuButtonList` returns its list through `McvsOffline.AdminHooks.AccountMenuButtons`
  (one more entry, `customAction "mcvs_offline"`), and `ProcessAccountMenuButtonAction` first sends that action to
  `AdminHooks.OpenPage("account", World)`, which opens the settings page in the game's own browser with a one-time
  ticket ([design/settings-page.md](design/settings-page.md) §9.2).
- `adminlink` (default, build 9): Gameloft.Engine.dll `BrowserComponent.OpenUrl` first asks
  `AdminHooks.OpenIfPageMarker(url, this)`: the CRM inbox item's fixed link `http://127.0.0.1:<port>/_mcvs/ui/#news`
  (no secret) opens the page with a fresh ticket; every other URL runs the original body (§9.3).
- `forum` (optional): Game.dll `UIComponent.GoToForum` opens the page (`AdminHooks.OpenPage("forum", World)`, §9.4).
- `graphics` (default): Gameloft.Engine.dll `GameOptionPerformanceProfileComponent.OnCreate` passes the GameOptions_android.json
  text through `McvsOffline.GraphicsHooks.GameOptionsJson` before `GameOptionManager.InitializeGameOption` and reports
  `m_options` after `ApplyGameOptions` (the `[boot] graphics:` line). settings.json `graphics.profile` (`auto` = unchanged,
  `mid`/`high`/`ultra` = Gameloft's MidGPU/HighGPU/High_Ultra block as the only selection rule, no priority step;
  `hosts/embedded/Graphics/GameOptionsProfile.cs`); the process-wide world options `excludedLoadingLayers` and
  `reducedAiUpdateFrequency` stay at the MidGPU values unless `graphics.fullProfile`, because the in-process TS/GS Worlds
  share them. STATUS.md, "Build 10". (Build 10 also mounted an HD texture zip from here; the device test showed the
  renderer never reads a mounted zip, so HD textures are installed into `Data/` instead, below.)
- `lan`: P1 Finder prefix `"*"`, P2 cache a real `PublicHost` at `LocalAnubisManager.Start`, P3
  `ClientSettings.LocalAnubisFinderHost = Args.RemoteIp ?? PublicHost` (verify-C6).
- `targetsdk` (default, build 10; [research/target-sdk.md](research/target-sdk.md)): no IL. `targetSdkVersion` 29 ->
  `--target-sdk` (35 by default, or 36), so Play
  Protect stops warning "built for an older version of Android" (it warns more than 2 API
  levels below the device). Manifest (`patcher/Manifest/ManifestTargetSdk.cs`, attribute and element insertion in
  `BinaryXml`): `exported="true"` on every intent-filter component lacking it (after debloat: `XamarinMainActivity`,
  `IGPFreemiumActivity`, `LocalPushReceiver`), `allowNativeHeapPointerTagging="false"`, `POST_NOTIFICATIONS`, `<queries>`
  for VIEW/BROWSABLE http and https (InGameBrowser's browser lookup); at 36 also `enableOnBackInvokedCallback="false"`
  and `appCategory="game"`. From 31 the four Google Analytics components (`AnalyticsReceiver`, `AnalyticsService`,
  `AnalyticsJobService`, `CampaignTrackingService`) leave the manifest: GA is off (P12-P14 below), and a dispatch job or
  alarm build 9 left with the system survives the update and would start GA, whose init creates a `PendingIntent` with
  flags 0 (an `IllegalArgumentException` that kills the process on Android 12+). Layouts (`BrowserLayoutInsets.cs`): `fitsSystemWindows="true"` on the root of both
  `activity_in_game_browser` layouts, so the edge-to-edge settings page stays clear of the navigation bar (no v35 theme
  opt-out: it would hide the v31 launch-screen items). Fingerprinted on the shipped manifest and layouts; refused at 31+
  without `debloat`; `--target-sdk 29` leaves the manifest, layouts and `classes.dex` exactly as without the patch.
  The `PendingIntent` flags, dynamic receivers and Google Analytics need `classes.dex` edits of their own (target-sdk.md
  WP-T3; "T2 alone is not shippable"), made in the same run from 31 on (`patcher/Dex/DexTargetSdkEdits.cs`, a minimal
  dex reader/editor in `patcher/Dex/`): each method is found by class, name and descriptor, pinned by a SHA-256 code
  fingerprint, and edited with whole instructions of the same size (14 sites: P1-P8 `FLAG_IMMUTABLE` on the restart
  alarm, the local reminders and the download notification; P10-P11 empty filters for the two non-system dynamic
  receivers; P12-P14 GA's entry points return at once); only those code units and the header's checksum and signature
  change. `ApkPatcher.CheckDexEdits` still refuses 31+ unless `classes.dex` was replaced in the same run.

The embedded host also asks once for `POST_NOTIFICATIONS` at the first main menu on Android 13+, when the build targets 33+
and declares it (`hosts/embedded/Notifications`, settings `notifications.request` / `notifications.requestedAt`).

Project art (`--art auto|stock|<dir>`, default `auto`; not a `--patch` id; research/app-icon-and-launch-screen.md):
`art/android/**` is embedded in the patcher. With art, `patcher/Art` replaces the 20 launcher icon PNGs in place (same
names, CRC fingerprints, masters resampled to every density), inserts `v31`/`night-v31` configurations of the launcher
theme 0x7f0b017e (windowSplashScreenBackground and extras) into `resources.arsc` through one table reader/writer
(`patcher/Resources/ArscTable.cs`), and for a themed icon gives the spare `mipmap/ic_launcher_foreground1` six density
files and the adaptive icon a `<monochrome>` layer. No resource id moves. With no art the APK is byte-identical. A later
configuration of that theme (for example `v35`) would hide the splash items, because Android picks one configuration
per style; edge-to-edge fixes therefore go into the browser layouts, not into a theme configuration.

The three hook patches are fingerprint-verified like the others and call only `McvsOffline.AdminHooks` in the embedded
server DLL (`hosts/embedded/Admin/AdminHooks.cs`; `AdminHooksContractTests` keeps both sides in step). **Invariant I1'
(replaces I1, target 29; target-sdk.md §6): the patched APK targets 35 by default** (`--target-sdk 36`, or 29 as the
fallback, which gives the shipped manifest, layouts and `classes.dex`) with `minSdkVersion` 21, every intent-filter component has
`exported`, `POST_NOTIFICATIONS` and the browser `<queries>` are declared, both browser layouts fit the system windows,
`resources.arsc` stays STORED and 4-byte aligned (`ManifestTargetSdkTests`), every reachable `PendingIntent` creation
site carries a mutability flag, GA's entry points return, and no component the manifest declares reaches a creation
site without one (`RealDexTargetSdkTests`, a conservative reachability from the Application class and every component), and **no target of 31 or more is
written without the `classes.dex` edits of the same run** (`ApkPatcher.CheckDexEdits`). Of I1's five reasons, the game's own
restart `PendingIntent` needs that dex fix (P1); the share chooser and the `file://` share on Android 7–9 were never
target-bound; the relaunch alarm is blocked on Android 13+ at any target; the browser layout is fixed above.

## 3. Server behaviour (normative summary — details in docs/PROTOCOL.md and research/)

**Accounts & auth.** `auth/authorize` auto-creates accounts for unknown anonymous credentials and
echoes any requested scopes; tokens never expire; 401 (never 403) on auth failure. Stable non-empty
`account` per credential; `fed_id = "fed_id:" + account`. Implement `users/me`,
`users?device_id=` (→ `[]`), `games/mygame/alias`, `encrypt_token` (plain text) and `verify`
(`{credential, account, client_id}`, `account` must equal the profile fed id). Super-credential
sessions (`game:mcvsoffline`, incl. `for_username`/`for_credential_type`) act on behalf of users.
Tokens are opaque and **self-describing** (`<issuer>.<random>`) so LAN hosts can later forward
verification to the issuing device.

**Storage (Seshat) — get this exactly right (verify-C3).** One JSON document per account
(`myprofile`), deep-merge, dotted selectors / `include_fields`, atomic file writes, per-account
serialisation with read-your-writes. Saves return exactly **200**. Missing root → `200 {}`; missing
`_mcvs.gameProfile` → `200 {}`; missing `_mcvs.currentMatch` → `200 {}`. **No ETag** (a per-document
ETag makes every later save fail with 412). **Never 403/404 for existing data** (403 wipes the profile).
Also the IAP `inventory` section `{rewardId: int}` (a generic grant channel). Build 32: with the embedded host
(`ClientCapabilities.InProcessClient`) a `_mcvs.gameProfile` read whose `ProfileOwnerRoomId` is still the one the dump held
before the game's first request of this start (a start killed without `SaveAndReleaseProfile`) is answered with it `null`,
so the TS is expected to skip its 5 s ownership loop (to be confirmed on a device; `StaleProfileOwner`, `storage.clearStaleProfileOwner`, docs/protocol/storage.md).

**CRM.** `configs/users/me` and `configs/users/me/game` must return **200** with a complete document
(the GS waits forever otherwise; a partial 200 is worse than an error for the TS). Base it on the
game's own `Config/crmpreconfiguration.json` (read from the player's data pack at runtime, never
redistributed) overlaid with our generated content and settings:
`game._ServerConfig.default.Matchmaking = {MinPlayers: 1, MaxOpenTimeInSeconds: 0}` (instant bot-filled
PvP), `game._ServerConfig.default.IsDevelopment` from settings (the dev cheat menu is **on** by default
over loopback — send `false` unless the player enabled it), `_OverrideTables` tweaks (e.g.
`MCVS_System.GameFeatures` `RedeemCoupons = 1`), and a generated `offline_store`.

**Economy / unlocks.** Everything purchasable for **VersusCoins** (the repeatable currency; HC is
finite) via `offline_store` and the generic `#VersusCoins` hub category (which can sell any reward
string, incl. weapons, camos, sounds, crates). Unlock-all, all opt-in through settings: dev cheat
menu, a coupon code (`assets coupons/{cid}/{code}`: the code's keys go into the inventory ledger and the
game gets `[]`, [protocol/content.md](protocol/content.md) "Coupons"), and the inventory ledger.

**Everything else** (social events, Hermes messaging/inbox, Kairos alerts, Olympus leaderboards,
game_stats, profanity, chat, clans, wall, bantool, Iris assets, geolocation): well-formed minimal
responses that never block; leaderboards return a sane `my_entry`/`total_entries` for divisions.
**Unknown endpoints are logged with full request details** and answered conservatively, so device
testing reveals what is missing.

**Settings** (`settings.json`, next to the data): port, `unlockAll`, `devMenu`, economy multipliers,
instant-bots, LAN mode, live ops (`liveops.*`, [LIVEOPS.md](LIVEOPS.md)), installer-data restore (`install.*`, embedded only,
[INSTALL-OFFLINE.md](INSTALL-OFFLINE.md)), HD textures (`hd.enabled`, embedded only: `hosts/embedded/Hd/HdInstaller.cs`
installs `McvsOffline/hd/mcvs-hd-*.zip` into `Data/` around the installer-data step, before the Java installer runs, and
keeps its index in line; [design/hd-install.md](design/hd-install.md), the pack: [design/hd-textures.md](design/hd-textures.md)). Data dir: embedded `<GlfRootPath>/McvsOffline/` (user-visible, easy to back
up; removed on uninstall), standalone `./data/`. The in-game **settings page** (`/_mcvs/ui/`, build 9,
[design/settings-page.md](design/settings-page.md)) edits an allowlist of these keys in the server's copy, and manages
backups, save export/import (staged and applied at the next start, before the port opens) and logs. Since build 37 the
server also serves the page's layout (`SettingsLayout`: feature and fine-tune tabs, master switches that drive existing
keys, no key renamed or added for it) and two keys of the page's own (`admin.appearance`, `admin.motion`); the page
(`server/Content/admin/index.html`, one hand-written ES5 file, rewritten in build 37 part 2) renders from that layout in
the owner's "Liquid glass" look: glass header, navigation, Save bar and dialogs over solid content, three layouts (the
game's landscape browser, a phone in portrait, a desktop), light and dark from the device, no browser storage. Its
file check (build 37 part 3) treats a save made by the same process through the same `Settings` object (the game's
PERFORMANCE page, the host; `Settings.LastSaveStamp`) as no conflict; 409 `file_changed` is for edits outside the process.
Version (build 40, docs/RELEASING.md): Semantic Versioning 2.0.0 with build 29 as 1.0.0; build 40 is 1.10.0, the owner's
"Use 1.10.0". `McvsVersion.Semantic` ("1.10.0") and `McvsVersion.Build` ("40") give `McvsVersion.Current`, "1.10.0+40" (GET /,
the `Server: McvsOffline/1.10.0+40` header, the status API, save bundles, the PC install manifest), and people see
`McvsVersion.Display`, "MCVS Encore 1.10.0 (build 40)" (the page, the start lines `MCVS Encore 1.10.0 (build 40) embedded host
starting` and `MCVS Encore server 1.10.0 (build 40), data directory …`, the PC kit). Old labels are still read: "0.1.0-dev"
(up to build 36) and the bare build number (builds 37 to 39). Directory.Build.props carries `McvsVersion` and `McvsBuild`
(the tools' informational version "1.10.0+40", file version 1.10.0.40) and pins the tools' assembly version 0.1.0.0; the
shipped server DLLs stay 0.0.0.0, which the patched game DLLs reference.
Diagnostics (build 33, issue #21): `logging.fileLevel` defaults to `info` (a stored `debug` without the marker
`logging.fileLevelVersion` becomes `info` once, `Settings.MigrateDefaults`); the embedded host's watchdog keeps its STALL
reports, STALL thread dumps (`diagnostics.threadDump`), HITCH lines and a per-match frame-time histogram sampled from
`GameApplication.time` off the game thread (build 37: no STALL while `GameApplication.Interrupted` says the game is in
the background, which is all Android sets; a `back from the background after N s` notice), while thread dumps at hitches are opt-in (`diagnostics.hitchDumps`, default 0).
`diagnostics.mode` ("Diagnostics mode (for bug reports)") is counted per start by the host
(`Settings.BeginDiagnosticsModeStart`, `diagnostics.modeStartsLeft`) and gives 3 starts with server.log at debug
(`ServerOptions.FileLevelAtLeast`, the stored level unchanged) and at least 3 hitch dumps.
Matches (build 34, `hosts/embedded/Diagnostics/MatchClock.cs`, no IL change): the per-match lines and counters (the
watchdog's `frames:`, the `physics:` steps, the profile saves and autosaves) follow the game's own Worlds instead of the GS
lobbyconfigs requests (two per automatch). The clock subscribes `GameApplication.WorldAdded`/`WorldRemoved` by reflection at
the first World's physics hook; a headless World whose `Server.ServerType` is `gs` (else any headless World after the first,
the TS) begins a match, which ends at the first of: its server's last connection closed (`ServerComponent.ConnectionClosed`,
`IsConnected` false: the player left it; a dropped connection in the middle of a match ends it too, in the logs only: not
checked whether the game then reconnects to the same World), the World removed (10 s after its last player left), the next GS World. One
volatile int, the period (0 before the first match, 2k-1 during match k, 2k after it), is what the hot paths read; each
period's closing lines are written when it ends, so the last match of a start has them too. The firing range has no GS World
and is not a match; the hitch probe is still armed at the first GS lobbyconfigs request. The watchdog also reads the game
thread's native name once (`/proc/self/task/<tid>/comm`; none on Windows) for the status and normalize lines, and
`CrashReporter` filters a second listener fault (a NullReferenceException in `StreamReader.ReadBufferAsync` of a reader
disposed under its abandoned read, only StreamReader and async frames; probably the game's chat/alert listener, which the
filter cannot tell from another abandoned StreamReader read) with an INFO line in bootstrap.log and a status count; an
AggregateException of both listener kinds is filtered too (build 34 review).
Device readings (build 34, Android only, `hosts/embedded/Diagnostics/DeviceState.cs`, `Android/AndroidThermal.cs`): the
platform's `IDevicePlatform` (only `AndroidPlatform`) gives the watchdog a `DeviceMonitor`, bound to the watchdog's thread at
its start; only that thread reads (any other caller reads nothing and is counted). It reads every 5 s, fresh at a HITCH or
STALL snapshot and at each match period's end: `PowerManager.getCurrentThermalStatus()` (API 29) and `getThermalHeadroom(0)`
(API 30, at most every 5 s) through raw JNI (`getSystemService("power")` once as a global reference; Java.Interop attaches the
watchdog thread once, at its first JNI call), and the current frequency of each CPU cluster from
`/sys/devices/system/cpu/cpufreq/policy*/` (else `cpu*/cpufreq/` grouped by `related_cpus`), tried once (SELinux may deny it;
build 34 review: a cluster whose files exist but do not answer at the start, as an offline cluster's policy, is kept and read
again each time, "-" until it answers).
The `[status]` line shows the cached reading (`device: ...`), each HITCH snapshot a `device:` line under its server line (read
after the game thread's state, the busiest threads and the Java stacks, build 34 review), each `frames:` line the
period's thermal status at its start and end, the highest, and the mean and lowest MHz; a source that is not available or
fails is said once and not tried again. On PC the status line says `device: not measured on this platform`.
Build 35 part 3 (both platforms unless said, no IL change): the watchdog calls the host's `Paused` once at the start of each
pause of the game loop (`Interrupted` or `suspendUpdateInBackground` turning true: the app to the background, a minimized PC
window; or a page lease), and the host writes a `[status] at a pause (...)` line and flushes the log files, so a session closed
from the background has its last minutes counted (nothing runs at a normal PC exit). The busiest-threads part of the watchdog's
snapshots gets a CPU baseline at the watchdog's start and when the hitch probe is armed (the first HITCH snapshot's list was
always empty). The `[exit]` history prints UTC with a `Z`. `CrashReporter` names each written report in bootstrap.log and the
status line counts them. `GamePatchProbe.LaterWitnesses` reads the classes of `botmove`, `crmtables`, `jsonnorm`, `templates`,
`gsautosave`, `fastsave`, `botspawn` and (build 36) `botmercs`, `botpersona`, `botemotes` and `botloadout` from the loaded assemblies for one `[embedded] patch witnesses:` line (the kit's install
and verify do not check them). Android: each CPU cluster's `scaling_max_freq` (the cap now) and the CPU the game thread last ran
on (`/proc/self/task/<tid>/stat` field 39) are read with the frequencies, on the watchdog thread. The status line's large
normalizes are counted by the section whose `IsModified` handed them to the game's compare.
Build 38 part 2 (no IL change): the Downloads copies (`PublicMirror.CopyNow`) are also made at once by the exit's "flush the
logs" step, after each saved settings POST (`IAdminLogCopy`, optional on the `IAdminHost`), after each page report and at the
start of each pause (one worker thread); each status line (periodic and at a pause) carries the device monitor's readings
since the previous one (`DeviceMonitor.TakeWindow`: mean MHz, lowest cap, the game thread's share on the fastest cluster;
Android only); `MatchClock` names a match's level (`World.CurrentLevelPath`) on its closing line; `SlowHookCalls` gives one
`bots: slow hook calls match N` line with the time and kind of every timed bot hook call of 8 ms or more (the hook files reach
it through a `SlowCall` delegate); the watchdog reads the background flags during a page lease, so a background that began
under the lease still gets its lines; the settings page sends one `POST page/report` when it hides (`PageReportApi`, one INFO
line per report, at most 50 per start). Build 38 review: the in-game browser pauses the game's activity (`Interrupted` is
true under the page on Android), so the watchdog does not read the background flags under the lease while the browser is
open, and after the lease a flag still set counts as a background only after a 3 s grace; `page/report` does not renew the
page lease; the exit copy waits for the mirror's lock only for what is left of the flush's 2000 ms; the mirror's first scan
at a start covers the previous session's copies again.
Build 39 part 2 (no IL change; a tester's build-38 logs): on Android the page's watchdog lease ends once the game clearly runs
again (a match period begins, or the in-game browser is closed and the frame clock moved for 3 s; never a share lease; PC
unchanged), and a `frames:` line says how long the watchdog was paused in its period. The step gate's summary is measured with
Stopwatch ticks (`Environment.TickCount` moved in 4 ms steps on the tester's phone; it now only bounds the 2000 ms timeout
loop), split by thread, with a wait histogram; `GameHooks.GameThreadLongWaits` (game-thread waits of 1 ms or more) lets the
watchdog put each frame sample with the polls that saw such a wait or not, and the frame lines give the FPS cap
(`PerformancePrefs.CurrentFpsCap`, Android) and the late share against it. The status line's frames part covers the time since
the previous status line (`FrameStats` window, reset by `Describe(true)`), and status lines come every minute during a match, at
the first minute after a match ends and in the diagnostics mode while the game is in the foreground (every 10 minutes otherwise
after the first 10; `StatusDue`). `GameDataHooks.ShadowReuse` logs, per GS World
gameProfile text that follows an earlier one of the same section, whether a reuse guard keyed on state (the earlier text a
change not saved yet, under 1 s) would have reused the earlier text and whether that would have been right (shadow mode only;
nothing is skipped). A leftover physics A/B is named in the WARN (only the differing keys), in every status line's physics
part and on the page, which can stage the defaults (`SettingsSchema.FindResetOnly`). The mirror writes a `mirror:` line before
each copy on demand and its state is in the status line; the page's report line and settings save lines reach bootstrap.log
through `IAdminHostLog` (optional on the `IAdminHost`; a free-text setting value prints there as its length only,
`SettingsApi.ShowForHost`, and server.log keeps the value). At most one diagnostics dump per start for a hitch inside a bot spawn
room (`HitchInSpawnRoom`). On Android the page's lease ends early when a match begins and the in-game browser is closed or
frames run again, or when the browser is closed and frames have run for 3 s. The boot trace prints a request path segment with a date-like number or a division name as its
length only (`BootTrace.SafePath`), and the notification line no longer has the date of the ask.

**Local access.** Every request passes `LocalAccessGate` first: while bound to loopback (and not in LAN mode) a foreign
`Host` header gets 404 on every route (DNS rebinding; `security.hostCheck`), `/_mcvs/*` needs a loopback caller and
`X-MCVS: 1` on writes, and the page's API needs a session from a one-time ticket that only the game's own browser
receives.

## 4. Roadmap

The roadmap, with finished items struck through, is in [ROADMAP.md](ROADMAP.md). Device-test history and open
risks are tracked in [STATUS.md](STATUS.md) and `docs/research/verify-*.md` ("remaining_risks").
