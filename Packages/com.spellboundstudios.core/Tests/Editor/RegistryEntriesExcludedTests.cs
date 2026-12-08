// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Registries.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class RegistryEntriesExcludedTests {
        private static readonly string ConfigObjectKey = typeof(RegistryTestEntries).FullName;

        private AuthoringTestFolder _folder;
        private RegistryTestDefinition _listed;
        private RegistryTestDefinition _unlisted;
        private RegistryTestDefinition _excluded;
        private RegistryTestEntries _entries;

        [SetUp]
        public void AssignAnEntriesAssetListingOneAndExcludingOneOfThreeDefinitions() {
            _folder = new AuthoringTestFolder();
            _listed = RegistryTestAssets.Save(RegistryTestAssets.Definition(71u, "Fjord"), _folder.Path);
            _unlisted = RegistryTestAssets.Save(RegistryTestAssets.Definition(72u, "Mire"), _folder.Path);
            _excluded = RegistryTestAssets.Save(RegistryTestAssets.Definition(73u, "Reef"), _folder.Path);
            _entries = RegistryTestAssets.Entries(_listed);
            RegistryTestAssets.Exclude(_entries, _excluded);
            _entries.name = "ExcludingEntries";
            RegistryTestAssets.Save(_entries, _folder.Path);
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, _entries, true);
        }

        [TearDown]
        public void RemoveTheAssignmentAndTheAssets() {
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            _folder.Dispose();
        }

        [Test]
        public void RefreshNeverAddsAnExcludedDefinition() {
            var inspector = UnityEditor.Editor.CreateEditor(_entries) as RegistryEntriesInspector;

            try {
                Assert.IsNotNull(inspector, "The entries asset is not drawn by the registry entries inspector.");
                inspector.Refresh();
            }
            finally {
                Object.DestroyImmediate(inspector);
            }

            CollectionAssert.AreEqual(new[] { _listed, _unlisted }, _entries.Entries);
        }

        [Test]
        public void TheBuildWarnsOfNoExcludedDefinition() {
            CollectionAssert.AreEqual(new Object[] { _unlisted }, UnlistedDefinitionsBuildStep.UnlistedDefinitions());
        }

        [Test]
        public void TheInspectorShowsTheExcludedList() {
            var inspector = UnityEditor.Editor.CreateEditor(_entries) as RegistryEntriesInspector;

            try {
                Assert.IsNotNull(inspector, "The entries asset is not drawn by the registry entries inspector.");
                var fields = inspector.CreateInspectorGUI().Query<PropertyField>().ToList();
                Assert.IsTrue(fields.Any(field => field.bindingPath == "excluded"),
                    "The inspector does not show the excluded list.");
            }
            finally {
                Object.DestroyImmediate(inspector);
            }
        }
    }
}
