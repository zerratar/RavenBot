using RavenBot.Core.Ravenfall.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace RavenBot.Core.Ravenfall
{
    public class UserSettingsManager : IUserSettingsManager
    {
        private readonly string SettingsDirectory;
        private readonly ConcurrentDictionary<Guid, UserSettings> dict = new();
        private readonly ConcurrentDictionary<string, Guid> idLookup = new();

        public UserSettingsManager(string settingsDirectory = "../user-settings/")
        {
            this.SettingsDirectory = settingsDirectory;
            if (!System.IO.Directory.Exists(settingsDirectory))
            {
                System.IO.Directory.CreateDirectory(settingsDirectory);
            }

            var settingsFiles = System.IO.Directory.GetFiles(settingsDirectory, "*.json");
            foreach (var file in settingsFiles)
            {
                try
                {
                    LoadSettingsFile(file);
                }
                catch (Exception exc)
                {
                    System.IO.File.WriteAllText(file + ".error", exc.ToString());
                }
            }
        }

        private void LoadSettingsFile(string file)
        {
            var accId = System.IO.Path.GetFileNameWithoutExtension(file);
            // no longer supported.
            if (!Guid.TryParse(accId, out var userId))
            {
                System.IO.File.Delete(file);
            }
            else
            {
                var content = System.IO.File.ReadAllText(file);
                var values = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(content);
                var settings = new UserSettings(file, values);
                dict[userId] = settings;

                foreach (var platform in Platforms)
                {
                    if (settings.TryGet<string>(platform + "_id", out var pid) && !string.IsNullOrEmpty(pid))
                        Claim(platform, pid, settings.RavenfallUserId);
                }
            }
        }

        private static readonly string[] Platforms = { "discord", "twitch", "youtube", "kick" };

        private static string Key(string platform, string platformId) => (platform + "_" + platformId).ToLower();

        // When two accounts' files carry the same login (a merge, or a login moved to another account, leaves the old
        // file behind), the newer file is the one that knows. Before, whichever file was read last won, so after Snow's
        // merge (2026-12-21) Kick chat kept going to the old "@kick" account and renamed the character after it.
        private void Claim(string platform, string platformId, Guid userId)
        {
            if (userId == Guid.Empty) return;
            var key = Key(platform, platformId);
            if (idLookup.TryGetValue(key, out var current) && current != userId && Written(current) > Written(userId))
                return;
            idLookup[key] = userId;
        }

        private DateTime Written(Guid userId)
        {
            try { return System.IO.File.GetLastWriteTimeUtc(GetFile(userId)); }
            catch { return DateTime.MinValue; }
        }

        private bool StillHas(Guid userId, string platform, string platformId)
        {
            if (!dict.TryGetValue(userId, out var settings)) return false;
            // TryGet reads the file again when it changed, so a login the server took off this account is seen here
            return settings.TryGet<string>(platform.ToLower() + "_id", out var i)
                && platformId.Equals(i, StringComparison.OrdinalIgnoreCase);
        }

        public UserSettings Get(string platformId, string platform)
        {
            if (string.IsNullOrEmpty(platformId) || string.IsNullOrEmpty(platform))
            {
                return UserSettings.Empty;
            }

            var id = ResolveAccountId(platformId, platform);
            if (id != Guid.Empty)
            {
                return Get(id);
            }

            return UserSettings.Empty;
        }

        public Guid ResolveAccountId(string platformId, string platform)
        {
            var key = Key(platform, platformId);
            if (idLookup.TryGetValue(key, out var id))
            {
                if (StillHas(id, platform, platformId)) return id;
                // the login has left that account (merged or disconnected): look again
                idLookup.TryRemove(key, out _);
            }

            // if null, check if there are new settings files to load in.
            var settingsFiles = System.IO.Directory.GetFiles(SettingsDirectory, "*.json");
            foreach (var file in settingsFiles)
            {
                var accId = System.IO.Path.GetFileNameWithoutExtension(file);
                if (!Guid.TryParse(accId, out var uid) || dict.ContainsKey(uid))
                    continue;

                LoadSettingsFile(file);
            }

            var best = Guid.Empty;
            var bestWritten = DateTime.MinValue;
            foreach (var settings in dict.Values.ToList())
            {
                if (settings.TryGet<string>(platform.ToLower() + "_id", out var i) && i.Equals(platformId, StringComparison.OrdinalIgnoreCase))
                {
                    var uid = settings.RavenfallUserId;
                    if (uid == Guid.Empty) continue;
                    var written = Written(uid);
                    if (best == Guid.Empty || written > bestWritten)
                    {
                        best = uid;
                        bestWritten = written;
                    }
                }
            }

            if (best != Guid.Empty) idLookup[key] = best;
            return best;
        }

        private string GetFile(Guid userId)
        {
            return System.IO.Path.Combine(SettingsDirectory, userId + ".json");
        }

        public UserSettings Get(Guid userId)
        {
            if (!dict.TryGetValue(userId, out var settings))
            {
                settings = new UserSettings(GetFile(userId));
                dict[userId] = settings;
            }

            return settings;
        }

        public IReadOnlyList<UserSettings> GetAll()
        {
            return dict.Values.ToList();
        }

        public T Get<T>(Guid userId, string key)
        {
            return Get(userId).Get<T>(key);
        }

        public T Get<T>(Guid userId, string key, T defaultValue)
        {
            return Get(userId).Get(key, defaultValue);
        }

        public bool TryGet<T>(Guid userId, string key, out T value)
        {
            return Get(userId).TryGet(key, out value);
        }

        public void Set<T>(Guid userId, string key, T value)
        {
            Get(userId).Set(key, value);
            ClaimIfLogin(userId, key, value);
        }

        public void Set(Guid userId, Dictionary<string, object> userSettings)
        {
            var settings = Get(userId);
            foreach (var s in userSettings)
            {
                settings.Set(s.Key, s.Value);
            }
            foreach (var s in userSettings)
            {
                ClaimIfLogin(userId, s.Key, s.Value);
            }
        }

        // a login id pushed by the server (or a game session) points that login at this account right away; it was
        // only written to the file before, and the lookup kept the account it found first
        private void ClaimIfLogin(Guid userId, string key, object value)
        {
            if (string.IsNullOrEmpty(key) || !key.EndsWith("_id", StringComparison.OrdinalIgnoreCase)) return;
            var platform = key.Substring(0, key.Length - 3).ToLower();
            if (Array.IndexOf(Platforms, platform) < 0) return;
            var pid = value?.ToString();
            if (string.IsNullOrEmpty(pid)) return;
            idLookup[Key(platform, pid)] = userId;
        }

    }
}