using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Services.Admin.Saves;
using McvsOffline.Server.Services.Storage;
using McvsOffline.Tests.Storage;
using Xunit;

namespace McvsOffline.Tests.Admin
{
    /// <summary>The save bundle (design §6.1): byte-for-byte export, strict validation, raw profile files.</summary>
    public class SaveBundleTests
    {
        private const string Account = "0123456789abcdef01234567";
        private static readonly DateTime Now = new DateTime(2026, 10, 26, 10, 0, 0, DateTimeKind.Utc);

        /// <summary>A profile file as the store writes it, with a verbatim game profile (odd spacing and escapes).</summary>
        internal static string ProfileFileText(string account, string dump = GameData.GameProfileDump, long level = 41, long revision = 900)
        {
            var doc = new ProfileDocument(account) { Revision = revision, Created = "2026-01-02T03:04:05Z", Modified = "2026-10-26T09:00:00Z", IsStored = true };
            doc.Root["level"] = level;
            var mcvs = ProfileJson.NewObject();
            if (dump != null) mcvs["gameProfile"] = VerbatimJson.FromValidJson(dump);
            doc.Root["_mcvs"] = mcvs;
            return ProfileFile.Serialize(doc);
        }

        internal static string BundleText(string profileText, string account = Account, Action<Dictionary<string, object>> edit = null,
                                          Dictionary<string, string> messages = null)
        {
            var bundle = new SaveBundle
            {
                AccountId = account, Alias = "123456789", AccountCreated = "2026-01-02T03:04:05Z", Created = "2026-10-26T09:30:00.000Z",
                ServerVersion = "0.1.0-dev", ServerBuild = "9", ServerInstance = "mcvs1a2b3c4d", ProfileText = profileText,
            };
            if (messages != null) foreach (var kv in messages) bundle.Messages[kv.Key] = kv.Value;
            string json = bundle.ToJson();
            if (edit == null) return json;
            var o = MiniJson.ParseObject(json);
            edit(o);
            return MiniJson.Serialize(o);
        }

        [Fact]
        public void ARoundTripKeepsTheProfileFileByteForByte()
        {
            string dump = "{ \"@version\" : \"0.1\",\"$default\":{\"/Profile\":{\"Name\":\"\\u00e9\\/x\",\"Big\":1.50e+3 , \"Raw\":\"é漢\\t\"}}}";
            string file = ProfileFileText(Account, dump);
            var messages = new Dictionary<string, string> { ["inbox"] = "{\"m\":[{\"id\":\"1\"}]}", ["secured"] = "{\"m\":[]}" };
            string text = BundleText(file, messages: messages);

            SaveBundle parsed = SaveBundle.Parse(text, Now);
            Assert.True(parsed.IsValid, string.Join("; ", parsed.Errors));
            Assert.Equal(file, parsed.ProfileText);
            Assert.Equal(Encoding.UTF8.GetBytes(file), Encoding.UTF8.GetBytes(parsed.ProfileText));
            Assert.Equal(Account, parsed.AccountId);
            Assert.Equal("123456789", parsed.Alias);
            Assert.True(parsed.HasGameProfile);
            Assert.Equal(41, parsed.Level);
            Assert.Equal(900, parsed.Revision);
            Assert.Equal(messages, parsed.Messages);
            object node;
            Assert.True(ProfileJson.TryGet(parsed.Document.Root, SeshatOperations.GameProfilePath, out node));
            Assert.Equal(dump, ProfileJson.ResponseText(node));

            var o = MiniJson.ParseObject(text);
            Assert.Equal((long)Encoding.UTF8.GetByteCount(file), o["profileLength"]);
            Assert.Equal(SaveBundle.Crc32Hex(Encoding.UTF8.GetBytes(file)), o["profileCrc32"]);
            Assert.Equal(8, ((string)o["profileCrc32"]).Length);
        }

