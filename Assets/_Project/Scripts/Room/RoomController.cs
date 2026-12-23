using System;
using System.Collections.Generic;
using SevenDoctors.Core;
using SevenDoctors.Data;
using SevenDoctors.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.Room
{
    /// <summary>
    /// 방 전환과 핫스팟 배치를 담당합니다.
    ///
    /// 씬은 늘리지 않습니다 — 방 8개를 각각 씬으로 만들면 상태 관리가 지옥이 되고,
    /// 씬 로드마다 매니저를 다시 찾아야 합니다. 배경과 핫스팟만 갈아끼웁니다.
    ///
    /// 핫스팟 좌표는 시트의 x/y/w/h(정규화 0~1, 왼쪽 위 기준)를 씁니다. 좌표가 있으면 화면 속
    /// 물건을 직접 누르고(HotspotView), '이미지' 칸에 적은 소품·인물 그림을 그 자리에 세웁니다.
    /// 비어 있으면 화면 하단에 버튼 목록으로 자동 배치합니다 —
    /// 배경 아트가 아직 없어도 기획자가 동선을 바로 확인할 수 있게 하기 위해서입니다.
    /// </summary>
    public class RoomController : MonoBehaviour
    {
        public string CurrentRoomId { get; private set; }

        /// <summary>
        /// 켜면 해금 플래그를 안 보고 어느 방이든 들어갑니다. 개발자 방 이동 키(DevPuzzleMenu)만 켭니다.
        /// 플래그를 건드리지 않고 잠금만 풀기 때문에 진행 상황은 그대로입니다.
        /// </summary>
        public bool IgnoreLocks { get; set; }

        /// <summary>
        /// 핫스팟을 누를 때마다 울립니다. 도우미 로봇이 '뭔가 누르긴 하는데
        /// 이야기가 안 나아간다' 를 판단하는 근거입니다.
        /// </summary>
        public event Action<HotspotRow> Interacted;

        readonly HashSet<string> _consumed = new HashSet<string>();
        RoomLights _lights;

        static readonly Color[] PlaceholderTints =
        {
            new Color(0.16f, 0.17f, 0.22f), new Color(0.19f, 0.16f, 0.20f),
            new Color(0.14f, 0.19f, 0.21f), new Color(0.21f, 0.18f, 0.15f),
            new Color(0.17f, 0.15f, 0.23f), new Color(0.15f, 0.21f, 0.18f),
            new Color(0.22f, 0.16f, 0.16f), new Color(0.12f, 0.13f, 0.20f),
        };

        /// <summary>
        /// 방에 들어갑니다. keepState 는 대사 도중에 장면만 바꿀 때([room:] 태그) 씁니다 —
        /// 탐색 상태로 돌려 버리면 대사가 흐르는 중에 핫스팟이 눌립니다.
        /// </summary>
        public void Enter(string roomId, bool keepState = false)
        {
            if (Game.Db == null) return;

            if (!Game.Db.Rooms.TryGetValue(roomId, out var room))
            {
                Debug.LogError($"[Room] '{roomId}' 방을 찾을 수 없습니다.");
                return;
            }

            if (!IgnoreLocks && !Game.Flags.Check(room.RequiredFlag))
            {
                Game.UI.Toast(Loc.T("ui.room.locked"));
                return;
            }

            bool changed = CurrentRoomId != roomId;
            CurrentRoomId = roomId;

            // 같은 곡이면 AudioManager 가 알아서 넘깁니다 — 방을 옮길 때마다 끊기지 않습니다.
            Game.Audio?.PlayBgm(room.Bgm);

            ApplyBackground(room);

            // 배경 위의 빛(전구·크리스탈·테두리 조명) — Resources/Data/RoomLights.csv 에 적힌 방만
            if (_lights == null) _lights = gameObject.AddComponent<RoomLights>();
            _lights.Show(roomId);

            Game.UI.SetRoomLabel(room.DisplayName);
            // 다른 방으로 옮겼으면 방 이름이 가운데에 크게 써졌다가 왼쪽 위로 (Tuning.csv room_title.*)
            if (changed) SevenDoctors.UI.RoomTitleFx.Play(room.DisplayName);
            RebuildHotspots();

            if (!keepState)
            {
                Game.State = GameState.Exploring;
                SaveSystem.NoteSafePoint();   // 지도로 옮겨 다니기만 해도 종료 시 그 방에서 이어집니다
            }
            Debug.Log($"[Room] 입장: {room.DisplayName} ({roomId})");
        }

        void ApplyBackground(RoomRow room)
        {
            // Resources/Art/Backgrounds/{배경키}.png 가 있으면 그걸 깔고,
            // 없으면 방마다 다른 단색 플레이스홀더를 깝니다. 아트가 늦어도 게임은 돌아갑니다.
            var sprite = Resources.Load<Sprite>($"Art/Backgrounds/{room.BackgroundKey}");
            if (sprite != null)
            {
                Game.UI.BackgroundImage.sprite = sprite;
                Game.UI.BackgroundImage.color = Color.white;
                Game.UI.BackgroundImage.type = Image.Type.Simple;
                // 화면을 꽉 채우는 게 우선이라 비율은 고정하지 않습니다.
                // (레터박스가 생기면 그 틈으로 UI 바탕이 비쳐서 더 나쁩니다)
                Game.UI.BackgroundImage.preserveAspect = false;
            }
            else
            {
                Game.UI.BackgroundImage.sprite = null;
                Game.UI.BackgroundImage.color = TintFor(room.Id);
            }
        }

        static Color TintFor(string roomId)
        {
            int hash = 0;
            foreach (char c in roomId) hash = hash * 31 + c;
            return PlaceholderTints[Mathf.Abs(hash) % PlaceholderTints.Length];
        }

        /// <summary>플래그가 바뀌면 다시 불러야 하는 함수. 새로 열린 핫스팟이 반영됩니다.</summary>
        public void RebuildHotspots()
        {
            var layer = Game.UI.HotspotLayer;
            UIFactory.Clear(layer);

            // 사소한 것 설명을 먼저 깝니다 — 나중에 만든 핫스팟이 위에 와서 클릭을 먼저 받습니다.
            foreach (var d in Game.Db.GetDetails(CurrentRoomId))
                if (Game.Flags.Check(d.RequiredFlag)) CreateDetailArea(d);

            var visible = new List<HotspotRow>();
            foreach (var h in Game.Db.GetHotspots(CurrentRoomId))
            {
                if (!Game.Flags.Check(h.RequiredFlag)) continue;
                if (h.Once && _consumed.Contains(h.Id)) continue;
                visible.Add(h);
            }

            // 자동 배치가 필요한 것만 따로 셈 (좌표가 있는 건 그 자리에 그대로 둡니다)
            int autoIndex = 0, autoTotal = 0;
            foreach (var h in visible) if (!h.HasRect) autoTotal++;

            foreach (var h in visible)
            {
                var button = CreateHotspotButton(h, ref autoIndex, autoTotal);
                var captured = h;
                button.onClick.AddListener(() => OnHotspotClicked(captured));
            }

            BuildNav(layer);
        }

        // ── 옆방 바로가기 (2026-12-23) ─────────────────────────────────────────
        // 지도를 펴지 않아도 이어진 방으로 갈 수 있게, 왼쪽에 '▶ 방 이름' 버튼을 세웁니다.
        // 이어진 방: 같은 층에서 칸이 맞닿은 방, 위 · 아래층의 계단 칸(4번 칸)끼리, 지도연결에 적힌 방.
        // 아직 열리지 않은 방은 안 보입니다. 대사 중에는 흐리게.

        const int StairColumn = 4;

        IEnumerable<RoomRow> Neighbors(RoomRow here)
        {
            foreach (var r in Game.Db.Rooms.Values)
            {
                if (r.Id == here.Id || !r.OnMap || !Game.Flags.Check(r.RequiredFlag)) continue;
                bool linked = r.MapLink == here.Id || here.MapLink == r.Id;
                bool sameFloor = r.MapFloor == here.MapFloor &&
                                 (r.MapColumn + r.MapSpan == here.MapColumn || here.MapColumn + here.MapSpan == r.MapColumn);
                bool stairs = Mathf.Abs(r.MapLevel - here.MapLevel) == 1 && here.MapLevel > 0 && r.MapLevel > 0 &&
                              Covers(r, StairColumn) && Covers(here, StairColumn);
                if (linked || sameFloor || stairs) yield return r;
            }
        }

        static bool Covers(RoomRow r, int col) => r.MapColumn <= col && col < r.MapColumn + r.MapSpan;

        void BuildNav(RectTransform layer)
        {
            if (!Game.Db.Rooms.TryGetValue(CurrentRoomId, out var here) || !here.OnMap) return;
            var list = new List<RoomRow>(Neighbors(here));
            if (list.Count == 0) return;
            // 위층이 위에, 아래층이 아래에 오도록
            list.Sort((a, b) => b.MapLevel != a.MapLevel ? b.MapLevel.CompareTo(a.MapLevel) : a.MapColumn.CompareTo(b.MapColumn));

            var strip = new GameObject("Nav", typeof(RectTransform), typeof(CanvasGroup), typeof(NavFade)).GetComponent<RectTransform>();
            strip.SetParent(layer, false);
            strip.anchorMin = strip.anchorMax = new Vector2(0f, 1f);
            strip.pivot = new Vector2(0f, 1f);
            strip.anchoredPosition = new Vector2(24f, -150f);
            strip.sizeDelta = new Vector2(300f, list.Count * 70f);

            var pill = SevenDoctors.UI.PopupStyle.Load("bot_btn");
            var pillHi = SevenDoctors.UI.PopupStyle.Load("bot_btn_hover");
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                string arrow = r.MapLevel > here.MapLevel ? "▲" : r.MapLevel < here.MapLevel ? "▼" : "▶";
                var b = UIFactory.Btn($"Go_{r.Id}", strip, $"{arrow}  {r.DisplayName}", 24,
                                      pill != null ? Color.white : new Color(0.11f, 0.12f, 0.17f, 0.92f),
                                      new Color(1f, 0.88f, 0.62f));
                var img = b.GetComponent<Image>();
                if (pill != null)
                {
                    img.sprite = pill; img.type = Image.Type.Simple;
                    if (pillHi != null)
                    {
                        b.transition = Selectable.Transition.SpriteSwap;
                        b.spriteState = new SpriteState { highlightedSprite = pillHi, pressedSprite = pillHi, selectedSprite = pill };
                    }
                }
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(290f, 58f);
                rt.anchoredPosition = new Vector2(0f, -i * 68f);
                var label = b.GetComponentInChildren<Text>();
                if (label != null) { label.alignment = TextAnchor.MiddleCenter; label.font = UIFactory.BoldFont; }
                b.gameObject.AddComponent<SevenDoctors.UI.NoClickSound>().AllowHover = true;   // 문소리가 대신함
                CursorHint.Attach(b.gameObject, CursorKind.Move, exploringOnly: true);
                string target = r.Id;
                b.onClick.AddListener(() => { if (Game.CanInteract) StartCoroutine(WalkThrough(target)); });
            }
        }

        /// <summary>대사 · 퍼즐 중에는 바로가기를 흐리게 (누르면 대사만 넘어감).</summary>
        class NavFade : MonoBehaviour
        {
            CanvasGroup _g;
            void Awake() => _g = GetComponent<CanvasGroup>();
            void Update()
            {
                float target = Game.CanInteract ? 1f : 0f;
                _g.alpha = Mathf.MoveTowards(_g.alpha, target, Time.unscaledDeltaTime * 4f);
                _g.blocksRaycasts = Game.CanInteract;
            }
        }

        /// <summary>
        /// 벽지·바닥·작은 소품 같은 '사소한 것' 의 클릭 영역 (Details 탭). 투명하고, 커서도 바뀌지 않습니다 —
        /// 바뀌면 화면을 훑기만 해도 다 보여서, 진짜 단서(핫스팟)가 묻힙니다. 누르면 박사가 한 줄 말합니다.
        /// 도우미 로봇의 '막혔나' 판단(Interacted)에는 넣지 않습니다 — 이야기를 진행시키는 클릭이 아니니까요.
        /// </summary>
        void CreateDetailArea(DetailRow d)
        {
            var area = UIFactory.Box($"DT_{d.Id}", Game.UI.HotspotLayer, new Color(1f, 1f, 1f, 0f));
            area.raycastTarget = true;
            var rt = area.rectTransform;
            rt.anchorMin = new Vector2(d.X, 1f - (d.Y + d.H));
            rt.anchorMax = new Vector2(d.X + d.W, 1f - d.Y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var button = area.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            area.gameObject.AddComponent<SevenDoctors.UI.NoClickSound>();   // 방 안 조사 자리는 클릭 소리 없이
            string id = d.Id;
            button.onClick.AddListener(() =>
            {
                if (!Game.CanInteract) return;
                Game.Dialogue.Play(id, RebuildHotspots);
            });
        }

        Button CreateHotspotButton(HotspotRow h, ref int autoIndex, int autoTotal)
        {
            bool placed = h.HasRect;

            // 좌표가 있으면 화면 속 물건을 직접 누르는 영역(HotspotView), 없으면 라벨이 보이는 버튼
            var button = UIFactory.Btn(
                $"HS_{h.Id}",
                Game.UI.HotspotLayer,
                placed ? string.Empty : Caption(h),
                24,
                placed ? UIFactory.Hotspot : new Color(0.11f, 0.12f, 0.17f, 0.95f),
                UIFactory.Ink);

            // 올려놓으면 커서가 '여기서 무슨 일이 일어나는지' 로 바뀝니다 (GameCursor).
            // 탐색 중에만 — 대사가 흐르는 동안에는 눌러도 아무 일이 없으니 화살표로 둡니다.
            CursorHint.Attach(button.gameObject, CursorFor(h), exploringOnly: true);

            var rt = button.GetComponent<RectTransform>();

            if (placed)
            {
                // 시트 좌표는 좌상단 기준이 직관적이므로 y를 뒤집어 유니티(좌하단 기준)에 맞춥니다.
                rt.anchorMin = new Vector2(h.X, 1f - (h.Y + h.H));
                rt.anchorMax = new Vector2(h.X + h.W, 1f - h.Y);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                // 글자도 이름표도 없습니다. 그림(없으면 깜빡이는 점)이 곧 버튼입니다.
                HotspotView.Attach(button, h);
            }
            else
            {
                const float width = 300f, height = 76f, gap = 16f;
                int columns = Mathf.Max(1, Mathf.FloorToInt(1820f / (width + gap)));
                int row = autoIndex / columns;
                int col = autoIndex % columns;
                int inRow = Mathf.Min(columns, autoTotal - row * columns);

                float totalWidth = inRow * width + (inRow - 1) * gap;
                float startX = -totalWidth * 0.5f;
                float x = startX + col * (width + gap);
                float y = 372f + row * (height + gap); // 대화창(340) 위

                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(width, height);

                autoIndex++;
            }

            return button;
        }

        static string Caption(HotspotRow h)
        {
            switch (h.Type)
            {
                case "move": return $"▶  {h.DisplayName}";
                case "talk": return $"◆  {h.DisplayName}";
                case "get":  return $"●  {h.DisplayName}";
                default:     return $"·  {h.DisplayName}";
            }
        }

        /// <summary>핫스팟 타입에 맞는 커서. 위 Caption 의 기호(▶ ◆ ● ·)와 같은 구분입니다.</summary>
        static CursorKind CursorFor(HotspotRow h)
        {
            switch (h.Type)
            {
                case "move": return CursorKind.Move;
                case "talk": return CursorKind.Talk;
                case "get":  return CursorKind.Get;
                default:     return CursorKind.Look;
            }
        }

        void OnHotspotClicked(HotspotRow h)
        {
            if (!Game.CanInteract) return;

            Interacted?.Invoke(h);

            if (h.Once) _consumed.Add(h.Id);

            if (h.Type == "move")
            {
                // 방 안의 문(좌표가 있는 이동 핫스팟)은 문소리와 짧은 암전으로 넘어갑니다
                if (h.HasRect) StartCoroutine(WalkThrough(h.Target));
                else Enter(h.Target);
                return;
            }

            if (string.IsNullOrEmpty(h.Target))
            {
                Game.UI.Toast(Loc.T("ui.room.nothing"));
                RebuildHotspots();
                return;
            }

            Game.Dialogue.Play(h.Target, RebuildHotspots);
        }

        bool _walking;
        System.Collections.IEnumerator WalkThrough(string roomId)
        {
            if (_walking) yield break;
            if (Game.Db.Rooms.TryGetValue(roomId, out var room) && !IgnoreLocks && !Game.Flags.Check(room.RequiredFlag))
            {
                Enter(roomId);   // 잠겨 있으면 안내만
                yield break;
            }
            _walking = true;
            Game.Audio?.PlaySfx("door");
            yield return Game.UI.Fade(0f, 1f, 0.35f);
            Enter(roomId);
            yield return new WaitForSecondsRealtime(0.15f);
            yield return Game.UI.Fade(1f, 0f, 0.5f);
            _walking = false;
        }

        public void RestoreConsumed(IEnumerable<string> ids)
        {
            _consumed.Clear();
            if (ids == null) return;
            foreach (var id in ids) _consumed.Add(id);
        }

        public IEnumerable<string> ConsumedHotspots => _consumed;
    }
}
