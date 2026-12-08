// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Operations;
using Spellbound.Core.UnityLedger;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class LedgerDecidedVerdictTests {
        private const string Kept = "Spellbound.Core.Kept";

        private static LedgerCheck Check() {
            return new LedgerCheck("6000.4.8f1", Presence, name => null, name => null);
        }

        private static LedgerTypePresence Presence(string name) {
            if (name == Kept) {
                return LedgerTypePresence.Present;
            }

            return name.StartsWith("Spellbound.Core.")
                ? LedgerTypePresence.Absent
                : LedgerTypePresence.AssemblyNotLoaded;
        }

        private static LedgerRow Decided(string type, string evidence = "evidence") {
            LedgerJudgement.TryParse("6000.4", out var editor);
            return new LedgerRow("U-301", "Core U-301", type, "Unity item", LedgerVerdict.Decided, new[] { editor },
                "The move is decided and not done.", evidence, null, null, "Fixture.md", 5);
        }

        private static string Table(string verdict) {
            return LedgerFixture.Header + "\n" + LedgerFixture.Separator + "\n"
                   + LedgerFixture.Row("U-301", "`" + Kept + "`", verdict) + "\n";
        }

        [Test]
        public void ADecidedRowIsReadWithNoProblem() {
            var problems = new List<string>();
            var rows = LedgerTable.Parse(Table("Decided"), "Decided.md", problems);

            CollectionAssert.IsEmpty(problems);
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(LedgerVerdict.Decided, rows[0].Verdict);
            Assert.AreEqual("Decided", LedgerVerdicts.Text(rows[0].Verdict));
        }

        [Test]
        public void TheUnknownVerdictRefusalListsDecidedBesideTheFour() {
            var problems = new List<string>();
            LedgerTable.Parse(Table("Maybe"), "Unknown.md", problems);

            Assert.AreEqual(1, problems.Count);
            StringAssert.EndsWith("unknown verdict 'Maybe'; a verdict is Moved, Builds on, Keeps, Watch or Decided",
                problems[0]);
        }

        [Test]
        public void ADecidedRowWhoseTypeStillExistsPasses() {
            var result = Check().Run(new[] { Decided(Kept) }, null, 1);

            Assert.IsTrue(result.Passed, result.ToText());
        }

        [Test]
        public void ADecidedRowWhoseTypeNoLongerExistsIsWrong() {
            var result = Check().Run(new[] { Decided("Spellbound.Core.Gone") }, null, 1);

            Assert.IsTrue(result.Rows[0].IsWrong);
            CollectionAssert.Contains(result.Rows[0].Lines,
                "type Spellbound.Core.Gone no longer exists; the move is made, so the row turns Moved");
        }

        [Test]
        public void ADecidedRowInAnUnloadedAssemblyIsCheckedLikeAMovedRow() {
            var result = Check().Run(new[] { Decided("Spellbound.Elsewhere.Volume") }, null, 1);

            Assert.IsTrue(result.Rows[0].IsWrong);
            CollectionAssert.Contains(result.Rows[0].Lines,
                "type Spellbound.Elsewhere.Volume is in an assembly not loaded here");
        }

        [Test]
        public void ADecidedRowInAnUnloadedAssemblyIsWrongEvenWhenItNamesAPlaceThatResolves() {
            var result = Check().Run(new[] { Decided("Spellbound.Elsewhere.Volume", "now lives at `" + Kept + "`") },
                null, 1);

            Assert.IsTrue(result.Rows[0].IsWrong);
            CollectionAssert.AreEqual(new[] { "type Spellbound.Elsewhere.Volume is in an assembly not loaded here" },
                result.Rows[0].Lines);
        }

        [Test]
        public void CoresDecidedMovesCarryTheDecidedVerdictAndTheCheckSucceeds() {
            var package = PackageInfo.FindForAssembly(typeof(LedgerCheck).Assembly);
            Assert.IsNotNull(package, "Core's package was not found.");
            var section = AgentContextFile.Section(AgentContextFile.Read(package.resolvedPath),
                AgentContextFile.LedgerHeading);
            var problems = new List<string>();
            var rows = LedgerTable.Parse(section, AgentContextFile.FileName, problems);
            CollectionAssert.IsEmpty(problems);

            var decided = new List<string>();
            var undecidedWatch = new List<string>();
            var sortedRows = new List<LedgerRow>(rows);
            sortedRows.AddRange(LedgerTable.Parse(Table("Decided"), "Decided.md", new List<string>()));

            foreach (var row in sortedRows) {
                if (row.Verdict == LedgerVerdict.Decided) {
                    decided.Add(row.Id);
                }
                else if (row.Reason.IndexOf("decided and not done", StringComparison.OrdinalIgnoreCase) >= 0) {
                    undecidedWatch.Add(row.Id);
                }
            }

            CollectionAssert.IsSubsetOf(new[] { "U-301" }, decided);
            CollectionAssert.IsEmpty(undecidedWatch);
            var result = LedgerCheck.ForThisEditor().Run(rows, problems, 1);
            Assert.IsTrue(result.Passed, result.ToText());
        }
    }
}
