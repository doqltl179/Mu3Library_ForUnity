using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Mu3Library.Editor.Window.Drawer;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Mu3Library.Tests
{
    /// <summary>
    /// None of the members of a class may repeat the name of the class.
    /// </summary>
    public class LocalizationDataExporterDrawerTests
    {
        private readonly List<Object> _objects = new();
        private readonly List<StringTableCollection> _collections = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in _objects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _objects.Clear();
            _collections.Clear();
        }

        [Test]
        public void Scripts_NamesThatDoNotCollide_AreKept()
        {
            AddTable("UI", "title", "ok button");
            AddTable("Item Names", "sword");

            Dictionary<string, string> scripts = Export(string.Empty);

            CollectionAssert.AreEquivalent(
                new[] { "LocalizationKeysLocales", "LocalizationKeysUI", "LocalizationKeysItemNames", "LocalizationKeys" },
                scripts.Keys);
            CollectionAssert.AreEqual(new[] { "LocalizationKeysLocales", "En", "All" }, DeclaredNames(scripts["LocalizationKeysLocales"]));
            CollectionAssert.AreEqual(new[] { "LocalizationKeysUI", "Title", "OkButton", "Instance" }, DeclaredNames(scripts["LocalizationKeysUI"]));
            CollectionAssert.AreEqual(new[] { "LocalizationKeys", "UI", "ItemNames", "All" }, DeclaredNames(scripts["LocalizationKeys"]));
        }

        [Test]
        public void Scripts_TableNamedLikeTheRootClass_IsToldApart()
        {
            AddTable("GameText", "title");

            CollectionAssert.AreEqual(
                new[] { "GameText", "GameText2", "All" },
                DeclaredNames(Export("GameText")["GameText"]));
        }

        [Test]
        public void Scripts_EntryNamedLikeTheClassOfItsTable_IsToldApart()
        {
            AddTable("Over", "GameOver", "retry");

            CollectionAssert.AreEqual(
                new[] { "GameOver", "GameOver2", "Retry", "Instance" },
                DeclaredNames(Export("Game")["GameOver"]));
        }

        private void AddTable(string name, params string[] keys)
        {
            SharedTableData sharedData = Create<SharedTableData>();
            sharedData.TableCollectionName = name;
            foreach (string key in keys)
            {
                sharedData.AddKey(key);
            }

            TestTableCollection collection = Create<TestTableCollection>();
            collection.Shared = sharedData;
            collection.Table = Create<StringTable>();
            _collections.Add(collection);
        }

        /// <summary>
        /// The scripts by the name of their file. Two of one name would overwrite each other, so they fail here.
        /// </summary>
        private Dictionary<string, string> Export(string className)
        {
            var locale = Locale.CreateLocale("en");
            _objects.Add(locale);

            LocalizationDataExporterDrawer drawer = Create<LocalizationDataExporterDrawer>();
            var serializedDrawer = new SerializedObject(drawer);
            serializedDrawer.FindProperty("_scriptClassName").stringValue = className;
            serializedDrawer.ApplyModifiedPropertiesWithoutUndo();

            drawer.SetData(_collections, new List<Locale> { locale });
            return drawer.BuildScripts().ToDictionary(script => script.Key, script => script.Value);
        }

        private T Create<T>() where T : ScriptableObject
        {
            T created = ScriptableObject.CreateInstance<T>();
            _objects.Add(created);
            return created;
        }

        /// <summary>
        /// The names a script declares, in its order: classes and fields.
        /// </summary>
        private static string[] DeclaredNames(string script)
            => Regex.Matches(script, @"public (?:(?:static|sealed) class|(?:static )?readonly \w+(?:<.+?>)?) (\w+)")
                .Cast<Match>().Select(match => match.Groups[1].Value).ToArray();

        /// <summary>
        /// A collection in memory. A real one reaches its tables only as saved assets.
        /// </summary>
        private sealed class TestTableCollection : StringTableCollection
        {
            public SharedTableData Shared;
            public StringTable Table;

            public override SharedTableData SharedData => Shared;

            public override LocalizationTable GetTable(LocaleIdentifier localeIdentifier) => Table;
        }
    }
}
