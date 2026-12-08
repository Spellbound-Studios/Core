// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Settings.Editor {
    internal static class SettingsTypes {
        internal const string ProjectOwner = "Project";

        internal static List<Type> InProject() {
            var types = new List<Type>();

            foreach (var settingsType in TypeCache.GetTypesDerivedFrom<SettingsAsset>()) {
                if (IsAssignable(settingsType) && !types.Contains(settingsType)) {
                    types.Add(settingsType);
                }
            }

            return types;
        }

        internal static HashSet<string> FullNames() {
            var names = new HashSet<string>(StringComparer.Ordinal);

            foreach (var settingsType in TypeCache.GetTypesDerivedFrom<SettingsAsset>()) {
                names.Add(settingsType.FullName);
            }

            return names;
        }

        internal static bool IsAssignable(Type settingsType) {
            return !settingsType.IsAbstract && !settingsType.ContainsGenericParameters;
        }

        internal static string OwnerOf(Type settingsType) {
            return OwnerOf(settingsType.Assembly);
        }

        internal static string OwnerOf(Assembly assembly) {
            var package = PackageInfo.FindForAssembly(assembly);

            if (package == null) {
                return ProjectOwner;
            }

            return string.IsNullOrWhiteSpace(package.displayName) ? package.name : package.displayName;
        }
    }
}
