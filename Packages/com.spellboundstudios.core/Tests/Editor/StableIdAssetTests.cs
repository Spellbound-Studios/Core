// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Editor.Tests.AuthoringFixture;
using Spellbound.Core.Logging;
using Spellbound.Core.Registries;
using Spellbound.Core.Registries.Editor;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEditor.Presets;
using UnityEngine;
using UnityEngine.TestTools;

namespace Spellbound.Core.Editor.Tests {
    public class StableIdAssetTests {
        private const string PackageFolder = "Packages/com.spellboundstudios.core";
        private const string IdValuePath = "id.value";
        private const double SecondsForTheEditorToSettle = 1;
        private const long MainObjectFileId = 11400000;
        private const long PartFileId = -4425360411213011925;
        private const string HashWrittenBeforeStableIds = "2914473829";

        private AuthoringTestFolder _folder;
        private RecordingLogSink _sink;
        private Log.SinkSuspension _suspension;

        [SetUp]
        public void RecordTheLogInAFreshFolder() {
            _suspension = Log.SuspendSinks();
            _sink = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(_sink, null, LogLevel.Verbose);
            _folder = new AuthoringTestFolder();
        }

        [TearDown]
        public void DeleteTheFolderAndStopRecording() {
            if (!StableIdAssetLedger.IsRead)
                StableIdAssetLedger.ReadProject();

            _folder.Dispose();
            Log.RemoveSink(_sink);
            _suspension.Dispose();
        }

        [Test]
        public void ASavedAssetHoldsAnIdThatARenameAMoveAReimportAndALostMetaFileKeep() {
            var asset = ScriptableObject.CreateInstance<StableIdTestAsset>();
            Assert.IsTrue(asset.Id.IsNone);

            var path = _folder.Path + "/Keeper.asset";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();

            var id = Load(path).Id;
            Assert.IsFalse(id.IsNone, "a saved asset holds None");
            AssertOnDisk(path, id);

            Assert.IsEmpty(AssetDatabase.RenameAsset(path, "Renamed"));
            path = _folder.Path + "/Renamed.asset";
            Assert.AreEqual(id, Load(path).Id, "a rename changed the id");
            AssertOnDisk(path, id);

            var moved = _folder.Subfolder("Moved") + "/Renamed.asset";
            Assert.IsEmpty(AssetDatabase.MoveAsset(path, moved));
            path = moved;
            Assert.AreEqual(id, Load(path).Id, "a move changed the id");
            AssertOnDisk(path, id);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Assert.AreEqual(id, Load(path).Id, "a reimport changed the id");
            AssertOnDisk(path, id);

            var guidBefore = AssetDatabase.AssetPathToGUID(path);
            File.Delete(path + ".meta");
            AssetDatabase.Refresh();
            Assert.AreEqual(id, Load(path).Id, "a deleted .meta file changed the id");
            AssertOnDisk(path, id);

            var regenerated = Guid.NewGuid().ToString("N");
            File.WriteAllText(path + ".meta", File.ReadAllText(path + ".meta").Replace(guidBefore, regenerated));
            AssetDatabase.Refresh();
            Assert.AreEqual(regenerated, AssetDatabase.AssetPathToGUID(path), "the .meta kept its old GUID");
            Assert.AreEqual(id, Load(path).Id, "a .meta file regenerated with a new GUID changed the id");
            AssertOnDisk(path, id);

            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [Test]
        public void ADuplicateHoldsANewIdTheOriginalKeepsItsOwnAndTheWarningNamesBothPaths() {
            var originalPath = _folder.Path + "/Original.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), originalPath);
            AssetDatabase.SaveAssets();
            var originalId = Load(originalPath).Id;
            Assert.IsFalse(originalId.IsNone);

            var copyPath = _folder.Path + "/Original 1.asset";
            Assert.IsTrue(AssetDatabase.CopyAsset(originalPath, copyPath));

            var copyId = Load(copyPath).Id;
            Assert.IsFalse(copyId.IsNone, "the copy holds None");
            Assert.AreNotEqual(originalId, copyId, "the copy kept the original's id");
            Assert.AreEqual(originalId, Load(originalPath).Id, "the original lost its id");
            AssertOnDisk(copyPath, copyId);
            AssertOnDisk(originalPath, originalId);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
            AssertOneWarningNaming(copyPath, originalPath, originalId, copyId);
        }

        [Test]
        public void ADuplicateMadeStraightAfterARecompileHoldsANewIdAndTheOriginalKeepsItsOwn() {
            var originalPath = _folder.Path + "/Original.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), originalPath);
            AssetDatabase.SaveAssets();
            var originalId = Load(originalPath).Id;

            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.RestoreSession();

            var copyPath = _folder.Path + "/Original 1.asset";
            Assert.IsTrue(AssetDatabase.CopyAsset(originalPath, copyPath));

            var copyId = Load(copyPath).Id;
            Assert.AreNotEqual(originalId, copyId, "the copy kept the original's id after the recompile");
            Assert.AreEqual(originalId, Load(originalPath).Id, "the original lost its id after the recompile");
            AssertOnDisk(copyPath, copyId);
            AssertOnDisk(originalPath, originalId);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
            AssertOneWarningNaming(copyPath, originalPath, originalId, copyId);
        }

        [Test]
        public void TwoAssetsAlreadyHoldingOneIdAreBothLeftAndTheErrorNamesBothPathsAndTheId() {
            var firstPath = _folder.Path + "/First.asset";
            var secondPath = _folder.Path + "/Second.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), firstPath);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), secondPath);
            AssetDatabase.SaveAssets();
            var shared = Load(firstPath).Id;
            var replaced = Load(secondPath).Id;
            Assert.AreNotEqual(shared, replaced);

            File.WriteAllText(secondPath, File.ReadAllText(secondPath).Replace(ValueText(replaced), ValueText(shared)));
            AssetDatabase.ImportAsset(secondPath, ImportAssetOptions.ForceUpdate);

            Assert.AreEqual(shared, Load(firstPath).Id, "the hand edit changed the first asset");
            Assert.AreEqual(shared, Load(secondPath).Id, "the hand edit was overwritten");
            AssertOnDisk(firstPath, shared);
            AssertOnDisk(secondPath, shared);
            AssertOneErrorNaming(firstPath, secondPath, shared);

            _sink.Clear();
            var merged = StableId.Mint();
            var mergedText = File.ReadAllText(firstPath).Replace(ValueText(shared), ValueText(merged));
            var oursPath = _folder.Path + "/Ours.asset";
            var theirsPath = _folder.Path + "/Theirs.asset";
            File.WriteAllText(oursPath, mergedText.Replace("m_Name: First", "m_Name: Ours"));
            File.WriteAllText(theirsPath, mergedText.Replace("m_Name: First", "m_Name: Theirs"));
            AssetDatabase.Refresh();

            Assert.AreEqual(merged, Load(oursPath).Id);
            Assert.AreEqual(merged, Load(theirsPath).Id);
            AssertOnDisk(oursPath, merged);
            AssertOnDisk(theirsPath, merged);
            AssertOneErrorNaming(oursPath, theirsPath, merged);
        }

        [Test]
        public void TwoAssetsHoldingOneIdAreBothLeftWhenOneIsReimportedAfterARecompileOrARestart() {
            var firstPath = _folder.Path + "/First.asset";
            var secondPath = _folder.Path + "/Second.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), firstPath);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), secondPath);
            AssetDatabase.SaveAssets();
            var shared = Load(firstPath).Id;
            var replaced = Load(secondPath).Id;
            File.WriteAllText(secondPath, File.ReadAllText(secondPath).Replace(ValueText(replaced), ValueText(shared)));
            AssetDatabase.ImportAsset(secondPath, ImportAssetOptions.ForceUpdate);
            AssertOneErrorNaming(firstPath, secondPath, shared);

            _sink.Clear();
            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.RestoreSession();
            AssetDatabase.ImportAsset(secondPath, ImportAssetOptions.ForceUpdate);

            Assert.AreEqual(shared, Load(firstPath).Id, "the first asset changed on the import after a recompile");
            Assert.AreEqual(shared, Load(secondPath).Id, "the second asset changed on the import after a recompile");
            AssertOnDisk(firstPath, shared);
            AssertOnDisk(secondPath, shared);
            AssertOneErrorNaming(firstPath, secondPath, shared);

            _sink.Clear();
            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.ForgetSession();
            Assert.IsFalse(StableIdAssetLedger.RestoreSession(), "the record survived an editor restart");
            AssetDatabase.ImportAsset(secondPath, ImportAssetOptions.ForceUpdate);

            Assert.AreEqual(shared, Load(firstPath).Id, "the first asset changed on the import after a restart");
            Assert.AreEqual(shared, Load(secondPath).Id, "the second asset changed on the import after a restart");
            AssertOnDisk(firstPath, shared);
            AssertOnDisk(secondPath, shared);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Warning), Messages());

