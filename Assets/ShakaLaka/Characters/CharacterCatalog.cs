using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShakaLaka.Characters
{
    [Serializable]
    public sealed class CharacterCatalogDocument
    {
        public int version;
        public CharacterDefinition[] characters;
    }

    /// <summary>
    /// The curated list of characters the app may show. An empty catalog is a valid state:
    /// the app runs and reports that no characters are installed instead of failing.
    /// Invalid entries are rejected individually and reported through <see cref="Errors"/>
    /// so one bad row cannot hide the rest of the catalog.
    /// </summary>
    public sealed class CharacterCatalog
    {
        private readonly List<CharacterDefinition> _characters;
        private readonly List<string> _errors;
        private readonly Dictionary<string, CharacterDefinition> _byId;

        private CharacterCatalog(List<CharacterDefinition> characters, List<string> errors)
        {
            _characters = characters;
            _errors = errors;
            _byId = new Dictionary<string, CharacterDefinition>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < characters.Count; i++)
            {
                _byId[characters[i].Id] = characters[i];
            }
        }

        public IReadOnlyList<CharacterDefinition> Characters
        {
            get { return _characters; }
        }

        public IReadOnlyList<string> Errors
        {
            get { return _errors; }
        }

        public int Version { get; private set; }

        public bool IsEmpty
        {
            get { return _characters.Count == 0; }
        }

        public bool HasErrors
        {
            get { return _errors.Count > 0; }
        }

        public int Count
        {
            get { return _characters.Count; }
        }

        public bool TryGet(string id, out CharacterDefinition definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(id))
            {
                return false;
            }

            return _byId.TryGetValue(id.Trim(), out definition);
        }

        public CharacterDefinition FirstOrDefault()
        {
            return _characters.Count > 0 ? _characters[0] : null;
        }

        public static CharacterCatalog CreateEmpty(string reason)
        {
            var errors = new List<string>();
            if (!string.IsNullOrEmpty(reason))
            {
                errors.Add(reason);
            }

            return new CharacterCatalog(new List<CharacterDefinition>(), errors);
        }

        public static CharacterCatalog Parse(string json)
        {
            var errors = new List<string>();
            var characters = new List<CharacterDefinition>();

            if (string.IsNullOrWhiteSpace(json))
            {
                errors.Add("Character catalog is empty.");
                return new CharacterCatalog(characters, errors);
            }

            CharacterCatalogDocument document;
            try
            {
                document = JsonUtility.FromJson<CharacterCatalogDocument>(json);
            }
            catch (Exception e)
            {
                errors.Add("Character catalog JSON could not be parsed: " + e.Message);
                return new CharacterCatalog(characters, errors);
            }

            if (document == null)
            {
                errors.Add("Character catalog JSON produced no document.");
                return new CharacterCatalog(characters, errors);
            }

            if (document.characters == null)
            {
                errors.Add("Catalog has no \"characters\" array.");
                return new CharacterCatalog(characters, errors) { Version = document.version };
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < document.characters.Length; i++)
            {
                CharacterDefinition definition = document.characters[i];
                if (definition == null)
                {
                    errors.Add("Character entry " + i + " is null.");
                    continue;
                }

                string error;
                if (!definition.TryValidate(out error))
                {
                    string name = string.IsNullOrEmpty(definition.Id) ? "no id" : definition.Id;
                    errors.Add("Character " + name + " rejected: " + error);
                    continue;
                }

                if (!seen.Add(definition.Id))
                {
                    errors.Add("Duplicate character id '" + definition.Id + "' ignored.");
                    continue;
                }

                characters.Add(definition);
            }

            return new CharacterCatalog(characters, errors) { Version = document.version };
        }
    }
}
