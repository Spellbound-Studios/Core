// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Authoring;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Registries.Editor;
using Spellbound.Core.StableIds;
using Spellbound.Core.Editor.Tests.AuthoringFixture;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class DefinitionDraftsTests {
        [RegisteredDefinitionCheck("fixture.persistent-part")]
        public sealed class PersistentPartCheck : IDefinitionCheck<FixturePart> {
            public void Check(FixturePart definition, ValidationReport report) {
                if (definition.threshold == 731 && AssetDatabase.GetAssetPath(definition).Contains("/Content/"))
                    report.Error("fixture.destination", "Part cannot move here");
                if (definition.threshold == 732)
                    report.Warning("fixture.saved", "Review saved threshold", nameof(definition.threshold));
                if (!EditorUtility.IsPersistent(definition))
                    report.Error("fixture.not-persistent", "Part must be saved");
            }
        }

        private sealed class RevisionDeletion : AssetModificationProcessor {
            internal static string BlockedPath;
            internal static string BlockedDestination;

            private static AssetMoveResult OnWillMoveAsset(string source, string destination) {
                return destination == BlockedDestination ? AssetMoveResult.FailedMove : AssetMoveResult.DidNotMove;
            }

            private static AssetDeleteResult OnWillDeleteAsset(string path, RemoveAssetOptions options) {
                return path == BlockedPath ? AssetDeleteResult.FailedDelete : AssetDeleteResult.DidNotDelete;
            }
        }

        private AuthoringTestFolder _folder;
        private OperationSettings _settings;

        [SetUp]
        public void SetUp() {
            _folder = new AuthoringTestFolder();
            _settings = ScriptableObject.CreateInstance<OperationSettings>();
            _settings.draftsFolder = _folder.Path + "/Drafts";
        }

        [TearDown]
        public void TearDown() {
            _folder.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void TheFolderComesFromTheSettingsWithADefaultUnderAssets() {
            Assert.AreEqual(_folder.Path + "/Drafts", DefinitionDrafts.Folder(_settings));
            Assert.AreEqual(OperationSettings.DefaultDraftsFolder, DefinitionDrafts.Folder(null));
            _settings.draftsFolder = "Packages/com.spellboundstudios.core/Drafts";
            Assert.Throws<InvalidOperationException>(() => DefinitionDrafts.Folder(_settings));
        }

        [Test]
        public void CreateMakesTheAssetInTheDraftsFolderAndReturnsItsRun() {
            var draft = DefinitionDrafts.Create<FixtureDefinition>("Ore", definition => {
                definition.title = "ore";
                definition.threshold = 3;
            }, _settings);
            Assert.AreEqual(_folder.Path + "/Drafts/Ore.asset", draft.Path);
            Assert.IsNotNull(AssetDatabase.LoadMainAssetAtPath(draft.Path));
            Assert.AreEqual("ore", draft.Definition.title);
            Assert.IsFalse(draft.Run.HasErrors);
            Assert.AreEqual(1, DefinitionDrafts.List(_settings).Count);
            Assert.IsTrue(DefinitionDrafts.IsDraft(draft.Asset, _settings));
        }

        [Test]
        public void CreateRefusesANameThatExistsOrIsNotAFileName() {
            DefinitionDrafts.Create<FixtureDefinition>("Twice", null, _settings);
            Assert.Throws<ArgumentException>(() =>
                DefinitionDrafts.Create<FixtureDefinition>("Twice", null, _settings));
            Assert.Throws<ArgumentException>(() =>
                DefinitionDrafts.Create<FixtureDefinition>("Sub/Folder", null, _settings));
            Assert.Throws<ArgumentException>(() => DefinitionDrafts.Create<FixtureDefinition>(" ", null, _settings));
        }

        [Test]
        public void ApproveIsRefusedWhileTheDraftHasAnError() {
            var draft = DefinitionDrafts.Create<FixtureDefinition>("Empty", null, _settings);
            var approved = DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content", _settings, out var path,
                out var refusal);
            Assert.IsFalse(approved);
            Assert.IsNull(path);
            StringAssert.Contains("1 error finding", refusal);
            StringAssert.Contains(FixtureDefinition.TitleEmptyCode, refusal);
            Assert.AreEqual(draft.Path, AssetDatabase.GetAssetPath(draft.Asset));
        }

        [Test]
        public void ApproveIsRefusedForAnAssetOutsideTheDraftsFolder() {
            var asset = _folder.Create("Settled", "settled", 1);
            Assert.IsFalse(DefinitionDrafts.TryApprove(asset, _folder.Path + "/Content", _settings, out _,
                out var refusal));
            StringAssert.Contains("is not in the drafts folder", refusal);
        }

        [Test]
        public void ApproveIsRefusedForAFolderOutsideAssetsOrInsideTheDrafts() {
            var draft = DefinitionDrafts.Create<FixtureDefinition>("Placed", definition => definition.title = "placed",
                _settings);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, "Packages/com.spellboundstudios.core", _settings,
                out _, out var outside));
            StringAssert.Contains("not a folder under Assets", outside);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, "../Elsewhere", _settings, out _, out _));
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Drafts/Inner", _settings, out _,
                out var inside));
            StringAssert.Contains("outside the drafts folder", inside);
        }

        [Test]
        public void ApproveMovesTheAssetAndKeepsItsGuid() {
            var draft = DefinitionDrafts.Create<FixtureDefinition>("Moved", definition => definition.title = "moved",
                _settings);
            var guid = AssetDatabase.AssetPathToGUID(draft.Path);
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content/Ores", _settings,
                out var path, out var refusal), refusal);
            Assert.AreEqual(_folder.Path + "/Content/Ores/Moved.asset", path);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
            Assert.IsNull(AssetDatabase.LoadMainAssetAtPath(draft.Path));
            Assert.AreEqual(0, DefinitionDrafts.List(_settings).Count);
            Assert.IsTrue(DefinitionReportCache.TryGet(path, out _));
            Assert.IsFalse(DefinitionReportCache.TryGet(draft.Path, out _));
        }

        [Test]
        public void ApproveIsRefusedWhenTheDestinationExists() {
            var existing = _folder.Create("Clash", "clash", 1, _folder.Subfolder("Content"));
            var draft = DefinitionDrafts.Create<FixtureDefinition>("Clash", definition => definition.title = "draft",
                _settings);
            StringAssert.Contains("exists already", RunAuthoring("core approve asset:" + draft.Path + " --to " +
                _folder.Path + "/Content --dry-run"));
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content", _settings, out _,
                out var refusal));
            StringAssert.Contains("exists already", refusal);
            Assert.AreEqual("clash", existing.title);
        }

        [Test]
        public void ApproveOfARevisionCarriesAManagedReferenceListOverTheOriginal() {
            var original = Layered("Strata", _folder.Subfolder("Content"), "bedrock", "clay", "loam");
            var originalPath = AssetDatabase.GetAssetPath(original);
            var revision =
                (FixtureLayeredDefinition)DefinitionDrafts.Revise(original, _settings, out var refusal).Asset;
            Assert.IsNull(refusal);
            Assert.AreEqual(3, revision.layers.Count);
            revision.layers.RemoveAt(1);
            revision.layers[1].weight = 9;
            EditorUtility.SetDirty(revision);
            AssetDatabase.SaveAssets();

            Assert.IsTrue(DefinitionDrafts.TryApprove(revision, null, _settings, out var approvedPath, out refusal),
                refusal);
            Assert.AreEqual(originalPath, approvedPath);
            var reloaded = AssetDatabase.LoadMainAssetAtPath(originalPath) as FixtureLayeredDefinition;
            Assert.AreEqual(2, reloaded.layers.Count);
            Assert.AreEqual("bedrock", reloaded.layers[0].label);
            Assert.AreEqual(0, reloaded.layers[0].weight);
            Assert.AreEqual("loam", reloaded.layers[1].label);
            Assert.AreEqual(9, reloaded.layers[1].weight);
            StringAssert.DoesNotContain("clay", System.IO.File.ReadAllText(originalPath));
        }

        [Test]
        public void ReviseCopiesAnApprovedDefinitionIntoTheDraftsWithItsReport() {
            var original = _folder.Create("Basalt", "basalt", 2, _folder.Subfolder("Content"));
            var originalPath = AssetDatabase.GetAssetPath(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.IsNull(refusal);
            Assert.AreEqual(_folder.Path + "/Drafts/Basalt-revision.asset", draft.Path);
            Assert.AreEqual("basalt", ((FixtureDefinition)draft.Asset).title);
            Assert.AreNotSame(original, draft.Asset);
            Assert.IsTrue(draft.IsRevision);
            Assert.AreEqual(originalPath, draft.OriginalPath);
            Assert.IsFalse(draft.Run.HasErrors);
            Assert.AreEqual(draft.Path, draft.Run.Subject);
            Assert.IsTrue(DefinitionDrafts.IsDraft(draft.Asset, _settings));
            Assert.IsTrue(DefinitionDrafts.IsRevision(draft.Asset, _settings, out var found));
            Assert.AreEqual(originalPath, found);
            Assert.IsFalse(DefinitionDrafts.IsRevision(original, _settings, out _));
            Assert.AreEqual(originalPath, AssetDatabase.GetAssetPath(original));
            var listed = DefinitionDrafts.List(_settings);
            Assert.AreEqual(1, listed.Count);
            Assert.AreEqual(originalPath, listed[0].OriginalPath);
        }

        [Test]
        public void ReviseIsRefusedWhileTheRevisionExistsAndForADraftOrAPlainAsset() {
            var original = _folder.Create("Gneiss", "gneiss", 2);
            var first = DefinitionDrafts.Revise(original, _settings, out _);
            Assert.IsNull(DefinitionDrafts.Revise(original, _settings, out var again));
            StringAssert.Contains(first.Path + " exists already", again);
            Assert.IsNull(DefinitionDrafts.Revise(first.Asset, _settings, out var ofDraft));
            StringAssert.Contains("is in the drafts folder", ofDraft);
            var plain = ScriptableObject.CreateInstance<FixturePlainAsset>();
            AssetDatabase.CreateAsset(plain, _folder.Path + "/Plain.asset");
            Assert.IsNull(DefinitionDrafts.Revise(plain, _settings, out var ofPlain));
            StringAssert.Contains("does not implement IAuthoredDefinition", ofPlain);
            Assert.AreEqual(1, DefinitionDrafts.List(_settings).Count);
        }

        [Test]
        public void ApproveOfARevisionWritesOverTheOriginalAndKeepsItsGuid() {
            var original = _folder.Create("Marble", "marble", 2, _folder.Subfolder("Content"));
            var originalPath = AssetDatabase.GetAssetPath(original);
            var guid = AssetDatabase.AssetPathToGUID(originalPath);
            var draft = DefinitionDrafts.Revise(original, _settings, out _);
            ((FixtureDefinition)draft.Asset).title = "polished marble";
            EditorUtility.SetDirty(draft.Asset);
            AssetDatabase.SaveAssets();

            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out var path, out var refusal),
                refusal);
            Assert.AreEqual(originalPath, path);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual("polished marble", original.title);
            Assert.AreEqual("Marble", original.name);
            Assert.IsNull(AssetDatabase.LoadMainAssetAtPath(draft.Path));
            Assert.AreEqual(0, DefinitionDrafts.List(_settings).Count);
            Assert.IsFalse(DefinitionReportCache.TryGet(draft.Path, out _));
        }

        [Test]
        public void ApproveOfARevisionOfAStableIdAssetKeepsTheOriginalsIdAndTakesTheRevisionsContent() {
            var original = ScriptableObject.CreateInstance<FixtureStableIdDefinition>();
            original.title = "granite";
            original.threshold = 2;
            original.rowIds = new[] { StableId.Mint(), StableId.Mint() };
            var originalPath = _folder.Subfolder("Content") + "/Granite.asset";
            AssetDatabase.CreateAsset(original, originalPath);
            AssetDatabase.SaveAssets();
            var originalId = original.Id;
            var guid = AssetDatabase.AssetPathToGUID(originalPath);
            Assert.IsFalse(originalId.IsNone);

            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.IsNull(refusal);
            var revision = (FixtureStableIdDefinition)draft.Asset;
            Assert.AreNotEqual(originalId, revision.Id, "the revision kept the original's id");
            CollectionAssert.AreEqual(original.rowIds, revision.rowIds);
            Assert.AreNotEqual(guid, AssetDatabase.AssetPathToGUID(draft.Path));
            var changedRow = StableId.Mint();
            revision.rowIds[1] = changedRow;
            revision.title = "polished granite";
            revision.threshold = 5;
            EditorUtility.SetDirty(revision);
            AssetDatabase.SaveAssets();

            var suspension = Log.SuspendSinks();
            var sink = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(sink, null, LogLevel.Verbose);

            try {
                Assert.IsTrue(DefinitionDrafts.TryApprove(revision, null, _settings, out var path, out refusal),
                    refusal);
                Assert.AreEqual(originalPath, path);
            }
            finally {
                Log.RemoveSink(sink);
                suspension.Dispose();
            }

            var messages = string.Join("\n", sink.Entries.Select(entry => entry.Level + " " + entry.Message));
            Assert.AreEqual(0, sink.CountOf(LogLevel.Error), messages);
            Assert.AreEqual(0, sink.CountOf(LogLevel.Warning), messages);
            var reloaded = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(originalPath);
            Assert.AreEqual(originalId, reloaded.Id, "the original lost its id");
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(originalPath));
            Assert.AreEqual("polished granite", reloaded.title);
            Assert.AreEqual(5, reloaded.threshold);
            Assert.AreEqual("Granite", reloaded.name);
            Assert.AreEqual(changedRow, reloaded.rowIds[1]);
            StringAssert.Contains("value: " + originalId.Value.ToString(CultureInfo.InvariantCulture) + "\n",
                File.ReadAllText(originalPath).Replace("\r", string.Empty));
            Assert.IsNull(AssetDatabase.LoadMainAssetAtPath(draft.Path));
        }

        [Test]
        public void ApproveOfARevisionIsRefusedWhileItHasAnErrorOrWithAFolder() {
            var original = _folder.Create("Slate", "slate", 2);
            var draft = DefinitionDrafts.Revise(original, _settings, out _);
            ((FixtureDefinition)draft.Asset).title = string.Empty;
            EditorUtility.SetDirty(draft.Asset);
            AssetDatabase.SaveAssets();

            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out var path, out var refusal));
            Assert.IsNull(path);
            StringAssert.Contains("1 error finding", refusal);
            StringAssert.Contains(FixtureDefinition.TitleEmptyCode, refusal);
            Assert.AreEqual("slate", original.title);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content", _settings, out _,
                out var withFolder));
            StringAssert.Contains("approve it without a folder", withFolder);
            Assert.AreEqual(draft.Path, AssetDatabase.GetAssetPath(draft.Asset));
        }

        [Test]
        public void ApproveOfARevisionWhoseOriginalWasDeletedIsRefused() {
            var original = _folder.Create("Chalk", "chalk", 2);
            var originalPath = AssetDatabase.GetAssetPath(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out _);
            AssetDatabase.DeleteAsset(originalPath);

            Assert.IsTrue(DefinitionDrafts.IsRevision(draft.Asset, _settings, out var found));
            Assert.IsNull(found);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out var refusal));
            StringAssert.Contains("is a revision of Chalk, which no longer exists outside the drafts folder", refusal);
            Assert.AreEqual(draft.Path, AssetDatabase.GetAssetPath(draft.Asset));
        }

        [Test]
        public void ReviseIsRefusedWhenTwoOriginalsShareTheNameAndTypeAndNamesBoth() {
            var first = _folder.Create("Chert", "chert", 2, _folder.Subfolder("North"));
            var second = _folder.Create("Chert", "chert", 3, _folder.Subfolder("South"));

            Assert.IsNull(DefinitionDrafts.Revise(first, _settings, out var refusal));
            StringAssert.Contains("shares its name with another FixtureDefinition", refusal);
            StringAssert.Contains(AssetDatabase.GetAssetPath(first), refusal);
            StringAssert.Contains(AssetDatabase.GetAssetPath(second), refusal);
            Assert.AreEqual(0, DefinitionDrafts.List(_settings).Count);
        }

        [Test]
        public void ReviseRecognisesAnOriginalInAnImmutablePackage() {
            Assert.IsTrue(DefinitionDrafts.IsInImmutablePackage("Packages/com.unity.test-framework/package.json"));
            Assert.IsFalse(DefinitionDrafts.IsInImmutablePackage("Packages/com.spellboundstudios.core/package.json"));
            Assert.IsFalse(DefinitionDrafts.IsInImmutablePackage(_folder.Path + "/Ore.asset"));
            var packaged = AssetDatabase.LoadMainAssetAtPath(
                    "Packages/com.spellboundstudios.core/Tests/Editor/AuthoringFixture/Assets/PackagedFixture.asset")
                as ScriptableObject;
            Assert.IsNotNull(packaged);
            Assert.IsTrue(DefinitionAssets.IsDefinition(packaged));
            Assert.IsFalse(DefinitionDrafts.CanRevise(packaged, _settings, out _, out var refusal));
            StringAssert.Contains("under Assets", refusal);
        }

        [Test]
        public void MovingTheOriginalIntoAPackageBlocksApproval() {
            var original = CreateAssembly();
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var path = AssetDatabase.GetAssetPath(original);
            var target = "Packages/com.spellboundstudios.core/Tests/Editor/AuthoringFixture/Assets/"
                         + Guid.NewGuid().ToString("N") + ".asset";
            Assert.IsEmpty(AssetDatabase.MoveAsset(path, target));
            try {
                var before = DiskHash(original);
                var draftHash = DiskHash(draft.Asset);
                var preview = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
                Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
                StringAssert.Contains("under Assets", preview);
                StringAssert.Contains("under Assets", refusal);
                Assert.AreEqual(before, DiskHash(original));
                Assert.AreEqual(draftHash, DiskHash(draft.Asset));
            }
            finally {
                Assert.IsEmpty(AssetDatabase.MoveAsset(target, path));
            }
        }

        [Test]
        public void MixedSerializationCannotSilentlyDropAnObsoletePartField() {
            var original = CreateAssembly();
            var path = AssetDatabase.GetAssetPath(original);
            var text = File.ReadAllText(path);
            StringAssert.Contains("threshold:", text);
            File.WriteAllText(path, text.Replace("threshold:", "formerThreshold:"));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            original = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            var before = DiskHash(original);
            var previous = EditorSettings.serializationMode;
            try {
                EditorSettings.serializationMode = SerializationMode.Mixed;
                var report = new DefinitionValidationRunner().ValidateAsset(original);
                Assert.IsFalse(report.HasErrors);
                StringAssert.Contains("core.scan-unavailable", report.Report.ToText());
                Assert.IsFalse(DefinitionDrafts.CanRevise(original, _settings, out _, out var refusal));
                StringAssert.Contains("core.scan-unavailable", refusal);
                Assert.AreEqual(before, DiskHash(original));
            }
            finally {
                EditorSettings.serializationMode = previous;
            }
            Assert.IsFalse(DefinitionDrafts.CanRevise(original, _settings, out _, out var reason));
            StringAssert.Contains("formerThreshold", reason);
            File.WriteAllText(path, text);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            original = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            Assert.IsTrue(DefinitionDrafts.CanRevise(original, _settings, out _, out reason), reason);
        }

        [Test]
        public void DirtyDraftPartWithAnUnmatchedStoredSectionIsNotAnAddition() {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[0];
            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(part, out _, out long id));
            var text = File.ReadAllText(draft.Path);
            StringAssert.Contains("&" + id, text);
            part.threshold++;
            EditorUtility.SetDirty(part);
            try {
                File.WriteAllText(draft.Path, text.Replace("&" + id, "&0"));
                var saved = DiskHash(draft.Asset);
                Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
                StringAssert.Contains("core.scan-unavailable", refusal);
                Assert.AreEqual(saved, DiskHash(draft.Asset));
                Assert.AreEqual(before, DiskHash(original));
            }
            finally {
                File.WriteAllText(draft.Path, text);
            }
        }

        [Test]
        public void MissingStoredPartSectionBlocksRevision() {
            var original = CreateAssembly();
            var path = AssetDatabase.GetAssetPath(original);
            var bytes = File.ReadAllBytes(path);
            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(original.parts[0], out _, out long id));
            var text = File.ReadAllText(path);
            StringAssert.Contains("&" + id, text);
            try {
                File.WriteAllText(path, text.Replace("&" + id, "&0"));
                Assert.IsFalse(DefinitionDrafts.CanRevise(original, _settings, out _, out var refusal));
                StringAssert.Contains("core.scan-unavailable", refusal);
            }
            finally {
                File.WriteAllBytes(path, bytes);
            }
        }

        [Test]
        public void ApproveOfARevisionIsRefusedWhenASecondOriginalAppearsAfterTheRevise() {
            var first = _folder.Create("Flint", "flint", 2, _folder.Subfolder("North"));
            var draft = DefinitionDrafts.Revise(first, _settings, out _);
            var second = _folder.Create("Flint", "flint", 3, _folder.Subfolder("South"));

            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out var refusal));
            StringAssert.Contains("a name 2 definitions share", refusal);
            StringAssert.Contains(AssetDatabase.GetAssetPath(first), refusal);
            StringAssert.Contains(AssetDatabase.GetAssetPath(second), refusal);
        }

        private FixtureStableIdDefinition CreateAssembly(string name = "Assembly") {
            var original = ScriptableObject.CreateInstance<FixtureStableIdDefinition>();
            original.title = "original";
            AssetDatabase.CreateAsset(original, _folder.Path + "/" + name + ".asset");
            SaveParts(original);
            return original;
        }

        private static FixturePart AddPart(FixtureStableIdDefinition owner, string name) {
            var part = Spellbound.Core.Registries.StableIdAsset.Create<FixturePart>(StableId.Mint());
            part.name = name;
            AssetDatabase.AddObjectToAsset(part, owner);
            owner.parts = owner.parts.Append(part).ToArray();
            EditorUtility.SetDirty(owner);
            EditorUtility.SetDirty(part);
            return part;
        }

        private static void SaveParts(FixtureStableIdDefinition owner) {
            var parent = AddPart(owner, "Parent");
            var child = AddPart(owner, "Child");
            parent.row = StableId.Mint();
            parent.selectedRow = parent.row;
            child.related = parent;
            child.parent = parent.Id;
            owner.rowIds = new[] { parent.Id, child.Id, StableId.Mint() };
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(owner), ImportAssetOptions.ForceUpdate);
        }

        [Test]
        public void CopyingOnePartBetweenDefinitionsKeepsExternalLinks() {
            var source = CreateAssembly();
            var destination = DefinitionDrafts.Create<FixtureStableIdDefinition>("Other", value => value.title = "other",
                _settings).Definition;
            SaveParts(destination);
            var external = source.parts[0];
            destination.parts[1].parent = external.Id;
            destination.parts[1].related = external;
            EditorUtility.SetDirty(destination.parts[1]);
            AssetDatabase.SaveAssets();
            var copy = UnityEngine.Object.Instantiate(external);
            AssetDatabase.AddObjectToAsset(copy, destination);
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(destination), ImportAssetOptions.ForceUpdate);
            Assert.AreNotEqual(external.Id, copy.Id);
            Assert.AreSame(external, destination.parts[1].related);
            Assert.AreEqual(external.Id, destination.parts[1].parent);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ApprovalChecksAuthoredParts(bool revision) {
            var asset = revision
                ? (FixtureStableIdDefinition)DefinitionDrafts.Revise(CreateAssembly(), _settings, out _).Asset
                : DefinitionDrafts.Create<FixtureStableIdDefinition>("Other", value => value.title = "other",
                    _settings).Definition;
            if (!revision)
                SaveParts(asset);
            var path = AssetDatabase.GetAssetPath(asset);
            var folder = revision ? null : _folder.Path + "/Content";
            asset.parts[0].invalid = true;
            EditorUtility.SetDirty(asset.parts[0]);
            AssetDatabase.SaveAssets();
            var preview = RunAuthoring("core approve asset:" + path + (revision ? "" : " --to " + folder) +
                                      " --dry-run");
            StringAssert.Contains("would be refused", preview);
            Assert.IsFalse(DefinitionDrafts.TryApprove(asset, folder, _settings, out _, out var refusal));
            StringAssert.Contains("fixture.invalid-part", refusal);
            Assert.AreSame(asset, AssetDatabase.LoadMainAssetAtPath(path));
        }

        [Test]
        public void RevisionProtectsUnknownStoredPartFields() {
            var original = CreateAssembly();
            var path = AssetDatabase.GetAssetPath(original);
            original.parts[1].threshold = 731;
            EditorUtility.SetDirty(original.parts[1]);
            AssetDatabase.SaveAssets();
            var saved = File.ReadAllText(path);
            StringAssert.Contains("threshold: 731", saved);
            File.WriteAllText(path, saved.Replace("threshold: 731", "priorThreshold: 731"));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            original = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            var before = DiskHash(original);
            var report = new DefinitionValidationRunner(null, null, _settings).ValidateAsset(original);
            StringAssert.Contains("core.unknown-key", report.Report.ToText());
            var allowed = DefinitionDrafts.CanRevise(original, _settings, out _, out var preview);
            var revision = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.IsNull(revision);
            Assert.IsFalse(allowed);
            StringAssert.Contains("core.unknown-key", preview);
            StringAssert.Contains("Child", refusal);
            StringAssert.Contains("priorThreshold", refusal);
            Assert.AreEqual(before, DiskHash(original));
            Assert.IsFalse(File.Exists(DefinitionDrafts.PathFor(original.name + DefinitionDrafts.RevisionSuffix,
                _settings)));
            File.WriteAllText(path, saved);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            original = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            revision = DefinitionDrafts.Revise(original, _settings, out refusal);
            Assert.NotNull(revision, refusal);
            Assert.AreEqual(731, ((FixtureStableIdDefinition)revision.Asset).parts[1].threshold);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ApprovalRejectsLinksThatBecomeSelfReferences(bool preview) {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var parent = original.parts[0];
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var proposal = (FixtureStableIdDefinition)draft.Asset;
            proposal.parts[0].related = parent;
            proposal.parts[0].name = proposal.parts[1].name = "Layer";
            EditorUtility.SetDirty(proposal.parts[1]);
            EditorUtility.SetDirty(proposal.parts[0]);
            AssetDatabase.SaveAssets();
            if (preview) {
                var saved = DiskHash(proposal);
                var output = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
                StringAssert.Contains("would be refused", output);
                StringAssert.Contains("fixture.self-link", output);
                var identifier = GlobalObjectId.GetGlobalObjectIdSlow(proposal.parts[0]).targetObjectId;
                StringAssert.Contains($"Layer [{identifier}]", output);
                Assert.AreEqual(saved, DiskHash(proposal));
            }
            else {
                Assert.IsFalse(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal));
                StringAssert.Contains("fixture.self-link", refusal);
            }
            Assert.AreEqual(before, DiskHash(original));
            Assert.AreSame(parent, original.parts[0]);
            Assert.IsNull(parent.related);
            Assert.AreSame(proposal, AssetDatabase.LoadMainAssetAtPath(draft.Path));
            Assert.AreSame(parent, proposal.parts[0].related);
            proposal.parts[0].related = original.parts[1];
            EditorUtility.SetDirty(proposal.parts[0]);
            Assert.IsTrue(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal), refusal);
            Assert.AreSame(original.parts[1], parent.related);
        }

        [TestCase("core drafts")]
        [TestCase("core validate --drafts")]
        public void DraftReportsPreserveOwnedErrors(string command) {
            var draft = DefinitionDrafts.Revise(CreateAssembly(), _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[0];
            part.invalid = true;
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
            StringAssert.Contains("fixture.invalid-part", refusal);
            var output = RunAuthoring(command);
            Assert.IsTrue(DefinitionReportCache.TryGet(draft.Path, out var run), output);
            StringAssert.Contains("fixture.invalid-part", run.Report.ToText(), output);
            StringAssert.Contains("1 error", output);
            Assert.IsTrue(DefinitionDrafts.List(_settings).Single().Run.HasErrors);
        }

        [Test]
        public void ListingAnOwnedRevisionWithAnUnsupportedPartStillListsAllDrafts() {
            var draft = DefinitionDrafts.Revise(CreateAssembly(), _settings, out _);
            AddSubAsset(draft.Asset);
            DefinitionDrafts.Create<FixtureDefinition>("Other", value => value.title = "other", _settings);
            Assert.AreEqual(2, DefinitionDrafts.List(_settings).Count);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out var refusal));
            StringAssert.Contains("unsupported", refusal);
        }

        [Test]
        public void ApprovingAPartCannotMoveItsOwner() {
            var draft = DefinitionDrafts.Create<FixtureStableIdDefinition>("Other", value => value.title = "other",
                _settings);
            SaveParts(draft.Definition);
            var destination = _folder.Path + "/Content";
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Definition.parts[0], destination, _settings,
                out _, out var refusal));
            Assert.AreSame(draft.Asset, AssetDatabase.LoadMainAssetAtPath(draft.Path), refusal);
            StringAssert.Contains("main asset", refusal);
        }

        [Test]
        public void CopyingOnePartLeavesExistingLinksAlone() {
            var original = CreateAssembly();
            var parent = original.parts[0];
            var copy = UnityEngine.Object.Instantiate(parent);
            AssetDatabase.AddObjectToAsset(copy, original);
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(original), ImportAssetOptions.ForceUpdate);
            Assert.AreNotEqual(parent.Id, copy.Id);
            Assert.AreEqual(parent.Id, original.parts[1].parent);
            Assert.AreEqual(parent.Id, original.rowIds[0]);
            Assert.AreSame(parent, original.parts[1].related);
        }

        [Test]
        public void RevisionKeepsRowsRenewedByIndependentCopies() {
            var original = CreateAssembly();
            var row = original.parts[0].row;
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var revision = (FixtureStableIdDefinition)draft.Asset;
            Assert.AreEqual(row, revision.parts[0].row);
            revision.parts[0].name = "Renamed";
            EditorUtility.SetDirty(revision.parts[0]);
            Assert.IsTrue(DefinitionDrafts.TryApprove(revision, null, _settings, out _, out refusal), refusal);
            Assert.AreEqual(row, original.parts[0].row);
        }

        [Test]
        public void ApprovalProtectsStoredFieldsOnAddedStableParts() {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = Spellbound.Core.Registries.StableIdAsset.Create<StableIdRowsTestAsset>(StableId.Mint());
            part.name = "Rows";
            part.rows.Add(new StableIdTestRow { id = StableId.Mint(), label = "Oak" });
            AssetDatabase.AddObjectToAsset(part, draft.Asset);
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var saved = File.ReadAllText(draft.Path);
            StringAssert.Contains("rows:", saved);
            File.WriteAllText(draft.Path, saved.Replace("rows:", "previousRows:"));
            AssetDatabase.ImportAsset(draft.Path, ImportAssetOptions.ForceUpdate);
            var proposal = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(draft.Path);
            var bytes = File.ReadAllBytes(draft.Path);
            var preview = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            Assert.IsFalse(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal), preview);
            StringAssert.Contains("previousRows", preview);
            StringAssert.Contains("core.unknown-key", refusal);
            Assert.AreEqual(before, DiskHash(original));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(draft.Path));
            File.WriteAllText(draft.Path, saved);
            AssetDatabase.ImportAsset(draft.Path, ImportAssetOptions.ForceUpdate);
            proposal = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(draft.Path);
            Assert.IsTrue(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal), refusal);
            var added = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(original))
                .OfType<StableIdRowsTestAsset>().Single();
            Assert.AreEqual("Oak", added.rows.Single().label);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DestinationErrorsRefuseApproval(bool blockReturn) {
            var draft = DefinitionDrafts.Create<FixtureStableIdDefinition>("Moved", value => value.title = "Moved",
                _settings);
            var part = AddPart(draft.Definition, "Layer");
            part.threshold = 731;
            AssetDatabase.SaveAssets();
            var guid = AssetDatabase.AssetPathToGUID(draft.Path);
            var folder = _folder.Path + "/Content";
            var destination = folder + "/Moved.asset";
            RevisionDeletion.BlockedDestination = blockReturn ? draft.Path : null;
            try {
                Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, folder, _settings, out var path,
                    out var reason));
                Assert.IsNull(path);
                StringAssert.Contains("fixture.destination", reason);
                if (blockReturn) {
                    StringAssert.Contains(destination, reason);
                    Assert.AreEqual(destination, AssetDatabase.GUIDToAssetPath(guid));
                    Assert.IsTrue(DefinitionReportCache.TryGet(destination, out var invalid) && invalid.HasErrors);
                    return;
                }
                Assert.AreEqual(draft.Path, AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsFalse(DefinitionReportCache.TryGet(destination, out _));
                Assert.IsTrue(DefinitionReportCache.TryGet(draft.Path, out var restored) && !restored.HasErrors);
                Assert.AreSame(part, draft.Definition.parts.Single());
                part.threshold = 0;
                EditorUtility.SetDirty(part);
                Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, folder, _settings, out _, out reason), reason);
            }
            finally {
                RevisionDeletion.BlockedDestination = null;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExternalPartInstructionsReviseTheContainingFile(bool preview) {
            var original = CreateAssembly();
            var mountain = ScriptableObject.CreateInstance<FixtureStableIdDefinition>();
            mountain.title = "Mountain";
            var path = _folder.Path + "/Mountain.asset";
            AssetDatabase.CreateAsset(mountain, path);
            original.parts[0].related = AddPart(mountain, "Layer");
            EditorUtility.SetDirty(original.parts[0]);
            _folder.Create("Layer", "unrelated", 1);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core revise asset:" + AssetDatabase.GetAssetPath(original) +
                                     (preview ? " --dry-run" : ""));
            StringAssert.Contains("core revise asset:" + path, output);
            StringAssert.DoesNotContain("core revise asset:Layer", output);
            StringAssert.Contains("would be copied", RunAuthoring("core revise asset:" + path + " --dry-run"));
        }

        private string RunAuthoring(string line) {
            var host = new OperationHost(new OperationCatalog(() => new[] {
                typeof(OperationHost).Assembly, typeof(AuthoringOperations).Assembly
            }), () => _settings);
            var approver = new OperationCaller("window", OperationAudiences.Developer, OperationAudiences.Approver);
            return host.Run(line, approver, ObservationContext.Discard).Result.Text;
        }

        [Test]
        public void ApprovalPreviewRefusesMissingParts() {
            var original = CreateAssembly();
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var revision = (FixtureStableIdDefinition)draft.Asset;
            UnityEngine.Object.DestroyImmediate(revision.parts[1], true);
            revision.parts = new[] { revision.parts[0] };
            EditorUtility.SetDirty(revision);
            AssetDatabase.SaveAssetIfDirty(revision);
            var preview = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            StringAssert.Contains("would be refused", preview);
            Assert.IsFalse(DefinitionDrafts.TryApprove(revision, null, _settings, out _, out refusal));
            StringAssert.Contains(refusal, preview);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RevisionNamesExternalDefinitionsHeldByParts(bool preview) {
            var original = CreateAssembly();
            original.parts[1].external = _folder.Create("External", "external", 2);
            EditorUtility.SetDirty(original.parts[1]);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core revise asset:" + AssetDatabase.GetAssetPath(original) +
                                     (preview ? " --dry-run" : ""));
            StringAssert.Contains("asset:External", output);
            StringAssert.Contains("Child.external", output);
        }

        [Test]
        public void DuplicatedPartsKeepTheirReferencesInsideTheCopy() {
            var original = CreateAssembly();
            var path = _folder.Path + "/Copy.asset";
            Assert.IsTrue(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), path));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var copy = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            Assert.AreNotEqual(original.Id, copy.Id);
            Assert.AreNotEqual(original.parts[0].row, copy.parts[0].row);
            Assert.AreEqual(copy.parts[0].row, copy.parts[0].selectedRow);
            CollectionAssert.AreEqual(new[] { copy.parts[0].Id, copy.parts[1].Id, original.rowIds[2] }, copy.rowIds);
            Assert.AreNotEqual(original.parts[0].Id, copy.parts[0].Id);
            Assert.AreEqual(copy.parts[0].Id, copy.parts[1].parent);
            Assert.AreSame(copy.parts[0], copy.parts[1].related);
            Assert.AreEqual(original.parts[0].Id, original.parts[1].parent);
        }

        [Test]
        public void ApprovingOwnedPartsKeepsOriginalIdentitiesAfterReorderingAndAdding() {
            var draft = DefinitionDrafts.Create<FixtureStableIdDefinition>("Assembly", value => value.title = "assembly",
                _settings);
            SaveParts(draft.Definition);
            var parent = draft.Definition.parts[0];
            var child = draft.Definition.parts[1];
            var id = parent.Id;
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content", _settings,
                out var path, out var refusal), refusal);
            var original = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            var revision = DefinitionDrafts.Revise(original, _settings, out refusal);
            Assert.IsNotNull(revision, refusal);
            var edited = (FixtureStableIdDefinition)revision.Asset;
            Assert.AreNotEqual(id, edited.parts[0].Id);
            Assert.AreEqual(edited.parts[0].Id, edited.parts[1].parent);
            Assert.AreSame(edited.parts[0], edited.parts[1].related);
            edited.parts[0].name = "Renamed";
            EditorUtility.SetDirty(edited.parts[0]);
            System.Array.Reverse(edited.parts);
            var added = AddPart(edited, "Added");
            added.related = edited.parts[1];
            added.parent = edited.parts[1].Id;
            Assert.AreEqual("Parent", parent.name);
            Assert.IsTrue(DefinitionDrafts.TryApprove(edited, null, _settings, out _, out refusal), refusal);
            var saved = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path);
            Assert.AreEqual(3, saved.parts.Length);
            Assert.AreEqual(id, saved.rowIds[0]);
            Assert.AreSame(child, saved.parts[0]);
            Assert.AreSame(parent, saved.parts[1]);
            Assert.AreEqual("Renamed", parent.name);
            Assert.AreEqual(id, parent.Id);
            Assert.AreEqual(id, child.parent);
            Assert.AreEqual(id, saved.parts[2].parent);
            Assert.AreSame(parent, saved.parts[2].related);
            Assert.AreEqual(path, AssetDatabase.GetAssetPath(saved.parts[2]));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ApprovalRefusesALinkToAnotherRevisionBeforeItCanDisappear(bool byIdentity, bool moved) {
            var original = CreateAssembly();
            var other = CreateAssembly("Mountain");
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var external = DefinitionDrafts.Revise(other, _settings, out refusal);
            Assert.NotNull(external, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[0];
            var target = ((FixtureStableIdDefinition)external.Asset).parts[0];
            if (byIdentity)
                part.parent = target.Id;
            else
                part.related = target;
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var targetPath = moved ? _folder.Path + "/Moved.asset" : external.Path;
            if (moved)
                Assert.IsEmpty(AssetDatabase.MoveAsset(external.Path, targetPath));
            var preview = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal), preview);
            StringAssert.Contains(targetPath, refusal);
            StringAssert.Contains(byIdentity ? "Parent.parent" : "Parent.related", refusal);
            StringAssert.Contains(refusal, preview);
            Assert.AreEqual(before, DiskHash(original));
            if (moved)
                Assert.IsEmpty(AssetDatabase.MoveAsset(targetPath, external.Path));
            part.parent = other.parts[0].Id;
            part.related = other.parts[0];
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal), refusal);
            Assert.IsTrue(DefinitionDrafts.TryApprove(external.Asset, null, _settings, out _, out refusal), refusal);
            Assert.AreSame(other.parts[0], original.parts[0].related);
            Assert.AreEqual(other.parts[0].Id, original.parts[0].parent);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ApprovingTheTargetFirstKeepsAnIncomingDraftLink(bool byIdentity, bool moved) {
            var original = CreateAssembly();
            var other = CreateAssembly("Mountain");
            var source = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(source, refusal);
            var target = DefinitionDrafts.Revise(other, _settings, out refusal);
            Assert.NotNull(target, refusal);
            var part = ((FixtureStableIdDefinition)source.Asset).parts[0];
            var temporary = ((FixtureStableIdDefinition)target.Asset).parts[0];
            if (byIdentity)
                part.parent = temporary.Id;
            else
                part.related = temporary;
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var sourcePath = moved ? _folder.Path + "/Moved.asset" : source.Path;
            if (moved)
                Assert.IsEmpty(AssetDatabase.MoveAsset(source.Path, sourcePath));
            var before = DiskHash(other);
            var preview = RunAuthoring("core approve asset:" + target.Path + " --dry-run");
            Assert.IsFalse(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal), preview);
            StringAssert.Contains(sourcePath, refusal);
            StringAssert.Contains(byIdentity ? "Parent.parent" : "Parent.related", refusal);
            StringAssert.Contains(refusal, preview);
            Assert.AreEqual(before, DiskHash(other));
            Assert.IsTrue(temporary != null);
            if (moved)
                Assert.IsEmpty(AssetDatabase.MoveAsset(sourcePath, source.Path));
            part.parent = other.parts[0].Id;
            part.related = other.parts[0];
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            Assert.IsTrue(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal), refusal);
            Assert.IsTrue(DefinitionDrafts.TryApprove(source.Asset, null, _settings, out _, out refusal), refusal);
            Assert.AreSame(other.parts[0], original.parts[0].related);
            Assert.AreEqual(other.parts[0].Id, original.parts[0].parent);
        }

        [Test]
        public void ApprovalLeavesAnUnrelatedUnsavedAdditionAloneButChecksItsLiveLinks() {
            var first = CreateAssembly();
            var other = CreateAssembly("Mountain");
            var target = DefinitionDrafts.Revise(first, _settings, out var refusal);
            Assert.NotNull(target, refusal);
            var source = DefinitionDrafts.Revise(other, _settings, out refusal);
            Assert.NotNull(source, refusal);
            var owner = (FixtureStableIdDefinition)source.Asset;
            var before = DiskHash(owner);
            var added = AddPart(owner, "Summit");
            added.parent = ((FixtureStableIdDefinition)target.Asset).parts[0].Id;
            Assert.IsFalse(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal));
            StringAssert.Contains("Summit.parent", refusal);
            added.parent = owner.parts[0].Id;
            EditorUtility.SetDirty(added);
            var preview = RunAuthoring("core approve asset:" + target.Path + " --dry-run");
            StringAssert.Contains("would be written over", preview);
            Assert.IsTrue(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal), refusal);
            Assert.AreEqual(before, DiskHash(owner));
            Assert.IsTrue(EditorUtility.IsDirty(added));
            Assert.AreSame(added, owner.parts[2]);
            Assert.AreEqual(owner.parts[0].Id, added.parent);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void IncomingLinkCorrectionMustBeSavedBeforeTargetApproval(bool byIdentity) {
            var original = CreateAssembly();
            var other = CreateAssembly("Mountain");
            var source = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(source, refusal);
            var target = DefinitionDrafts.Revise(other, _settings, out refusal);
            Assert.NotNull(target, refusal);
            var part = ((FixtureStableIdDefinition)source.Asset).parts[0];
            var temporary = ((FixtureStableIdDefinition)target.Asset).parts[0];
            if (byIdentity)
                part.parent = temporary.Id;
            else
                part.related = temporary;
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var saved = DiskHash(source.Asset);
            var before = DiskHash(other);
            part.parent = other.parts[0].Id;
            part.related = other.parts[0];
            EditorUtility.SetDirty(part);
            var preview = RunAuthoring("core approve asset:" + target.Path + " --dry-run");
            Assert.IsFalse(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal), preview);
            StringAssert.Contains(source.Path, refusal);
            StringAssert.Contains("save", refusal);
            StringAssert.Contains(refusal, preview);
            Assert.AreEqual(saved, DiskHash(source.Asset));
            Assert.AreEqual(before, DiskHash(other));
            Assert.IsTrue(EditorUtility.IsDirty(part));
            Assert.IsTrue(temporary != null);
            AssetDatabase.SaveAssets();
            part.name = "Renamed";
            EditorUtility.SetDirty(part);
            Assert.IsTrue(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal), refusal);
            Assert.IsTrue(EditorUtility.IsDirty(part));
        }

        [Test]
        public void ApprovalProtectsAnIncomingIdentityInANewDraftArray() {
            var target = DefinitionDrafts.Revise(CreateAssembly(), _settings, out var refusal);
            Assert.NotNull(target, refusal);
            var part = ((FixtureStableIdDefinition)target.Asset).parts[0];
            var source = DefinitionDrafts.Create<FixtureStableIdDefinition>("Mountain", asset => {
                asset.title = "Mountain";
                asset.rowIds = new[] { StableId.Mint(), part.Id };
            }, _settings);
            Assert.IsFalse(DefinitionDrafts.TryApprove(target.Asset, null, _settings, out _, out refusal));
            StringAssert.Contains(source.Path, refusal);
            StringAssert.Contains("rowIds[1]", refusal);
        }

        [Test]
        public void ValidationFindsAuthoredPartsInsidePlainContainers() {
            var container = ScriptableObject.CreateInstance<FixturePlainAsset>();
            var path = _folder.Path + "/Container.asset";
            AssetDatabase.CreateAsset(container, path);
            var part = ScriptableObject.CreateInstance<FixturePart>();
            part.name = "Layer";
            part.invalid = true;
            AssetDatabase.AddObjectToAsset(part, container);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            foreach (var target in new[] { path, _folder.Path }) {
                var output = RunAuthoring("core validate --path " + target);
                StringAssert.Contains("fixture.invalid-part", output);
                StringAssert.Contains("Layer", output);
            }
            CollectionAssert.Contains(DefinitionAssets.FindAll(), path);
            CollectionAssert.Contains(DefinitionSaveWatcher.DefinitionPathsAmong(new[] { path }), path);
        }

        [Test]
        public void RevisionDistinguishesSiblingFieldsWithTheSameName() {
            var original = CreateAssembly();
            foreach (var part in original.parts) {
                part.external = _folder.Create(part.name, part.name, 2);
                part.name = "Layer";
                EditorUtility.SetDirty(part);
            }
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core revise asset:" + AssetDatabase.GetAssetPath(original) + " --dry-run");
            foreach (var part in original.parts) {
                var identifier = GlobalObjectId.GetGlobalObjectIdSlow(part).targetObjectId;
                var line = output.Split('\n').Single(text => text.Contains("asset:" + part.external.name));
                StringAssert.Contains($"[{identifier}] Layer.external", line);
            }
        }

        [Test]
        public void EditingDropsSavedFindingsAndTimingsForARemovedAddition() {
            var draft = DefinitionDrafts.Revise(CreateAssembly(), _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var owner = (FixtureStableIdDefinition)draft.Asset;
            var addition = AddPart(owner, "Addition");
            addition.threshold = 732;
            AssetDatabase.SaveAssets();
            var runner = new DefinitionValidationRunner();
            var subject = DefinitionValidationRunner.FindingSubject(addition, draft.Path);
            StringAssert.Contains("fixture.saved", runner.ValidateAsset(owner).Report.ToText());
            owner.parts = owner.parts.Take(2).ToArray();
            UnityEngine.Object.DestroyImmediate(addition, true);
            EditorUtility.SetDirty(owner);
            var scope = ValidationScope.Editing(new BannerSchedule(0, 1000), DateTime.Now);
            var run = runner.ValidateAsset(owner, scope);
            StringAssert.DoesNotContain("fixture.saved", run.Report.ToText());
            Assert.IsFalse(run.Timings.Any(timing => timing.Asset == subject));
        }

        [Test]
        public void EditingTheOwnerRefreshesPartErrors() {
            var original = CreateAssembly();
            var runner = new DefinitionValidationRunner();
            original.parts[0].invalid = true;
            Assert.IsTrue(runner.ValidateAsset(original).HasErrors);
            original.title = "updated";
            var scope = ValidationScope.Editing(new BannerSchedule(0, 1000), DateTime.Now);
            var report = runner.ValidateAsset(original, scope);
            StringAssert.Contains("fixture.invalid-part", report.Report.ToText());
            original.parts[0].invalid = false;
            Assert.IsFalse(runner.ValidateAsset(original, scope).HasErrors);
        }

        [Test]
        public void RunningChecksOnAPartRefreshesTheFileReport() {
            var original = CreateAssembly();
            var path = AssetDatabase.GetAssetPath(original);
            DefinitionReportCache.Forget(path);
            original.parts[0].invalid = true;
            original.parts[1].invalid = true;
            DefinitionInspectorBanner.RunChecks(original.parts[0]);
            Assert.IsTrue(DefinitionReportCache.TryGet(path, out var run));
            StringAssert.Contains("Invalid part Parent", run.Report.ToText());
            StringAssert.Contains("Invalid part Child", run.Report.ToText());
            original.parts[0].invalid = false;
            DefinitionInspectorBanner.RunChecks(original.parts[0]);
            Assert.IsTrue(DefinitionReportCache.TryGet(path, out run));
            StringAssert.DoesNotContain("Invalid part Parent", run.Report.ToText());
            StringAssert.Contains("Invalid part Child", run.Report.ToText());
        }

        [Test]
        public void PreviewChecksPersistentPartsOnSavedAssets() {
            Assert.NotNull(DefinitionCheckRegistry.Default.Find("fixture.persistent-part"));
            var draft = DefinitionDrafts.Revise(CreateAssembly(), _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var output = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            StringAssert.Contains("would be written over", output);
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal), refusal);
        }

        [Test]
        public void ReplacementWithTheSameFileIdentifierCannotOverwriteAnOriginalPart() {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[1];
            var identity = GlobalObjectId.GetGlobalObjectIdSlow(part);
            var text = File.ReadAllText(draft.Path);
            var key = "value: " + part.Id.Value.ToString(CultureInfo.InvariantCulture);
            var replacement = StableId.Mint();
            StringAssert.Contains(key, text);
            File.WriteAllText(draft.Path, text.Replace(key,
                "value: " + replacement.Value.ToString(CultureInfo.InvariantCulture)));
            StableIdAssetLedger.ForgetMemory();
            StableIdAssetLedger.ForgetSession();
            try {
                AssetDatabase.ImportAsset(draft.Path, ImportAssetOptions.ForceUpdate);
                StableIdAssetLedger.ReadProject();
                var edited = AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(draft.Path);
                Assert.AreEqual(identity, GlobalObjectId.GetGlobalObjectIdSlow(edited.parts[1]));
                Assert.AreEqual(replacement, edited.parts[1].Id);
                edited.parts[1].threshold = 55;
                EditorUtility.SetDirty(edited.parts[1]);
                AssetDatabase.SaveAssetIfDirty(edited.parts[1]);
                var proposal = DiskHash(edited);
                var preview = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
                Assert.IsFalse(DefinitionDrafts.TryApprove(edited, null, _settings, out _, out refusal), preview);
                StringAssert.Contains("replaced", preview);
                StringAssert.Contains("replaced", refusal);
                Assert.AreEqual(before, DiskHash(original));
                Assert.AreEqual(proposal, DiskHash(edited));
            }
            finally {
                StableIdAssetLedger.ReadProject();
            }
        }

        [Test]
        public void PreviewRecognisesAPersistenceErrorThatNamesTheOwner() {
            var original = CreateAssembly();
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var proposal = (FixtureStableIdDefinition)draft.Asset;
            proposal.threshold = 734;
            EditorUtility.SetDirty(proposal);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            StringAssert.Contains("would be written over", output);
            Assert.IsTrue(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal), refusal);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RevisionNamesAnExternalPartInsideAnOrdinaryContainer(bool preview) {
            var original = CreateAssembly();
            var container = ScriptableObject.CreateInstance<FixturePlainAsset>();
            var path = _folder.Path + "/Container.asset";
            AssetDatabase.CreateAsset(container, path);
            var part = ScriptableObject.CreateInstance<FixturePart>();
            part.name = "External";
            AssetDatabase.AddObjectToAsset(part, container);
            original.parts[0].related = part;
            EditorUtility.SetDirty(original.parts[0]);
            AssetDatabase.SaveAssets();
            var command = "core revise asset:" + AssetDatabase.GetAssetPath(original);
            var output = RunAuthoring(preview ? command + " --dry-run" : command);
            StringAssert.Contains("Parent.related", output);
            StringAssert.Contains("External", output);
            StringAssert.Contains(path, output);
            StringAssert.DoesNotContain("core revise asset:" + path, output);
        }

        [Test]
        public void PreviewReportsWhenTemporaryValidationCannotCheckAParentIdentity() {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[0];
            part.threshold = 736;
            part.parent = original.parts[0].Id;
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
            StringAssert.Contains("Invalid parent identity", refusal);
            Assert.AreEqual(before, DiskHash(original));
            StringAssert.Contains("cannot verify", output);
        }

        [Test]
        public void PreviewReportsWhenTemporaryValidationCannotCheckALink() {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[0];
            part.threshold = 735;
            part.related = original.parts[0];
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            StringAssert.Contains("cannot verify", output);
            StringAssert.DoesNotContain("would be written over", output);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
            StringAssert.Contains("Invalid self-link", refusal);
            Assert.AreEqual(before, DiskHash(original));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ValidationTimesEachSiblingSeparately(bool editing) {
            var original = CreateAssembly();
            var path = AssetDatabase.GetAssetPath(original);
            var runner = new DefinitionValidationRunner();
            var run = runner.ValidateAsset(original);
            if (editing) {
                var scope = ValidationScope.Editing(new BannerSchedule(0, 1000), DateTime.Now);
                run = runner.ValidateAsset(original, scope);
            }
            Assert.AreEqual(1, run.Assets.Count);
            foreach (var part in original.parts) {
                var subject = DefinitionValidationRunner.FindingSubject(part, path);
                var timings = run.Timings.Where(timing => timing.Asset == subject).ToList();
                Assert.GreaterOrEqual(timings.Count, 3, run.ToText(true));
                StringAssert.Contains(subject, run.ToText(true));
            }
        }

        [Test]
        public void PackageReferenceInstructionsRequireAProjectCopy() {
            var original = CreateAssembly();
            const string path = "Packages/com.spellboundstudios.core/Tests/Editor/AuthoringFixture/Assets/"
                                + "PackagedFixture.asset";
            original.parts[0].external = AssetDatabase.LoadAssetAtPath<FixtureDefinition>(path);
            Assert.NotNull(original.parts[0].external);
            EditorUtility.SetDirty(original.parts[0]);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core revise asset:" + AssetDatabase.GetAssetPath(original) + " --dry-run");
            StringAssert.Contains("PackagedFixture", output);
            StringAssert.Contains("unique name", output);
            StringAssert.DoesNotContain("core revise asset:Packages/", output);
            StringAssert.Contains("under Assets", output);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PreviewDistinguishesPersistenceFromAProjectedSelfLink(bool selfLink) {
            var original = CreateAssembly();
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var part = ((FixtureStableIdDefinition)draft.Asset).parts[0];
            part.threshold = 733;
            if (selfLink)
                part.related = original.parts[0];
            EditorUtility.SetDirty(part);
            AssetDatabase.SaveAssets();
            var output = RunAuthoring("core approve asset:" + draft.Path + " --dry-run");
            StringAssert.DoesNotContain("fixture.unsaved", output);
            StringAssert.Contains(selfLink ? "fixture.self-link" : "would be written over", output);
            Assert.AreEqual(!selfLink, DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal),
                refusal);
        }

        [Test]
        public void RejectedAdditionIdentifiesTheSurvivingDraftPart() {
            var original = CreateAssembly();
            var path = _folder.Subfolder("Content") + "/Assembly.asset";
            Assert.IsEmpty(AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(original), path));
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var proposal = (FixtureStableIdDefinition)draft.Asset;
            var first = AddPart(proposal, "Layer");
            var second = AddPart(proposal, "Layer");
            second.threshold = 731;
            AssetDatabase.SaveAssets();
            var expected = DefinitionValidationRunner.FindingSubject(second, draft.Path);
            var sibling = DefinitionValidationRunner.FindingSubject(first, draft.Path);
            Assert.AreNotEqual(sibling, expected);
            Assert.IsFalse(DefinitionDrafts.TryApprove(proposal, null, _settings, out var approved, out refusal));
            Assert.IsNull(approved);
            Assert.AreEqual(before, DiskHash(original));
            StringAssert.Contains("fixture.destination", refusal);
            StringAssert.Contains(expected, refusal);
            StringAssert.DoesNotContain(sibling, refusal);
            StringAssert.DoesNotContain(path + " / Layer", refusal);
            second.threshold = 1;
            EditorUtility.SetDirty(second);
            Assert.IsTrue(DefinitionDrafts.TryApprove(proposal, null, _settings, out approved, out refusal), refusal);
            Assert.AreEqual(path, approved);
            Assert.AreEqual(4, AssetDatabase.LoadAssetAtPath<FixtureStableIdDefinition>(path).parts.Length);
        }

        [Test]
        public void FailedOwnedApprovalRestoresTheWholeFileAndAllowsRetry() {
            var original = CreateAssembly();
            original.parts[0].invalid = true;
            EditorUtility.SetDirty(original.parts[0]);
            AssetDatabase.SaveAssets();
            Assert.IsTrue(new DefinitionValidationRunner().ValidateAsset(original).HasErrors);
            var before = DiskHash(original);
            var parent = original.parts[0];
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var edited = (FixtureStableIdDefinition)draft.Asset;
            edited.title = "proposal";
            edited.parts[0].invalid = false;
            edited.parts[0].name = "Proposed";
            EditorUtility.SetDirty(edited.parts[0]);
            AddPart(edited, "Extra");
            RevisionDeletion.BlockedPath = draft.Path;
            try {
                Assert.IsFalse(DefinitionDrafts.TryApprove(edited, null, _settings, out _, out refusal));
                StringAssert.Contains("restored", refusal);
                Assert.AreEqual(before, DiskHash(original));
                Assert.AreEqual("original", original.title);
                Assert.AreSame(parent, original.parts[0]);
                Assert.AreEqual("Parent", parent.name);
                Assert.IsTrue(parent.invalid);
                if (DefinitionReportCache.TryGet(AssetDatabase.GetAssetPath(original), out var restored))
                    StringAssert.Contains("fixture.invalid-part", restored.Report.ToText());
                Assert.AreEqual(2, AssetDatabase.LoadAllAssetRepresentationsAtPath(
                    AssetDatabase.GetAssetPath(original)).Length);
            }
            finally {
                RevisionDeletion.BlockedPath = null;
            }
            Assert.IsTrue(DefinitionDrafts.TryApprove(edited, null, _settings, out _, out refusal), refusal);
            Assert.AreEqual("proposal", original.title);
            Assert.IsFalse(parent.invalid);
            Assert.AreEqual(3, original.parts.Length);
        }

        [TestCase("cancel")]
        [TestCase("remove")]
        [TestCase("dirty")]
        public void OwnedRevisionProtectsTheOriginal(string operation) {
            var original = CreateAssembly();
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var edited = (FixtureStableIdDefinition)draft.Asset;
            edited.parts[0].name = "Revised";
            EditorUtility.SetDirty(edited.parts[0]);
            if (operation == "cancel")
                Assert.IsTrue(AssetDatabase.DeleteAsset(draft.Path));
            else {
                if (operation == "remove") {
                    UnityEngine.Object.DestroyImmediate(edited.parts[1], true);
                    edited.parts = new[] { edited.parts[0] };
                    EditorUtility.SetDirty(edited);
                }
                else {
                    original.parts[1].name = "Pending";
                    EditorUtility.SetDirty(original.parts[1]);
                }
                Assert.IsFalse(DefinitionDrafts.TryApprove(edited, null, _settings, out _, out refusal));
                StringAssert.Contains(operation == "remove" ? "Missing" : "unsaved", refusal);
                Assert.IsTrue(File.Exists(draft.Path));
            }
            Assert.AreEqual(before, DiskHash(original));
            Assert.AreEqual("Parent", original.parts[0].name);
            Assert.AreEqual(operation == "dirty" ? "Pending" : "Child", original.parts[1].name);
        }

        [Test]
        public void ReviseAndApproveRefuseAnAssetWithSubAssets() {
            var original = _folder.Create("Bundle", "bundle", 2, _folder.Subfolder("Content"));
            AddSubAsset(original);
            Assert.IsNull(DefinitionDrafts.Revise(original, _settings, out var reviseRefusal));
            StringAssert.Contains("sub-asset", reviseRefusal);
            Assert.AreEqual(0, DefinitionDrafts.List(_settings).Count);

            var draft = DefinitionDrafts.Create<FixtureDefinition>("Packed", definition => definition.title = "packed",
                _settings);
            AddSubAsset(draft.Asset);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content", _settings, out _,
                out var approveRefusal));
            StringAssert.Contains("sub-asset", approveRefusal);
            var host = new OperationHost(new OperationCatalog(() => new[] {
                typeof(OperationHost).Assembly, typeof(AuthoringOperations).Assembly
            }), () => _settings);
            var approver = new OperationCaller("window", OperationAudiences.Developer, OperationAudiences.Approver);
            var previewed = host.Run("core approve asset:" + draft.Path + " --to " + _folder.Path
                                     + "/Content --dry-run", approver, ObservationContext.Discard).Result.Text;
            Assert.AreEqual("previewed: " + draft.Path + " would be refused: " + approveRefusal, previewed);
            Assert.AreEqual(draft.Path, AssetDatabase.GetAssetPath(draft.Asset));
        }

        [Test]
        public void ReviseRefusesAnUnsavedEditWithoutWritingIt() {
            var original = _folder.Create("Unsaved", "saved title", 2, _folder.Subfolder("Content"));
            var before = DiskHash(original);
            original.title = "unsaved title";
            EditorUtility.SetDirty(original);

            Assert.IsNull(DefinitionDrafts.Revise(original, _settings, out var refusal));
            StringAssert.Contains("unsaved", refusal);
            Assert.AreEqual("unsaved title", original.title);
            Assert.IsTrue(EditorUtility.IsDirty(original));
            Assert.AreEqual(before, DiskHash(original));
            Assert.IsEmpty(DefinitionDrafts.List(_settings));
        }

        private static Hash128 DiskHash(ScriptableObject asset) {
            return Hash128.Compute(File.ReadAllBytes(AssetDatabase.GetAssetPath(asset)));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator OnlyTheRequestedAssetsAreWritten() {
            var other = _folder.Create("Other", "saved", 1);
            var before = DiskHash(other);
            other.title = "pending";
            EditorUtility.SetDirty(other);

            void Check(string step) {
                Assert.AreEqual("pending", other.title, step);
                Assert.IsTrue(EditorUtility.IsDirty(other), step);
                Assert.AreEqual(before, DiskHash(other), step);
            }

            var draft = DefinitionDrafts.Create<FixtureDefinition>("Salt", item => item.title = "salt", _settings);
            Check("create");
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Content", _settings,
                out var path, out var refusal), refusal);
            Check("move");
            var original = AssetDatabase.LoadAssetAtPath<FixtureDefinition>(path);
            var revision = DefinitionDrafts.Revise(original, _settings, out refusal);
            Assert.NotNull(revision, refusal);
            Check("revise");
            ((FixtureDefinition)revision.Asset).threshold = 9;
            EditorUtility.SetDirty(revision.Asset);
            Assert.IsTrue(DefinitionDrafts.TryApprove(revision.Asset, null, _settings, out _, out refusal), refusal);
            Assert.AreEqual(9, original.threshold);
            Check("apply");
            yield return null;
            yield return null;
            Check("delayed writes");
        }

        [TestCase("pending")]
        [TestCase("saved")]
        [TestCase("disk")]
        [TestCase("replacement")]
        [TestCase("readonly")]
        public void ApprovalKeepsARevisionWhenTheOriginalConflicts(string conflict) {
            var original = _folder.Create("Quartz", "initial", 2);
            var path = AssetDatabase.GetAssetPath(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var proposal = (FixtureDefinition)draft.Asset;
            proposal.title = "proposal";
            EditorUtility.SetDirty(proposal);
            AssetDatabase.SaveAssetIfDirty(proposal);
            if (conflict == "replacement") {
                Assert.IsTrue(AssetDatabase.DeleteAsset(path));
                original = _folder.Create("Quartz", "initial", 2);
            }
            else if (conflict == "disk") {
                File.AppendAllText(path, "\n");
            }
            else if (conflict == "readonly") {
                File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
            }
            else {
                original.title = "changed";
                EditorUtility.SetDirty(original);
                if (conflict == "saved")
                    AssetDatabase.SaveAssetIfDirty(original);
            }

            try {
                var before = DiskHash(original);
                var title = original.title;
                Assert.IsFalse(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal));
                StringAssert.Contains(path, refusal);
                Assert.AreEqual(before, DiskHash(original));
                Assert.AreEqual(title, original.title);
                Assert.AreEqual(conflict == "pending", EditorUtility.IsDirty(original));
                Assert.AreEqual("proposal", AssetDatabase.LoadAssetAtPath<FixtureDefinition>(draft.Path).title);
            }
            finally {
                if (conflict == "readonly")
                    File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
            }
        }

        [Test]
        public void VerificationFindsALaterHiddenDifferenceAfterMatchingVisibleFields() {
            var original = ScriptableObject.CreateInstance<FixtureStableIdDefinition>();
            var revision = ScriptableObject.CreateInstance<FixtureStableIdDefinition>();
            try {
                original.title = revision.title = "same";
                original.rowIds = new[] { StableId.Mint() };
                revision.rowIds = new[] { StableId.Mint() };
                Assert.AreEqual("rowIds", DefinitionDrafts.DifferingProperty(revision, original));
            }
            finally {
                UnityEngine.Object.DestroyImmediate(original);
                UnityEngine.Object.DestroyImmediate(revision);
            }
        }

        [Test]
        public void ABlockedRevisionSaveKeepsPendingWorkAndLeavesTheOriginalUntouched() {
            var original = _folder.Create("Slate", "initial", 1);
            var before = DiskHash(original);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var proposal = (FixtureDefinition)draft.Asset;
            proposal.title = "pending";
            EditorUtility.SetDirty(proposal);
            var attributes = File.GetAttributes(draft.Path);
            File.SetAttributes(draft.Path, attributes | FileAttributes.ReadOnly);
            try {
                StringAssert.Contains("would be refused", RunAuthoring("core approve asset:" + draft.Path +
                    " --dry-run"));
                Assert.IsFalse(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal));
                StringAssert.Contains(draft.Path, refusal);
                Assert.AreEqual("pending", proposal.title);
                Assert.IsTrue(EditorUtility.IsDirty(proposal));
                Assert.AreEqual(before, DiskHash(original));
                Assert.AreEqual("initial", original.title);
            }
            finally {
                File.SetAttributes(draft.Path, attributes);
            }
            Assert.IsTrue(DefinitionDrafts.TryApprove(proposal, null, _settings, out _, out refusal), refusal);
            Assert.AreEqual("pending", original.title);
        }

        [Test]
        public void FailedRevisionCleanupRestoresASingleDefinitionAndAllowsRetry() {
            var original = _folder.Create("Copper", "initial", 1);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            ((FixtureDefinition)draft.Asset).threshold = 8;
            EditorUtility.SetDirty(draft.Asset);
            RevisionDeletion.BlockedPath = draft.Path;
            try {
                Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
                StringAssert.Contains(AssetDatabase.GetAssetPath(original), refusal);
                StringAssert.Contains(draft.Path, refusal);
                Assert.AreEqual(1, original.threshold);
                Assert.AreEqual(8, AssetDatabase.LoadAssetAtPath<FixtureDefinition>(draft.Path).threshold);
            }
            finally {
                RevisionDeletion.BlockedPath = null;
            }
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal), refusal);
            Assert.AreEqual(8, original.threshold);
        }

        [Test]
        public void RevisionIdentitySurvivesMovingAnUnchangedOriginalAndKeepsReferences() {
            var original = _folder.Create("Lime", "initial", 1);
            var holder = ScriptableObject.CreateInstance<FixtureReferencingDefinition>();
            holder.material = original;
            var holderPath = _folder.Path + "/Holder.asset";
            AssetDatabase.CreateAsset(holder, holderPath);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            var destination = _folder.Subfolder("Content") + "/Lime.asset";
            Assert.IsEmpty(AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(original), destination));
            Assert.IsTrue(DefinitionDrafts.IsRevision(draft.Asset, _settings, out var found));
            Assert.AreEqual(destination, found);
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal), refusal);
            AssetDatabase.ImportAsset(holderPath, ImportAssetOptions.ForceUpdate);
            Assert.AreSame(original, AssetDatabase.LoadAssetAtPath<FixtureReferencingDefinition>(holderPath).material);
        }

        [Test]
        public void ARevisionWithoutProvenanceCannotOverwriteANamesake() {
            var original = _folder.Create("Iron", "initial", 1);
            var draft = DefinitionDrafts.Revise(original, _settings, out var refusal);
            Assert.NotNull(draft, refusal);
            AssetDatabase.SetLabels(draft.Asset, new[] { DefinitionDrafts.RevisionLabel });
            Assert.IsTrue(DefinitionDrafts.IsRevision(draft.Asset, _settings, out var path));
            Assert.IsNull(path);
            Assert.IsFalse(DefinitionDrafts.TryApprove(draft.Asset, null, _settings, out _, out refusal));
            StringAssert.Contains("identity", refusal);
            Assert.AreEqual("initial", original.title);
            Assert.AreEqual(draft.Path, AssetDatabase.GetAssetPath(draft.Asset));
        }

        [Test]
        public void AnOrdinaryDraftNamedLikeARevisionApprovesIntoAFolder() {
            _folder.Create("thing", "thing", 1, _folder.Subfolder("Content"));
            var draft = DefinitionDrafts.Create<FixtureDefinition>("thing-revision",
                definition => definition.title = "thing", _settings);
            Assert.IsFalse(DefinitionDrafts.IsRevision(draft.Asset, _settings, out _));
            Assert.IsTrue(DefinitionDrafts.TryApprove(draft.Asset, _folder.Path + "/Approved", _settings,
                out var path, out var refusal), refusal);
            Assert.AreEqual(_folder.Path + "/Approved/thing-revision.asset", path);
        }

        private static void AddSubAsset(ScriptableObject asset) {
            var inner = ScriptableObject.CreateInstance<OperationSettings>();
            inner.name = "Inner";
            AssetDatabase.AddObjectToAsset(inner, asset);
            AssetDatabase.SaveAssets();
        }

        private static FixtureLayeredDefinition Layered(string name, string folder, params string[] labels) {
            var asset = ScriptableObject.CreateInstance<FixtureLayeredDefinition>();

            foreach (var label in labels) {
                asset.layers.Add(new FixtureLayer { label = label });
            }

            AssetDatabase.CreateAsset(asset, folder + "/" + name + ".asset");
            AssetDatabase.SaveAssets();
            return asset;
        }

        [Test]
        public void ProjectPathsConfineWritesToAssetsAndLibraryAndReadsToPackagesToo() {
            Assert.IsTrue(ProjectPaths.IsWritable("Assets/Drafts"));
            Assert.IsTrue(ProjectPaths.IsWritable("Assets"));
            Assert.IsTrue(ProjectPaths.IsWritable("Library/Spellbound/gym.txt"));
            Assert.IsFalse(ProjectPaths.IsWritable("Library/other.txt"));
            Assert.IsFalse(ProjectPaths.IsWritable("Packages/com.spellboundstudios.core/x.asset"));
            Assert.IsFalse(ProjectPaths.IsWritable("Assets/../ProjectSettings"));
            Assert.IsFalse(ProjectPaths.IsWritable("C:/Assets/x"));
            Assert.IsFalse(ProjectPaths.IsWritable("AssetsX/y"));
            Assert.IsTrue(ProjectPaths.IsReadable("Packages/com.spellboundstudios.core/Tests"));
            Assert.IsFalse(ProjectPaths.IsReadable("ProjectSettings/ProjectVersion.txt"));
            Assert.AreEqual("Assets/Drafts", ProjectPaths.Normalize(" Assets\\Drafts/ "));
        }
    }
}
