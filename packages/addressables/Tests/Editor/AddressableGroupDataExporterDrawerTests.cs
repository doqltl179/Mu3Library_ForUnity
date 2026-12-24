using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Mu3Library.Editor.Window.Drawer;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace Mu3Library.Tests
{
    /// <summary>
    /// A class may hold each name once, and none of its members may repeat the name of the class.
    /// </summary>
    public class AddressableGroupDataExporterDrawerTests
    {
        /// <summary>
        /// The labeled asset is in a folder under <c>Assets</c> named with this prefix and a unique suffix. The TearDown
        /// deletes it, and the next run deletes any that an interrupted run left.
        /// </summary>
        private const string TempFolderPrefix = nameof(AddressableGroupDataExporterDrawerTests) + "_";

        private AddressableAssetSettings _settings;
        private AddressableGroupDataExporterDrawer _drawer;

        [SetUp]
        public void SetUp()
        {
            DeleteTempFolders();
            _settings = AddressableAssetSettings.Create("Assets", TempFolderPrefix, createDefaultGroups: false, isPersisted: false);
            _drawer = ScriptableObject.CreateInstance<AddressableGroupDataExporterDrawer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_drawer);
            foreach (AddressableAssetGroup group in _settings.groups)
            {
                Object.DestroyImmediate(group);
            }
            Object.DestroyImmediate(_settings);
            DeleteTempFolders();
        }

        [Test]
        public void Scripts_NamesThatDoNotCollide_AreKept()
        {
            AddGroup("UI");
            AddGroup("Stage 1", "boss", "enemy");

            Dictionary<string, string> scripts = Export();

            CollectionAssert.AreEqual(new[] { "AddressableGroupsLabels", "Boss", "Enemy", "All" }, DeclaredNames(scripts["AddressableGroupsLabels"]));
            CollectionAssert.AreEqual(new[] { "AddressableGroups", "Stage1", "UI", "All" }, DeclaredNames(scripts["AddressableGroups"]));
            CollectionAssert.AreEquivalent(
                new[] { "AddressableGroupsLabels", "AddressableGroupsStage1", "AddressableGroupsUI", "AddressableGroups" },
                scripts.Keys);
        }

        [Test]
        public void Scripts_LabelNamedLikeTheListOfAll_IsToldApart()
        {
            AddGroup("UI", "All", "boss");

            CollectionAssert.AreEqual(
                new[] { "AddressableGroupsLabels", "All2", "Boss", "All" },
                DeclaredNames(Export()["AddressableGroupsLabels"]));
        }

        [Test]
        public void Scripts_GroupNamedLikeTheRootClass_IsToldApart()
        {
            AddGroup("AddressableGroups");

            CollectionAssert.AreEqual(
                new[] { "AddressableGroups", "AddressableGroups2", "All" },
                DeclaredNames(Export()["AddressableGroups"]));
        }

        [Test]
        public void Scripts_GroupNamedLabels_KeepsTheScriptOfTheLabels()
        {
            AddGroup("Labels", "boss");

            CollectionAssert.AreEquivalent(
                new[] { "AddressableGroupsLabels", "AddressableGroupsLabels2", "AddressableGroups" },
                Export().Keys);
        }

        private void AddGroup(string name, params string[] labels)
        {
            AddressableAssetGroup group = _settings.CreateGroup(name, false, false, false, null);
            if (labels.Length == 0)
            {
                return;
            }

            string folder = AssetDatabase.GUIDToAssetPath(
                AssetDatabase.CreateFolder("Assets", TempFolderPrefix + System.Guid.NewGuid().ToString("N")));
            string path = folder + "/Hero.asset";
            AssetDatabase.CreateAsset(new TextAsset("hero"), path);
            AddressableAssetEntry entry = _settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group, false, false);
            foreach (string label in labels)
            {
                entry.SetLabel(label, true, true, false);
            }
        }

        /// <summary>
        /// The scripts by the name of their file. Two of one name would overwrite each other, so they fail here.
        /// </summary>
        private Dictionary<string, string> Export()
        {
            _drawer.RefreshData(_settings);
            return _drawer.BuildScripts().ToDictionary(script => script.Key, script => script.Value);
        }

        /// <summary>
        /// The names a script declares, in its order: classes, constants, and fields.
        /// </summary>
        private static string[] DeclaredNames(string script)
            => Regex.Matches(script, @"public (?:static class|const string|static readonly \S+) (\w+)")
                .Cast<Match>().Select(match => match.Groups[1].Value).ToArray();

        private static void DeleteTempFolders()
        {
            foreach (string folder in AssetDatabase.GetSubFolders("Assets"))
            {
                if (folder.StartsWith("Assets/" + TempFolderPrefix))
                {
                    AssetDatabase.DeleteAsset(folder);
                }
            }
        }
    }
}
