using System;
using System.Collections.Generic;
using SevenDoctors.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 화면 하단 대화창. 화자 이름표 + 본문 + 진행 화살표.
    ///
    /// 두 가지 방식으로 만들어집니다:
    ///   · Create(parent)  — 코드로 새로 만듭니다 (프리팹이 없을 때)
    ///   · Bind(root)      — UI 프리팹에 이미 들어 있는 오브젝트에 다시 연결합니다
    /// 버튼 리스너는 직렬화되지 않으므로, Bind 쪽에서도 반드시 다시 걸어줍니다.
    /// </summary>
    public class DialogueView
    {
        public RectTransform Root { get; private set; }

        Image _nameBox;
        Text _nameLabel;
        Text _bodyLabel;
        Text _nextArrow;
        Button _clickCatcher;

        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        /// <summary>대화창 아무 데나 클릭했을 때. 타이핑 스킵 / 다음 줄 진행에 씁니다.</summary>
        public event Action Clicked;

        DialogueView() { }

        // ── 코드로 생성 ───────────────────────────────────────────────────────

        public static DialogueView Create(RectTransform parent)
        {
            var v = new DialogueView();

            v.Root = UIFactory.Rect("DialoguePanel", parent);
            UIFactory.Anchor(v.Root, new Vector2(0, 0), new Vector2(1, 0),
                             new Vector2(0, 0), new Vector2(0, 340));

            // 대화창 전체가 클릭 판정 — 어디를 눌러도 다음으로 넘어갑니다.
            var bg = UIFactory.Box("Body", v.Root, new Color(0.05f, 0.06f, 0.09f, 0.94f));
            UIFactory.Anchor(bg.rectTransform, new Vector2(0, 0), new Vector2(1, 1),
                             new Vector2(48, 36), new Vector2(-48, -8));
            bg.raycastTarget = true;

            v._clickCatcher = bg.gameObject.AddComponent<Button>();
            v._clickCatcher.transition = Selectable.Transition.None;
            bg.gameObject.AddComponent<NoClickSound>();   // 대사 넘기기는 클릭 소리 없이

            v._nameBox = UIFactory.Box("NameBox", v.Root, UIFactory.Accent);
            UIFactory.Anchor(v._nameBox.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                             new Vector2(48, -4), new Vector2(340, 56));
            v._nameBox.raycastTarget = false;

            v._nameLabel = UIFactory.Label("Name", v._nameBox.transform, "", 28, TextAnchor.MiddleCenter,
                                           new Color(0.06f, 0.07f, 0.10f));

            v._bodyLabel = UIFactory.Label("Text", bg.transform, "", 32, TextAnchor.UpperLeft, UIFactory.Ink);
            UIFactory.Anchor(v._bodyLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 1),
                             new Vector2(40, 40), new Vector2(-40, -36));
            v._bodyLabel.lineSpacing = 1.35f;

            v._nextArrow = UIFactory.Label("NextArrow", bg.transform, "▼", 28, TextAnchor.LowerRight, UIFactory.Accent);
            UIFactory.Anchor(v._nextArrow.rectTransform, new Vector2(1, 0), new Vector2(1, 0),
                             new Vector2(-64, 16), new Vector2(-24, 56));

            v.Wire();
            v.Root.gameObject.SetActive(false);
            return v;
        }

        // ── 프리팹에 다시 연결 ────────────────────────────────────────────────

        public static DialogueView Bind(RectTransform canvasRoot)
        {
            var root = UIFactory.FindRect(canvasRoot, "DialoguePanel");
            if (root == null) return null;

            var v = new DialogueView
            {
                Root          = root,
                _clickCatcher = UIFactory.Find<Button>(root, "Body"),
                _nameBox      = UIFactory.Find<Image>(root, "NameBox"),
                _nameLabel    = UIFactory.Find<Text>(root, "NameBox/Name"),
                _bodyLabel    = UIFactory.Find<Text>(root, "Body/Text"),
                _nextArrow    = UIFactory.Find<Text>(root, "Body/NextArrow"),
            };

            if (v._clickCatcher == null || v._bodyLabel == null || v._nameBox == null) return null;

            v.Wire();
            v.Root.gameObject.SetActive(false);
            return v;
        }

        void Wire()
        {
            // 대사는 바탕체(읽기 편한 명조), 이름표는 그 굵은 체. 프리팹에서 되살려도 여기서 다시 붙입니다.
            _bodyLabel.font = UIFactory.BodyFont;
            if (_nameLabel != null) _nameLabel.font = UIFactory.BoldFont;

            // 대사 넘기기는 소리 없이 — 프리팹으로 되살린 창에도 꼭 붙임
            if (_clickCatcher.GetComponent<NoClickSound>() == null) _clickCatcher.gameObject.AddComponent<NoClickSound>();
            _clickCatcher.onClick.RemoveAllListeners();
            _clickCatcher.onClick.AddListener(() => Clicked?.Invoke());
            ApplySkin();
        }

        /// <summary>
        /// 스팀펑크 틀 그림 (Resources/Art/UI/hud_dialogue · hud_nameplate · hud_next — ArtSource/make_hud.py).
        /// 그림이 없으면 예전 단색 상자 그대로. 프리팹으로 되살린 창에도 같이 입힙니다.
        /// </summary>
        bool _skinned;
        void ApplySkin()
        {
            var frame = PopupStyle.Load("hud_dialogue");
            var plate = PopupStyle.Load("hud_nameplate");
            var next  = PopupStyle.Load("hud_next");
            _skinned = frame != null && plate != null;
            if (!_skinned) return;

            // 대화창 — 그림 비율(1824:296)에 맞춘 자리. 그림이 곧 클릭 판정
            var body = _clickCatcher.GetComponent<Image>();
            body.sprite = frame;
            body.type = Image.Type.Simple;
            body.color = Color.white;
            UIFactory.Anchor(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(48, 36), new Vector2(-48, -8));

            // 본문 — 틀 안쪽 (위는 이름표가 걸치는 만큼 더 비움)
            UIFactory.Anchor(_bodyLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(96, 50), new Vector2(-110, -62));
            _bodyLabel.color = new Color(0.95f, 0.91f, 0.88f);

            // 이름표 — 틀 왼쪽 위에 걸침 (톱니 시계 문장 + 리본)
            _nameBox.sprite = plate;
            _nameBox.type = Image.Type.Simple;
            _nameBox.preserveAspect = true;
            UIFactory.Anchor(_nameBox.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -40), new Vector2(478, 66));
            if (_nameLabel != null)
            {
                UIFactory.Anchor(_nameLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(122, 10), new Vector2(-44, -8));
                _nameLabel.fontSize = 30;
                if (_nameLabel.GetComponent<Outline>() == null)
                {
                    var ol = _nameLabel.gameObject.AddComponent<Outline>();
                    ol.effectColor = new Color(0.06f, 0.03f, 0.08f, 0.9f);
                    ol.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }

            // ▼ — 글자 대신 그림
            if (next != null && _nextArrow != null)
            {
                _nextArrow.text = string.Empty;
                UIFactory.Anchor(_nextArrow.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-126, 50), new Vector2(-84, 82));
                if (_nextArrow.transform.Find("Icon") == null)
                {
                    var ic = UIFactory.Box("Icon", _nextArrow.transform, Color.white);
                    ic.sprite = next;
                    ic.preserveAspect = true;
                    ic.raycastTarget = false;
                    UIFactory.Anchor(ic.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    ic.gameObject.AddComponent<UIBob>();
                }
            }
        }

        // ── 동작 ──────────────────────────────────────────────────────────────

        /// <param name="speakerColor">인물의 대사색 (Characters 시트). 이름표 바탕에만 씁니다.
        /// 본문은 늘 흰색. null 이면 이름표도 예전 금색.</param>
        public void Show(string speakerName, string body, bool showArrow, Color? speakerColor = null)
        {
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling(); // 퍼즐 패널 위에서도 클릭이 먹도록

            bool hasSpeaker = !string.IsNullOrEmpty(speakerName);
            _nameBox.gameObject.SetActive(hasSpeaker);
            if (hasSpeaker) _nameLabel.text = speakerName;

            if (_skinned)
            {
                // 그림 이름표는 그대로, 인물 대사색은 이름 글자에 (밝은 파스텔이라 어두운 리본 위에서 잘 보임)
                _nameBox.color = Color.white;
                if (_nameLabel != null)
                    _nameLabel.color = hasSpeaker && speakerColor.HasValue
                        ? Color.Lerp(speakerColor.Value, Color.white, 0.25f) : new Color(0.96f, 0.88f, 0.72f);
            }
            else
                _nameBox.color = hasSpeaker && speakerColor.HasValue ? speakerColor.Value : UIFactory.Accent;

            _bodyLabel.text = body;
            _nextArrow.gameObject.SetActive(showArrow);
        }

        public void SetBody(string body) => _bodyLabel.text = body;

        /// <summary>
        /// 타이핑 중 본문. 아직 안 찍힌 부분도 투명하게 같이 넣습니다 — 안 그러면
        /// 글자가 늘 때마다 줄바꿈 위치가 바뀌어서, 이미 찍힌 문장이 덜그럭거립니다.
        /// </summary>
        public void SetBodyTyping(string full, int shown)
        {
            if (string.IsNullOrEmpty(full)) { _bodyLabel.text = string.Empty; return; }

            shown = Mathf.Clamp(shown, 0, full.Length);
            _bodyLabel.text = shown >= full.Length
                ? full
                : full.Substring(0, shown) + "<color=#00000000>" + full.Substring(shown) + "</color>";
        }
        public void SetArrow(bool visible) => _nextArrow.gameObject.SetActive(visible);
        public void Hide() => Root.gameObject.SetActive(false);
    }

    /// <summary>선택지 목록. 대화창 위에 세로로 쌓입니다.</summary>
    public class ChoiceView
    {
        public RectTransform Root { get; private set; }
        RectTransform _list;

        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        ChoiceView() { }

        public static ChoiceView Create(RectTransform parent)
        {
            var v = new ChoiceView();
            v.Root = UIFactory.Rect("ChoicePanel", parent);

            var scrim = UIFactory.Box("Scrim", v.Root, new Color(0, 0, 0, 0.35f));
            scrim.raycastTarget = true;

            v._list = UIFactory.Rect("List", v.Root);
            UIFactory.Anchor(v._list, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(-460, -260), new Vector2(460, 260));
            UIFactory.VLayout(v._list, 18, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter);

            v.Root.gameObject.SetActive(false);
            return v;
        }

        public static ChoiceView Bind(RectTransform canvasRoot)
        {
            var root = UIFactory.FindRect(canvasRoot, "ChoicePanel");
            if (root == null) return null;

            var v = new ChoiceView
            {
                Root  = root,
                _list = UIFactory.FindRect(root, "List"),
            };
            if (v._list == null) return null;

            v.Root.gameObject.SetActive(false);
            return v;
        }

        public void Show(List<ChoiceRow> choices, Action<ChoiceRow> onPick)
        {
            UIFactory.Clear(_list);
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();

            foreach (var choice in choices)
            {
                var captured = choice;
                var btn = UIFactory.Btn($"Choice_{choice.Id}", _list, choice.Text, 28,
                                        new Color(0.11f, 0.12f, 0.17f, 0.97f), UIFactory.Ink);
                UIFactory.Height(btn.gameObject, 84);
                btn.onClick.AddListener(() =>
                {
                    Hide();
                    onPick?.Invoke(captured);
                });
            }
        }

        public void Hide()
        {
            Root.gameObject.SetActive(false);
            UIFactory.Clear(_list);
        }
    }
}
