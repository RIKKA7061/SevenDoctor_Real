using SevenDoctors.Audio;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 설정. 시작 화면의 '설정' 과 게임 중 메뉴의 '설정' 이 같은 창을 띄웁니다.
    ///
    ///   (언어는 시작 화면의 언어 버튼에서 고릅니다)
    ///   화면 모드      전체 화면 / 창 모드
    ///   해상도         1280×720 ~ 3840×2160 중 모니터보다 크지 않은 것 (◀ ▶ 로 넘김)
    ///   세이브 초기화  이어하기 · 엔딩 분기점 · 본 엔딩 기록을 전부 지웁니다. 언어 설정은 남깁니다.
    ///                  잘못 누르지 않게 한 번 더 눌러야 지워집니다.
    ///                  게임 도중이면 지운 뒤 시작 화면으로 돌아갑니다 — 그대로 두면 종료할 때 자동
    ///                  저장이 다시 만들어 버려서, 지웠는데 왜 남아 있냐는 일이 생깁니다.
    /// </summary>
    public class SettingsView
    {

        public RectTransform Root { get; private set; }
        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        Text _title, _close;
        Text _modeName, _modeValue, _resName, _resValue;
        Text _bgmName, _bgmValue, _sfxName, _sfxValue;
        Slider _bgm, _sfx;

        // ── 화면 모드 · 해상도 ─────────────────────────────────────
        // 고른 값은 Unity 가 알아서 기억합니다 (Screen.SetResolution 이 플레이어 설정에 남겨 두고
        // 다음 실행 때 그대로 켭니다). 그래서 따로 저장하지 않습니다.
        // 에디터의 Game 창에서는 SetResolution 이 아무 일도 하지 않습니다 — 빌드해서 확인해야 합니다.
        static readonly Vector2Int[] Candidates =
        {
            new Vector2Int(1280, 720), new Vector2Int(1366, 768), new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(3840, 2160),
        };

        // SetResolution 은 다음 프레임에야 Screen.width 에 반영됩니다. 연달아 누를 때 값이 튀지 않게
        // 마지막으로 고른 값을 따로 들고 있습니다.
        bool? _fullscreen;
        Vector2Int? _size;

        SettingsView() { }

        public static SettingsView Create(RectTransform screen)
        {
            // 예전에 구운 UI 프리팹에 같은 이름이 남아 있으면 치웁니다 — 겹쳐서 두 개가 뜨지 않게.
            var old = screen.Find("Settings");
            if (old != null) Object.Destroy(old.gameObject);

            var v = new SettingsView { Root = UIFactory.Rect("Settings", screen) };

            var scrim = UIFactory.Btn("Scrim", v.Root, string.Empty, 1, UIFactory.Scrim, UIFactory.Ink);
            scrim.gameObject.AddComponent<NoClickSound>();   // 창 밖 막 — 올리거나 눌러도 소리 없이
            UIFactory.Anchor(scrim.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var blank = scrim.GetComponentInChildren<Text>();
            if (blank != null) blank.gameObject.SetActive(false);
            scrim.transition = Selectable.Transition.None;
            scrim.onClick.AddListener(v.Hide);

            // 창 그림(popup_settings)에 칸 테두리 · 아이콘 · 화살표가 그려져 있습니다. 좌표는 그림 기준 (PopupStyle).
            var panel = PopupStyle.Panel(v.Root, "popup_settings").transform;

            v._title = PopupStyle.Label(panel, "Title", 150, 108, 510, 190, 46, TextAnchor.MiddleCenter, PopupStyle.Title);
            v._title.font = UIFactory.TitleFont;

            // 언어는 여기서 빼고 시작 화면의 언어 버튼에서만 고릅니다 (2026-12). 창 그림도 언어 칸을 빼고 아래 칸을 42px 올렸습니다.

            // 화면 모드 · 해상도 — '이름  ◀ 값 ▶'. 선택지가 둘뿐인 화면 모드도 같은 모양.
            Row(panel, 228, out v._modeName, out v._modeValue, () => v.ToggleMode(), () => v.ToggleMode());
            Row(panel, 300, out v._resName,  out v._resValue,  () => v.StepResolution(-1), () => v.StepResolution(+1));

            // 소리 — '이름  [━━━━●───] 80%'. 창 그림(make_settings_sound.py)의 긴 칸 위에 막대를 얹습니다.
            v._bgm = SoundRow(panel, 372, out v._bgmName, out v._bgmValue, AudioManager.SetBgmLevel);
            v._sfx = SoundRow(panel, 444, out v._sfxName, out v._sfxValue, AudioManager.SetSfxLevel);

            // 세이브 초기화는 뺐습니다 (2026-12-23) — 파일은 시작 화면 파일 선택 창의 '삭제하기' 로 지웁니다. 창 그림의 붉은 버튼도 지움.

            // 닫기 — 그림의 보라 버튼 위
            var close = PopupStyle.Hotspot(panel, "Close", 148, 682, 508, 744);
            close.onClick.AddListener(v.Hide);
            PopupStyle.Icon(panel, "popup_ic_close", 200, 699, 228, 727);
            v._close = PopupStyle.Label(panel, "CloseLabel", 232, 682, 480, 744, 26, TextAnchor.MiddleCenter, PopupStyle.Cream);

            v.Relocalize();
            v.Root.gameObject.SetActive(false);
            return v;
        }

        public void Relocalize()
        {
            if (_title == null) return;
            _title.text = Loc.T("ui.settings.title");
            _close.text = Loc.T("ui.settings.close");


            _modeName.text = Loc.T("ui.settings.display_mode");
            _resName.text  = Loc.T("ui.settings.resolution");
            _bgmName.text  = Loc.T("ui.settings.bgm");
            _sfxName.text  = Loc.T("ui.settings.sfx");
            RefreshSound();
            RefreshDisplay();

        }

        public void Show()
        {
            if (Root == null) return;
            _fullscreen = null;   // 열 때마다 실제 화면 상태를 다시 읽습니다 (창 크기를 마우스로 바꿨을 수도 있으니)
            _size = null;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Relocalize();
        }

        public void Hide()
        {
            AudioManager.SaveLevels();
            if (Root != null) Root.gameObject.SetActive(false);
        }

        /// <summary>
        /// '이름  ◀ 값 ▶' 한 줄 (창 그림의 칸 위, 칸 윗변 y = top). 화살표 칸은 그림에 있고 여기선 누르는 자리만 얹습니다.
        /// </summary>
        static void Row(Transform panel, float top, out Text name, out Text value,
                        System.Action prev, System.Action next)
        {
            name  = PopupStyle.Label(panel, "Name",  136, top, 276, top + 64, 26, TextAnchor.MiddleLeft, PopupStyle.Cream);
            value = PopupStyle.Label(panel, "Value", 330, top, 540, top + 64, 26, TextAnchor.MiddleCenter, PopupStyle.Cream);
            var left  = PopupStyle.Hotspot(panel, "Prev", 279, top + 2, 326, top + 62);
            var right = PopupStyle.Hotspot(panel, "Next", 543, top + 2, 590, top + 62);
            left.onClick.AddListener(() => prev());
            right.onClick.AddListener(() => next());
        }

        /// <summary>
        /// 소리 한 줄: 이름 · 막대 · 퍼센트. 막대는 uGUI Slider — 가는 홈(어두운 보라) 위에 금빛 채움, 손잡이는 별.
        /// 끄는 동안 바로 소리 크기가 바뀝니다 (배경음은 지금 나오는 음악으로 바로 들림).
        /// </summary>
        static Slider SoundRow(Transform panel, float top, out Text name, out Text value, System.Action<float> onChange)
        {
            name  = PopupStyle.Label(panel, "Name", 136, top, 276, top + 64, 26, TextAnchor.MiddleLeft, PopupStyle.Cream);
            value = PopupStyle.Label(panel, "Percent", 512, top, 580, top + 64, 22, TextAnchor.MiddleRight, PopupStyle.Cream);

            var root = UIFactory.Rect("Slider", panel);
            PopupStyle.Place(root, 302, top + 16, 500, top + 48);

            var track = UIFactory.Box("Track", root, new Color(0.17f, 0.11f, 0.21f, 1f));
            track.raycastTarget = true;   // 홈을 눌러도 그 자리로
            UIFactory.Anchor(track.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -3), new Vector2(0, 3));
            var trackLine = track.gameObject.AddComponent<Outline>();
            trackLine.effectColor = new Color(0.55f, 0.45f, 0.6f, 0.6f);
            trackLine.effectDistance = new Vector2(1f, 1f);

            var fillArea = UIFactory.Rect("FillArea", root);
            UIFactory.Anchor(fillArea, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -3), new Vector2(0, 3));
            var fill = UIFactory.Box("Fill", fillArea, new Color(0.93f, 0.78f, 0.52f, 1f));
            fill.raycastTarget = false;

            var handleArea = UIFactory.Rect("HandleArea", root);
            UIFactory.Anchor(handleArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = UIFactory.Box("Handle", handleArea, new Color(1f, 0.92f, 0.78f, 1f));
            handle.sprite = PopupStyle.Load("title_ic_star");
            handle.preserveAspect = true;
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(30, 0);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f; slider.maxValue = 1f;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            var c = slider.colors;
            c.highlightedColor = new Color(1f, 1f, 1f, 1f);
            c.normalColor = new Color(0.92f, 0.88f, 0.86f, 1f);
            c.pressedColor = new Color(1f, 1f, 1f, 1f);
            slider.colors = c;
            var label = value;
            slider.onValueChanged.AddListener(x =>
            {
                onChange(x);
                label.text = Mathf.RoundToInt(x * 100f) + "%";
            });
            return slider;
        }

        void RefreshSound()
        {
            if (_bgm == null) return;
            _bgm.SetValueWithoutNotify(AudioManager.BgmLevel);
            _sfx.SetValueWithoutNotify(AudioManager.SfxLevel);
            _bgmValue.text = Mathf.RoundToInt(AudioManager.BgmLevel * 100f) + "%";
            _sfxValue.text = Mathf.RoundToInt(AudioManager.SfxLevel * 100f) + "%";
        }

        bool IsFullscreen => _fullscreen ?? Screen.fullScreenMode != FullScreenMode.Windowed;
        Vector2Int CurrentSize => _size ?? new Vector2Int(Screen.width, Screen.height);

        /// <summary>모니터보다 큰 해상도는 뺍니다. 지금 크기가 목록에 없으면(창을 끌어서 바꾼 경우) 끼워 넣습니다.</summary>
        System.Collections.Generic.List<Vector2Int> Options()
        {
            var desk = Screen.currentResolution;
            var list = new System.Collections.Generic.List<Vector2Int>();
            foreach (var c in Candidates)
                if (c.x <= desk.width && c.y <= desk.height) list.Add(c);
            if (list.Count == 0) list.Add(new Vector2Int(desk.width, desk.height));

            var cur = CurrentSize;
            if (!list.Contains(cur))
            {
                int i = 0;
                while (i < list.Count && list[i].x * list[i].y < cur.x * cur.y) i++;
                list.Insert(i, cur);
            }
            return list;
        }

        void ToggleMode()
        {
            Apply(!IsFullscreen, CurrentSize);
        }

        void StepResolution(int dir)
        {
            var list = Options();
            int i = list.IndexOf(CurrentSize);
            i = Mathf.Clamp(i + dir, 0, list.Count - 1);
            Apply(IsFullscreen, list[i]);
        }

        void Apply(bool fullscreen, Vector2Int size)
        {
            _fullscreen = fullscreen;
            _size = size;
            Screen.SetResolution(size.x, size.y,
                                 fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            RefreshDisplay();
        }

        void RefreshDisplay()
        {
            if (_modeValue == null) return;
            _modeValue.text = Loc.T(IsFullscreen ? "ui.settings.fullscreen" : "ui.settings.windowed");
            var s = CurrentSize;
            _resValue.text = $"{s.x} × {s.y}";
        }
    }
}
