using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Where save text lives. The game uses <see cref="FileSaveStorage"/> under the platform's persistent
    /// data path; consoles with their own save APIs supply another implementation from the platform layer.
    /// </summary>
    public interface ISaveStorage
    {
        bool Exists(string name);
        /// <summary>Returns null when the entry does not exist or cannot be read.</summary>
        string Read(string name);
        /// <summary>Replaces the entry in one step: readers see either the old text or the new text, never a mixture.</summary>
        void WriteAtomic(string name, string text);
        void Delete(string name);
    }

    /// <summary>In-memory storage for tests and for platforms where saving is temporarily unavailable.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Entries = new Dictionary<string, string>();
        public int Writes;
        public bool Exists(string name) => Entries.ContainsKey(name);
        public string Read(string name) => Entries.TryGetValue(name, out string s) ? s : null;
        public void WriteAtomic(string name, string text) { Entries[name] = text; Writes++; }
        public void Delete(string name) { Entries.Remove(name); }
    }

    /// <summary>Files in one directory. Writes go to a temporary file first and are then moved over the target.</summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _directory;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public FileSaveStorage(string directory) { _directory = directory; }

        private string PathOf(string name) => Path.Combine(_directory, name);

        public bool Exists(string name) => File.Exists(PathOf(name));

        public string Read(string name)
        {
            try { return File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name), Utf8) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public void WriteAtomic(string name, string text)
        {
            Directory.CreateDirectory(_directory);
            string target = PathOf(name), temp = target + ".tmp";
            using (FileStream fs = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Utf8.GetBytes(text);
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);                     // reach the disk before the rename makes it visible
            }
            if (File.Exists(target))
            {
                try { File.Replace(temp, target, null); return; }
                catch (PlatformNotSupportedException) { }
                catch (IOException) { }
                File.Delete(target);
            }
            File.Move(temp, target);
        }

        public void Delete(string name)
        {
            try { if (File.Exists(PathOf(name))) File.Delete(PathOf(name)); }
            catch (IOException) { }
        }
    }

    public enum LoadStatus
    {
        Ok,                     // main save loaded
        NewProfile,             // nothing saved yet
        RecoveredFromBackup,    // main save was damaged; the backup was used
        Migrated,               // an older save was upgraded
        ResetAfterCorruption,   // both copies were unreadable; the damaged files were kept aside and a new profile started
        FromNewerVersion        // written by a newer build: loaded as far as possible, original kept aside
    }

    public sealed class LoadResult
    {
        public Profile Profile;
        public LoadStatus Status;
        public int FileVersion;
        public string Message = "";
    }

    /// <summary>
    /// Versioned, checksummed, backed-up profile persistence.
    /// File layout: one header line (JSON: format, version, checksum, length) followed by the payload JSON.
    /// The checksum covers the exact payload text, so truncation and bit-rot are detected before parsing.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 2;
        public const string Format = "czf-save";
        public const string MainName = "profile.json";
        public const string BackupName = "profile.bak.json";
        public const string CorruptName = "profile.corrupt.json";
        public const string NewerName = "profile.newer.json";

        // ---- writing -----------------------------------------------------------------------------

        public static string Encode(Profile profile) => Encode(profile.ToJson(), CurrentVersion);

        public static string Encode(Dictionary<string, object> payload, int version)
        {
            string body = MiniJson.Serialize(payload, true);
            Dictionary<string, object> header = new Dictionary<string, object>();
            header["format"] = Format;
            header["version"] = (double)version;
            header["checksum"] = Checksum(body);
            header["length"] = (double)body.Length;
            return MiniJson.Serialize(header, false) + "\n" + body;
        }

        /// <summary>
        /// Saves the profile. The previous good save becomes the backup first, so there is always one intact copy
        /// even if power is lost at the worst possible moment.
        /// </summary>
        public static bool Save(ISaveStorage storage, Profile profile)
        {
            if (storage == null || profile == null) return false;
            try
            {
                string text = Encode(profile);
                string previous = storage.Read(MainName);
                if (previous != null && TryDecode(previous, out _, out _, out _)) storage.WriteAtomic(BackupName, previous);
                storage.WriteAtomic(MainName, text);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        // ---- reading -----------------------------------------------------------------------------

        public static LoadResult Load(ISaveStorage storage)
        {
            LoadResult result = new LoadResult { Profile = new Profile(), Status = LoadStatus.NewProfile };
            if (storage == null) return result;

            string main = storage.Read(MainName), backup = storage.Read(BackupName);
            if (main == null && backup == null) return result;

            if (main != null && TryDecode(main, out Dictionary<string, object> payload, out int version, out string error))
                return Finish(storage, result, payload, version, main, LoadStatus.Ok);

            string mainError = main == null ? "main save missing" : null;
            if (main != null) { TryDecode(main, out _, out _, out mainError); }

            if (backup != null && TryDecode(backup, out payload, out version, out error))
            {
                if (main != null) SafeWrite(storage, CorruptName, main);
                LoadResult r = Finish(storage, result, payload, version, backup, LoadStatus.RecoveredFromBackup);
                r.Status = LoadStatus.RecoveredFromBackup;
                r.Message = "The save file was damaged (" + mainError + "); the backup copy was restored.";
                Save(storage, r.Profile);
                return r;
            }

            // Nothing usable: keep the evidence for the player (or support) and start again.
            if (main != null) SafeWrite(storage, CorruptName, main);
            result.Status = LoadStatus.ResetAfterCorruption;
            result.Message = "The save file and its backup could not be read (" + mainError + "). A new profile was started; the damaged file was kept as " + CorruptName + ".";
            return result;
        }

        private static LoadResult Finish(ISaveStorage storage, LoadResult result, Dictionary<string, object> payload, int version, string originalText, LoadStatus status)
        {
            result.FileVersion = version;
            result.Status = status;
            if (version > CurrentVersion)
            {
                // Never destroy data written by a newer build: keep the original aside before anything is saved over it.
                SafeWrite(storage, NewerName, originalText);
                result.Status = LoadStatus.FromNewerVersion;
                result.Message = "This save was written by a newer version of the game. It was loaded as far as possible and the original was kept as " + NewerName + ".";
            }
            else if (version < CurrentVersion)
            {
                payload = Migrate(payload, version);
                result.Status = LoadStatus.Migrated;
                result.Message = "Save upgraded from version " + version + " to " + CurrentVersion + ".";
            }
            result.Profile = Profile.FromJson(payload);
            Achievements.Refresh(result.Profile, null);     // rewards for anything a migration made newly true
            return result;
        }

        private static void SafeWrite(ISaveStorage storage, string name, string text)
        {
            try { storage.WriteAtomic(name, text); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Validates the envelope and checksum and parses the payload.</summary>
        public static bool TryDecode(string text, out Dictionary<string, object> payload, out int version, out string error)
        {
            payload = null; version = 0; error = null;
            if (string.IsNullOrEmpty(text)) { error = "empty file"; return false; }
            int nl = text.IndexOf('\n');
            if (nl <= 0) { error = "missing header"; return false; }
            if (!MiniJson.TryParse(text.Substring(0, nl), out object headerObj) || !(headerObj is Dictionary<string, object> header)) { error = "unreadable header"; return false; }
            if (MiniJson.GetString(header, "format") != Format) { error = "not a CAPYBARA Space Force save"; return false; }
            version = MiniJson.GetInt(header, "version");
            if (version < 1) { error = "bad version"; return false; }
            string body = text.Substring(nl + 1);
            if (body.Length != MiniJson.GetInt(header, "length", -1)) { error = "truncated (length mismatch)"; return false; }
            if (Checksum(body) != MiniJson.GetString(header, "checksum")) { error = "checksum mismatch"; return false; }
            if (!MiniJson.TryParse(body, out object bodyObj) || !(bodyObj is Dictionary<string, object> dict)) { error = "unreadable contents"; return false; }
            payload = dict;
            return true;
        }

        // ---- migration ---------------------------------------------------------------------------

        /// <summary>Upgrades a payload one version at a time until it matches <see cref="CurrentVersion"/>.</summary>
        public static Dictionary<string, object> Migrate(Dictionary<string, object> payload, int fromVersion)
        {
            int v = fromVersion;
            while (v < CurrentVersion)
            {
                switch (v)
                {
                    case 1: payload = MigrateV1ToV2(payload); break;
                }
                v++;
            }
            return payload;
        }

        /// <summary>
        /// Version 1 (early builds) kept one shared set of component levels in "componentLevels" and a single
        /// "selectedAircraft"/"selectedPilot" string. Version 2 keeps component levels per aircraft and a selection per
        /// player slot. The shared levels are granted to every aircraft the player already owned, so nothing is lost.
        /// </summary>
        private static Dictionary<string, object> MigrateV1ToV2(Dictionary<string, object> v1)
        {
            Dictionary<string, object> v2 = new Dictionary<string, object>(v1);
            List<object> shared = MiniJson.GetArr(v1, "componentLevels");
            if (shared != null)
            {
                Dictionary<string, object> comps = new Dictionary<string, object>();
                List<string> owned = MiniJson.GetStringList(v1, "aircraft");
                if (!owned.Contains(Profile.StarterAircraft)) owned.Add(Profile.StarterAircraft);
                for (int i = 0; i < owned.Count; i++) comps[owned[i]] = new List<object>(shared);
                v2["components"] = comps;
                v2.Remove("componentLevels");
            }
            if (v1.TryGetValue("selectedAircraft", out object a) && a is string aircraft)
            {
                v2["selAircraft"] = new List<object> { aircraft, Profile.StarterAircraft };
                v2.Remove("selectedAircraft");
            }
            if (v1.TryGetValue("selectedPilot", out object p) && p is string pilot)
            {
                v2["selPilot"] = new List<object> { pilot, Profile.StarterPilot };
                v2.Remove("selectedPilot");
            }
            return v2;
        }

        // ---- checksum ----------------------------------------------------------------------------

        /// <summary>FNV-1a 64-bit over the UTF-16 code units, as 16 hex digits. Detects damage; it is not a security feature.</summary>
        public static string Checksum(string text)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                h ^= (byte)(c & 0xFF); h *= 1099511628211UL;
                h ^= (byte)(c >> 8); h *= 1099511628211UL;
            }
            return h.ToString("x16");
        }
    }
}
