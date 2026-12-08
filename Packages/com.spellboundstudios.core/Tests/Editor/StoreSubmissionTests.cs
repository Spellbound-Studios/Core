// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Hashing;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class StoreSubmissionTests {
        private const string EditorTestsAssemblyName = "Spellbound.Core.Editor.Tests";
        private const string PlayModeTestsAssemblyName = "Spellbound.Core.Tests";

        [Test]
        public void EveryMenuItemOfThePackageSitsUnderToolsOrWindow() {
            var packageAssemblies = PackageAssemblyNames();
            var menuPaths = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .Where(method => packageAssemblies.Contains(method.DeclaringType.Assembly.GetName().Name))
                .SelectMany(method => method.GetCustomAttributes<MenuItem>())
                .Select(attribute => attribute.menuItem)
                .ToArray();
            var misplaced = menuPaths
                .Where(path => !path.StartsWith("Tools/", StringComparison.Ordinal)
                               && !path.StartsWith("Window/", StringComparison.Ordinal))
                .ToArray();
            CollectionAssert.IsNotEmpty(menuPaths);
            CollectionAssert.IsEmpty(misplaced, string.Join(", ", misplaced));
        }

        [Test]
        public void TheEditModeTestsTakeTheLayoutNameForEditorTests() {
            AssertTestAssemblyFolderHolds(Path.Combine("Tests", "Editor"), EditorTestsAssemblyName);
        }

        [Test]
        public void ThePlayModeTestsTakeTheLayoutNameForTests() {
            AssertTestAssemblyFolderHolds(Path.Combine("Tests", "Runtime"), PlayModeTestsAssemblyName);
        }

        [Test]
        public void ThePackageManifestHoldsEveryFieldTheStoreRequires() {
            var manifest = Manifest();
            Assert.IsNotEmpty(manifest.name, "name");
            Assert.IsNotEmpty(manifest.displayName, "displayName");
            Assert.IsNotEmpty(manifest.version, "version");
            Assert.IsNotEmpty(manifest.unity, "unity");
            Assert.IsNotEmpty(manifest.unityRelease, "unityRelease");
            Assert.IsNotNull(manifest.author, "author");
            Assert.IsNotEmpty(manifest.author.name, "author");
            Assert.IsNotEmpty(manifest.description, "description");
        }

        [Test]
        public void ThePackageFolderTakesThePackageName() {
            var manifest = Manifest();
            Assert.AreEqual(manifest.name, Path.GetFileName(PackageFolder()));
        }

        private static void AssertTestAssemblyFolderHolds(string relativeFolder, string assemblyName) {
            var definitions = Directory.GetFiles(Path.Combine(PackageFolder(), relativeFolder), "*.asmdef",
                SearchOption.TopDirectoryOnly);
            Assert.AreEqual(1, definitions.Length,
                relativeFolder + " holds " + definitions.Length + " assembly definitions.");
            var definition = JsonUtility.FromJson<AssemblyDefinitionFile>(File.ReadAllText(definitions[0]));
            Assert.AreEqual(assemblyName, definition.name);
            Assert.AreEqual(assemblyName + ".asmdef", Path.GetFileName(definitions[0]));
        }

        private static PackageManifest Manifest() {
            var text = File.ReadAllText(Path.Combine(PackageFolder(), "package.json"));
            return JsonUtility.FromJson<PackageManifest>(text);
        }

        private static string PackageFolder() {
            var package = PackageInfo.FindForAssembly(typeof(StableHash).Assembly);
            Assert.IsNotNull(package, "Core's runtime assembly belongs to no package.");
            return package.resolvedPath.TrimEnd('/', '\\');
        }

        private static string[] PackageAssemblyNames() {
            var package = PackageInfo.FindForAssembly(typeof(StableHash).Assembly);
            var prefix = package.assetPath + "/";
            return CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(assembly => assembly.sourceFiles.Any(file => file.StartsWith(prefix, StringComparison.Ordinal)))
                .Select(assembly => assembly.name)
                .ToArray();
        }

        [Serializable]
        private sealed class PackageManifest {
            public string name = string.Empty;
            public string displayName = string.Empty;
            public string version = string.Empty;
            public string unity = string.Empty;
            public string unityRelease = string.Empty;
            public string description = string.Empty;
            public PackageAuthor author;
        }

        [Serializable]
        private sealed class PackageAuthor {
            public string name = string.Empty;
        }

        [Serializable]
        private sealed class AssemblyDefinitionFile {
            public string name = string.Empty;
        }
    }
}
