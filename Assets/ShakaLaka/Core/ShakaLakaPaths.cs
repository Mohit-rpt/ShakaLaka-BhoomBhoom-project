using System;
using System.IO;
using UnityEngine;

namespace ShakaLaka.Core
{
    /// <summary>
    /// Canonical on-device locations. Everything created by the app lives under
    /// Application.persistentDataPath so it survives app restarts.
    /// </summary>
    public static class ShakaLakaPaths
    {
        public const string CreationsFolderName = "creations";

        public static string PersistentRoot
        {
            get { return Application.persistentDataPath; }
        }

        public static string CreationsRoot
        {
            get { return Path.Combine(PersistentRoot, CreationsFolderName); }
        }

        public static string CreationDirectory(string creationId)
        {
            if (string.IsNullOrEmpty(creationId))
            {
                throw new ArgumentException("creationId must not be empty", nameof(creationId));
            }

            return Path.Combine(CreationsRoot, creationId);
        }

        public static string EnsureDirectory(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("path must not be empty", nameof(path));
            }

            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            return path;
        }

        /// <summary>Sortable id: 20261204-070500-ab12cd.</summary>
        public static string NewCreationId()
        {
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            return stamp + "-" + suffix;
        }
    }
}
