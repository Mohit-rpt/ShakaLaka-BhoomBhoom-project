using System.Collections.Generic;
using NUnit.Framework;
using ShakaLaka.AI;
using ShakaLaka.App;
using ShakaLaka.Characters;

namespace ShakaLaka.Tests
{
    public class AppFlowTests
    {
        // ---------------------------------------------------------------- transitions

        [Test]
        public void TheFlowStartsOnTheSplashScreen()
        {
            var flow = new AppFlow();

            Assert.AreEqual(AppScreenId.Splash, flow.Current);
        }

        [Test]
        public void SplashOnlyGoesToHome()
        {
            var flow = new AppFlow();

            Assert.IsTrue(flow.Go(AppScreenId.Home));
            Assert.AreEqual(AppScreenId.Home, flow.Current);

            var second = new AppFlow();
            Assert.IsFalse(second.Go(AppScreenId.Drawing));
            Assert.IsFalse(second.Go(AppScreenId.Preview));
            Assert.AreEqual(AppScreenId.Splash, second.Current);
        }

        [Test]
        public void TheWholeFlowWalksFromSplashToPreviewAndBack()
        {
            var flow = new AppFlow();
            var visited = new List<AppScreenId>();
            flow.Changed += delegate(AppScreenId id) { visited.Add(id); };

            Assert.IsTrue(flow.Go(AppScreenId.Home));
            Assert.IsTrue(flow.Go(AppScreenId.Drawing));
            Assert.IsTrue(flow.Go(AppScreenId.Processing));
            Assert.IsTrue(flow.Go(AppScreenId.Preview));
            Assert.IsTrue(flow.Go(AppScreenId.Home));

            CollectionAssert.AreEqual(
                new[]
                {
                    AppScreenId.Home,
                    AppScreenId.Drawing,
                    AppScreenId.Processing,
                    AppScreenId.Preview,
                    AppScreenId.Home
                },
                visited);
        }

        [Test]
        public void ProcessingCanReturnToDrawingOrHome()
        {
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Processing, AppScreenId.Drawing));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Processing, AppScreenId.Home));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Processing, AppScreenId.Preview));
        }

        [Test]
        public void PreviewCanDrawAgainGoHomeOrRetryProcessing()
        {
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Preview, AppScreenId.Drawing));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Preview, AppScreenId.Home));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Preview, AppScreenId.Processing));
        }

        [Test]
        public void IllegalTransitionsAreRefusedAndDoNotRaiseEvents()
        {
            var flow = new AppFlow(AppScreenId.Home);
            int changes = 0;
            flow.Changed += delegate { changes++; };

            Assert.IsFalse(flow.Go(AppScreenId.Preview));
            Assert.IsFalse(flow.Go(AppScreenId.Processing));
            Assert.IsFalse(flow.Go(AppScreenId.Splash));
            Assert.IsFalse(flow.Go(AppScreenId.Home), "staying on the same screen is not a transition");
            Assert.AreEqual(0, changes);
            Assert.AreEqual(AppScreenId.Home, flow.Current);
        }

        // ---------------------------------------------------------------- preview copy

        [Test]
        public void AConfidentMatchCelebratesTheCreature()
        {
            PreviewCardContent content = PreviewCopy.For(Outcome(
                200,
                "{\"requestId\":\"r\",\"characterId\":\"friendly-dragon\",\"confidence\":0.9," +
                "\"label\":\"dragon\",\"alternatives\":[],\"source\":\"gemini\",\"fallback\":false}"));

            Assert.AreEqual("Look what you drew!", content.Title);
            StringAssert.Contains("dragon", content.Message);
            Assert.IsTrue(content.ShowCharacter);
        }

        [Test]
        public void ALowConfidenceMatchIsPresentedAsAQuestion()
        {
            PreviewCardContent content = PreviewCopy.For(Outcome(
                200,
                "{\"requestId\":\"r\",\"characterId\":\"friendly-dragon\",\"confidence\":0.1," +
                "\"label\":\"dragon\",\"alternatives\":[],\"source\":\"gemini\",\"fallback\":false}"));

            Assert.AreEqual("Is this your creature?", content.Title);
            Assert.IsTrue(content.ShowCharacter);
        }

        [Test]
        public void AServerFlaggedFallbackIsNotCelebrated()
        {
            PreviewCardContent content = PreviewCopy.For(Outcome(
                200,
                "{\"requestId\":\"r\",\"characterId\":\"friendly-dragon\",\"confidence\":0.9," +
                "\"label\":\"dragon\",\"alternatives\":[],\"source\":\"catalog\",\"fallback\":true}"));

            Assert.AreEqual("A friend is here", content.Title);
            StringAssert.Contains("not sure", content.Message);
            Assert.IsTrue(content.ShowCharacter);
        }

        [Test]
        public void ADeadBackendOffersAFriendInstead()
        {
            PreviewCardContent content = PreviewCopy.For(OutcomeFromTransport(RecognitionFailure.Network));

            Assert.AreEqual("The drawing helper is resting", content.Title);
            StringAssert.Contains("not here right now", content.Message);
            Assert.IsTrue(content.ShowCharacter);
        }

        [Test]
        public void ADeadBackendWithNoCatalogAsksForAGrownUp()
        {
            PreviewCardContent content = PreviewCopy.For(
                new RecognitionOutcomeResolver(CharacterCatalog.Parse("{\"version\":1,\"characters\":[]}"), new RecognitionOptions())
                    .Resolve(RecognitionResponse.FromTransport(RecognitionFailure.Network, 30, "offline"), 1));

            Assert.IsFalse(content.ShowCharacter);
            StringAssert.Contains("grown-up", content.Message);
        }

        [Test]
        public void ARejectedDrawingAsksToDrawAgainWithoutACharacter()
        {
            PreviewCardContent content = PreviewCopy.For(Outcome(400, "{\"code\":\"invalid_image\"}"));

            Assert.AreEqual("Let's draw it again", content.Title);
            Assert.IsFalse(content.ShowCharacter);
        }

        [Test]
        public void AMissingOutcomeStillProducesAValidCard()
        {
            PreviewCardContent content = PreviewCopy.For(null);

            Assert.IsFalse(string.IsNullOrEmpty(content.Title));
            Assert.IsFalse(string.IsNullOrEmpty(content.Message));
            Assert.IsFalse(content.ShowCharacter);
        }

        // ---------------------------------------------------------------- helpers

        private static CharacterCatalog Catalog()
        {
            return CharacterCatalog.Parse(
                "{\"version\":1,\"characters\":[{\"id\":\"friendly-dragon\",\"displayName\":\"Friendly Dragon\"," +
                "\"file\":\"friendly-dragon.glb\",\"license\":\"CC0-1.0\",\"author\":\"Test\"}]}");
        }

        private static RecognitionOutcome Outcome(int status, string body)
        {
            return new RecognitionOutcomeResolver(Catalog(), new RecognitionOptions())
                .Resolve(RecognitionResponse.FromHttp(status, body, 40), 1);
        }

        private static RecognitionOutcome OutcomeFromTransport(RecognitionFailure failure)
        {
            return new RecognitionOutcomeResolver(Catalog(), new RecognitionOptions())
                .Resolve(RecognitionResponse.FromTransport(failure, 40, "offline"), 1);
        }
    }
}
