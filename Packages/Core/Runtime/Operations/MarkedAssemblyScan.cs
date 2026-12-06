// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using Spellbound.Core.Logging;
using Spellbound.Core.Tooling;

namespace Spellbound.Core.Operations {
    public static class MarkedAssemblyScan {
        public static IReadOnlyList<Assembly> Assemblies() {
            return Assemblies(Candidates());
        }

        internal static IReadOnlyList<Assembly> Candidates() {
            var loaded = new List<Assembly>();

            foreach (var assembly in AssemblyScanning.ScannableAssemblies()) {
                if (!assembly.IsDynamic) {
                    loaded.Add(assembly);
                }
            }

            return loaded;
        }

        internal static IReadOnlyList<Assembly> UnmarkedDeclaringOperations(IEnumerable<Assembly> candidates,
            IReadOnlyList<Assembly> marked) {
            var unmarked = new List<Assembly>();

            if (candidates == null) {
                return unmarked;
            }

            foreach (var assembly in candidates) {
                if (assembly != null && !Contains(marked, assembly) && ReferencesOperations(assembly)
                    && DeclaresOperations(assembly)) {
                    unmarked.Add(assembly);
                }
            }

            unmarked.Sort((left, right) => string.CompareOrdinal(left.GetName().Name, right.GetName().Name));
            return unmarked;
        }

        public static IReadOnlyList<Assembly> Assemblies(IEnumerable<Assembly> candidates) {
            var marked = new List<Assembly>();

            if (candidates == null) {
                return marked;
            }

            foreach (var assembly in candidates) {
                if (assembly != null && IsMarked(assembly)) {
                    marked.Add(assembly);
                }
            }

            marked.Sort((left, right) => string.CompareOrdinal(left.GetName().Name, right.GetName().Name));
            return marked;
        }

        public static IReadOnlyList<Type> TypesWith<TAttribute>() where TAttribute : Attribute {
            return TypesWith<TAttribute>(Assemblies());
        }

        public static IReadOnlyList<Type> TypesWith<TAttribute>(IEnumerable<Assembly> markedAssemblies) where TAttribute : Attribute {
            var found = new List<Type>();

            if (markedAssemblies == null) {
                return found;
            }

            foreach (var assembly in markedAssemblies) {
                var types = new List<Type>(AssemblyScanning.LoadableTypes(assembly));
                types.Sort((left, right) => string.CompareOrdinal(left.FullName, right.FullName));

                foreach (var type in types) {
                    if (type.GetCustomAttribute<TAttribute>(false) != null) {
                        found.Add(type);
                    }
                }
            }

            return found;
        }

        private static bool Contains(IReadOnlyList<Assembly> assemblies, Assembly wanted) {
            foreach (var assembly in assemblies) {
                if (assembly == wanted) {
                    return true;
                }
            }

            return false;
        }

        private static bool ReferencesOperations(Assembly assembly) {
            var operations = typeof(OperationAttribute).Assembly;

            if (assembly.IsDynamic || assembly == operations) {
                return true;
            }

            var name = operations.GetName().Name;

            foreach (var reference in assembly.GetReferencedAssemblies()) {
                if (string.Equals(reference.Name, name, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        private static bool DeclaresOperations(Assembly assembly) {
            const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static
                                          | BindingFlags.Instance | BindingFlags.DeclaredOnly;

            foreach (var type in AssemblyScanning.LoadableTypes(assembly)) {
                foreach (var method in type.GetMethods(declared)) {
                    if (method.IsDefined(typeof(OperationAttribute), false)) {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsMarked(Assembly assembly) {
            try {
                return assembly.GetCustomAttribute<OperationGroupAttribute>() != null;
            }
            catch (Exception exception) {
                Log.Error("Operation group of " + assembly.GetName().Name + " could not be read and was skipped: "
                          + exception.GetBaseException().Message);
                return false;
            }
        }
    }
}
