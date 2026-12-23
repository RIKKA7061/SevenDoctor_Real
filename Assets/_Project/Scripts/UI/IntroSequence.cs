using System;
using System.Collections;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 새 게임 첫 연출.
    ///
    ///   1) 검은 화면에 글씨만 한 줄씩 — 가늘게 떨리며 떠올랐다 사라짐 (클릭하면 다음 줄)
    ///        "내가 원하던 건 딱 하나였어" → "그날은 약속했단 말이야" → "절대 용서 못해.."
    ///   2) 암전이 천천히 걷히며 배경만 보임 (윗줄 버튼 · 로봇 숨김). 다 밝아지면 화면 가운데에 크게 방 이름이 써지고,
    ///      (타자 소리 ui_type) 잠깐 머문 뒤 왼쪽 위 원래 방 이름 자리로 작아지며 돌아감
    ///   3) 자리에 닿으면 '화면을 눌러 시작' 이 깜빡이고, 누르면 버튼 · 로봇이 돌아오며 대화창이 튀어나오듯 열려 프롤로그 시작
    ///
    /// 누가 하는 말인지 모르게 하려고 1) 은 목소리 · 이름 · 초상화 없이 글씨만 나옵니다.
    /// 문구는 UIStrings.csv 의 intro.line1~3, intro.click.
    /// </summary>
    public class IntroSequence : MonoBehaviour
    {
        static readonly string[] Lines = { "intro.line1", "intro.line2", "intro.line3" };

        // 숫자는 Resources/Data/Tuning.csv 의 intro.* 줄에서 고칩니다. 오른쪽 값은 표에 없을 때의 기본값.
        static float FirstDelay  => Data.Tuning.Get("intro.first_delay", 0.4f);   // 검은 화면에서 첫 줄이 뜨기 전 숨 고르기
        static float FadeIn      => Data.Tuning.Get("intro.fade_in", 1.0f);
        static float Hold        => Data.Tuning.Get("intro.hold", 1.7f);          // 글씨가 다 보인 뒤 머무는 시간
        static float FadeOut     => Data.Tuning.Get("intro.fade_out", 0.8f);
        static float Gap         => Data.Tuning.Get("intro.gap", 0.25f);          // 줄 사이 빈 검은 화면
        static float Reveal      => Mathf.Max(0.01f, Data.Tuning.Get("intro.reveal", 2.6f));   // 암전이 걷히는 시간
        static float TypeDelay   => Data.Tuning.Get("intro.type_delay", 0.2f);    // 다 밝아진 뒤 방 이름을 쓰기 시작할 때까지
        static float TypeStep    => Data.Tuning.Get("intro.type_step", 0.26f);    // 글자 사이 (천천히)
        static float ShakePx     => Data.Tuning.Get("intro.shake_px", 2.6f);      // 글씨 떨림 크기
        static readonly Vector2 CenterAt = new Vector2(0f, 60f);   // 방 이름을 처음 쓰는 자리 (화면 가운데 살짝 위)
        static float CenterScale => Mathf.Max(1f, Data.Tuning.Get("intro.center_scale", 2.4f));   // 가운데에서의 크기 배율
        static float CenterHold  => Data.Tuning.Get("intro.center_hold", 0.45f);  // 다 쓴 뒤 가운데 머무는 시간
        static float FlyTime     => Mathf.Max(0.01f, Data.Tuning.Get("intro.fly_time", 0.85f));   // 원래 자리로 돌아가며 작아지는 시간
        public const string SfxType = "ui_type";

        Image _black;
        Text _text, _room, _hint, _realRoom;
        string _roomText = string.Empty;
        bool _shaking;
        Vector2 _textHome;
        Action _done;
        bool _skip;

        /// <summary>화면 맨 위에 검은 막을 바로 깔고(첫 프레임부터 방이 비치지 않게) 연출을 시작합니다.</summary>
        public static IntroSequence Play(RectTransform screen, Action done)
        {
            RoomTitleFx.Cancel();   // 첫 방 입장 때 걸린 짧은 방 이름 연출은 접고, 이 긴 연출이 방 이름을 씁니다
            var root = UIFactory.Rect("Intro", screen);
            UIFactory.Anchor(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.SetAsLastSibling();
            var s = root.gameObject.AddComponent<IntroSequence>();
            s._done = done;

            s._black = UIFactory.Box("Black", root, Color.black);
            UIFactory.Anchor(s._black.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            s._black.raycastTarget = true;   // 연출 중 방을 누르지 못하게

            s._text = UIFactory.Label("Line", root, "", 50, TextAnchor.MiddleCenter, new Color(0.93f, 0.88f, 0.86f, 0f));
            s._text.font = UIFactory.TitleFont;
            s._text.raycastTarget = false;
            UIFactory.Anchor(s._text.rectTransform, Vector2.zero, Vector2.one, new Vector2(160, 0), new Vector2(-160, 0));
            var shadow = s._text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.55f, 0.25f, 0.30f, 0.35f);
            shadow.effectDistance = new Vector2(0, -2);

            s._textHome = s._text.rectTransform.anchoredPosition;

            // 방 이름은 윗줄의 진짜 방 이름 글자에 씁니다 (원래 자리에서 써지게). 처음엔 비워 둠.
            // 진짜 방 이름은 검은 막 아래라 어두울 때 안 보입니다 — 같은 자리 · 같은 모양의 글자를 막 위에 얹어
            // 어둠 속에서도 또렷하게 써지게 하고, 끝나면 진짜 글자에 넘겨줍니다.
            s._realRoom = Game.UI?.RoomLabel;
            s._roomText = s._realRoom != null ? s._realRoom.text : string.Empty;
            if (s._realRoom != null)
            {
                s._realRoom.text = string.Empty;
                s._room = CloneLabel(s._realRoom, root);
            }
            s._hint = UIFactory.Label("Hint", root, "", 24, TextAnchor.MiddleCenter, new Color(0.92f, 0.88f, 0.86f, 0f));
            s._hint.raycastTarget = false;
            UIFactory.Anchor(s._hint.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -20), new Vector2(0, 30));
            s._hint.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.5f);

            // 밝아진 뒤에도 사용자가 누르기 전까지는 배경만 — 윗줄 · 로봇을 숨겨 둡니다
            SetChrome(false);

            s.StartCoroutine(s.Run());
            return s;
        }

        void Update()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if ((mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)))
                _skip = true;
        }

        /// <summary>글자를 같은 화면 자리 · 같은 모양으로 다른 부모 아래에 복제 (위치는 네 모서리로 맞춤).</summary>
        internal static Text CloneLabel(Text src, RectTransform parent)
        {
            var t = UIFactory.Label("RoomName", parent, "", src.fontSize, src.alignment, src.color);
            t.font = src.font;
            t.fontStyle = src.fontStyle;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            var corners = new Vector3[4];
            src.rectTransform.GetWorldCorners(corners);
            Vector2 a = parent.InverseTransformPoint(corners[0]), b = parent.InverseTransformPoint(corners[2]);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = b - a;
            rt.anchoredPosition = (a + b) * 0.5f - parent.rect.center;
            foreach (var o in src.GetComponents<Shadow>())   // Outline 도 Shadow 를 물려받음
            {
                var c = (Shadow)t.gameObject.AddComponent(o.GetType());
                c.effectColor = o.effectColor;
                c.effectDistance = o.effectDistance;
            }
            return t;
        }

        void LateUpdate()
        {
            if (!_shaking) return;
            // 가늘게 떨림: 두 겹 잡음(느린 흔들림 + 잔떨림), 가끔 살짝 크게
            float t = Time.unscaledTime;
            float burst = Mathf.PerlinNoise(t * 0.7f, 9.1f) > 0.72f ? 2.2f : 1f;
            float x = (Mathf.PerlinNoise(t * 9f, 0.3f) - 0.5f) * 2f + (Mathf.PerlinNoise(t * 31f, 4.2f) - 0.5f) * 0.8f;
            float y = (Mathf.PerlinNoise(1.7f, t * 9f) - 0.5f) * 2f + (Mathf.PerlinNoise(6.3f, t * 31f) - 0.5f) * 0.8f;
            _text.rectTransform.anchoredPosition = _textHome + new Vector2(x, y) * ShakePx * burst;
            _text.rectTransform.localRotation = Quaternion.Euler(0, 0, (Mathf.PerlinNoise(t * 5f, 2.2f) - 0.5f) * 0.6f * burst);
        }

        /// <summary>윗줄 버튼 · 증거 개수 · 로봇을 끄고 켭니다. 방 이름 글자만은 남겨 둡니다(거기에 써야 하니까).</summary>
        static void SetChrome(bool on)
        {
            var topBar = Game.UI?.Screen != null ? Game.UI.Screen.Find("TopBar") : null;
            if (topBar != null)
            {
                topBar.gameObject.SetActive(true);
                foreach (Transform child in topBar)
                    if (child.name != "RoomName") child.gameObject.SetActive(on);
            }
            if (on) Game.UI?.Bot?.Show(); else Game.UI?.Bot?.Hide();
        }

        IEnumerator Run()
        {
            _shaking = true;
            yield return Wait(FirstDelay, false);
            foreach (var key in Lines)
            {
                _text.text = Loc.T(key);
                _skip = false;
                yield return FadeText(0f, 1f, FadeIn, true);
                yield return Wait(Hold, true);
                yield return FadeText(_text.color.a, 0f, _skip ? 0.4f : FadeOut, false);
                _skip = false;
                yield return Wait(Gap, false);
            }

            _shaking = false;

            // 2) 암전이 걷히며 배경만. 다 밝아진 뒤에 방 이름을 한 글자씩.
            string room = _room != null ? _roomText : string.Empty;
            float start = Time.unscaledTime;
            int typed = 0;
            // 먼저 암전만 천천히 걷힘 (글자 없이)
            for (float t = 0f; t < Reveal; t = Time.unscaledTime - start)
            {
                float k = Mathf.Clamp01(t / Reveal);
                // 처음엔 아주 조금씩, 가운데서 풀리고, 끝은 부드럽게 (smootherstep)
                float e = k * k * k * (k * (k * 6f - 15f) + 10f);
                _black.color = new Color(0f, 0f, 0f, 1f - e);
                yield return null;
            }
            _black.color = new Color(0f, 0f, 0f, 0f);

            // 다 밝아진 뒤 숨 한 번 고르고, 화면 가운데에 크게 방 이름을 한 글자씩
            Vector2 home = Vector2.zero;
            if (_room != null)
            {
                home = _room.rectTransform.anchoredPosition;
                // 가운데 정렬로 바꾸고 상자를 글자 폭에 딱 맞춤 → 원래 자리(왼쪽 정렬)와 글자 위치가 정확히 겹치게
                var rt = _room.rectTransform;
                _room.text = room;
                float w = _room.preferredWidth + 8f;
                _room.text = string.Empty;
                float left = home.x - rt.sizeDelta.x * 0.5f;
                home = new Vector2(left + w * 0.5f, home.y);
                // 가운데에서는 글자 크기 자체를 키워 선명하게, 돌아갈 땐 상자를 줄여(스케일) 원래 크기로
                _room.fontSize = Mathf.RoundToInt(_room.fontSize * CenterScale);
                rt.sizeDelta = new Vector2(w * CenterScale, rt.sizeDelta.y * CenterScale);
                _room.alignment = TextAnchor.MiddleCenter;
                rt.anchoredPosition = CenterAt;
                rt.localScale = Vector3.one;
            }
            yield return Wait(TypeDelay, false);
            foreach (char c in room)
            {
                typed++;
                if (_room != null) _room.text = room.Substring(0, typed);
                if (!char.IsWhiteSpace(c)) Game.Audio?.PlaySfx(SfxType);
                yield return Wait(TypeStep, false);
            }

            // 잠깐 머문 뒤 원래 자리(왼쪽 위)로 날아가며 점점 작아짐
            if (_room != null)
            {
                yield return Wait(CenterHold, false);
                var rt = _room.rectTransform;
                for (float t = 0f; t < FlyTime; t += Time.unscaledDeltaTime)
                {
                    float k = Mathf.Clamp01(t / FlyTime);
                    float e = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;   // easeInOutCubic
                    rt.anchoredPosition = Vector2.LerpUnclamped(CenterAt, home, e);
                    rt.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 1f / CenterScale, e);
                    yield return null;
                }
                rt.anchoredPosition = home;
                rt.localScale = Vector3.one / CenterScale;
            }

            // 3) 누를 때까지 기다림 — 안내가 천천히 깜빡임
            _hint.text = Loc.T("intro.click");
            _skip = false;
            float h0 = Time.unscaledTime;
            while (!_skip)
            {
                float t = Time.unscaledTime - h0;
                float a = Mathf.Clamp01(t / 0.8f) * (0.45f + 0.35f * Mathf.Sin(t * 2.6f));
                _hint.color = new Color(_hint.color.r, _hint.color.g, _hint.color.b, a);
                yield return null;
            }
            Game.Audio?.PlaySfx(UIClickSound.Key);

            // 안내가 빠르게 사라지고, 윗줄 버튼 · 로봇이 돌아오며 대화가 튀어나옴
            var hc = _hint.color;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                _hint.color = new Color(hc.r, hc.g, hc.b, hc.a * (1f - t / 0.3f));
                yield return null;
            }
            _hint.color = Color.clear;
            if (_realRoom != null) _realRoom.text = _roomText;
            if (_room != null) _room.gameObject.SetActive(false);
            _black.raycastTarget = false;
            SetChrome(true);
            var done = _done;
            done?.Invoke();
            yield return Pop(Game.UI?.Dialogue?.Root);
            Destroy(gameObject);
        }

        /// <summary>대화창이 살짝 작게 시작해 튕기듯 커지는 연출.</summary>
        static IEnumerator Pop(RectTransform box)
        {
            yield return null;   // 첫 대사가 대화창을 켤 때까지 한 프레임
            if (box == null || !box.gameObject.activeInHierarchy) yield break;
            const float time = 0.38f;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / time);
                // 뒤로 살짝 넘쳤다 돌아오는 곡선 (easeOutBack)
                const float c1 = 1.9f, c3 = c1 + 1f;
                float e = 1f + c3 * Mathf.Pow(k - 1f, 3) + c1 * Mathf.Pow(k - 1f, 2);
                box.localScale = Vector3.one * Mathf.LerpUnclamped(0.82f, 1f, e);
                yield return null;
            }
            box.localScale = Vector3.one;
        }

        IEnumerator FadeText(float from, float to, float time, bool skippable)
        {
            var c = _text.color;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                if (skippable && _skip) break;
                float k = Mathf.Clamp01(t / time);
                c.a = Mathf.Lerp(from, to, k * k * (3f - 2f * k));
                _text.color = c;
                yield return null;
            }
            if (!(skippable && _skip)) { c.a = to; _text.color = c; }
        }

        IEnumerator Wait(float time, bool skippable)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                if (skippable && _skip) yield break;
                yield return null;
            }
        }
    }
}
