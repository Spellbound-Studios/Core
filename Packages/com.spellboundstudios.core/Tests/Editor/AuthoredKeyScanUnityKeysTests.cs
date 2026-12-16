// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Editor.Tests.AuthoringFixture;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class AuthoredKeyScanUnityKeysTests {
        private const string BitsLine = "    m_Bits: 4294967295";

        private AuthoringTestFolder _folder;
        private DefinitionValidationRunner _runner;

        [SetUp]
        public void SetUp() {
            _folder = new AuthoringTestFolder();
            _runner = new DefinitionValidationRunner();
            DefinitionReportCache.Clear();
        }

        [TearDown]
        public void TearDown() {
            _folder.Dispose();
            DefinitionReportCache.Clear();
        }

        [Test]
        public void ALayerMaskSavedWithItsVersionScansWithoutAnUnknownKey() {
            var path = CreateLayerMask("Grounded");
            var text = File.ReadAllText(path);
            StringAssert.Contains("  groundLayers:", text);
            StringAssert.Contains("    serializedVersion: 2", text);
            StringAssert.Contains(BitsLine, text);

            var report = _runner.ValidateAsset(Reimport<FixtureLayerMaskDefinition>(path)).Report;
            CollectionAssert.IsEmpty(UnknownKeyLocations(report), report.ToText());
        }

        [Test]
        public void AKeyBeneathTheLayerMaskThatNoFieldHoldsIsOneUnknownKey() {
            var path = CreateLayerMask("Coloured");
            InsertAfter(path, BitsLine, "    colour: 3");

            var report = _runner.ValidateAsset(Reimport<FixtureLayerMaskDefinition>(path)).Report;
            CollectionAssert.AreEqual(new[] { "groundLayers.colour" }, UnknownKeyLocations(report), report.ToText());
        }

        [Test]
        public void ATopLevelKeyNoFieldHoldsIsOneUnknownKeyEvenWhenItHoldsUnityKeys() {
            var path = CreateLayerMask("Former");
            InsertAfter(path, BitsLine, "  oldLayers:\n    serializedVersion: 2\n    m_Bits: 1");

            var report = _runner.ValidateAsset(Reimport<FixtureLayerMaskDefinition>(path)).Report;
            CollectionAssert.AreEqual(new[] { "oldLayers" }, UnknownKeyLocations(report), report.ToText());
        }

        [Test]
        public void ValidatingEverythingNamesNeitherUnityKey() {
            CreateLayerMask("Everywhere");

            var report = _runner.ValidateAll().Report;

            foreach (var finding in report.Findings) {
                StringAssert.DoesNotContain("serializedVersion", finding.ToText());
                StringAssert.DoesNotContain("m_Bits", finding.ToText());
            }
        }

        [Test]
        public void UnityValueTypesSavedByUnityScanWithoutAnUnknownKey() {
            var asset = ScriptableObject.CreateInstance<FixtureUnityValuesDefinition>();
            var path = _folder.Path + "/Values.asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();

            var report = _runner.ValidateAsset(Reimport<FixtureUnityValuesDefinition>(path)).Report;
            CollectionAssert.IsEmpty(UnknownKeyLocations(report), report.ToText());
        }

        [Test]
        public void NativeValuesInRowsOfAnInitiallyEmptyListKeepTheirMetadata() {
            var asset = ScriptableObject.CreateInstance<FixtureUnityValuesDefinition>();
            asset.rows.Add(new FixtureUnityValuesDefinition.Row());
            asset.rows.Add(new FixtureUnityValuesDefinition.Row());
            Assert.IsFalse(_runner.ValidateAsset(asset).HasErrors);
            var path = _folder.Path + "/Rows.asset";
            AssetDatabase.CreateAsset(asset, path);
            var text = File.ReadAllText(path);
            StringAssert.Contains("- first:", text);
            var run = _runner.ValidateAsset(Reimport<FixtureUnityValuesDefinition>(path));
            Assert.IsFalse(run.HasErrors, run.Report.ToText());
        }

        [Test]
        public void NativeMetadataDoesNotHideUnknownFieldsInTheSameRow() {
            var asset = ScriptableObject.CreateInstance<FixtureUnityValuesDefinition>();
            asset.rows.Add(new FixtureUnityValuesDefinition.Row());
            var path = _folder.Path + "/Obsolete.asset";
            AssetDatabase.CreateAsset(asset, path);
            InsertAfter(path, "  - first:", "      obsolete: 1");
            var lines = new List<string>(File.ReadAllLines(path));
            lines.Insert(lines.IndexOf("    second:"), "    serializedVersion: 4");
            File.WriteAllLines(path, lines);
            var report = _runner.ValidateAsset(Reimport<FixtureUnityValuesDefinition>(path)).Report;
            CollectionAssert.AreEquivalent(new[] {
                "rows[0].serializedVersion", "rows[0].first.obsolete"
            }, UnknownKeyLocations(report), report.ToText());
        }

        [Test]
        public void UnityKeysUnderAGameClassAreUnknownKeys() {
            var asset = ScriptableObject.CreateInstance<FixtureGameValueDefinition>();
            var path = _folder.Path + "/Reward.asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            InsertAfter(path, "    amount: 3", "    serializedVersion: 2\n    m_Bits: 1\n    Hash: 0");

            var report = _runner.ValidateAsset(Reimport<FixtureGameValueDefinition>(path)).Report;
            CollectionAssert.AreEqual(new[] { "reward.serializedVersion", "reward.m_Bits", "reward.Hash" },
                UnknownKeyLocations(report), report.ToText());
        }

        private string CreateLayerMask(string name) {
            var asset = ScriptableObject.CreateInstance<FixtureLayerMaskDefinition>();
            asset.groundLayers = ~0;
            var path = _folder.Path + "/" + name + ".asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return path;
        }

        private static T Reimport<T>(string path) where T : ScriptableObject {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path + " did not load as " + typeof(T).Name);
            return asset;
        }

        private static void InsertAfter(string path, string anchor, string line) {
            var lines = new List<string>(File.ReadAllLines(path));
            var index = lines.IndexOf(anchor);
            Assert.GreaterOrEqual(index, 0, "'" + anchor + "' is not a line of " + path);
            lines.Insert(index + 1, line);
            File.WriteAllText(path, string.Join("\n", lines) + "\n");
        }

        private static List<string> UnknownKeyLocations(ValidationReport report) {
            var locations = new List<string>();

            foreach (var finding in report.Findings) {
                if (finding.Code == DefinitionValidationRunner.UnknownKeyCode) {
                    locations.Add(finding.Location);
                }
            }

            return locations;
        }
    }
}
