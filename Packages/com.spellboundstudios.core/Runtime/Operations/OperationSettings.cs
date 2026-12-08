// Copyright (c) Spellbound Studios. All rights reserved.

using System.Globalization;
using Spellbound.Core.Authoring;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Operations {
    [CreateAssetMenu(menuName = "Spellbound/Operation Settings", fileName = AssetName)]
    public class OperationSettings : SettingsAsset, IAuthoredDefinition {
        public const string AssetName = "OperationSettings";
        public const string DefaultDraftsFolder = "Assets/Drafts";
        public const string DefaultLedgerFolder = "Assets/_Project/Ledger";

        public bool trace;
        public string[] disabledGroups = System.Array.Empty<string>();
        public string[] windowAudiences = { OperationAudiences.Developer, OperationAudiences.Approver };
        public int maximumLineLength = 4096;
        public int maximumResultLines = 200;
        public int maximumHistoryEntries = 1000;
        public string draftsFolder = DefaultDraftsFolder;
        public string ledgerFolder = DefaultLedgerFolder;
        public int stillnessDelayMilliseconds = 400;
        public int checkBudgetMilliseconds = 50;
        public int maximumStoredValueLength = 80;

        public static OperationSettings Load() {
            return CoreKit.Settings.Get<OperationSettings>();
        }

        public void Validate(ValidationReport report) {
            if (report == null) {
                throw new System.ArgumentNullException(nameof(report));
            }

            if (maximumLineLength < 1) {
                report.Error("core.operation-line-length-under-one",
                    "The longest operation line is " + maximumLineLength.ToString(CultureInfo.InvariantCulture)
                    + " characters, under 1, so every line is refused.",
                    nameof(maximumLineLength), "Allow at least one character; the default is 4096.");
            }

            var drafts = string.IsNullOrWhiteSpace(draftsFolder)
                ? DefaultDraftsFolder
                : draftsFolder.Trim().Replace('\\', '/').TrimEnd('/');

            if (drafts.Contains("..") || drafts.Contains(":")
                || !(drafts == "Assets" || drafts.StartsWith("Assets/", System.StringComparison.Ordinal))) {
                report.Error("core.operation-drafts-folder-outside-assets",
                    "The drafts folder is '" + draftsFolder + "', outside Assets, so drafts cannot be made there.",
                    nameof(draftsFolder), "Name a folder under Assets; the default is " + DefaultDraftsFolder + ".");
            }

            if (GrantsAuthority(windowAudiences)) {
                report.Error("core.operation-window-audiences-grant-authority",
                    "The window audiences list 'authority', and the Spellbound window never runs with authority.",
                    nameof(windowAudiences), "Take authority out of windowAudiences.");
            }
        }

        internal static bool GrantsAuthority(string[] audiences) {
            if (audiences == null) {
                return false;
            }

            foreach (var audience in audiences) {
                if (string.Equals(audience?.Trim(), OperationAudiences.Authority,
                        System.StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        public bool IsGroupDisabled(string group) {
            if (disabledGroups == null) {
                return false;
            }

            foreach (var disabled in disabledGroups) {
                if (string.Equals(disabled, group, System.StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }
    }
}
