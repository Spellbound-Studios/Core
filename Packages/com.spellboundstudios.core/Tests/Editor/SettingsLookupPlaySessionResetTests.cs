// Copyright (c) Spellbound Studios. All rights reserved.

using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsLookupPlaySessionResetTests {
        private SettingsLookupState _state;
        private RetryTestSettings _overriding;

        [SetUp]
        public void CreateAnOverrideInstance() {
            _state = new SettingsLookupState(true);
            _overriding = ScriptableObject.CreateInstance<RetryTestSettings>();
        }

        [TearDown]
        public void ForgetEverything() {
            _state.Dispose();
            Object.DestroyImmediate(_overriding);
        }

        [Test]
        public void APlaySessionForgetsTheKeptDefaultAndTheOpenOverride() {
            var kept = CoreKit.Settings.Get<RetryTestSettings>();
            Assert.IsNotNull(kept, "No default was created.");
            var scope = CoreKit.Settings.Override(_overriding);

            SettingsLookupState.ForgetEverything();

            var fresh = CoreKit.Settings.Get<RetryTestSettings>();
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(kept, fresh, "The play session kept the previous default.");
            Assert.AreNotSame(_overriding, fresh, "The play session kept the open override.");
            Assert.IsFalse(CoreKit.Settings.TryGet(out RetryTestSettings _));

            scope.Dispose();

            Assert.AreSame(fresh, CoreKit.Settings.Get<RetryTestSettings>(),
                "Closing an override from the previous session changed the new session's answer.");
        }

        [Test]
        public void TheResetRunsWhenAPlaySessionStarts() {
            var reset = SettingsLookupState.PlaySessionReset;
            Assert.IsNotNull(reset);

            var attribute = reset.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();

            Assert.IsNotNull(attribute, "The settings lookup's reset does not run when a play session starts.");
            Assert.AreEqual(RuntimeInitializeLoadType.SubsystemRegistration, attribute.loadType);
        }
    }
}
