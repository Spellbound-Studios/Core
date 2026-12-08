// Copyright (c) Spellbound Studios. All rights reserved.

using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Editor.Tests.OperationFixture.Second;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class AgentContextStubTests {
        private static readonly Assembly Fixture = typeof(FixtureOperations).Assembly;
        private static readonly Assembly SecondFixture = typeof(SecondFixtureOperations).Assembly;
        private static readonly Assembly Core = typeof(OperationHost).Assembly;
        private static readonly Assembly CoreEditor = typeof(CoreEditorOperations).Assembly;

        private static readonly ContextInstallTarget[] Targets = {
            ContextInstallTarget.Agents, ContextInstallTarget.Claude, ContextInstallTarget.Skill
        };

        private string _root;
        private OperationCatalog _catalog;

        [SetUp]
        public void SetUp() {
            _root = Path.Combine(Path.GetTempPath(), "spellbound-context-stub-" + Path.GetRandomFileName());
            Directory.CreateDirectory(_root);
            _catalog = new OperationCatalog(() => new[] { Fixture, Core, CoreEditor });
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_root)) {
                Directory.Delete(_root, true);
            }
        }

        [Test]
        public void AnOperationAddedToAListedFixtureGroupAppearsInTheStub() {
            var before = ListedFixtureCatalog(Fixture);
            var after = ListedFixtureCatalog(Fixture, SecondFixture);
            StringAssert.Contains("`fixture echo --text <text>`", AgentContextStub.Body(before));
            StringAssert.DoesNotContain("`fixture second-echo", AgentContextStub.Body(before));
            StringAssert.Contains("`fixture second-echo --text <text>`", AgentContextStub.Body(after));
        }

        [Test]
        public void AnUnlistedGroupStaysOutOfTheStub() {
            var catalog = new OperationCatalog(() => new[] { Fixture, Core });
            Assert.IsFalse(catalog.Group("fixture").Listed);
            var body = AgentContextStub.Body(catalog);
            StringAssert.DoesNotContain("`fixture ", body);
            StringAssert.Contains("`core help", body);
        }

        [Test]
        public void TheStubTypeHoldsNoHandWrittenText() {
            var constants = typeof(AgentContextStub)
                .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue());
            Assert.IsNull(typeof(AgentContextStub).GetField("Body"));

            foreach (var constant in constants) {
                StringAssert.DoesNotContain("core ", constant);
            }
        }

        [Test]
        public void EveryCoreCommandTheStubNamesExists() {
            var catalog = new OperationCatalog(() => new[] { Core, CoreEditor });
            ContextInstaller.Install(ContextInstallTarget.Agents, _root, catalog, "1.0.0", out _);
            var text = File.ReadAllText(Path.Combine(_root, ContextInstaller.AgentsFileName));
            var named = Regex.Matches(text, @"(?<![\w.-])core ([a-z][a-z-]*)").Cast<Match>()
                .Select(match => match.Groups[1].Value).Distinct().ToList();
            CollectionAssert.IsNotEmpty(named);
            CollectionAssert.IsSubsetOf(new[] { "help", "context", "validate", "preview", "revise" }, named);

            foreach (var name in named) {
                Assert.IsNotNull(catalog.Describe("core", name), "the stub names core " + name);
            }
        }

        [Test]
        public void TheFirstLineCarriesTheInstalledCoreVersionAndTheHashOfTheBody() {
            var version = PackageJsonVersion();
            Assert.AreEqual(version, ContextInstaller.InstalledCoreVersion());

            foreach (var target in Targets) {
                ContextInstaller.Install(target, _root, _catalog, ContextInstaller.InstalledCoreVersion(), out _);
                var text = File.ReadAllText(ContextInstaller.PathFor(target, _root)).Replace("\r\n", "\n");
                var lines = text.Split('\n');
                var stampIndex = target == ContextInstallTarget.Skill ? FrontmatterEnd(lines) + 1 : 0;
                var body = GeneratedBlock.Body(text, ContextInstaller.BlockName);
                var stamp = "<!-- spellbound:context " + GeneratedBlock.Hash(body) + " core-context " + version
                            + " -->";
                Assert.AreEqual(stamp, lines[stampIndex], target.ToString());
            }
        }

        [Test]
        public void TheSkillFileKeepsItsFrontmatterOnTheFirstLine() {
            ContextInstaller.Install(ContextInstallTarget.Skill, _root, _catalog, "1.0.0", out _);
            var text = File.ReadAllText(ContextInstaller.PathFor(ContextInstallTarget.Skill, _root));
            StringAssert.StartsWith("---\nname: spellbound\n", text);
        }

        [Test]
        public void AStubStampedWithAnOlderVersionIsNamedOutOfDateWithItsInstallLine() {
            foreach (var target in Targets) {
                ContextInstaller.Install(target, _root, _catalog, "1.0.0", out _);
            }

            var report = string.Join("\n", ContextInstaller.Review(_root, _catalog, "2.0.0"));

            foreach (var target in Targets) {
                var name = ContextInstaller.RelativePath(target).Replace('\\', '/');
                StringAssert.Contains(name + ": out of date", report);
                StringAssert.Contains("Run: core context-install --target " + target, report);
            }

            StringAssert.Contains("stamped core 1.0.0, installed 2.0.0", report);
        }

        [Test]
        public void AStubWhoseBodyWasEditedIsNamedOutOfDate() {
            foreach (var target in Targets) {
                ContextInstaller.Install(target, _root, _catalog, "2.0.0", out _);
                var path = ContextInstaller.PathFor(target, _root);
                File.WriteAllText(path, File.ReadAllText(path).Replace("Unity CLI", "Unity command line tool"));
            }

            var report = string.Join("\n", ContextInstaller.Review(_root, _catalog, "2.0.0"));

            foreach (var target in Targets) {
                StringAssert.Contains(ContextInstaller.RelativePath(target).Replace('\\', '/')
                                      + ": out of date, its text was edited; Run: core context-install --target "
                                      + target, report);
            }
        }

        [Test]
        public void StubsThatMatchTheInstalledCoreAreNotOutOfDate() {
            foreach (var target in Targets) {
                ContextInstaller.Install(target, _root, _catalog, "2.0.0", out _);
            }

            var report = ContextInstaller.Review(_root, _catalog, "2.0.0");
            Assert.AreEqual(3, report.Count);

            foreach (var line in report) {
                StringAssert.DoesNotContain("out of date", line);
                StringAssert.EndsWith(": current", line);
            }
        }

        [Test]
        public void TheContextOperationReportsTheProjectStubs() {
            var host = new OperationHost(_catalog, () => ScriptableObject.CreateInstance<OperationSettings>());
            var text = host.Run("core context", OperationCaller.Development(), ObservationContext.Discard).Result.Text;
            StringAssert.StartsWith("succeeded: ", text);

            foreach (var line in ContextInstaller.Review(ContextInstaller.ProjectRoot(), _catalog,
                         ContextInstaller.InstalledCoreVersion())) {
                StringAssert.Contains(line, text);
            }

            StringAssert.Contains("\nAgent instructions", text);
        }

        [Test]
        public void AStampedStubIsCurrentUnderItsVersionAndNotUnderAnother() {
            foreach (var target in Targets) {
                var path = ContextInstaller.Install(target, _root, _catalog, "2.0.0", out _);
                var text = File.ReadAllText(path);
                Assert.IsTrue(GeneratedBlock.IsCurrent(text, ContextInstaller.BlockName, "2.0.0"), target.ToString());
                Assert.IsFalse(GeneratedBlock.IsCurrent(text, ContextInstaller.BlockName, "2.0.1"), target.ToString());
                Assert.IsFalse(GeneratedBlock.IsCurrent(text, ContextInstaller.BlockName), target.ToString());
            }
        }

        [Test]
        public void AStubStampedBeforeVersionStampsIsNamedAsStampedByAnEarlierCore() {
            var path = ContextInstaller.PathFor(ContextInstallTarget.Agents, _root);
            File.WriteAllText(path, GeneratedBlock.Replace(string.Empty, ContextInstaller.BlockName,
                AgentContextStub.BlockBody(_catalog)));

            var report = string.Join("\n", ContextInstaller.Review(_root, _catalog, "2.0.0"));

            Assert.AreEqual("AGENTS.md: out of date, stamped by an earlier Core, installed 2.0.0; Run: core"
                            + " context-install --target Agents", report);
        }

        [Test]
        public void WithNoInstalledCoreVersionTheReportSaysTheVersionIsUnknown() {
            ContextInstaller.Install(ContextInstallTarget.Agents, _root, _catalog, "2.0.0", out _);

            var report = ContextInstaller.Review(_root, _catalog, null);

            Assert.AreEqual(new[] { "AGENTS.md: not checked, the installed Core version is unknown" }, report);
        }

        [Test]
        public void APackageFolderGivesTheVersionInItsPackageJson() {
            File.WriteAllText(Path.Combine(_root, "package.json"),
                "{\n  \"name\": \"com.spellboundstudios.core\",\n  \"version\": \"9.8.7\"\n}\n");

            Assert.AreEqual("9.8.7", ContextInstaller.VersionInPackageFolder(_root));
        }

        [Test]
        public void AFolderWithNoReadablePackageJsonGivesNoVersionAndNeverThrows() {
            Assert.IsNull(ContextInstaller.VersionInPackageFolder(null));
            Assert.IsNull(ContextInstaller.VersionInPackageFolder(string.Empty));
            Assert.IsNull(ContextInstaller.VersionInPackageFolder(_root));
            Assert.IsNull(ContextInstaller.VersionInPackageFolder(Path.Combine(_root, "missing")));
            Assert.IsNull(ContextInstaller.VersionInPackageFolder("a\0b"));
            File.WriteAllText(Path.Combine(_root, "package.json"), "{ \"name\": \"com.spellboundstudios.core\" }");
            Assert.IsNull(ContextInstaller.VersionInPackageFolder(_root));
            Directory.CreateDirectory(Path.Combine(_root, "folder", "package.json"));
            Assert.IsNull(ContextInstaller.VersionInPackageFolder(Path.Combine(_root, "folder")));
        }

        [Test]
        public void WithNoStubTheReportRecommendsTheSkillFile() {
            Assert.AreEqual("Agent instructions: none written by Core; Run: core context-install --target Skill",
                ContextInstaller.Report(_root, _catalog, "2.0.0"));
        }

        [Test]
        public void TheFirstRuleSendsTheAgentToTheContextReport() {
            StringAssert.Contains("Rules:\n\n1. Run `core context` first; it names any of these instructions that"
                                  + " are out of date and the line that rewrites them.\n2. ",
                AgentContextStub.Body(_catalog));
        }

        [Test]
        public void TheContextOperationSaysItNamesOutOfDateInstructions() {
            StringAssert.Contains("it names any agent instructions Core wrote that are out of date and the line that"
                                  + " rewrites them", _catalog.Describe("core", "context").Summary);
        }

        [Test]
        public void TheContextOperationForOnePackageEndsWithTheReport() {
            var host = new OperationHost(_catalog, () => ScriptableObject.CreateInstance<OperationSettings>());
            var text = host.Run("core context --package core", OperationCaller.Development(),
                ObservationContext.Discard).Result.Text;
            StringAssert.StartsWith("succeeded: ", text);
            StringAssert.EndsWith(ContextInstaller.Report(ContextInstaller.ProjectRoot(), _catalog,
                ContextInstaller.InstalledCoreVersion()), text);
        }

        [Test]
        public void ASkillFileWithNoStampNamedSpellboundIsNamedAsAnEarlierCoresStub() {
            var path = ContextInstaller.PathFor(ContextInstallTarget.Skill, _root);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path,
                "---\nname: spellbound\ndescription: Spellbound packages here.\n---\n# Spellbound\n");

            Assert.AreEqual(new[] {
                ".claude/skills/spellbound/SKILL.md: out of date, stamped by an earlier Core, installed 2.0.0; Run:"
                + " core context-install --target Skill"
            }, ContextInstaller.Review(_root, _catalog, "2.0.0"));
        }

        [Test]
        public void ASkillFileWithNoStampNamedForAnotherSkillIsNotNamed() {
            var path = ContextInstaller.PathFor(ContextInstallTarget.Skill, _root);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "---\nname: another\n---\nname: spellbound\n");

            Assert.IsEmpty(ContextInstaller.Review(_root, _catalog, "2.0.0"));
        }

        [Test]
        public void InstallingWithNoCoreVersionRefusesAndWritesNothing() {
            var exception = Assert.Throws<OperationException>(() =>
                ContextInstaller.Install(ContextInstallTarget.Agents, _root, _catalog, null, out _));

            Assert.AreEqual("the installed Core version is unknown: no package.json beside Core's assembly definition",
                exception.Message);
            Assert.IsFalse(File.Exists(ContextInstaller.PathFor(ContextInstallTarget.Agents, _root)));
        }

        private static OperationCatalog ListedFixtureCatalog(params Assembly[] assemblies) {
            var catalog = new OperationCatalog(() => assemblies);
            catalog.Group("fixture").Listed = true;
            return catalog;
        }

        private static int FrontmatterEnd(string[] lines) {
            for (var index = 1; index < lines.Length; index++) {
                if (lines[index] == "---") {
                    return index;
                }
            }

            return -1;
        }

        private static string PackageJsonVersion() {
            var package = PackageInfo.FindForAssembly(typeof(AgentContextStub).Assembly);
            var manifest = File.ReadAllText(Path.Combine(package.resolvedPath, "package.json"));
            return Regex.Match(manifest, "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        }
    }
}
