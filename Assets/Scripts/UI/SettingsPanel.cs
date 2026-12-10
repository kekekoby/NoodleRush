using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NoodleRush
{
    public class SettingsPanel : MonoBehaviour
    {
        public static bool IsListening { get; private set; }

        public static int CancelFrame { get; private set; } = -1;

        private readonly Button[] keyButtons = new Button[KeyBindings.LaneCount];
        private Action onBack;
        private int listeningLane = -1;

        public bool IsOpen { get { return gameObject.activeSelf; } }

        public static SettingsPanel Create(Transform parent, Action onBack)
        {
            var screen = UIFactory.CreateScreen(parent, "SettingsScreen", new Color(0f, 0f, 0f, 0.75f));
            var panel = screen.gameObject.AddComponent<SettingsPanel>();
            panel.onBack = onBack;
            panel.Build(screen);
            screen.gameObject.SetActive(false);
            return panel;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            RefreshKeyLabels();
        }

        public void Close()
        {
            StopListening();
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            StopListening();
        }

        private void Build(RectTransform screen)
        {
            var column = UIFactory.CreateColumn(screen, "SettingsPanel", new Vector2(1100f, 780f), 12f);

            var title = UIFactory.CreateText(column, "SETTINGS", 56f, TMPro.TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Size(title, 1000f, 70f);

            UIFactory.CreateSlider(column, "Master Volume", GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            UIFactory.CreateSlider(column, "Music Volume", GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            UIFactory.CreateSlider(column, "Sound FX Volume", GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);

            CycleButton(column, () => "Highlight Ordered Zone: " + (GameSettings.ShowTargetHint ? "On" : "Off"),
                () => GameSettings.ShowTargetHint = !GameSettings.ShowTargetHint);

            var keysLabel = UIFactory.CreateText(column, "Lane Keys (click one, then press a new key)", 28f);
            UIFactory.Size(keysLabel, 1000f, 40f);

            var row = UIFactory.CreateRow(column, 1000f, 56f, 20f);
            for (int i = 0; i < KeyBindings.LaneCount; i++)
            {
                int lane = i;
                keyButtons[i] = UIFactory.CreateButton(row, "Lane", new Vector2(235f, 56f), () => BeginListening(lane));
            }

            UIFactory.CreateButton(column, "Reset Keys to A S D F", new Vector2(1000f, 56f), () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                StopListening();
                KeyBindings.ResetToDefaults();
                RefreshKeyLabels();
            });

            UIFactory.CreateButton(column, "Back", new Vector2(1000f, 60f), () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                if (onBack != null) onBack();
            });

            RefreshKeyLabels();
        }

        private Button CycleButton(Transform parent, Func<string> label, Action next)
        {
            Button button = null;
            button = UIFactory.CreateButton(parent, label(), new Vector2(1000f, 56f), () =>
            {
                next();
                UIFactory.SetLabel(button, label());
                AudioManager.Instance.PlaySfx(Sfx.Click);
            });
            return button;
        }

        private void BeginListening(int lane)
        {
            AudioManager.Instance.PlaySfx(Sfx.Click);
            listeningLane = lane;
            IsListening = true;
            RefreshKeyLabels();
        }

        private void StopListening()
        {
            listeningLane = -1;
            IsListening = false;
            RefreshKeyLabels();
        }

        private void RefreshKeyLabels()
        {
            for (int i = 0; i < keyButtons.Length; i++)
            {
                if (keyButtons[i] == null) continue;
                string text = (i == listeningLane)
                    ? "Press a key..."
                    : "Lane " + (i + 1) + ": " + KeyBindings.GetDisplayName(i);
                UIFactory.SetLabel(keyButtons[i], text);
            }
        }

        private void Update()
        {
            if (listeningLane < 0) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelFrame = Time.frameCount;
                StopListening();
                return;
            }

            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame || key.keyCode == Key.None) continue;
                KeyBindings.Set(listeningLane, key.keyCode);
                AudioManager.Instance.PlaySfx(Sfx.Click);
                StopListening();
                break;
            }
        }
    }
}
