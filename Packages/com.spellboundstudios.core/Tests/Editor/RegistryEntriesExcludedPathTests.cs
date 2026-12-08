// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class RegistryEntriesExcludedPathTests {
        private AuthoringTestFolder _folder;
        private RegistryTestDefinition _listed;
        private RegistryTestDefinition _excluded;
        private RegistryTestEntries _entries;

        [SetUp]
        public void SaveAnEntriesAssetExcludingOneDefinition() {
            _folder = new AuthoringTestFolder();
            _listed = RegistryTestAssets.Save(RegistryTestAssets.Definition(81u, "Delta"), _folder.Path);
            _excluded = RegistryTestAssets.Save(RegistryTestAssets.Definition(82u, "Shoal"), _folder.Path);
            _entries = RegistryTestAssets.Entries(_listed);
            RegistryTestAssets.Exclude(_entries, _excluded);
            _entries.name = "PathExcludingEntries";
            RegistryTestAssets.Save(_entries, _folder.Path);
        }

        [TearDown]
        public void DeleteTheAssets() {
            _folder.Dispose();
        }

        [Test]
        public void ExcludedListsTheAssetPathOfEachExcludedDefinition() {
            CollectionAssert.AreEqual(new[] { AssetDatabase.GetAssetPath(_excluded) },
                _entries.Excluded.Select(excluded => excluded.ToString()));
        }

        [Test]
        public void AnExcludedDefinitionIsNoDependencyOfTheEntriesAsset() {
            var dependencies = EditorUtility.CollectDependencies(new Object[] { _entries });

            CollectionAssert.Contains(dependencies, _listed);
            CollectionAssert.DoesNotContain(dependencies, _excluded);
        }
    }
}
