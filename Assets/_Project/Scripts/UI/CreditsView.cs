using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 제작진 창. 시작 화면의 '제작진' 버튼이 엽니다. 설정 · 메뉴와 같은 창 그림(popup_frame).
    ///
    ///   개발 팀       홈 프로텍터
    ///   ───────
    ///   프로그래머    김민수
    ///   기획          정재훈
    ///
    /// 이름 · 직책은 전부 UIStrings.csv 의 ui.credits.* 에 있습니다 — 사람이 늘면 CSV 에 줄을 더하고
    /// 아래 Roles 배열에 키를 한 쌍 넣으면 됩니다. 창 밖(어두운 막) · 닫기 · Esc 로 닫힙니다.
    /// </summary>
    public class CreditsView
    {
        public RectTransform Root { get; private set; }
        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        // (직책 키, 이름 키)
        static readonly (string role, string name)[] Roles =
        {
            ("ui.credits.programmer", "ui.credits.programmer_name"),
            ("ui.credits.planner",    "ui.credits.planner_name"),
        };

        Text _title, _teamLabel, _team, _close;
        Text[] _roles, _names;

        CreditsView() { }

        public static CreditsView Create(RectTransform parent)
        {
            var v = new CreditsView { Root = UIFactory.Rect("Credits", parent) };

            var scrim = UIFactory.Btn("Scrim", v.Root, string.Empty, 1, UIFactory.Scrim, UIFactory.Ink);
            UIFactory.Anchor(scrim.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var blank = scrim.GetComponentInChildren<Text>();
            if (blank != null) blank.gameObject.SetActive(false);
            scrim.transition = Selectable.Transition.None;
            scrim.onClick.AddListener(v.Hide);
            scrim.gameObject.AddComponent<NoClickSound>();   // 창 밖 막 — 소리 없이

            var panel = PopupStyle.Panel(v.Root, "popup_frame").transform;

            v._title = PopupStyle.Label(panel, "Title", 150, 108, 510, 190, 46, TextAnchor.MiddleCenter, PopupStyle.Title);
            v._title.font = UIFactory.TitleFont;

            // 팀 이름 — 작은 '개발 팀' 아래 크게
            v._teamLabel = PopupStyle.Label(panel, "TeamLabel", 80, 236, 580, 272, 20, TextAnchor.MiddleCenter, PopupStyle.Dim);
            v._team = PopupStyle.Label(panel, "Team", 80, 272, 580, 342, 44, TextAnchor.MiddleCenter, PopupStyle.Title);
            v._team.font = UIFactory.TitleFont;

            // 가는 장식선 (시작 화면과 같은 그림, 없으면 생략)
            var divSprite = PopupStyle.Load("title_divider");
            if (divSprite != null)
            {
                var div = UIFactory.Box("Divider", panel, Color.white);
                div.sprite = divSprite;
                div.preserveAspect = true;
                div.raycastTarget = false;
                PopupStyle.Place(div.rectTransform, 170, 360, 490, 396);
            }

            // 직책 — 이름 (가운데 줄을 기준으로 왼쪽은 오른쪽 정렬, 오른쪽은 왼쪽 정렬)
            v._roles = new Text[Roles.Length];
            v._names = new Text[Roles.Length];
            for (int i = 0; i < Roles.Length; i++)
            {
                float top = 420 + i * 70;
                v._roles[i] = PopupStyle.Label(panel, "Role" + i, 80, top, 312, top + 56, 24, TextAnchor.MiddleRight, PopupStyle.Dim);
                v._names[i] = PopupStyle.Label(panel, "Name" + i, 348, top, 580, top + 56, 30, TextAnchor.MiddleLeft, PopupStyle.Cream);
            }

            // 닫기 — 키트 버튼 (창 아래 빈 자리)
            var close = PopupStyle.MenuButton(panel, "Close", false, 70, v.Hide, out v._close);
            PopupStyle.Place(close.GetComponent<RectTransform>(), 165, 672, 495, 742);
            var icSprite = PopupStyle.Load("popup_ic_close");
            if (icSprite != null)
            {
                var ic = UIFactory.Box("Icon", close.transform, Color.white);
                ic.sprite = icSprite;
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                UIFactory.Anchor(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(64, -14), new Vector2(92, 14));
            }

            v.Relocalize();
            v.Root.gameObject.SetActive(false);
            return v;
        }

        public void Relocalize()
        {
            if (_title == null) return;
            _title.text = Loc.T("ui.credits.title");
            _teamLabel.text = Loc.T("ui.credits.team_label");
            _team.text = Loc.T("ui.credits.team");
            for (int i = 0; i < Roles.Length; i++)
            {
                _roles[i].text = Loc.T(Roles[i].role);
                _names[i].text = Loc.T(Roles[i].name);
            }
            _close.text = Loc.T("ui.credits.close");
        }

        public void Show()
        {
            if (Root == null) return;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Relocalize();
        }

        public void Hide()
        {
            if (Root != null) Root.gameObject.SetActive(false);
        }
    }
}
