// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEditor.Build;

namespace Spellbound.Core.Settings.Editor {
    internal sealed class RenamedSettingsBuildStep : IPreprocessBuildWithContext {
        internal const int Order = PreloadedSettingsBuildStep.Order - 1;

        public int callbackOrder => Order;

        public void OnPreprocessBuild(BuildCallbackContext context) {
            SettingsAssignments.MoveAssetsOfRenamedTypes(false);
        }
    }
}
