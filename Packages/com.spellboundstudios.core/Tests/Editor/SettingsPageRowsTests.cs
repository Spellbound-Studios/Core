// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsPageRowsTests {
        private SettingsLookupState _lookup;

        [SetUp]
        public void ForgetTheLookup() {
            _lookup = new SettingsLookupState(true);
        }

        [TearDown]
        public void RestoreTheLookup() {
            _lookup.Dispose();
        }

        [Test]
        public void TheProjectListsEveryConcreteSettingsTypeOnceAndNoAbstractOrGenericOne() {
            var types = SettingsTypes.InProject();

            CollectionAssert.Contains(types, typeof(LogConfig));
            CollectionAssert.Contains(types, typeof(PageTestSettings));
            CollectionAssert.DoesNotContain(types, typeof(SettingsAsset));
            CollectionAssert.DoesNotContain(types, typeof(PageAbstractTestSettings));
            CollectionAssert.DoesNotContain(types, typeof(PageGenericTestSettings<>));
            Assert.IsFalse(types.Any(type => type.IsAbstract || type.ContainsGenericParameters));
            Assert.AreEqual(types.Count, types.Distinct().Count());
        }

        [Test]
        public void AnAssemblyInAPackageIsOwnedByThatPackage() {
            var core = PackageInfo.FindForAssembly(typeof(SettingsAsset).Assembly);
            var testFramework = PackageInfo.FindForAssembly(typeof(LogAssert).Assembly);
            Assert.IsNotNull(core, "Core's assembly has no package.");
            Assert.IsNotNull(testFramework, "The test framework's assembly has no package.");
            Assert.AreNotEqual(core.name, testFramework.name);

            Assert.AreEqual(core.displayName, SettingsTypes.OwnerOf(typeof(PageTestSettings)));
            Assert.AreEqual(testFramework.displayName, SettingsTypes.OwnerOf(typeof(LogAssert).Assembly));
        }

        [Test]
        public void AnAssemblyInNoPackageIsOwnedByTheProject() {
            var engine = typeof(UnityEngine.Object).Assembly;
            Assert.IsNull(PackageInfo.FindForAssembly(engine), "The engine's assembly belongs to a package.");

            Assert.AreEqual("Project", SettingsTypes.OwnerOf(engine));
        }

        [Test]
        public void ProjectSettingsHasASpellboundPage() {
            var method = typeof(SettingsPageProvider).GetMethod(nameof(SettingsPageProvider.Create),
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method);
            Assert.IsNotNull(method.GetCustomAttribute<SettingsProviderAttribute>(),
                "Unity does not find the page without the settings provider attribute.");

            var provider = SettingsPageProvider.Create();

            Assert.AreEqual("Project/Spellbound", provider.settingsPath);
            Assert.AreEqual(SettingsScope.Project, provider.scope);
        }

        [Test]
        public void OpeningThePageShowsEachConcreteTypeInOneRowNamingItsOwnerAndDefaults() {
            var root = new VisualElement();

            SettingsPageProvider.Create().activateHandler(string.Empty, root);

            var page = root.Q<SettingsPage>();
            Assert.IsNotNull(page, "Opening the page drew nothing.");
            var types = SettingsTypes.InProject();
            var rows = page.Query<SettingsRow>().ToList();
            Assert.AreEqual(types.Count, rows.Count);

            foreach (var type in types) {
                var rowsOfType = rows.Where(row => row.SettingsType == type).ToList();
                Assert.AreEqual(1, rowsOfType.Count, type.FullName);
                Assert.AreEqual(SettingsTypes.OwnerOf(type), OwnerText(rowsOfType[0]), type.FullName);
            }

            Assert.IsFalse(rows.Any(row => row.SettingsType.IsAbstract || row.SettingsType.ContainsGenericParameters));
            AssertRow(page, typeof(PageTestSettings), PackageInfo.FindForAssembly(typeof(SettingsAsset).Assembly)
                .displayName);
        }

        [Test]
        public void ATypeOwnedByTheProjectGetsARowSayingProjectBesideThePackageRows() {
            var types = SettingsTypes.InProject();

            var page = new SettingsPage(types,
                type => type == typeof(PageTestSettings) ? SettingsTypes.ProjectOwner : SettingsTypes.OwnerOf(type));

            AssertRow(page, typeof(PageTestSettings), "Project");
            Assert.AreEqual(types.Count, page.Query<SettingsRow>().ToList().Count);
            Assert.AreEqual(PackageInfo.FindForAssembly(typeof(LogConfig).Assembly).displayName,
                OwnerText(page.Query<SettingsRow>().Where(row => row.SettingsType == typeof(LogConfig)).First()));
        }

        private static void AssertRow(SettingsPage page, Type type, string owner) {
            var row = page.Query<SettingsRow>().Where(candidate => candidate.SettingsType == type).First();
            Assert.IsNotNull(row, "No row for " + type.FullName + ".");
            Assert.AreEqual(owner, OwnerText(row));
            Assert.AreEqual("Defaults", row.Q<Label>(className: SettingsPage.AssetClassName).text);
            var assign = row.Q<ObjectField>(className: SettingsPage.AssignClassName);
            Assert.IsNotNull(assign, "The row has no Assign field.");
            Assert.AreEqual(type, assign.objectType);
            Assert.IsFalse(assign.allowSceneObjects);
            Assert.IsNull(assign.value);
            var create = row.Q<Button>(className: SettingsPage.CreateClassName);
            Assert.IsNotNull(create, "The row has no Create button.");
            Assert.AreEqual("Create", create.text);
        }

        private static string OwnerText(SettingsRow row) {
            var owner = row.Q<Label>(className: SettingsPage.OwnerClassName);
            Assert.IsNotNull(owner, "The row names no owner.");
            return owner.text;
        }
    }
}
