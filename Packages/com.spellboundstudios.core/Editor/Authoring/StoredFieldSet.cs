// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;

namespace Spellbound.Core.Authoring.Editor {
    internal sealed class StoredFieldSet {
        private const string UnityEngineName = "UnityEngine";

        private readonly HashSet<string> _paths = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _managedReferences = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _currentByFormerPath =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Type> _typesByPath = new Dictionary<string, Type>(StringComparer.Ordinal);

        public StoredFieldSet(IReadOnlyList<AuthoredField> fields) {
            foreach (var field in fields) {
                _paths.Add(field.Path);

                if (field.ValueType != null) {
                    _typesByPath[field.Path] = field.ValueType;
                }

                if (field.IsManagedReference) {
                    _managedReferences.Add(field.Path);
                }

                var dot = field.Path.LastIndexOf('.');
                var parent = dot < 0 ? string.Empty : field.Path.Substring(0, dot + 1);

                foreach (var formerName in field.FormerNames) {
                    _currentByFormerPath[parent + formerName] = field.Path;
                }
            }
        }

        public bool Holds(string normalizedPath) {
            return _paths.Contains(normalizedPath);
        }

        public bool IsManagedReference(string normalizedPath) {
            if (_managedReferences.Contains(normalizedPath)) {
                return true;
            }

            return normalizedPath.EndsWith(AuthoredFields.ElementMarker, StringComparison.Ordinal)
                   && _managedReferences.Contains(
                       normalizedPath.Substring(0, normalizedPath.Length - AuthoredFields.ElementMarker.Length));
        }

        public bool TryCurrentName(string normalizedPath, out string currentPath) {
            return _currentByFormerPath.TryGetValue(normalizedPath, out currentPath);
        }

        public bool IsUnityEngineValue(string normalizedPath) {
            var path = normalizedPath ?? string.Empty;

            while (path.Length > 0) {
                if (path.EndsWith(AuthoredFields.ElementMarker, StringComparison.Ordinal)) {
                    path = path.Substring(0, path.Length - AuthoredFields.ElementMarker.Length);

                    if (_typesByPath.TryGetValue(path, out var listType)) {
                        return IsUnityEngine(AuthoredFields.ElementTypeOf(listType));
                    }

                    continue;
                }

                if (_typesByPath.TryGetValue(path, out var type)) {
                    return IsUnityEngine(type);
                }

                var dot = path.LastIndexOf('.');
                path = dot < 0 ? string.Empty : path.Substring(0, dot);
            }

            return false;
        }

        private static bool IsUnityEngine(Type type) {
            return type != null
                   && ((type.Namespace ?? string.Empty).StartsWith(UnityEngineName, StringComparison.Ordinal)
                       || type.Assembly.GetName().Name.StartsWith(UnityEngineName, StringComparison.Ordinal));
        }
    }
}
