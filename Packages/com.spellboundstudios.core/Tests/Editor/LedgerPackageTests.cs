// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Operations;
using Spellbound.Core.UnityLedger;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class LedgerPackageTests {
        private const string Core = "com.spellboundstudios.core";
        private const string WrongProjectRow = "U-901";

        private static string WrongProjectLedger => LedgerFixture.Header + "\n" + LedgerFixture.Separator + "\n"
                                                    + LedgerFixture.Row(WrongProjectRow, "`Spellbound.Core.Gone`",
                                                        "Keeps") + "\n";

        private static IReadOnlyList<LedgerRow> CoreRows() {
            var package = PackageInfo.FindForAssembly(typeof(LedgerCheck).Assembly);
            Assert.IsNotNull(package, "Core's package was not found.");
            var section = AgentContextFile.Section(AgentContextFile.Read(package.resolvedPath),
                AgentContextFile.LedgerHeading);
            return LedgerTable.Parse(section, AgentContextFile.FileName);
        }

        [Test]
        public void OnePackageIsCheckedOverItsOwnRowsFromOneSource() {
            using (var fixture = new LedgerFixture(true)) {
                fixture.WriteProjectLedger("Project.md", WrongProjectLedger);
                var text = fixture.Run("core unity-ledger --package " + Core);

                StringAssert.StartsWith("succeeded:", text);
                StringAssert.Contains("over " + CoreRows().Count + " rows from 1 sources", text);
            }
        }

        [Test]
        public void WithNoPackageEveryInstalledLedgerAndTheProjectsOwnAreRead() {
            using (var fixture = new LedgerFixture(true)) {
                fixture.WriteProjectLedger("Project.md", WrongProjectLedger);
                var sources = LedgerSources.SourceNames(fixture.Host.Settings);
                var text = fixture.Run("core unity-ledger");

                StringAssert.StartsWith("failed:", text);
                StringAssert.Contains("from " + sources.Count + " sources", text);
                StringAssert.Contains(WrongProjectRow, text);
                Assert.Greater(sources.Count, 1);
            }
        }

        [Test]
        public void AWrongProjectRowIsNotPrintedWhenOnePackageIsChecked() {
            using (var fixture = new LedgerFixture(true)) {
                fixture.WriteProjectLedger("Project.md", WrongProjectLedger);
                var text = fixture.Run("core unity-ledger --package " + Core);

                StringAssert.StartsWith("succeeded:", text);
                StringAssert.DoesNotContain(WrongProjectRow, text);
            }
        }

        [Test]
        public void APackageNotInstalledIsRefusedByName() {
            using (var fixture = new LedgerFixture(true)) {
                var text = fixture.Run("core unity-ledger --package com.spellboundstudios.missing");

                StringAssert.StartsWith("refused:", text);
                StringAssert.Contains("com.spellboundstudios.missing is not a Spellbound package installed here", text);
            }
        }

        [Test]
        public void APackageWithNoLedgerSectionFailsWithALineSayingSo() {
            using (var fixture = new LedgerFixture(false)) {
                fixture.AddPackageWithoutLedger("com.spellboundstudios.fixture");
                var text = fixture.Run("core unity-ledger --package com.spellboundstudios.fixture");

                StringAssert.StartsWith("failed:", text);
                StringAssert.Contains("com.spellboundstudios.fixture has no Ledger section", text);
                StringAssert.Contains("the expected header is Id | Ours | Ours (type)", text);
            }
        }

        [Test]
        public void TheMoveFormLinesHoldThePackagesRowsOnly() {
            using (var fixture = new LedgerFixture(false)) {
                fixture.WriteProjectLedger("Project.md", WrongProjectLedger);
                fixture.AddPackage("com.spellboundstudios.fixture", LedgerFixture.Header + "\n"
                                                                    + LedgerFixture.Separator + "\n"
                                                                    + LedgerFixture.Row("U-902",
                                                                        "`Spellbound.Core.AlsoGone`", "Keeps"));
                var text = fixture.Run("core unity-ledger --package com.spellboundstudios.fixture --move-form true");
                var lines = text.Substring(text.IndexOf(':') + 1).Trim().Split('\n');

                Assert.AreEqual(1, lines.Length, text);
                StringAssert.StartsWith("- U-902 ", lines[0]);
                StringAssert.DoesNotContain(WrongProjectRow, text);
            }
        }

        [Test]
        public void CoresMoveFormHoldsNoProjectRow() {
            using (var fixture = new LedgerFixture(true)) {
                fixture.WriteProjectLedger("Project.md", WrongProjectLedger);
                var text = fixture.Run("core unity-ledger --package " + Core + " --move-form true");

                StringAssert.StartsWith("succeeded:", text);
                StringAssert.DoesNotContain(WrongProjectRow, text);
            }
        }
    }
}
