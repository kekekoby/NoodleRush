using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleRush
{
    public class MainMenuController : MonoBehaviour
    {
        private Vector3 cameraBase;
        private Vector3 lookTarget;

        private RectTransform mainScreen;
        private RectTransform howToScreen;
        private SettingsPanel settings;
        private ConfirmModal confirm;
        private Camera cam;

        private const string HowToText =
            "Serve every customer noodles cooked exactly how they ordered.\n\n" +
            "Each customer shows an order bubble (Hard, Reg., Soft...). Press that lane's key once to drop the noodles in, and the bar starts rising. " +
            "Press the same key again to pull them out when the bar is in the ordered zone.\n\n" +
            "Exact zone = PERFECT (combo bonus). One zone off = Close (few points). Anything else = Miss. " +
            "Pressing a key when its lane has no order costs you points and breaks your combo.\n\n" +
            "Clear all 4 shifts by getting enough Perfects in each. Keys default to A S D F and can be changed in Settings. Esc pauses.";

        private void Awake()
        {
            Time.timeScale = 1f;
            cam = Camera.main;
            cameraBase = cam.transform.position;
            lookTarget = cameraBase + cam.transform.forward * 8f;

            var canvas = UIFactory.CreateCanvas("MenuCanvas", 0);
            UIFactory.EnsureEventSystem();

            BuildMain(canvas.transform);
            BuildHowTo(canvas.transform);
            settings = SettingsPanel.Create(canvas.transform, CloseSettings);
            confirm = new ConfirmModal(canvas.transform);
        }

        private void Start()
        {
            AudioManager.Instance.PlayMusic();
        }

        private void BuildMain(Transform parent)
        {
            mainScreen = UIFactory.CreateRect("MainScreen", parent);
            UIFactory.Stretch(mainScreen);

            var column = UIFactory.CreateColumn(mainScreen, "MenuPanel", new Vector2(760f, 780f), 20f);

            column.anchorMin = column.anchorMax = new Vector2(0.27f, 0.5f);   // left side, so the scene shows on the right

            var title = UIFactory.CreateText(column, "NOODLE RUSH", 96f, TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Size(title, 700f, 130f);
            var subtitle = UIFactory.CreateText(column, " ", 36f);
            UIFactory.Size(subtitle, 700f, 60f);

            var size = new Vector2(520f, 84f);
            UIFactory.CreateButton(column, "Start Game", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                GameFlow.LoadKitchen();
            });
            UIFactory.CreateButton(column, "How to Play", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                mainScreen.gameObject.SetActive(false);
                howToScreen.gameObject.SetActive(true);
            });
            UIFactory.CreateButton(column, "Settings", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                mainScreen.gameObject.SetActive(false);
                settings.Open();
            });
            UIFactory.CreateButton(column, "Quit", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                confirm.Show("Quit the game?", GameFlow.QuitGame);
            });
        }

        private void BuildHowTo(Transform parent)
        {
            howToScreen = UIFactory.CreateScreen(parent, "HowToScreen", new Color(0f, 0f, 0f, 0.75f));
            var column = UIFactory.CreateColumn(howToScreen, "HowToPanel", new Vector2(1300f, 860f), 24f);

            var title = UIFactory.CreateText(column, "HOW TO PLAY", 56f, TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Size(title, 1200f, 70f);

            var body = UIFactory.CreateText(column, HowToText, 32f, TextAlignmentOptions.TopLeft);
            UIFactory.Size(body, 1200f, 600f);

            UIFactory.CreateButton(column, "Back", new Vector2(400f, 70f), () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                CloseHowTo();
            });
            howToScreen.gameObject.SetActive(false);
        }

        private void CloseHowTo()
        {
            howToScreen.gameObject.SetActive(false);
            mainScreen.gameObject.SetActive(true);
        }

        private void CloseSettings()
        {
            settings.Close();
            mainScreen.gameObject.SetActive(true);
        }

        private void Update()
        {
            // Slow camera sway so the menu backdrop feels alive.
            cam.transform.position = cameraBase + new Vector3(Mathf.Sin(Time.time * 0.3f) * 0.7f, 0f, 0f);
            cam.transform.LookAt(lookTarget);

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (SettingsPanel.IsListening || SettingsPanel.CancelFrame == Time.frameCount) return;

            if (confirm.IsOpen) confirm.Hide();
            else if (settings.IsOpen) CloseSettings();
            else if (howToScreen.gameObject.activeSelf) CloseHowTo();
        }
    }
}
