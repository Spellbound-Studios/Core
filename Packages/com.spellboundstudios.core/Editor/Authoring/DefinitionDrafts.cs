// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using Spellbound.Core.Operations;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using PackageSource = UnityEditor.PackageManager.PackageSource;

namespace Spellbound.Core.Authoring.Editor {
    public static class DefinitionDrafts {
        public const string AssetExtension = ".asset";
        public const string RevisionSuffix = "-revision";
        public const string RevisionLabel = "spellbound-revision";

        private const string ScriptProperty = "m_Script";
        private const string StableIdProperty = "id";

        public static string Folder(OperationSettings settings) {
            var folder = settings != null ? settings.draftsFolder : null;
            var chosen = string.IsNullOrWhiteSpace(folder) ? OperationSettings.DefaultDraftsFolder : folder;
            var normalized = ProjectPaths.Normalize(chosen);

            if (!ProjectPaths.IsInside(normalized, ProjectPaths.AssetsRoot)) {
                throw new InvalidOperationException(
                    "OperationSettings.draftsFolder is '" + folder + "'; the drafts folder is under Assets.");
            }

            return normalized;
        }

        public static string PathFor(string name, OperationSettings settings) {
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || name.Contains("/")) {
                throw new ArgumentException("'" + name + "' is not a file name a draft can take.", nameof(name));
            }

            return Folder(settings) + "/" + name.Trim() + AssetExtension;
        }

        public static Draft<T> Create<T>(string name, Action<T> fill, OperationSettings settings,
            DefinitionValidationRunner runner = null) where T : ScriptableObject, IAuthoredDefinition {
            var path = PathFor(name, settings);

            if (Occupied(path)) {
                throw new ArgumentException(
                    "A draft already exists at " + path + "; pick another name or approve or delete it first.",
                    nameof(name));
            }

            ProjectPaths.EnsureFolder(Folder(settings));
            var asset = ScriptableObject.CreateInstance<T>();
            try {
                fill?.Invoke(asset);
                CreateAsset(asset, path);
            }
            catch (Exception exception) {
                if (!EditorUtility.IsPersistent(asset))
                    UnityEngine.Object.DestroyImmediate(asset);
                if (File.Exists(path))
                    throw new IOException("Draft creation failed; check partial output at " + path, exception);
                throw;
            }
            var run = (runner ?? RunnerFor(settings)).ValidateAsset(asset);
            return new Draft<T>(asset, path, run);
        }

        public static bool CanRevise(ScriptableObject asset, OperationSettings settings, out string revisionPath,
            out string refusal) {
            revisionPath = null;
            refusal = DefinitionRefusal(asset);

            if (refusal != null) {
                return false;
            }

            var path = AssetDatabase.GetAssetPath(asset);

            if (string.IsNullOrEmpty(path)) {
                refusal = asset.name + " is not saved as an asset";
                return false;
            }

            if (IsDraft(asset, settings)) {
                refusal = path + " is in the drafts folder " + Folder(settings) + "; revise an approved definition";
                return false;
            }

            refusal = OriginalRefusal(asset, path, settings);

            if (refusal != null) {
                return false;
            }

            var namesakes = Originals(asset.name, asset.GetType(), Folder(settings), DefinitionAssets.FindAll());

            if (namesakes.Count > 1) {
                refusal = path + " shares its name with another " + asset.GetType().Name + " ("
                          + string.Join(", ", namesakes) + "); rename one before revising";
                return false;
            }

            revisionPath = PathFor(asset.name + RevisionSuffix, settings);

            if (Occupied(revisionPath)) {
                refusal = revisionPath + " exists already; approve or delete it first";
                return false;
            }

            return true;
        }

