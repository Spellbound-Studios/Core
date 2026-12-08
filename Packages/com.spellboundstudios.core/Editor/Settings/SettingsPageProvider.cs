// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using UnityEditor;

namespace Spellbound.Core.Settings.Editor {
    internal static class SettingsPageProvider {
        internal const string Path = "Project/Spellbound";

        [SettingsProvider]
        internal static SettingsProvider Create() {
            return new SettingsProvider(Path, SettingsScope.Project) {
                label = SettingsPage.Title,
                activateHandler = (searchContext, root) => root.Add(Open()),
                keywords = Keywords()
            };
        }

        internal static SettingsPage Open() {
            SettingsAssignments.MoveAssetsOfRenamedTypes(true);
            return new SettingsPage(SettingsTypes.InProject(), SettingsTypes.OwnerOf);
        }

        private static HashSet<string> Keywords() {
            var keywords = new HashSet<string> { SettingsPage.DefaultsText };

            foreach (var settingsType in SettingsTypes.InProject()) {
                keywords.Add(ObjectNames.NicifyVariableName(settingsType.Name));
            }

            return keywords;
        }
    }
}
