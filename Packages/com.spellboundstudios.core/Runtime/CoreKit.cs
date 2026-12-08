// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Intents;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Packing;
using Spellbound.Core.Participants;
using Spellbound.Core.Settings;
using Spellbound.Core.Simulation;
using UnityEngine;

namespace Spellbound.Core {
    public static class CoreKit {
        private static OperationHost _operations;

        public static OperationHost Operations => _operations;

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void BuildOperations() {
            _operations = new OperationHost();
        }

        public static class Settings {
            public static event Action<Type, SettingsAsset> Changed {
                add => SettingsLookup.Changed += value;
                remove => SettingsLookup.Changed -= value;
            }

            public static T Get<T>() where T : SettingsAsset => SettingsLookup.Get<T>();

            public static bool TryGet<T>(out T settings) where T : SettingsAsset =>
                SettingsLookup.TryGet(out settings);

            public static IDisposable Override<T>(T instance) where T : SettingsAsset =>
                SettingsLookup.Override(typeof(T), instance);
        }

        public static class Packing {
            public static string Describe(Type type) => PackedLayoutDescription.Describe(type);

            public static ulong Fingerprint(Type type) => PackedLayoutFingerprint.Of(type);

            public static ulong Fingerprint(Type type, out bool coversEncoding) =>
                PackedLayoutFingerprint.Of(type, out coversEncoding);

            public static T FromBytes<T>(ReadOnlySpan<byte> bytes, in PackingLimits limits) where T : IPacker, new() =>
                Packer.FromBytes<T>(bytes, limits);

            public static bool TryPack<T>(in T value, Span<byte> destination, out int written) where T : IPacker =>
                Packer.TryPack(in value, destination, out written);

            public static PooledPackedBytes PackPooled<T>(in T value) where T : IPacker => Packer.PackPooled(in value);

            public static PooledPackedBytes PackPooled<T>(in T value, in PackingLimits limits) where T : IPacker =>
                Packer.PackPooled(in value, limits);

            public static PooledPackedBytes PackPooled(Packer.PackWriter writer) => Packer.PackPooled(writer);

            public static bool TryUnpack<T>(ReadOnlySpan<byte> bytes, out T value) where T : IPacker, new() =>
                Packer.TryUnpack(bytes, out value);

            public static bool PackDelta(ReadOnlySpan<byte> baseline, ReadOnlySpan<byte> current,
                Span<byte> destination, out int written) =>
                PayloadDelta.Pack(baseline, current, destination, out written);

            public static bool TryUnpackDelta(ReadOnlySpan<byte> baseline, ReadOnlySpan<byte> delta,
                Span<byte> destination, out int written) =>
                PayloadDelta.TryUnpack(baseline, delta, destination, out written);
        }

        public static class Observations {
            public static Counter Counter(string key, string description) =>
                ObservationRegistry.Counter(key, description);

            public static Guard Guard(string key, string description) =>
                ObservationRegistry.Guard(key, description, GuardPolicyValues.Default);

            public static Guard Guard(string key, string description, GuardPolicyValues defaults) =>
                ObservationRegistry.Guard(key, description, defaults);

            public static Guard FindGuard(ObservationKey key) => Spellbound.Core.Observations.Guard.Find(key);

            public static Occurrence Occurrence(string key, string description) =>
                ObservationRegistry.Occurrence(key, description);

            public static Gauge Gauge(string key, string description) =>
                ObservationRegistry.Gauge(key, description, ObservationUnit.Count);

            public static Gauge Gauge(string key, string description, ObservationUnit unit) =>
                ObservationRegistry.Gauge(key, description, unit);

            public static Cost Cost(string key, string description) =>
                ObservationRegistry.Cost(key, description, ObservationUnit.Milliseconds, double.NaN, 0);

            public static Cost Cost(string key, string description, ObservationUnit unit) =>
                ObservationRegistry.Cost(key, description, unit, double.NaN, 0);

            public static Cost Cost(string key, string description, ObservationUnit unit, double defaultBudget,
                int defaultQualityLevel) =>
                ObservationRegistry.Cost(key, description, unit, defaultBudget, defaultQualityLevel);