        public static Draft Revise(ScriptableObject asset, OperationSettings settings, out string refusal,
            DefinitionValidationRunner runner = null) {
            if (!CanRevise(asset, settings, out var revisionPath, out refusal)) {
                return null;
            }

            var path = AssetDatabase.GetAssetPath(asset);
            ScriptableObject revision = null;
            try {
                var identity = GlobalObjectId.GetGlobalObjectIdSlow(asset);
                var baseline = Fingerprint(path, identity);
                ProjectPaths.EnsureFolder(Folder(settings));
                if (AssetDatabase.LoadAllAssetsAtPath(path).Length > 1) {
                    revision = OwnedDefinitionAssets.Revise(path, revisionPath);
                }
                else {
                    revision = ScriptableObject.CreateInstance(asset.GetType());
                    EditorUtility.CopySerialized(asset, revision);
                    revision.name = Path.GetFileNameWithoutExtension(revisionPath);
                    if (revision is StableIdAsset independent)
                        independent.AssignId(StableId.Mint());
                    CreateAsset(revision, revisionPath);
                }
                var labels = new List<string> { RevisionLabel, identity.ToString(), baseline };
                OwnedDefinitionAssets.RecordParts(revision, labels);
                AssetDatabase.SetLabels(revision, labels.ToArray());
                var problem = ResolveOriginal(revision, settings, out var resolved);
                if (problem != null || resolved != path)
                    throw new InvalidOperationException(problem ?? "could not verify the revision's original");
            }
            catch (Exception exception) {
                if (revision != null && !EditorUtility.IsPersistent(revision))
                    UnityEngine.Object.DestroyImmediate(revision);
                refusal = path + " could not be revised at " + revisionPath + ": " + exception.Message;
                return null;
            }

            var run = (runner ?? RunnerFor(settings)).ValidateAsset(revision);
            return new Draft(revision, revisionPath, run, true, path);
        }

        public static IReadOnlyList<Draft> List(OperationSettings settings, DefinitionValidationRunner runner = null) {
            var drafts = new List<Draft>();
            var folder = Folder(settings);

            if (!AssetDatabase.IsValidFolder(folder)) {
                return drafts;
            }

            var validator = runner ?? RunnerFor(settings);
            IReadOnlyList<string> definitions = null;

            foreach (var path in DefinitionAssets.FindInFolder(folder)) {
                var asset = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;

                if (!DefinitionAssets.IsDefinition(asset)) {
                    continue;
                }

                var run = validator.ValidateAsset(asset);

                if (!IsMarkedRevision(asset)) {
                    drafts.Add(new Draft(asset, path, run));
                    continue;
                }

                definitions ??= DefinitionAssets.FindAll();
                ResolveOriginal(asset, settings, out var originalPath, definitions);
                drafts.Add(new Draft(asset, path, run, true, originalPath));
            }

            return drafts;
        }

        public static bool IsDraft(ScriptableObject asset, OperationSettings settings) {
            var path = asset != null ? AssetDatabase.GetAssetPath(asset) : null;
            return !string.IsNullOrEmpty(path) && ProjectPaths.IsInside(ProjectPaths.Normalize(path), Folder(settings));
        }

        public static bool IsRevision(ScriptableObject asset, OperationSettings settings, out string originalPath) {
            originalPath = null;

            if (!DefinitionAssets.IsDefinition(asset) || !IsMarkedRevision(asset) || !IsDraft(asset, settings)) {
                return false;
            }

            ResolveOriginal(asset, settings, out originalPath);
            return true;
        }

        private static bool Occupied(string path) {
            return File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta")
                   || AssetDatabase.LoadMainAssetAtPath(path) != null;
        }

        private static void CreateAsset(ScriptableObject asset, string path) {
            if (Occupied(path))
                throw new IOException(path + " exists already");

            AssetDatabase.CreateAsset(asset, path);
            if (AssetDatabase.GetAssetPath(asset) != path)
                throw new IOException("Failed to create " + path);
            SaveTarget(asset, path);
        }

        private static string SaveRefusal(string path) {
            var file = FileUtil.GetPhysicalPath(path);
            return !File.Exists(file) || new FileInfo(file).IsReadOnly || !AssetDatabase.IsOpenForEdit(path)
                ? path + " is missing or not open for edit"
                : null;
        }

