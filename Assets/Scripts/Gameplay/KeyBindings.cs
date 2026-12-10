using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleRush
{
    public static class KeyBindings
    {
        public const int LaneCount = 4;

        private const string PrefPrefix = "binding_lane_";
        private static readonly Key[] DefaultKeys = { Key.A, Key.S, Key.D, Key.F };
        private static readonly Key[] keys = new Key[LaneCount];
        private static bool loaded;

        public static event Action<int, Key> BindingChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            BindingChanged = null;
        }

        public static Key Get(int lane)
        {
            EnsureLoaded();
            return keys[lane];
        }

        public static void Set(int lane, Key key)
        {
            EnsureLoaded();
            if (key == Key.None) return;

            Key previous = keys[lane];
            if (previous == key) return;

            for (int other = 0; other < LaneCount; other++)
            {
                if (other != lane && keys[other] == key)
                {
                    keys[other] = previous;
                    Save(other);
                    BindingChanged?.Invoke(other, previous);
                }
            }

            keys[lane] = key;
            Save(lane);
            BindingChanged?.Invoke(lane, key);
        }

        public static void ResetToDefaults()
        {
            EnsureLoaded();
            for (int i = 0; i < LaneCount; i++)
            {
                keys[i] = DefaultKeys[i];
                Save(i);
                BindingChanged?.Invoke(i, keys[i]);
            }
        }

        public static bool IsPressedThisFrame(int lane)
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard[Get(lane)].wasPressedThisFrame;
        }

        public static string GetDisplayName(int lane)
        {
            return Get(lane).ToString();
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;

            for (int i = 0; i < LaneCount; i++)
            {
                int stored = PlayerPrefs.GetInt(PrefPrefix + i, (int)DefaultKeys[i]);
                keys[i] = Enum.IsDefined(typeof(Key), stored) && stored != (int)Key.None
                    ? (Key)stored
                    : DefaultKeys[i];
            }
            loaded = true;
        }

        private static void Save(int lane)
        {
            PlayerPrefs.SetInt(PrefPrefix + lane, (int)keys[lane]);
            PlayerPrefs.Save();
        }
    }
}
