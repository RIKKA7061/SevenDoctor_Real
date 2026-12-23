using System.Collections;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 화면 전체를 짓고, 각 패널의 참조를 들고 있습니다.
    ///
    /// UI 를 얻는 경로가 두 가지입니다:
    ///   1) Resources/UI/UIRootCanvas 프리팹이 있으면 그걸 꺼내 씁니다.
    ///      → Hierarchy 와 Inspector 에서 눈으로 보고 손으로 고칠 수 있습니다.
    ///   2) 프리팹이 없거나 구조가 깨졌으면 코드로 즉석에서 만듭니다.
    ///      → 프리팹을 지우거나 깜빡해도 게임은 그냥 돌아갑니다.
    ///
    /// 프리팹은 Tools → 일곱 박사 → UI 프리팹 만들기 로 생성합니다.
    /// 만드는 코드가 곧 CreateFromCode() 하나뿐이라, 두 경로의 결과가 항상 같습니다.
    /// </summary>
    public class UIRoot : MonoBehaviour
    {
        public const string PrefabResourcePath = "UI/UIRootCanvas";

        public Canvas Canvas { get; private set; }
        public RectTransform Screen { get; private set; }

        public RectTransform BackgroundLayer { get; private set; }
        public Image BackgroundImage { get; private set; }
        public RectTransform HotspotLayer { get; private set; }
        public RectTransform PortraitLayer { get; private set; }

        public Text RoomLabel { get; private set; }
        public Button NotebookButton { get; private set; }
        public Button MapButton { get; private set; }
        public Button LogButton { get; private set; }
        public Button MenuButton { get; private set; }
        public Text EvidenceCountLabel { get; private set; }

        public DialogueView Dialogue { get; private set; }
        public ChoiceView Choices { get; private set; }
        public NotebookView Notebook { get; private set; }
        public MapView Map { get; private set; }
        public LogView Log { get; private set; }
        public MenuView Menu { get; private set; }
        public SettingsView Settings { get; private set; }

        /// <summary>
        /// 대사 진행·핫스팟·단축키를 막아야 하는 창(기록·메뉴·설정)이 떠 있는지.
        /// 이 창들은 대사 도중에도 열리므로, 뒤에서 대사가 넘어가지 않게 여기서 한 번에 봅니다.
        /// </summary>
        public bool ModalOpen =>
            (Log != null && Log.IsVisible) || (Menu != null && Menu.IsVisible) || (Settings != null && Settings.IsVisible);
        public PortraitStage Portrait { get; private set; }
        public TitleView Title { get; private set; }
        public HelperBotView Bot { get; private set; }
        public RectTransform PuzzleLayer { get; private set; }

        /// <summary>프리팹에서 되살렸는지 여부. 콘솔 로그용.</summary>
        public bool CameFromPrefab { get; private set; }

        RectTransform _toast;
        Text _toastLabel;
        Coroutine _toastRoutine;
        Image _fade;

        // ── 진입점 ────────────────────────────────────────────────────────────

        public void Build()
        {
            EnsureEventSystem();

            var prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab != null)
            {
                var instance = Instantiate(prefab, transform);
                instance.name = "Canvas";

                if (BindFrom(instance))
                {
                    CameFromPrefab = true;
                    // 프리팹에는 구울 때의 언어로 글자가 박혀 있습니다. 지금 언어로 덮습니다.
                    RelocalizeChrome();
                    Debug.Log("[UI] UI 프리팹에서 화면을 불러왔습니다. (Hierarchy 에서 수정한 내용이 반영됩니다)");
                    return;
                }

                Debug.LogWarning("[UI] UI 프리팹 구조가 코드와 맞지 않아 코드로 다시 만듭니다. " +
                                 "Tools → 일곱 박사 → UI 프리팹 만들기 로 다시 생성하세요.");
                DestroyImmediate(instance);
            }

            CreateFromCode();
        }

        // ── 1) 프리팹에 연결 ──────────────────────────────────────────────────

        bool BindFrom(GameObject canvasGo)
        {
            Canvas = canvasGo.GetComponent<Canvas>();
            if (Canvas == null) return false;

            Screen = (RectTransform)canvasGo.transform;

            // OS 폰트는 프리팹에 직렬화되지 않으므로 반드시 다시 붙여야 합니다.
            UIFactory.ReapplyFonts(Screen);

            BackgroundLayer = UIFactory.FindRect(Screen, "RoomLayer");
            BackgroundImage = UIFactory.Find<Image>(Screen, "RoomLayer/Background");
            PortraitLayer   = UIFactory.FindRect(Screen, "RoomLayer/PortraitLayer");
            HotspotLayer    = UIFactory.FindRect(Screen, "RoomLayer/HotspotLayer");

            RoomLabel          = UIFactory.Find<Text>(Screen, "TopBar/RoomName");
            NotebookButton     = UIFactory.Find<Button>(Screen, "TopBar/NotebookButton");
            EvidenceCountLabel = UIFactory.Find<Text>(Screen, "TopBar/EvidenceCount");

            PuzzleLayer = UIFactory.FindRect(Screen, "PuzzleLayer");
            _toast      = UIFactory.FindRect(Screen, "Toast");
            _toastLabel = UIFactory.Find<Text>(Screen, "Toast/Label");
            _fade       = UIFactory.Find<Image>(Screen, "Fade");

            Dialogue = DialogueView.Bind(Screen);
            Choices  = ChoiceView.Bind(Screen);
            Notebook = NotebookView.Bind(Screen);

            bool ok = BackgroundLayer && BackgroundImage && HotspotLayer && PortraitLayer
                      && RoomLabel && NotebookButton && EvidenceCountLabel
                      && PuzzleLayer && _toast && _toastLabel && _fade
                      && Dialogue != null && Choices != null && Notebook != null;

            if (!ok) return false;

            Portrait = PortraitStage.Create(PortraitLayer);
            // 방 안에 세워 둔 소품·인물(핫스팟 그림)이 대화 초상화를 가리면 안 됩니다.
            PortraitLayer.SetAsLastSibling();
            Map = MapView.Create(Screen);
            Log = LogView.Create(Screen);
            EnsureTopBarButtons(NotebookButton.transform.parent);
            Title = TitleView.Create(Screen);
            Bot = HelperBotView.Create(Screen);
            Menu = MenuView.Create(Screen);
            Settings = SettingsView.Create(Screen);

            NotebookButton.onClick.RemoveAllListeners(); // 프리팹에 남아 있을 수 있는 리스너 정리
            PuzzleLayer.gameObject.SetActive(false);
            _toast.gameObject.SetActive(false);
            _fade.color = new Color(0, 0, 0, 0);
            _fade.raycastTarget = false;
            return true;
        }

        // ── 2) 코드로 생성 ────────────────────────────────────────────────────

        /// <summary>에디터의 프리팹 생성기도 이 함수를 그대로 부릅니다. 구조의 유일한 원본입니다.</summary>
        public void CreateFromCode()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            Canvas = canvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            Screen = (RectTransform)canvasGo.transform;

            BuildRoomLayer();
            BuildTopBar();

            Dialogue = DialogueView.Create(Screen);
            Choices  = ChoiceView.Create(Screen);
            Notebook = NotebookView.Create(Screen);
            Map = MapView.Create(Screen);
            Log = LogView.Create(Screen);

            PuzzleLayer = UIFactory.Rect("PuzzleLayer", Screen);
            PuzzleLayer.gameObject.SetActive(false);

            Portrait = PortraitStage.Create(PortraitLayer);
            // 방 안에 세워 둔 소품·인물(핫스팟 그림)이 대화 초상화를 가리면 안 됩니다.
            PortraitLayer.SetAsLastSibling();
            Title = TitleView.Create(Screen);
            Bot = HelperBotView.Create(Screen);
            Menu = MenuView.Create(Screen);
            Settings = SettingsView.Create(Screen);

            BuildToast();
            BuildFade();
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildRoomLayer()
        {
            BackgroundLayer = UIFactory.Rect("RoomLayer", Screen);

            BackgroundImage = UIFactory.Box("Background", BackgroundLayer, new Color(0.13f, 0.14f, 0.18f, 1f));
            BackgroundImage.raycastTarget = false;

            PortraitLayer = UIFactory.Rect("PortraitLayer", BackgroundLayer);
            HotspotLayer  = UIFactory.Rect("HotspotLayer", BackgroundLayer);
        }

        void BuildTopBar()
        {
            var bar = UIFactory.Box("TopBar", Screen, new Color(0.05f, 0.06f, 0.09f, 0.85f));
            UIFactory.Anchor(bar.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                             new Vector2(0, -72), new Vector2(0, 0));
            bar.raycastTarget = false;

            RoomLabel = UIFactory.Label("RoomName", bar.transform, "", 30, TextAnchor.MiddleLeft, UIFactory.Ink);
            UIFactory.Anchor(RoomLabel.rectTransform, new Vector2(0, 0), new Vector2(0.6f, 1),
                             new Vector2(32, 0), new Vector2(0, 0));

            NotebookButton = UIFactory.Btn("NotebookButton", bar.transform, Loc.T("ui.topbar.notebook"), 24,
                                           new Color(0.16f, 0.17f, 0.23f, 1f), UIFactory.Accent);
            UIFactory.Anchor(NotebookButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                             new Vector2(-268, -22), new Vector2(-24, 22));

            EvidenceCountLabel = UIFactory.Label("EvidenceCount", bar.transform, "", 22, TextAnchor.MiddleRight, UIFactory.InkDim);
            EnsureTopBarButtons(bar.transform);
        }

        /// <summary>
        /// 상단바의 '지도' · '기록' · '메뉴' 버튼. 노트 버튼 왼쪽으로 차례로 둡니다. 예전에 구운 UI 프리팹에는
        /// 없으므로 없으면 만들고, 증거 개수 글자를 그만큼 왼쪽으로 비켜 놓습니다.
        /// </summary>
        void EnsureTopBarButtons(Transform bar)
        {
            // 윗줄 판넬은 없앴습니다 (2026-12-23) — 배경 그림이 위까지 보이게. 방 이름은 그림 위에서도 읽히게 테두리 · 그림자.
            var barImg = bar.GetComponent<Image>();
            if (barImg != null) barImg.color = Color.clear;
            if (RoomLabel != null)
            {
                // 방 이름 크게 (30 → 44, 송명체) — 판넬이 없어져 그림 위에 바로 놓이니 존재감 있게
                RoomLabel.fontSize = 44;
                RoomLabel.font = UIFactory.TitleFont;
                RoomLabel.color = new Color(0.97f, 0.92f, 0.84f);
                RoomLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            if (RoomLabel != null && RoomLabel.GetComponent<Outline>() == null)
            {
                var ol = RoomLabel.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.05f, 0.03f, 0.07f, 0.85f);
                ol.effectDistance = new Vector2(2, -2);
                var sh = RoomLabel.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.5f);
                sh.effectDistance = new Vector2(0, -4);
            }

            MapButton  = EnsureBarButton(bar, "MapButton", "ui.topbar.map", -452f, -284f);
            LogButton  = EnsureBarButton(bar, "LogButton", "ui.topbar.log", -636f, -468f);
            MenuButton = EnsureBarButton(bar, "MenuButton", "ui.topbar.menu", -820f, -652f);

            if (EvidenceCountLabel != null)
                UIFactory.Anchor(EvidenceCountLabel.rectTransform, new Vector2(1, 0), new Vector2(1, 1),
                                 new Vector2(-1000, 0), new Vector2(-836, 0));

            // 방 이름은 왼쪽 끝부터 버튼들 앞까지만. 길면 증거 개수 글자와 겹칩니다.
            if (RoomLabel != null)
                UIFactory.Anchor(RoomLabel.rectTransform, new Vector2(0, 0), new Vector2(0.45f, 1),
                                 new Vector2(36, -30), new Vector2(0, -2));   // 글자가 커진 만큼 아래로 조금 내림

            SkinBarIcons();
        }

        // ── 오른쪽 위 아이콘 버튼 (2026-12-23) ─────────────────────────────────
        // 글자 버튼 넷을 스팀펑크 아이콘 틀로 바꿉니다 (Resources/Art/UI/hud_btn_* — ArtSource/make_hud.py).
        // 왼→오: 메뉴(톱니) · 기록(책) · 지도 · 증거 노트(돋보기). 이름은 마우스를 올리면 아래에 작게 뜹니다.
        // 증거 개수는 노트 버튼 오른쪽 아래 작은 배지의 숫자. 그림이 없으면 예전 글자 버튼 그대로.
        const float IconSize = 92f, IconGap = 12f, IconRight = 22f, IconTop = 10f;
        bool _iconBar;

        void SkinBarIcons()
        {
            if (PopupStyle.Load("hud_btn_menu") == null) return;
            _iconBar = true;
            SkinIcon(NotebookButton, "hud_btn_notebook", 0);
            SkinIcon(MapButton,      "hud_btn_map", 1);
            SkinIcon(LogButton,      "hud_btn_log", 2);
            SkinIcon(MenuButton,     "hud_btn_menu", 3);

            // 증거 개수 배지
            var badgeSprite = PopupStyle.Load("hud_badge");
            if (NotebookButton != null && EvidenceCountLabel != null && badgeSprite != null)
            {
                var badgeT = NotebookButton.transform.Find("Badge");
                Image badge = badgeT != null ? badgeT.GetComponent<Image>() : null;
                if (badge == null)
                {
                    badge = UIFactory.Box("Badge", NotebookButton.transform, Color.white);
                    badge.sprite = badgeSprite;
                    badge.preserveAspect = true;
                    badge.raycastTarget = false;
                    UIFactory.Anchor(badge.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-34, -6), new Vector2(8, 36));
                }
                EvidenceCountLabel.transform.SetParent(badge.transform, false);
                UIFactory.Anchor(EvidenceCountLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                EvidenceCountLabel.alignment = TextAnchor.MiddleCenter;
                EvidenceCountLabel.fontSize = 20;
                EvidenceCountLabel.font = UIFactory.BoldFont;
                EvidenceCountLabel.color = new Color(0.98f, 0.95f, 0.88f);
                EvidenceCountLabel.raycastTarget = false;
                if (EvidenceCountLabel.GetComponent<Outline>() == null)
                    EvidenceCountLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0.03f, 0.12f, 0.14f, 0.9f);
                badge.gameObject.SetActive(false);
            }
        }

        static void SkinIcon(Button btn, string key, int slotFromRight)
        {
            if (btn == null) return;
            var sprite = PopupStyle.Load(key);
            if (sprite == null) return;

            var rt = btn.GetComponent<RectTransform>();
            float right = -(IconRight + slotFromRight * (IconSize + IconGap));
            UIFactory.Anchor(rt, new Vector2(1, 1), new Vector2(1, 1),
                             new Vector2(right - IconSize, -IconTop - IconSize), new Vector2(right, -IconTop));

            var img = btn.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;

            btn.transition = Selectable.Transition.ColorTint;
            var c = btn.colors;
            c.normalColor      = new Color(0.90f, 0.90f, 0.90f, 1f);
            c.highlightedColor = Color.white;
            c.selectedColor    = new Color(0.90f, 0.90f, 0.90f, 1f);
            c.pressedColor     = new Color(0.74f, 0.74f, 0.74f, 1f);
            c.colorMultiplier  = 1f;
            c.fadeDuration     = 0.1f;
            btn.colors = c;

            // 글자는 이름표(툴팁)로 — 버튼 아래, 마우스를 올렸을 때만 보임. 끄지 않고 투명하게 둡니다
            // (RelocalizeChrome 이 GetComponentInChildren 으로 찾는데, 꺼진 건 못 찾음).
            var label = btn.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                UIFactory.Anchor(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, -40), new Vector2(150, -6));
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = 20;
                label.color = new Color(0.97f, 0.92f, 0.84f, 1f);
                label.raycastTarget = false;
                if (label.GetComponent<Outline>() == null)
                    label.gameObject.AddComponent<Outline>().effectColor = new Color(0.04f, 0.02f, 0.06f, 0.95f);
            }
            var motion = btn.GetComponent<HudIconButton>();   // ?? 는 쓰지 않음 (에디터의 가짜 null)
            if (motion == null) motion = btn.gameObject.AddComponent<HudIconButton>();
            motion.Tip = label;
        }

        static Button EnsureBarButton(Transform bar, string name, string captionKey, float left, float right)
        {
            var btn = bar.Find(name)?.GetComponent<Button>();
            if (btn == null)
            {
                btn = UIFactory.Btn(name, bar, Loc.T(captionKey), 24,
                                    new Color(0.16f, 0.17f, 0.23f, 1f), UIFactory.Accent);
                UIFactory.Anchor(btn.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                                 new Vector2(left, -22), new Vector2(right, 22));
            }
            btn.onClick.RemoveAllListeners();
            return btn;
        }

        void BuildToast()
        {
            var box = UIFactory.Box("Toast", Screen, new Color(0.08f, 0.09f, 0.12f, 0.95f));
            _toast = box.rectTransform;
            UIFactory.Anchor(_toast, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                             new Vector2(-320, -180), new Vector2(320, -96));
            box.raycastTarget = false;

            _toastLabel = UIFactory.Label("Label", _toast, "", 26, TextAnchor.MiddleCenter, UIFactory.Accent);
            _toast.gameObject.SetActive(false);
        }

        void BuildFade()
        {
            _fade = UIFactory.Box("Fade", Screen, new Color(0, 0, 0, 0));
            _fade.raycastTarget = false;
            _fade.transform.SetAsLastSibling();
        }

        // ── 동작 ──────────────────────────────────────────────────────────────

        public void SetRoomLabel(string text) { if (RoomLabel != null) RoomLabel.text = text; }

        /// <summary>언어가 바뀌었을 때, 한 번 찍고 마는 상단바 글자들을 다시 씁니다.</summary>
        public void RelocalizeChrome()
        {
            if (NotebookButton == null) return;

            var label = NotebookButton.GetComponentInChildren<Text>();
            if (label != null) label.text = Loc.T("ui.topbar.notebook");

            var mapLabel = MapButton != null ? MapButton.GetComponentInChildren<Text>() : null;
            if (mapLabel != null) mapLabel.text = Loc.T("ui.topbar.map");
            Map?.Relocalize();

            var logLabel = LogButton != null ? LogButton.GetComponentInChildren<Text>() : null;
            if (logLabel != null) logLabel.text = Loc.T("ui.topbar.log");
            Log?.Relocalize();

            var menuLabel = MenuButton != null ? MenuButton.GetComponentInChildren<Text>() : null;
            if (menuLabel != null) menuLabel.text = Loc.T("ui.topbar.menu");
            Menu?.Relocalize();
            Settings?.Relocalize();
        }

        EvidenceAlert _evidenceAlert;

        /// <summary>증거를 얻었을 때 — 그림이 노트 버튼으로 날아가고, 노트를 열 때까지 버튼이 빛남.</summary>
        public void AlertNewEvidence(string evidenceId)
        {
            if (NotebookButton == null) return;
            if (_evidenceAlert == null) _evidenceAlert = EvidenceAlert.Attach(NotebookButton, Screen);
            _evidenceAlert.Play(evidenceId);
        }

        public void ClearEvidenceAlert()
        {
            if (_evidenceAlert != null) _evidenceAlert.Clear();
        }

        public void RefreshEvidenceCount()
        {
            if (EvidenceCountLabel == null || Game.Evidence == null) return;
            if (_iconBar && EvidenceCountLabel.transform.parent != null && EvidenceCountLabel.transform.parent.name == "Badge")
            {
                // 아이콘 줄: 노트 버튼 배지에 숫자만
                EvidenceCountLabel.text = Game.Evidence.Count.ToString();
                EvidenceCountLabel.transform.parent.gameObject.SetActive(Game.Evidence.Count > 0);
                return;
            }
            EvidenceCountLabel.text = Game.Evidence.Count > 0 ? Loc.T("ui.topbar.evidence_count", Game.Evidence.Count) : "";
        }

        public void Toast(string message)
        {
            if (_toast == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        IEnumerator ToastRoutine(string message)
        {
            _toastLabel.text = message;
            _toast.gameObject.SetActive(true);
            _toast.SetAsLastSibling();
            yield return new WaitForSeconds(2.2f);
            _toast.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        public IEnumerator Fade(float from, float to, float duration)
        {
            if (_fade == null) yield break;
            _fade.transform.SetAsLastSibling();

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                _fade.color = new Color(0, 0, 0, a);
                yield return null;
            }
            _fade.color = new Color(0, 0, 0, to);
        }

        // ── 경보 연출 ([alert] 태그 — 레버를 당겨 기계가 폭주할 때, 2026-12-23) ─────────────────
        // 화면이 빨갛게 번쩍이며 맥박 치고, 가장자리는 붉게 타오르고, 가운데에 'ERROR' 가 깨지듯 깜빡입니다.
        // 대사를 막지 않습니다 (뒤에서 저절로 사라짐).

        Coroutine _alertRoutine;
        static Sprite _edgeSprite;

        public void Alert(float duration = 3.4f)
        {
            if (_alertRoutine != null) StopCoroutine(_alertRoutine);
            _alertRoutine = StartCoroutine(AlertRoutine(duration));
        }

        static Sprite EdgeSprite()
        {
            if (_edgeSprite != null) return _edgeSprite;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f;
                float a = Mathf.Clamp01((d - 0.55f) / 0.45f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            _edgeSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            return _edgeSprite;
        }

        IEnumerator AlertRoutine(float duration)
        {
            var root = UIFactory.Rect("Alert", Screen);
            UIFactory.Anchor(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.SetAsLastSibling();

            var wash = UIFactory.Box("Wash", root, new Color(1f, 0.05f, 0.05f, 0f));
            wash.raycastTarget = false;
            UIFactory.Anchor(wash.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var edge = UIFactory.Box("Edge", root, new Color(0.85f, 0f, 0.02f, 0f));
            edge.sprite = EdgeSprite();
            edge.raycastTarget = false;
            UIFactory.Anchor(edge.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 위아래 경고 띠
            var bars = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                bars[i] = UIFactory.Box(i == 0 ? "BarTop" : "BarBottom", root, new Color(0.9f, 0.08f, 0.06f, 0f));
                bars[i].raycastTarget = false;
                var a = i == 0 ? 1f : 0f;
                UIFactory.Anchor(bars[i].rectTransform, new Vector2(0, a), new Vector2(1, a),
                                 new Vector2(0, i == 0 ? -14 : 0), new Vector2(0, i == 0 ? 0 : 14));
            }

            var text = UIFactory.Label("Error", root, "! ERROR !", 120, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.90f, 0f));
            text.font = UIFactory.TitleFont;
            text.raycastTarget = false;
            UIFactory.Anchor(text.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 40), new Vector2(0, 240));
            var ol = text.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.55f, 0f, 0f, 0.9f);
            ol.effectDistance = new Vector2(4f, -4f);
            var sub = UIFactory.Label("Sub", root, "TEMPORAL OUTPUT OVERLOAD", 30, TextAnchor.MiddleCenter, new Color(1f, 0.80f, 0.78f, 0f));
            sub.raycastTarget = false;
            UIFactory.Anchor(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -10), new Vector2(0, 40));

            const float pulse = 0.42f;   // 경보음 한 번 (빠른 맥박)
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float fade = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((duration - t) / 0.6f);
                float beat = 0.5f + 0.5f * Mathf.Cos(t / pulse * Mathf.PI * 2f);      // 1 → 0 → 1
                bool glitch = Random.value < 0.12f;                                    // 가끔 확 꺼졌다 켜짐
                float flash = t < 0.12f ? 1f - t / 0.12f : 0f;                          // 처음 한 번 번쩍

                wash.color = new Color(1f, 0.05f, 0.05f, (0.10f + 0.22f * beat + 0.45f * flash) * fade);
                edge.color = new Color(0.85f, 0f, 0.02f, (0.55f + 0.40f * beat) * fade);
                foreach (var b in bars) b.color = new Color(0.95f, 0.10f, 0.06f, (0.5f + 0.5f * beat) * fade);

                float ta = (glitch ? 0.15f : 0.75f + 0.25f * beat) * fade;
                text.color = new Color(1f, 0.92f, 0.90f, ta);
                sub.color = new Color(1f, 0.80f, 0.78f, ta * 0.9f);
                // 글자가 지직거리며 옆으로 튐
                float jx = glitch ? Random.Range(-18f, 18f) : Random.Range(-2f, 2f);
                text.rectTransform.offsetMin = new Vector2(jx, 40);
                text.rectTransform.offsetMax = new Vector2(jx, 240);
                yield return null;
            }

            Destroy(root.gameObject);
            _alertRoutine = null;
        }

        /// <summary>화면 흔들기. [shake] 태그가 이걸 부릅니다.</summary>
        public IEnumerator Shake(float duration = 0.35f, float magnitude = 18f)
        {
            if (BackgroundLayer == null) yield break;

            var origin = BackgroundLayer.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float damper = 1f - Mathf.Clamp01(t / duration);
                BackgroundLayer.anchoredPosition = origin + new Vector2(
                    Random.Range(-1f, 1f) * magnitude * damper,
                    Random.Range(-1f, 1f) * magnitude * damper);
                yield return null;
            }
            BackgroundLayer.anchoredPosition = origin;
        }
    }
}
