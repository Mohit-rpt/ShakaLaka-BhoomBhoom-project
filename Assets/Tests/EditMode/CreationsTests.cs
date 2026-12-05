using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using ShakaLaka.App;
using ShakaLaka.Creations;
using UnityEngine;

namespace ShakaLaka.Tests
{
    /// <summary>
    /// EditMode cover for saving, listing, reopening and deleting creations. These tests use a
    /// temporary folder on the machine, not a device; the on-device path is the same code.
    /// </summary>
    public class CreationsTests
    {
        private string _root;
        private DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "shakalaka-creations-" + Guid.NewGuid().ToString("N"));
            _now = new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        private CreationStore NewStore(int maxCreations = 100, int maxDrawingBytes = 100000)
        {
            return new CreationStore(
                _root,
                new CreationLimits(maxCreations, maxDrawingBytes),
                delegate
                {
                    _now = _now.AddMinutes(1);
                    return _now;
                });
        }

        private static byte[] FakePng(params byte[] extra)
        {
            var bytes = new List<byte> { 0x89, 0x50, 0x4E, 0x47 };
            bytes.AddRange(extra);
            return bytes.ToArray();
        }

        // ---------------------------------------------------------------- save and list

        [Test]
        public async Task SavingThenListingReturnsTheCreation()
        {
            CreationStore store = NewStore();

            CreationSaveResult saved = await store.SaveAsync(FakePng(), "dragon", "Dragon", CancellationToken.None);
            IReadOnlyList<CreationRecord> listed = await store.ListAsync(CancellationToken.None);

            Assert.IsTrue(saved.Success, saved.Error);
            Assert.IsTrue(CreationId.IsValid(saved.Record.id));
            Assert.AreEqual("dragon", saved.Record.characterId);
            Assert.AreEqual("Dragon", saved.Record.characterName);
            Assert.AreEqual("Dragon", saved.Record.DisplayName);
            Assert.AreEqual(1, listed.Count);
            Assert.AreEqual(saved.Record.id, listed[0].id);
            Assert.AreNotEqual(DateTime.MinValue, listed[0].CreatedUtc);
        }

        [Test]
        public async Task TheDrawingBytesComeBackUnchanged()
        {
            CreationStore store = NewStore();
            byte[] drawing = FakePng(1, 2, 3, 4, 5);

            CreationSaveResult saved = await store.SaveAsync(drawing, "dragon", "Dragon", CancellationToken.None);
            CreationContent content = await store.LoadAsync(saved.Record.id, CancellationToken.None);

            Assert.IsNotNull(content);
            CollectionAssert.AreEqual(drawing, content.DrawingPng);
            Assert.AreEqual("Dragon", content.Record.DisplayName);
        }

        [Test]
        public async Task ListingIsNewestFirst()
        {
            CreationStore store = NewStore();

            CreationSaveResult first = await store.SaveAsync(FakePng(), "ant", "Ant", CancellationToken.None);
            CreationSaveResult second = await store.SaveAsync(FakePng(), "bee", "Bee", CancellationToken.None);
            CreationSaveResult third = await store.SaveAsync(FakePng(), "cat", "Cat", CancellationToken.None);

            IReadOnlyList<CreationRecord> listed = await store.ListAsync(CancellationToken.None);

            Assert.AreEqual(3, listed.Count);
            Assert.AreEqual(third.Record.id, listed[0].id);
            Assert.AreEqual(second.Record.id, listed[1].id);
            Assert.AreEqual(first.Record.id, listed[2].id);
        }

        [Test]
        public async Task NothingSavedYetIsAnEmptyListNotAnError()
        {
            CreationStore store = NewStore();

            Assert.AreEqual(0, (await store.ListAsync(CancellationToken.None)).Count);
            Assert.IsNull(await store.LoadAsync("20261204-070500-abcdef", CancellationToken.None));
        }

        // ---------------------------------------------------------------- delete

