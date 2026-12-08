// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Operations;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class OperationSettingsLoadTests {
        private const string OperationsFolder = "Runtime/Operations";
        private const string SettingsFile = OperationsFolder + "/OperationSettings.cs";
        private static readonly string ConfigObjectKey = typeof(OperationSettings).FullName;

        private SettingsLookupState _state;
        private AuthoringTestFolder _folder;
        private Object _previouslyAssigned;

        [SetUp]
        public void StartWithNoOperationSettingsAssigned() {
            _state = new SettingsLookupState(true);
            _folder = new AuthoringTestFolder();

            if (EditorBuildSettings.TryGetConfigObject(ConfigObjectKey, out Object assigned)) {
                _previouslyAssigned = assigned;
                EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);
            }
        }

        [TearDown]
        public void RestoreTheAssignedOperationSettings() {
            EditorBuildSettings.RemoveConfigObject(ConfigObjectKey);

            if (_previouslyAssigned != null) {
                EditorBuildSettings.AddConfigObject(ConfigObjectKey, _previouslyAssigned, true);
                _previouslyAssigned = null;
            }

            _folder.Dispose();
            _state.Dispose();
        }

        [Test]
        public void AnAssignedAssetWithTracingOnLoadsWithTracingOn() {
            var assigned = Assign(settings => settings.trace = true);

            var loaded = OperationSettings.Load();

            Assert.AreSame(assigned, loaded, "The settings loaded were not the asset assigned in Project Settings.");
            Assert.IsTrue(loaded.trace, "Tracing is off although the assigned asset turns it on.");
        }

        [Test]
        public void AHostWithNoLoaderReadsTheAssignedAsset() {
            var assigned = Assign(settings => settings.trace = true);
            var host = new OperationHost(new OperationCatalog(Array.Empty<Assembly>), null);

            Assert.AreSame(assigned, host.Settings, "The host did not read the asset assigned in Project Settings.");
            Assert.IsTrue(host.Settings.trace, "The host's tracing is off although the assigned asset turns it on.");
        }

        [Test]
        public void WithNoneAssignedLoadingTwiceReturnsTheSameDefault() {
            var first = OperationSettings.Load();
            var second = OperationSettings.Load();

            Assert.IsNotNull(first, "No default was created.");
            Assert.AreSame(first, second, "Loading twice created two defaults.");
            Assert.IsFalse(CoreKit.Settings.TryGet(out OperationSettings _), "The default counted as assigned.");
        }

        [Test]
        public void TheDefaultHoldsTheClassValues() {
            var settings = OperationSettings.Load();

            Assert.IsFalse(settings.trace);
            CollectionAssert.IsEmpty(settings.disabledGroups);
            Assert.AreEqual(4096, settings.maximumLineLength);
            Assert.AreEqual(200, settings.maximumResultLines);
            Assert.AreEqual(1000, settings.maximumHistoryEntries);
            Assert.AreEqual(OperationSettings.DefaultDraftsFolder, settings.draftsFolder);
            Assert.AreEqual(OperationSettings.DefaultLedgerFolder, settings.ledgerFolder);
            Assert.AreEqual(400, settings.stillnessDelayMilliseconds);
            Assert.AreEqual(50, settings.checkBudgetMilliseconds);
            Assert.AreEqual(80, settings.maximumStoredValueLength);
        }

        [Test]
        public void NoOperationsSourceCallsResources() {
            var packageRoot = PackageRoot();
            var calling = Directory.GetFiles(Path.Combine(packageRoot, OperationsFolder), "*.cs",
                    SearchOption.AllDirectories)
                .Where(file => File.ReadAllText(file).Contains("Resources", StringComparison.Ordinal))
                .Select(file => Path.GetRelativePath(packageRoot, file).Replace(Path.DirectorySeparatorChar, '/'))
                .ToArray();

            CollectionAssert.IsEmpty(calling, "These operations sources name Resources.");
        }

        [Test]
        public void TheAssetNameConstantServesOnlyTheCreateMenuAndTheDefaultFileName() {
            var menu = typeof(OperationSettings).GetCustomAttribute<CreateAssetMenuAttribute>();
            Assert.IsNotNull(menu, "OperationSettings has no Create menu entry.");

            var constants = typeof(OperationSettings)
                .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string)
                                && (string)field.GetRawConstantValue() == menu.fileName)
                .ToArray();
            Assert.AreEqual(1, constants.Length, "The Create menu's file name is not one constant.");

            var name = constants[0].Name;
            var lines = File.ReadAllLines(Path.Combine(PackageRoot(), SettingsFile))
                .Where(line => Regex.IsMatch(line, "\\b" + name + "\\b"))
                .Select(line => line.Trim())
                .ToArray();

            Assert.AreEqual(2, lines.Length,
                name + " is used beyond its declaration and the Create menu:\n" + string.Join("\n", lines));
            Assert.IsTrue(lines.Any(line => line.StartsWith("[CreateAssetMenu(", StringComparison.Ordinal)
                                            && line.Contains("fileName = " + name, StringComparison.Ordinal)),
                name + " does not name the Create menu's file name.");
            Assert.IsTrue(lines.Any(line => line.Contains("const string " + name + " =", StringComparison.Ordinal)),
                name + " is not declared in " + SettingsFile + ".");
        }

        private OperationSettings Assign(Action<OperationSettings> fill) {
            var settings = ScriptableObject.CreateInstance<OperationSettings>();
            fill(settings);
            AssetDatabase.CreateAsset(settings, _folder.Path + "/AssignedOperationSettings.asset");
            EditorBuildSettings.AddConfigObject(ConfigObjectKey, settings, true);
            return settings;
        }

        private static string PackageRoot() {
            var package = PackageInfo.FindForAssembly(typeof(OperationSettings).Assembly);
            Assert.IsNotNull(package, "Core's package was not found.");
            return package.resolvedPath;
        }
    }
}
