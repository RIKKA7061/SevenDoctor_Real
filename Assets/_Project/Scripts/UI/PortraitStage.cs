using UnityEngine;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 대화 초상화 무대. 초상화 자리(PortraitView) 둘을 왼쪽·오른쪽에 두고 누가 어디 설지 정합니다.
    ///
    ///   · 한 사람만 말하는 동안은 예전과 똑같습니다 — 오른쪽 기본 자리(0.78)에 혼자 서고, 지문이면 숨습니다.
    ///   · 같은 대화에서 다른 사람이 말하기 시작하면 둘이 좌우로 갈라 섭니다. 먼저 있던 사람은
    ///     오른쪽, 새로 온 사람은 왼쪽. 말하는 쪽은 제 색, 듣는 쪽은 회색으로 가라앉습니다.
    ///     지문 줄에서는 둘 다 회색으로 남습니다 (사라졌다 나타나면 눈이 피곤합니다).
    ///   · 세 번째 사람이 말하면 지금 듣고 있는 쪽 자리를 넘겨받습니다.
    ///   · 대화가 끝나면(Clear) 무대를 비웁니다. 다음 대화는 다시 한 사람부터.
    ///
    /// DialogueRunner 는 예전 PortraitView 를 부르던 그대로 Show / SetFace / SetPose / SetSpeaking 을 부릅니다.
    /// 그 호출은 지금 말하는(마지막으로 Show 된) 사람에게 갑니다.
    /// </summary>
    public class PortraitStage
    {
        const int Left = 0, Right = 1;
        const float LeftX = 0.22f;
        const float RightX = 0.78f;   // 한 사람일 때 자리(PortraitView.DefaultAnchorX)와 같게 — 둘이 되어도 먼저 있던 사람이 안 움직입니다

        readonly PortraitView[] _views = new PortraitView[2];
        readonly PortraitTint[] _tints = new PortraitTint[2];
        readonly string[] _keys = new string[2];    // 자리마다 선 인물 (포트레이트키). 대화가 끝날 때까지 기억합니다
        readonly string[] _faces = new string[2];
        int _active = Right;

        PortraitStage() { }

        /// <summary>오른쪽 자리는 기존 PortraitLayer 를 그대로 쓰고, 왼쪽 자리는 그 안에 새로 만듭니다.</summary>
        public static PortraitStage Create(RectTransform portraitLayer)
        {
            if (portraitLayer == null) return null;
            var s = new PortraitStage();

            s._views[Right] = PortraitView.CreateOrBind(portraitLayer);

            var leftLayer = portraitLayer.Find("PortraitLeft") as RectTransform;
            if (leftLayer == null) leftLayer = UIFactory.Rect("PortraitLeft", portraitLayer);
            s._views[Left] = PortraitView.CreateOrBind(leftLayer);

            for (int i = 0; i < 2; i++)
            {
                var host = i == Right ? portraitLayer : leftLayer;
                s._tints[i] = host.GetComponent<PortraitTint>();
                if (s._tints[i] == null) s._tints[i] = host.gameObject.AddComponent<PortraitTint>();
                s._tints[i].Bind(PortraitView.DefaultAnchorX, s._views[i].BodyRect, s._views[i].FaceRect);
            }
            return s;
        }

        PortraitView Current => _views[_active];
        bool Duet => _keys[Left] != null && _keys[Right] != null;

        // ── 대사가 부르는 것들 ────────────────────────────────────────────────

        public void Show(string portraitKey, string faceKey)
        {
            if (string.IsNullOrEmpty(portraitKey)) { Narration(); return; }

            int slot = SlotOf(portraitKey);
            bool arrived = slot < 0;
            if (arrived)
            {
                if (_keys[Right] == null && _keys[Left] == null) slot = Right;   // 첫 사람은 늘 오른쪽
                else if (_keys[Right] == null) slot = Right;
                else if (_keys[Left] == null) slot = Left;
                else slot = 1 - _active;                                           // 듣던 쪽 자리를 넘겨받습니다
                _keys[slot] = portraitKey;
            }

            _active = slot;
            _faces[slot] = faceKey;
            _views[slot].Show(portraitKey, faceKey);
            // 자리를 새로 받은 사람은 미끄러져 오지 않고 그 자리에 바로 나타납니다.
            Layout(instantFor: arrived ? slot : -1);
        }

        public void SetFace(string faceKey)
        {
            _faces[_active] = faceKey;
            Current.SetFace(faceKey);
        }

        public void SetPose(string pose) => Current.SetPose(pose);

        public void SetSpeaking(bool speaking) => Current.SetSpeaking(speaking);

        /// <summary>
        /// 화자 없는 줄(지문). 혼자일 땐 예전처럼 숨기고, 둘이 서 있으면 둘 다 회색으로 남깁니다.
        /// </summary>
        public void Narration()
        {
            if (!Duet)
            {
                foreach (var v in _views) v.Hide();
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                EnsureShown(i);
                _tints[i].SetGray(true, false);
            }
        }

        /// <summary>대화가 끝났을 때. 둘 다 정면으로 돌려 숨기고 무대를 비웁니다.</summary>
        public void Clear()
        {
            for (int i = 0; i < 2; i++)
            {
                _views[i].SetSpeaking(false);
                _views[i].SetPose(PortraitView.PoseFront);
                _views[i].Hide();
                _keys[i] = null;
                _faces[i] = null;
                _tints[i].MoveTo(PortraitView.DefaultAnchorX, true);
                _tints[i].SetGray(false, true);
            }
            _active = Right;
        }

        /// <summary>예전 PortraitView.Hide 와 같은 자리에서 부르던 것 — 무대를 통째로 비웁니다.</summary>
        public void Hide() => Clear();

        // ── 배치 ─────────────────────────────────────────────────────────────

        int SlotOf(string key)
        {
            for (int i = 0; i < 2; i++) if (_keys[i] == key) return i;
            return -1;
        }

        void Layout(int instantFor)
        {
            if (!Duet)
            {
                // 혼자: 기본 자리, 제 색. 다른 자리는 비어 있습니다.
                _tints[_active].MoveTo(PortraitView.DefaultAnchorX, _active == instantFor);
                _tints[_active].SetGray(false, true);
                _views[1 - _active].Hide();
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                EnsureShown(i);
                _tints[i].MoveTo(i == Left ? LeftX : RightX, i == instantFor);
                bool listening = i != _active;
                // 막 나타난 사람이 듣는 쪽이면 처음부터 회색으로 (색이 빠지는 걸 보여 줄 이유가 없습니다).
                _tints[i].SetGray(listening, i == instantFor);
            }
        }

        /// <summary>지문 등으로 숨겨진 자리를 같은 인물·표정으로 다시 띄웁니다.</summary>
        void EnsureShown(int slot)
        {
            if (_keys[slot] == null || _views[slot].IsShown) return;
            _views[slot].Show(_keys[slot], _faces[slot]);
        }
    }
}
