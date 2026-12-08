// Copyright (c) Spellbound Studios. All rights reserved.

using System.IO;
using NUnit.Framework;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;

namespace Spellbound.Core.Editor.Tests {
    public class ContextInstallerTests {
        private const string Version = "2.0.0";

        private static readonly OperationCatalog Catalog = new OperationCatalog(() => new[] {
            typeof(OperationHost).Assembly, typeof(CoreEditorOperations).Assembly
        });

        private string _root;

        [SetUp]
        public void SetUp() {
            _root = Path.Combine(Path.GetTempPath(), "spellbound-context-" + Path.GetRandomFileName());
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_root)) {
                Directory.Delete(_root, true);
            }
        }

        [Test]
        public void SkillWritesTheSkillFileUnderTheClaudeSkillsFolder() {
            var path = ContextInstaller.Install(ContextInstallTarget.Skill, _root, Catalog, Version, out var created);
            Assert.IsTrue(created);
            Assert.AreEqual(Path.Combine(_root, ".claude", "skills", "spellbound", "SKILL.md"), path);
            var text = File.ReadAllText(path);
            StringAssert.StartsWith("---\nname: spellbound\n", text);
            StringAssert.Contains("unity command --query spellbound", text);
            StringAssert.DoesNotContain("spellbound_run", text);
        }

        [Test]
        public void AgentsCreatesTheFileWithOneBlock() {
            var path = ContextInstaller.Install(ContextInstallTarget.Agents, _root, Catalog, Version, out var created);
            Assert.IsTrue(created);
            Assert.AreEqual(Path.Combine(_root, "AGENTS.md"), path);
            var text = File.ReadAllText(path);
            var hash = GeneratedBlock.StoredHash(text, ContextInstaller.BlockName);
            StringAssert.StartsWith("<!-- spellbound:context " + hash + " core-context " + Version + " -->\n", text);
            Assert.AreEqual(GeneratedBlock.Hash(GeneratedBlock.Body(text, ContextInstaller.BlockName)),
                GeneratedBlock.StoredHash(text, ContextInstaller.BlockName));
        }

        [Test]
        public void ARerunReplacesOnlyTheBlockAndKeepsTheNotesAroundIt() {
            var path = Path.Combine(_root, "CLAUDE.md");
            var earlier = GeneratedBlock.Render(ContextInstaller.BlockName, "an earlier stub");
            File.WriteAllText(path, "# My notes\n\nkeep this\n\n" + earlier + "\n\nand this\n");
            ContextInstaller.Install(ContextInstallTarget.Claude, _root, Catalog, Version, out var created);
            Assert.IsFalse(created);
            var text = File.ReadAllText(path);
            StringAssert.StartsWith("# My notes\n\nkeep this\n\n<!-- spellbound:context ", text);
            StringAssert.EndsWith("<!-- /spellbound:context -->\n\nand this\n", text);
            StringAssert.DoesNotContain("an earlier stub", text);
            StringAssert.Contains(" core-context " + Version + " -->\n", text);
            Assert.AreEqual(GeneratedBlock.Hash(GeneratedBlock.Body(text, ContextInstaller.BlockName)),
                GeneratedBlock.StoredHash(text, ContextInstaller.BlockName));
        }

        [Test]
        public void TheStubNamesNoPipelineSpelling() {
            StringAssert.DoesNotContain("spellbound_run", AgentContextStub.Body(Catalog));
            StringAssert.DoesNotContain("spellbound run", AgentContextStub.Body(Catalog));
        }
    }
}
