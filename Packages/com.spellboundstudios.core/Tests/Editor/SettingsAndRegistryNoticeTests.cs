// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Registries;
using Spellbound.Core.Settings;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsAndRegistryNoticeTests {
        private readonly List<Object> _created = new();
        private RecordingLogSink _sink;
        private SettingsLookupState _state;

        [SetUp]
        public void ForgetEverySettingsAsset() {
            _state = new SettingsLookupState(true);
            _sink = new RecordingLogSink(LogLevel.Verbose);
        }

        [TearDown]
        public void DestroyTheCreatedAssets() {
            _state.Dispose();

            foreach (var created in _created) {
                if (created != null)
                    Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void ASecondSettingsAssetAnnouncedForOneTypeWarnsOnceAtTheSinkNamingBoth() {
            var first = Created(ScriptableObject.CreateInstance<RetryTestSettings>());
            first.name = "FirstAnnouncedSettings";
            var second = Created(ScriptableObject.CreateInstance<RetryTestSettings>());
            second.name = "SecondAnnouncedSettings";
            SettingsLookup.ReadsStoredAssets = false;
            SettingsLookup.Announce(Listing((typeof(RetryTestSettings), first)));

            using (Log.SuspendSinks())
            using (Log.AddScopedSink(_sink, null, LogLevel.Verbose))
                SettingsLookup.Announce(Listing((typeof(RetryTestSettings), second)));

            Assert.AreEqual(1, _sink.Count);
            Assert.AreEqual(1, _sink.CountOf(LogLevel.Warning));
            StringAssert.Contains("'FirstAnnouncedSettings'", _sink.Entries[0].Message);
            StringAssert.Contains("'SecondAnnouncedSettings'", _sink.Entries[0].Message);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnEmptyRegistryWarnsAtTheSinkOncePerRegistryNamingTheEntriesType() {
            using (Log.SuspendSinks())
            using (Log.AddScopedSink(_sink, null, LogLevel.Verbose)) {
                using var first = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>();
                Assert.AreEqual(0, first.Count);
                first.Reload();
                Assert.AreEqual(0, first.Count);
                Assert.AreEqual(1, _sink.Count, "The first registry did not warn exactly once.");

                using var second = AssetRegistry<RegistryTestDefinition>.FromEntriesAsset<RegistryTestEntries>();
                Assert.AreEqual(0, second.Count);
            }

            Assert.AreEqual(2, _sink.Count);
            Assert.AreEqual(2, _sink.CountOf(LogLevel.Warning));

            foreach (var entry in _sink.Entries)
                StringAssert.Contains(nameof(RegistryTestEntries), entry.Message);

            LogAssert.NoUnexpectedReceived();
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
