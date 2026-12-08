// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Logging;
using Spellbound.Core.Operations;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
#endif

namespace Spellbound.Core.Pipeline {
    public static class PipelineCaller {
        public const string Name = "pipeline";
        public const string GrantKey = "Spellbound.Core.Bridge.Audiences";

#if UNITY_EDITOR
        private static string _warnedGrant;
#endif

        public static OperationCaller Current => new OperationCaller(Name, Audiences());

        private static string[] Audiences() {
            var audiences = new List<string> { OperationAudiences.Developer };
#if UNITY_EDITOR
            var grant = EditorPrefs.GetString(GrantKey, string.Empty);
            var refused = new List<string>();

            foreach (var granted in grant.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) {
                var audience = granted.Trim();

                if (audience.Length == 0 || audiences.Contains(audience)) {
                    continue;
                }

                if (string.Equals(audience, OperationAudiences.Approver, StringComparison.Ordinal)) {
                    audiences.Add(audience);
                }
                else {
                    refused.Add(audience);
                }
            }

            if (refused.Count > 0 && !string.Equals(grant, _warnedGrant, StringComparison.Ordinal)) {
                _warnedGrant = grant;
                Log.Emit(LogLevel.Warning, "The EditorPrefs key " + GrantKey + " lists '" + string.Join("', '", refused)
                                           + "', which the command line never holds; it holds '"
                                           + string.Join("', '", audiences) + "'.");
            }
#endif
            return audiences.ToArray();
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() {
            _warnedGrant = null;
        }
#endif
    }
}
