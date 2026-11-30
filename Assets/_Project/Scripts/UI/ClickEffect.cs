using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 마우스를 누른 자리에 작은 빛 파문을 띄웁니다 — 퍼지는 고리 + 번지는 빛 + 튀어 나가는 반짝임.
    ///
    /// 화면 어디를 눌러도(빈 곳·버튼·대화창) 똑같이 뜹니다. 눌렀다는 손맛을 주려는 것이라
    /// 무엇을 눌렀는지는 보지 않습니다.
    ///
    /// 게임 UI 와 따로 맨 위 캔버스(sortingOrder 1000)에 그립니다. 패널들이 저마다 SetAsLastSibling 으로
    /// 맨 앞에 서려고 하기 때문에 같은 캔버스에 두면 파문이 패널 뒤로 숨습니다. 클릭은 받지 않습니다
    /// (GraphicRaycaster 없음, raycastTarget 끔) — 파문이 다음 클릭을 가로채면 안 됩니다.
    ///
    /// 빛 그림은 RoomLights 와 같은 Art/FX/fx_glow · fx_spark, 고리는 여기서 만듭니다.
    /// 더하기 셰이더(Shaders/UIAdditive)가 있으면 그걸로 빛나 보이게 그립니다.
    /// </summary>
    public class ClickEffect : MonoBehaviour
    {
        [Tooltip("끄면 파문을 띄우지 않습니다.")]
        public bool Enabled = true;

        public Color Tint = new Color(1f, 0.86f, 0.55f);

        const float Duration = 0.45f;
        const int SparkCount = 6;
        const string ShaderPath = "Shaders/UIAdditive";

        RectTransform _layer;
        Sprite _glow, _spark, _ring;
        Material _material;
        readonly Stack<Image> _pool = new Stack<Image>();

        void Start()
        {
            var go = new GameObject("ClickFX", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;   // 시작 화면·엔딩 카드·암전보다도 위
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _layer = (RectTransform)go.transform;

            _glow = Resources.Load<Sprite>("Art/FX/fx_glow");
            _spark = Resources.Load<Sprite>("Art/FX/fx_spark");
            _ring = MakeRing(128, 6f);

            var shader = Resources.Load<Shader>(ShaderPath);
            if (shader != null) _material = new Material(shader) { name = "UI Additive (click fx)" };
        }

        void Update()
        {
            if (!Enabled || _layer == null || !WasClicked(out var screen)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, null, out var local)) return;
            StartCoroutine(Burst(local));
        }

        static bool WasClicked(out Vector2 screen)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var mouse = UnityEngine.InputSystem.Mouse.current;
            screen = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
#else
            screen = Input.mousePosition;
            return Input.GetMouseButtonDown(0);
#endif
        }

        // ── 한 번의 파문 ──────────────────────────────────────────────────────

        IEnumerator Burst(Vector2 at)
        {
            var ring = Take(_ring, at, 30f);
            var glow = _glow != null ? Take(_glow, at, 110f) : null;

            var sparks = new Image[_spark != null ? SparkCount : 0];
            var dirs = new Vector2[sparks.Length];
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < sparks.Length; i++)
            {
                float a = (turn + i * 360f / sparks.Length + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(55f, 90f);
                sparks[i] = Take(_spark, at, Random.Range(20f, 30f));
            }

            for (float t = 0f; t < Duration; t += Time.unscaledDeltaTime)
            {
                float u = t / Duration;
                float ease = 1f - (1f - u) * (1f - u);          // 빠르게 퍼졌다가 느려짐
                float fade = 1f - u;

                Set(ring, at, Mathf.Lerp(30f, 150f, ease), 0.95f * fade);
                if (glow != null) Set(glow, at, Mathf.Lerp(110f, 190f, ease), 0.55f * fade * fade);
                for (int i = 0; i < sparks.Length; i++)
                {
                    Set(sparks[i], at + dirs[i] * ease, sparks[i].rectTransform.sizeDelta.x, fade);
                    sparks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, u * 120f);
                }
                yield return null;
            }

            Give(ring);
            if (glow != null) Give(glow);
            foreach (var s in sparks) Give(s);
        }

        Image Take(Sprite sprite, Vector2 at, float size)
        {
            Image img;
            if (_pool.Count > 0) img = _pool.Pop();
            else
            {
                img = UIFactory.Box("Fx", _layer, Color.white);
                img.raycastTarget = false;
                img.material = _material;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }
            img.sprite = sprite;
            img.rectTransform.localRotation = Quaternion.identity;
            img.gameObject.SetActive(true);
            Set(img, at, size, 1f);
            return img;
        }

        void Set(Image img, Vector2 at, float size, float alpha)
        {
            img.rectTransform.anchoredPosition = at;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.color = new Color(Tint.r, Tint.g, Tint.b, alpha);
        }

        void Give(Image img)
        {
            img.gameObject.SetActive(false);
            _pool.Push(img);
        }

        /// <summary>가장자리가 부드러운 하얀 고리. 색은 Image.color 로 입힙니다.</summary>
        static Sprite MakeRing(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, radius = c - thickness - 1f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - radius);
                byte a = (byte)(255 * Mathf.Clamp01(1f - d / thickness));
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
