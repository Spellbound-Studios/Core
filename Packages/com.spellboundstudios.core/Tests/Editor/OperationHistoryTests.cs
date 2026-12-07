// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Editor.Tests.OperationFixture;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationHistoryTests {
        private OperationHost _host;
        private OperationCaller _developer;

        [SetUp]
        public void SetUp() {
            _host = new OperationHost(new OperationCatalog(() => new[] {
                    typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly
                }),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            _developer = OperationCaller.Development();
        }

        [Test]
        public void TheHistoryKeepsEachLineAsItRanWithSubstitutionsApplied() {
            var placeholders = new Dictionary<string, string> { { "text", "two words" }, { "left", "5" } };

            _host.Run("fixture echo {text}", _developer, placeholders, ObservationContext.Discard);
            _host.Run("fixture add {left} 2", _developer, placeholders, ObservationContext.Discard);

            Assert.AreEqual("fixture echo \"two words\"", _host.History[0].Line);
            Assert.AreEqual("fixture add 5 2", _host.History[1].Line);
            Assert.AreEqual("succeeded: two words",
                _host.Run(_host.History[0].Line, _developer, ObservationContext.Discard).Result.Text);
        }

        [Test]
        public void TheHistoryIsWrittenToAFileAndReadsBackAsItRan() {
            var placeholders = new Dictionary<string, string> { { "text", "two words" }, { "left", "5" } };
            _host.Run("fixture echo {text}", _developer, placeholders, ObservationContext.Discard);
            _host.Run("fixture add {left} 2", _developer, placeholders, ObservationContext.Discard);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "OperationHistoryTests"));
            var path = Path.Combine(folder, "history.txt");

            try {
                Assert.AreEqual(2, _host.WriteHistory(path));
                CollectionAssert.AreEqual(new[] { "fixture echo \"two words\"", "fixture add 5 2" },
                    File.ReadAllLines(path));
            }
            finally {
                if (Directory.Exists(folder)) {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void TheConsoleWritesTheHistoryThroughHistoryWrite() {
            var placeholders = new Dictionary<string, string> { { "text", "two words" } };
            _host.Run("fixture echo {text}", _developer, placeholders, ObservationContext.Discard);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "OperationHistoryWrite"));
            var path = Path.Combine(folder, "history.txt").Replace(Path.DirectorySeparatorChar, '/');

            try {
                var result = _host.Run("core history-write --path \"" + path + "\"", _developer,
                    ObservationContext.Discard).Result;
                Assert.AreEqual("succeeded: wrote 1 lines to " + path, result.Text);
                CollectionAssert.AreEqual(new[] { "fixture echo \"two words\"" }, File.ReadAllLines(path));
            }
            finally {
                if (Directory.Exists(folder)) {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void HistoryWriteUnderDryRunWritesNothing() {
            _host.Run("fixture echo one", _developer, ObservationContext.Discard);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "OperationHistoryDryRun"));
            var path = Path.Combine(folder, "history.txt").Replace(Path.DirectorySeparatorChar, '/');

            var result = _host.Run("core history-write --path " + path + " --dry-run", _developer,
                ObservationContext.Discard).Result;

            Assert.AreEqual("previewed: would write 1 lines to " + path, result.Text);
            Assert.IsFalse(Directory.Exists(folder));
        }
    }
}
