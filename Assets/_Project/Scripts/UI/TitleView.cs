using System;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면. 게임에 들어가기 전에 잠깐 서 있는 자리입니다.
    ///
    /// 언어를 여기 둔 건 순서 때문입니다 — 대사가 한 줄이라도 나온 뒤에 언어를
    /// 바꾸면 이미 읽은 부분만 다른 언어로 남습니다. 시작 전에 고르게 하면
    /// 그럴 일이 없습니다. (게임 중에도 바꿀 수는 있고, 그때는 화면을 다시 그립니다)
    ///
    /// 언어 버튼에는 두 언어 이름을 늘 같이 적습니다. 지금 언어로만 적어 두면
    /// 영어를 못 읽는 사람이 영어로 바꿨을 때 되돌아올 방법이 사라집니다.
    ///
    /// 버튼: 이어하기(세이브가 있을 때) · 게임 시작/새 게임 · 설정 · 종료, 아래에 언어
    /// (엔딩을 본 뒤의 이어하기는 엔딩 선택 직전에서 시작합니다 — 따로 분기점 버튼은 두지 않습니다)
    ///
    /// 화면 배치 (2026-12 시안, ArtSource/title_mockup_source.webp):
    ///   왼쪽   배경 그림에 로고·책상·창빛이 다 들어 있습니다 (Art/UI/title_bg — make_title_screen.py 로 만듦)
    ///   오른쪽 장식선 ─ 버튼 목록 ─ 장식선, 그 아래 언어 칸. 오른쪽 위에 버전.
    ///   버튼은 양 끝이 뾰족한 틀. 맨 위 버튼(이어 하기, 없으면 게임 시작)은 늘 밝은 틀이고,
    ///   나머지는 마우스를 올리면 밝은 틀로 바뀝니다.
    /// </summary>
    public class TitleView
    {
        public RectTransform Root { get; private set; }

        Text _title, _tagline, _startLabel, _languageLabel, _quitLabel, _creditsLabel;

        /// <summary>제작진 창 (시작 화면에서만 엶).</summary>
        public CreditsView Credits { get; private set; }
        public SaveSlotView Slots { get; private set; }
        Text _continueLabel, _settingsLabel;
        Button _continue, _start;
        GameObject _continueStars, _startStars;

        // 세 슬롯 가운데 저장된 곳이 있으면 '이어 하기' 가 보입니다 (가장 최근 슬롯). Refresh 때마다 디스크를 봅니다.
        bool _hasSave;
        int _latestSlot;

        /// <summary>
        /// 이어하기 / 새 게임 중 하나를 골랐을 때. 슬롯은 이미 SaveSystem.SelectSlot 으로 정해진 뒤입니다.
        /// '게임 시작' 은 파일 선택 창(SaveSlotView)을 거쳐 여기로 옵니다.
        /// </summary>
        public event Action<StartMode> StartRequested;

        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        TitleView() { }

        // ── 시안에 맞춘 색과 그림 ─────────────────────────────────
        const string Art = "Art/UI/";
        static readonly Color BgColor  = new Color(0.13f, 0.09f, 0.16f, 1f);   // 배경 그림이 없을 때만
        static readonly Color Cream    = new Color(0.95f, 0.89f, 0.87f);       // 버튼 글자
        static readonly Color LilacDim = new Color(0.66f, 0.58f, 0.72f);       // 버전·보조 글자

        // 버튼 틀 그림은 540x104 = 보이는 틀 520x84 + 사방 10px 빛 번짐. 그대로의 크기로 씁니다
        // (양 끝 대각선이 늘어나면 모양이 틀어져서 늘리지 않습니다).
        const float BtnW = 540, BtnH = 104;
        // 메뉴 가운데 x — 화면 오른쪽 끝에서 391px 안쪽 (시안 1332/1672 를 1920 폭으로 옮긴 값)
        const float MenuCenterFromRight = 391;

        static Sprite _btn, _btnHi;

        static Sprite Load(string key) => Resources.Load<Sprite>(Art + key);

        static Image Picture(string name, Transform parent, string key, Color? tint = null)
        {
            var img = UIFactory.Box(name, parent, tint ?? Color.white);
            img.sprite = Load(key);
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (img.sprite == null) img.color = Color.clear;   // 그림이 없으면 흰 네모 대신 안 보이게
            return img;
        }

        /// <summary>
        /// 시작 화면 버튼 하나. 틀 · 왼쪽 아이콘 · 글자.
        /// primary 면 늘 밝은 틀에 양 끝 별 장식을 달고, 아니면 마우스를 올렸을 때만 밝은 틀로 바뀝니다.
        /// </summary>
        static Button MakeButton(string name, RectTransform parent, string caption, string icon,
                                 bool primary, out GameObject stars)
        {
            _btn   = _btn   != null ? _btn   : Load(Flat ? "title_flat_btn"    : "title_btn");
            _btnHi = _btnHi != null ? _btnHi : Load(Flat ? "title_flat_btn_hi" : "title_btn_hi");

            var btn = UIFactory.Btn(name, parent, caption, 32, _btn != null ? Color.white : new Color(0.16f, 0.10f, 0.19f, 0.9f), Cream);
            UIFactory.Height(btn.gameObject, BtnH);
            var img = btn.GetComponent<Image>();
            if (_btn != null)
            {
                img.sprite = _btn;   // 모든 버튼이 평소엔 같은 틀 — 밝은 틀은 마우스를 올렸을 때만 (TitleButtonMotion)
                // Hover 때 밝은 틀로 바뀌는 건 TitleButtonMotion 이 맡습니다 (그림을 즉시 바꾸지 않고 서서히 겹침).
            }

            // 아이콘 · 별 장식은 2026-12-23 에 뺐습니다 — 글자만 가운데에 (icon 인자는 남겨 둠)
            var label = btn.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.alignment = TextAnchor.MiddleCenter;
                label.rectTransform.offsetMin = new Vector2(60, 10);
                label.rectTransform.offsetMax = new Vector2(-60, -10);
                label.lineSpacing = 0.9f;
            }
            stars = null;

            // Hover · Click 연출 — 밝은 틀을 겹쳐 서서히 밝아지고, 글자도 따라 밝아집니다.
            TitleButtonMotion.Attach(btn, _btnHi, label);
            return btn;
        }

        /// <summary>화면 전체에 깔리는 빈 층 (연출 그림을 담는 그릇). 누르기를 받지 않습니다.</summary>
        /// <summary>로고 자리 (배경 px) — make_title_screen.py 의 NEW_LOGO_AT (200, 32, 0.63) 을 화면 px 로 바꾼 값.</summary>
        static readonly Rect LogoPx = new Rect(235f, 330f, 860f, 390f);   // 금빛 글자 로고 (2026-12-23 에 438 → 330 으로 올림 — 부제가 책상에 걸리지 않게)

        /// <summary>
        /// 단순한 시작 화면 (2026-12-23): 납작한 손그림 배경 한 장에 로고 · 테두리까지 그려 둔 그림(title_flat_bg —
        /// ArtSource/make_title_flat.py)이 있으면 그것만 깔고, 반짝이 로고 · 빛줄기 · 먼지 · 꽃잎 · 장식선은 뺍니다.
        /// 그림을 지우면 예전 화려한 화면으로 돌아갑니다.
        /// </summary>
        static bool Flat => Load("title_flat_bg") != null;

        static RectTransform Layer(string name, RectTransform parent)
        {
            var rt = UIFactory.Rect(name, parent);
            UIFactory.Anchor(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return rt;
        }

        public static TitleView Create(RectTransform parent)
        {
            var v = new TitleView();

            v.Root = UIFactory.Rect("TitleScreen", parent);
            UIFactory.Anchor(v.Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 그림 쪽(배경 · 로고 · 덩굴 · 빛 · 안개 · 먼지)은 전용 카메라 캔버스에 그려 블룸 · 비네트를 받고,
            // 그 결과가 이 시작 화면 맨 뒤에 깔립니다(TitlePost). 버튼 · 글자 · 꽃잎은 지금처럼 오버레이에 선명하게.
            var post = TitlePost.Create(v.Root);
            var art = post.ArtRoot;

            // 배경 그림. 없으면 단색에 글자 제목.
            var bg = UIFactory.Box("Bg", art, BgColor);
            bg.raycastTarget = false;
            bool flat = Flat;
            var bgSprite = Load(flat ? "title_flat_bg" : "title_bg");
            if (bgSprite != null)
            {
                bg.sprite = bgSprite;
                bg.color = Color.white;
            }
            else
            {
                v._title = UIFactory.Label("Title", v.Root, "", 92, TextAnchor.MiddleCenter, Cream);
                v._title.font = UIFactory.TitleFont;
                UIFactory.Anchor(v._title.rectTransform, new Vector2(0, 0.5f), new Vector2(0.55f, 0.5f),
                                 new Vector2(0, 40), new Vector2(0, 180));

                v._tagline = UIFactory.Label("Tagline", v.Root, "", 26, TextAnchor.MiddleCenter, LilacDim);
                UIFactory.Anchor(v._tagline.rectTransform, new Vector2(0, 0.5f), new Vector2(0.55f, 0.5f),
                                 new Vector2(0, -20), new Vector2(0, 36));
            }

            // ── 2단계 연출: 빛 · 먼지 · 전체 밝기 (배경 바로 위, 메뉴 아래) ──
            // 순서가 곧 겹치는 순서입니다: 배경 → 로고 → 덩굴·백합 → 빛·안개 → 먼지 → 어둠 막 → 메뉴 → 꽃잎 → 언어 목록
            // 바람에 흔들리는 덩굴 · 백합 (배경에서 떼어 낸 그림) — 빛보다 아래라 달빛이 잎 위에도 얹힙니다
            // 3단계: 로고 (배경에서 원래 로고를 지우고 따로 뽑은 그림을 얹음) — 둥실 · 보석 별 반짝임
            if (!flat) TitleLogo.Create(Layer("Logo", art), LogoPx);
            // (덩굴 · 백합 흔들림은 예전 애니풍 배경용이라 연구실 배경에서는 뺐습니다)
            var lights = Layer("Lights", art);
            var dust   = Layer("Dust", art);
            var dim    = Layer("Dim", art);
            if (!flat) TitleLighting.Create(lights, dim);

            // 버전 (오른쪽 위)
            // 오른쪽 위: 개발 팀 이름 (예전엔 버전 번호)
            var ver = UIFactory.Label("Version", v.Root, "HOME PROTECTOR", 22, TextAnchor.UpperRight, LilacDim);
            ver.font = UIFactory.TitleFont;
            UIFactory.Anchor(ver.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-420, -96), new Vector2(-70, -58));   // 테두리 선 안쪽

            // 오른쪽 기둥: 위 장식선 · 버튼 · 아래 장식선 · 언어 칸. 모두 같은 가운데 x 에 맞춥니다.
            var col = UIFactory.Rect("Column", v.Root);
            UIFactory.Anchor(col, new Vector2(1, 0), new Vector2(1, 1),
                             new Vector2(-MenuCenterFromRight - BtnW / 2, 0), new Vector2(-MenuCenterFromRight + BtnW / 2, 0));

            var divTop = Picture("DividerTop", col, "title_divider");
            divTop.gameObject.SetActive(!flat);
            UIFactory.Anchor(divTop.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                             new Vector2(-196, -150), new Vector2(196, -104));

            // 버튼은 두 장식선 사이에 쌓습니다. 꺼진 버튼(이어하기·분기점)은 자리를 차지하지 않습니다.
            // 최대 6개(이어 하기 · 게임 시작 · 설정 · 제작진 · 종료 · 언어) x 104 = 624 — 칸 700 안. 장식선은 위 104~150, 아래 880~926.
            var menu = UIFactory.Rect("Menu", col);
            UIFactory.Anchor(menu, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -864), new Vector2(0, -164));
            UIFactory.VLayout(menu, 0, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter);   // 버튼이 적으면 두 장식선 사이 가운데로

            // 캡션을 비워서 만들면 UIFactory.Btn 이 글자 자식을 아예 안 답니다.
            // 그러면 잡을 Text 가 없으니, 처음부터 지금 언어의 문구로 만듭니다.

            // 이어 하기는 맨 위에 둡니다 — 세이브가 있는 사람이 가장 자주 누를 버튼입니다.
            // 세이브가 없으면 꺼 둡니다. 아래 줄(저장 시각·장소)은 작은 글씨로 붙습니다.
            v._continue = MakeButton("Continue", menu, Loc.T("ui.title.continue"), "book", true, out v._continueStars);
            v._continueLabel = v._continue.GetComponentInChildren<Text>();
            v._continue.onClick.AddListener(v.OnContinueClicked);
            v._continue.gameObject.SetActive(false);

            v._start = MakeButton("Start", menu, Loc.T("ui.title.start"), "play", true, out v._startStars);
            v._startLabel = v._start.GetComponentInChildren<Text>();
            v._start.onClick.AddListener(v.OnStartClicked);

            // 엔딩 분기점 버튼은 없앴습니다. 엔딩을 보고 나면 이어 하기 칸이 엔딩 선택 직전으로 바뀌어서
            // (SaveSystem.PromoteBranchToMain) 이어 하기만 누르면 다른 엔딩을 고르러 갈 수 있습니다.

            var settings = MakeButton("Settings", menu, Loc.T("ui.title.settings"), "gear", false, out _);
            v._settingsLabel = settings.GetComponentInChildren<Text>();
            settings.onClick.AddListener(() => Game.UI.Settings?.Show());

            var credits = MakeButton("Credits", menu, Loc.T("ui.title.credits"), "star", false, out _);
            v._creditsLabel = credits.GetComponentInChildren<Text>();
            credits.onClick.AddListener(() => v.Credits?.Show());

            var quit = MakeButton("Quit", menu, Loc.T("ui.title.quit"), "power", false, out _);
            v._quitLabel = quit.GetComponentInChildren<Text>();
            quit.onClick.AddListener(GameBootstrap.QuitGame);

            // 언어: 다른 메뉴와 똑같은 모양의 버튼 (종료 아래). 누르면 바로 아래로 '한국어 / English' 가 펼쳐집니다.
            var language = MakeButton("Language", menu, v.LanguageCaption(), "globe", false, out _);
            v._languageLabel = language.GetComponentInChildren<Text>();
            v._languageButton = language.GetComponent<RectTransform>();
            language.onClick.AddListener(() => v.ShowLanguageList(!v.LanguageListOpen));

            var divBot = Picture("DividerBottom", col, "title_divider");
            divBot.gameObject.SetActive(!flat);
            UIFactory.Anchor(divBot.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                             new Vector2(-196, -926), new Vector2(196, -880));

            // 꽃잎은 메뉴 앞을 지나갑니다 (누르기는 막지 않음). 먼지와 같은 컴포넌트가 움직입니다.
            var petals = Layer("Petals", v.Root);
            if (!flat) TitleAmbience.Create(dust, petals);

            // 언어 고르기 목록 — 언어 칸을 누르면 그 위로 펼쳐집니다. 맨 마지막에 만들어 다른 것보다 위에 그립니다.
            v.BuildLanguageList();

            // 제작진 창 — 맨 마지막에 만들어 다른 것보다 위에
            v.Credits = CreditsView.Create(v.Root);
            v.Slots = SaveSlotView.Create(v.Root, post);
            v.Slots.Picked += v.OnSlotPicked;

            post.SetLayers();
            v.Refresh();
            return v;
        }

        // ── 언어 고르기 목록 ──────────────────────────────────────
        // 언어 칸을 누르면 바로 위에 '한국어 / English' 두 줄이 펼쳐지고, 고르면 닫힙니다.
        // 목록 밖(화면 아무 데나)을 눌러도 닫힙니다 — 화면 전체를 덮는 투명 막(_langBlocker)이 받습니다.
        static readonly Language[] LanguageOrder = { Language.Korean, Language.English };
        const float OptionH = 58;

        GameObject _langBlocker, _langList;
        RectTransform _langArrow, _languageButton;
        Image[] _langMarks;
        Text[] _langNames;

        bool LanguageListOpen => _langList != null && _langList.activeSelf;

        void BuildLanguageList()
        {
            var blocker = UIFactory.Btn("LanguageBlocker", Root, string.Empty, 1, new Color(0, 0, 0, 0.001f), Cream);
            UIFactory.Anchor(blocker.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            blocker.transition = Selectable.Transition.None;
            blocker.navigation = new Navigation { mode = Navigation.Mode.None };
            var blank = blocker.GetComponentInChildren<Text>();
            if (blank != null) blank.gameObject.SetActive(false);
            blocker.onClick.AddListener(() => ShowLanguageList(false));
            _langBlocker = blocker.gameObject;

            // 자리는 열 때마다 언어 버튼 바로 아래로 맞춥니다(PlaceLanguageList) — 이어 하기 버튼이 있고 없음에 따라
            // 메뉴가 위아래로 움직이기 때문입니다. 여기선 크기만.
            var list = UIFactory.Box("LanguageList", Root, new Color(0.10f, 0.06f, 0.13f, 0.97f));
            list.raycastTarget = true;
            list.rectTransform.anchorMin = list.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            list.rectTransform.pivot = new Vector2(0.5f, 1f);
            list.rectTransform.sizeDelta = new Vector2(420, 12 + OptionH * LanguageOrder.Length);
            var border = list.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.69f, 0.58f, 0.73f, 0.85f);
            border.effectDistance = new Vector2(1.5f, 1.5f);

            _langMarks = new Image[LanguageOrder.Length];
            _langNames = new Text[LanguageOrder.Length];
            for (int i = 0; i < LanguageOrder.Length; i++)
            {
                var lang = LanguageOrder[i];
                var opt = UIFactory.Btn("Option_" + lang, list.transform, string.Empty, 24, Color.white, Cream);
                UIFactory.Anchor(opt.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1),
                                 new Vector2(6, -6 - OptionH * (i + 1)), new Vector2(-6, -6 - OptionH * i));
                var c = opt.colors;   // 평소엔 안 보이고, 마우스를 올리면 옅은 라벤더 띠
                c.normalColor      = new Color(1f, 1f, 1f, 0f);
                c.highlightedColor = new Color(0.80f, 0.68f, 0.88f, 0.18f);
                c.pressedColor     = new Color(0.80f, 0.68f, 0.88f, 0.30f);
                c.selectedColor    = new Color(1f, 1f, 1f, 0f);
                opt.colors = c;
                opt.navigation = new Navigation { mode = Navigation.Mode.None };

                // 지금 언어 표시 — 왼쪽의 작은 별
                _langMarks[i] = Picture("Mark", opt.transform, "title_star", Cream);
                UIFactory.Anchor(_langMarks[i].rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                                 new Vector2(44, -9), new Vector2(62, 9));

                _langNames[i] = opt.GetComponentInChildren<Text>();
                _langNames[i].text = Loc.NameOf(lang);   // 언어 이름은 늘 그 언어로 (한국어 / English)
                _langNames[i].alignment = TextAnchor.MiddleLeft;
                _langNames[i].rectTransform.offsetMin = new Vector2(86, 4);
                _langNames[i].rectTransform.offsetMax = new Vector2(-20, -4);

                opt.onClick.AddListener(() => ChooseLanguage(lang));
            }
            _langList = list.gameObject;
            ShowLanguageList(false);
        }

        void ShowLanguageList(bool open)
        {
            if (_langList == null) return;
            _langList.SetActive(open);
            _langBlocker.SetActive(open);
            if (open)
            {
                _langBlocker.transform.SetAsLastSibling();
                _langList.transform.SetAsLastSibling();
                PlaceLanguageList();
                RefreshLanguageList();
            }
            if (_langArrow != null) _langArrow.localEulerAngles = new Vector3(0, 0, open ? 180f : 0f);   // ▼ → ▲
        }

        /// <summary>목록의 위 가운데를 언어 버튼의 아래 가운데에 붙입니다 (좌표계가 달라 월드 좌표를 거쳐 바꿉니다).</summary>
        void PlaceLanguageList()
        {
            if (_languageButton == null) return;
            Canvas.ForceUpdateCanvases();   // 메뉴 레이아웃이 막 바뀌었어도 지금 자리를 읽도록
            var corners = new Vector3[4];
            _languageButton.GetWorldCorners(corners);   // 0 왼아래, 3 오른아래
            var bottomCenter = (corners[0] + corners[3]) * 0.5f;
            var parent = (RectTransform)_langList.transform.parent;
            var local = (Vector2)parent.InverseTransformPoint(bottomCenter);
            var rt = (RectTransform)_langList.transform;
            rt.anchoredPosition = local - parent.rect.center + new Vector2(0f, 4f);
        }

        void ChooseLanguage(Language lang)
        {
            ShowLanguageList(false);
            if (Loc.Current != lang) Loc.Set(lang);   // 바뀌면 Loc.Changed → 화면 전체가 다시 그려집니다
        }

        void RefreshLanguageList()
        {
            if (_langMarks == null) return;
            for (int i = 0; i < LanguageOrder.Length; i++)
            {
                bool current = Loc.Current == LanguageOrder[i];
                _langMarks[i].enabled = current;
                _langNames[i].fontStyle = current ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        /// <summary>
        /// 두 언어를 늘 같이 보여주고, 지금 언어에 표시를 답니다.
        /// 지금 언어로만 적어 두면 영어를 못 읽는 사람이 되돌아올 길이 없어집니다.
        /// </summary>
        string LanguageCaption()
        {
            // 다른 메뉴처럼 짧게. 어느 언어 상태에서도 지구본 아이콘으로 찾을 수 있습니다.
            return Loc.Current == Language.Korean ? "언어" : "Language";
        }

        /// <summary>언어가 바뀌면 다시 불립니다.</summary>
        public void Refresh()
        {
            if (_title != null)   _title.text   = Loc.T("ui.title.name");
            if (_tagline != null) _tagline.text = Loc.T("ui.title.tagline");

            if (_quitLabel != null)     _quitLabel.text     = Loc.T("ui.title.quit");
            if (_creditsLabel != null)  _creditsLabel.text  = Loc.T("ui.title.credits");
            Credits?.Relocalize();
            if (Slots != null && Slots.IsVisible) Slots.Refresh();
            if (_languageLabel != null) _languageLabel.text = LanguageCaption();
            RefreshLanguageList();
            if (_settingsLabel != null) _settingsLabel.text = Loc.T("ui.title.settings");

            // 세이브가 있으면 이어하기를 맨 위에(아래 줄에 저장 시각·장소), 시작 버튼은 '새 게임' 으로 바꿔 부릅니다.
            // 설정에서 세이브를 지우면 여기가 다시 불려 버튼이 사라집니다.
            _latestSlot = SaveSystem.LatestSlot();
            var save = _latestSlot > 0 ? SaveSystem.PeekSlot(_latestSlot) : null;
            _hasSave = save != null;
            // '이어 하기' 버튼은 쓰지 않습니다 (2026-12-23) — 게임 시작 → 파일 선택에서 저장된 칸을 고르면 이어 합니다.
            if (_continue != null) _continue.gameObject.SetActive(false);
            if (_continueLabel != null && _hasSave)
                _continueLabel.text = $"{Loc.T("ui.title.continue")}\n<size=19>{string.Format(Loc.T("ui.slot.file"), _latestSlot)} · {ContinueNote(save)}</size>";
            if (_startLabel != null) _startLabel.text = StartCaption();

        }

        /// <summary>
        /// 이어 하기 아래 줄. 엔딩 선택 직전에서 이어지는 칸이면 방 이름 대신 그렇다고 적습니다.
        /// </summary>
        static string ContinueNote(SaveData save)
        {
            if (!save.Resumes) return SaveSystem.Describe(save);
            string when = save.savedAt != null && save.savedAt.Length >= 16 ? save.savedAt.Substring(5) : save.savedAt;
            return $"{when} · {Loc.T("ui.title.at_branch")}";
        }

        string StartCaption() => Loc.T("ui.title.start");

        /// <summary>'게임 시작' — 바로 시작하지 않고 파일 선택 창을 엽니다.</summary>
        void OnStartClicked()
        {
            ShowLanguageList(false);
            Slots?.Show();
        }

        /// <summary>'이어 하기' — 가장 최근 슬롯으로 웅장한 시작 소리와 함께 바로.</summary>
        void OnContinueClicked()
        {
            if (_latestSlot <= 0) return;
            SaveSystem.SelectSlot(_latestSlot);
            Game.Audio?.PlaySfx(SaveSlotView.SfxGameStart);
            StartRequested?.Invoke(StartMode.Continue);
        }

        void OnSlotPicked(int slot, bool isNew)
        {
            SaveSystem.SelectSlot(slot);
            if (isNew) SaveSystem.DeleteSlot(slot);   // 빈 자리라 지울 건 없지만, 남은 분기점 파일까지 깨끗이
            StartRequested?.Invoke(isNew ? StartMode.NewGame : StartMode.Continue);
        }

        public void Show()
        {
            if (Root == null) return;
            ShowLanguageList(false);
            Credits?.Hide();
            Slots?.Hide();
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Refresh();
        }

        public void Hide()
        {
            if (Root != null) Root.gameObject.SetActive(false);
        }
    }
}
