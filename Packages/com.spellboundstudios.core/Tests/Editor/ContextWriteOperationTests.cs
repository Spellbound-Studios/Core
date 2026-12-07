// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class ContextWriteOperationTests {
        private static readonly Assembly Fixture = typeof(FixtureOperations).Assembly;
        private static readonly Assembly Core = typeof(OperationHost).Assembly;
        private static readonly Assembly CoreEditor = typeof(CoreEditorOperations).Assembly;

        private OperationHost _host;
        private string _folder;
        private string _path;

        [SetUp]
        public void SetUp() {
            _host = new OperationHost(new OperationCatalog(() => new[] { Fixture, Core, CoreEditor }),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            _folder = Path.Combine(Path.GetTempPath(), "spellbound-context-write-" + Guid.NewGuid().ToString("N"));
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
        public void ContextWriteUnderDryRunLeavesCoresFileUnchanged() {
            var core = InstalledPackages.Find("com.spellboundstudios.core");
            var path = AgentContextFile.PathFor(core.Path);
            var before = File.ReadAllBytes(path);

            var text = Text("core context-write --package core --dry-run");

            StringAssert.StartsWith("previewed: ", text);
            StringAssert.Contains(AgentContextFile.FileName, text);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
        }

        [Test]
        public void ContextWriteForAPackageWithoutTheFileFails() {
            var previous = InstalledPackages.Source;

            try {
                InstalledPackages.Source = () => new List<InstalledPackageDescription> {
                    new InstalledPackageDescription("com.example.bare", "Bare", "1.0.0", _folder)
                };
                var text = Text("core context-write --package com.example.bare");
                StringAssert.StartsWith("failed: no " + AgentContextFile.FileName + " at " + _path, text);
                Assert.IsFalse(File.Exists(_path));
            }
            finally {
                InstalledPackages.Source = previous;
            }
        }

        [Test]
        public void ContextWriteOverAFileThatIsNotUtf8Fails() {
            var previous = InstalledPackages.Source;
            var original = new byte[] { 0x23, 0x20, 0xFF, 0xFE, 0x0D, 0x0A };
            File.WriteAllBytes(_path, original);

            try {
                InstalledPackages.Source = () => new List<InstalledPackageDescription> {
                    new InstalledPackageDescription("com.example.bare", "Bare", "1.0.0", _folder)
                };
                var text = Text("core context-write --package com.example.bare");
                StringAssert.StartsWith("failed: ", text);
                StringAssert.Contains(_path, text);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(_path));
            }
            finally {
                InstalledPackages.Source = previous;
            }
        }

        [Test]
        public void ContextWriteForAnUnknownNameFails() {
            Assert.AreEqual("failed: no group or package 'nowhere'\nRun: core context",
                Text("core context-write --package nowhere"));
        }

        [Test]
        public void ContextWriteNeedsADeveloper() {
            var result = _host.Run("core context-write --package core --dry-run", new OperationCaller("player"),
                ObservationContext.Discard).Result;
            Assert.AreEqual(OperationStatus.Refused, result.Status);
        }

        private string Text(string line) {
            return _host.Run(line, OperationCaller.Development(), ObservationContext.Discard).Result.Text;
        }
    }
}
