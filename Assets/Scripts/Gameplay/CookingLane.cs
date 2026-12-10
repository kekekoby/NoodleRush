using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NoodleRush
{
    public class CookingLane : MonoBehaviour
    {
        public enum LaneState { Empty, Waiting, Cooking, Resolved }

        private const float BarWidth = 150f;
        private const float BarHeight = 400f;
        private const float ResolvedSeconds = 1.1f;

        private static readonly Color HintColor = new Color(1f, 0.92f, 0.45f, 1f);
        private static readonly Color GoodColor = new Color(0.35f, 0.85f, 0.4f, 1f);
        private static readonly Color CloseColor = new Color(1f, 0.8f, 0.25f, 1f);
        private static readonly Color BadColor = new Color(0.9f, 0.3f, 0.28f, 1f);
        private static readonly Color CookingColor = new Color(0.2f, 0.6f, 1f, 0.6f);
        private static readonly Color TextDark = new Color(0.15f, 0.15f, 0.2f, 1f);

        public event Action<CookingLane, Judgement> Resolved;

        public event Action<CookingLane> WrongPress;

        public LaneState State { get; private set; } = LaneState.Empty;
        public bool IsFree { get { return State == LaneState.Empty; } }

        private int laneIndex;
        private Camera cam;
        private Customer customer;

        private RectTransform root;
        private CanvasGroup group;
        private RectTransform fillRect;
        private Image fillImage;
        private readonly Image[] zoneImages = new Image[NoodleTypeExtensions.Count];
        private Image bubbleImage;
        private TMP_Text bubbleText;
        private TMP_Text keyText;
        private Image patienceBackground;
        private RectTransform patienceFill;

        private NoodleType target;
        private float fill;
        private float fillSeconds;
        private float patience;
        private float patienceLeft;

        public static CookingLane Create(Transform canvas, int index, Customer customer, Camera cam)
        {
            var go = new GameObject("Lane" + index, typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var lane = go.AddComponent<CookingLane>();
            lane.Init(index, customer, cam);
            return lane;
        }

        private void OnEnable() { KeyBindings.BindingChanged += OnBindingChanged; }
        private void OnDisable() { KeyBindings.BindingChanged -= OnBindingChanged; }

        // ---------- UI construction ----------

        private void Init(int index, Customer owner, Camera camera)
        {
            laneIndex = index;
            customer = owner;
            cam = camera;

            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.97f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(190f, 540f);

            group = gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var bar = UIFactory.CreateImage("Bar", root, new Color(0.15f, 0.15f, 0.2f, 1f));
            var barRect = bar.rectTransform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.sizeDelta = new Vector2(BarWidth, BarHeight);
            barRect.anchoredPosition = new Vector2(0f, -36f);

            for (int v = 0; v < NoodleTypeExtensions.Count; v++)
            {
                zoneImages[v] = UIFactory.CreateImage("Zone" + v, barRect, ZoneColor(v));
                SetZoneAnchors(zoneImages[v].rectTransform, v);
            }

            fillImage = UIFactory.CreateImage("Fill", barRect, CookingColor);
            fillRect = fillImage.rectTransform;
            ApplyFill();

            for (int v = 0; v < NoodleTypeExtensions.Count; v++)
            {
                var label = UIFactory.CreateText(barRect, ((NoodleType)v).ToLabel(), 26f, TextAlignmentOptions.Center, TextDark);
                SetZoneAnchors(label.rectTransform, v);
            }

            // Key badge on top of the bar
            var badge = UIFactory.CreateImage("KeyBadge", root, new Color(0.1f, 0.1f, 0.12f, 1f));
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            badge.rectTransform.pivot = new Vector2(0.5f, 1f);
            badge.rectTransform.sizeDelta = new Vector2(70f, 56f);
            badge.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            keyText = UIFactory.CreateText(badge.transform, "", 40f, TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Stretch(keyText.rectTransform);

            // Order bubble under the bar
            bubbleImage = UIFactory.CreateImage("Bubble", root, Color.white);
            bubbleImage.rectTransform.anchorMin = bubbleImage.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            bubbleImage.rectTransform.pivot = new Vector2(0.5f, 1f);
            bubbleImage.rectTransform.sizeDelta = new Vector2(BarWidth + 30f, 64f);
            bubbleImage.rectTransform.anchoredPosition = new Vector2(0f, -(36f + BarHeight + 12f));
            bubbleText = UIFactory.CreateText(bubbleImage.transform, "", 34f, TextAlignmentOptions.Center, TextDark);
            UIFactory.Stretch(bubbleText.rectTransform);

            // Patience meter under the bubble
            patienceBackground = UIFactory.CreateImage("PatienceBg", root, new Color(0f, 0f, 0f, 0.6f));
            patienceBackground.rectTransform.anchorMin = patienceBackground.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            patienceBackground.rectTransform.pivot = new Vector2(0.5f, 1f);
            patienceBackground.rectTransform.sizeDelta = new Vector2(BarWidth + 30f, 10f);
            patienceBackground.rectTransform.anchoredPosition = new Vector2(0f, -(36f + BarHeight + 12f + 64f + 8f));
            var patienceImage = UIFactory.CreateImage("PatienceFill", patienceBackground.transform, GoodColor);
            patienceFill = patienceImage.rectTransform;
            UIFactory.Stretch(patienceFill);

            RefreshKeyLabel();
            ShowIdle();
        }

        private static Color ZoneColor(int v)
        {
            return v % 2 == 0 ? new Color(0.84f, 0.88f, 0.96f, 1f) : new Color(0.94f, 0.96f, 1f, 1f);
        }

        private static void SetZoneAnchors(RectTransform r, int zone)
        {
            r.anchorMin = new Vector2(0f, zone / (float)NoodleTypeExtensions.Count);
            r.anchorMax = new Vector2(1f, (zone + 1) / (float)NoodleTypeExtensions.Count);
            r.offsetMin = new Vector2(3f, 3f);
            r.offsetMax = new Vector2(-3f, -3f);
        }

        private void ApplyFill()
        {
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, fill);
            fillRect.offsetMin = new Vector2(3f, 0f);
            fillRect.offsetMax = new Vector2(-3f, 0f);
        }

        private void ShowIdle()
        {
            fill = 0f;
            ApplyFill();
            fillImage.color = CookingColor;
            for (int v = 0; v < zoneImages.Length; v++) zoneImages[v].color = ZoneColor(v);
            bubbleImage.gameObject.SetActive(false);
            patienceBackground.gameObject.SetActive(false);
            group.alpha = 0.35f;
        }

        // ---------- public API ----------

        public void Assign(NoodleType orderedType, float timeToFill, float customerPatience, bool showHint, Color shirt)
        {
            target = orderedType;
            fillSeconds = timeToFill;
            patience = customerPatience;
            patienceLeft = customerPatience;
            fill = 0f;

            ShowIdle();
            if (showHint) zoneImages[(int)target].color = HintColor;

            bubbleImage.gameObject.SetActive(true);
            bubbleImage.color = Color.white;
            bubbleText.text = target.ToLabel();
            patienceBackground.gameObject.SetActive(true);
            patienceFill.anchorMax = Vector2.one;
            group.alpha = 1f;

            customer.Enter(shirt);
            State = LaneState.Waiting;
        }

        // ---------- gameplay ----------

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;

            if (State == LaneState.Waiting || State == LaneState.Cooking)
            {
                patienceLeft -= Time.deltaTime;
                patienceFill.anchorMax = new Vector2(Mathf.Clamp01(patienceLeft / patience), 1f);
                if (patienceLeft <= 0f)
                {
                    Resolve(Judgement.Timeout, -1);
                    return;
                }
            }

            if (State == LaneState.Cooking)
            {
                fill = Mathf.Min(fill + Time.deltaTime / fillSeconds, 1f);
                ApplyFill();
            }

            if (!KeyBindings.IsPressedThisFrame(laneIndex)) return;

            switch (State)
            {
                case LaneState.Empty:
                    if (WrongPress != null) WrongPress(this);
                    break;
                case LaneState.Waiting:
                    StartCooking();
                    break;
                case LaneState.Cooking:
                    StopCooking();
                    break;
            }
        }

        private void StartCooking()
        {
            fill = 0f;
            State = LaneState.Cooking;
            AudioManager.Instance.PlaySfx(Sfx.Start);
        }

        private void StopCooking()
        {
            NoodleType result = NoodleTypeExtensions.FromFill(fill);
            int difference = Mathf.Abs((int)result - (int)target);
            Judgement judgement = difference == 0 ? Judgement.Perfect
                                : difference == 1 ? Judgement.Close
                                : Judgement.Miss;
            Resolve(judgement, (int)result);
        }

        private void Resolve(Judgement judgement, int resultZone)
        {
            State = LaneState.Resolved;

            string text;
            Color color;
            switch (judgement)
            {
                case Judgement.Perfect: text = "PERFECT!"; color = GoodColor; break;
                case Judgement.Close: text = "Close"; color = CloseColor; break;
                case Judgement.Timeout: text = "Too slow!"; color = BadColor; break;
                default: text = "Miss"; color = BadColor; break;
            }

            bubbleText.text = text;
            bubbleImage.color = color;
            fillImage.color = new Color(color.r, color.g, color.b, 0.7f);
            if (resultZone >= 0) zoneImages[resultZone].color = color;
            patienceBackground.gameObject.SetActive(false);

            customer.React(judgement);
            if (Resolved != null) Resolved(this, judgement);
            StartCoroutine(ClearAfterDelay());
        }

        private IEnumerator ClearAfterDelay()
        {
            yield return new WaitForSeconds(ResolvedSeconds);
            ShowIdle();
            State = LaneState.Empty;
        }

        // ---------- misc ----------

        private void OnBindingChanged(int lane, Key key)
        {
            if (lane == laneIndex) RefreshKeyLabel();
        }

        private void RefreshKeyLabel()
        {
            if (keyText != null) keyText.text = KeyBindings.GetDisplayName(laneIndex);
        }

        private void LateUpdate()
        {
            if (cam == null || customer == null) return;
            Vector3 viewport = cam.WorldToViewportPoint(customer.transform.position);
            root.anchorMin = root.anchorMax = new Vector2(viewport.x, 0.97f);
            root.anchoredPosition = Vector2.zero;
        }
    }
}
