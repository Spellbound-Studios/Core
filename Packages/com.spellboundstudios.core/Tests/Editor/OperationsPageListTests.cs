// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Operations;
using Spellbound.Core.Window.Editor;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageListTests {
        private OperationsPageFixture _fixture;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _fixture.Dispose();
        }

        [Test]
        public void ThePageTitledOperationsIsAmongTheWindowsPages() {
            var pages = new WindowPages(WindowPages.TypeCacheTypes);

            Assert.IsNotNull(pages.Find("Operations"));
        }

        [Test]
        public void AnUnlistedGroupDoesNotAppear() {
            Assert.IsFalse(_fixture.Host.Catalog.Group("fixture").Listed);

            _fixture.Open();

            Assert.IsNull(_fixture.Content.Q(OperationsPage.GroupNamePrefix + "fixture"));
            Assert.IsNotNull(_fixture.Content.Q(OperationsPage.GroupNamePrefix + "core"));
        }

        [Test]
        public void BothGroupsAppearWithTheirOperationsEachMarkedReadsWritesOrDestroys() {
            _fixture.Host.Catalog.Group("fixture").Listed = true;
            _fixture.Open();
            var marks = new System.Collections.Generic.HashSet<string>();

            CollectionAssert.AreEquivalent(new[] { "core", "fixture" },
                _fixture.Host.Catalog.Groups.Select(group => group.Name));

            foreach (var group in _fixture.Host.Catalog.Groups) {
                var element = _fixture.Content.Q(OperationsPage.GroupNamePrefix + group.Name);
                Assert.IsNotNull(element, group.Name);

                foreach (var operation in group.Operations) {
                    var row = element.Q(OperationsPage.OperationNamePrefix + operation.Line);
                    Assert.IsNotNull(row, operation.Line);
                    Assert.AreEqual(operation.Name, row.Q<Button>(OperationsPage.PickName).text);
                    var mark = row.Q<Label>(OperationsPage.EffectMarkName).text;
                    Assert.AreEqual(operation.Effect.ToString().ToLowerInvariant(), mark, operation.Line);
                    marks.Add(mark);
                }
            }

            CollectionAssert.AreEquivalent(new[] { "reads", "writes", "destroys" }, marks);
        }

        [Test]
        public void TypingIntoTheFilterKeepsOnlyOperationsWhoseNamesContainIt() {
            _fixture.Host.Catalog.Group("fixture").Listed = true;
            _fixture.Open();

            _fixture.Content.Q<TextField>(OperationsPage.FilterName).value = "ta";

            var listed = 0;

            foreach (var group in _fixture.Host.Catalog.Groups) {
                var element = _fixture.Content.Q(OperationsPage.GroupNamePrefix + group.Name);
                var shownInGroup = 0;

                foreach (var operation in group.Operations) {
                    var row = element.Q(OperationsPage.OperationNamePrefix + operation.Line);
                    var shown = row.style.display != DisplayStyle.None && element.style.display != DisplayStyle.None;
                    Assert.AreEqual(operation.Name.Contains("ta"), shown, operation.Line);
                    shownInGroup += shown ? 1 : 0;
                }

                Assert.AreEqual(shownInGroup > 0, element.style.display != DisplayStyle.None, group.Name);
                listed += shownInGroup;
            }

            Assert.Greater(listed, 1);
        }

        [Test]
        public void AnOperationThatRunsOnlyWhilePlayingHasRunOffAndTheFooterSaysWhy() {
            var page = _fixture.Open();

            Assert.IsTrue(page.Pick("fixture playing-only"));

            Assert.IsFalse(_fixture.Named(OperationsPage.RunName).enabledSelf);
            StringAssert.StartsWith("fixture playing-only is available only while playing", page.FooterText);
            StringAssert.StartsWith("refused: " + page.FooterText,
                _fixture.Host.Run("fixture playing-only", OperationCaller.Development(),
                    Observations.ObservationContext.Discard).Result.Text);
        }

        [Test]
        public void ASwitchedOffGroupAndItsOperationsShowGreyedOut() {
            _fixture.Settings.disabledGroups = new[] { "fixture" };
            _fixture.Host.Catalog.Group("fixture").Listed = true;
            _fixture.Open();

            var fixture = _fixture.Content.Q(OperationsPage.GroupNamePrefix + "fixture");
            var core = _fixture.Content.Q(OperationsPage.GroupNamePrefix + "core");

            Assert.IsFalse(fixture.enabledSelf);
            Assert.IsNotNull(fixture.Q<Label>(OperationsPage.SwitchedOffMarkName));
            Assert.IsTrue(core.enabledInHierarchy);

            foreach (var pick in fixture.Query<Button>(OperationsPage.PickName).ToList()) {
                Assert.IsFalse(pick.enabledInHierarchy, pick.text);
            }
        }
    }
}
