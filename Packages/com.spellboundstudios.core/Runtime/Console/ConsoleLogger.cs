// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using UnityEngine;

namespace Spellbound.Core.Console {
    public static class ConsoleLogger {
        public static event Action<string> LinePrinted;
        public static event Action<string> ErrorPrinted;
        public static event Action Cleared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() {
            LinePrinted = null;
            ErrorPrinted = null;
            Cleared = null;
        }

        public static void PrintToConsole(string message) => LinePrinted?.Invoke(message);

        public static void PrintError(string message) => ErrorPrinted?.Invoke(message);

        public static void Clear() => Cleared?.Invoke();

        public static bool IsInitialized => LinePrinted != null;
    }
}