        /// <summary>
        /// A save of build 36 or older carries version "0.1.0-dev" and imports as before; one of builds 37 to 39 carries the build
        /// number in both fields; both read with the version of their build ("MCVS Encore 0.8.0 (build 9)", "MCVS Encore 1.7.0
        /// (build 37)"). One of build 40 or later carries "1.10.0+40" and its build and reads "MCVS Encore 1.10.0 (build 40)".
        /// </summary>
        [Fact]
        public void OldAndNewVersionLabelsBothImport()
        {
            string file = ProfileFileText(Account);
            SaveBundle old = SaveBundle.Parse(BundleText(file), Now);
            Assert.True(old.IsValid, string.Join("; ", old.Errors));
            Assert.Equal((McvsVersion.LegacyVersion, "9"), (old.ServerVersion, old.ServerBuild));
            Assert.Equal("MCVS Encore 0.8.0 (build 9)", old.ServerLabel());
            Assert.Equal("MCVS Encore 0.8.0 (build 9)", old.Summary()["serverLabel"]);
            Assert.Equal("0.1.0-dev", old.Summary()["server"]);

            string current = BundleText(file, edit: o =>
            {
                var server = (Dictionary<string, object>)o["server"];
                server["version"] = McvsVersion.Current;
                server["build"] = McvsVersion.Build;
            });
            SaveBundle parsed = SaveBundle.Parse(current, Now);
            Assert.True(parsed.IsValid, string.Join("; ", parsed.Errors));
            Assert.Equal(McvsVersion.Display, parsed.ServerLabel());
            Assert.Equal(McvsVersion.Build, parsed.Summary()["serverBuild"]);
            Assert.Equal(McvsVersion.Current, parsed.Summary()["server"]);

            // Builds 37 to 39 wrote the bare build number in both fields.
            foreach ((string build, string version) in new[] { ("37", "1.7.0"), ("38", "1.8.0"), ("39", "1.9.0") })
            {
                SaveBundle numbered = SaveBundle.Parse(BundleText(file, edit: o =>
                {
                    var server = (Dictionary<string, object>)o["server"];
                    server["version"] = build;
                    server["build"] = build;
                }), Now);
                Assert.True(numbered.IsValid, string.Join("; ", numbered.Errors));
                Assert.Equal("MCVS Encore " + version + " (build " + build + ")", numbered.ServerLabel());
            }

            // A later release candidate, and a version without build metadata next to a build field.
            SaveBundle candidate = SaveBundle.Parse(BundleText(file, edit: o => ((Dictionary<string, object>)o["server"])["version"] = "1.11.0-rc.1+41"), Now);
            Assert.True(candidate.IsValid, string.Join("; ", candidate.Errors));
            Assert.Equal("MCVS Encore 1.11.0-rc.1 (build 41)", candidate.ServerLabel());
            SaveBundle split = SaveBundle.Parse(BundleText(file, edit: o =>
            {
                var server = (Dictionary<string, object>)o["server"];
                server["version"] = "1.10.0";
                server["build"] = "40";
            }), Now);
            Assert.Equal("MCVS Encore 1.10.0 (build 40)", split.ServerLabel());
            // A build number this server does not know (a later build's bundle without a Semantic Version) reads "build N".
            SaveBundle unknown = SaveBundle.Parse(BundleText(file, edit: o =>
            {
                var server = (Dictionary<string, object>)o["server"];
                server["version"] = "41";
                server["build"] = "41";
            }), Now);
            Assert.Equal("MCVS Encore build 41", unknown.ServerLabel());

            // No build at all (a hand-made bundle): the version as it is, still valid.
            SaveBundle bare = SaveBundle.Parse(BundleText(file, edit: o => o.Remove("server")), Now);
            Assert.True(bare.IsValid, string.Join("; ", bare.Errors));
            Assert.Equal("an unknown MCVS Encore build", bare.ServerLabel());
        }

