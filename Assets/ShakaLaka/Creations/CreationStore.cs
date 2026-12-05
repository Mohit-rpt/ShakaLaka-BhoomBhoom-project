using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ShakaLaka.Core;
using UnityEngine;

namespace ShakaLaka.Creations
{
    /// <summary>Result of one save: either the stored record or a child-facing reason.</summary>
    public readonly struct CreationSaveResult
    {
        public readonly CreationRecord Record;
        public readonly string Error;

        private CreationSaveResult(CreationRecord record, string error)
        {
            Record = record;
            Error = error;
        }

        public bool Success
        {
            get { return Record != null; }
        }

        public static CreationSaveResult Ok(CreationRecord record)
        {
            return new CreationSaveResult(record, null);
        }

        public static CreationSaveResult Failed(string error)
        {
            return new CreationSaveResult(
                null,
                string.IsNullOrEmpty(error) ? "The creation could not be saved." : error);
        }
    }

    /// <summary>A saved creation together with its drawing bytes.</summary>
    public sealed class CreationContent
    {
        public CreationContent(CreationRecord record, byte[] drawingPng)
        {
            Record = record;
            DrawingPng = drawingPng;
        }

        public CreationRecord Record { get; private set; }

        public byte[] DrawingPng { get; private set; }
    }

    /// <summary>
    /// One folder per creation under Application.persistentDataPath/creations:
    ///
    ///   creations/20261204-070500-ab12cd/
    ///     drawing.png
    ///     metadata.json
    ///
    /// A save writes into a ".tmp" folder first and then renames it, so a crash can leave a
    /// temporary folder but never a half-written creation in the list. Listing skips anything it
    /// cannot validate, one bad folder never hides the good ones, and every path comes from a
    /// checked id rather than from file contents.
    ///
    /// The store never touches Unity scene objects, so it is testable in EditMode against a
    /// temporary folder on disk.
    /// </summary>
    public sealed class CreationStore
    {
        private const string TemporarySuffix = ".tmp";

        private readonly string _root;
        private readonly CreationLimits _limits;
        private readonly Func<DateTime> _utcNow;

        public CreationStore()
            : this(ShakaLakaPaths.CreationsRoot, CreationLimits.Default)
        {
        }

        public CreationStore(string rootDirectory)
            : this(rootDirectory, CreationLimits.Default)
        {
        }

        public CreationStore(string rootDirectory, CreationLimits limits)
            : this(rootDirectory, limits, null)
        {
        }

        public CreationStore(string rootDirectory, CreationLimits limits, Func<DateTime> utcNow)
        {
            if (string.IsNullOrEmpty(rootDirectory))
            {
                throw new ArgumentException("rootDirectory must not be empty", nameof(rootDirectory));
            }

            _root = rootDirectory;
            _limits = limits;
            _utcNow = utcNow ?? new Func<DateTime>(() => DateTime.UtcNow);
        }

        public string RootDirectory
        {
            get { return _root; }
        }

        public async Task<CreationSaveResult> SaveAsync(
            byte[] drawingPng,
            string characterId,
            string characterName,
            CancellationToken cancellationToken)
        {
            if (drawingPng == null || drawingPng.Length == 0)
            {
                return CreationSaveResult.Failed("The drawing is empty, so there is nothing to save.");
            }

            if (drawingPng.Length > _limits.MaxDrawingBytes)
            {
                return CreationSaveResult.Failed("That drawing is too big to save.");
            }

            string safeCharacterId = (characterId ?? string.Empty).Trim();
            if (!CreationId.IsValid(safeCharacterId))
            {
                return CreationSaveResult.Failed("This creature has no character to remember yet.");
            }

            var record = new CreationRecord
            {
                version = CreationRecord.CurrentVersion,
                id = CreationId.New(),
                createdUtc = _utcNow().ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
                characterId = safeCharacterId,
                characterName = string.IsNullOrWhiteSpace(characterName)
                    ? safeCharacterId
                    : characterName.Trim(),
                drawingFile = CreationRecord.DrawingFileName
            };

            string json = JsonUtility.ToJson(record, true);

            try
            {
                RawSaveOutcome outcome = await Task.Run(
                    delegate { return SaveSync(record, json, drawingPng, cancellationToken); },
                    cancellationToken);
                LogWarnings(outcome.Warnings);
                return outcome.Result;
            }
            catch (OperationCanceledException)
            {
                return CreationSaveResult.Failed("Saving was cancelled.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not save a creation: " + exception.Message);
                return CreationSaveResult.Failed("The drawing could not be saved on this device.");
            }
        }

