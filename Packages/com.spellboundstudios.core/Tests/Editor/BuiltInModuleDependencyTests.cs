// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Tooling;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class BuiltInModuleDependencyTests {
        private const string CorePackagePath = "Packages/com.spellboundstudios.core";
        private const string ModulePackagePrefix = "com.unity.modules.";
        private const string EngineAssemblyPrefix = "UnityEngine.";
        private const string ModuleAssemblySuffix = "Module";
        private const string EngineCoreAssembly = "UnityEngine.CoreModule";

        private static readonly Dictionary<string, string> PackageThatEnablesOptionalAssembly =
            new Dictionary<string, string>(StringComparer.Ordinal) {
                { "Spellbound.Core.Testing", "com.unity.test-framework" },
                { "Spellbound.Core.Pipeline", "com.unity.pipeline" }
            };

        [Test]
        public void ThePackageNamesExactlyTheBuiltInModulesItsShippedAssembliesReference() {
            var named = new SortedSet<string>(CorePackage().dependencies
                .Select(dependency => dependency.name)
                .Where(IsModulePackage), StringComparer.Ordinal);
            var referenced = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var shipped in ShippedAssemblyNames()) {
                var broughtByEnablingPackage = ModulesBroughtByEnablingPackage(shipped);
                foreach (var module in ModulesReferencedBy(shipped)) {
                    if (!broughtByEnablingPackage.Contains(module)) {
                        referenced.Add(module);
                    }
                }
            }

            var missing = referenced.Except(named).ToArray();
            var unused = named.Except(referenced).ToArray();
            Assert.IsTrue(missing.Length == 0 && unused.Length == 0,
                "package.json is missing " + string.Join(", ", missing) + " and names unused "
                + string.Join(", ", unused));
        }

        private static PackageInfo CorePackage() {
            var package = PackageInfo.FindForAssetPath(CorePackagePath);
            Assert.IsNotNull(package, CorePackagePath + " is not a registered package.");
            return package;
        }

        private static string[] ShippedAssemblyNames() {
            var core = CorePackage();
            var packagePrefix = core.assetPath + "/";
            var testsPrefix = core.assetPath + "/Tests/";
            var names = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Select(assembly => assembly.name)
                .Where(name => {
                    var path = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(name)
                        ?.Replace('\\', '/');
                    return path != null && path.StartsWith(packagePrefix, StringComparison.Ordinal)
                                        && !path.StartsWith(testsPrefix, StringComparison.Ordinal);
                })
                .ToArray();
            CollectionAssert.Contains(names, "Spellbound.Core");
            CollectionAssert.Contains(names, "Spellbound.Core.Editor");
            return names;
        }

        private static IEnumerable<string> ModulesReferencedBy(string assemblyName) {
            var loaded = AssemblyScanning.ScannableAssemblies()
                .SingleOrDefault(assembly => assembly.GetName().Name == assemblyName);
            Assert.IsNotNull(loaded, assemblyName + " is compiled but not loaded.");
            return loaded.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(IsEngineModuleAssembly)
                .Select(ModulePackageOf)
                .ToArray();
        }

        private static bool IsEngineModuleAssembly(string assemblyName) =>
            assemblyName.StartsWith(EngineAssemblyPrefix, StringComparison.Ordinal)
            && assemblyName.EndsWith(ModuleAssemblySuffix, StringComparison.Ordinal)
            && assemblyName != EngineCoreAssembly;

        private static string ModulePackageOf(string moduleAssemblyName) {
            var moduleName = moduleAssemblyName.Substring(EngineAssemblyPrefix.Length,
                moduleAssemblyName.Length - EngineAssemblyPrefix.Length - ModuleAssemblySuffix.Length);
            var packageName = ModulePackagePrefix + moduleName.ToLowerInvariant();
            var package = PackageInfo.FindForPackageName(packageName);
            Assert.IsTrue(package != null && package.source == PackageSource.BuiltIn,
                moduleAssemblyName + " belongs to no built-in module package named " + packageName + ".");
            return packageName;
        }

        private static HashSet<string> ModulesBroughtByEnablingPackage(string assemblyName) {
            var modules = new HashSet<string>(StringComparer.Ordinal);
            if (!PackageThatEnablesOptionalAssembly.TryGetValue(assemblyName, out var enablingPackageName)) {
                return modules;
            }

            var enablingPackage = PackageInfo.FindForPackageName(enablingPackageName);
            Assert.IsNotNull(enablingPackage,
                assemblyName + " is compiled but " + enablingPackageName + " is not registered.");
            var pending = new Stack<PackageInfo>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            pending.Push(enablingPackage);
            while (pending.Count > 0) {
                foreach (var dependency in pending.Pop().dependencies) {
                    if (!visited.Add(dependency.name)) {
                        continue;
                    }

                    if (IsModulePackage(dependency.name)) {
                        modules.Add(dependency.name);
                    }

                    var registered = PackageInfo.FindForPackageName(dependency.name);
                    if (registered != null) {
                        pending.Push(registered);
                    }
                }
            }

            return modules;
        }

        private static bool IsModulePackage(string packageName) =>
            packageName.StartsWith(ModulePackagePrefix, StringComparison.Ordinal);
    }
}
