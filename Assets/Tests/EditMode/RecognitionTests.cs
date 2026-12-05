using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;
using ShakaLaka.AI;
using ShakaLaka.Characters;

namespace ShakaLaka.Tests
{
    public class RecognitionTests
    {
        private const string DragonJson =
            "{\"requestId\":\"req-1\",\"characterId\":\"friendly-dragon\",\"confidence\":0.82,\"label\":\"dragon\"," +
            "\"alternatives\":[{\"characterId\":\"sleepy-cat\",\"confidence\":0.41}],\"source\":\"gemini\",\"fallback\":false}";

        // ---------------------------------------------------------------- fixtures

        private static CharacterCatalog Catalog()
        {
            return CharacterCatalog.Parse(
                "{\"version\":1,\"characters\":[" +
                Entry("friendly-dragon", "Friendly Dragon") + "," +
                Entry("sleepy-cat", "Cat") +
                "]}");
        }

        private static CharacterCatalog EmptyCatalog()
        {
            return CharacterCatalog.Parse("{\"version\":1,\"characters\":[]}");
        }

        private static string Entry(string id, string displayName)
        {
            return "{\"id\":\"" + id + "\",\"displayName\":\"" + displayName + "\",\"file\":\"" + id +
                ".glb\",\"license\":\"CC0-1.0\",\"author\":\"Test\"}";
        }

        private static string Success(string characterId, float confidence, string alternatives, bool fallback)
        {
            return "{\"requestId\":\"req-1\",\"characterId\":\"" + characterId + "\",\"confidence\":" +
                confidence.ToString("R", CultureInfo.InvariantCulture) + ",\"label\":\"creature\"," +
                "\"alternatives\":[" + alternatives + "],\"source\":\"gemini\",\"fallback\":" +
                (fallback ? "true" : "false") + "}";
        }

        private static string Alternative(string characterId, float confidence)
        {
            return "{\"characterId\":\"" + characterId + "\",\"confidence\":" +
                confidence.ToString("R", CultureInfo.InvariantCulture) + "}";
        }

        private static RecognitionOutcomeResolver Resolver(CharacterCatalog catalog)
        {
            return new RecognitionOutcomeResolver(catalog, new RecognitionOptions());
        }

        // ---------------------------------------------------------------- options

        [Test]
        public void DefaultOptionsMatchTheContract()
        {
            var options = new RecognitionOptions();

            Assert.AreEqual(20, options.TimeoutSeconds);
            Assert.AreEqual(0.4f, options.MinimumConfidence, 0.0001f);
            Assert.AreEqual("en", options.Locale);
            Assert.IsTrue(options.RetryOnNetworkError);
        }

        [Test]
        public void OptionsAreClampedIntoUsableRanges()
        {
            var options = new RecognitionOptions
            {
                TimeoutSeconds = 0,
                MinimumConfidence = 4f,
                Locale = "  ",
                BaseUrl = ""
            }.Normalised();

            Assert.AreEqual(20, options.TimeoutSeconds);
            Assert.AreEqual(1f, options.MinimumConfidence, 0.0001f);
            Assert.AreEqual("en", options.Locale);
            Assert.AreEqual(RecognitionSettings.DefaultBaseUrl, options.BaseUrl);
        }

        // ---------------------------------------------------------------- URL

        [Test]
        public void BuildUrlJoinsThePathAndTrimsTrailingSlashes()
        {
            Uri url;
            string error;

            Assert.IsTrue(RecognitionRequest.TryBuildUrl("http://192.168.1.20:8080/", out url, out error), error);
            Assert.AreEqual("http://192.168.1.20:8080/api/v1/recognize", url.ToString());

            Assert.IsTrue(RecognitionRequest.TryBuildUrl("  https://example.com/base  ", out url, out error), error);
            Assert.AreEqual("https://example.com/base/api/v1/recognize", url.ToString());
        }

        [Test]
        public void BuildUrlRejectsBlankOrNonHttpAddresses()
        {
            Uri url;
            string error;

            Assert.IsFalse(RecognitionRequest.TryBuildUrl("", out url, out error));
            Assert.IsNotNull(error);

            Assert.IsFalse(RecognitionRequest.TryBuildUrl("not a url", out url, out error));
            Assert.IsFalse(RecognitionRequest.TryBuildUrl("ftp://example.com", out url, out error));
            StringAssert.Contains("http", error);
        }

        // ---------------------------------------------------------------- multipart

