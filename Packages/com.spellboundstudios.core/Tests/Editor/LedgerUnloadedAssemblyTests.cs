// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.UnityLedger;

namespace Spellbound.Core.Editor.Tests {
    public class LedgerUnloadedAssemblyTests {
        private const string UnloadedType = "Spellbound.Elsewhere.Volume";
        private const string ResolvingPlace = "Spellbound.Core.Present";
        private const string UnresolvedPlace = "Spellbound.Nowhere.Volume";

        private static LedgerCheck Check() {
            return new LedgerCheck("6000.4.8f1", Presence, name => null, name => null);
        }

        private static LedgerTypePresence Presence(string name) {
            if (name == ResolvingPlace) {
                return LedgerTypePresence.Present;
            }

            return name.StartsWith("Spellbound.Core.")
                ? LedgerTypePresence.Absent
                : LedgerTypePresence.AssemblyNotLoaded;
        }

        private static LedgerRow MovedRow(string evidence) {
            LedgerJudgement.TryParse("6000.4", out var editor);
            return new LedgerRow("U-201", "Core U-201", UnloadedType, "Unity item", LedgerVerdict.Moved,
                new[] { editor }, "reason", evidence, null, null, "Fixture.md", 7);
        }

        [Test]
        public void AMovedRowInAnUnloadedAssemblyNamingNoPlaceIsWrong() {
            var result = Check().Run(new[] { MovedRow("S1; S2") }, null, 1);

            Assert.IsTrue(result.Rows[0].IsWrong);
            Assert.IsFalse(result.Passed);
        }

        [Test]
        public void TheFailedTextPrintsTheUnloadedAssemblyLineUnderTheRow() {
            var text = Check().Run(new[] { MovedRow("S1") }, null, 1).ToText().Split('\n');

            Assert.AreEqual("U-201 Core U-201 [Moved] wrong", text[1]);
            Assert.AreEqual("  type " + UnloadedType + " is in an assembly not loaded here", text[2]);
        }

        [Test]
        public void AMovedRowNamingAPlaceThatResolvesPasses() {
            var result = Check().Run(new[] { MovedRow("S1; now lives at `" + ResolvingPlace + "`") }, null, 1);

            Assert.IsTrue(result.Passed, result.ToText());
            CollectionAssert.Contains(result.Rows[0].Lines,
                "type " + UnloadedType + " is in an assembly not loaded here; it now lives at " + ResolvingPlace
                + ", which resolves here");
        }

        [Test]
        public void AMovedRowNamingAPlaceThatDoesNotResolveIsWrongAndNamesThePlace() {
            var result = Check().Run(new[] { MovedRow("now lives at `" + UnresolvedPlace + "`") }, null, 1);
            var lines = new List<string>(result.Rows[0].Lines);

            Assert.IsTrue(result.Rows[0].IsWrong);
            Assert.IsFalse(result.Passed);
            CollectionAssert.Contains(lines,
                "type " + UnloadedType + " is in an assembly not loaded here; it now lives at " + UnresolvedPlace
                + ", which does not resolve here");
            StringAssert.Contains(UnresolvedPlace, result.ToText());
        }
    }
}
