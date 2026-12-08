// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.UnityLedger;

namespace Spellbound.Core.Editor.Tests {
    public class LedgerHeaderTests {
        private const string RenamedHeader = "| Id | Ours | Ours (type) | Unity item | Ruling | Judged at | Reason "
                                             + "| Evidence | Watch packages | Watch words |";

        private const string ShortHeader = "| Id | Ours | Ours (type) | Unity item | Verdict | Judged at | Reason "
                                           + "| Evidence | Watch packages |";

        private const string ExpectedHeader = "Id | Ours | Ours (type) | Unity item | Verdict | Judged at | Reason "
                                              + "| Evidence | Watch packages | Watch words";

        private static string Ledger(string header) {
            return "# Ledger\n\nProse above the table.\n\n" + header + "\n" + LedgerFixture.Separator + "\n"
                   + LedgerFixture.Row("U-101", string.Empty, "Keeps") + "\n"
                   + LedgerFixture.Row("U-102", string.Empty, "Builds on") + "\n";
        }

        [Test]
        public void RowsUnderARenamedHeaderFailTheCheckWithTheFileAndTheHeaderLine() {
            using (var fixture = new LedgerFixture(false)) {
                var path = fixture.WriteProjectLedger("Renamed.md", Ledger(RenamedHeader));
                var text = fixture.Run("core unity-ledger");

                StringAssert.StartsWith("failed:", text);
                StringAssert.Contains(path + ":5:", text);
            }
        }

        [Test]
        public void TheFailedTextSaysTheRowsSitUnderAnUnrecognisedHeaderAndListsTheExpectedOne() {
            using (var fixture = new LedgerFixture(false)) {
                fixture.WriteProjectLedger("Renamed.md", Ledger(RenamedHeader));
                var text = fixture.Run("core unity-ledger");

                StringAssert.Contains("the rows sit under a header the check does not recognise", text);
                StringAssert.Contains(ExpectedHeader, text);
            }
        }

        [Test]
        public void APackageLedgerWithAColumnMissingFailsTheCheckAndNamesItsAgentContextFile() {
            using (var fixture = new LedgerFixture(false)) {
                var path = fixture.AddPackage("com.spellboundstudios.fixture", Ledger(ShortHeader));
                var text = fixture.Run("core unity-ledger");

                StringAssert.StartsWith("failed:", text);
                StringAssert.Contains(path + ":", text);
                StringAssert.Contains("the rows sit under a header the check does not recognise", text);
            }
        }

        [Test]
        public void TheExactHeaderReadsBothRowsWithNoProblem() {
            var problems = new List<string>();
            var rows = LedgerTable.Parse(Ledger(LedgerFixture.Header), "Exact.md", problems);

            CollectionAssert.IsEmpty(problems);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("U-101", rows[0].Id);
            Assert.AreEqual("U-102", rows[1].Id);
        }

        [Test]
        public void ARenamedColumnFailsTheParsedCheck() {
            var problems = new List<string>();
            var rows = LedgerTable.Parse(Ledger(RenamedHeader), "Renamed.md", problems);
            var result = LedgerCheck.ForThisEditor().Run(rows, problems, 1);

            Assert.IsFalse(result.Passed, result.ToText());
        }
    }
}
