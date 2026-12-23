using System.Collections;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 증거를 얻었을 때 "노트에서 볼 수 있어요" 를 알려 줍니다 (2026-12-23).
    ///   1) 얻은 증거 그림이 화면 가운데에서 떠올라 오른쪽 위 노트 버튼으로 날아가 쏙 들어감
    ///   2) 노트 버튼이 통 튀고, 둘레가 금빛으로 숨 쉬듯 빛나며, 아래에 '▲ 새 증거!' 가 통통 튐
    ///   3) 노트를 열면 꺼짐 (Clear)
    /// 노트 버튼에 붙어 삽니다. UIRoot.AlertNewEvidence 가 부릅니다.
    /// </summary>
    public class EvidenceAlert : MonoBehaviour
    {
        const float FlyTime = 0.75f, PopTime = 0.45f;

        RectTransform _screen, _button;
        Image _glow;
        Text _tag;
        bool _on;
        float _since;
        static Sprite _soft;

        public static EvidenceAlert Attach(Button notebook, RectTransform screen)
        {
            var a = notebook.GetComponent<EvidenceAlert>();
            if (a == null) a = notebook.gameObject.AddComponent<EvidenceAlert>();
            a._screen = screen;
            a._button = notebook.GetComponent<RectTransform>();
            a.Build();
            return a;
        }

        void Build()
        {
            if (_glow != null) return;
            _glow = UIFactory.Box("AlertGlow", transform, new Color(1f, 0.80f, 0.40f, 0f));
            _glow.sprite = Soft();
            _glow.raycastTarget = false;
            UIFactory.Anchor(_glow.rectTransform, Vector2.zero, Vector2.one, new Vector2(-26, -26), new Vector2(26, 26));
            _glow.transform.SetAsFirstSibling();   // 아이콘 뒤에서 번짐

            _tag = UIFactory.Label("AlertTag", transform, "", 22, TextAnchor.UpperCenter, new Color(1f, 0.86f, 0.55f));
            _tag.font = UIFactory.BoldFont;
            _tag.raycastTarget = false;
            var ol = _tag.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.10f, 0.04f, 0.10f, 0.95f);
            ol.effectDistance = new Vector2(2f, -2f);
            UIFactory.Anchor(_tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110, -74), new Vector2(110, -6));
            _tag.gameObject.SetActive(false);
        }

        /// <summary>증거 하나를 얻었을 때.</summary>
        public void Play(string evidenceId)
        {
            Sprite icon = null;
            if (Game.Db != null && Game.Db.Evidences.TryGetValue(evidenceId, out var row) && !string.IsNullOrEmpty(row.IconKey))
                icon = Resources.Load<Sprite>($"Art/Evidence/{row.IconKey}");
            StartCoroutine(Fly(icon));
        }

        public void Clear()
        {
            _on = false;
            if (_glow != null) _glow.color = new Color(_glow.color.r, _glow.color.g, _glow.color.b, 0f);
            if (_tag != null) _tag.gameObject.SetActive(false);
            transform.localScale = Vector3.one;
        }

        IEnumerator Fly(Sprite icon)
        {
            if (icon != null && _screen != null)
            {
                var img = UIFactory.Box("FlyingEvidence", _screen, Color.white);
                img.sprite = icon; img.preserveAspect = true; img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(220, 220);
                img.transform.SetAsLastSibling();

                // 목적지: 노트 버튼 가운데 (화면 좌표 → 이 층 좌표)
                Vector3[] c = new Vector3[4];
                _button.GetWorldCorners(c);
                var canvas = _screen.GetComponentInParent<Canvas>();
                Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_screen, sp, cam, out var end);
                Vector2 start = new Vector2(0f, 80f);

                // 떠오름 (살짝 커지며 나타남)
                for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.35f;
                    rt.anchoredPosition = start;
                    rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, 1f - (1f - k) * (1f - k));
                    img.color = new Color(1f, 1f, 1f, k);
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.25f);
                // 곡선을 그리며 노트로
                Vector2 ctrl = new Vector2(end.x * 0.4f, Mathf.Max(start.y, end.y) + 160f);
                for (float t = 0f; t < FlyTime; t += Time.unscaledDeltaTime)
                {
                    float k = Mathf.Clamp01(t / FlyTime);
                    float e = k * k * (3f - 2f * k);
                    Vector2 p = (1 - e) * (1 - e) * start + 2 * (1 - e) * e * ctrl + e * e * end;
                    rt.anchoredPosition = p;
                    rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, e);
                    yield return null;
                }
                Destroy(img.gameObject);
            }

            Game.Audio?.PlaySfx("ui_newfile");
            _on = true;
            _since = Time.unscaledTime;
            _tag.text = "▲ " + Loc.T("ui.evidence.new");
            _tag.gameObject.SetActive(true);

            // 버튼이 통 튐
            for (float t = 0f; t < PopTime; t += Time.unscaledDeltaTime)
            {
                float k = t / PopTime;
                transform.localScale = Vector3.one * (1f + 0.28f * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f));
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            if (!_on) return;
            float t = Time.unscaledTime - _since;
            _glow.color = new Color(1f, 0.80f, 0.40f, 0.45f + 0.35f * Mathf.Sin(t * 4f));
            var rt = _tag.rectTransform;
            float bob = Mathf.Abs(Mathf.Sin(t * 5f)) * 8f;
            rt.offsetMin = new Vector2(-110, -74 - bob);
            rt.offsetMax = new Vector2(110, -6 - bob);
        }

        static Sprite Soft()
        {
            if (_soft != null) return _soft;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            _soft = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            return _soft;
        }
    }
}
