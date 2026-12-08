// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Controls.Editor;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using EditorSkin = Spellbound.Core.Controls.Editor.EditorSkin;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsPageLookTests {
        private const long LayoutWaitMilliseconds = 5000;

        private SettingsLookupState _lookup;
        private ControlTestWindow _window;

        [SetUp]
        public void ForgetTheLookup() {
            _lookup = new SettingsLookupState(true);
        }

        [TearDown]
        public void CloseTheWindow() {
            if (_window != null) {
                _window.Close();
                _window = null;
            }

            _lookup.Dispose();
        }

        [Test]
        public void ThePageWearsTheLookAndOpensWithAHeaderBar() {
            var page = new SettingsPage(new[] { typeof(PageTestSettings) }, SettingsTypes.OwnerOf);

            Assert.IsTrue(EditorLook.IsDressed(page), "The page is not dressed through the look hook.");
            Assert.IsInstanceOf<HeaderBar>(page[0], "The page does not open with Core's header bar.");
            Assert.AreEqual("Spellbound", ((HeaderBar)page[0]).Title);
        }

        [Test]
        public void EachRowIsASectionCardTitledWithItsTypeWithCreateInItsHeader() {
            var page = new SettingsPage(new[] { typeof(PageTestSettings) }, SettingsTypes.OwnerOf);

            var row = page.Q<SettingsRow>();
            Assert.IsInstanceOf<SectionCard>(row);
            Assert.IsTrue(row.ClassListContains(SectionCard.ClassName));
            Assert.AreEqual(ObjectNames.NicifyVariableName(nameof(PageTestSettings)), row.Title);
            Assert.AreSame(row.Header.Actions, row.Q<Button>(className: SettingsPage.CreateClassName).hierarchy.parent);
        }

        [Test]
        public void ThePageRulesLeaveEveryColourToTheEditorSkin() {
            var rules = File.ReadAllText(AssetDatabase.GetAssetPath(ControlStyleSheet.Default));
            var pageRules = Regex.Matches(rules, @"([^{}]*)\{([^}]*)\}").Cast<Match>()
                .Where(rule => rule.Groups[1].Value.Contains(SettingsPage.ClassName)).ToList();

            Assert.IsNotEmpty(pageRules, "The style sheet holds no rule for the page.");

            foreach (var rule in pageRules) {
                StringAssert.DoesNotContain("color", rule.Groups[2].Value, rule.Groups[1].Value.Trim());
            }
        }

        [UnityTest]
        public IEnumerator UnderTheDarkSkinEveryRowLaysOutWithItsTextShowing() {
            return EveryRowLaysOut(EditorSkin.Dark);
        }

        [UnityTest]
        public IEnumerator UnderTheLightSkinEveryRowLaysOutWithItsTextShowing() {
            return EveryRowLaysOut(EditorSkin.Light);
        }

        private IEnumerator EveryRowLaysOut(EditorSkin skin) {
            var page = new SettingsPage(new[] { typeof(PageTestSettings), typeof(RetryTestSettings) },
                SettingsTypes.OwnerOf);
            EditorLook.Strip(page);
            var root = new VisualElement();
            root.AddToClassList(EditorLook.ThemeClassName);
            root.AddToClassList(skin.ClassName);

            foreach (var sheet in EditorLook.SheetsFor(skin)) {
                root.styleSheets.Add(sheet);
            }

            root.Add(page);
            _window = ControlTestWindow.Open(root);
            Assert.IsNotNull(page.panel, "The test window gave the page no panel.");
            var stopwatch = Stopwatch.StartNew();

            while (!HasLayout(page) && stopwatch.ElapsedMilliseconds < LayoutWaitMilliseconds) {
                yield return null;
            }

            Assert.IsTrue(HasLayout(page), "The rows were never laid out.");
            Assert.IsTrue(root.ClassListContains(skin.ClassName));
            Assert.IsFalse(page.ClassListContains(Other(skin).ClassName));

            foreach (var row in page.Query<SettingsRow>().ToList()) {
                Assert.LessOrEqual(row.layout.width, root.layout.width + 0.5f, "A row overflows the page.");

                foreach (var label in new[] {
                             row.Q<Label>(className: HeaderBar.TitleClassName),
                             row.Q<Label>(className: SettingsPage.OwnerClassName),
                             row.Q<Label>(className: SettingsPage.AssetClassName)
                         }) {
                    Assert.Greater(label.layout.width, 0f, label.text);
                    Assert.Greater(label.layout.height, 0f, label.text);
                    Assert.Greater(label.resolvedStyle.color.a, 0.5f, label.text);
                    Assert.AreEqual(WhiteSpace.Normal, label.resolvedStyle.whiteSpace, label.text);
                }

                Assert.Greater(row.Q<Button>(className: SettingsPage.CreateClassName).layout.width, 0f);
                Assert.Greater(row.Q<ObjectField>(className: SettingsPage.AssignClassName).layout.width, 0f);
            }
        }

        private static bool HasLayout(SettingsPage page) {
            var rows = page.Query<SettingsRow>().ToList();
            return rows.Count > 0 && rows.All(row => !float.IsNaN(row.layout.height) && row.layout.height > 0f);
        }

        private static EditorSkin Other(EditorSkin skin) {
            return skin.Equals(EditorSkin.Dark) ? EditorSkin.Light : EditorSkin.Dark;
        }
    }
}
