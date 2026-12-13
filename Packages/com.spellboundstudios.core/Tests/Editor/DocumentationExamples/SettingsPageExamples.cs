// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class SettingsPageExamples {
        public static void ReadTheSettings(AudioSource music) {
            var sound = CoreKit.Settings.Get<SoundSettings>();
            music.volume = sound.musicVolume;

            if (!CoreKit.Settings.TryGet<SoundSettings>(out var assigned)) {
                Log.Info("No Sound Settings asset is assigned, so the defaults apply.");
            }
        }

        public static void FollowAChange(AudioSource music) {
            CoreKit.Settings.Changed += (type, settings) => {
                if (settings is SoundSettings changed) {
                    music.volume = changed.musicVolume;
                }
            };
        }

        public static void UseOtherValuesInATest() {
            var quiet = ScriptableObject.CreateInstance<SoundSettings>();
            quiet.musicVolume = 0f;

            using (CoreKit.Settings.Override(quiet)) {
                Assert.AreEqual(0f, CoreKit.Settings.Get<SoundSettings>().musicVolume);
            }
        }

        public static void FindAnEntry(StableId savedId) {
            var palettes = AssetRegistry<ColorPalette>.FromEntriesAsset<ColorPaletteEntries>(palette => palette.name);
            var warm = palettes.Get("Warm");

            if (palettes.TryGet(savedId, out var saved)) {
                Log.Info("The saved palette is " + saved.name + ".");
            }
        }

        public static void WriteAReference(ColorPalette warm) {
            Span<byte> buffer = stackalloc byte[8];
            RegistryPacker.Write(ref buffer, warm);
        }

        public static void ReadAReference(ReadOnlySpan<byte> bytes, AssetRegistry<ColorPalette> palettes) {
            var loaded = RegistryPacker.Read(ref bytes, palettes);
        }
    }
}
