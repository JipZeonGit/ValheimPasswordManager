using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using BepInEx;
using ValheimPasswordManager.Data;

namespace ValheimPasswordManager.Services
{
    public sealed class PasswordStorageService
    {
        private const string StoreFileName = "JipZeonGit.Valheim.PasswordManager.json";

        private readonly object _sync = new object();
        private readonly string _filePath;
        private readonly DataContractJsonSerializer _serializer;
        private PasswordStoreFile _store;

        public PasswordStorageService()
        {
            _filePath = Path.Combine(Paths.ConfigPath, StoreFileName);
            _serializer = new DataContractJsonSerializer(typeof(PasswordStoreFile));
            _store = LoadOrCreate();
            Save();
        }

        public IReadOnlyList<SavedPasswordEntry> GetEntries()
        {
            lock (_sync)
            {
                return _store.entries
                    .Where(IsValidEntry)
                    .OrderByDescending(x => ParseUtc(x.lastUsedUtc))
                    .ThenByDescending(x => ParseUtc(x.createdAtUtc))
                    .Select(CloneEntry)
                    .ToList();
            }
        }

        public bool Contains(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return false;
            }

            lock (_sync)
            {
                return _store.entries.Any(x => string.Equals(x.password, password, StringComparison.Ordinal));
            }
        }

        public void Upsert(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            lock (_sync)
            {
                var now = DateTime.UtcNow.ToString("O");
                var existing = _store.entries.FirstOrDefault(x => string.Equals(x.password, password, StringComparison.Ordinal));
                if (existing == null)
                {
                    existing = new SavedPasswordEntry
                    {
                        password = password,
                        createdAtUtc = now,
                        lastUsedUtc = now
                    };
                    _store.entries.Add(existing);
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(existing.createdAtUtc))
                    {
                        existing.createdAtUtc = now;
                    }

                    existing.lastUsedUtc = now;
                }

                Save();
            }
        }

        public void Touch(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            lock (_sync)
            {
                var existing = _store.entries.FirstOrDefault(x => string.Equals(x.password, password, StringComparison.Ordinal));
                if (existing == null)
                {
                    return;
                }

                existing.lastUsedUtc = DateTime.UtcNow.ToString("O");
                Save();
            }
        }

        public void Remove(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            lock (_sync)
            {
                _store.entries.RemoveAll(x => string.Equals(x.password, password, StringComparison.Ordinal));
                Save();
            }
        }

        public string GetFilePath()
        {
            return _filePath;
        }

        private PasswordStoreFile LoadOrCreate()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath) ?? Paths.ConfigPath);

                if (!File.Exists(_filePath))
                {
                    return CreateEmptyStore();
                }

                var json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return CreateEmptyStore();
                }

                var normalizedJson = NormalizeJson(json);
                PasswordStoreFile store;
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(normalizedJson)))
                {
                    store = _serializer.ReadObject(stream) as PasswordStoreFile;
                }

                if (store?.entries == null)
                {
                    throw new InvalidDataException("JSON root or entries list is missing.");
                }

                store.entries = store.entries
                    .Where(IsValidEntry)
                    .GroupBy(x => x.password, StringComparer.Ordinal)
                    .Select(x => x.OrderByDescending(y => ParseUtc(y.lastUsedUtc)).First())
                    .ToList();

                return store;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Failed to load password store, backing it up and recreating. Error: {ex}");
                BackupCorruptFile();
                return CreateEmptyStore();
            }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath) ?? Paths.ConfigPath);
                using (var stream = new MemoryStream())
                {
                    _serializer.WriteObject(stream, _store);
                    File.WriteAllBytes(_filePath, stream.ToArray());
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Failed to save password store at {_filePath}: {ex}");
            }
        }

        private void BackupCorruptFile()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return;
                }

                var backupPath = _filePath + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".bak";
                File.Copy(_filePath, backupPath, true);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Failed to back up corrupt password store: {ex}");
            }
        }

        private static PasswordStoreFile CreateEmptyStore()
        {
            return new PasswordStoreFile();
        }

        private static string NormalizeJson(string json)
        {
            return (json ?? string.Empty)
                .Trim()
                .TrimStart('\uFEFF', '\u200B', '\u0000');
        }

        private static bool IsValidEntry(SavedPasswordEntry entry)
        {
            return entry != null && !string.IsNullOrWhiteSpace(entry.password);
        }

        private static DateTime ParseUtc(string value)
        {
            if (DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
            {
                return parsed.ToUniversalTime();
            }

            return DateTime.MinValue;
        }

        private static SavedPasswordEntry CloneEntry(SavedPasswordEntry entry)
        {
            return new SavedPasswordEntry
            {
                password = entry.password,
                createdAtUtc = entry.createdAtUtc,
                lastUsedUtc = entry.lastUsedUtc
            };
        }
    }
}