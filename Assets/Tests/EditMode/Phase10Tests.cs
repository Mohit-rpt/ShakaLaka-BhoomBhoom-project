using NUnit.Framework;
using ShakaLaka.Release;

namespace ShakaLaka.Tests
{
    /// <summary>
    /// EditMode cover for Phase 10: store version rules, signing configuration, listing limits,
    /// privacy-policy completeness and the release gate. No Unity Editor, keystore or build
    /// target: every rule is plain C#, and the gate is fed a facts value.
    /// </summary>
    public class Phase10Tests
    {
        private static ReleaseFacts ReadyFacts()
        {
            return new ReleaseFacts
            {
                VersionName = "1.2.0",
                VersionCode = 12,
                PreviousVersionCode = 11,
                AppSceneExists = true,
                AppSceneInBuildSettings = true,
                AndroidBuildTargetInstalled = true,
                DevelopmentBuild = false,
                UsesIl2Cpp = true,
                Arm64 = true,
                SupportsMinimumApi = true,
                BuildsAppBundle = true,
                UsesCustomKeystore = true,
                KeystoreFileExists = true,
                SigningDetailsComplete = true,
                CatalogCharacterCount = 3,
                PrivacyPolicyUrl = "https://shakalaka.example.org/privacy",
                ContactEmail = "hello@studio.dev",
                UsesCleartextHttp = false,
            };
        }

        // ---------------------------------------------------------------- versions

        [Test]
        public void OrdinaryVersionNamesAreAccepted()
        {
            Assert.IsTrue(ReleaseVersion.IsValidVersionName("1"));
            Assert.IsTrue(ReleaseVersion.IsValidVersionName("1.0"));
            Assert.IsTrue(ReleaseVersion.IsValidVersionName("1.0.0"));
            Assert.IsTrue(ReleaseVersion.IsValidVersionName("12.34.56"));
            Assert.IsTrue(ReleaseVersion.IsValidVersionName(" 2.1.0 "));
        }

        [Test]
        public void SuffixesAndMalformedNamesAreRefused()
        {
            string[] bad =
            {
                null,
                "",
                "   ",
                "v1.0.0",
                "1.0.0-beta",
                "1..0",
                "1.0.0.0",
                "01.0",
                "-1.0",
                "one.two",
            };

            foreach (string value in bad)
            {
                Assert.IsFalse(ReleaseVersion.IsValidVersionName(value), value);
            }
        }

        [Test]
        public void AVersionCodeMustBePositiveAndInsidePlayLimits()
        {
            Assert.IsTrue(ReleaseVersion.IsValidVersionCode(1, 0));
            Assert.IsTrue(ReleaseVersion.IsValidVersionCode(ReleaseVersion.MaximumVersionCode, 0));
            Assert.IsFalse(ReleaseVersion.IsValidVersionCode(0, 0));
            Assert.IsFalse(ReleaseVersion.IsValidVersionCode(-1, 0));
            Assert.IsFalse(ReleaseVersion.IsValidVersionCode(ReleaseVersion.MaximumVersionCode + 1, 0));
        }

        [Test]
        public void AVersionCodeMustBeGreaterThanTheLastUpload()
        {
            Assert.IsTrue(ReleaseVersion.IsValidVersionCode(12, 11));
            Assert.IsFalse(ReleaseVersion.IsValidVersionCode(11, 11));
            Assert.IsFalse(ReleaseVersion.IsValidVersionCode(10, 11));
            Assert.IsTrue(ReleaseVersion.IsValidVersionCode(5, 0), "zero means the previous code is unknown");
        }

        [Test]
        public void VersionCodeTextIsParsedStrictly()
        {
            Assert.AreEqual(42, ReleaseVersion.ParseVersionCode("42"));
            Assert.AreEqual(42, ReleaseVersion.ParseVersionCode(" 42 "));
            Assert.AreEqual(-1, ReleaseVersion.ParseVersionCode("42.0"));
            Assert.AreEqual(-1, ReleaseVersion.ParseVersionCode("-3"));
            Assert.AreEqual(-1, ReleaseVersion.ParseVersionCode(""));
            Assert.AreEqual(-1, ReleaseVersion.ParseVersionCode(null));
        }

        [Test]
        public void TheBundleNameCarriesTheVersionAndFallsBackSafely()
        {
            Assert.AreEqual("ShakaLaka-BhoomBhoom-1.0.0.aab", ReleaseIdentity.BundleFileName("1.0.0"));
            Assert.AreEqual(
                "ShakaLaka-BhoomBhoom-" + ReleaseIdentity.DefaultVersionName + ".aab",
                ReleaseIdentity.BundleFileName(""));
        }