        [Fact]
        public void BuildExportsTheStoredFileAndTheTwoMailboxes()
        {
            using var dir = new TempDir();
            using var server = AdminTestClient.CreateServer(dir.Path);
            var context = server.Context;
            var store = context.Features.Get<LocalProfileStore>();
            var account = context.Accounts.GetOrCreate("anonymous:bundle-build", "dev");
            context.Accounts.Update(account.Id, a => a.Data["alias"] = "987654321");
            store.Commit(account.Id, "test", "", "http", doc =>
            {
                doc.Root["_mcvs"] = new Dictionary<string, object>(StringComparer.Ordinal) { ["gameProfile"] = VerbatimJson.FromValidJson(GameData.GameProfileDump) };
                return new WriteOutcome { Changed = true };
            });
            var messages = context.OpenStore("messages");
            messages.WriteText(account.Id + ".inbox", "{\"x\":1}");
            messages.WriteText(account.Id + ".gcm", "{\"push\":1}");
            context.Settings.Set("superPassword", "secret-value");

            SaveBundle bundle = SaveBundle.Build(context, store, account.Id, true);
            Assert.Equal(File.ReadAllText(store.PathFor(account.Id)), bundle.ProfileText);
            Assert.Equal("987654321", bundle.Alias);
            Assert.Equal(new[] { "inbox" }, bundle.Messages.Keys);
            // Build 40: the version is "1.10.0+40" and the build "40"; nothing says "dev".
            Assert.Equal((McvsVersion.Current, McvsVersion.Build), (bundle.ServerVersion, bundle.ServerBuild));
            Assert.Equal(McvsVersion.Display, bundle.ServerLabel());
            Assert.False(bundle.Settings.ContainsKey("superPassword"));
            string json = bundle.ToJson();
            Assert.DoesNotContain("secret-value", json);
            Assert.DoesNotContain("anonymous:bundle-build", json);   // no credential in an export

            SaveBundle parsed = SaveBundle.Parse(json, Now);
            Assert.True(parsed.IsValid, string.Join("; ", parsed.Errors));
            Assert.Equal(bundle.ProfileText, parsed.ProfileText);
            Assert.Null(SaveBundle.Build(context, store, "fedcba9876543210fedcba98", false));
        }

        [Fact]
        public void ARawProfileFileIsAcceptedAsABundleWithoutMessages()
        {
            string file = ProfileFileText(Account);
            SaveBundle parsed = SaveBundle.Parse(file, Now);
            Assert.True(parsed.IsValid, string.Join("; ", parsed.Errors));
            Assert.True(parsed.IsRawProfile);
            Assert.Equal(Account, parsed.AccountId);
            Assert.Empty(parsed.Messages);
            Assert.Equal(file, parsed.ProfileText);
        }

        [Fact]
        public void ARawProfileAboveTheProfileLimitIsIncomplete()
        {
            // The same limit as a bundle's profile (12 MiB), although an import file or a transfer text may carry 16 MiB.
            var items = new StringBuilder("{\"@version\":\"0.1\",\"$default\":{\"/Profile\":{\"Items\":[");
            for (int i = 0; items.Length < SaveBundle.MaxProfileBytes + 1024; i++) items.Append(i == 0 ? "" : ",").Append("\"item_").Append(i).Append('"');
            items.Append("]}}}");
            string file = ProfileFileText(Account, items.ToString());
            Assert.True(Encoding.UTF8.GetByteCount(file) > SaveBundle.MaxProfileBytes);
            SaveBundle raw = SaveBundle.Parse(file, Now);
            Assert.False(raw.IsValid);
            Assert.Equal(new[] { SaveBundle.ErrorIncomplete }, raw.Errors);
            Assert.False(SaveBundle.Parse(BundleText(file), Now).IsValid);   // as in a bundle

            // Multi-byte characters count as bytes: under the limit in characters, over it in UTF-8.
            string wide = ProfileFileText(Account, "{\"@version\":\"0.1\",\"$default\":{\"/Profile\":{\"Name\":\"" + new string('é', SaveBundle.MaxProfileBytes / 2 + 16) + "\"}}}");
            Assert.True(wide.Length < SaveBundle.MaxProfileBytes);
            Assert.Equal(new[] { SaveBundle.ErrorIncomplete }, SaveBundle.Parse(wide, Now).Errors);
        }

