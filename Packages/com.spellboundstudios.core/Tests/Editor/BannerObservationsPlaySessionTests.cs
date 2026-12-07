// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests {
    public class BannerObservationsPlaySessionTests {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static;
        private const string ValidationSessionTypeName = "Spellbound.Core.Authoring.Editor.ValidationSession";

        private static readonly Type ValidationSessionType =
            typeof(DefinitionInspectorBanner).Assembly.GetType(ValidationSessionTypeName);

        private List<ObservationContext> _liveBefore;
        private object _bannerBefore;

        [SetUp]
        public void RememberLiveContexts() {
            _liveBefore = new List<ObservationContext>(ObservationContexts.All);
            _bannerBefore = BannerField().GetValue(null);
        }

        [TearDown]
        public void RestoreLiveContexts() {
            foreach (var context in new List<ObservationContext>(ObservationContexts.All)) {
                if (!IsAmong(context, _liveBefore)) {
                    context.Dispose();
                }
            }

            ResetObservationContexts();

            foreach (var context in _liveBefore) {
                ObservationContexts.Add(context);
            }

            BannerField().SetValue(null, _bannerBefore);
        }

        [Test]
        public void TheBannerContextIsLiveAfterAPlaySessionReset() {
            Assert.IsTrue(IsAmong(BannerObservations(), ObservationContexts.All),
                "The banner context was not live before the reset.");

            ResetObservationContexts();

            Assert.IsTrue(IsAmong(BannerObservations(), ObservationContexts.All),
                "The banner context kept a context the play session reset dropped from the live list.");
        }

        private static ObservationContext BannerObservations() {
            var property = ValidationSessionType.GetProperty("BannerObservations", PublicStatic);
            Assert.IsNotNull(property);
            return (ObservationContext)property.GetValue(null);
        }

        private static FieldInfo BannerField() {
            var field = ValidationSessionType.GetField("_bannerObservations", PrivateStatic);
            Assert.IsNotNull(field);
            return field;
        }

        private static void ResetObservationContexts() {
            var reset = typeof(ObservationContexts).GetMethod("ResetForPlaySession", PrivateStatic);
            Assert.IsNotNull(reset);
            reset.Invoke(null, null);
        }

        private static bool IsAmong(ObservationContext context, IReadOnlyList<ObservationContext> contexts) {
            foreach (var candidate in contexts) {
                if (ReferenceEquals(candidate, context)) {
                    return true;
                }
            }

            return false;
        }
    }
}
