// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.Build;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsBuildStepSourceTests {
        private static readonly string[] ReportBuildInterfaceNames = {
            nameof(IPreprocessBuildWithReport), nameof(IPostprocessBuildWithReport)
        };

        [Test]
        public void TheBuildStepImplementsBothContextBuildInterfaces() {
            var editorTypes = typeof(SettingsConfigObjects).Assembly.GetTypes();

            var steps = editorTypes.Where(type =>
                typeof(IPreprocessBuildWithContext).IsAssignableFrom(type) &&
                typeof(IPostprocessBuildWithContext).IsAssignableFrom(type)).ToArray();

            Assert.IsNotEmpty(steps, "Core's editor assembly has no build step on both context build interfaces.");
        }

        [Test]
        public void NoCoreTypeImplementsAReportBuildInterface() {
            var reportSteps = TypeCache.GetTypesDerivedFrom<IPreprocessBuildWithReport>()
                .Concat(TypeCache.GetTypesDerivedFrom<IPostprocessBuildWithReport>())
                .Where(type => type.Assembly.GetName().Name.StartsWith("Spellbound.Core", StringComparison.Ordinal))
                .Select(type => type.FullName)
                .ToArray();

            Assert.IsEmpty(reportSteps, "A Core type still implements a report build interface.");
        }

        [Test]
        public void CoreSourceOutsideItsTestsNamesNoReportBuildInterface() {
            var package = UnityEditor.PackageManager.PackageInfo
                .FindForAssembly(typeof(SettingsConfigObjects).Assembly);
            var packageFolder = Path.GetFullPath(package.resolvedPath);
            var testsFolder = Path.Combine(packageFolder, "Tests") + Path.DirectorySeparatorChar;

            var naming = Directory.GetFiles(packageFolder, "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.StartsWith(testsFolder, StringComparison.OrdinalIgnoreCase))
                .Where(path => ReportBuildInterfaceNames.Any(File.ReadAllText(path).Contains))
                .ToArray();

            Assert.IsEmpty(naming, "Core's source still names a report build interface.");
        }
    }
}
