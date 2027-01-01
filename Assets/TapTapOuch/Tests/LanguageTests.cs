using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace TapTapOuch.Tests
{
    /// <summary>Finds missing translations, and letters that the fonts of the game don't have.</summary>
    public class LanguageTests
    {
        const string Scripts = "Assets/TapTapOuch/Scripts/Game/";

        Scene scene;
        SerializedObject translator;
        Words.Row[] rows;

        [OneTimeSetUp]
        public void Open()
        {
            rows = Words.LoadRows();
            scene = EditorSceneManager.OpenPreviewScene("Assets/TapTapOuch/Scenes/Game.unity");
            translator = new SerializedObject(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Translator>(true)).Single());
        }

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.ClosePreviewScene(scene);

        [Test]
        public void EveryTextIsInEveryLanguage()
        {
            foreach (Words.Row row in rows)
                foreach (Language language in Words.Languages)
                {
                    string text = language.pick(row);
                    Assert.That(text, Is.Not.Null.And.Not.Empty, $"\"{row.en}\" is missing in {language.code}");
                    Assert.That(Places(text), Is.EqualTo(Places(row.en)), $"\"{row.en}\" has other numbers in {language.code}: \"{text}\"");
                }
        }

        static string Places(string text) => string.Join(",", Regex.Matches(text, @"\{\d\}").Select(match => match.Value).OrderBy(place => place));

        [Test]
        public void EveryTextOfTheGameIsTranslatedAndUsed()
        {
            HashSet<string> used = TextsOfTheGame(), translated = rows.Select(row => row.en).ToHashSet();
            Assert.That(rows.Length, Is.EqualTo(translated.Count), "a text is there twice");
            Assert.That(used.Except(translated), Is.Empty, "not translated");
            Assert.That(translated.Except(used), Is.Empty, "not used any more");
        }

        HashSet<string> TextsOfTheGame()
        {
            var texts = new HashSet<string>();
            foreach (string file in Directory.GetFiles(Scripts, "*.cs"))
            {
                string code = Regex.Replace(File.ReadAllText(file), @"//.*", "");
                // In this file every string is a text for the player, except signs like " + ".
                if (Path.GetFileName(file) == "Lines.cs") Collect(code);
                foreach (Match call in Regex.Matches(code, @"Words\.Get\((?:[^()""]|""[^""]*""|\((?:[^()""]|""[^""]*"")*\))*\)")) Collect(call.Value);
            }

            for (int number = 1; number <= Levels.Count; number++)
                if (!string.IsNullOrEmpty(Levels.Get(number).tip)) texts.Add(Levels.Get(number).tip);

            var balls = AssetDatabase.LoadAssetAtPath<BallList>("Assets/TapTapOuch/Art/Balls.asset");
            for (int i = 0; i < balls.Count; i++) texts.Add(balls.Get(i).name);

            SerializedProperty labels = translator.FindProperty("labels");
            Assert.That(labels.arraySize, Is.GreaterThan(0));
            for (int i = 0; i < labels.arraySize; i++) texts.Add(((TMP_Text)labels.GetArrayElementAtIndex(i).objectReferenceValue).text);
            return texts;

            void Collect(string code)
            {
                foreach (Match text in Regex.Matches(code, @"""([^""]*)"""))
                    if (Regex.IsMatch(text.Groups[1].Value, @"\p{L}|\{0\}")) texts.Add(text.Groups[1].Value);
            }
        }

        [Test]
        public void TheFontsHaveEveryLetter()
        {
            foreach (Language language in Words.Languages)
            {
                string font = language.script switch { Script.Arabic => "arabic", Script.Hindi => "hindi", _ => "simple" };
                var asset = (TMP_FontAsset)translator.FindProperty(font).objectReferenceValue;
                Assert.That(asset, Is.Not.Null, font);
                // The Hindi font draws its letters while the game runs, so here the font file is asked.
                if (language.script == Script.Hindi) Assert.That(FontEngine.LoadFontFace(asset.sourceFontFile), Is.EqualTo(FontEngineError.Success));

                string all = string.Concat(rows.Select(row => language.pick(row))) + language.name + "0123456789/";
                if (language.script == Script.Arabic) all = string.Concat(rows.Select(row => ArabicText.Prepare(language.pick(row)))) + ArabicText.Prepare(language.name) + "0123456789/";
                if (language.system == SystemLanguage.Turkish) all = all.Replace('i', 'İ') + all;
                foreach (char letter in all + all.ToUpperInvariant())
                {
                    bool has = language.script == Script.Hindi ? FontEngine.TryGetGlyphIndex(letter, out uint _) : asset.HasCharacter(letter, true);
                    Assert.That(has, $"{language.code}: no letter '{letter}' ({(int)letter:X4})");
                }
            }
        }

        [Test]
        public void TheGameFollowsThePhone()
        {
            Assert.That(Words.Languages.Count, Is.EqualTo(10));
            Assert.That(Words.Languages.Select(language => language.code).Distinct().Count(), Is.EqualTo(10));
            foreach (Language language in Words.Languages) Assert.That(Words.FromPhone(language.system), Is.SameAs(language));
            Assert.That(Words.FromPhone(SystemLanguage.Japanese).code, Is.EqualTo("en"));
            Assert.That(Words.FromPhone(SystemLanguage.Unknown).code, Is.EqualTo("en"));
        }

        [TestCase("سلام", "\u0645\uFEFC\uFEB3", TestName = "Arabic letters join, and lam with alef is one letter")]
        [TestCase("دار", "\u0631\u0627\u062F", TestName = "Arabic letters that don't join stay alone")]
        [TestCase("بب 12.", ".12 \uFE90\uFE91", TestName = "Numbers in Arabic keep their direction")]
        [TestCase("من kenney.nl", "kenney.nl \uFEE6\uFEE3", TestName = "Latin words in Arabic keep their direction")]
        [TestCase("2 / 4", "2 / 4", TestName = "Texts without Arabic letters stay the same")]
        public void ArabicIsReadyToDraw(string text, string drawn) => Assert.That(ArabicText.Prepare(text), Is.EqualTo(drawn));
    }
}
