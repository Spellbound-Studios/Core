// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Registries.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class RegistryDefinitionsSearchTests {
        private const string SamplesFolder = "Assets/Samples";

        private AuthoringTestFolder _folder;
        private bool _samplesFolderMade;
        private string _sampleFolder;
        private string _packageFolder;
        private RegistryTestDefinition _inAssets;
        private RegistryTestDefinition _inSample;
        private RegistryTestDefinition _inPackage;

        [SetUp]
        public void SaveADefinitionUnderAssetsInASampleAndInAPackage() {
            _folder = new AuthoringTestFolder();
            _inAssets = RegistryTestAssets.Save(RegistryTestAssets.Definition(61u, "Steppe"), _folder.Path);

            if (!AssetDatabase.IsValidFolder(SamplesFolder)) {
                AssetDatabase.CreateFolder("Assets", "Samples");
                _samplesFolderMade = true;
            }

            _sampleFolder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(SamplesFolder, FolderName()));
            _inSample = RegistryTestAssets.Save(RegistryTestAssets.Definition(62u, "Tundra"), _sampleFolder);
            var package = PackageInfo.FindForAssembly(typeof(RegistryDefinitions).Assembly);
            _packageFolder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(package.assetPath, FolderName()));
            _inPackage = RegistryTestAssets.Save(RegistryTestAssets.Definition(63u, "Mesa"), _packageFolder);
        }

        [TearDown]
        public void DeleteTheSavedDefinitions() {
            AssetDatabase.DeleteAsset(_packageFolder);
            AssetDatabase.DeleteAsset(_sampleFolder);

            if (_samplesFolderMade) {
                AssetDatabase.DeleteAsset(SamplesFolder);
            }

            _folder.Dispose();
        }

        [Test]
        public void TheSearchFindsADefinitionUnderAssets() {
            CollectionAssert.Contains(RegistryDefinitions.FindDefinitions(typeof(RegistryTestDefinition)), _inAssets);
        }

        [Test]
        public void TheSearchLeavesOutDefinitionsInSamplesAndPackages() {
            var found = RegistryDefinitions.FindDefinitions(typeof(RegistryTestDefinition));

            CollectionAssert.DoesNotContain(found, _inSample, "The search took in a sample's definition.");
            CollectionAssert.DoesNotContain(found, _inPackage, "The search took in a package's definition.");
        }

        [Test]
        public void RefreshListsNoSampleOrPackageDefinition() {
            var entries = RegistryTestAssets.Entries();
            entries.name = "SearchedEntries";
            RegistryTestAssets.Save(entries, _folder.Path);
            var inspector = UnityEditor.Editor.CreateEditor(entries) as RegistryEntriesInspector;

            try {
                Assert.IsNotNull(inspector, "The entries asset is not drawn by the registry entries inspector.");
                inspector.Refresh();
            }
            finally {
                Object.DestroyImmediate(inspector);
            }

            CollectionAssert.AreEqual(new[] { _inAssets }, entries.Entries);
        }

        private static string FolderName() {
            return "RegistrySearch" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }
    }
}