        /// <summary>Newest first, with a stable order when two were made in the same moment.</summary>
        public async Task<IReadOnlyList<CreationRecord>> ListAsync(CancellationToken cancellationToken)
        {
            List<RawRecord> rawRecords;
            try
            {
                rawRecords = await Task.Run(
                    delegate { return ReadRawRecordsSync(cancellationToken); },
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return new List<CreationRecord>();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not list creations: " + exception.Message);
                return new List<CreationRecord>();
            }

            var records = new List<CreationRecord>();
            for (int i = 0; i < rawRecords.Count; i++)
            {
                CreationRecord record = ParseRecord(rawRecords[i]);
                if (record != null)
                {
                    records.Add(record);
                }
            }

            records.Sort(delegate(CreationRecord a, CreationRecord b)
            {
                int byDate = b.CreatedUtc.CompareTo(a.CreatedUtc);
                return byDate != 0 ? byDate : string.CompareOrdinal(b.id, a.id);
            });

            return records;
        }

        /// <summary>Reads the metadata and the drawing, or null when it is gone or unreadable.</summary>
        public async Task<CreationContent> LoadAsync(string id, CancellationToken cancellationToken)
        {
            if (!CreationId.IsValid(id))
            {
                return null;
            }

            RawContent raw;
            try
            {
                raw = await Task.Run(
                    delegate { return LoadRawSync(id, cancellationToken); },
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not open a creation: " + exception.Message);
                return null;
            }

            if (!raw.Exists)
            {
                return null;
            }

            CreationRecord record = ParseRecord(raw.Record);
            if (record == null || raw.DrawingPng == null || raw.DrawingPng.Length == 0)
            {
                return null;
            }

            return new CreationContent(record, raw.DrawingPng);
        }

        /// <summary>Just the drawing bytes, for list thumbnails.</summary>
        public async Task<byte[]> ReadDrawingAsync(string id, CancellationToken cancellationToken)
        {
            if (!CreationId.IsValid(id))
            {
                return null;
            }

            string path = Path.Combine(_root, id, CreationRecord.DrawingFileName);

            try
            {
                return await Task.Run(
                    delegate
                    {
                        return File.Exists(path) ? File.ReadAllBytes(path) : null;
                    },
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not read a creation drawing: " + exception.Message);
                return null;
            }
        }

        /// <summary>Deletes the folder. False when the id is unsafe or the folder is already gone.</summary>
        public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
        {
            if (!CreationId.IsValid(id))
            {
                return false;
            }

            string directory = Path.Combine(_root, id);

            try
            {
                return await Task.Run(
                    delegate
                    {
                        if (!Directory.Exists(directory))
                        {
                            return false;
                        }

                        Directory.Delete(directory, true);
                        return true;
                    },
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not delete a creation: " + exception.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------- synchronous work

        private readonly struct RawSaveOutcome
        {
            public readonly CreationSaveResult Result;
            public readonly List<string> Warnings;

            public RawSaveOutcome(CreationSaveResult result, List<string> warnings)
            {
                Result = result;
                Warnings = warnings;
            }
        }

        private readonly struct RawRecord
        {
            public readonly string FolderName;
            public readonly string Json;
            public readonly string ReadError;

            public RawRecord(string folderName, string json, string readError)
            {
                FolderName = folderName;
                Json = json;
                ReadError = readError;
            }
        }

        private readonly struct RawContent
        {
            public readonly bool Exists;
            public readonly RawRecord Record;
            public readonly byte[] DrawingPng;

            public RawContent(bool exists, RawRecord record, byte[] drawingPng)
            {
                Exists = exists;
                Record = record;
                DrawingPng = drawingPng;
            }
        }

        private RawSaveOutcome SaveSync(
            CreationRecord record,
            string json,
            byte[] drawingPng,
            CancellationToken cancellationToken)
        {
            var warnings = new List<string>();

            if (!Directory.Exists(_root))
            {
                Directory.CreateDirectory(_root);
            }

            if (CountSync() >= _limits.MaxCreations)
            {
                return new RawSaveOutcome(
                    CreationSaveResult.Failed(
                        "There are already " + _limits.MaxCreations +
                        " saved drawings. Ask a grown-up to delete one first."),
                    warnings);
            }

            string temporary = Path.Combine(_root, record.id + TemporarySuffix);
            string final = Path.Combine(_root, record.id);

            try
            {
                DeleteDirectoryIfExists(temporary, warnings);
                Directory.CreateDirectory(temporary);

                cancellationToken.ThrowIfCancellationRequested();
                File.WriteAllBytes(Path.Combine(temporary, CreationRecord.DrawingFileName), drawingPng);

                File.WriteAllText(
                    Path.Combine(temporary, CreationRecord.MetadataFileName),
                    json,
                    new UTF8Encoding(false));

                cancellationToken.ThrowIfCancellationRequested();

                // The rename is the moment the creation exists: no reader can see half of it.
                Directory.Move(temporary, final);
                return new RawSaveOutcome(CreationSaveResult.Ok(record), warnings);
            }
            catch (OperationCanceledException)
            {
                DeleteDirectoryIfExists(temporary, warnings);
                throw;
            }
            catch (Exception exception)
            {
                DeleteDirectoryIfExists(temporary, warnings);
                warnings.Add("[Shaka Laka] Save failed: " + exception.Message);
                return new RawSaveOutcome(
                    CreationSaveResult.Failed("The drawing could not be saved on this device."),
                    warnings);
            }
        }

        private List<RawRecord> ReadRawRecordsSync(CancellationToken cancellationToken)
        {
            var records = new List<RawRecord>();

            if (!Directory.Exists(_root))
            {
                return records;
            }

            string[] directories = Directory.GetDirectories(_root);
            for (int i = 0; i < directories.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string directory = directories[i];
                string name = Path.GetFileName(directory);

                if (name.EndsWith(TemporarySuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!CreationId.IsValid(name))
                {
                    continue;
                }

                records.Add(ReadRawRecord(directory, name));
            }

            return records;
        }

        private RawContent LoadRawSync(string id, CancellationToken cancellationToken)
        {
            string directory = Path.Combine(_root, id);
            if (!Directory.Exists(directory))
            {
                return new RawContent(false, default(RawRecord), null);
            }

            RawRecord rawRecord = ReadRawRecord(directory, id);

            cancellationToken.ThrowIfCancellationRequested();

            string drawingPath = Path.Combine(directory, CreationRecord.DrawingFileName);
            byte[] png = File.Exists(drawingPath) ? File.ReadAllBytes(drawingPath) : null;
            return new RawContent(true, rawRecord, png);
        }

        private static RawRecord ReadRawRecord(string directory, string folderName)
        {
            string metadataPath = Path.Combine(directory, CreationRecord.MetadataFileName);

            try
            {
                if (!File.Exists(metadataPath))
                {
                    return new RawRecord(
                        folderName,
                        null,
                        "[Shaka Laka] Skipping a creation without metadata: " + folderName);
                }

                string json = File.ReadAllText(metadataPath, Encoding.UTF8);
                return new RawRecord(folderName, json, null);
            }
            catch (Exception exception)
            {
                return new RawRecord(
                    folderName,
                    null,
                    "[Shaka Laka] Skipping creation " + folderName + ": " + exception.Message);
            }
        }

        /// <summary>
        /// Parses and validates one metadata file on the calling thread. The folder name wins over
        /// the id inside the file, so even a hand-edited metadata file cannot make the app open or
        /// delete another folder.
        /// </summary>
        private static CreationRecord ParseRecord(RawRecord raw)
        {
            if (!string.IsNullOrEmpty(raw.ReadError))
            {
                Debug.LogWarning(raw.ReadError);
                return null;
            }

            try
            {
                CreationRecord record = JsonUtility.FromJson<CreationRecord>(raw.Json);
                if (record == null)
                {
                    Debug.LogWarning("[Shaka Laka] Skipping an unreadable creation: " + raw.FolderName);
                    return null;
                }

                record.id = raw.FolderName;

                string error;
                if (!record.TryValidate(out error))
                {
                    Debug.LogWarning("[Shaka Laka] Skipping creation " + raw.FolderName + ": " + error);
                    return null;
                }

                return record;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Shaka Laka] Skipping creation " + raw.FolderName + ": " + exception.Message);
                return null;
            }
        }

        private static void LogWarnings(List<string> warnings)
        {
            if (warnings == null)
            {
                return;
            }

            for (int i = 0; i < warnings.Count; i++)
            {
                Debug.LogWarning(warnings[i]);
            }
        }

        private int CountSync()
        {
            if (!Directory.Exists(_root))
            {
                return 0;
            }

            int count = 0;
            string[] directories = Directory.GetDirectories(_root);
            for (int i = 0; i < directories.Length; i++)
            {
                string name = Path.GetFileName(directories[i]);
                if (name.EndsWith(TemporarySuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (CreationId.IsValid(name))
                {
                    count++;
                }
            }

            return count;
        }

        private static void DeleteDirectoryIfExists(string directory, List<string> warnings)
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
            catch (Exception exception)
            {
                warnings.Add("[Shaka Laka] Could not clean up " + directory + ": " + exception.Message);
            }
        }
    }
}
