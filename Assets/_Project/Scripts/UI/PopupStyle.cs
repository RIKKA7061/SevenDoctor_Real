using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 팝업 창(설정 · 게임 중 메뉴)의 그림과 배치 도우미. 2026-12 UI 키트 시안을 따릅니다.
    ///
    /// 창 그림(Art/UI/popup_settings · popup_frame)은 660x840 그대로 씁니다. 칸 테두리 · 아이콘 ·
    /// 화살표가 그림에 들어 있어서, 글자와 누르는 자리를 그 좌표에 맞춰 얹습니다.
    /// 좌표는 그림 왼쪽 위가 (0,0), 아래로 갈수록 y 가 커집니다 (ArtSource/make_popup_ui.py 와 같은 좌표).
    /// 그림을 만드는 쪽: ArtSource/make_popup_ui.py
    /// </summary>
    public static class PopupStyle
    {
        public const float PanelW = 660, PanelH = 840;

        public static readonly Color Title  = new Color(0.95f, 0.85f, 0.78f);   // 제목 — 복숭아빛 크림
        public static readonly Color Cream  = new Color(0.95f, 0.90f, 0.87f);   // 칸 글자
        public static readonly Color Dim    = new Color(0.72f, 0.64f, 0.76f);   // 설명 줄
        public static readonly Color Danger = new Color(0.97f, 0.80f, 0.74f);   // 세이브 초기화 글자

        public static Sprite Load(string key) => Resources.Load<Sprite>("Art/UI/" + key);

        /// <summary>창 그림을 화면 가운데에 놓습니다. 그림이 없으면 예전 단색 판.</summary>
        public static Image Panel(Transform parent, string key)
        {
            var sprite = Load(key);
            var panel = UIFactory.Box("Panel", parent, sprite != null ? Color.white : UIFactory.PanelSolid);
            panel.sprite = sprite;
            panel.raycastTarget = true;   // 창 안을 눌러도 뒤의 어두운 막이 받지 않게 (막을 누르면 닫힘)
            UIFactory.Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(-PanelW / 2, -PanelH / 2), new Vector2(PanelW / 2, PanelH / 2));
            return panel;
        }

        /// <summary>창 그림 좌표 (x0,y0)-(x1,y1) 에 맞춥니다.</summary>
        public static RectTransform Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            return UIFactory.Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x0, -y1), new Vector2(x1, -y0));
        }

        public static Text Label(Transform panel, string name, float x0, float y0, float x1, float y1,
                                 int size, TextAnchor anchor, Color color)
        {
            var t = UIFactory.Label(name, panel, "", size, anchor, color);
            Place(t.rectTransform, x0, y0, x1, y1);
            return t;
        }

        /// <summary>
        /// 그림에 이미 그려진 칸 위에 얹는 투명 버튼. 마우스를 올리면 아주 옅게 밝아집니다.
        /// </summary>
        public static Button Hotspot(Transform panel, string name, float x0, float y0, float x1, float y1)
        {
            var img = UIFactory.Box(name, panel, Color.white);
            img.raycastTarget = true;
            Place(img.rectTransform, x0, y0, x1, y1);

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var c = btn.colors;
            c.normalColor      = new Color(1f, 1f, 1f, 0f);
            c.highlightedColor = new Color(0.92f, 0.82f, 1f, 0.09f);
            c.pressedColor     = new Color(0.92f, 0.82f, 1f, 0.18f);
            c.selectedColor    = new Color(1f, 1f, 1f, 0f);
            c.disabledColor    = new Color(1f, 1f, 1f, 0f);
            c.colorMultiplier  = 1f;
            c.fadeDuration     = 0.08f;
            btn.colors = c;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            return btn;
        }

        public static Image Icon(Transform parent, string key, float x0, float y0, float x1, float y1)
        {
            var img = UIFactory.Box(key, parent, Color.white);
            img.sprite = Load(key);
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (img.sprite == null) img.color = Color.clear;
            Place(img.rectTransform, x0, y0, x1, y1);
            return img;
        }

        static Sprite _btn, _btnHi, _btnSel, _btnOff;

        /// <summary>
        /// 메뉴 버튼 (키트의 버튼 틀). primary 는 금빛 테두리 + 별 — 창마다 하나, 먼저 누를 버튼에.
        /// 나머지는 마우스를 올리면 라벤더 틀로, 못 누를 때는 흐린 틀로 바뀝니다.
        /// </summary>
        public static Button MenuButton(Transform parent, string name, bool primary, float height,
                                        UnityEngine.Events.UnityAction onClick, out Text label)
        {
            _btn    = _btn    != null ? _btn    : Load("popup_btn");
            _btnHi  = _btnHi  != null ? _btnHi  : Load("popup_btn_hi");
            _btnSel = _btnSel != null ? _btnSel : Load("popup_btn_sel");
            _btnOff = _btnOff != null ? _btnOff : Load("popup_btn_off");

            var btn = UIFactory.Btn(name, parent, "", 26, _btn != null ? Color.white : UIFactory.PanelSolid, Cream);
            UIFactory.Height(btn.gameObject, height);
            if (_btn != null)
            {
                btn.GetComponent<Image>().sprite = primary ? _btnSel : _btn;
                btn.transition = Selectable.Transition.SpriteSwap;
                var ss = btn.spriteState;
                ss.highlightedSprite = primary ? _btnSel : _btnHi;
                ss.pressedSprite     = primary ? _btnSel : _btnHi;
                ss.selectedSprite    = null;
                ss.disabledSprite    = _btnOff;
                btn.spriteState = ss;
            }
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(onClick);
            label = UIFactory.EnsureLabel(btn, 26, Cream);
            return btn;
        }
    }
}
