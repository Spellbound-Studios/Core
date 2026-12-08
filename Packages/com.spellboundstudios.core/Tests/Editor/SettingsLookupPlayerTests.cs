// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Settings;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsLookupPlayerTests {
        private readonly List<Object> _created = new();
        private SettingsLookupState _state;
        private RetryTestSettings _first;
        private RetryTestSettings _second;

        [SetUp]
        public void KeepADefaultInAPlayer() {
            _state = new SettingsLookupState(true);
            _first = Created(ScriptableObject.CreateInstance<RetryTestSettings>());
            _first.name = "FirstRetrySettings";
            _second = Created(ScriptableObject.CreateInstance<RetryTestSettings>());
            _second.name = "SecondRetrySettings";
            SettingsLookup.ReadsStoredAssets = false;
        }

        [TearDown]
        public void ForgetTheAnnouncedAssets() {
            _state.Dispose();

            foreach (var created in _created) {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void AManifestAnnouncingReplacesTheKeptDefaultAndRaisesChanged() {
            var kept = CoreKit.Settings.Get<RetryTestSettings>();
            Assert.IsNotNull(kept, "No default was kept before the announcement.");

            SettingsLookup.Announce(Listing((typeof(RetryTestSettings), _first)));

            Assert.AreSame(_first, CoreKit.Settings.Get<RetryTestSettings>());
            Assert.AreEqual(1, _state.Changes.Count, "Changed was not raised once for the announcement.");
            Assert.AreEqual(typeof(RetryTestSettings), _state.Changes[0].type);
            Assert.AreSame(_first, _state.Changes[0].instance);
        }

        [Test]
        public void AWokenManifestAnnouncesTheAssetsItLists() {
            var listing = Listing((typeof(RetryTestSettings), _first));

            Created(Object.Instantiate(listing));

            Assert.AreSame(_first, CoreKit.Settings.Get<RetryTestSettings>(),
                "A manifest that woke in a player did not announce the asset it lists.");
        }

        [Test]
        public void ASubclassAssetListedUnderItsBaseTypeIsFoundByTheBaseType() {
            var derived = Created(ScriptableObject.CreateInstance<ManifestDerivedTestSettings>());

            SettingsLookup.Announce(Listing((typeof(ManifestBaseTestSettings), derived)));

            Assert.AreSame(derived, CoreKit.Settings.Get<ManifestBaseTestSettings>());
            Assert.AreEqual(1, _state.Changes.Count, "Changed was not raised once for the announcement.");
            Assert.AreEqual(typeof(ManifestBaseTestSettings), _state.Changes[0].type);
            Assert.IsFalse(CoreKit.Settings.TryGet(out ManifestDerivedTestSettings _),
                "The asset was found under a type it is not listed under.");
        }

        [Test]
        public void ASecondManifestReplacesTheFirstWithOneWarning() {
            CoreKit.Settings.Get<RetryTestSettings>();
            SettingsLookup.Announce(Listing((typeof(RetryTestSettings), _first)));
            _state.Changes.Clear();

            LogAssert.Expect(LogType.Warning,
                new Regex("'SecondRetrySettings' now applies in place of 'FirstRetrySettings'"));
            SettingsLookup.Announce(Listing((typeof(RetryTestSettings), _second)));

            Assert.AreSame(_second, CoreKit.Settings.Get<RetryTestSettings>());
            Assert.AreEqual(1, _state.Changes.Count, "Changed was not raised once for the second announcement.");
            Assert.AreSame(_second, _state.Changes[0].instance);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TryGetReturnsTrueWithTheListedAsset() {
            SettingsLookup.Announce(Listing((typeof(RetryTestSettings), _first)));

            Assert.IsTrue(CoreKit.Settings.TryGet(out RetryTestSettings settings));
            Assert.AreSame(_first, settings);
        }

        [Test]
        public void ASettingsAssetWakingOutsideAManifestIsNotAnnounced() {
            var woken = Created(ScriptableObject.CreateInstance<RetryTestSettings>());

            Assert.IsFalse(CoreKit.Settings.TryGet(out RetryTestSettings _),
                "A settings asset that woke outside a manifest was announced.");
            Assert.AreNotSame(woken, CoreKit.Settings.Get<RetryTestSettings>());
            Assert.IsEmpty(_state.Changes, "A settings asset that woke outside a manifest raised Changed.");
        }

        [Test]
        public void AnEntryWhoseKeyNamesNoTypeOfItsAssetIsIgnored() {
            SettingsLookup.Announce(Listing((typeof(PreloadTestSettings), _first)));

            Assert.IsFalse(CoreKit.Settings.TryGet(out PreloadTestSettings _));
            Assert.IsFalse(CoreKit.Settings.TryGet(out RetryTestSettings _));
            Assert.IsEmpty(_state.Changes);
        }

        [Test]
        public void SettingsAssetDeclaresNoOnEnableForASubclassToCall() {
            var onEnable = typeof(SettingsAsset).GetMethod("OnEnable",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

            Assert.IsNull(onEnable, "SettingsAsset still declares OnEnable.");
        }

        private SettingsManifest Listing(params (Type keyType, SettingsAsset asset)[] listed) {
            return Created(SettingsLookupState.Manifest(listed));
        }

        private T Created<T>(T created) where T : Object {
            _created.Add(created);
            return created;
        }
    }
}
