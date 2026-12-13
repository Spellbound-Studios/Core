// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class CoreDependenciesTests {
        private const string CorePackagePath = "Packages/com.spellboundstudios.core";

        private static readonly string[] RemovedPackages = {
            "com.unity.entities", "com.unity.entities.graphics", "com.unity.mathematics"
        };

        private static readonly string[] PackagesOnlyTheTestsUse = {
            "com.unity.burst", "com.unity.collections"
        };

        private static readonly string[] RemovedAssemblies = {
            "Unity.Mathematics", "Unity.Entities", "Unity.Entities.Graphics"
        };

        [Test]
        public void CorePackageJsonListsNeitherEntitiesNorEntitiesGraphicsNorMathematics() {
            var listed = CorePackage().dependencies.Select(dependency => dependency.name).ToArray();
            foreach (var removed in RemovedPackages) {
                CollectionAssert.DoesNotContain(listed, removed);
            }
        }

        [Test]
        public void CorePackageJsonListsNeitherBurstNorCollections() {
            var listed = CorePackage().dependencies.Select(dependency => dependency.name).ToArray();
            foreach (var testsOnly in PackagesOnlyTheTestsUse) {
                CollectionAssert.DoesNotContain(listed, testsOnly);
            }
        }

        [Test]
        public void EveryUnityPackageCoreListsIsReferencedByAnAssemblyDefinitionOfCoreOutsideTheTests() {
            var testsFolder = Path.GetFullPath(Path.Combine(CorePackage().resolvedPath, "Tests"))
                              + Path.DirectorySeparatorChar;
            var referenced = new HashSet<string>(CoreAssemblyDefinitionPaths()
                .Where(path => !Path.GetFullPath(path).StartsWith(testsFolder, StringComparison.OrdinalIgnoreCase))
                .SelectMany(path => ReadAssemblyDefinition(path).references), StringComparer.Ordinal);
            var unityDependencies = CorePackage().dependencies
                .Select(dependency => dependency.name)
                .Where(name => name.StartsWith("com.unity.", StringComparison.Ordinal))
                .ToArray();

            foreach (var dependency in unityDependencies) {
                var assemblies = AssembliesOfPackage(dependency);
                Assert.IsTrue(assemblies.Any(referenced.Contains),
                    dependency + " is listed in package.json but no assembly definition of Core references any of "
                    + string.Join(", ", assemblies));
            }
        }

        [Test]
        public void DevProjectManifestListsNeitherEntitiesNorEntitiesGraphicsNorMathematics() {
            var direct = PackageInfo.GetAllRegisteredPackages()
                .Where(package => package.isDirectDependency)
                .Select(package => package.name)
                .ToArray();
            foreach (var removed in RemovedPackages) {
                CollectionAssert.DoesNotContain(direct, removed);
            }
        }

        [Test]
        public void NoAssemblyDefinitionOfCoreNamesMathematicsOrEntities() {
            foreach (var definition in CoreAssemblyDefinitions()) {
                foreach (var removed in RemovedAssemblies) {
                    CollectionAssert.DoesNotContain(definition.references, removed,
                        definition.name + " references " + removed);
                }
            }
        }

        private static PackageInfo CorePackage() {
            var package = PackageInfo.FindForAssetPath(CorePackagePath);
            Assert.IsNotNull(package, CorePackagePath + " is not a registered package.");
            return package;
        }

        private static AssemblyDefinitionFile[] CoreAssemblyDefinitions() =>
            CoreAssemblyDefinitionPaths().Select(ReadAssemblyDefinition).ToArray();

        private static string[] CoreAssemblyDefinitionPaths() {
            var paths = Directory.GetFiles(CorePackage().resolvedPath, "*.asmdef", SearchOption.AllDirectories);
            Assert.IsNotEmpty(paths);
            return paths;
        }

        private static AssemblyDefinitionFile ReadAssemblyDefinition(string path) =>
            JsonUtility.FromJson<AssemblyDefinitionFile>(File.ReadAllText(path));

        private static string[] AssembliesOfPackage(string packageName) {
            var prefix = "Packages/" + packageName + "/";
            return CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Select(assembly => assembly.name)
                .Where(name => {
                    var path = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(name);
                    return path != null && path.Replace('\\', '/').StartsWith(prefix, StringComparison.Ordinal);
                })
                .ToArray();
        }

        [Serializable]
        private sealed class AssemblyDefinitionFile {
            public string name = string.Empty;
            public string[] references = Array.Empty<string>();
        }
    }
}
