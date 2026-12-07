// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Tooling {
    public static class SingletonManager {
        private static readonly Dictionary<Type, object> Singletons = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ClearAll() => Singletons.Clear();

        public static void RegisterSingleton<T>(T singleton) where T : class {
            if (Singletons.TryGetValue(typeof(T), out var registered) && !ReferenceEquals(registered, singleton)) {
                Log.Error("SingletonManager already holds " + registered + " as the " + typeof(T).FullName
                          + "; the second registration, " + singleton + ", was refused.");
                return;
            }

            Singletons[typeof(T)] = singleton;
        }

        public static void UnregisterSingleton<T>() where T : class => Singletons.Remove(typeof(T));

        public static T GetSingletonInstance<T>() where T : class {
            if (!Singletons.TryGetValue(typeof(T), out var instance))
                throw new KeyNotFoundException($"Singleton of type {typeof(T)} not found");

            return (T)instance;
        }

        public static bool TryGetSingletonInstance<T>(out T instance) where T : class {
            if (!Singletons.TryGetValue(typeof(T), out var obj)) {
                instance = null;

                return false;
            }

            instance = (T)obj;

            return true;
        }
    }
}