        [Test]
        public void MultipartBodyCarriesThePngAndLocale()
        {
            byte[] body = RecognitionRequest.BuildMultipartBody(new byte[] { 1, 2, 3 }, "en-GB", "BOUNDARY");
            string text = Encoding.UTF8.GetString(body);

            StringAssert.StartsWith("--BOUNDARY\r\n", text);
            StringAssert.Contains("Content-Disposition: form-data; name=\"image\"; filename=\"drawing.png\"", text);
            StringAssert.Contains("Content-Type: image/png", text);
            StringAssert.Contains("Content-Disposition: form-data; name=\"locale\"", text);
            StringAssert.Contains("en-GB", text);
            StringAssert.EndsWith("--BOUNDARY--\r\n", text);
            Assert.Greater(body.Length, 3);
        }

        [Test]
        public void MultipartBodyOmitsABlankLocale()
        {
            byte[] body = RecognitionRequest.BuildMultipartBody(new byte[] { 9 }, null, "BOUNDARY");
            string text = Encoding.UTF8.GetString(body);

            Assert.IsFalse(text.Contains("name=\"locale\""));
        }

        [Test]
        public void MultipartBodyRejectsAnEmptyDrawing()
        {
            Assert.Throws<ArgumentException>(delegate
            {
                RecognitionRequest.BuildMultipartBody(new byte[0], "en", "BOUNDARY");
            });
        }

        // ---------------------------------------------------------------- parsing

        [Test]
        public void ParsesASuccessBody()
        {
            RecognitionSuccessDto dto;

            Assert.IsTrue(RecognitionResponseParser.TryParseSuccess(DragonJson, out dto));
            Assert.AreEqual("friendly-dragon", dto.characterId);
            Assert.AreEqual(0.82f, dto.confidence, 0.0001f);
            Assert.AreEqual("dragon", dto.label);
            Assert.AreEqual(1, dto.alternatives.Length);
            Assert.AreEqual("sleepy-cat", dto.alternatives[0].characterId);
            Assert.IsFalse(dto.fallback);
        }

        [Test]
        public void RejectsUnusableSuccessBodies()
        {
            RecognitionSuccessDto dto;

            Assert.IsFalse(RecognitionResponseParser.TryParseSuccess("", out dto));
            Assert.IsFalse(RecognitionResponseParser.TryParseSuccess("not json", out dto));
            Assert.IsFalse(RecognitionResponseParser.TryParseSuccess("{\"confidence\":0.4}", out dto));
        }

        [Test]
        public void ParsesAnErrorBody()
        {
            RecognitionErrorDto dto;

            Assert.IsTrue(RecognitionResponseParser.TryParseError(
                "{\"code\":\"unrecognized\",\"message\":\"Could not match.\",\"requestId\":\"r-2\"}",
                out dto));
            Assert.AreEqual("unrecognized", dto.code);
            Assert.AreEqual("r-2", dto.requestId);
        }

        // ---------------------------------------------------------------- resolving a success

