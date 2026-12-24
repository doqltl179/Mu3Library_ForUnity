using System.Collections.Generic;
using System.Linq;
using Mu3Library.Editor.Window.Drawer;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Mu3Library.Tests
{
    /// <summary>
    /// What the Localization Character Collector writes for one locale: every character once, in the order they
    /// <br/> first appear, and one beyond U+FFFF, which takes two chars of a string, whole.
    /// </summary>
    public class LocalizationCharacterCollectorDrawerTests
    {
        // Two emoji that share the first char of their surrogate pairs, and a chess symbol that shares the second.
        private const string GrinningFace = "\U0001F600";
        private const string SmilingFace = "\U0001F603";
        private const string NeutralChessKing = "\U0001FA00";

        // Two Han characters of Japanese names and words that share the first char of their surrogate pairs.
        private const string HanYoshi = "\U00020BB7";
        private const string HanShikaru = "\U00020B9F";

        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in _objects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _objects.Clear();
        }

        [Test]
        public void CharactersThatShareHalfOfTheirPair_AreKeptWholeAndOnce()
        {
            AssertCollected(
                GrinningFace + "A" + SmilingFace + NeutralChessKing + HanYoshi + HanShikaru,
                string.Empty,
                CreateTable(GrinningFace + "A" + SmilingFace, SmilingFace + GrinningFace + NeutralChessKing),
                CreateTable(HanYoshi + HanShikaru + "A" + GrinningFace));
        }

        [Test]
        public void CustomCharactersThatShareHalfOfTheirPair_ComeFirstWholeAndOnce()
        {
            AssertCollected(
                GrinningFace + SmilingFace + "OK",
                GrinningFace + SmilingFace + GrinningFace,
                CreateTable("OK" + SmilingFace));
        }

        [Test]
        public void CharactersOfOneChar_KeepTheOrderTheyFirstAppearIn()
        {
            AssertCollected(
                "ba\uAC00c d\u3042",
                "ba\uAC00",
                CreateTable("abc", "cab d"),
                null,
                CreateTable(string.Empty, "\u3042\uAC00"));
        }

        private static void AssertCollected(string expected, string customCharacters, params StringTable[] tables)
        {
            LocalizationCharacterCollectorDrawer.CharacterSet characters =
                LocalizationCharacterCollectorDrawer.CollectCharacters(customCharacters, tables);

            Assert.AreEqual(ToCodes(expected), ToCodes(characters.ToString()));
            Assert.AreEqual(expected.Count(character => !char.IsLowSurrogate(character)), characters.Count);
        }

        private StringTable CreateTable(params string[] values)
        {
            SharedTableData sharedData = ScriptableObject.CreateInstance<SharedTableData>();
            _objects.Add(sharedData);

            StringTable table = ScriptableObject.CreateInstance<StringTable>();
            _objects.Add(table);

            table.SharedData = sharedData;
            for (int index = 0; index < values.Length; index++)
            {
                table.AddEntry($"entry{index}", values[index]);
            }

            return table;
        }

        /// <summary>
        /// The chars as hexadecimal codes, so a failure shows a broken pair.
        /// </summary>
        private static string ToCodes(string text)
            => string.Join(" ", text.Select(character => ((int)character).ToString("X4")));
    }
}
