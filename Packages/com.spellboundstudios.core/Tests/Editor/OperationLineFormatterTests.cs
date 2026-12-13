// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Operations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationLineFormatterTests {
        private OperationHost _host;

        [SetUp]
        public void SetUp() {
            _host = new OperationHost(new OperationCatalog(() => new[] {
                typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly
            }), () => ScriptableObject.CreateInstance<OperationSettings>());
        }

        private string Format(string name, object[] values, bool confirmed = false, bool dryRun = false) {
            return OperationLineFormatter.Format(_host.Catalog.Describe("fixture", name), values, _host.Parsers,
                confirmed, dryRun);
        }

        [Test]
        public void ValuesAreWrittenInOrderAndADefaultIsLeftOut() {
            Assert.AreEqual("fixture add 2", Format("add", new object[] { 2, 1 }));
            Assert.AreEqual("fixture add 2 5", Format("add", new object[] { 2, 5 }));
        }

        [Test]
        public void AValueAfterALeftOutDefaultIsNamed() {
            var help = _host.Catalog.Describe("core", "help");

            Assert.AreEqual("core help --all true",
                OperationLineFormatter.Format(help, new object[] { null, true }, _host.Parsers));
        }

        [Test]
        public void MissingTrailingValuesWithDefaultsAreLeftOut() {
            Assert.AreEqual("fixture add 2", Format("add", new object[] { 2 }));
            Assert.AreEqual("fixture inspect 7", Format("inspect", new object[] { 7 }));
        }

        [Test]
        public void TextThatNeedsQuotesIsQuotedAndParsesBack() {
            var line = Format("echo", new object[] { "say \"hi\" --now" });

            Assert.AreEqual("fixture echo \"say \\\"hi\\\" --now\"", line);
            Assert.AreEqual("say \"hi\" --now", _host.Parse(line, null, out _).Values[0]);
        }

        [Test]
        public void ConfirmAndDryRunAreWrittenAsTheirFlags() {
            var line = Format("wipe", new object[0], true, true);

            Assert.AreEqual("fixture wipe --confirm --dry-run", line);
            var parsed = _host.Parse(line, null, out _);
            Assert.IsTrue(parsed.Confirmed);
            Assert.IsTrue(parsed.DryRun);
        }

        [Test]
        public void ARequiredValueThatIsMissingOrAWrongCountIsRefused() {
            Assert.Throws<ArgumentException>(() => Format("echo", new object[] { null }));
            Assert.Throws<ArgumentException>(() => Format("add", new object[0]));
        }

        [Test]
        public void AMissingRequiredValueIsRefusedNamingTheCounts() {
            var refusal = Assert.Throws<ArgumentException>(() => Format("add", new object[0]));

            StringAssert.Contains("fixture add takes 1 to 2 values; 0 were given.", refusal.Message);
        }

        [Test]
        public void TooManyValuesAreRefusedNamingTheCounts() {
            var refusal = Assert.Throws<ArgumentException>(() => Format("add", new object[] { 1, 2, 3 }));

            StringAssert.Contains("fixture add takes 1 to 2 values; 3 were given.", refusal.Message);
        }

        [Test]
        public void AParserThatFormatsWritesTheTextItParsesWhereToStringDiffers() {
            _host.Parsers.Register(new FixtureFormCodeParser());
            var code = new FixtureFormCode("ab", 12);

            Assert.AreEqual("ab number 12", code.ToString());
            Assert.AreEqual("ab-12", OperationLineFormatter.FormatValue(code, _host.Parsers));
            Assert.AreEqual("ab number 12", OperationLineFormatter.FormatValue(code));
            Assert.IsTrue(_host.Parsers.TryParse(OperationLineFormatter.FormatValue(code, _host.Parsers),
                typeof(FixtureFormCode), out var parsed));
            Assert.AreEqual(code, parsed);
        }

        [Test]
        public void EachValueIsWrittenAsItsParserReadsIt() {
            Assert.AreEqual("0.1", OperationLineFormatter.FormatValue(0.1f));
            Assert.AreEqual("Epic", OperationLineFormatter.FormatValue(FixtureTier.Epic));
            Assert.AreEqual("1,2,3", OperationLineFormatter.FormatValue(new[] { 1, 2, 3 }));
            Assert.AreEqual("1.5,-2", OperationLineFormatter.FormatValue(new Vector2(1.5f, -2f)));
            Assert.AreEqual("3,4", OperationLineFormatter.FormatValue(new Vector2Int(3, 4)));
            Assert.AreEqual("0.25,0.5,0.75,1",
                OperationLineFormatter.FormatValue(new Color(0.25f, 0.5f, 0.75f, 1f)));
            Assert.AreEqual("true", OperationLineFormatter.FormatValue(true));
            Assert.AreEqual(string.Empty, OperationLineFormatter.FormatValue(null));
        }
    }
}
