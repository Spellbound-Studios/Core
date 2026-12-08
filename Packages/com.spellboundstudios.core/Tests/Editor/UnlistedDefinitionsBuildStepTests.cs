// Copyright (c) Spellbound Studios. All rights reserved.

using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Registries.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Spellbound.Core.Editor.Tests {
    public class UnlistedDefinitionsBuildStepTests {
        private static readonly string ConfigObjectKey = typeof(RegistryTestEntries).FullName;

        private AuthoringTestFolder _folder;
        private RegistryTestDefinition _unlisted;

        [SetUp]
        public void AssignAnEntriesAssetListingTwoOfThreeDefinitions() {
            _folder = new AuthoringTestFolder();
            var first = RegistryTestAssets.Save(RegistryTestAssets.Definition(41u, "Glacier"), _folder.Path);
            var second = RegistryTestAssets.Save(RegistryTestAssets.Definition(42u, "Canyon"), _folder.Path);
            _unlisted = RegistryTestAssets.Save(RegistryTestAssets.Definition(43u, "Lagoon"), _folder.Path);
            var entries = RegistryTestAssets.Entries(first, second);
            entries.name = "BuildEntries";
            RegistryTestAssets.Save(entries, _folder.Path);
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, entries, true);
        }

        [TearDown]
        public void RemoveTheAssignmentAndTheAssets() {
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            _folder.Dispose();
        }

        [Test]
        public void AnUnlistedDefinitionLogsOneWarningNamingItsPathAndTheBuildGoesOn() {
            var path = AssetDatabase.GetAssetPath(_unlisted);
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("'" + path + "'")));

            Assert.DoesNotThrow(() => new UnlistedDefinitionsBuildStep().OnPreprocessBuild(default));

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void OnlyTheUnlistedDefinitionIsFound() {
            CollectionAssert.AreEqual(new Object[] { _unlisted }, UnlistedDefinitionsBuildStep.UnlistedDefinitions());
        }
    }
}
