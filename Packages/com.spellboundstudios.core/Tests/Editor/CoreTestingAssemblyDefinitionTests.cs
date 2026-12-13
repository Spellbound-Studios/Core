// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class CoreTestingAssemblyDefinitionTests {
        private const string TestingAssemblyName = "Spellbound.Core.Testing";
        private const string TestFrameworkPackageName = "com.unity.test-framework";
        private const string IncludeTestsDefine = "UNITY_INCLUDE_TESTS";

        [Test]
        public void TheTestingAssemblyIsEditorOnly() {
            Assert.IsTrue((Compiled().flags & AssemblyFlags.EditorAssembly) == AssemblyFlags.EditorAssembly);
        }

        [Test]
        public void TheTestingAssemblyReferencesCoreAndTheEngineTestRunnerOnly() {
            CollectionAssert.AreEquivalent(new[] { "Spellbound.Core", "UnityEngine.TestRunner" },
                Definition().references);
        }

        [Test]
        public void TheTestingAssemblyExistsWhenTheTestFrameworkIsInstalled() {
            var definition = Definition();
            CollectionAssert.DoesNotContain(definition.defineConstraints, IncludeTestsDefine);
            Assert.AreEqual(1, definition.defineConstraints.Length);
            var constraint = definition.defineConstraints[0];
            var versionDefine = definition.versionDefines.SingleOrDefault(entry =>
                string.Equals(entry.name, TestFrameworkPackageName, StringComparison.Ordinal));
            Assert.IsNotNull(versionDefine,
                TestingAssemblyName + " has no versionDefines entry for " + TestFrameworkPackageName + ".");
            Assert.AreEqual(constraint, versionDefine.define);
            CollectionAssert.Contains(Compiled().defines, constraint);
        }

        private static Assembly Compiled() {
            var compiled = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .SingleOrDefault(assembly => assembly.name == TestingAssemblyName);
            Assert.IsNotNull(compiled, TestingAssemblyName + " is not compiled.");
            return compiled;
        }

        private static AssemblyDefinitionFile Definition() {
            var path = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(TestingAssemblyName);
            Assert.IsNotNull(path, TestingAssemblyName + " has no assembly definition.");
            return JsonUtility.FromJson<AssemblyDefinitionFile>(File.ReadAllText(path));
        }

        [Serializable]
        private sealed class AssemblyDefinitionFile {
            public string[] references = Array.Empty<string>();
            public string[] defineConstraints = Array.Empty<string>();
            public VersionDefine[] versionDefines = Array.Empty<VersionDefine>();
        }

        [Serializable]
        private sealed class VersionDefine {
            public string name = string.Empty;
            public string define = string.Empty;
        }
    }
}
