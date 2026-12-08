// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageOptionalChoiceTests {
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
        public void AnOptionalChoiceOffersAnEmptyFirstChoiceThatRunsWithTheDefault() {
            var page = _fixture.Open();
            page.Pick("fixture grade");
            var choice = _fixture.Field<DropdownField>("tier");
            Assert.AreEqual(string.Empty, choice.choices[0]);
            choice.value = "Epic";
            Assert.AreEqual("fixture grade Epic", _fixture.LineText);

            choice.value = choice.choices[0];

            Assert.AreEqual("fixture grade", _fixture.LineText);
            Assert.IsTrue(page.Run().Result.Succeeded);
            Assert.AreEqual(FixtureTier.Rare, _fixture.Forms.Received[0]);
        }

        [Test]
        public void ARequiredChoiceHasNoEmptyChoice() {
            var page = _fixture.Open();
            page.Pick("fixture tier");

            CollectionAssert.DoesNotContain(_fixture.Field<DropdownField>("tier").choices, string.Empty);
        }
    }
}
