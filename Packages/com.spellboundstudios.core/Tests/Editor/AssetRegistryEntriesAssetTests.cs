// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Spellbound.Core.Editor.Tests {
    public class AssetRegistryEntriesAssetTests {
        private static readonly string ConfigObjectKey = typeof(RegistryTestEntries).FullName;

        private readonly List<Object> _created = new();
        private SettingsLookupState _state;

        [SetUp]
        public void ForgetEveryAssignedSettingsAsset() {
            _state = new SettingsLookupState(true);
        }

        [TearDown]
        public void DestroyTheDefinitionsAndEntries() {
            foreach (var created in _created) {
                if (created != null)
                    Object.DestroyImmediate(created, true);
            }

            _created.Clear();
            _state.Dispose();
        }

        [Test]
        public void AnAssignedEntriesAssetResolvesEachOfItsThreeDefinitionsByIdAndByName() {
            var definitions = new[] { Make(11u, "Forest"), Make(12u, "Desert"), Make(13u, "Tundra") };
            var entries = Track(RegistryTestAssets.Entries(definitions));

            using (CoreKit.Settings.Override(entries)) {
                var registry = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>(
                    definition => definition.definitionName);

                Assert.AreEqual(3, registry.Count);

                foreach (var definition in definitions) {
                    Assert.AreSame(definition, registry.Get(definition.Id), definition.definitionName + " by id");
                    Assert.AreSame(definition, registry.Get(definition.definitionName),
                        definition.definitionName + " by name");
                }
            }
        }

        [Test]
        public void AnEntriesAssetAssignedInProjectSettingsFillsTheRegistry() {
            using var folder = new AuthoringTestFolder();
            var definitions = new[] { Make(21u, "Coast"), Make(22u, "Marsh"), Make(23u, "Steppe") };

            foreach (var definition in definitions)
                RegistryTestAssets.Save(definition, folder.Path);

            var entries = RegistryTestAssets.Entries(definitions);
            entries.name = "AssignedEntries";
            RegistryTestAssets.Save(entries, folder.Path);
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, entries, true);

            try {
                var registry = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>(
                    definition => definition.definitionName);

                foreach (var definition in definitions) {
                    Assert.AreSame(definition, registry.Get(definition.Id), definition.definitionName + " by id");
                    Assert.AreSame(definition, registry.Get(definition.definitionName),
                        definition.definitionName + " by name");
                }
            }
            finally {
                EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            }
        }

        [Test]
        public void WithNoEntriesAssetAssignedTheRegistryIsEmptyAndWarnsOnce() {
            var registry = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>(
                definition => definition.definitionName);
            LogAssert.Expect(LogType.Warning, new Regex("No RegistryTestEntries entries asset is assigned"));

            Assert.AreEqual(0, registry.Count);
            Assert.IsEmpty(registry.All);
            Assert.IsNull(registry.Get(new StableId(11)));
            Assert.IsNull(registry.Get("Forest"));

            registry.Reload();

            Assert.AreEqual(0, registry.Count);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnEntriesAssetArrivingAfterTheRegistryAnsweredEmptyFillsItWithoutAReload() {
            var registry = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>(
                definition => definition.definitionName);
            LogAssert.Expect(LogType.Warning, new Regex("No RegistryTestEntries entries asset is assigned"));

            Assert.AreEqual(0, registry.Count);

            var arriving = Make(51u, "Fjord");
            var replacing = Make(52u, "Mesa");

            using (CoreKit.Settings.Override(Track(RegistryTestAssets.Entries(arriving)))) {
                Assert.AreSame(arriving, registry.Get(new StableId(51)), "The arriving entries asset was not read.");
                Assert.AreSame(arriving, registry.Get("Fjord"));

                using (CoreKit.Settings.Override(Track(RegistryTestAssets.Entries(replacing)))) {
                    Assert.AreSame(replacing, registry.Get(new StableId(52)),
                        "The changed entries asset was not read.");
                    Assert.IsNull(registry.Get(new StableId(51)));
                }
            }

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AfterDisposeANewEntriesAssetNoLongerEmptiesTheRegistry() {
            var kept = Make(61u, "Atoll");
            var arriving = Make(62u, "Bluff");

            using (CoreKit.Settings.Override(Track(RegistryTestAssets.Entries(kept)))) {
                var registry = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>(
                    definition => definition.definitionName);

                Assert.AreSame(kept, registry.Get(new StableId(61)));

                registry.Dispose();

                using (CoreKit.Settings.Override(Track(RegistryTestAssets.Entries(arriving)))) {
                    Assert.AreSame(kept, registry.Get(new StableId(61)),
                        "A disposed registry was emptied by a new entries asset.");
                    Assert.IsNull(registry.Get(new StableId(62)));
                }
            }
        }

        private RegistryTestDefinition Make(ulong idValue, string definitionName) =>
            Track(RegistryTestAssets.Definition(idValue, definitionName));

        private T Track<T>(T created) where T : Object {
            _created.Add(created);

            return created;
        }
    }
}
