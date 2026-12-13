// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Editor.Tests.AuthoringFixture;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class ListPagingTests {
        private static readonly Assembly Fixture = typeof(FixtureOperations).Assembly;
        private static readonly Assembly Core = typeof(OperationHost).Assembly;
        private static readonly Assembly CoreEditor = typeof(CoreEditorOperations).Assembly;

        private static readonly string[] Listings = {
            "core help --all", "core help --group fixture", "core context", "core drafts", "core ledger",
            "core observations --prefix pagingtests.", "core stats"
        };

        private static readonly object[] Tables = {
            new object[] { "core drafts", 1 },
            new object[] { "core ledger", 1 },
            new object[] { "core stats", 1 },
            new object[] { "core observations --prefix pagingtests.", 2 }
        };

        private static readonly string[] TableListings = { "core drafts", "core ledger", "core stats" };

        private static readonly string[] CutTables = { "core drafts", "core ledger", "core stats", "core history" };

        private static readonly object[] UnpagedSignatures = {
            new object[] {
                typeof(CoreOperations), "Help", new[] { typeof(OperationContext), typeof(string), typeof(bool) },
                typeof(string), new object[] { null, true }
            },
            new object[] {
                typeof(CoreOperations), "Statistics", new[] { typeof(OperationContext) }, typeof(OperationTable),
                new object[0]
            },
            new object[] {
                typeof(CoreEditorOperations), "Context", new[] { typeof(OperationContext), typeof(string) },
                typeof(string), new object[] { null }
            },
            new object[] {
                typeof(CoreEditorOperations), "Ledger", new System.Type[0], typeof(OperationTable), new object[0]
            },
            new object[] {
                typeof(AuthoringOperations), "Drafts", new[] { typeof(OperationContext) }, typeof(OperationTable),
                new object[0]
            },
            new object[] {
                typeof(ObservationOperations), "Observations",
                new[] { typeof(OperationContext), typeof(string), typeof(string) }, typeof(OperationResult),
                new object[] { null, "pagingtests." }
            }
        };

        private static readonly object[] UnpagedInvocations = {
            new object[] { "core help", new object[] { null, false } },
            new object[] { "core stats", new object[0] },
            new object[] { "core context", new object[] { null } },
            new object[] { "core ledger", new object[0] },
            new object[] { "core drafts", new object[0] },
            new object[] { "core observations --prefix pagingtests.", new object[] { null, "pagingtests." } }
        };

        private static readonly string[] TextListings = {
            "core help --all", "core help --group fixture", "core context"
        };

        private static IEnumerable<string> NegativeLines() {
            foreach (var listing in Listings.Append("core history")) {
                yield return listing + " --offset -1";
                yield return listing + " --limit -1";
            }
        }

        private AuthoringTestFolder _folder;
        private OperationSettings _settings;
        private OperationCaller _developer;
        private Log.SinkSuspension _suspension;

        [SetUp]
        public void SetUp() {
            _suspension = Log.SuspendSinks();
            DisposeEveryLiveContext();
            _folder = new AuthoringTestFolder();
            _settings = ScriptableObject.CreateInstance<OperationSettings>();
            _settings.draftsFolder = _folder.Path + "/Drafts";
            _developer = OperationCaller.Development();

            foreach (var name in new[] { "Ore", "Slate", "Quartz" }) {
                DefinitionDrafts.Create<FixtureDefinition>(name, definition => definition.title = name, _settings);
            }
        }

        [TearDown]
        public void TearDown() {
            _folder.Dispose();
            Object.DestroyImmediate(_settings);
            _suspension.Dispose();
        }

        private OperationHost Seeded() {
            var host = new OperationHost(new OperationCatalog(() => new[] { Fixture, Core, CoreEditor }),
                () => _settings);

            foreach (var line in new[] { "fixture echo one", "fixture boom", "fixture add 1 2" }) {
                host.Run(line, _developer, ObservationContext.Discard);
            }

            return host;
        }

        private string Text(string line) => Seeded().Run(line, _developer, ObservationContext.Discard).Result.Text;

        private string Text(string line, int maximumResultLines) {
            _settings.maximumResultLines = maximumResultLines;
            return Text(line);
        }

        private static string Shape(string line) {
            return Regex.Replace(Regex.Replace(line, "[0-9]+(\\.[0-9]+)?", "#").TrimEnd(), " {2,}", "|");
        }

        private static string[] Lines(string text) => text.Split('\n');

        [TestCaseSource(nameof(Listings))]
        public void NeitherArgumentPrintsTheWholeListAsBefore(string listing) {
            var whole = Text(listing);
            StringAssert.StartsWith("succeeded: ", whole);
            Assert.AreEqual(Lines(whole).Select(Shape).ToArray(),
                Lines(Text(listing + " --offset 0 --limit 0")).Select(Shape).ToArray());
            StringAssert.DoesNotContain("\nlisted ", whole);
        }

        [TestCaseSource(nameof(TableListings))]
        public void ACutTableNamesThePageThatHoldsTheRowsItCut(string listing) {
            var whole = Lines(Text(listing, 0));
            var rows = whole.Skip(1).ToList();
            var cut = Lines(Text(listing, 3));
            Assert.AreEqual(whole.Take(3).Select(Shape).ToArray(), cut.Take(3).Select(Shape).ToArray());
            Assert.AreEqual("... " + (rows.Count - 2) + " more; add --offset 2 --limit 2", cut[3]);
            Assert.AreEqual(4, cut.Length);
            var seen = cut.Skip(1).Take(2).ToList();
            var offset = 2;

            while (offset < rows.Count) {
                var page = Lines(Text(listing + " --offset " + offset + " --limit 2", 3));
                var listed = System.Math.Min(2, rows.Count - offset);
                Assert.AreEqual("listed " + listed + " of " + rows.Count + " from offset " + offset, page.Last());
                Assert.AreEqual(listed + 2, page.Length, string.Join("\n", page));
                seen.AddRange(page.Skip(1).Take(listed));
                offset += listed;
            }

            Assert.AreEqual(rows.Select(Shape).ToArray(), seen.Select(Shape).ToArray());
        }

        [TestCaseSource(nameof(TableListings))]
        public void APagedTableThatIsCutNamesThePageAfterItsOwnRowsAndKeepsTheTotal(string listing) {
            var rows = Lines(Text(listing, 0)).Skip(1).ToList();
            var cut = Lines(Text(listing + " --offset 1", 2));
            Assert.AreEqual(Shape(rows[1]), Shape(cut[1]));
            Assert.AreEqual("... " + (rows.Count - 2) + " more; add --offset 2 --limit 1", cut[2]);
            Assert.AreEqual("listed " + (rows.Count - 1) + " of " + rows.Count + " from offset 1", cut[3]);
            Assert.AreEqual(4, cut.Length);
        }

        [TestCaseSource(nameof(CutTables))]
        public void ATableCutToItsHeaderNamesTheSettingsAndNoPage(string listing) {
            var rows = Lines(Text(listing, 0)).Length - 1;
            Assert.Greater(rows, 0);
            var cut = Lines(Text(listing, 1));
            Assert.AreEqual(2, cut.Length, string.Join("\n", cut));
            Assert.AreEqual("... " + rows + " more; the maximum is set in OperationSettings", cut[1]);
        }

        [TestCaseSource(nameof(UnpagedSignatures))]
        public void AListingKeepsItsUnpagedSignatureAndAnswersAsItsWholePage(System.Type declaring, string name,
            System.Type[] parameters, System.Type returned, object[] arguments) {
            const BindingFlags publicStatic = BindingFlags.Public | BindingFlags.Static;
            var unpaged = declaring.GetMethod(name, publicStatic, null, parameters, null);
            Assert.IsNotNull(unpaged, name + " with its unpaged parameters is missing");
            Assert.AreEqual(returned, unpaged.ReturnType);
            Assert.IsNull(unpaged.GetCustomAttribute<OperationAttribute>());
            var pagedParameters = parameters.Concat(new[] { typeof(int), typeof(int) }).ToArray();
            var paged = declaring.GetMethod(name, publicStatic, null, pagedParameters, null);
            Assert.IsNotNull(paged, name + " with --offset and --limit is missing");
            Assert.AreEqual(returned, paged.ReturnType);
            Assert.IsNotNull(paged.GetCustomAttribute<OperationAttribute>());
            var context = new OperationContext(Seeded(), new OperationRun(), _developer, ObservationContext.Discard,
                false, false, System.Threading.CancellationToken.None);
            var unpagedArguments = (parameters.Length > 0 ? new object[] { context } : new object[0])
                .Concat(arguments).ToArray();
            var pagedArguments = unpagedArguments.Concat(new object[] { 0, 0 }).ToArray();
            Assert.AreEqual(Rendered(paged.Invoke(null, pagedArguments)),
                Rendered(unpaged.Invoke(null, unpagedArguments)));
        }

        [TestCaseSource(nameof(UnpagedInvocations))]
        public void AnInvocationWithTheUnpagedValuesAnswersAsTheWholeList(string line, object[] values) {
            var words = line.Split(' ');
            var host = Seeded();
            var description = host.Catalog.Describe(words[0], words[1]);
            var invocation = new OperationInvocation(description.Identifier, values);
            var answer = host.Run(invocation, _developer, ObservationContext.Discard).Result.Text;
            StringAssert.StartsWith("succeeded: ", answer);
            Assert.AreEqual(Lines(Text(line)).Select(Shape).ToArray(), Lines(answer).Select(Shape).ToArray());
        }

        [Test]
        public void AnInvocationWithMoreValuesThanArgumentsIsInvalidAndNamesTheAcceptedRange() {
            var host = Seeded();
            var help = host.Catalog.Describe("core", "help");
            var invocation = new OperationInvocation(help.Identifier, new object[] { null, false, 0, 0, 0 });
            Assert.AreEqual("invalid: core help takes 0 to 4 values; 5 were given",
                host.Run(invocation, _developer, ObservationContext.Discard).Result.Text);
        }

        [Test]
        public void AHistoryPageWithTheLargestLimitListsEveryEntryAfterTheOffset() {
            var rows = Lines(Text("core history --offset 1 --limit 2147483647", 0));
            Assert.AreEqual(3, rows.Length, string.Join("\n", rows));
            StringAssert.EndsWith("fixture boom", rows[1]);
            StringAssert.EndsWith("fixture add 1 2", rows[2]);
        }

        [Test]
        public void ContextForOnePackageRefusesAnOffsetOrALimit() {
            foreach (var paging in new[] { " --offset 1", " --limit 1", " --offset 2 --limit 3" }) {
                Assert.AreEqual("invalid: --offset and --limit page the list of packages and are left out with "
                                + "--package", Text("core context --package core" + paging));
            }
        }

        [Test]
        public void ContextForOnePackageWithAZeroOffsetAndLimitAnswersAsWithout() {
            var whole = Text("core context --package core");
            StringAssert.StartsWith("succeeded: ", whole);
            Assert.AreEqual(whole, Text("core context --package core --offset 0 --limit 0"));
        }

        private static string Rendered(object returned) {
            switch (returned) {
                case OperationTable table:
                    return table.ToText();
                case OperationResult result:
                    return result.Status + "\n" + result.Text;
                default:
                    return (string)returned;
            }
        }

        [Test]
        public void ACutHistoryNamesThePageAfterItsOwnRows() {
            var cut = Lines(Text("core history --offset 1 --limit 10", 2));
            Assert.AreEqual(3, cut.Length, string.Join("\n", cut));
            StringAssert.EndsWith("fixture boom", cut[1]);
            Assert.AreEqual("... 1 more; add --offset 2 --limit 1", cut[2]);
            var next = Lines(Text("core history --offset 2 --limit 1", 2));
            Assert.AreEqual(2, next.Length, string.Join("\n", next));
            StringAssert.EndsWith("fixture add 1 2", next[1]);
        }

        [TestCaseSource(nameof(TextListings))]
        public void ACutTextListingIsCutAsBeforeWithTheSettingsHint(string listing) {
            var whole = Lines(Text(listing, 0));
            Assert.Greater(whole.Length, 3);
            Assert.AreEqual(string.Join("\n", whole.Take(3)) + "\n... " + (whole.Length - 3)
                            + " more; the maximum is set in OperationSettings", Text(listing, 3));
        }

        [Test]
        public void ObservationsIsNotCutAsBefore() {
            var line = "core observations --prefix pagingtests.";
            var whole = Text(line, 0);
            Assert.Greater(Lines(whole).Length, 3);
            Assert.AreEqual(whole, Text(line, 3));
        }

        [TestCaseSource(nameof(NegativeLines))]
        public void ANegativeOffsetOrLimitIsInvalidAndNamesTheLegalRange(string line) {
            var argument = line.Contains("--offset -1") ? "offset" : "limit";
            var text = Text(line);
            StringAssert.StartsWith("invalid: --" + argument + " is -1", text);
            StringAssert.Contains("0 to 2147483647", text);
        }

        [TestCaseSource(nameof(Tables))]
        public void ATableListingPrintsTheSecondRowAloneWithTheTotal(string listing, int headerLines) {
            var whole = Lines(Text(listing));
            var total = whole.Length - headerLines;
            Assert.GreaterOrEqual(total, 3);
            var page = Lines(Text(listing + " --offset 1 --limit 1"));
            Assert.AreEqual(headerLines + 2, page.Length, string.Join("\n", page));
            Assert.AreEqual(whole.Take(headerLines).Select(Shape).ToArray(),
                page.Take(headerLines).Select(Shape).ToArray());
            Assert.AreEqual(Shape(whole[headerLines + 1]), Shape(page[headerLines]));
            Assert.AreEqual("listed 1 of " + total + " from offset 1", page[headerLines + 1]);
        }

        [TestCaseSource(nameof(Tables))]
        public void ATableListingPastItsEndPrintsNoRowAndStillTheTotal(string listing, int headerLines) {
            var total = Lines(Text(listing)).Length - headerLines;
            var text = Text(listing + " --offset 1000");
            StringAssert.StartsWith("succeeded: ", text);
            var page = Lines(text);
            Assert.AreEqual(headerLines + 1, page.Length, text);
            Assert.AreEqual("listed 0 of " + total + " from offset 1000", page[headerLines]);
        }

        [Test]
        public void HelpPrintsTheSecondGroupAloneWithTheTotal() {
            var text = Text("core help --all --offset 1 --limit 1");
            StringAssert.StartsWith("succeeded: 2 groups, ", text);
            StringAssert.Contains("\nfixture: Operations that exist so the catalog and the host can be tested.", text);
            StringAssert.DoesNotContain("\ncore: ", text);
            StringAssert.EndsWith("\nlisted 1 of 2 from offset 1", text);
        }

        [Test]
        public void HelpForAGroupPrintsTheSecondOperationAloneWithTheTotal() {
            var whole = Usages(Text("core help --group fixture"));
            var text = Text("core help --group fixture --offset 1 --limit 1");
            StringAssert.StartsWith("succeeded: fixture: Operations that exist", text);
            CollectionAssert.AreEqual(new[] { whole[1] }, Usages(text));
            StringAssert.EndsWith("\nlisted 1 of " + whole.Count + " from offset 1", text);
        }

        [Test]
        public void HelpPastTheEndPrintsNoEntryAndStillTheTotal() {
            var groups = Text("core help --all --offset 1000");
            StringAssert.StartsWith("succeeded: 2 groups, ", groups);
            StringAssert.DoesNotContain("\ncore: ", groups);
            StringAssert.DoesNotContain("\nfixture: ", groups);
            StringAssert.EndsWith("\nlisted 0 of 2 from offset 1000", groups);
            var operations = Text("core help --group fixture --offset 1000");
            var total = Usages(Text("core help --group fixture")).Count;
            CollectionAssert.IsEmpty(Usages(operations));
            StringAssert.EndsWith("\nlisted 0 of " + total + " from offset 1000", operations);
        }

        [Test]
        public void ContextPrintsTheSecondPackageAloneWithTheTotal() {
            var whole = Packages(Text("core context"));
            Assert.GreaterOrEqual(whole.Count, 2);
            var text = Text("core context --offset 1 --limit 1");
            CollectionAssert.AreEqual(new[] { whole[1] }, Packages(text));
            StringAssert.EndsWith("\nlisted 1 of " + whole.Count + " from offset 1", text);
        }

        [Test]
        public void ContextPastTheEndPrintsNoPackageAndStillTheTotal() {
            var total = Packages(Text("core context")).Count;
            var text = Text("core context --offset 1000");
            StringAssert.StartsWith("succeeded: ", text);
            CollectionAssert.IsEmpty(Packages(text));
            StringAssert.EndsWith("\nlisted 0 of " + total + " from offset 1000", text);
        }

        private static List<string> Usages(string text) {
            return Lines(text).Where(line => line.StartsWith("  fixture ")).ToList();
        }

        private static List<string> Packages(string text) {
            return Lines(text).Skip(1).Where(line => line.Contains(", context ") || line.StartsWith("group "))
                .ToList();
        }

        private static void DisposeEveryLiveContext() {
            foreach (var context in new List<ObservationContext>(ObservationContexts.All)) {
                context.Dispose();
            }
        }
    }
}