            public static ObservationReason Reason(string name) => ObservationReasons.Register(name);

            public static string ReasonName(uint id) => ObservationReasons.Name(id);

            public static IReadOnlyList<ObservationDeclaration> Declared() => ObservationRegistry.Declared();

            public static ObservationContext CreateContext(string name) =>
                CreateContext(name, null, ObservationContext.DefaultRate);

            public static ObservationContext CreateContext(string name, ObservationSettings settings) =>
                CreateContext(name, settings, ObservationContext.DefaultRate);

            public static ObservationContext CreateContext(string name, ObservationSettings settings,
                TickRate rate) {
                if (string.IsNullOrWhiteSpace(name)) {
                    throw new ArgumentException("An observation context needs a name: the world it belongs to.",
                        nameof(name));
                }

                var trimmed = name.Trim();

                if (string.Equals(trimmed, ObservationContext.DiscardName, StringComparison.Ordinal)) {
                    throw new ArgumentException("The name '" + trimmed + "' is the discard context's; name the world.",
                        nameof(name));
                }

                if (ObservationContexts.Find(trimmed) != null) {
                    throw new ArgumentException("A live observation context is already named '" + trimmed
                                                + "'; dispose it first or name the new world differently.",
                                                nameof(name));
                }

                var context = new ObservationContext(trimmed, ObservationContextKind.World, rate);

                if (settings != null) {
                    settings.ApplyTo(context);
                }

                ObservationContexts.Add(context);
                return context;
            }

            public static ProfilerCounterMirror MirrorToProfiler(ObservationContext context) {
                if (context == null) {
                    throw new ArgumentNullException(nameof(context));
                }

                return new ProfilerCounterMirror(context);
            }

            public static int Compare(IReadOnlyList<ObservationReading> before, IReadOnlyList<ObservationReading> after,
                List<ObservationRatio> ratios) {
                if (before == null) {
                    throw new ArgumentNullException(nameof(before));
                }

                if (after == null) {
                    throw new ArgumentNullException(nameof(after));
                }

                if (ratios == null) {
                    throw new ArgumentNullException(nameof(ratios));
                }

                ratios.Clear();

                for (var i = 0; i < after.Count; i++) {
                    for (var j = 0; j < before.Count; j++) {
                        if (before[j].Key != after[i].Key) {
                            continue;
                        }

                        ratios.Add(new ObservationRatio(after[i].Key, before[j].Value, after[i].Value));
                        break;
                    }
                }

                return ratios.Count;
            }
        }

        public static class Intents {
            public static IntentSequence Sequence(ParticipantId participant) => new IntentSequence(participant);

            public static IntentLedger CreateLedger(TickRate rate, ObservationContext observations) =>
                new IntentLedger(IntentLedgerSettings.DefaultWindowSize,
                    rate.FromSeconds(IntentLedgerSettings.DefaultDepartureGraceSeconds), observations);

            public static IntentLedger CreateLedger(IntentLedgerSettings settings, TickRate rate,
                ObservationContext observations) {
                if (settings == null) {
                    throw new ArgumentNullException(nameof(settings));
                }

                return new IntentLedger(settings.windowSize, rate.FromSeconds(settings.departureGraceSeconds),
                    observations);
            }
        }

        public static class Time {
            public static TickClock StartClock(ITickSource source, UnityEngine.SceneManagement.Scene scene,
                ObservationContext observations) {
                if (!scene.IsValid() || !scene.isLoaded) {
                    throw new ArgumentException("A clock starts in a loaded scene.", nameof(scene));
                }

                var clock = new TickClock(source, observations);
                clock.Driver = TickClockDriver.Attach(clock, scene);
                return clock;
            }

            public static TickClock StartClock(TickRate rate, UnityEngine.SceneManagement.Scene scene,
                ObservationContext observations) =>
                StartClock(new GameTimeTickSource(rate), scene, observations);

            public static void StopClock(TickClock clock) {
                if (clock?.Driver == null) {
                    return;
                }

                clock.Driver.Stop();
                clock.Driver = null;
            }
        }
    }
}
