// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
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
        private const double SecondsToWaitForTheEditor = 10;
        private const double SecondsForTheEditorToSettle = 1;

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

            var deadline = EditorApplication.timeSinceStartup + SecondsToWaitForTheEditor;

            while (!EditorUtility.IsDirty(loaded) && EditorApplication.timeSinceStartup < deadline)
                yield return null;

            AssetDatabase.SaveAssets();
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

            AssetDatabase.SaveAssets();
            Assert.IsFalse(loaded.Id.IsNone, "the asset holds None");
            AssertOnDisk(path, loaded.Id);
            Assert.AreEqual(0, _sink.CountOf(LogLevel.Error), Messages());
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
    }
}
