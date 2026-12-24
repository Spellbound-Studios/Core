using System;
using System.Collections.Generic;
using System.IO;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Authoring.Editor {
    internal sealed class OwnedDefinitionAssets : IDisposable {
        internal static string RevisionPath { get; private set; }
        private readonly Dictionary<Object, Object> _objects = new();
        private readonly Dictionary<StableId, StableId> _identities = new();
        private readonly List<ScriptableObject> _expected = new();
        private string _path;
        private byte[] _before;
        private DateTime _written;

        internal static bool RemapIdentities(Object asset, Dictionary<StableId, StableId> identities,
            Dictionary<Object, Object> objects = null, HashSet<StableId> originalIds = null) {
            var redirected = false;
            using var serialized = new SerializedObject(asset);
            var property = serialized.GetIterator();
            var descend = true;
            var visited = new HashSet<long>();
            while (property.Next(descend)) {
                descend = property.propertyType != SerializedPropertyType.String;
                if (property.propertyType == SerializedPropertyType.ManagedReference)
                    descend = visited.Add(property.managedReferenceId);
                if (property.propertyType == SerializedPropertyType.ObjectReference && objects != null) {
                    var reference = property.objectReferenceValue;
                    if (reference != null && objects.TryGetValue(reference, out var replacement)) {
                        property.objectReferenceValue = replacement;
                        redirected = true;
                    }
                }
                else if (property.propertyType == SerializedPropertyType.Generic && !property.isArray &&
                         property.type == nameof(StableId) && property.boxedValue is StableId id) {
                    descend = false;
                    if (identities.TryGetValue(id, out var replacement))
                        property.boxedValue = replacement;
                    else if (originalIds != null && originalIds.Contains(id))
                        redirected = true;
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return redirected;
        }

        private static Dictionary<ulong, StableIdAsset> Parts(ScriptableObject owner) {
            var parts = new Dictionary<ulong, StableIdAsset>();
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(owner))) {
                if (part != owner)
                    parts.Add(GlobalObjectId.GetGlobalObjectIdSlow(part).targetObjectId, (StableIdAsset)part);
            }
            return parts;
        }

        internal static ScriptableObject Revise(string path, string revisionPath) {
            var previous = RevisionPath;
            var copied = false;
            RevisionPath = revisionPath;
            try {
                copied = AssetDatabase.CopyAsset(path, revisionPath);
                if (!copied)
                    throw new InvalidOperationException("Could not copy the owned assets of " + path);
                AssetDatabase.ImportAsset(revisionPath, ImportAssetOptions.ForceUpdate);
                var revision = (ScriptableObject)AssetDatabase.LoadMainAssetAtPath(revisionPath);
                var original = (ScriptableObject)AssetDatabase.LoadMainAssetAtPath(path);
                if (revision is StableIdAsset owner && owner.Id == ((StableIdAsset)original).Id)
                    throw new InvalidOperationException("Could not isolate the revision of " + original.name);
                var parts = Parts(revision);
                foreach (var pair in Parts(original)) {
                    if (!parts.TryGetValue(pair.Key, out var copy) || copy.Id == pair.Value.Id)
                        throw new InvalidOperationException("Could not isolate the revision of " + pair.Value.name);
                }
                return revision;
            }
            catch {
                if (copied)
                    AssetDatabase.DeleteAsset(revisionPath);
                throw;
            }
            finally {
                RevisionPath = previous;
            }
        }

        internal static void RecordParts(ScriptableObject revision, List<string> labels) {
            var parts = Parts(revision);
            if (parts.Count > 0)
                labels.Add(PartFingerprint(parts.Keys, parts));
        }

        private static string PartFingerprint(IEnumerable<ulong> retained, Dictionary<ulong, StableIdAsset> parts) {
            var keys = new List<ulong>(retained);
            keys.Sort();
            var hash = new Hash128();
            foreach (var key in keys) {
                var local = key;
                var identity = parts[key].Id.Value;
                hash.Append(ref local);
                hash.Append(ref identity);
            }
            return "parts-" + hash;
        }

        internal static string CorrespondenceRefusal(ScriptableObject revision, ScriptableObject original) {
            var targets = Parts(original);
            if (targets.Count == 0)
                return null;
            var sources = Parts(revision);
            foreach (var pair in targets) {
                if (!sources.TryGetValue(pair.Key, out var part) || part.GetType() != pair.Value.GetType())
                    return "Missing or replaced owned asset: " + pair.Value.name;
            }
            if (Array.IndexOf(AssetDatabase.GetLabels(revision), PartFingerprint(targets.Keys, sources)) < 0)
                return "Missing or replaced owned asset in " + AssetDatabase.GetAssetPath(revision);
            return null;
        }

        internal string PreviewRefusal(ScriptableObject revision, ScriptableObject original, out bool incomplete) {
            var targets = Parts(original);
            var copies = new Dictionary<Object, Object>();
            var destinations = new Dictionary<Object, Object>();
            var sources = new Dictionary<ScriptableObject, ScriptableObject>();
            var path = AssetDatabase.GetAssetPath(revision);
            AddCopy(revision, original);
            foreach (var pair in Parts(revision)) {
                targets.TryGetValue(pair.Key, out var target);
                AddCopy(pair.Value, target);
            }
            var unchanged = new Dictionary<StableId, StableId>();
            foreach (var copy in _expected)
                RemapIdentities(copy, unchanged, copies);
            var baseline = Reports();
            copies[revision].name = original.name;
            var redirected = false;
            var originalIds = new HashSet<StableId>(_identities.Values);
            foreach (var copy in _expected)
                redirected |= RemapIdentities(copy, _identities, destinations, originalIds);
            var projected = Reports();
            incomplete = redirected && projected.Count > 0;
            var difference = new ValidationReport(path);
            foreach (var finding in projected) {
                var match = baseline.FindIndex(item => item.Subject == finding.Subject && item.Code == finding.Code
                    && item.Location == finding.Location && item.Check == finding.Check);
                if (match < 0)
                    difference.Add(finding);
                else
                    baseline.RemoveAt(match);
            }
            return difference.HasErrors ? difference.ToText() : null;

            List<ValidationFinding> Reports() {
                var errors = new List<ValidationFinding>();
                foreach (var copy in _expected) {
                    if (!(copy is IAuthoredDefinition definition))
                        continue;
                    var report = new ValidationReport(DefinitionValidationRunner.FindingSubject(sources[copy], path));
                    DefinitionValidationRunner.ValidateDefinition(definition, report);
                    foreach (var finding in report.Findings) {
                        if (finding.Severity == FindingSeverity.Error)
                            errors.Add(finding);
                    }
                }
                return errors;
            }

            void AddCopy(ScriptableObject source, ScriptableObject target) {
                var copy = ScriptableObject.CreateInstance(source.GetType());
                _expected.Add(copy);
                sources.Add(copy, source);
                EditorUtility.CopySerialized(source, copy);
                copies.Add(source, copy);
                if (target == null)
                    return;
                destinations.Add(target, copy);
                if (source is StableIdAsset from && target is StableIdAsset to)
                    _identities.Add(from.Id, to.Id);
            }
        }

        internal void Apply(ScriptableObject revision, ScriptableObject original) {
            var sources = Parts(revision);
            var targets = Parts(original);
            _path = AssetDatabase.GetAssetPath(original);
            var file = FileUtil.GetPhysicalPath(_path);
            _written = File.GetLastWriteTimeUtc(file);
            _before = File.ReadAllBytes(file);
            _objects.Add(revision, original);
            if (revision is StableIdAsset from && original is StableIdAsset to)
                _identities.Add(from.Id, to.Id);
            foreach (var pair in sources) {
                var source = pair.Value;
                if (!targets.TryGetValue(pair.Key, out var target)) {
                    target = (StableIdAsset)ScriptableObject.CreateInstance(source.GetType());
                    target.AssignId(StableId.Mint());
                    AssetDatabase.AddObjectToAsset(target, original);
                }
                _objects.Add(source, target);
                _identities.Add(source.Id, target.Id);
            }
            foreach (var pair in _objects) {
                var source = (ScriptableObject)pair.Key;
                var target = (ScriptableObject)pair.Value;
                var expected = ScriptableObject.CreateInstance(source.GetType());
                _expected.Add(expected);
                EditorUtility.CopySerialized(source, expected);
                if (source == revision)
                    expected.name = original.name;
                RemapIdentities(expected, _identities, _objects);
                EditorUtility.CopySerialized(expected, target);
                EditorUtility.SetDirty(target);
            }
        }

        internal string Difference(ScriptableObject original) {
            var saved = new Dictionary<StableId, StableIdAsset>();
            foreach (var part in Parts(original).Values)
                saved.Add(part.Id, part);
            foreach (var expected in _expected) {
                Object target = original;
                if (expected != _expected[0]) {
                    if (!saved.TryGetValue(((StableIdAsset)expected).Id, out var part))
                        return expected.name;
                    target = part;
                }
                if (target.name != expected.name)
                    return expected.name;
                var difference = DefinitionDrafts.DifferingProperty(expected, target);
                if (difference != null)
                    return expected.name + "." + difference;
            }
            return null;
        }

        internal ValidationReport DraftReport(ScriptableObject revision, ScriptableObject saved,
            ValidationReport result) {
            var path = AssetDatabase.GetAssetPath(revision);
            var subjects = new Dictionary<StableId, string>();
            foreach (var part in Parts(revision).Values)
                subjects.Add(_identities[part.Id], DefinitionValidationRunner.FindingSubject(part, path));

            var replacements = new Dictionary<string, string> { [_path] = path };
            foreach (var part in Parts(saved).Values)
                replacements.Add(DefinitionValidationRunner.FindingSubject(part, _path), subjects[part.Id]);

            var report = new ValidationReport(path);
            foreach (var finding in result.Findings)
                report.Add(replacements.TryGetValue(finding.Subject, out var subject)
                    ? finding.WithSubject(subject)
                    : finding);
            return report;
        }

        internal void Accept() => _before = null;

        public void Dispose() {
            foreach (var expected in _expected)
                Object.DestroyImmediate(expected);
            if (_before == null)
                return;
            var file = FileUtil.GetPhysicalPath(_path);
            File.WriteAllBytes(file, _before);
            File.SetLastWriteTimeUtc(file, _written);
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceUpdate);
            DefinitionReportCache.Forget(_path);
        }
    }
}
