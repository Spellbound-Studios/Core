// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Window.Editor;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageConfirmTests {
        private OperationsPageFixture _fixture;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _fixture.Dispose();
        }

        private Toggle Confirm => _fixture.Content.Q<Toggle>(OperationsPage.ConfirmName);

        [Test]
        public void ConfirmIsClearedAfterARun() {
            var page = _fixture.Open();
            page.Pick("fixture scrap");
            Confirm.value = true;
            Assert.AreEqual("fixture scrap --confirm", _fixture.LineText);

            Assert.IsTrue(page.Run().Result.Succeeded);

            Assert.IsFalse(Confirm.value);
            Assert.AreEqual("fixture scrap", _fixture.LineText);
        }

        [Test]
        public void ConfirmIsClearedAfterAPreview() {
            var page = _fixture.Open();
            page.Pick("fixture scrap");
            Confirm.value = true;

            page.Preview();

            Assert.IsFalse(Confirm.value);
        }

        [Test]
        public void ConfirmIsClearedWhenAFieldChanges() {
            var page = _fixture.Open();
            page.Pick("fixture shred");
            Confirm.value = true;

            _fixture.Field<TextField>("amount").value = "4";

            Assert.IsFalse(Confirm.value);
            Assert.AreEqual("fixture shred 4", _fixture.LineText);
        }

        [Test]
        public void RefillingFromHistoryNeverTicksConfirm() {
            _fixture.Host.Run("fixture shred 2 --confirm", OperationCaller.Development(), ObservationContext.Discard);
            var page = _fixture.Open();
            var entry = _fixture.Host.History[_fixture.Host.History.Count - 1];
            Assert.AreEqual("fixture shred 2 --confirm", entry.Line);

            Assert.IsTrue(page.Refill(entry));

            Assert.IsFalse(Confirm.value);
            Assert.AreEqual("2", _fixture.Field<TextField>("amount").value);
            Assert.AreEqual("fixture shred 2", _fixture.LineText);
        }
    }
}