        public static IEnumerable<object[]> Broken()
        {
            string good = ProfileFileText(Account);
            yield return new object[] { "{}", SaveBundle.ErrorNotASave };
            yield return new object[] { "not json at all", SaveBundle.ErrorNotASave };
            yield return new object[] { "[1,2]", SaveBundle.ErrorNotASave };
            yield return new object[] { "{\"port\": 51780, \"superPassword\": \"x\", \"economy\": {}}", SaveBundle.ErrorNotASave };   // a settings.json
            yield return new object[] { "{\"@version\":\"0.1\",\"level\":3}", SaveBundle.ErrorNotASave };                          // no marker
            yield return new object[] { BundleText(good, edit: o => o["version"] = 2L), SaveBundle.ErrorNotASave };
            yield return new object[] { BundleText(good, edit: o => o["version"] = 1.0), SaveBundle.ErrorNotASave };
            yield return new object[] { BundleText(good.Replace(Account, Account.ToUpperInvariant()), Account.ToUpperInvariant()), SaveBundle.ErrorAccount };
            yield return new object[] { BundleText(good, "0123"), SaveBundle.ErrorAccount };
            yield return new object[] { BundleText(good, "fedcba9876543210fedcba98"), SaveBundle.ErrorProfile };                   // account mismatch
            yield return new object[] { BundleText(good, edit: o => o["profileCrc32"] = "00000000"), SaveBundle.ErrorIncomplete };
            yield return new object[] { BundleText(good, edit: o => o["profileLength"] = 12L), SaveBundle.ErrorIncomplete };
            yield return new object[] { BundleText(good, edit: o => o["profile"] = ((string)o["profile"]).Substring(0, 200)), SaveBundle.ErrorIncomplete };
            yield return new object[] { BundleText("{\"@version\":\"0.1\",\"level\":3}"), SaveBundle.ErrorProfile };               // a plain document
            yield return new object[] { BundleText(good.Replace("\"version\": 1", "\"version\": 2")), SaveBundle.ErrorProfile };
            yield return new object[] { BundleText(ProfileFileText(Account, null)), SaveBundle.ErrorNoProgress };
            yield return new object[] { BundleText(ProfileFileText(Account, "{}")), SaveBundle.ErrorNoProgress };
            yield return new object[] { BundleText(good, edit: o => o["messages"] = new Dictionary<string, object> { ["gcm"] = "{}" }), SaveBundle.ErrorInbox };
            yield return new object[] { BundleText(good, edit: o => o["messages"] = new Dictionary<string, object> { ["inbox"] = 5L }), SaveBundle.ErrorInbox };
            yield return new object[] { BundleText(good, edit: o => o["messages"] = "inbox"), SaveBundle.ErrorInbox };
            yield return new object[] { BundleText(good, messages: new Dictionary<string, string> { ["inbox"] = "[1]" }), SaveBundle.ErrorInbox };
            yield return new object[] { BundleText(good, messages: new Dictionary<string, string> { ["inbox"] = "{broken" }), SaveBundle.ErrorInbox };
            yield return new object[] { ProfileFileText(Account, null), SaveBundle.ErrorNoProgress };                               // raw, no progress
        }

        [Theory]
        [MemberData(nameof(Broken))]
        public void EveryStrictCheckIsAnError(string text, string error)
        {
            SaveBundle parsed = SaveBundle.Parse(text, Now);
            Assert.False(parsed.IsValid);
            Assert.Contains(error, parsed.Errors);
        }

        [Fact]
        public void ParseWarningsAndAFutureDateAreWarningsOnly()
        {
            string file = ProfileFileText(Account);
            string text = BundleText(file, edit: o => o["created"] = "2027-01-01T00:00:00.000Z");
            SaveBundle parsed = SaveBundle.Parse(text, Now);
            Assert.True(parsed.IsValid);
            Assert.Contains(parsed.Warnings, w => w.Contains("future"));
        }

        [Fact]
        public void ProfileProblemsChecksABackupFile()
        {
            ProfileDocument doc;
            Assert.Empty(SaveBundle.ProfileProblems(ProfileFileText(Account), Account, true, null, out doc));
            Assert.NotNull(doc);
            Assert.Equal(new[] { SaveBundle.ErrorProfile }, SaveBundle.ProfileProblems(ProfileFileText(Account), "fedcba9876543210fedcba98", true, null, out doc));
            Assert.Equal(new[] { SaveBundle.ErrorNoProgress }, SaveBundle.ProfileProblems(ProfileFileText(Account, null), Account, true, null, out doc));
            Assert.Empty(SaveBundle.ProfileProblems(ProfileFileText(Account, null), Account, false, null, out doc));
        }
    }
}
