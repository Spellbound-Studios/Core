// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Controls.Editor;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class ReportViewLookTests {
        private const string Subject = "Assets/Fixture.asset";
        private const long LayoutWaitMilliseconds = 5000;
        private const string NeverLaidOut = "the report rows were never laid out";

        private ControlTestWindow _window;

        [TearDown]
        public void TearDown() {
            if (_window != null) {
                _window.Close();
                _window = null;
            }
        }

        [Test]
        public void TheStyleSheetHoldsARuleForTheFindingRowAndItsErrorModifier() {
            var path = UnityEditor.AssetDatabase.GetAssetPath(ControlStyleSheet.Default);
            Assert.IsNotEmpty(path, "the shipped stylesheet has no asset path");
            var rules = File.ReadAllText(path);
            StringAssert.IsMatch(SelectorPattern(ReportView.FindingClassName), rules);
            StringAssert.IsMatch(SelectorPattern(ReportView.ErrorClassName), rules);
        }

        [UnityTest]
        public IEnumerator AnErrorRowStandsApartFromAnInformationRowUnderTheDarkSkin() {
            return ErrorRowStandsApart(EditorSkin.Dark);
        }

        [UnityTest]
        public IEnumerator AnErrorRowStandsApartFromAnInformationRowUnderTheLightSkin() {
            return ErrorRowStandsApart(EditorSkin.Light);
        }

        [UnityTest]
        public IEnumerator ARowWithoutTheErrorModifierStillWrapsItsMessageAndHint() {
            var report = new ValidationReport(Subject);
            report.Warning("fixture.title-long", "the title is long", "title", "Shorten it.");
            var view = Draw(report, EditorSkin.Current);
            var stopwatch = Stopwatch.StartNew();

            while (!HasLayout(view) && stopwatch.ElapsedMilliseconds < LayoutWaitMilliseconds) {
                yield return null;
            }

            Assert.IsTrue(HasLayout(view), NeverLaidOut);
            var row = view.FindingRows[0];
            Assert.IsFalse(row.ClassListContains(ReportView.ErrorClassName));
            var message = row.Q<Label>(className: ReportView.MessageClassName);
            var hint = row.Q<Label>(className: ReportView.HintClassName);
            Assert.AreEqual(WhiteSpace.Normal, message.resolvedStyle.whiteSpace);
            Assert.AreEqual(WhiteSpace.Normal, hint.resolvedStyle.whiteSpace);
        }

        private IEnumerator ErrorRowStandsApart(EditorSkin skin) {
            var report = new ValidationReport(Subject);
            report.Error("fixture.threshold-high", "the threshold is above the ceiling", "threshold", "Lower it.");
            report.Information("fixture.note", "a note");
            var view = Draw(report, skin);
            var stopwatch = Stopwatch.StartNew();

            while (!HasLayout(view) && stopwatch.ElapsedMilliseconds < LayoutWaitMilliseconds) {
                yield return null;
            }

            Assert.IsTrue(HasLayout(view), NeverLaidOut);
            var error = view.FindingRows[0];
            var information = view.FindingRows[1];
            Assert.IsTrue(error.ClassListContains(ReportView.ErrorClassName));
            Assert.IsTrue(information.ClassListContains(ReportView.InformationClassName));
            Assert.Greater(error.resolvedStyle.borderLeftWidth, 0f);
            Assert.AreNotEqual(information.resolvedStyle.borderLeftColor, error.resolvedStyle.borderLeftColor);
            Assert.Greater(information.layout.yMin - error.layout.yMax, 0f);
        }

        private ReportView Draw(ValidationReport report, EditorSkin skin) {
            var root = new VisualElement();
            root.AddToClassList(EditorLook.ThemeClassName);
            root.AddToClassList(skin.ClassName);
            root.styleSheets.Add(ControlStyleSheet.Default);
            var view = new ReportView();
            view.Bind(report);
            root.Add(view);
            _window = ControlTestWindow.Open(root);
            Assert.IsNotNull(view.panel, "the test window gave the view no panel");
            return view;
        }

        private static bool HasLayout(ReportView view) {
            foreach (var row in view.FindingRows) {
                if (float.IsNaN(row.layout.height) || row.layout.height <= 0f) {
                    return false;
                }
            }

            return view.FindingRows.Count > 0;
        }

        private static string SelectorPattern(string className) {
            return @"(^|[\s,}])\." + Regex.Escape(className) + @"\s*[{,]";
        }
    }
}