        // ---------------------------------------------------------------- listing

        [Test]
        public void TheStoreListingFitsGooglesLimits()
        {
            Assert.LessOrEqual(StoreListing.Title.Length, StoreListing.TitleMaxLength);
            Assert.LessOrEqual(StoreListing.ShortDescription.Length, StoreListing.ShortDescriptionMaxLength);
            Assert.LessOrEqual(StoreListing.FullDescription.Length, StoreListing.FullDescriptionMaxLength);
            CollectionAssert.IsEmpty(StoreListing.Validate());
        }

        [Test]
        public void TheListingSaysWhatTheAppNeedsAndWhatItDoesNotDo()
        {
            StringAssert.Contains("ARCore", StoreListing.FullDescription);
            StringAssert.Contains("No accounts", StoreListing.FullDescription);
            StringAssert.Contains("no ads", StoreListing.FullDescription);
            StringAssert.Contains("Gemini", StoreListing.FullDescription);
            StringAssert.Contains(StoreListing.Title, StoreListing.ToMarkdown());
        }

        // ---------------------------------------------------------------- privacy policy

        [Test]
        public void ThePolicyCoversEveryRequiredTopic()
        {
            string policy = PrivacyPolicy.Build(
                "hello@studio.dev",
                "2026-12-05",
                "https://shakalaka.example.org/privacy");

            CollectionAssert.IsEmpty(PrivacyPolicy.MissingDisclosures(policy));
            StringAssert.Contains("hello@studio.dev", policy);
            StringAssert.Contains("2026-12-05", policy);
            StringAssert.Contains("https://shakalaka.example.org/privacy", policy);
        }

        [Test]
        public void AnEmptyPolicyIsReportedAsMissingEveryTopic()
        {
            Assert.AreEqual(8, PrivacyPolicy.MissingDisclosures("").Count);
            Assert.IsNotNull(PrivacyPolicy.MissingDisclosures(null));
        }

        [Test]
        public void APlaceholderContactIsRecognised()
        {
            Assert.IsTrue(PrivacyPolicy.IsPlaceholderContact(null));
            Assert.IsTrue(PrivacyPolicy.IsPlaceholderContact(""));
            Assert.IsTrue(PrivacyPolicy.IsPlaceholderContact(PrivacyPolicy.ContactPlaceholder));
            Assert.IsTrue(PrivacyPolicy.IsPlaceholderContact("parent@example.com"));
            Assert.IsFalse(PrivacyPolicy.IsPlaceholderContact("hello@studio.dev"));
        }

        [Test]
        public void APolicyNeedsAPublicHttpsAddress()
        {
            Assert.IsTrue(ReleaseSigning.IsPublicPolicyUrl("https://shakalaka.example.org/privacy"));
            Assert.IsFalse(ReleaseSigning.IsPublicPolicyUrl("http://shakalaka.example.org/privacy"));
            Assert.IsFalse(ReleaseSigning.IsPublicPolicyUrl("https://localhost:8080/privacy"));
            Assert.IsFalse(ReleaseSigning.IsPublicPolicyUrl("https://127.0.0.1/privacy"));
            Assert.IsFalse(ReleaseSigning.IsPublicPolicyUrl("not a url"));
            Assert.IsFalse(ReleaseSigning.IsPublicPolicyUrl(null));
        }

        // ---------------------------------------------------------------- signing

        [Test]
        public void AllFourSigningValuesAreRequired()
        {
            Assert.IsTrue(ReleaseSigning.IsComplete("a.keystore", "pass", "alias", "keypass"));
            Assert.IsFalse(ReleaseSigning.IsComplete("", "pass", "alias", "keypass"));
            Assert.IsFalse(ReleaseSigning.IsComplete("a.keystore", "", "alias", "keypass"));
            Assert.IsFalse(ReleaseSigning.IsComplete("a.keystore", "pass", "", "keypass"));
            Assert.IsFalse(ReleaseSigning.IsComplete("a.keystore", "pass", "alias", ""));
        }

        [Test]
        public void MissingSigningValuesAreNamedButNeverPrinted()
        {
            var missing = ReleaseSigning.Missing("", null, " ", "");

            CollectionAssert.Contains(missing, ReleaseSigning.KeystorePathVariable);
            CollectionAssert.Contains(missing, ReleaseSigning.KeystorePasswordVariable);
            CollectionAssert.Contains(missing, ReleaseSigning.KeyAliasVariable);
            CollectionAssert.Contains(missing, ReleaseSigning.KeyPasswordVariable);
            CollectionAssert.IsEmpty(ReleaseSigning.Missing("a.keystore", "pass", "alias", "keypass"));
        }

        // ---------------------------------------------------------------- release gate

