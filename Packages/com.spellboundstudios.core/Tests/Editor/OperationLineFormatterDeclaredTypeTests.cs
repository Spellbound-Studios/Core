// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationLineFormatterDeclaredTypeTests {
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
        public void ASubclassValueIsWrittenByTheFormatterOfTheArgumentsDeclaredType() {
            var shape = _fixture.Host.Catalog.Describe("fixture", "shape");

            var line = OperationLineFormatter.Format(shape, new object[] { new FixtureSquare("box") },
                _fixture.Host.Parsers);

            Assert.AreEqual("fixture shape shape:box", line);
            Assert.AreEqual("box", ((FixtureShape)_fixture.Host.Parse(line, null, out _).Values[0]).Name);
        }

        [Test]
        public void RefillingFromHistoryWritesASubclassValueByItsDeclaredType() {
            _fixture.Host.Run("fixture shape shape:box", OperationCaller.Development(), ObservationContext.Discard);
            var page = _fixture.Open();
            var entry = _fixture.Host.History[_fixture.Host.History.Count - 1];

            Assert.IsTrue(page.Refill(entry));

            Assert.AreEqual("shape:box", _fixture.Field<TextField>("shape").value);
            Assert.AreEqual("fixture shape shape:box", _fixture.LineText);
        }
    }
}
