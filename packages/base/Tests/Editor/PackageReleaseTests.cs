using System.Collections.Generic;
using Mu3Library.Editor.Utility;
using NUnit.Framework;

namespace Mu3Library.Tests
{
    public class PackageReleaseTests
    {
        private const string Base = PackageRelease.PackageNamePrefix + "base";
        private const string Watermelon = PackageRelease.PackageNamePrefix + "game.watermelon";
        private const string Repository = "https://github.com/doqltl179/Mu3Library_ForUnity.git";

        private static readonly string[] s_tags =
        {
            "base/v0.9.0", "base/v0.33.0", "base/v0.32.0", "game/watermelon/v0.8.2", "v0.6.0", "urp/v0.50.0",
        };



        [TestCase(Base, "base/v0.32.0", ExpectedResult = "base/v0.33.0")]
        [TestCase(Base, "base/v0.9.0", ExpectedResult = "base/v0.33.0")]
        [TestCase(Watermelon, "game/watermelon/v0.7.0", ExpectedResult = "game/watermelon/v0.8.2")]
        public string FindNewerTag_BehindTheLatestRelease_IsTheLatestReleaseOfThePackage(string packageName, string installedTag)
        {
            return PackageRelease.FindNewerTag(packageName, installedTag, s_tags);
        }

        [Test]
        public void FindNewerTag_AtTheLatestRelease_IsNull()
        {
            Assert.IsNull(PackageRelease.FindNewerTag(Base, "base/v0.33.0", s_tags));
        }

        [TestCase("base/v0.33.0", ExpectedResult = true)]
        [TestCase("develop", ExpectedResult = false)]
        [TestCase("HEAD", ExpectedResult = false)]
        [TestCase("c358e1b414bc3c124f9b34520a56a5fcdeec1bba", ExpectedResult = false)]
        [TestCase("urp/v0.5.1", ExpectedResult = false)]
        public bool TryGetVersion_AcceptsOnlyAReleaseTagOfThePackage(string revision)
        {
            return PackageRelease.TryGetVersion(Base, revision, out _);
        }

        [Test]
        public void GetInstallUrl_FromAnInstallInTheFormerFolder_IsTheUrlTheReadmeGives()
        {
            string repositoryUrl = PackageRelease.GetRepositoryUrl(
                Repository + "?path=Mu3Library_Game_WatermelonGame#game/watermelon/v0.7.0");

            Assert.AreEqual(
                Repository + "?path=packages/game/watermelon#game/watermelon/v0.8.2",
                PackageRelease.GetInstallUrl(Watermelon, repositoryUrl, "game/watermelon/v0.8.2"));
        }

        [Test]
        public void ParseTags_ReadsTheNamesGitLists()
        {
            List<string> tags = PackageRelease.ParseTags(
                "e498207d477c0d532c9b5dafbb57b9a117ae1691\trefs/tags/base/v0.32.0\n"
                + "c358e1b414bc3c124f9b34520a56a5fcdeec1bba\trefs/tags/game/watermelon/v0.8.2\n");

            CollectionAssert.AreEqual(new[] { "base/v0.32.0", "game/watermelon/v0.8.2" }, tags);
        }
    }
}
