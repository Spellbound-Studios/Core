// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OptionalStructArgumentTests {
        private OperationsPageFixture _fixture;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _fixture.Dispose();
        }

        private OperationResult Invoke(string operation, params object[] values) {
            var description = _fixture.Host.Catalog.Describe("fixture", operation);
            var invocation = new OperationInvocation(description.Identifier, values, description.Line);
            return _fixture.Host.Run(invocation, OperationCaller.Development(), ObservationContext.Discard).Result;
        }

        [Test]
        public void AnOptionalStructWithANullDefaultRunsWithItsZeroValue() {
            var result = Invoke("nudge", new object[] { null });

            Assert.IsTrue(result.Succeeded, result.Text);
            Assert.AreEqual(Vector3.zero, _fixture.Forms.Received[0]);
        }

        [Test]
        public void ARequiredStructGivenNullIsStillRefused() {
            var result = Invoke("move", new object[] { null });

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("--at cannot be null", result.Text);
        }

        [Test]
        public void TheFormAndTheTypedLineAgreeOnAnOptionalStructLeftEmpty() {
            var page = _fixture.Open();
            page.Pick("fixture nudge");
            Assert.AreEqual("fixture nudge", _fixture.LineText);

            var fromForm = page.Run().Result;
            var fromLine = _fixture.Host.Run("fixture nudge", OperationCaller.Development(), ObservationContext.Discard)
                .Result;

            Assert.IsTrue(fromForm.Succeeded, fromForm.Text);
            Assert.AreEqual(fromLine.Text, fromForm.Text);
        }
    }
}