        [Test]
        public void AConfidentCatalogMatchIsReturnedWithAlternatives()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(
                200,
                Success(
                    "friendly-dragon",
                    0.82f,
                    Alternative("sleepy-cat", 0.41f) + "," +
                    Alternative("made-up-id", 0.3f) + "," +
                    Alternative("friendly-dragon", 0.2f),
                    false),
                120);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Matched, outcome.Status);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
            Assert.AreEqual(0.82f, outcome.Confidence, 0.0001f);
            Assert.IsFalse(outcome.IsFallback);
            Assert.AreEqual(RecognitionMessages.Matched, outcome.Message);
            Assert.AreEqual("req-1", outcome.RequestId);
            CollectionAssert.AreEqual(new[] { "sleepy-cat" }, outcome.AlternativeCharacterIds);
            Assert.IsTrue(outcome.ShouldOfferCharacter);
        }

        [Test]
        public void AMatchBelowTheThresholdIsOfferedAsAQuestion()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(
                200,
                Success("friendly-dragon", 0.2f, "", false),
                80);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.LowConfidence, outcome.Status);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
            Assert.AreEqual(RecognitionMessages.LowConfidence, outcome.Message);
            Assert.IsFalse(outcome.IsFallback);
            Assert.IsTrue(outcome.ShouldOfferCharacter);
        }

        [Test]
        public void AServerFlaggedFallbackIsNeverPresentedAsConfident()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(
                200,
                Success("sleepy-cat", 0.9f, "", true),
                60);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Matched, outcome.Status);
            Assert.IsTrue(outcome.IsFallback);
        }

        [Test]
        public void AnUnknownIdFallsBackToTheFirstKnownAlternative()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(
                200,
                Success("invented-character", 0.7f, Alternative("sleepy-cat", 0.5f), false),
                50);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Matched, outcome.Status);
            Assert.AreEqual("sleepy-cat", outcome.Character.Id);
            Assert.IsTrue(outcome.IsFallback);
        }

        [Test]
        public void AnAnswerWithNoKnownIdNeverInventsACharacter()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(
                200,
                Success("invented-character", 0.95f, Alternative("also-invented", 0.9f), false),
                50);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
            Assert.AreEqual(RecognitionFailure.CatalogMismatch, outcome.Failure);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
            Assert.IsTrue(outcome.IsFallback);
        }

        // ---------------------------------------------------------------- contract failures

        [Test]
        public void A422OffersTheFirstInstalledCharacter()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(422, "{\"code\":\"unrecognized\"}", 40);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Unrecognized, outcome.Status);
            Assert.AreEqual(RecognitionFailure.Unrecognized, outcome.Failure);
            Assert.AreEqual(RecognitionMessages.Unrecognized, outcome.Message);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
            Assert.IsTrue(outcome.IsFallback);
        }

        [Test]
        public void A400AsksTheChildToDrawAgainWithoutACharacter()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(400, "{\"code\":\"invalid_image\"}", 20);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.InvalidDrawing, outcome.Status);
            Assert.IsNull(outcome.Character);
            Assert.IsFalse(outcome.ShouldOfferCharacter);
            Assert.AreEqual(RecognitionMessages.InvalidDrawing, outcome.Message);
        }

        [Test]
        public void A415IsAlsoADrawingProblem()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(415, "{\"code\":\"unsupported_media\"}", 20);

            Assert.AreEqual(RecognitionStatus.InvalidDrawing, Resolver(Catalog()).Resolve(response, 1).Status);
        }

        [Test]
        public void A429AsksForAPauseAndOffersAFriend()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(429, "{\"code\":\"rate_limited\"}", 20);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.RateLimited, outcome.Status);
            Assert.AreEqual(RecognitionMessages.RateLimited, outcome.Message);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
        }

        [Test]
        public void A502IsUnavailableAndStillOffersAFriend()
        {
            RecognitionResponse response = RecognitionResponse.FromHttp(502, "not json at all", 30);

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
            Assert.AreEqual(RecognitionFailure.ServerError, outcome.Failure);
            Assert.AreEqual(RecognitionMessages.Unavailable, outcome.Message);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
            Assert.IsTrue(outcome.ShouldOfferCharacter);
        }

        [Test]
        public void NetworkFailureIsUnavailableWithAFriendlyMessage()
        {
            RecognitionResponse response = RecognitionResponse.FromTransport(
                RecognitionFailure.Network,
                500,
                "Cannot resolve host");

            RecognitionOutcome outcome = Resolver(Catalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
            Assert.AreEqual(RecognitionFailure.Network, outcome.Failure);
            Assert.AreEqual(RecognitionMessages.Unavailable, outcome.Message);
            Assert.AreEqual(0, outcome.HttpStatus);
        }

        [Test]
        public void WithNoCharactersInstalledTheFallbackSaysSo()
        {
            RecognitionResponse response = RecognitionResponse.FromTransport(RecognitionFailure.Network, 500, "offline");

            RecognitionOutcome outcome = Resolver(EmptyCatalog()).Resolve(response, 1);

            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
            Assert.IsNull(outcome.Character);
            Assert.IsFalse(outcome.ShouldOfferCharacter);
            Assert.AreEqual(RecognitionMessages.UnavailableNoCharacters, outcome.Message);
        }

        // ---------------------------------------------------------------- retry policy

        [Test]
        public void OnlyANetworkErrorIsRetried()
        {
            Assert.IsTrue(RecognitionRetryPolicy.ShouldRetry(
                RecognitionResponse.FromTransport(RecognitionFailure.Network, 10, "offline")));

            Assert.IsFalse(RecognitionRetryPolicy.ShouldRetry(
                RecognitionResponse.FromTransport(RecognitionFailure.Timeout, 20000, "timed out")));

            Assert.IsFalse(RecognitionRetryPolicy.ShouldRetry(
                RecognitionResponse.FromHttp(502, "", 10)));

            Assert.IsFalse(RecognitionRetryPolicy.ShouldRetry(null));
        }

        // ---------------------------------------------------------------- service flow

        [Test]
        public void ATransientNetworkErrorIsRetriedOnce()
        {
            var client = new FakeClient(
                RecognitionResponse.FromTransport(RecognitionFailure.Network, 100, "offline"),
                RecognitionResponse.FromHttp(200, DragonJson, 150));

            RecognitionOutcome outcome = Run(new RecognitionService(client, Catalog(), new RecognitionOptions()));

            Assert.AreEqual(2, client.Calls);
            Assert.AreEqual(2, outcome.Attempts);
            Assert.AreEqual(RecognitionStatus.Matched, outcome.Status);
            Assert.AreEqual("friendly-dragon", outcome.Character.Id);
        }

        [Test]
        public void ATimeoutIsNotRetried()
        {
            var client = new FakeClient(RecognitionResponse.FromTransport(RecognitionFailure.Timeout, 20000, "timed out"));

            RecognitionOutcome outcome = Run(new RecognitionService(client, Catalog(), new RecognitionOptions()));

            Assert.AreEqual(1, client.Calls);
            Assert.AreEqual(1, outcome.Attempts);
            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
            Assert.AreEqual(RecognitionFailure.Timeout, outcome.Failure);
        }

        [Test]
        public void AtMostOneRetryIsMade()
        {
            var client = new FakeClient(
                RecognitionResponse.FromTransport(RecognitionFailure.Network, 100, "offline"),
                RecognitionResponse.FromTransport(RecognitionFailure.Network, 100, "offline again"));

            RecognitionOutcome outcome = Run(new RecognitionService(client, Catalog(), new RecognitionOptions()));

            Assert.AreEqual(2, client.Calls);
            Assert.AreEqual(2, outcome.Attempts);
            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
        }

        [Test]
        public void RetryingCanBeTurnedOff()
        {
            var options = new RecognitionOptions { RetryOnNetworkError = false };
            var client = new FakeClient(
                RecognitionResponse.FromTransport(RecognitionFailure.Network, 100, "offline"),
                RecognitionResponse.FromHttp(200, DragonJson, 150));

            RecognitionOutcome outcome = Run(new RecognitionService(client, Catalog(), options));

            Assert.AreEqual(1, client.Calls);
            Assert.AreEqual(1, outcome.Attempts);
            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
        }

        [Test]
        public void AThrowingTransportStillProducesAnOutcome()
        {
            var client = new ThrowingClient();

            RecognitionOutcome outcome = Run(new RecognitionService(client, Catalog(), new RecognitionOptions()));

            Assert.IsNotNull(outcome);
            Assert.AreEqual(RecognitionStatus.Unavailable, outcome.Status);
            Assert.AreEqual(RecognitionFailure.Network, outcome.Failure);
            Assert.AreEqual(2, outcome.Attempts);
        }

        [Test]
        public void TheServiceSendsTheDrawingBytesItWasGiven()
        {
            byte[] png = { 1, 2, 3, 4 };
            var client = new FakeClient(RecognitionResponse.FromHttp(200, DragonJson, 30));

            Run(new RecognitionService(client, Catalog(), new RecognitionOptions()), png);

            Assert.AreEqual(1, client.Calls);
            CollectionAssert.AreEqual(png, client.LastPayload);
        }

        // ---------------------------------------------------------------- helpers

        private static RecognitionOutcome Run(RecognitionService service, byte[] png = null)
        {
            RecognitionOutcome captured = null;
            IEnumerator routine = service.Recognize(
                png ?? new byte[] { 1, 2, 3 },
                delegate(RecognitionOutcome outcome) { captured = outcome; });

            int guard = 0;
            while (routine.MoveNext())
            {
                guard++;
                if (guard > 100)
                {
                    Assert.Fail("The recognition routine did not finish.");
                }
            }

            Assert.IsNotNull(captured, "The service must always call back.");
            return captured;
        }

        private sealed class FakeClient : IRecognitionClient
        {
            private readonly Queue<RecognitionResponse> _responses = new Queue<RecognitionResponse>();

            public FakeClient(params RecognitionResponse[] responses)
            {
                for (int i = 0; i < responses.Length; i++)
                {
                    _responses.Enqueue(responses[i]);
                }
            }

            public int Calls { get; private set; }

            public byte[] LastPayload { get; private set; }

            public IEnumerator Send(byte[] png, string locale, Action<RecognitionResponse> onCompleted)
            {
                Calls++;
                LastPayload = png;
                RecognitionResponse response = _responses.Count > 0 ? _responses.Dequeue() : null;
                onCompleted(response);
                yield break;
            }
        }

        private sealed class ThrowingClient : IRecognitionClient
        {
            public IEnumerator Send(byte[] png, string locale, Action<RecognitionResponse> onCompleted)
            {
                yield return null;
                throw new InvalidOperationException("No network stack available.");
            }
        }
    }
}
