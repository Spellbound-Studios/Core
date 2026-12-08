// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Registries.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spellbound.Core.Editor.Tests {
    public class RegistryEntriesRefreshTests {
        private AuthoringTestFolder _folder;
        private RegistryTestDefinition[] _definitions;
        private RegistryTestEntries _entries;

        [SetUp]
        public void SaveThreeDefinitionsAndAnEntriesAssetListingTwo() {
            _folder = new AuthoringTestFolder();
            _definitions = new[] {
                RegistryTestAssets.Save(RegistryTestAssets.Definition(31u, "Ridge"), _folder.Path),
                RegistryTestAssets.Save(RegistryTestAssets.Definition(32u, "Basin"), _folder.Path),
                RegistryTestAssets.Save(RegistryTestAssets.Definition(33u, "Delta"), _folder.Path)
            };
            _entries = RegistryTestAssets.Entries(_definitions[1], _definitions[0]);
            _entries.name = "RefreshedEntries";
            RegistryTestAssets.Save(_entries, _folder.Path);
        }

        [TearDown]
        public void DeleteTheSavedAssets() {
            _folder.Dispose();
        }

        [Test]
        public void RefreshListsEveryDefinitionOfTheEntryTypeInTheProject() {
            var inspector = UnityEditor.Editor.CreateEditor(_entries) as RegistryEntriesInspector;

            try {
                Assert.IsNotNull(inspector, "The entries asset is not drawn by the registry entries inspector.");
                inspector.Refresh();
            }
            finally {
                Object.DestroyImmediate(inspector);
            }

            CollectionAssert.AreEquivalent(_definitions, _entries.Entries);
            Assert.AreSame(_definitions[1], _entries.Entries[0], "Refresh reordered an entry already listed.");
            Assert.AreSame(_definitions[0], _entries.Entries[1], "Refresh reordered an entry already listed.");
        }

        [Test]
        public void TheInspectorOffersARefreshButton() {
            var inspector = UnityEditor.Editor.CreateEditor(_entries) as RegistryEntriesInspector;

            try {
                Assert.IsNotNull(inspector, "The entries asset is not drawn by the registry entries inspector.");
                var button = inspector.CreateInspectorGUI().Q<Button>();
                Assert.IsNotNull(button, "The inspector has no button.");
                Assert.AreEqual("Refresh", button.text);
            }
            finally {
                Object.DestroyImmediate(inspector);
            }
        }
    }
}
