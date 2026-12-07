// Copyright 2026 Spellbound Studio Inc.

using System;
using System.Collections.Generic;
using System.Reflection;
using Spellbound.Core.Tooling;
using UnityEngine;

namespace Spellbound.Core.Console {
    /// <summary>
    /// Shared utilities for command registry implementations.
    /// Provides common functionality for assembly scanning, name normalization, and logging.
    /// </summary>
    internal static class CommandRegistryUtilities {
        /// <summary>
        /// Gets all assemblies that should be scanned for commands.
        /// </summary>
        public static IEnumerable<Assembly> GetScannableAssemblies() => AssemblyScanning.ScannableAssemblies();

        /// <summary>
        /// Normalizes a command name to lowercase for consistent lookups.
        /// Returns null if the name is invalid.
        /// </summary>
        public static string NormalizeCommandName(string name) =>
                string.IsNullOrWhiteSpace(name)
                        ? null
                        : name.ToLower();

        /// <summary>
        /// Creates a case-insensitive string dictionary for storing commands.
        /// </summary>
        public static Dictionary<string, TValue> CreateCaseInsensitiveDictionary<TValue>() =>
                new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Logs a duplicate command warning.
        /// </summary>
        public static void LogDuplicateCommand(string commandName, string location) =>
                Debug.LogWarning(
                    $"Command '{commandName}' is already registered. Attempted registration from {location} was skipped.");

        /// <summary>
        /// Logs an assembly scanning error.
        /// </summary>
        public static void LogAssemblyScanError(string assemblyName, string errorMessage) =>
                Debug.LogWarning($"Failed to scan assembly {assemblyName}: {errorMessage}");

        /// <summary>
        /// Validates that a command name is not null or empty.
        /// Throws ArgumentException if invalid.
        /// </summary>
        public static void ValidateCommandName(string commandName, string parameterName = "commandName") {
            if (string.IsNullOrWhiteSpace(commandName))
                throw new ArgumentException("Command name cannot be null or empty", parameterName);
        }
    }
}