        [Test]
        public void AProperlyConfiguredReleaseIsReady()
        {
            ReleaseFacts facts = ReadyFacts();

            CollectionAssert.IsEmpty(ReleaseReadiness.Evaluate(facts));
            Assert.IsTrue(ReleaseReadiness.CanBuild(facts));
            StringAssert.Contains("ready", ReleaseReadiness.Report(facts));
        }

        [Test]
        public void ADevelopmentBuildBlocksARelease()
        {
            ReleaseFacts facts = ReadyFacts();
            facts.DevelopmentBuild = true;

            Assert.IsFalse(ReleaseReadiness.CanBuild(facts));
            StringAssert.Contains("Development Build", ReleaseReadiness.Report(facts));
        }

        [Test]
        public void MonoAndMissingArm64BlockARelease()
        {
            ReleaseFacts mono = ReadyFacts();
            mono.UsesIl2Cpp = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(mono));

            ReleaseFacts noArm64 = ReadyFacts();
            noArm64.Arm64 = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(noArm64));
        }

        [Test]
        public void AnOldMinimumApiOrAnApkBlocksARelease()
        {
            ReleaseFacts oldApi = ReadyFacts();
            oldApi.SupportsMinimumApi = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(oldApi));

            ReleaseFacts apk = ReadyFacts();
            apk.BuildsAppBundle = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(apk));
        }

        [Test]
        public void AMissingOrUnlistedSceneBlocksARelease()
        {
            ReleaseFacts missing = ReadyFacts();
            missing.AppSceneExists = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(missing));

            ReleaseFacts unlisted = ReadyFacts();
            unlisted.AppSceneInBuildSettings = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(unlisted));
        }

        [Test]
        public void MissingSigningOrAMissingKeystoreBlocksARelease()
        {
            ReleaseFacts noKeystore = ReadyFacts();
            noKeystore.UsesCustomKeystore = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(noKeystore));

            ReleaseFacts fileGone = ReadyFacts();
            fileGone.KeystoreFileExists = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(fileGone));

            ReleaseFacts incomplete = ReadyFacts();
            incomplete.SigningDetailsComplete = false;
            Assert.IsFalse(ReleaseReadiness.CanBuild(incomplete));
        }

        [Test]
        public void APolicyUrlOrContactPlaceholderBlocksARelease()
        {
            ReleaseFacts badUrl = ReadyFacts();
            badUrl.PrivacyPolicyUrl = "http://localhost/privacy";
            Assert.IsFalse(ReleaseReadiness.CanBuild(badUrl));

            ReleaseFacts placeholderContact = ReadyFacts();
            placeholderContact.ContactEmail = PrivacyPolicy.ContactPlaceholder;
            Assert.IsFalse(ReleaseReadiness.CanBuild(placeholderContact));
        }

        [Test]
        public void AVersionsMustMoveForward()
        {
            ReleaseFacts stale = ReadyFacts();
            stale.VersionCode = stale.PreviousVersionCode;
            Assert.IsFalse(ReleaseReadiness.CanBuild(stale));

            ReleaseFacts badName = ReadyFacts();
            badName.VersionName = "release-one";
            Assert.IsFalse(ReleaseReadiness.CanBuild(badName));
        }

        [Test]
        public void AnEmptyCatalogWarnsButStillBuilds()
        {
            ReleaseFacts facts = ReadyFacts();
            facts.CatalogCharacterCount = 0;

            var issues = ReleaseReadiness.Evaluate(facts);
            Assert.IsTrue(ReleaseReadiness.CanBuild(facts));
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ReleaseIssueLevel.Warning, issues[0].Level);
            StringAssert.Contains("no characters", issues[0].Message);
        }

        [Test]
        public void CleartextHttpIsAWarningThatCanBeAccepted()
        {
            ReleaseFacts facts = ReadyFacts();
            facts.UsesCleartextHttp = true;

            var issues = ReleaseReadiness.Evaluate(facts);
            Assert.IsTrue(ReleaseReadiness.CanBuild(facts));
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ReleaseIssueLevel.Warning, issues[0].Level);
            StringAssert.Contains("plain HTTP", issues[0].Message);
        }

        [Test]
        public void TheReportSaysWhenTheReleaseIsNotReady()
        {
            ReleaseFacts facts = ReadyFacts();
            facts.BuildsAppBundle = false;
            facts.PrivacyPolicyUrl = "";

            string report = ReleaseReadiness.Report(facts);

            StringAssert.Contains("NOT ready", report);
            StringAssert.Contains("App Bundle", report);
            StringAssert.Contains(ReleaseSigning.PrivacyPolicyUrlVariable, report);
        }
    }
}
