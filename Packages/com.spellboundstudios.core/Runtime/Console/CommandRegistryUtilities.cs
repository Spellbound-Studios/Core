// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using Spellbound.Core.Tooling;
using UnityEngine;

namespace Spellbound.Core.Console {
    internal static class CommandRegistryUtilities {
        public static IEnumerable<Assembly> GetScannableAssemblies() => AssemblyScanning.ScannableAssemblies();

        public static string NormalizeCommandName(string name) =>
                string.IsNullOrWhiteSpace(name)
                        ? null
                        : name.ToLower();

        public static Dictionary<string, TValue> CreateCaseInsensitiveDictionary<TValue>() =>
                new(StringComparer.OrdinalIgnoreCase);

        public static void LogDuplicateCommand(string commandName, string location) =>
                Debug.LogWarning(
                    $"Command '{commandName}' is already registered. Attempted registration from {location} was skipped.");

        public static void LogAssemblyScanError(string assemblyName, string errorMessage) =>
                Debug.LogWarning($"Failed to scan assembly {assemblyName}: {errorMessage}");

        public static void ValidateCommandName(string commandName, string parameterName = "commandName") {
            if (string.IsNullOrWhiteSpace(commandName))
                throw new ArgumentException("Command name cannot be null or empty", parameterName);
        }
    }
}