// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spellbound.Core.Simulation {
    internal sealed class TickClockDriver : MonoBehaviour {
        private const string ObjectName = "Spellbound Tick Clock";

        internal TickClock Clock { get; private set; }

        internal static TickClockDriver Attach(TickClock clock, Scene scene) {
            var host = new GameObject(ObjectName) {
                hideFlags = Application.isPlaying
                    ? HideFlags.HideInHierarchy
                    : HideFlags.HideInHierarchy | HideFlags.DontSave
            };

            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<TickClockAdvanceStep>().Clock = clock;
            host.AddComponent<TickClockFinishStep>().Clock = clock;
            var driver = host.AddComponent<TickClockDriver>();
            driver.Clock = clock;
            return driver;
        }

        internal void Stop() {
            if (Application.isPlaying) {
                Destroy(gameObject);
            }
            else {
                DestroyImmediate(gameObject);
            }
        }
    }
}
