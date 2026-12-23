using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 게임 중 메뉴. Esc(다른 창이 안 떠 있을 때) 또는 상단 '메뉴' 버튼.
    ///
    ///   계속하기   닫기
    ///   저장하기   이어하기 칸에 지금을 저장. 탐색 중에만 됩니다 — 대사·퍼즐 도중엔 그 자리를 담을 수 없습니다
    ///   설정       언어 · 화면 모드 · 해상도 · 세이브 초기화
    ///   타이틀로   자동 저장하고 시작 화면으로
    ///   게임 종료  자동 저장하고 끕니다
    /// </summary>
    public class MenuView
    {
        public RectTransform Root { get; private set; }
        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        Text _title, _resume, _save, _settings, _toTitle, _quit, _status;
        Button _saveButton;

        MenuView() { }

        public static MenuView Create(RectTransform screen)
        {
            // 예전에 구운 UI 프리팹에 같은 이름이 남아 있으면 치웁니다 — 겹쳐서 두 개가 뜨지 않게.
            var old = screen.Find("Menu");
            if (old != null) Object.Destroy(old.gameObject);

            var v = new MenuView { Root = UIFactory.Rect("Menu", screen) };

            var scrim = UIFactory.Btn("Scrim", v.Root, string.Empty, 1, UIFactory.Scrim, UIFactory.Ink);
            scrim.gameObject.AddComponent<NoClickSound>();   // 창 밖 막 — 올리거나 눌러도 소리 없이
            UIFactory.Anchor(scrim.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var blank = scrim.GetComponentInChildren<Text>();
            if (blank != null) blank.gameObject.SetActive(false);
            scrim.transition = Selectable.Transition.None;
            scrim.onClick.AddListener(v.Hide);

            // 창 그림(popup_frame) — 설정 창과 같은 틀에서 안쪽을 비운 것. 좌표는 그림 기준 (PopupStyle).
            var panel = PopupStyle.Panel(v.Root, "popup_frame").transform;

            v._title = PopupStyle.Label(panel, "Title", 150, 108, 510, 190, 46, TextAnchor.MiddleCenter, PopupStyle.Title);
            v._title.font = UIFactory.TitleFont;

            // 버튼 목록: 위 장식선(y≈202) 아래부터 아래 장식선(y≈636) 위까지
            var list = UIFactory.Rect("List", panel);
            PopupStyle.Place(list, 95, 224, 565, 626);
            UIFactory.VLayout(list, 6, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter);

            PopupStyle.MenuButton(list, "Resume", true, 64, v.Hide, out v._resume);
            v._saveButton = PopupStyle.MenuButton(list, "Save", false, 64, v.OnSave, out v._save);

            v._status = UIFactory.Label("Status", list, "", 19, TextAnchor.MiddleCenter, PopupStyle.Dim);
            UIFactory.Height(v._status.gameObject, 34);

            PopupStyle.MenuButton(list, "Settings", false, 64, () => Game.UI.Settings?.Show(), out v._settings);
            PopupStyle.MenuButton(list, "ToTitle", false, 64, GameBootstrap.ReturnToTitle, out v._toTitle);
            PopupStyle.MenuButton(list, "Quit", false, 64, GameBootstrap.QuitGame, out v._quit);
            v._quit.color = PopupStyle.Dim;

            v.Relocalize();
            v.Root.gameObject.SetActive(false);
            return v;
        }

        public void Relocalize()
        {
            if (_title == null) return;
            _title.text = Loc.T("ui.menu.title");
            _resume.text = Loc.T("ui.menu.resume");
            _save.text = Loc.T("ui.menu.save");
            _settings.text = Loc.T("ui.menu.settings");
            _toTitle.text = Loc.T("ui.menu.to_title");
            _quit.text = Loc.T("ui.menu.quit");
            RefreshStatus();
        }

        public void Toggle() { if (IsVisible) Hide(); else Show(); }

        public void Show()
        {
            if (Root == null) return;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            RefreshStatus();
        }

        public void Hide()
        {
            if (Root != null) Root.gameObject.SetActive(false);
        }

        /// <summary>저장 버튼 아래 한 줄 — 왜 못 하는지, 또는 마지막으로 언제 저장했는지.</summary>
        void RefreshStatus()
        {
            if (_status == null) return;
            bool can = SaveSystem.CanSaveNow;
            if (_saveButton != null) _saveButton.interactable = can;
            if (_save != null) _save.color = can ? PopupStyle.Cream : new Color(0.55f, 0.50f, 0.58f);   // 흐린 틀에 맞춰 글자도 흐리게

            if (!can) _status.text = Loc.T("ui.menu.save_blocked");
            else if (SaveSystem.HasMain) _status.text = Loc.T("ui.menu.last_save", SaveSystem.Describe(SaveSystem.LoadMain()));
            else _status.text = string.Empty;
        }

        void OnSave()
        {
            if (SaveSystem.SaveNow()) Game.UI.Toast(Loc.T("ui.save.saved"));
            else Game.UI.Toast(Loc.T("ui.menu.save_blocked"));
            RefreshStatus();
        }
    }
}
