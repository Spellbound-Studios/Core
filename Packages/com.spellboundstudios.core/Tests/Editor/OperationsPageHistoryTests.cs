// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Window.Editor;
using UnityEditor;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageHistoryTests {
        private OperationsPageFixture _fixture;
        private AuthoringTestFolder _folder;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _folder?.Dispose();
            _fixture.Dispose();
        }

        private void Console(string line) {
            _fixture.Host.Run(line, OperationCaller.Development(), ObservationContext.Discard);
        }

        private OperationHistoryEntry EntryFor(string line) {
            foreach (var row in _fixture.HistoryRows()) {
                var entry = (OperationHistoryEntry)row.userData;

                if (entry.Line == line) {
                    return entry;
                }
            }

            Assert.Fail("no history entry reads " + line);
            return null;
        }

        private string Document(string folder, string name) {
            var path = folder + "/" + name + ".txt";
            File.WriteAllText(path, name);
            AssetDatabase.ImportAsset(path);
            return path;
        }

        private void PickEchoWith(OperationsPage page, string text) {
            page.Pick("fixture echo");
            _fixture.Field<TextField>("text").value = text;
        }

        private void AssertFailureLeavesTheForm(OperationsPage page, OperationHistoryEntry entry, string footer) {
            Assert.IsFalse(page.Refill(entry));
            Assert.AreEqual(footer, page.FooterText);
            Assert.AreEqual("fixture echo", page.PickedLine);
            Assert.AreEqual("keep", _fixture.Field<TextField>("text").value);
        }

        [Test]
        public void ThreeRunsAppearNewestFirstWithTheirLineStatusAndCaller() {
            Console("fixture add 1 2");
            var page = _fixture.Open();
            PickEchoWith(page, "from the window");
            page.Run();
            Console("fixture boom");

            page.Shown();
            var rows = _fixture.HistoryRows();
            page.Hidden();

            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("fixture boom", rows[0].Q<Button>(OperationsPage.HistoryLineName).text);
            Assert.AreEqual("failed", rows[0].Q<Label>(OperationsPage.HistoryStatusName).text);
            Assert.AreEqual("development", rows[0].Q<Label>(OperationsPage.HistoryCallerName).text);
            Assert.AreEqual("fixture echo \"from the window\"", rows[1].Q<Button>(OperationsPage.HistoryLineName).text);
            Assert.AreEqual("succeeded", rows[1].Q<Label>(OperationsPage.HistoryStatusName).text);
            Assert.AreEqual("window", rows[1].Q<Label>(OperationsPage.HistoryCallerName).text);
            Assert.AreEqual("fixture add 1 2", rows[2].Q<Button>(OperationsPage.HistoryLineName).text);
        }

        [Test]
        public void ClickingAnEntryPicksItsOperationAndFillsTheValuesItsLineParsesTo() {
            Console("fixture inspect 4 --aspect health");
            var page = _fixture.Open();
            PickEchoWith(page, "keep");

            Assert.IsTrue(page.Refill(EntryFor("fixture inspect 4 --aspect health")));

            Assert.AreEqual("fixture inspect", page.PickedLine);
            Assert.AreEqual("4", _fixture.Field<TextField>("instance").value);
            Assert.AreEqual("health", _fixture.Field<TextField>("aspect").value);
            Assert.AreEqual("fixture inspect 4 health", _fixture.LineText);
        }

        [Test]
        public void ARunMadeFromTheConsoleAppearsInTheWindowsHistory() {
            var page = _fixture.Open();
            Console("fixture echo console");

            page.Shown();
            page.Hidden();

            Assert.AreEqual("development", ((OperationHistoryEntry)_fixture.HistoryRows()[0].userData).Caller);
            Assert.AreEqual("fixture echo console", EntryFor("fixture echo console").Line);
        }

        [Test]
        public void AnEntryWhoseOperationIsGoneShowsTheFailureAndLeavesTheForm() {
            var counter = new FixtureLiveCounter();
            _fixture.Host.Catalog.Register(counter);
            Console("fixture count-up 2");
            var page = _fixture.Open();
            PickEchoWith(page, "keep");
            _fixture.Host.Catalog.Unregister(counter);

            _fixture.Host.Parse("fixture count-up 2", null, out var failure);
            AssertFailureLeavesTheForm(page, EntryFor("fixture count-up 2"), failure.Text);
        }

        [Test]
        public void AnEntryWhoseAssetHasMovedShowsTheFailureAndLeavesTheForm() {
            _folder = new AuthoringTestFolder();
            var name = "OperationsPageDocument" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var path = Document(_folder.Path, name);
            var line = "fixture pick asset:" + path;
            Console(line);
            var page = _fixture.Open();
            PickEchoWith(page, "keep");
            Assert.IsEmpty(AssetDatabase.MoveAsset(path, _folder.Subfolder("Moved") + "/" + name + ".txt"));

            _fixture.Host.Parse(line, null, out var failure);
            StringAssert.StartsWith("invalid: --document:", failure.Text);
            AssertFailureLeavesTheForm(page, EntryFor(line), failure.Text);
        }

        [Test]
        public void AnEntryWhoseAssetNameMatchesTwoAssetsShowsTheFailureAndLeavesTheForm() {
            _folder = new AuthoringTestFolder();
            var name = "OperationsPageDocument" + Guid.NewGuid().ToString("N").Substring(0, 8);
            Document(_folder.Path, name);
            var line = "fixture pick asset:" + name;
            Console(line);
            var page = _fixture.Open();
            PickEchoWith(page, "keep");
            Document(_folder.Subfolder("Second"), name);

            Assert.IsFalse(page.Refill(EntryFor(line)));
            StringAssert.StartsWith("'" + name + "' names 2 assets: ", page.FooterText);
            StringAssert.EndsWith("Use asset:<path> to pick one.", page.FooterText);
            Assert.AreEqual("fixture echo", page.PickedLine);
            Assert.AreEqual("keep", _fixture.Field<TextField>("text").value);
        }
    }
}
