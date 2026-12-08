// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Operations;
using UnityEditor;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageMissingPickTests {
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
        public void AMissingPickedOperationIsNamedInTheFooterAndItsTextsAreKeptUntilANewPick() {
            SessionState.SetString(_fixture.Prefix + "Operation", "fixture note");
            SessionState.SetString(_fixture.Prefix + "Field.fixture note.note", "kept");
            var current = new OperationHost(new OperationCatalog(() => new[] {
                typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly
            }), () => _fixture.Settings);
            var page = _fixture.Open(() => current);

            StringAssert.Contains("fixture note", page.FooterText);
            Assert.IsNull(page.Form);
            Assert.AreEqual("fixture note", SessionState.GetString(_fixture.Prefix + "Operation", string.Empty));
            Assert.AreEqual("kept", SessionState.GetString(_fixture.Prefix + "Field.fixture note.note", null));

            current = _fixture.Host;
            page.OnPlayModeStateChanged(PlayModeStateChange.EnteredEditMode);

            Assert.AreEqual("fixture note", page.PickedLine);
            Assert.AreEqual("kept", _fixture.Field<TextField>("note").value);
            Assert.AreEqual(string.Empty, page.FooterText);
        }

        [Test]
        public void NothingPickedBeforeLeavesTheFooterEmpty() {
            var page = _fixture.Open();

            Assert.AreEqual(string.Empty, page.FooterText);
        }
    }
}