            StableIdAssetLedger.ReadProject();
            Assert.AreEqual(shared, Load(firstPath).Id);
            Assert.AreEqual(shared, Load(secondPath).Id);
            AssertOneErrorNaming(firstPath, secondPath, shared);
        }

        [Test]
        public void AssetsArrivingBeforeTheRecordIsReadAreNeverMintedAsDuplicates() {
            var originalPath = _folder.Path + "/Original.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), originalPath);
            AssetDatabase.SaveAssets();
            var id = Load(originalPath).Id;

            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.ForgetSession();
            Assert.IsFalse(StableIdAssetLedger.RestoreSession());

            var text = File.ReadAllText(originalPath);
            var copiedPath = _folder.Path + "/Copied.asset";
            var freshPath = _folder.Path + "/Fresh.asset";
            File.WriteAllText(copiedPath, text.Replace("m_Name: Original", "m_Name: Copied"));
            File.WriteAllText(freshPath,
                text.Replace("m_Name: Original", "m_Name: Fresh").Replace(ValueText(id), "value: 0"));
            AssetDatabase.Refresh();

            Assert.AreEqual(id, Load(copiedPath).Id, "an asset arriving before the record was read was re-minted");
            Assert.AreEqual(id, Load(originalPath).Id, "the original changed before the record was read");
            AssertOnDisk(copiedPath, id);
            AssertOnDisk(originalPath, id);
            Assert.IsFalse(Load(freshPath).Id.IsNone, "an asset arriving with None before the record was read");
            Assert.AreNotEqual(id, Load(freshPath).Id);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Warning), Messages());

            StableIdAssetLedger.ReadProject();
            Assert.AreEqual(id, Load(copiedPath).Id);
            Assert.AreEqual(id, Load(originalPath).Id);
            AssertOneErrorNaming(originalPath, copiedPath, id);
        }

        [Test]
        public void TheInspectorResetLeavesTheIdOfASavedAsset() {
            var path = _folder.Path + "/Kept.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), path);
            AssetDatabase.SaveAssets();
            var asset = Load(path);
            var held = asset.Id;

            Unsupported.SmartReset(asset);
            Assert.AreEqual(held, asset.Id, "the inspector's Reset changed the id");

            using (var serialized = new SerializedObject(asset)) {
                serialized.FindProperty(IdValuePath).ulongValue = 0;
                serialized.ApplyModifiedProperties();
            }

            Assert.AreEqual(held, asset.Id, "the id set to None in the editor stayed None");
            AssetDatabase.SaveAssets();
            AssertOnDisk(path, held);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, path), Messages());
        }

        [Test]
        public void APresetFromAnotherAssetLeavesTheIdOfASavedAsset() {
            var path = _folder.Path + "/Kept.asset";
            var otherPath = _folder.Path + "/Other.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), path);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), otherPath);
            AssetDatabase.SaveAssets();
            var asset = Load(path);
            var held = asset.Id;
            var other = Load(otherPath).Id;
            Assert.AreNotEqual(held, other);

            var preset = new Preset(Load(otherPath));

            try {
                Assert.IsTrue(preset.ApplyTo(asset));
            }
            finally {
                UnityEngine.Object.DestroyImmediate(preset);
            }

            Assert.AreEqual(held, asset.Id, "a preset from another asset changed the id");

            using (var serialized = new SerializedObject(asset)) {
                serialized.FindProperty(IdValuePath).ulongValue = other.Value;
                serialized.ApplyModifiedProperties();
            }

            Assert.AreEqual(held, asset.Id, "another asset's id set in the editor was kept");
            AssetDatabase.SaveAssets();
            AssertOnDisk(path, held);
            AssertOnDisk(otherPath, other);
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, path), Messages());
        }

        [Test]
        public void AnIdChangedInTheFileOnDiskIsTakenOnImport() {
            var path = _folder.Path + "/Pulled.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), path);
            AssetDatabase.SaveAssets();
            var before = Load(path).Id;
            var pulled = StableId.Mint();

            File.WriteAllText(path, File.ReadAllText(path).Replace(ValueText(before), ValueText(pulled)));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            Assert.AreEqual(pulled, Load(path).Id, "the id the file brought was put back");
            AssertOnDisk(path, pulled);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Warning), Messages());
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [Test]
        public void AnAssetInAnImmutablePackageIsNeverMintedAndItsPathIsReportedOncePerSession() {
            Assert.IsFalse(StableIdAssetLedger.CanWriteIdAt("Packages/com.unity.test-framework/package.json"));
            Assert.IsTrue(StableIdAssetLedger.CanWriteIdAt(PackageFolder + "/package.json"));
            Assert.IsTrue(StableIdAssetLedger.CanWriteIdAt(_folder.Path + "/Example.asset"));

            var path = "Packages/com.unity.test-framework/" + Guid.NewGuid().ToString("N") + ".asset";
            StableIdAssetLedger.ReportUnwritable(path, null);
            StableIdAssetLedger.ReportUnwritable(path, null);
            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.RestoreSession();
            StableIdAssetLedger.ReportUnwritable(path, null);

            Assert.AreEqual(1, _sink.CountOf(LogLevel.Error), Messages());
            Assert.IsTrue(_sink.Contains(LogLevel.Error, path), Messages());
            Assert.IsTrue(_sink.Contains(LogLevel.Error, "own project"), Messages());
        }

        [Test]
        public void ACopyKeepsItsRowIdsUnlessItsAssetMintsThemAnewOnDuplicated() {
            var keptPath = _folder.Path + "/Kept.asset";
            var renewedPath = _folder.Path + "/Renewed.asset";
            var kept = ScriptableObject.CreateInstance<StableIdRowsTestAsset>();
            kept.rows.Add(new StableIdTestRow { id = StableId.Mint(), label = "first" });
            kept.rows.Add(new StableIdTestRow { id = StableId.Mint(), label = "second" });
            var renewed = ScriptableObject.CreateInstance<StableIdRowsRenewedTestAsset>();
            renewed.rows.Add(new StableIdTestRow { id = StableId.Mint(), label = "first" });
            renewed.rows.Add(new StableIdTestRow { id = StableId.Mint(), label = "second" });
            var keptRows = kept.rows.Select(row => row.id).ToList();
            var renewedRows = renewed.rows.Select(row => row.id).ToList();
            AssetDatabase.CreateAsset(kept, keptPath);
            AssetDatabase.CreateAsset(renewed, renewedPath);
            AssetDatabase.SaveAssets();

            var keptCopyPath = _folder.Path + "/Kept 1.asset";
            var renewedCopyPath = _folder.Path + "/Renewed 1.asset";
            Assert.IsTrue(AssetDatabase.CopyAsset(keptPath, keptCopyPath));
            Assert.IsTrue(AssetDatabase.CopyAsset(renewedPath, renewedCopyPath));

            var keptCopy = AssetDatabase.LoadAssetAtPath<StableIdRowsTestAsset>(keptCopyPath);
            var renewedCopy = AssetDatabase.LoadAssetAtPath<StableIdRowsRenewedTestAsset>(renewedCopyPath);
            Assert.AreNotEqual(kept.Id, keptCopy.Id);
            Assert.AreNotEqual(renewed.Id, renewedCopy.Id);
            CollectionAssert.AreEqual(keptRows, keptCopy.rows.Select(row => row.id).ToList(),
                "a copy whose asset keeps its rows changed their ids");
            CollectionAssert.AreEqual(keptRows, kept.rows.Select(row => row.id).ToList());
            CollectionAssert.AreEqual(renewedRows, renewed.rows.Select(row => row.id).ToList(),
                "the original's rows changed");

            var renewedCopyRows = renewedCopy.rows.Select(row => row.id).ToList();
            Assert.AreEqual(2, renewedCopyRows.Count);
            Assert.IsFalse(renewedCopyRows.Any(id => id.IsNone));
            Assert.AreEqual(2, renewedCopyRows.Distinct().Count());
            Assert.IsFalse(renewedCopyRows.Intersect(renewedRows).Any(), "OnDuplicated did not mint the rows anew");
            CollectionAssert.AreEqual(new[] { "first", "second" }, renewedCopy.rows.Select(row => row.label));

            foreach (var id in renewedCopyRows)
                AssertOnDisk(renewedCopyPath, id);

            foreach (var id in keptRows)
                AssertOnDisk(keptCopyPath, id);
        }

        [UnityTest]
        public IEnumerator RowIdsMintedWhenAFileHoldingNoneOrARepeatedIdIsLoadedAreSavedToTheFile() {
            var path = _folder.Path + "/Loaded.asset";
            var asset = ScriptableObject.CreateInstance<StableIdRowsTestAsset>();
            var first = StableId.Mint();
            var second = StableId.Mint();
            var third = StableId.Mint();
            asset.rows.Add(new StableIdTestRow { id = first, label = "first" });
            asset.rows.Add(new StableIdTestRow { id = second, label = "second" });
            asset.rows.Add(new StableIdTestRow { id = third, label = "third" });
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            var assetId = asset.Id;

            File.WriteAllText(path, File.ReadAllText(path)
                .Replace(ValueText(first), ValueText(StableId.None))
                .Replace(ValueText(third), ValueText(second)));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Resources.UnloadAsset(AssetDatabase.LoadAssetAtPath<StableIdRowsTestAsset>(path));
            var loaded = AssetDatabase.LoadAssetAtPath<StableIdRowsTestAsset>(path);

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            var inMemory = loaded.rows.Select(row => row.id.Value).ToList();
            var onDisk = Regex.Matches(File.ReadAllText(path), @"value: (\d+)").Cast<Match>()
                .Select(match => ulong.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
                .Where(value => value != assetId.Value).ToList();
            Assert.AreEqual(3, inMemory.Count);
            Assert.IsFalse(inMemory.Contains(0UL), "a row holds None in memory");
            Assert.AreEqual(3, inMemory.Distinct().Count(), "two rows share an id in memory");
            CollectionAssert.AreEqual(inMemory, onDisk, "the row ids minted on load were not saved to the file");
        }

        [UnityTest]
        public IEnumerator ARowCopiedInTheInspectorGetsANewIdThatIsSavedOnceAndNothingMarksTheAssetAgain() {
            var path = _folder.Path + "/Grown.asset";
            var asset = ScriptableObject.CreateInstance<StableIdRowsTestAsset>();
            var first = StableId.Mint();
            asset.rows.Add(new StableIdTestRow { id = first, label = "first" });
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();

            using (var serialized = new SerializedObject(asset)) {
                serialized.FindProperty(nameof(StableIdRowsTestAsset.rows)).InsertArrayElementAtIndex(0);
                serialized.ApplyModifiedProperties();
            }

            Assert.AreEqual(2, asset.rows.Count);
            Assert.AreEqual(first, asset.rows[0].id, "the copied row took the new id");
            Assert.AreNotEqual(first, asset.rows[1].id, "the copy kept the row's id");

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            AssetDatabase.SaveAssets();
            Assert.IsFalse(EditorUtility.IsDirty(asset));
            var savedCount = EditorUtility.GetDirtyCount(asset);

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            Assert.AreEqual(savedCount, EditorUtility.GetDirtyCount(asset), "the asset was marked again after saving");
            Assert.IsFalse(EditorUtility.IsDirty(asset), "the asset was marked again after saving");
            AssertOnDisk(path, first);
            AssertOnDisk(path, asset.rows[1].id);
        }

        [UnityTest]
        public IEnumerator AnOwnIdMintedWhenAFileHoldingNoneIsImportedIsSavedToTheFile() {
            var path = _folder.Path + "/Unminted.asset";
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StableIdTestAsset>(), path);
            AssetDatabase.SaveAssets();
            var before = Load(path).Id;

            File.WriteAllText(path, File.ReadAllText(path).Replace(ValueText(before), ValueText(StableId.None)));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Resources.UnloadAsset(Load(path));
            var loaded = Load(path);

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            Assert.IsFalse(loaded.Id.IsNone, "the asset holds None");
            AssertOnDisk(path, loaded.Id);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [UnityTest]
        public IEnumerator AFileWrittenBeforeStableIdsHoldsItsIdOnDiskAfterImportAndKeepsItThroughALoadAndAReimport() {
            var path = _folder.Path + "/Ball.asset";
            WriteFileAsWrittenBeforeStableIds(path, (typeof(StableIdTestAsset), MainObjectFileId, "Ball"));
            AssetDatabase.ImportAsset(path);

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            var written = OwnIdsOnDisk(path);
            Assert.AreEqual(1, written.Count, "the file holds no id after its import: " + File.ReadAllText(path));
            Assert.IsFalse(written[0].IsNone, "the file holds None");
            Assert.AreEqual(written[0], Load(path).Id, "the id in memory is not the one in the file");
            AssertHoldsNoFieldWrittenBeforeStableIds(path);
            var text = File.ReadAllText(path);

            UnloadEveryObjectAt(path);
            Assert.AreEqual(written[0], Load(path).Id, "a load after unloading read another id");
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            Assert.AreEqual(text, File.ReadAllText(path), "a load after unloading changed the file");

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            Assert.AreEqual(written[0], Load(path).Id, "a reimport changed the id");
            Assert.AreEqual(text, File.ReadAllText(path), "a reimport changed the file");
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [UnityTest]
        public IEnumerator EveryStableIdAssetInAFileWrittenBeforeStableIdsHoldsItsOwnIdOnDiskAfterItsImport() {
            var shelfPath = _folder.Path + "/Shelf.asset";
            var cratePath = _folder.Path + "/Crate.asset";
            WriteFileAsWrittenBeforeStableIds(shelfPath, (typeof(StableIdTestAsset), MainObjectFileId, "Shelf"),
                (typeof(StableIdTestAsset), PartFileId, "Part"));
            WriteFileAsWrittenBeforeStableIds(cratePath, (typeof(FixturePlainAsset), MainObjectFileId, "Crate"),
                (typeof(StableIdTestAsset), PartFileId, "Part"));
            AssetDatabase.ImportAsset(shelfPath);
            AssetDatabase.ImportAsset(cratePath);
            Assert.AreEqual(typeof(FixturePlainAsset), AssetDatabase.GetMainAssetTypeAtPath(cratePath));

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            var shelfIds = OwnIdsOnDisk(shelfPath);
            var crateIds = OwnIdsOnDisk(cratePath);
            Assert.AreEqual(2, shelfIds.Count, "the file holds an id for each object: " + File.ReadAllText(shelfPath));
            Assert.AreEqual(1, crateIds.Count, "the part holds no id in the file: " + File.ReadAllText(cratePath));
            var everyId = shelfIds.Concat(crateIds).ToList();
            Assert.IsFalse(everyId.Any(id => id.IsNone), "an object holds None in its file");
            Assert.AreEqual(3, everyId.Distinct().Count(), "two objects share an id");
            CollectionAssert.AreEquivalent(shelfIds, IdsInMemory(shelfPath));
            CollectionAssert.AreEquivalent(crateIds, IdsInMemory(cratePath));
            AssertHoldsNoFieldWrittenBeforeStableIds(shelfPath);
            var shelfText = File.ReadAllText(shelfPath);
            var crateText = File.ReadAllText(cratePath);

            UnloadEveryObjectAt(shelfPath);
            UnloadEveryObjectAt(cratePath);
            CollectionAssert.AreEquivalent(shelfIds, IdsInMemory(shelfPath), "a load after unloading read other ids");
            CollectionAssert.AreEquivalent(crateIds, IdsInMemory(cratePath), "a load after unloading read another id");
            AssetDatabase.ImportAsset(shelfPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(cratePath, ImportAssetOptions.ForceUpdate);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            CollectionAssert.AreEquivalent(shelfIds, IdsInMemory(shelfPath), "a reimport changed an id");
            CollectionAssert.AreEquivalent(crateIds, IdsInMemory(cratePath), "a reimport changed the part's id");
            Assert.AreEqual(shelfText, File.ReadAllText(shelfPath), "a load or a reimport changed the file");
            Assert.AreEqual(crateText, File.ReadAllText(cratePath), "a load or a reimport changed the file");
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [UnityTest]
        public IEnumerator AnAssetImportedBeforeStableIdsHoldsItsIdOnDiskOnceTheRecordIsReadAndTheNextReadKeepsIt() {
            var path = _folder.Path + "/Lamp.asset";
            var writtenBeforeStableIds =
                WriteFileAsWrittenBeforeStableIds(path, (typeof(StableIdTestAsset), MainObjectFileId, "Lamp"));
            ImportWithTheMintedIdLeftUnwritten(path);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            Assert.AreEqual(writtenBeforeStableIds, File.ReadAllText(path), "the import wrote the file");

            UnloadEveryObjectAt(path);
            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.ForgetSession();
            var loadedBeforeTheRead = Load(path);
            Assert.IsFalse(loadedBeforeTheRead.Id.IsNone, "the load before the read minted no id in memory");
            Assert.AreEqual(writtenBeforeStableIds, File.ReadAllText(path), "the load before the read wrote the file");

            StableIdAssetLedger.ReadProject();
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            var written = OwnIdsOnDisk(path);
            Assert.AreEqual(1, written.Count, "the file holds no id after the read: " + File.ReadAllText(path));
            Assert.AreEqual(loadedBeforeTheRead.Id, written[0], "the file holds another id than the asset");
            var text = File.ReadAllText(path);
            var modified = File.GetLastWriteTimeUtc(path);

            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.ForgetSession();
            UnloadEveryObjectAt(path);
            StableIdAssetLedger.ReadProject();
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            Assert.AreEqual(written[0], Load(path).Id, "the next read gave another id");
            Assert.AreEqual(text, File.ReadAllText(path), "the next read changed the file");
            Assert.AreEqual(modified, File.GetLastWriteTimeUtc(path), "the next read wrote the file");
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [UnityTest]
        public IEnumerator AnIdHeldInTheRecordButMissingFromTheFileIsWrittenAfterADomainReload() {
            var path = _folder.Path + "/Torch.asset";
            var writtenBeforeStableIds =
                WriteFileAsWrittenBeforeStableIds(path, (typeof(StableIdTestAsset), MainObjectFileId, "Torch"));
            ImportWithTheMintedIdLeftUnwritten(path);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            var held = Load(path).Id;
            Assert.IsFalse(held.IsNone, "the import minted no id in memory");
            Assert.AreEqual(writtenBeforeStableIds, File.ReadAllText(path), "the import wrote the file");

            UnloadEveryObjectAt(path);
            StableIdAssetLedger.ForgetMemory();
            Assert.IsTrue(StableIdAssetLedger.RestoreSession(), "the session held no record");
            Assert.AreEqual(held, Load(path).Id, "the load after the domain reload did not take the held id");

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            CollectionAssert.AreEqual(new[] { held }, OwnIdsOnDisk(path),
                "the id the record held is not in the file after the domain reload: " + File.ReadAllText(path));
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [UnityTest]
        public IEnumerator AnAssetLoadedBeforeTheLedgerIsAttachedHoldsNoneUntilTheReadMintsItAndWritesTheFile() {
            var path = _folder.Path + "/Lantern.asset";
            var writtenBeforeStableIds = WriteFileAsWrittenBeforeStableIds(path,
                (typeof(StableIdMarkedOnEveryValidationTestAsset), MainObjectFileId, "Lantern"));
            ImportWithTheMintedIdLeftUnwritten(path);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            UnloadEveryObjectAt(path);
            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.ForgetSession();

            LoadWithTheLedgerDetached(path);
            var loaded = AssetDatabase.LoadAssetAtPath<StableIdMarkedOnEveryValidationTestAsset>(path);
            Assert.IsTrue(loaded.Id.IsNone, "an id was minted while no ledger could write it");
            Assert.Greater(loaded.validations, 0, "the asset's own validation did not run before the ledger attached");
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            Assert.AreEqual(writtenBeforeStableIds, File.ReadAllText(path), "the file was written before the read");

            StableIdAssetLedger.ReadProject();
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            var written = OwnIdsOnDisk(path);
            Assert.AreEqual(1, written.Count, "the file holds no id after the read: " + File.ReadAllText(path));
            Assert.IsFalse(written[0].IsNone, "the file holds None");
            Assert.AreEqual(written[0], loaded.Id, "the file holds another id than the asset");
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [UnityTest]
        public IEnumerator ARowCopiedInTheInspectorWithAnotherUnsavedEditLeavesTheFileUntilTheAuthorSaves() {
            var path = _folder.Path + "/Edited.asset";
            var asset = ScriptableObject.CreateInstance<StableIdRowsTestAsset>();
            var first = StableId.Mint();
            asset.rows.Add(new StableIdTestRow { id = first, label = "first" });
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            var saved = File.ReadAllText(path);

            using (var serialized = new SerializedObject(asset)) {
                serialized.FindProperty(nameof(StableIdRowsTestAsset.rows)).InsertArrayElementAtIndex(0);
                serialized.FindProperty("rows.Array.data[0].label").stringValue = "edited";
                serialized.ApplyModifiedProperties();
            }

            Assert.AreEqual(first, asset.rows[0].id, "the edited row lost its id");
            Assert.AreNotEqual(first, asset.rows[1].id, "the copy kept the row's id");

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            Assert.AreEqual(saved, File.ReadAllText(path), "Core wrote the author's unsaved edit to the file");
            Assert.IsTrue(EditorUtility.IsDirty(asset), "the edit is no longer marked to be saved");

            AssetDatabase.SaveAssets();
            AssertOnDisk(path, first);
            AssertOnDisk(path, asset.rows[1].id);
            StringAssert.Contains("label: edited", File.ReadAllText(path));
        }

        [UnityTest]
        public IEnumerator TheInspectorResetLeavesTheFileUntilTheAuthorSaves() {
            var path = _folder.Path + "/Reset.asset";
            var asset = ScriptableObject.CreateInstance<StableIdRowsTestAsset>();
            asset.rows.Add(new StableIdTestRow { id = StableId.Mint(), label = "kept" });
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            var saved = File.ReadAllText(path);
            var held = asset.Id;

            Unsupported.SmartReset(asset);
            Assert.AreEqual(held, asset.Id, "the inspector's Reset changed the id");

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            Assert.AreEqual(saved, File.ReadAllText(path), "Core wrote the reset to the file");
            Assert.IsTrue(EditorUtility.IsDirty(asset), "the reset is no longer marked to be saved");

            AssetDatabase.SaveAssets();
            Assert.AreNotEqual(saved, File.ReadAllText(path), "the author's save did not write the reset");
            AssertOnDisk(path, held);
        }

        [UnityTest]
        public IEnumerator AnAssetMarkedOnEveryValidationIsWrittenAtMostOnceByALoadAndNeverByAnEdit() {
            var path = _folder.Path + "/Marked.asset";
            var asset = ScriptableObject.CreateInstance<StableIdMarkedOnEveryValidationTestAsset>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            UnloadEveryObjectAt(path);
            var loaded = AssetDatabase.LoadAssetAtPath<StableIdMarkedOnEveryValidationTestAsset>(path);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            var afterTheLoad = File.GetLastWriteTimeUtc(path);
            var text = File.ReadAllText(path);
            yield return WaitForTheEditor(SecondsForTheEditorToSettle);
            Assert.AreEqual(afterTheLoad, File.GetLastWriteTimeUtc(path), "one load wrote the file more than once");

            using (var serialized = new SerializedObject(loaded)) {
                serialized.FindProperty(nameof(StableIdMarkedOnEveryValidationTestAsset.note)).stringValue = "edited";
                serialized.ApplyModifiedProperties();
            }

            yield return WaitForTheEditor(SecondsForTheEditorToSettle);

            Assert.AreEqual(text, File.ReadAllText(path), "Core wrote the author's unsaved edit to the file");
            Assert.AreEqual(afterTheLoad, File.GetLastWriteTimeUtc(path), "Core wrote the file after an edit");
            Assert.IsTrue(EditorUtility.IsDirty(loaded), "the edit is no longer marked to be saved");
        }

        [Test]
        public void AStableIdAssetInAnAssetFileOfAnotherMainTypeGetsANewIdWhenTheFileIsDuplicated() {
            var path = _folder.Path + "/Shape.asset";
            AssetDatabase.CreateAsset(new Mesh { name = "Shape" }, path);
            var part = ScriptableObject.CreateInstance<StableIdTestAsset>();
            part.name = "Part";
            AssetDatabase.AddObjectToAsset(part, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Assert.AreEqual(typeof(Mesh), AssetDatabase.GetMainAssetTypeAtPath(path));

            var partId = PartAt(path).Id;
            Assert.IsFalse(partId.IsNone, "the part holds None");

            var copyPath = _folder.Path + "/Shape 1.asset";
            Assert.IsTrue(AssetDatabase.CopyAsset(path, copyPath));

            var copyId = PartAt(copyPath).Id;
            Assert.IsFalse(copyId.IsNone);
            Assert.AreNotEqual(partId, copyId, "the copied part kept the original's id");
            Assert.AreEqual(partId, PartAt(path).Id, "the original part lost its id");
            AssertOnDisk(copyPath, copyId);
            AssertOnDisk(path, partId);
        }

        [Test]
        public void EachStableIdAssetInOneFileHoldsItsOwnId() {
            var path = _folder.Path + "/Several.asset";
            var main = ScriptableObject.CreateInstance<StableIdTestAsset>();
            AssetDatabase.CreateAsset(main, path);

            for (var index = 0; index < 2; index++) {
                var part = ScriptableObject.CreateInstance<StableIdTestAsset>();
                part.name = "Part" + index;
                AssetDatabase.AddObjectToAsset(part, path);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var ids = AssetDatabase.LoadAllAssetsAtPath(path).OfType<StableIdTestAsset>().Select(each => each.Id)
                .ToList();
            Assert.AreEqual(3, ids.Count);
            Assert.IsFalse(ids.Any(id => id.IsNone), "an object in the file holds None");
            Assert.AreEqual(3, ids.Distinct().Count(), "two objects in one file share an id");

            var mainId = Load(path).Id;
            var copied = StableIdAsset.Create<StableIdTestAsset>(mainId);
            copied.name = "Copied";
            AssetDatabase.AddObjectToAsset(copied, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var after = AssetDatabase.LoadAllAssetsAtPath(path).OfType<StableIdTestAsset>().ToList();
            Assert.AreEqual(4, after.Count);
            Assert.AreEqual(mainId, Load(path).Id, "the main object lost its id to the added one");
            Assert.AreEqual(4, after.Select(each => each.Id).Distinct().Count(), "the added object kept a held id");
            foreach (var each in after)
                AssertOnDisk(path, each.Id);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
        }

        [Test]
        public void CreateGivesTheAssetTheIdItIsHandedAndRefusesNone() {
            var id = new StableId(0x00FF00FF00FF00FF);
            var asset = StableIdAsset.Create<StableIdTestAsset>(id);

            try {
                Assert.AreEqual(id, asset.Id);
                Assert.IsInstanceOf<IStableIdEntry>(asset);
                Assert.Throws<ArgumentException>(() => StableIdAsset.Create<StableIdTestAsset>(StableId.None));
            }
            finally {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void ThePackageHoldsNoAssetHashNoStampingAndNoIdTakenFromAnAssetGuidPathOrName() {
            var registryTypes = typeof(StableIdAsset).Assembly.GetTypes()
                .Concat(typeof(StableIdAssetLedger).Assembly.GetTypes())
                .Where(type => type.Namespace != null && type.Namespace.StartsWith("Spellbound.Core.Registries",
                    StringComparison.Ordinal));

            foreach (var type in registryTypes) {
                StringAssert.DoesNotStartWith("Hashed", type.Name);

                const BindingFlags everyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                                 BindingFlags.Static | BindingFlags.DeclaredOnly;

                foreach (var member in type.GetMembers(everyMember))
                    Assert.IsFalse(member.Name.IndexOf("stamp", StringComparison.OrdinalIgnoreCase) >= 0,
                        type.Name + "." + member.Name);
            }

            var fields = typeof(StableIdAsset).GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                         BindingFlags.Instance | BindingFlags.DeclaredOnly);
            CollectionAssert.AreEqual(new[] { typeof(StableId) }, fields.Select(field => field.FieldType));

            var derivedFromAnAsset = new Regex(@"StableHash\.\w+\([^;]*(guid|Guid|GUID|AssetPath|\.name\b)");

            foreach (var file in Directory.GetFiles(PackageFolder, "*.cs", SearchOption.AllDirectories)) {
                foreach (var line in File.ReadAllLines(file))
                    Assert.IsFalse(derivedFromAnAsset.IsMatch(line), file + ": " + line);
            }
        }

        private string Messages() =>
            string.Join("\n", _sink.Entries.Select(entry => entry.Level + " " + entry.Message));

        private void AssertOneErrorNaming(string firstPath, string secondPath, StableId id) {
            var messages = Messages();
            Assert.AreEqual(1, _sink.CountOf(LogLevel.Error), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Error, firstPath), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Error, secondPath), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Error, id.ToString()), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Error, ValueText(id)), messages);
        }

        private void AssertOneWarningNaming(string duplicatePath, string originalPath, StableId heldId,
            StableId newId) {
            var messages = Messages();
            Assert.AreEqual(1, _sink.CountOf(LogLevel.Warning), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, "'" + duplicatePath + "'"), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, "'" + originalPath + "'"), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, heldId.ToString()), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, ValueText(heldId)), messages);
            Assert.IsTrue(_sink.Contains(LogLevel.Warning, newId.ToString()), messages);
        }

        private static StableIdTestAsset Load(string path) => AssetDatabase.LoadAssetAtPath<StableIdTestAsset>(path);

        private static StableIdTestAsset PartAt(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<StableIdTestAsset>().Single();

        private static string ValueText(StableId id) => "value: " + id.Value.ToString(CultureInfo.InvariantCulture);

        private static IEnumerator WaitForTheEditor(double seconds) {
            var deadline = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < deadline)
                yield return null;
        }

        private static void AssertOnDisk(string path, StableId id) =>
            StringAssert.Contains(ValueText(id) + "\n", File.ReadAllText(path).Replace("\r", string.Empty),
                path + " does not hold " + id + " on disk");

        private static string WriteFileAsWrittenBeforeStableIds(string path,
            params (Type type, long fileId, string name)[] objects) {
            var text = new StringBuilder("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");

            foreach (var (type, fileId, name) in objects) {
                text.Append("--- !u!114 &").Append(fileId.ToString(CultureInfo.InvariantCulture)).Append('\n')
                    .Append("MonoBehaviour:\n")
                    .Append("  m_ObjectHideFlags: 0\n")
                    .Append("  m_CorrespondingSourceObject: {fileID: 0}\n")
                    .Append("  m_PrefabInstance: {fileID: 0}\n")
                    .Append("  m_PrefabAsset: {fileID: 0}\n")
                    .Append("  m_GameObject: {fileID: 0}\n")
                    .Append("  m_Enabled: 1\n")
                    .Append("  m_EditorHideFlags: 0\n")
                    .Append("  m_Script: {fileID: 11500000, guid: ").Append(ScriptGuidOf(type)).Append(", type: 3}\n")
                    .Append("  m_Name: ").Append(name).Append('\n')
                    .Append("  m_EditorClassIdentifier: \n")
                    .Append("  guid: ").Append(Guid.NewGuid().ToString("N")).Append('\n')
                    .Append("  hash: ").Append(HashWrittenBeforeStableIds).Append('\n');
            }

            File.WriteAllText(path, text.ToString());
            File.WriteAllText(path + ".meta",
                "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") + "\nNativeFormatImporter:\n" +
                "  externalObjects: {}\n  mainObjectFileID: " +
                MainObjectFileId.ToString(CultureInfo.InvariantCulture) + "\n  userData: \n" +
                "  assetBundleName: \n  assetBundleVariant: \n");

            return text.ToString();
        }

        private static string ScriptGuidOf(Type type) {
            var instance = ScriptableObject.CreateInstance(type);

            try {
                Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(MonoScript.FromScriptableObject(instance),
                    out var guid, out long _), type.Name + " has no script file");

                return guid;
            }
            finally {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static List<StableId> OwnIdsOnDisk(string path) =>
            Regex.Matches(File.ReadAllText(path).Replace("\r", string.Empty), @"^  id:\n    value: (\d+)$",
                    RegexOptions.Multiline).Cast<Match>()
                .Select(match => new StableId(ulong.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)))
                .ToList();

        private static List<StableId> IdsInMemory(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<StableIdAsset>().Select(asset => asset.Id).ToList();

        private static void ImportWithTheMintedIdLeftUnwritten(string path) {
            var idsChanged = StableIdAsset.ChangedInValidationInEditor;
            StableIdAsset.ChangedInValidationInEditor = _ => { };

            try {
                AssetDatabase.ImportAsset(path);
            }
            finally {
                StableIdAsset.ChangedInValidationInEditor = idsChanged;
            }
        }

        private static void LoadWithTheLedgerDetached(string path) {
            var keepId = StableIdAsset.KeepIdInEditor;
            var idsChanged = StableIdAsset.ChangedInValidationInEditor;
            StableIdAsset.KeepIdInEditor = null;
            StableIdAsset.ChangedInValidationInEditor = null;

            try {
                AssetDatabase.LoadAllAssetsAtPath(path);
            }
            finally {
                StableIdAsset.KeepIdInEditor = keepId;
                StableIdAsset.ChangedInValidationInEditor = idsChanged;
            }
        }

        private static void UnloadEveryObjectAt(string path) {
            foreach (var loaded in AssetDatabase.LoadAllAssetsAtPath(path))
                Resources.UnloadAsset(loaded);
        }

        private static void AssertHoldsNoFieldWrittenBeforeStableIds(string path) {
            var text = File.ReadAllText(path);
            Assert.IsFalse(Regex.IsMatch(text, @"^  (guid|hash): ", RegexOptions.Multiline),
                path + " still holds the guid or hash field: " + text);
        }
    }
}
