using System.Linq;
using System.Text.RegularExpressions;
using Mu3Library.Editor.Window.Drawer;
using NUnit.Framework;
using UnityEngine;

namespace Mu3Library.Tests
{
    /// <summary>
    /// A class may hold each name once, and none of its members may repeat the name of the class.
    /// </summary>
    public class ResourcesPathExporterDrawerTests
    {
        [Test]
        public void Script_NamesThatDoNotCollide_AreKept()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "Paths", "Player", "All",
                    "UI", "FolderPath", "UIIcon", "All",
                    "Button", "FolderPath", "UIButtonOk", "All"
                },
                Export("Assets/Resources/player.prefab", "Assets/Resources/UI/icon.png", "Assets/Resources/UI/button/ok.png"));
        }

        [Test]
        public void Script_FolderNamedLikeAnAssetBesideIt_IsToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Paths", "Player", "All", "Player_2", "FolderPath", "PlayerIdle", "All" },
                Export("Assets/Resources/Player.prefab", "Assets/Resources/Player/Idle.anim"));
        }

        [Test]
        public void Script_ResourcesFoldersUnderParentsOfOneName_AreToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Paths", "Runtime", "Hero", "All", "Runtime_2", "Enemy", "All" },
                Export("Assets/A/Runtime/Resources/Hero.prefab", "Assets/B/Runtime/Resources/Enemy.prefab"));
        }

        [Test]
        public void Script_FolderNamedLikeTheOneAroundIt_IsToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Paths", "UI", "FolderPath", "UI_2", "FolderPath", "UIUIIcon", "All" },
                Export("Assets/Resources/UI/UI/Icon.png"));
        }

        [Test]
        public void Script_AssetsWhoseNamesBecomeTheSame_AreToldApart()
        {
            CollectionAssert.AreEquivalent(
                new[] { "Paths", "Icon1", "Icon1_2", "Icon12", "All" },
                Export("Assets/Resources/icon_1.png", "Assets/Resources/icon1.png", "Assets/Resources/icon12.png"));
        }

        [Test]
        public void Script_NamesOfTheMembersItAdds_AreLeftToThem()
        {
            CollectionAssert.AreEqual(
                new[] { "Paths", "All_2", "All", "FolderPath_2", "FolderPath", "FolderPathIcon", "All" },
                Export("Assets/Resources/All.prefab", "Assets/Resources/FolderPath/Icon.png"));
            CollectionAssert.AreEqual(
                new[] { "Paths", "All_2", "FolderPath", "AllIcon", "All" },
                Export("Assets/Resources/All/Icon.png"));
        }

        private static string[] Export(params string[] assetPaths)
        {
            var drawer = ScriptableObject.CreateInstance<ResourcesPathExporterDrawer>();
            try
            {
                drawer.RefreshData(assetPaths);
                Assert.IsTrue(drawer.TryBuildScriptBody("Paths", out string script, out string error), error);
                return DeclaredNames(script);
            }
            finally
            {
                Object.DestroyImmediate(drawer);
            }
        }

        /// <summary>
        /// The names a script declares, in its order: classes, constants, and fields.
        /// </summary>
        private static string[] DeclaredNames(string script)
            => Regex.Matches(script, @"public (?:static class|const string|static readonly \S+) (\w+)")
                .Cast<Match>().Select(match => match.Groups[1].Value).ToArray();
    }
}