        private static void SaveTarget(ScriptableObject asset, string path) {
            var refusal = SaveRefusal(path);
            if (refusal != null)
                throw new IOException(refusal);
            AssetDatabase.SaveAssetIfDirty(asset);
            if (EditorUtility.IsDirty(asset) || !File.Exists(FileUtil.GetPhysicalPath(path)))
                throw new IOException("Could not verify the save of " + path);
        }

        private static string Fingerprint(string path, GlobalObjectId identity) {
            var file = FileUtil.GetPhysicalPath(path);
            var hash = Hash128.Compute(File.ReadAllBytes(file));
            var written = File.GetLastWriteTimeUtc(file).Ticks;
            hash.Append(ref written);
            hash.Append(identity.ToString());
            return hash.ToString();
        }

        private static string OriginalRefusal(ScriptableObject asset, string path, OperationSettings settings) {
            if (asset == null || !AssetDatabase.IsMainAsset(asset))
                return path + " is not a main asset";
            if (EditorUtility.IsDirty(asset))
                return path + " has unsaved edits; save or revert them first";
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(path)) {
                if (part != null && EditorUtility.IsDirty(part))
                    return path + " has unsaved edits to " + part.name + "; save or revert them first";
            }
            if (IsInImmutablePackage(path))
                return path + " is in an immutable package";
            if (!ProjectPaths.IsInside(path, ProjectPaths.AssetsRoot))
                return path + " cannot be revised; the original must be under Assets";
            var file = FileUtil.GetPhysicalPath(path);
            if (!File.Exists(file))
                return path + " no longer exists";
            if (new FileInfo(file).IsReadOnly || !AssetDatabase.IsOpenForEdit(path))
                return path + " is not open for edit";
            return SubAssetRefusal(path) ?? RunnerFor(settings).StoredFieldRefusal(path);
        }

        public static bool IsInImmutablePackage(string assetPath) {
            var normalized = ProjectPaths.Normalize(assetPath);

            if (!ProjectPaths.IsInside(normalized, ProjectPaths.PackagesRoot)) {
                return false;
            }

            var package = PackageInfo.FindForAssetPath(normalized);
            return package == null
                   || (package.source != PackageSource.Embedded && package.source != PackageSource.Local);
        }

        public static bool TryApprove(ScriptableObject asset, string folder, OperationSettings settings,
            out string approvedPath, out string refusal, DefinitionValidationRunner runner = null) {
            approvedPath = null;
            try {
                return Approve(asset, folder, settings, ref approvedPath, out refusal, runner);
            }
            catch (Exception exception) {
                var source = asset != null ? AssetDatabase.GetAssetPath(asset) : "draft";
                refusal = "Approval failed for " + source + "; check " + (approvedPath ?? source)
                          + " for partial changes: " + exception.Message;
                approvedPath = null;
                return false;
            }
        }

        private static bool Approve(ScriptableObject asset, string folder, OperationSettings settings,
            ref string approvedPath, out string refusal, DefinitionValidationRunner runner) {
            refusal = DefinitionRefusal(asset);

            if (refusal != null) {
                return false;
            }

            var path = AssetDatabase.GetAssetPath(asset);

            if (!IsDraft(asset, settings)) {
                refusal = (string.IsNullOrEmpty(path) ? asset.name : path) + " is not in the drafts folder "
                          + Folder(settings);
                return false;
            }

            refusal = ApprovalRefusal(asset, folder, settings);

            if (refusal != null) {
                return false;
            }

            if (IsMarkedRevision(asset)) {
                return TryApproveRevision(asset, path, settings, ref approvedPath, out refusal, runner);
            }

            var target = ProjectPaths.Normalize(folder);
            runner ??= RunnerFor(settings);
            var run = runner.ValidateAsset(asset);

            if (run.HasErrors) {
                refusal = ErrorRefusal(path, run.Report);
                return false;
            }

            ProjectPaths.EnsureFolder(target);
            var destination = target + "/" + Path.GetFileName(path);

            if (Occupied(destination)) {
                refusal = destination + " exists already";
                return false;
            }

            SaveTarget(asset, path);
            var error = AssetDatabase.MoveAsset(path, destination);

            if (!string.IsNullOrEmpty(error)) {
                refusal = path + " could not move to " + destination + ": " + error;
                return false;
            }

            DefinitionReportCache.Forget(path);
            try {
                if (AssetDatabase.LoadMainAssetAtPath(destination) != asset || !File.Exists(destination))
                    throw new IOException("Could not verify the move from " + path);
                var moved = runner.ValidateAsset(asset);
                if (!moved.HasErrors) {
                    approvedPath = destination;
                    return true;
                }
                refusal = ErrorRefusal(destination, moved.Report);
            }
            catch (Exception exception) {
                refusal = "Could not validate " + destination + ": " + exception.Message;
            }
            var restore = AssetDatabase.MoveAsset(destination, path);
            if (!string.IsNullOrEmpty(restore) || AssetDatabase.LoadMainAssetAtPath(path) != asset) {
                refusal += "\nCould not restore " + path + " from " + destination + ": " + restore;
                return false;
            }
            DefinitionReportCache.Forget(destination);
            DefinitionReportCache.Store(path, run);
            return false;
        }

        internal static string ApprovalRefusal(ScriptableObject asset, string folder, OperationSettings settings) {
            var path = AssetDatabase.GetAssetPath(asset);
            if (!AssetDatabase.IsMainAsset(asset))
                return path + " is not a main asset; approve its owner";
            var refusal = SubAssetRefusal(path) ?? FolderRefusal(asset, folder, settings) ?? SaveRefusal(path)
                          ?? RunnerFor(settings).StoredFieldRefusal(path, true)
                          ?? DefinitionReferences.RevisionLinkRefusal(asset, Folder(settings));
            if (refusal != null || IsMarkedRevision(asset))
                return refusal;
            var destination = ProjectPaths.Normalize(folder) + "/" + Path.GetFileName(path);
            return Occupied(destination) ? destination + " exists already" : null;
        }

        internal static string FolderRefusal(ScriptableObject asset, string folder, OperationSettings settings) {
            var path = AssetDatabase.GetAssetPath(asset);

            if (IsMarkedRevision(asset)) {
                return string.IsNullOrWhiteSpace(folder)
                    ? null
                    : path + " is a revision of " + OriginalName(asset)
                      + "; approve it without a folder and it is written over its original";
            }

            if (string.IsNullOrWhiteSpace(folder)) {
                return path + " is a draft and needs a folder under Assets to move to";
            }

            var target = ProjectPaths.Normalize(folder);

            if (!ProjectPaths.IsInside(target, ProjectPaths.AssetsRoot)
                || ProjectPaths.IsInside(target, Folder(settings))) {
                return "'" + folder + "' is not a folder under Assets outside the drafts folder";
            }

            return null;
        }

        internal static string ResolveOriginal(ScriptableObject revision, OperationSettings settings,
            out string originalPath, IReadOnlyList<string> definitions = null) {
            originalPath = null;
            var labels = AssetDatabase.GetLabels(revision);
            var identity = default(GlobalObjectId);
            var count = 0;
            foreach (var label in labels) {
                if (!GlobalObjectId.TryParse(label, out var candidate))
                    continue;
                identity = candidate;
                count++;
            }

            var path = AssetDatabase.GetAssetPath(revision);
            if (count != 1)
                return path + " has no unambiguous original identity";

            var target = AssetDatabase.GUIDToAssetPath(identity.assetGUID);
            if (string.IsNullOrEmpty(target) || ProjectPaths.IsInside(target, Folder(settings))
                                             || !File.Exists(FileUtil.GetPhysicalPath(target))) {
                return path + " is a revision of " + OriginalName(revision)
                       + ", which no longer exists outside the drafts folder: " + identity;
            }

            var original = AssetDatabase.LoadMainAssetAtPath(target) as ScriptableObject;
            if (original == null || original.GetType() != revision.GetType()
                                 || !GlobalObjectId.GetGlobalObjectIdSlow(original).Equals(identity))
                return target + " no longer matches the original of " + path;

            var matches = Originals(original.name, revision.GetType(), Folder(settings),
                definitions ?? DefinitionAssets.FindAll());
            if (matches.Count > 1)
                return target + " has a name " + matches.Count + " definitions share: " + string.Join(", ", matches);

            var refusal = OriginalRefusal(original, target, settings);
            if (refusal != null)
                return refusal;
            try {
                if (Array.IndexOf(labels, Fingerprint(target, identity)) < 0)
                    return target + " has changed since " + path + " was created";
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException) {
                return "Could not verify " + target + ": " + exception.Message;
            }

            var correspondence = SubAssetRefusal(path) ?? OwnedDefinitionAssets.CorrespondenceRefusal(revision, original);
            if (correspondence != null)
                return correspondence;
            originalPath = target;
            return null;
        }

        private static bool TryApproveRevision(ScriptableObject revision, string path, OperationSettings settings,
            ref string approvedPath, out string refusal, DefinitionValidationRunner runner) {

            runner ??= RunnerFor(settings);
            var run = runner.ValidateAsset(revision);

            if (run.HasErrors) {
                refusal = ErrorRefusal(path, run.Report);
                return false;
            }

            refusal = ResolveOriginal(revision, settings, out var originalPath);
            if (refusal != null)
                return false;

            SaveTarget(revision, path);
            refusal = ResolveOriginal(revision, settings, out originalPath);
            if (refusal != null)
                return false;

            var original = AssetDatabase.LoadMainAssetAtPath(originalPath) as ScriptableObject;
            var originalName = original.name;
            var originalId = (original as StableIdAsset)?.Id;
            var identity = GlobalObjectId.GetGlobalObjectIdSlow(original);
            approvedPath = originalPath;
            using var owned = AssetDatabase.LoadAllAssetsAtPath(path).Length > 1 ||
                              AssetDatabase.LoadAllAssetsAtPath(originalPath).Length > 1
                ? new OwnedDefinitionAssets()
                : null;
            if (owned != null)
                owned.Apply(revision, original);
            else
                CopyKeepingTheOriginalsId(revision, original);
            original.name = originalName;
            EditorUtility.SetDirty(original);
            SaveTarget(original, originalPath);
            AssetDatabase.ImportAsset(originalPath, ImportAssetOptions.ForceUpdate);
            var saved = AssetDatabase.LoadMainAssetAtPath(originalPath);
            var differing = saved == null || !GlobalObjectId.GetGlobalObjectIdSlow(saved).Equals(identity)
                                          || (saved as StableIdAsset)?.Id != originalId
                ? "the original identity"
                : owned != null ? owned.Difference((ScriptableObject)saved) : DifferingProperty(revision, saved);

            if (differing != null) {
                approvedPath = null;
                refusal = originalPath + " did not keep the revision: " + differing + " differs after saving; "
                          + path + " is kept";
                return false;
            }

            if (owned != null) {
                var result = runner.ValidateFile((ScriptableObject)saved, ValidationScope.Everything, originalPath);
                if (result.HasErrors) {
                    approvedPath = null;
                    refusal = ErrorRefusal(path, owned.DraftReport(revision, (ScriptableObject)saved, result.Report));
                    return false;
                }
            }

            if (!AssetDatabase.DeleteAsset(path)) {
                approvedPath = null;
                refusal = owned == null ? originalPath + " was updated but could not remove " + path
                    : originalPath + " was restored because approval could not remove " + path;
                return false;
            }
            owned?.Accept();
            DefinitionReportCache.Forget(path);
            DefinitionReportCache.Forget(originalPath);
            return true;
        }

        private static void CopyKeepingTheOriginalsId(ScriptableObject revision, ScriptableObject original) {
            if (!(revision is StableIdAsset revisionAsset) || !(original is StableIdAsset originalAsset)) {
                EditorUtility.CopySerialized(revision, original);
                return;
            }

            var revisionId = revisionAsset.Id;
            revisionAsset.AssignId(originalAsset.Id);

            try {
                EditorUtility.CopySerialized(revision, original);
            }
            finally {
                revisionAsset.AssignId(revisionId);
            }
        }

        internal static string DifferingProperty(ScriptableObject revision, UnityEngine.Object original) {
            var skipsId = revision is StableIdAsset;

            using (var revisionObject = new SerializedObject(revision))
            using (var originalObject = new SerializedObject(original)) {
                var property = revisionObject.GetIterator();
                var enterChildren = true;

                while (property.Next(enterChildren)) {
                    enterChildren = false;

                    if (property.propertyPath == ScriptProperty || property.propertyPath == "m_Name"
                        || (skipsId && property.propertyPath == StableIdProperty)) {
                        continue;
                    }

                    var stored = originalObject.FindProperty(property.propertyPath);
                    if (stored == null || !SerializedProperty.DataEquals(property, stored))
                        return property.propertyPath;
                }
            }

            return null;
        }

        internal static string SubAssetRefusal(string path) {
            var subAssets = AssetDatabase.LoadAllAssetsAtPath(path);

            if (subAssets.Length == 0) {
                return null;
            }

            var names = new List<string>();
            var ids = new HashSet<StableId>();
            var owner = AssetDatabase.LoadMainAssetAtPath(path);
            if (owner is StableIdAsset stable)
                ids.Add(stable.Id);

            foreach (var subAsset in subAssets) {
                if (subAsset == owner)
                    continue;
                if (subAsset is StableIdAsset part && !part.Id.IsNone && ids.Add(part.Id))
                    continue;
                names.Add(subAsset != null ? subAsset.name : "a missing object");
            }

            return names.Count == 0 ? null : path + " holds unsupported sub-assets (" + string.Join(", ", names)
                   + "); each owned part needs a distinct stable identity";
        }

        private static DefinitionValidationRunner RunnerFor(OperationSettings settings) {
            return new DefinitionValidationRunner(null, null, settings);
        }

        private static string DefinitionRefusal(ScriptableObject asset) {
            if (asset == null) {
                return "no asset was given";
            }

            return DefinitionAssets.IsDefinition(asset)
                ? null
                : asset.name + " is a " + asset.GetType().Name + ", which does not implement IAuthoredDefinition";
        }

        private static string ErrorRefusal(string path, ValidationReport report) {
            return path + " has " + report.Count(FindingSeverity.Error) + " error finding(s); fix them first\n"
                   + report.ToText();
        }

        internal static bool IsMarkedRevision(ScriptableObject asset) {
            return Array.IndexOf(AssetDatabase.GetLabels(asset), RevisionLabel) >= 0;
        }

        private static string OriginalName(ScriptableObject revision) {
            return revision.name.EndsWith(RevisionSuffix, StringComparison.Ordinal)
                ? revision.name.Substring(0, revision.name.Length - RevisionSuffix.Length)
                : revision.name;
        }

        private static List<string> Originals(string originalName, Type type, string draftsFolder,
            IReadOnlyList<string> definitions) {
            var originals = new List<string>();

            foreach (var path in definitions) {
                if (!ProjectPaths.IsInside(path, draftsFolder)
                    && string.Equals(Path.GetFileNameWithoutExtension(path), originalName, StringComparison.Ordinal)
                    && AssetDatabase.GetMainAssetTypeAtPath(path) == type) {
                    originals.Add(path);
                }
            }

            return originals;
        }
    }
}