        [Test]
        public async Task DeletingRemovesOnlyThatCreation()
        {
            CreationStore store = NewStore();
            CreationSaveResult keep = await store.SaveAsync(FakePng(), "ant", "Ant", CancellationToken.None);
            CreationSaveResult drop = await store.SaveAsync(FakePng(), "bee", "Bee", CancellationToken.None);

            bool deleted = await store.DeleteAsync(drop.Record.id, CancellationToken.None);
            IReadOnlyList<CreationRecord> listed = await store.ListAsync(CancellationToken.None);

            Assert.IsTrue(deleted);
            Assert.AreEqual(1, listed.Count);
            Assert.AreEqual(keep.Record.id, listed[0].id);
            Assert.IsNull(await store.LoadAsync(drop.Record.id, CancellationToken.None));
        }

        [Test]
        public async Task DeletingSomethingAlreadyGoneReportsFalse()
        {
            CreationStore store = NewStore();

            Assert.IsFalse(await store.DeleteAsync("20261204-070500-abcdef", CancellationToken.None));
        }

        // ---------------------------------------------------------------- safety and limits

        [Test]
        public async Task UnsafeIdsAreRejectedEverywhere()
        {
            CreationStore store = NewStore();
            CreationSaveResult saved = await store.SaveAsync(FakePng(), "ant", "Ant", CancellationToken.None);
            string outside = Path.Combine(Path.GetTempPath(), "shakalaka-escape.txt");
            File.WriteAllText(outside, "do not touch");

            string[] unsafeIds = { "../escape", "..", "a b", "a/b", "", null };

            foreach (string id in unsafeIds)
            {
                Assert.IsFalse(await store.DeleteAsync(id, CancellationToken.None), "deleted " + id);
                Assert.IsNull(await store.LoadAsync(id, CancellationToken.None), "loaded " + id);
            }

            Assert.IsTrue(File.Exists(outside));
            File.Delete(outside);
            Assert.AreEqual(1, (await store.ListAsync(CancellationToken.None)).Count);
            Assert.IsNotNull(saved.Record);
        }

