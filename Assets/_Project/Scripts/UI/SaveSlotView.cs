using System;
using System.Collections;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 파일 선택 창 — 시작 화면의 '게임 시작' 이 엽니다. 파일 자리 셋(SaveSystem.SlotCount).
    ///
    ///   ┌ 파일 1 ─────────────────── [삭제] ┐   저장된 자리: 저장 시각 · 장소, 누르면 이어 하기
    ///   ┌ 파일 2 ───────────────────────────┐   빈 자리: '새 파일 만들기', 누르면 새 게임
    ///   ┌ 파일 3 ───────────────────────────┐
    ///              [ 닫기 ]
    ///
    /// 칸은 두 번 눌러야 들어갑니다:
    ///   빈 칸   첫 클릭 = 새 파일 만들기 (맑은 오르골 소리 ui_newfile, 글자가 '한 번 더 누르면 시작')
    ///   저장 칸 첫 클릭 = 고르기 (글자가 '한 번 더 누르면 이어 하기')
    ///   같은 칸 두 번째 클릭 = 웅장한 시작 소리(ui_gamestart)와 함께 화면이 어두워지며 게임에 들어감
    /// 다른 칸을 누르면 고른 칸이 그쪽으로 옮겨 갑니다.
    ///
    /// 삭제: 아래 [닫기] 옆 [삭제하기] → 삭제할 파일을 누름 → '파일 N 삭제하겠습니까?' [네] [아니오].
    /// 삭제 고르는 중에는 [삭제하기] 가 [취소] 로 바뀝니다. Esc 는 확인 창 → 삭제 모드 → 창 순서로 닫습니다(Back).
    /// </summary>
    public class SaveSlotView
    {
        public const string SfxNewFile = "ui_newfile";
        public const string SfxGameStart = "ui_gamestart";

        public RectTransform Root { get; private set; }
        public bool IsVisible => Root != null && Root.gameObject.activeSelf;

        /// <summary>칸을 골랐을 때 (슬롯 번호, 새 게임인지). 어두워지는 연출이 끝난 뒤에 불립니다.</summary>
        public event Action<int, bool> Picked;

        Text _title, _close;
        readonly Button[] _rows = new Button[SaveSystem.SlotCount];
        readonly Text[] _names = new Text[SaveSystem.SlotCount];
        readonly Text[] _notes = new Text[SaveSystem.SlotCount];
        Text _deleteLabel, _askText, _askNote, _yes, _no;
        RectTransform _ask;
        bool _deleteMode;
        int _askSlot = -1;
        int _armedSlot = -1;   // 한 번 누른 칸 (두 번째 클릭에 들어감)
        bool _busy;
        Image _fade;
        MonoBehaviour _runner;

        SaveSlotView() { }

        public static SaveSlotView Create(RectTransform parent, MonoBehaviour runner)
        {
            var v = new SaveSlotView { Root = UIFactory.Rect("SaveSlots", parent), _runner = runner };

            var scrim = UIFactory.Btn("Scrim", v.Root, string.Empty, 1, UIFactory.Scrim, UIFactory.Ink);
            UIFactory.Anchor(scrim.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var blank = scrim.GetComponentInChildren<Text>();
            if (blank != null) blank.gameObject.SetActive(false);
            scrim.transition = Selectable.Transition.None;
            scrim.onClick.AddListener(() => { if (!v._busy) v.Hide(); });
            scrim.gameObject.AddComponent<NoClickSound>();

            var panel = PopupStyle.Panel(v.Root, "popup_frame").transform;
            v._title = PopupStyle.Label(panel, "Title", 150, 108, 510, 190, 46, TextAnchor.MiddleCenter, PopupStyle.Title);
            v._title.font = UIFactory.TitleFont;

            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slot = i + 1;
                float top = 226 + i * 138;
                var row = PopupStyle.MenuButton(panel, "Slot" + slot, false, 124, () => v.OnRow(slot), out var label);
                PopupStyle.Place(row.GetComponent<RectTransform>(), 70, top, 590, top + 124);
                if (label != null) label.gameObject.SetActive(false);   // 두 줄 글자를 따로 답니다
                v._rows[i] = row;
                row.gameObject.AddComponent<NoClickSound>().AllowHover = true;   // 칸 소리는 여기서 직접 (새 파일 · 시작 소리와 겹치지 않게)

                v._names[i] = UIFactory.Label("Name", row.transform, "", 30, TextAnchor.LowerLeft, PopupStyle.Title);
                v._names[i].font = UIFactory.TitleFont;
                UIFactory.Anchor(v._names[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(44, 62), new Vector2(-120, -14));
                v._notes[i] = UIFactory.Label("Note", row.transform, "", 21, TextAnchor.UpperLeft, PopupStyle.Dim);
                UIFactory.Anchor(v._notes[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(44, 14), new Vector2(-40, -66));
            }

            var close = PopupStyle.MenuButton(panel, "Close", false, 70, () => { if (!v._busy) v.Hide(); }, out v._close);
            PopupStyle.Place(close.GetComponent<RectTransform>(), 80, 672, 320, 742);

            // [삭제하기] — 누르면 삭제할 파일 고르기 (다시 누르면 취소)
            var del = PopupStyle.MenuButton(panel, "Delete", false, 70, v.ToggleDeleteMode, out v._deleteLabel);
            PopupStyle.Place(del.GetComponent<RectTransform>(), 340, 672, 580, 742);
            if (v._deleteLabel != null) v._deleteLabel.color = PopupStyle.Danger;
            var icSprite = PopupStyle.Load("popup_ic_close");
            if (icSprite != null)
            {
                var ic = UIFactory.Box("Icon", close.transform, Color.white);
                ic.sprite = icSprite;
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                UIFactory.Anchor(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, -14), new Vector2(62, 14));
            }

            // 삭제 확인 — 창 전체를 어둡게 덮고 가운데에 묻기
            v._ask = UIFactory.Rect("Ask", panel);
            UIFactory.Anchor(v._ask, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = UIFactory.Box("Dim", v._ask, new Color(0.04f, 0.02f, 0.06f, 0.82f));
            UIFactory.Anchor(dim.rectTransform, Vector2.zero, Vector2.one, new Vector2(30, 40), new Vector2(-30, -40));
            dim.raycastTarget = true;   // 뒤의 칸을 못 누르게
            v._askText = PopupStyle.Label(v._ask, "Question", 70, 300, 590, 420, 34, TextAnchor.MiddleCenter, PopupStyle.Title);
            v._askText.font = UIFactory.TitleFont;
            v._askText.lineSpacing = 1.15f;
            v._askNote = PopupStyle.Label(v._ask, "Note", 70, 424, 590, 462, 20, TextAnchor.MiddleCenter, PopupStyle.Dim);
            var yes = PopupStyle.MenuButton(v._ask, "Yes", true, 70, v.ConfirmDelete, out v._yes);
            PopupStyle.Place(yes.GetComponent<RectTransform>(), 110, 500, 320, 570);
            if (v._yes != null) v._yes.color = PopupStyle.Danger;
            var no = PopupStyle.MenuButton(v._ask, "No", false, 70, v.CancelAsk, out v._no);
            PopupStyle.Place(no.GetComponent<RectTransform>(), 340, 500, 550, 570);
            v._ask.gameObject.SetActive(false);

            // 게임에 들어갈 때 화면을 덮는 어둠 (맨 위, 평소엔 안 보이고 클릭도 안 막음)
            v._fade = UIFactory.Box("Fade", v.Root, new Color(0f, 0f, 0f, 0f));
            UIFactory.Anchor(v._fade.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            v._fade.raycastTarget = false;

            v.Root.gameObject.SetActive(false);
            return v;
        }

        public void Show()
        {
            if (Root == null) return;
            _busy = false;
            _armedSlot = -1;
            _deleteMode = false;
            CancelAsk();
            _fade.color = new Color(0f, 0f, 0f, 0f);
            _fade.raycastTarget = false;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Refresh();
        }

        public void Hide()
        {
            if (Root != null) Root.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (_title == null) return;
            _title.text = Loc.T(_deleteMode ? "ui.slot.delete_title" : "ui.slot.title");
            _close.text = Loc.T("ui.credits.close");
            if (_deleteLabel != null) _deleteLabel.text = Loc.T(_deleteMode ? "ui.slot.cancel" : "ui.slot.delete");
            if (_yes != null) _yes.text = Loc.T("ui.slot.yes");
            if (_no != null) _no.text = Loc.T("ui.slot.no");
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slot = i + 1;
                var data = SaveSystem.PeekSlot(slot);
                _names[i].text = string.Format(Loc.T("ui.slot.file"), slot);
                bool armed = _armedSlot == slot;
                if (armed)
                    _notes[i].text = Loc.T(data == null ? "ui.slot.created" : "ui.slot.press_continue");
                else
                    _notes[i].text = data == null ? Loc.T("ui.slot.empty") : Note(data);
                _notes[i].color = armed ? PopupStyle.Title : data == null ? PopupStyle.Cream : PopupStyle.Dim;
                // 삭제 고르는 중: 저장된 칸만 누를 수 있고 이름이 붉게, 빈 칸은 흐리게
                _rows[i].interactable = !_deleteMode || data != null;
                _names[i].color = _deleteMode && data != null ? PopupStyle.Danger : PopupStyle.Title;
                var cg = _rows[i].GetComponent<CanvasGroup>();
                if (cg == null) cg = _rows[i].gameObject.AddComponent<CanvasGroup>();
                cg.alpha = _deleteMode && data == null ? 0.4f : 1f;
            }
        }

        static string Note(SaveData save)
        {
            if (!save.Resumes) return SaveSystem.Describe(save);
            string when = save.savedAt != null && save.savedAt.Length >= 16 ? save.savedAt.Substring(5) : save.savedAt;
            return $"{when} · {Loc.T("ui.title.at_branch")}";
        }

        void OnRow(int slot)
        {
            if (_busy) return;
            bool isNew = SaveSystem.PeekSlot(slot) == null;
            if (_deleteMode)
            {
                if (isNew) return;
                Game.Audio?.PlaySfx(UIClickSound.Key);
                Ask(slot);
                return;
            }
            if (_armedSlot != slot)
            {
                // 첫 클릭: 고르기만. 빈 칸이면 '새 파일' 소리, 저장 칸이면 보통 클릭 소리
                _armedSlot = slot;
                Game.Audio?.PlaySfx(isNew ? SfxNewFile : UIClickSound.Key);
                Refresh();
                return;
            }
            _busy = true;
            _runner.StartCoroutine(Begin(slot, isNew));
        }

        void ToggleDeleteMode()
        {
            if (_busy) return;
            _armedSlot = -1;
            _deleteMode = !_deleteMode;
            CancelAsk();
            Refresh();
        }

        void Ask(int slot)
        {
            _askSlot = slot;
            _askText.text = string.Format(Loc.T("ui.slot.delete_ask"), slot).Replace("\\n", "\n");   // CSV 의 \n 을 줄바꿈으로
            _askNote.text = Loc.T("ui.slot.delete_note");
            _ask.gameObject.SetActive(true);
            _ask.SetAsLastSibling();
        }

        void CancelAsk()
        {
            _askSlot = -1;
            if (_ask != null) _ask.gameObject.SetActive(false);
        }

        void ConfirmDelete()
        {
            if (_askSlot > 0) SaveSystem.DeleteSlot(_askSlot);
            CancelAsk();
            _deleteMode = false;
            Refresh();
            Game.UI?.Title?.Refresh();   // 시작 화면 '이어 하기' 도 다시
        }

        /// <summary>Esc: 확인 창 → 삭제 모드 → (false 를 돌려주면 부르는 쪽이 창을 닫음).</summary>
        public bool Back()
        {
            if (_busy) return true;
            if (_askSlot > 0) { CancelAsk(); return true; }
            if (_deleteMode) { _deleteMode = false; Refresh(); return true; }
            return false;
        }

        /// <summary>두 번째 클릭: 시작 소리 + 화면이 어두워짐 → Picked.</summary>
        IEnumerator Begin(int slot, bool isNew)
        {
            Game.Audio?.PlaySfx(SfxGameStart);
            _fade.raycastTarget = true;
            const float fadeTime = 1.1f;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / fadeTime);
                _fade.color = new Color(0f, 0f, 0f, k * k * (3f - 2f * k));
                yield return null;
            }
            _fade.color = Color.black;
            Picked?.Invoke(slot, isNew);
        }
    }
}
