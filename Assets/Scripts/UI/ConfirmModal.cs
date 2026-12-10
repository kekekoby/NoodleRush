using System;
using TMPro;
using UnityEngine;

namespace NoodleRush
{
    public class ConfirmModal
    {
        private readonly GameObject root;
        private readonly TMP_Text message;
        private Action onYes;

        public bool IsOpen { get { return root.activeSelf; } }

        public ConfirmModal(Transform parent)
        {
            var screen = UIFactory.CreateScreen(parent, "ConfirmScreen", new Color(0f, 0f, 0f, 0.7f));
            root = screen.gameObject;

            var column = UIFactory.CreateColumn(screen, "ConfirmPanel", new Vector2(900f, 420f), 30f);
            message = UIFactory.CreateText(column, "Are you sure?", 44f);
            UIFactory.Size(message, 800f, 150f);

            var row = UIFactory.CreateRow(column, 700f, 80f, 40f);
            UIFactory.CreateButton(row, "Yes", new Vector2(300f, 80f), () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                var action = onYes;
                Hide();
                if (action != null) action();
            });
            UIFactory.CreateButton(row, "No", new Vector2(300f, 80f), () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                Hide();
            });

            root.SetActive(false);
        }

        public void Show(string text, Action yesAction)
        {
            message.text = text;
            onYes = yesAction;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            root.SetActive(false);
            onYes = null;
        }
    }
}
