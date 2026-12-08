// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsLookupOverrideTests {
        private SettingsLookupState _state;
        private RetryTestSettings _outer;
        private RetryTestSettings _inner;

        [SetUp]
        public void CreateOverrideInstances() {
            _state = new SettingsLookupState(true);
            _outer = ScriptableObject.CreateInstance<RetryTestSettings>();
            _inner = ScriptableObject.CreateInstance<RetryTestSettings>();
        }

        [TearDown]
        public void ForgetTheOverrides() {
            _state.Dispose();
            Object.DestroyImmediate(_outer);
            Object.DestroyImmediate(_inner);
        }

        [Test]
        public void GetReturnsTheOverrideInsideTheScopeAndTheEarlierInstanceAfter() {
            var earlier = CoreKit.Settings.Get<RetryTestSettings>();
            Assert.IsNotNull(earlier, "No default was created.");

            using (CoreKit.Settings.Override(_outer)) {
                Assert.AreSame(_outer, CoreKit.Settings.Get<RetryTestSettings>());
                Assert.IsTrue(CoreKit.Settings.TryGet(out RetryTestSettings inside));
                Assert.AreSame(_outer, inside);
            }

            Assert.AreSame(earlier, CoreKit.Settings.Get<RetryTestSettings>());
        }

        [Test]
        public void ChangedIsRaisedWhenTheScopeOpensAndWhenItCloses() {
            var earlier = CoreKit.Settings.Get<RetryTestSettings>();

            var scope = CoreKit.Settings.Override(_outer);
            scope.Dispose();

            Assert.AreEqual(2, _state.Changes.Count, "Changed was not raised once on opening and once on closing.");
            Assert.AreEqual(typeof(RetryTestSettings), _state.Changes[0].type);
            Assert.AreSame(_outer, _state.Changes[0].instance);
            Assert.AreEqual(typeof(RetryTestSettings), _state.Changes[1].type);
            Assert.AreSame(earlier, _state.Changes[1].instance);
        }

        [Test]
        public void ClosingAnInnerScopeReturnsTheOuterOverride() {
            using (CoreKit.Settings.Override(_outer)) {
                using (CoreKit.Settings.Override(_inner)) {
                    Assert.AreSame(_inner, CoreKit.Settings.Get<RetryTestSettings>());
                }

                Assert.AreSame(_outer, CoreKit.Settings.Get<RetryTestSettings>());
            }
        }

        [Test]
        public void DisposingAScopeTwiceRaisesChangedOnce() {
            var scope = CoreKit.Settings.Override(_outer);
            scope.Dispose();
            scope.Dispose();

            Assert.AreEqual(2, _state.Changes.Count);
        }
    }
}
