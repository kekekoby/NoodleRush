using System.Collections;
using UnityEngine;

namespace NoodleRush
{
    public class Customer : MonoBehaviour
    {
        private static readonly Color[] SkinTones =
        {
            new Color(0.96f, 0.80f, 0.66f), new Color(0.87f, 0.68f, 0.52f), new Color(0.72f, 0.52f, 0.38f)
        };

        [SerializeField] private Transform visual;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Renderer headRenderer;

        [Tooltip("Menu scene only: stay visible and idle instead of waiting for an order.")]
        [SerializeField] private bool alwaysVisible;

        private Color skin;
        private Coroutine routine;
        private bool present;
        private bool reacting;
        private float bobSeed;

        private void Awake()
        {
            bobSeed = Random.value * 10f;
            if (alwaysVisible)
            {
                present = true;   // sits at the counter and bobs, used by the main menu
                return;
            }
            visual.localScale = Vector3.zero;   // visible in the editor, hidden until an order arrives
        }

        public void Enter(Color shirt)
        {
            skin = SkinTones[Random.Range(0, SkinTones.Length)];
            bodyRenderer.material.color = shirt;
            headRenderer.material.color = skin;
            present = true;
            reacting = false;
            Restart(ScaleTo(1f, 0.25f));
        }

        public void React(Judgement judgement)
        {
            Restart(ReactRoutine(judgement));
        }

        private void Update()
        {
            if (present && !reacting)
                visual.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2f + bobSeed) * 0.02f, 0f);
        }

        private void Restart(IEnumerator next)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(next);
        }

        private IEnumerator ScaleTo(float target, float duration)
        {
            float start = visual.localScale.x;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                visual.localScale = Vector3.one * Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            visual.localScale = Vector3.one * target;
        }

        private IEnumerator ReactRoutine(Judgement judgement)
        {
            reacting = true;
            Color tint = judgement == Judgement.Perfect ? new Color(0.55f, 1f, 0.55f)
                       : judgement == Judgement.Close ? new Color(1f, 0.9f, 0.5f)
                       : new Color(1f, 0.45f, 0.4f);
            headRenderer.material.color = Color.Lerp(skin, tint, 0.65f);

            const float duration = 0.6f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float x = 0f;
                float y = 0f;
                if (judgement == Judgement.Perfect) y = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 0.25f;
                else if (judgement == Judgement.Close) y = Mathf.Sin(k * Mathf.PI) * 0.08f;
                else x = Mathf.Sin(k * Mathf.PI * 8f) * 0.1f * (1f - k);
                visual.localPosition = new Vector3(x, y, 0f);
                yield return null;
            }
            visual.localPosition = Vector3.zero;

            yield return ScaleTo(0f, 0.25f);
            present = false;
            reacting = false;
        }
    }
}
