// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class OperationLineBraceTests {
        private const string Greeting = "Hello {player}";
        private const string GreetingLine = "fixture echo \"Hello {{player}}\"";

        private OperationsPageFixture _fixture;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _fixture.Dispose();
        }

        private OperationResult Console(string line, IReadOnlyDictionary<string, string> placeholders = null) {
            return _fixture.Host.Run(line, OperationCaller.Development(), placeholders, ObservationContext.Discard)
                .Result;
        }

        private string NewestHistoryLine() {
            return _fixture.Host.History[_fixture.Host.History.Count - 1].Line;
        }

        [Test]
        public void TheFormatterWritesBracesDoubledInsideQuotes() {
            var echo = _fixture.Host.Catalog.Describe("fixture", "echo");

            Assert.AreEqual(GreetingLine,
                OperationLineFormatter.Format(echo, new object[] { Greeting }, _fixture.Host.Parsers));
            Assert.AreEqual("fixture echo \"{{x}}\"",
                OperationLineFormatter.Format(echo, new object[] { "{x}" }, _fixture.Host.Parsers));
        }

        [Test]
        public void TheFormattedLineRunsWithItsBracesAndHistoryKeepsThemDoubled() {
            var result = Console(GreetingLine);

            Assert.AreEqual("succeeded: " + Greeting, result.Text);
            Assert.AreEqual(GreetingLine, NewestHistoryLine());
            Assert.AreEqual(Greeting, _fixture.Host.Parse(GreetingLine, null, out _).Values[0]);
        }

        [Test]
        public void TextWithBracesRunsFromTheFormAndRefillsFromHistory() {
            var page = _fixture.Open();
            page.Pick("fixture echo");
            _fixture.Field<TextField>("text").value = Greeting;
            Assert.AreEqual(GreetingLine, _fixture.LineText);

            Assert.AreEqual("succeeded: " + Greeting, page.Run().Result.Text);
            Assert.AreEqual(GreetingLine, NewestHistoryLine());
            _fixture.Field<TextField>("text").value = "other";

            Assert.IsTrue(page.Refill(_fixture.Host.History[_fixture.Host.History.Count - 1]));
            Assert.AreEqual(Greeting, _fixture.Field<TextField>("text").value);
            Assert.AreEqual(GreetingLine, _fixture.LineText);
        }

        [Test]
        public void APlaceholderOutsideQuotesStillFills() {
            var placeholders = new Dictionary<string, string> { { "player", "Ann" } };

            Assert.AreEqual("succeeded: Ann", Console("fixture echo {player}", placeholders).Text);
        }

        [Test]
        public void APlaceholderInsideQuotesFillsBesideDoubledBraces() {
            var placeholders = new Dictionary<string, string> { { "player", "Ann" } };

            var result = Console("fixture echo \"{{player}} is {player}\"", placeholders);

            Assert.AreEqual("succeeded: {player} is Ann", result.Text);
            Assert.AreEqual("fixture echo \"{{player}} is Ann\"", NewestHistoryLine());
            Assert.AreEqual("{player} is Ann", _fixture.Host.Parse(NewestHistoryLine(), null, out _).Values[0]);
        }
    }
}