        [Test]
        public async Task AnEmptyDrawingIsRefused()
        {
            CreationStore store = NewStore();

            CreationSaveResult result = await store.SaveAsync(new byte[0], "ant", "Ant", CancellationToken.None);

            Assert.IsFalse(result.Success);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Error));
            Assert.AreEqual(0, Directory.Exists(_root) ? Directory.GetDirectories(_root).Length : 0);
        }

        [Test]
        public async Task AnOversizedDrawingIsRefused()
        {
            CreationStore store = NewStore(maxDrawingBytes: 8);

            CreationSaveResult result = await store.SaveAsync(new byte[9], "ant", "Ant", CancellationToken.None);

            Assert.IsFalse(result.Success);
            Assert.AreEqual(0, (await store.ListAsync(CancellationToken.None)).Count);
        }

        [Test]
        public async Task ACharacterIdIsRequired()
        {
            CreationStore store = NewStore();

            Assert.IsFalse((await store.SaveAsync(FakePng(), "", "Ant", CancellationToken.None)).Success);
            Assert.IsFalse((await store.SaveAsync(FakePng(), "../bad", "Ant", CancellationToken.None)).Success);
        }

        [Test]
        public async Task TheCreationLimitStopsSavingWithAFriendlyReason()
        {
            CreationStore store = NewStore(maxCreations: 1);

            CreationSaveResult first = await store.SaveAsync(FakePng(), "ant", "Ant", CancellationToken.None);
            CreationSaveResult second = await store.SaveAsync(FakePng(), "bee", "Bee", CancellationToken.None);

            Assert.IsTrue(first.Success);
            Assert.IsFalse(second.Success);
            StringAssert.Contains("grown-up", second.Error);
            Assert.AreEqual(1, (await store.ListAsync(CancellationToken.None)).Count);
        }

        // ---------------------------------------------------------------- reading what is on disk

        [Test]
        public async Task ACorruptCreationIsSkippedWithoutHidingTheGoodOnes()
        {
            CreationStore store = NewStore();
            CreationSaveResult good = await store.SaveAsync(FakePng(), "ant", "Ant", CancellationToken.None);

            string broken = Path.Combine(_root, "20261204-080000-broken");
            Directory.CreateDirectory(broken);
            File.WriteAllText(Path.Combine(broken, CreationRecord.MetadataFileName), "{ not json");

            IReadOnlyList<CreationRecord> listed = await store.ListAsync(CancellationToken.None);

            Assert.AreEqual(1, listed.Count);
            Assert.AreEqual(good.Record.id, listed[0].id);
        }

        [Test]
        public async Task AMetadataFileCannotChangeTheFolderItBelongsTo()
        {
            string folderName = "20261204-080000-safe01";
            string folder = Path.Combine(_root, folderName);
            Directory.CreateDirectory(folder);
            File.WriteAllText(
                Path.Combine(folder, CreationRecord.MetadataFileName),
                "{\"version\":1,\"id\":\"../../escape\",\"createdUtc\":\"2026-12-04T08:00:00.0000000Z\"," +
                "\"characterId\":\"ant\",\"characterName\":\"Ant\",\"drawingFile\":\"drawing.png\"}");

            IReadOnlyList<CreationRecord> listed =
                await NewStore().ListAsync(CancellationToken.None);

            Assert.AreEqual(1, listed.Count);
            Assert.AreEqual(folderName, listed[0].id, "the folder name must win over the file contents");
        }

        [Test]
        public async Task ALeftoverTemporaryFolderIsNeverListed()
        {
            Directory.CreateDirectory(Path.Combine(_root, "20261204-070500-abcdef.tmp"));

            Assert.AreEqual(0, (await NewStore().ListAsync(CancellationToken.None)).Count);
        }

        [Test]
        public async Task SavingLeavesNoTemporaryFolderBehind()
        {
            CreationStore store = NewStore();

            await store.SaveAsync(FakePng(), "ant", "Ant", CancellationToken.None);

            foreach (string directory in Directory.GetDirectories(_root))
            {
                StringAssert.DoesNotContain(".tmp", Path.GetFileName(directory));
            }
        }

        // ---------------------------------------------------------------- ids and labels

        [Test]
        public void IDsAreSafeFolderNames()
        {
            string id = CreationId.New();

            Assert.IsTrue(CreationId.IsValid(id));
            StringAssert.DoesNotContain("/", id);
            StringAssert.DoesNotContain("\\", id);
            StringAssert.DoesNotContain("..", id);

            Assert.IsFalse(CreationId.IsValid(null));
            Assert.IsFalse(CreationId.IsValid(""));
            Assert.IsFalse(CreationId.IsValid(".hidden"));
            Assert.IsFalse(CreationId.IsValid("with space"));
        }

        [Test]
        public void DatesReadAsTodayYesterdayAndThenTheDate()
        {
            var localNow = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Local);

            Assert.AreEqual("Made today", CreationLabels.DescribeDate(localNow.AddHours(-2).ToUniversalTime(), localNow));
            Assert.AreEqual("Made yesterday", CreationLabels.DescribeDate(localNow.AddDays(-1).ToUniversalTime(), localNow));
            StringAssert.Contains("December", CreationLabels.DescribeDate(localNow.AddDays(-3).ToUniversalTime(), localNow));
        }

        [Test]
        public void CountWordingStaysFriendly()
        {
            Assert.AreEqual(CreationLabels.EmptyTitle, CreationLabels.Count(0));
            Assert.AreEqual("1 creation", CreationLabels.Count(1));
            Assert.AreEqual("4 creations", CreationLabels.Count(4));
        }

        // ---------------------------------------------------------------- app wiring

        [Test]
        public void HomeCanOpenCreationsAndCreationsCanOpenAPreview()
        {
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Home, AppScreenId.Creations));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Creations, AppScreenId.Home));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Creations, AppScreenId.Preview));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Creations, AppScreenId.Drawing));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Splash, AppScreenId.Creations));
        }

        [Test]
        public void AReopenedCreationHasItsOwnCopy()
        {
            PreviewCardContent found = PreviewCopy.ForSavedCreation("Dragon", true);
            PreviewCardContent missing = PreviewCopy.ForSavedCreation("Dragon", false);

            Assert.IsTrue(found.ShowCharacter);
            StringAssert.Contains("Dragon", found.Message);

            Assert.IsFalse(missing.ShowCharacter);
            StringAssert.Contains("drawing", missing.Message);
        }
    }
}
