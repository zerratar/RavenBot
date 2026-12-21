using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenBot.Core.Ravenfall;
using System;
using System.IO;

namespace ROBot.Tests
{
    /// <summary>
    ///     A login merged into another account leaves the old account's settings file behind with the same login id.
    ///     The lookup must follow the login to the account that has it now.
    /// </summary>
    [TestClass]
    public class UserSettingsLookupTests
    {
        private string dir;
        private readonly Guid oldAccount = Guid.NewGuid();
        private readonly Guid newAccount = Guid.NewGuid();

        [TestInitialize]
        public void Setup()
        {
            dir = Path.Combine(Path.GetTempPath(), "lookup-test-settings-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            try { Directory.Delete(dir, true); } catch { }
        }

        private void Write(Guid id, string name, string kickId, DateTime written)
        {
            var file = Path.Combine(dir, id + ".json");
            var kick = kickId == null ? "" : ",\"kick_id\":\"" + kickId + "\"";
            File.WriteAllText(file, "{\"ravenfall_id\":\"" + id + "\",\"ravenfall_name\":\"" + name + "\"" + kick + "}");
            File.SetLastWriteTimeUtc(file, written);
        }

        [TestMethod]
        public void NewerFileWinsWhenTwoClaimTheSameLogin()
        {
            // whichever order the files are read in
            var first = oldAccount.CompareTo(newAccount) < 0;
            Write(oldAccount, "viewer@kick", "123", DateTime.UtcNow.AddHours(-2));
            Write(newAccount, "viewer", "123", DateTime.UtcNow.AddHours(-1));

            var m = new UserSettingsManager(dir);
            Assert.AreEqual(newAccount, m.ResolveAccountId("123", "kick"), "files read " + (first ? "old first" : "new first"));
            Assert.AreEqual("viewer", m.Get("123", "kick").RavenfallUserName);
        }

        [TestMethod]
        public void CachedAccountThatLostTheLoginIsLookedUpAgain()
        {
            Write(oldAccount, "viewer@kick", "123", DateTime.UtcNow.AddHours(-2));
            var m = new UserSettingsManager(dir);
            Assert.AreEqual(oldAccount, m.ResolveAccountId("123", "kick"));

            // the merge: the login moves to the other account and the old file is written again without it
            Write(newAccount, "viewer", "123", DateTime.UtcNow.AddMinutes(-1));
            Write(oldAccount, "viewer@kick", null, DateTime.UtcNow);

            Assert.AreEqual(newAccount, m.ResolveAccountId("123", "kick"));
            Assert.AreEqual("viewer", m.Get("123", "kick").RavenfallUserName);
        }

        [TestMethod]
        public void PushedLoginPointsAtTheAccountRightAway()
        {
            Write(oldAccount, "viewer@kick", "123", DateTime.UtcNow.AddHours(-2));
            Write(newAccount, "viewer", null, DateTime.UtcNow.AddHours(-1));
            var m = new UserSettingsManager(dir);
            Assert.AreEqual(oldAccount, m.ResolveAccountId("123", "kick"));

            m.Set(newAccount, "kick_id", "123");
            Assert.AreEqual(newAccount, m.ResolveAccountId("123", "kick"));
        }
    }
}
