"""Typecast 에 붙여 넣을 인물별 대본 뽑기.

  python -I ArtSource/voice/typecast_export.py

결과 (ArtSource/voice/scripts/):
  <인물>.txt        Typecast 에 그대로 붙여 넣는 대본 — 한 줄 = 한 문단 = 한 음성 파일
  manifest.csv      순서 · 게임 키(dialogue_id_line_no) · 인물 · 표정(감정 힌트) · 대사
  narration.txt     화자 없는 지문 (선택 — 내레이터 목소리를 쓸 때만)

규칙
  - 대사 안의 [태그] 는 지웁니다. '…' 처럼 글자 없이 문장부호만 있는 줄은 뺍니다 (읽을 게 없음).
  - 대본 파일의 줄 순서 = Typecast 문장 순서 = 받은 파일 번호. typecast_import.py 가 이 순서로 이름을 붙입니다.
    그래서 Typecast 에서 문장을 지우거나 순서를 바꾸면 안 됩니다 (고치고 싶으면 CSV 를 고치고 다시 뽑기).
"""
import csv, os, re
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..")
DATA = os.path.join(ROOT, "Assets", "_Project", "Resources", "Data")
OUT = os.path.join(HERE, "scripts")

TAG = re.compile(r"\[[^\]]*\]")
SPEAKABLE = re.compile(r"[0-9A-Za-z\uAC00-\uD7A3]")


def clean(text):
    t = TAG.sub("", text or "").strip()
    t = t.replace("\\n", " ").replace("\n", " ")
    t = re.sub(r"\s+", " ", t)
    return t


def main():
    os.makedirs(OUT, exist_ok=True)
    names = {}
    with open(os.path.join(DATA, "Characters.csv"), encoding="utf-8-sig") as f:
        for r in csv.DictReader(f):
            names[r["character_id"]] = (r["표시명"], r.get("감정속성", ""))

    by_speaker = defaultdict(list)
    with open(os.path.join(DATA, "Dialogues.csv"), encoding="utf-8-sig") as f:
        for r in csv.DictReader(f):
            text = clean(r["대사"])
            if not SPEAKABLE.search(text):
                continue
            spk = r["speaker_id"].strip() or "narration"
            by_speaker[spk].append((f'{r["dialogue_id"]}_{r["line_no"]}', r["표정"].strip(), text))

    rows = []
    for spk, lines in by_speaker.items():
        fname = "narration" if spk == "narration" else spk.replace("chr_", "")
        with open(os.path.join(OUT, fname + ".txt"), "w", encoding="utf-8", newline="\r\n") as f:
            for _, _, text in lines:
                f.write(text + "\n")
        for i, (key, face, text) in enumerate(lines, 1):
            rows.append([fname, i, key, face, text])
        disp, mood = names.get(spk, ("내레이션", ""))
        print(f"  {fname:10s} {disp:6s} ({mood or '-'}): {len(lines)}줄")

    with open(os.path.join(OUT, "manifest.csv"), "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f)
        w.writerow(["file", "order", "key", "face", "text"])
        w.writerows(rows)
    print("ok →", os.path.normpath(OUT))


if __name__ == "__main__":
    main()
