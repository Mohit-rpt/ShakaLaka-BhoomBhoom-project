using NUnit.Framework;
using ShakaLaka.Characters;

namespace ShakaLaka.Tests
{
    public class CharacterCatalogTests
    {
        private const string ValidEntry =
            "{" +
            "\"id\":\"friendly-dragon\"," +
            "\"displayName\":\"Friendly Dragon\"," +
            "\"file\":\"friendly-dragon.glb\"," +
            "\"sourceUrl\":\"https://example.com/dragon\"," +
            "\"author\":\"Example Artist\"," +
            "\"license\":\"CC-BY-4.0\"," +
            "\"licenseUrl\":\"https://creativecommons.org/licenses/by/4.0/\"," +
            "\"attributionRequired\":true," +
            "\"attributionText\":\"Friendly Dragon by Example Artist\"," +
            "\"rigged\":true," +
            "\"animations\":[\"Idle\",\"Wave\"]," +
            "\"idleAnimation\":\"Idle\"," +
            "\"triangleCount\":12000," +
            "\"fileBytes\":3456789" +
            "}";

        private static string CatalogWith(string entries)
        {
            return "{\"version\":1,\"characters\":[" + entries + "]}";
        }

        [Test]
        public void EmptyCatalogIsValidAndEmpty()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse("{\"version\":1,\"characters\":[]}");

            Assert.IsTrue(catalog.IsEmpty);
            Assert.IsFalse(catalog.HasErrors);
            Assert.AreEqual(0, catalog.Count);
            Assert.AreEqual(1, catalog.Version);
            Assert.IsNull(catalog.FirstOrDefault());
        }

        [Test]
        public void ParsesAValidEntry()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(ValidEntry));

            Assert.IsFalse(catalog.HasErrors, string.Join("; ", catalog.Errors));
            Assert.AreEqual(1, catalog.Count);

            CharacterDefinition definition = catalog.FirstOrDefault();
            Assert.AreEqual("friendly-dragon", definition.Id);
            Assert.AreEqual("Friendly Dragon", definition.DisplayNameOrId);
            Assert.AreEqual("friendly-dragon.glb", definition.FileName);
            Assert.AreEqual("CC-BY-4.0", definition.license);
            Assert.AreEqual("Idle", definition.idleAnimation);
            Assert.IsTrue(definition.rigged);
            Assert.IsTrue(definition.HasAnimations);
            Assert.AreEqual(2, definition.animations.Length);
        }

        [Test]
        public void LookupIgnoresCaseAndSurroundingSpace()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(ValidEntry));

            CharacterDefinition definition;
            Assert.IsTrue(catalog.TryGet("FRIENDLY-DRAGON", out definition));
            Assert.AreEqual("friendly-dragon", definition.Id);

            Assert.IsTrue(catalog.TryGet("  friendly-dragon  ", out definition));
            Assert.IsFalse(catalog.TryGet("missing-character", out definition));
            Assert.IsNull(definition);
            Assert.IsFalse(catalog.TryGet(null, out definition));
        }

        [Test]
        public void DuplicateIdsAreRejectedAndReported()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(ValidEntry + "," + ValidEntry));

            Assert.AreEqual(1, catalog.Count);
            Assert.IsTrue(catalog.HasErrors);
            StringAssert.Contains("Duplicate", catalog.Errors[0]);
        }

        [Test]
        public void EntryWithoutAnIdIsRejected()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(
                "{\"file\":\"x.glb\",\"license\":\"CC0\",\"author\":\"A\"}"));

            Assert.AreEqual(0, catalog.Count);
            Assert.IsTrue(catalog.HasErrors);
            StringAssert.Contains("id is missing", catalog.Errors[0]);
        }

        [Test]
        public void EntryWithoutAGlbFileIsRejected()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(
                "{\"id\":\"x\",\"file\":\"x.gltf\",\"license\":\"CC0\",\"author\":\"A\"}"));

            Assert.AreEqual(0, catalog.Count);
            StringAssert.Contains(".glb", catalog.Errors[0]);
        }

        [Test]
        public void EntryWithAPathInTheFileNameIsRejected()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(
                "{\"id\":\"x\",\"file\":\"../../x.glb\",\"license\":\"CC0\",\"author\":\"A\"}"));

            Assert.AreEqual(0, catalog.Count);
            StringAssert.Contains("bare file name", catalog.Errors[0]);
        }

        [Test]
        public void EntryWithoutALicenceIsRejected()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(
                "{\"id\":\"x\",\"file\":\"x.glb\",\"author\":\"A\"}"));

            Assert.AreEqual(0, catalog.Count);
            StringAssert.Contains("license", catalog.Errors[0]);
        }

        [Test]
        public void EntryWithoutAnyAttributionTrailIsRejected()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse(CatalogWith(
                "{\"id\":\"x\",\"file\":\"x.glb\",\"license\":\"CC0\"}"));

            Assert.AreEqual(0, catalog.Count);
            StringAssert.Contains("sourceUrl", catalog.Errors[0]);
        }

        [Test]
        public void MalformedJsonDoesNotThrow()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse("{ this is not json");

            Assert.IsTrue(catalog.IsEmpty);
            Assert.IsTrue(catalog.HasErrors);
            StringAssert.Contains("could not be parsed", catalog.Errors[0]);
        }

        [Test]
        public void BlankJsonIsReported()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse("   ");

            Assert.IsTrue(catalog.IsEmpty);
            Assert.IsTrue(catalog.HasErrors);
        }

        [Test]
        public void DocumentWithoutCharactersArrayIsReported()
        {
            CharacterCatalog catalog = CharacterCatalog.Parse("{\"version\":1}");

            Assert.IsTrue(catalog.IsEmpty);
            Assert.IsTrue(catalog.HasErrors);
            StringAssert.Contains("characters", catalog.Errors[0]);
        }

        [Test]
        public void CreateEmptyKeepsTheReason()
        {
            CharacterCatalog catalog = CharacterCatalog.CreateEmpty("nothing installed");

            Assert.IsTrue(catalog.IsEmpty);
            Assert.AreEqual(1, catalog.Errors.Count);
            Assert.AreEqual("nothing installed", catalog.Errors[0]);
        }
    }
}
