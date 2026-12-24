using System.Linq;
using System.Text.RegularExpressions;
using Mu3Library.Editor.Window.Drawer;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mu3Library.Tests
{
    /// <summary>
    /// A class may hold each name once, none of its members may repeat the name of the class, and none may be
    /// <br/> named like a C# keyword.
    /// </summary>
    public class InputSystemDataExporterDrawerTests
    {
        [Test]
        public void Script_NamesThatDoNotCollide_AreKept()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "Controls", "Name", "Id",
                    "Game_play", "Name", "Id", "Jump", "Name", "Id", "Move", "Name", "Id",
                    "UI", "Name", "Id", "Move", "Name", "Id"
                },
                Export("Controls", ("Game play", new[] { "Jump", "Move" }), ("UI", new[] { "Move" })));
        }

        [Test]
        public void Script_MapNamedLikeTheAsset_IsToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Player", "Name", "Id", "Player_2", "Name", "Id", "Jump", "Name", "Id" },
                Export("Player", ("Player", new[] { "Jump" })));
        }

        [Test]
        public void Script_ActionNamedLikeItsMap_IsToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Controls", "Name", "Id", "Move", "Name", "Id", "Move_2", "Name", "Id" },
                Export("Controls", ("Move", new[] { "Move" })));
        }

        [Test]
        public void Script_MapsAndActionsNamedLikeTheConstants_AreToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Controls", "Name", "Id", "Name_2", "Name", "Id", "Id_2", "Name", "Id" },
                Export("Controls", ("Name", new[] { "Id" })));
        }

        [Test]
        public void Script_ActionsWhoseNamesBecomeTheSame_AreToldApart()
        {
            CollectionAssert.AreEqual(
                new[] { "Controls", "Name", "Id", "UI", "Name", "Id", "Tab_Left", "Name", "Id", "Tab_Left_2", "Name", "Id" },
                Export("Controls", ("UI", new[] { "Tab Left", "Tab-Left" })));
        }

        [Test]
        public void Script_MapsAndActionsNamedLikeKeywords_GetAnUnderscore()
        {
            CollectionAssert.AreEqual(
                new[] { "Controls", "Name", "Id", "_lock", "Name", "Id", "_throw", "Name", "Id", "_switch", "Name", "Id" },
                Export("Controls", ("lock", new[] { "throw", "switch" })));
        }

        private static string[] Export(string className, params (string Name, string[] Actions)[] maps)
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var drawer = ScriptableObject.CreateInstance<InputSystemDataExporterDrawer>();
            try
            {
                foreach ((string name, string[] actions) in maps)
                {
                    InputActionMap map = asset.AddActionMap(name);
                    foreach (string action in actions)
                    {
                        map.AddAction(action);
                    }
                }

                var serializedDrawer = new SerializedObject(drawer);
                serializedDrawer.FindProperty("_inputActionAsset").objectReferenceValue = asset;
                serializedDrawer.ApplyModifiedPropertiesWithoutUndo();

                Assert.IsTrue(drawer.TryBuildScriptBody(className, out string script, out string error), error);
                return DeclaredNames(script);
            }
            finally
            {
                Object.DestroyImmediate(drawer);
                Object.DestroyImmediate(asset);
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
