// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Hashing;
using Spellbound.Core.Window.Editor;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class StoreSubmissionTests {
        private const string EditorTestsAssemblyName = "Spellbound.Core.Editor.Tests";
        private const string PlayModeTestsAssemblyName = "Spellbound.Core.Tests";

        [Test]
        public void InstallationGuidesUseTheReleasedCoreBranch() {
            const string address = "https://github.com/Spellbound-Studios/Core.git?path=/Packages/" +
                                   "com.spellboundstudios.core#main";
            foreach (var guide in new[] { "README.md", "Documentation~/index.md" }) {
                var text = File.ReadAllText(Path.Combine(PackageFolder(), guide));
                Assert.That(text, Does.Contain(address), guide);
            }
        }

        [Test]
        public void OnlyOverviewOpensTheStudioWindowAndTheFolderHasNoAction() {
            const string overview = "Window/Spellbound/Overview";
            var commands = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .SelectMany(method => method.GetCustomAttributes<MenuItem>()
                    .Where(item => !item.validate)
                    .Select(item => (method.DeclaringType, item.menuItem)))
                .Where(command => command.DeclaringType == typeof(SpellboundWindow) ||
                                  command.menuItem == "Window/Spellbound" || command.menuItem == overview)
                .ToArray();
            Assert.That(commands, Is.EqualTo(new[] { (typeof(SpellboundWindow), overview) }));
        }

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
            var package = Package();
            var editorRange = EditorRange();
            Assert.IsNotEmpty(package.name, "name");
            Assert.IsNotEmpty(package.displayName, "displayName");
            Assert.IsNotEmpty(package.version, "version");
            Assert.IsNotEmpty(editorRange.unity, "unity");
            Assert.IsNotEmpty(editorRange.unityRelease, "unityRelease");
            Assert.IsNotNull(package.author, "author");
            Assert.IsNotEmpty(package.author.name, "author");
            Assert.IsNotEmpty(package.description, "description");
        }

        [Test]
        public void ThePackageFolderTakesThePackageName() {
            Assert.AreEqual(Package().name, Path.GetFileName(PackageFolder()));
        }

        private static void AssertTestAssemblyFolderHolds(string relativeFolder, string assemblyName) {
            var definitions = Directory.GetFiles(Path.Combine(PackageFolder(), relativeFolder), "*.asmdef",
                SearchOption.TopDirectoryOnly);
            Assert.AreEqual(1, definitions.Length,
                relativeFolder + " holds " + definitions.Length + " assembly definitions.");
            var definitionAssetPath = Package().assetPath + "/" + relativeFolder.Replace('\\', '/') + "/"
                                      + Path.GetFileName(definitions[0]);
            Assert.AreEqual(definitionAssetPath,
                CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assemblyName)?.Replace('\\', '/'));
            Assert.AreEqual(assemblyName + ".asmdef", Path.GetFileName(definitions[0]));
        }

        private static PackageEditorRange EditorRange() {
            var text = File.ReadAllText(Path.Combine(PackageFolder(), "package.json"));
            return JsonUtility.FromJson<PackageEditorRange>(text);
        }

        private static PackageInfo Package() {
            var package = PackageInfo.FindForAssembly(typeof(StableHash).Assembly);
            Assert.IsNotNull(package, "Core's runtime assembly belongs to no package.");
            return package;
        }

        private static string PackageFolder() {
            return Package().resolvedPath.TrimEnd('/', '\\');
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
        private sealed class PackageEditorRange {
            public string unity = string.Empty;
            public string unityRelease = string.Empty;
        }
    }
}
