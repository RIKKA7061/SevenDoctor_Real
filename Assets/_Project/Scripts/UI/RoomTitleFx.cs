using System.Collections;
using SevenDoctors.Core;
using SevenDoctors.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 방을 옮길 때마다 나오는 방 이름 연출 — 새 게임 첫 연출(IntroSequence)의 짧은 판.
    ///   화면 가운데에 크게 한 글자씩 써지고 → 잠깐 머문 뒤 → 왼쪽 위 방 이름 자리로 작아지며 돌아감.
    /// 화면을 막지 않습니다(누르기 · 대사 진행 그대로). 연출 중에 또 방을 옮기면 앞의 것은 바로 끝납니다.
    ///
    /// 속도 · 크기는 Resources/Data/Tuning.csv 의 room_title.* 줄에서 고칩니다 (room_title.on 을 0 으로 하면 끔).
    /// </summary>
    public class RoomTitleFx : MonoBehaviour
    {
        static RoomTitleFx _current;

        static readonly Vector2 CenterAt = new Vector2(0f, 60f);

        Text _real, _clone;
        string _name;

        /// <summary>윗줄 방 이름 글자가 이미 <paramref name="name"/> 으로 바뀐 뒤에 부릅니다.</summary>
        public static void Play(string name)
        {
            Cancel();
            if (string.IsNullOrEmpty(name)) return;
            if (Tuning.Get("room_title.on", 1f) <= 0f) return;
            var real = Game.UI?.RoomLabel;
            var screen = Game.UI?.Screen;
            if (real == null || screen == null || !real.gameObject.activeInHierarchy) return;

            var root = UIFactory.Rect("RoomTitleFx", screen);
            UIFactory.Anchor(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.SetAsLastSibling();
            var fx = root.gameObject.AddComponent<RoomTitleFx>();
            fx._real = real;
            fx._name = name;
            fx._clone = IntroSequence.CloneLabel(real, root);
            fx._clone.text = string.Empty;
            real.text = string.Empty;
            _current = fx;
            fx.StartCoroutine(fx.Run());
        }

        /// <summary>도는 중인 연출을 바로 끝내고 진짜 방 이름을 돌려놓습니다.</summary>
        public static void Cancel()
        {
            if (_current == null) return;
            _current.Finish();
        }

        void Finish()
        {
            if (_real != null) _real.text = _name;
            if (_current == this) _current = null;
            Destroy(gameObject);
        }

        IEnumerator Run()
        {
            float delay     = Tuning.Get("room_title.delay", 0.3f);
            float typeDelay = Tuning.Get("room_title.type_delay", 0.05f);
            float typeStep  = Tuning.Get("room_title.type_step", 0.09f);
            float scale     = Mathf.Max(1f, Tuning.Get("room_title.center_scale", 2.0f));
            float hold      = Tuning.Get("room_title.center_hold", 0.35f);
            float fly       = Mathf.Max(0.01f, Tuning.Get("room_title.fly_time", 0.5f));
            bool  sound     = Tuning.Get("room_title.sound", 1f) > 0f;

            // 문을 지나는 암전이 걷힐 때쯤 시작
            yield return Wait(delay);

            // 가운데 정렬 + 상자를 글자 폭에 맞춰 → 돌아간 자리에서 진짜 글자와 정확히 겹치게 (IntroSequence 와 같은 계산)
            var rt = _clone.rectTransform;
            Vector2 home = rt.anchoredPosition;
            _clone.text = _name;
            float w = _clone.preferredWidth + 8f;
            _clone.text = string.Empty;
            float left = home.x - rt.sizeDelta.x * 0.5f;
            home = new Vector2(left + w * 0.5f, home.y);
            _clone.fontSize = Mathf.RoundToInt(_clone.fontSize * scale);
            rt.sizeDelta = new Vector2(w * scale, rt.sizeDelta.y * scale);
            _clone.alignment = TextAnchor.MiddleCenter;
            rt.anchoredPosition = CenterAt;
            rt.localScale = Vector3.one;

            yield return Wait(typeDelay);
            for (int i = 1; i <= _name.Length; i++)
            {
                _clone.text = _name.Substring(0, i);
                if (sound && !char.IsWhiteSpace(_name[i - 1])) Game.Audio?.PlaySfx(IntroSequence.SfxType);
                yield return Wait(typeStep);
            }

            yield return Wait(hold);
            for (float t = 0f; t < fly; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / fly);
                float e = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;   // easeInOutCubic
                rt.anchoredPosition = Vector2.LerpUnclamped(CenterAt, home, e);
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 1f / scale, e);
                yield return null;
            }
            Finish();
        }

        static IEnumerator Wait(float time)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime) yield return null;
        }

        void OnDestroy()
        {
            if (_current == this) { if (_real != null) _real.text = _name; _current = null; }
        }
    }
}
