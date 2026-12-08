// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.BridgeDoorFixture;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class AgentContextWriteTests {
        private const string Above = "# Fixture\r\n\r\n## Purpose\r\n\r\nProse above the blocks, caf\u00e9.\r\n\r\n"
                                     + "## Front door\r\n\r\n`FixtureKit` keeps its trailing spaces.  \r\n\r\n";
        private const string Between = "\r\n\r\n\tProse between the blocks.\r\n\r\n";
        private const string Below = "\r\n\r\nProse below the blocks.\r\n\r\n## Rules\r\n\r\n- A rule.\r\n";
        private const string StaleOperations =
            "<!-- spellbound:operations 00000000 core-context 1 -->\r\nstale\r\n<!-- /spellbound:operations -->";
        private const string StaleDoors =
            "<!-- spellbound:doors 00000000 core-context 1 -->\r\nstale\r\n<!-- /spellbound:doors -->";

        private static readonly Assembly Fixture = typeof(FixtureOperations).Assembly;
        private static readonly Assembly Core = typeof(OperationHost).Assembly;
        private static readonly Assembly CoreEditor = typeof(CoreEditorOperations).Assembly;

        private OperationHost _host;
        private OperationGroupDescription _group;
        private IReadOnlyList<BridgeDoor> _doors;
        private string _folder;
        private string _path;

        [SetUp]
        public void SetUp() {
            _host = new OperationHost(new OperationCatalog(() => new[] { Fixture, Core, CoreEditor }),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            _group = _host.Catalog.Group("fixture");
            _doors = BridgeDoors.Find(new[] { typeof(CoreTestsKit).Assembly });
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-agent-context-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, AgentContextFile.FileName);
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_folder)) {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void WritingChangesOnlyTheTextBetweenTheMarkers() {
            File.WriteAllBytes(_path, Utf8(Above + StaleOperations + Between + StaleDoors + Below));

            Assert.IsTrue(CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false));

            var written = File.ReadAllBytes(_path);
            var text = Encoding.UTF8.GetString(written);
            Assert.IsTrue(GeneratedBlock.TryFind(text, AgentContextBlocks.OperationsBlock, out var operationsStart,
                out var operationsLength));
            Assert.IsTrue(GeneratedBlock.TryFind(text, AgentContextBlocks.DoorsBlock, out var doorsStart,
                out var doorsLength));
            CollectionAssert.AreEqual(Utf8(Above), Utf8(text.Substring(0, operationsStart)));
            var operationsEnd = operationsStart + operationsLength;
            CollectionAssert.AreEqual(Utf8(Between), Utf8(text.Substring(operationsEnd, doorsStart - operationsEnd)));
            CollectionAssert.AreEqual(Utf8(Below), Utf8(text.Substring(doorsStart + doorsLength)));
            Assert.IsTrue(GeneratedBlock.IsCurrent(text, AgentContextBlocks.OperationsBlock));
            Assert.IsTrue(GeneratedBlock.IsCurrent(text, AgentContextBlocks.DoorsBlock));
            Assert.AreEqual(AgentContextBlocks.Operations(_group, null),
                GeneratedBlock.Body(text, AgentContextBlocks.OperationsBlock));
        }

        [Test]
        public void WritingTwiceChangesNothingTheSecondTime() {
            File.WriteAllBytes(_path, Utf8(Above + StaleOperations + Between + StaleDoors + Below));
            CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false);
            var first = File.ReadAllBytes(_path);

            Assert.IsFalse(CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false));

            CollectionAssert.AreEqual(first, File.ReadAllBytes(_path));
        }

        [Test]
        public void AHandEditedBlockIsStaleUntilTheWriterRewritesIt() {
            File.WriteAllBytes(_path, Utf8(Above + StaleOperations + Between + StaleDoors + Below));
            CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false);
            var edited = File.ReadAllText(_path).Replace("- `fixture echo --text <text>`", "- `fixture echo`");
            File.WriteAllText(_path, edited);
            Assert.IsFalse(GeneratedBlock.IsCurrent(edited, AgentContextBlocks.OperationsBlock));

            Assert.IsTrue(CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false));

            var rewritten = File.ReadAllText(_path);
            Assert.IsTrue(GeneratedBlock.IsCurrent(rewritten, AgentContextBlocks.OperationsBlock));
            StringAssert.Contains("- `fixture echo --text <text>`",
                GeneratedBlock.Body(rewritten, AgentContextBlocks.OperationsBlock));
        }

        [Test]
        public void WritingKeepsTheByteOrderMark() {
            var preamble = new byte[] { 0xEF, 0xBB, 0xBF };
            var original = Utf8(Above + StaleOperations + Between + Below);
            var withMark = new byte[preamble.Length + original.Length];
            preamble.CopyTo(withMark, 0);
            original.CopyTo(withMark, preamble.Length);
            File.WriteAllBytes(_path, withMark);

            Assert.IsTrue(CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false));

            var written = File.ReadAllBytes(_path);
            CollectionAssert.AreEqual(preamble, new[] { written[0], written[1], written[2] });
            Assert.AreEqual((byte)'#', written[3]);
        }

        [Test]
        public void AFileThatIsNotUtf8IsRefusedAndLeftUnchanged() {
            var prose = Utf8(Above + StaleOperations + Between + Below);
            var original = new byte[prose.Length + 2];
            prose.CopyTo(original, 0);
            original[prose.Length] = 0xFF;
            original[prose.Length + 1] = 0xFE;
            File.WriteAllBytes(_path, original);

            var exception = Assert.Throws<OperationException>(
                () => CoreEditorOperations.RefreshFile(_path, _group, null, _doors, false));

            Assert.AreEqual(_path + " is not UTF-8", exception.Message);
            Assert.AreEqual("Save it as UTF-8 and run again.", exception.Hint);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(_path));
        }

        [Test]
        public void ADryRunReportsTheChangeAndWritesNothing() {
            var original = Utf8(Above + StaleOperations + Between + StaleDoors + Below);
            File.WriteAllBytes(_path, original);

            Assert.IsTrue(CoreEditorOperations.RefreshFile(_path, _group, null, _doors, true));

            CollectionAssert.AreEqual(original, File.ReadAllBytes(_path));
        }

        private static byte[] Utf8(string text) {
            return new UTF8Encoding(false).GetBytes(text);
        }
    }
}
