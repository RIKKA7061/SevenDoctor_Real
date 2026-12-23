"""Typecast 에서 받은 음성을 게임에 넣기.

  python -I ArtSource/voice/typecast_import.py <대본이름> <받은 zip 또는 폴더>
  예) python -I ArtSource/voice/typecast_import.py doctor "C:/Users/me/Downloads/크로나.zip"

Typecast 에서 '문장별로 나눠서' 받은 파일들을 이름 순서(앞의 번호)대로 정렬해
manifest.csv 의 같은 대본 순서에 맞춰 이름을 붙입니다:
  Assets/_Project/Resources/Audio/Voice/<dialogue_id>_<line_no>.ogg
앞뒤 무음을 자르고 크기를 고르게 맞춥니다 (-18 LUFS 근처).

받은 파일 수가 대본 줄 수와 다르면 아무것도 바꾸지 않고 멈춥니다 — Typecast 에서 문장이 합쳐지거나
나뉘었다는 뜻이라, 목록을 보여 줍니다. --dry 를 붙이면 짝만 보여 주고 파일은 안 만듭니다.
"""
import csv, os, re, shutil, subprocess, sys, tempfile, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..")
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "Audio", "Voice")
MANIFEST = os.path.join(HERE, "scripts", "manifest.csv")
FF = "C:/Users/hdgeh/AppData/Local/Microsoft/WinGet/Packages/Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe/ffmpeg-9.0.2-full_build/bin/ffmpeg.exe"
AUDIO = (".wav", ".mp3", ".ogg", ".m4a", ".flac")


def natural(name):
    return [int(t) if t.isdigit() else t.lower() for t in re.split(r"(\d+)", name)]


def collect(src, tmp):
    if zipfile.is_zipfile(src):
        with zipfile.ZipFile(src) as z:
            for info in z.infolist():
                n = info.filename
                # zip 안의 경로가 밖으로 나가지 않게 이름만 씀
                base = os.path.basename(n)
                if base and base.lower().endswith(AUDIO):
                    with z.open(info) as r, open(os.path.join(tmp, base), "wb") as w:
                        shutil.copyfileobj(r, w)
        src = tmp
    files = []
    for dp, _, fs in os.walk(src):
        files += [os.path.join(dp, f) for f in fs if f.lower().endswith(AUDIO)]
    return sorted(files, key=lambda p: natural(os.path.basename(p)))


def main():
    try:
        sys.stdout.reconfigure(errors="replace")   # 대사의 — 같은 글자를 못 찍는 콘솔에서도 멈추지 않게
    except Exception:
        pass
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dry = "--dry" in sys.argv
    if len(args) != 2:
        print(__doc__); sys.exit(1)
    script, src = args
    with open(MANIFEST, encoding="utf-8-sig") as f:
        lines = [r for r in csv.DictReader(f) if r["file"] == script]
    lines.sort(key=lambda r: int(r["order"]))
    if not lines:
        print(f"manifest.csv 에 '{script}' 대본이 없습니다."); sys.exit(1)

    with tempfile.TemporaryDirectory() as tmp:
        files = collect(src, tmp)
        print(f"대본 {len(lines)}줄 / 받은 파일 {len(files)}개")
        for i in range(max(len(lines), len(files))):
            a = os.path.basename(files[i]) if i < len(files) else "(없음)"
            b = lines[i]["text"] if i < len(lines) else "(없음)"
            k = lines[i]["key"] if i < len(lines) else ""
            print(f"  {i + 1:3d}  {a[:38]:38s} → {k:24s} {b[:30]}")
        if len(files) != len(lines):
            print("\n수가 맞지 않아 멈춥니다. Typecast 에서 문장이 합쳐졌거나 나뉘었는지 확인하세요."); sys.exit(2)
        if dry:
            print("\n--dry: 파일은 만들지 않았습니다."); return

        os.makedirs(OUT, exist_ok=True)
        for path, r in zip(files, lines):
            dst = os.path.join(OUT, r["key"] + ".ogg")
            subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", path, "-af",
                            "silenceremove=start_periods=1:start_threshold=-50dB,areverse,"
                            "silenceremove=start_periods=1:start_threshold=-50dB,areverse,"
                            "loudnorm=I=-18:TP=-2:LRA=11,apad=pad_dur=0.08",
                            "-ar", "44100", "-ac", "1", "-c:a", "libvorbis", "-q:a", "5", dst], check=True)
        print(f"\nok - {len(lines)}개 → {os.path.normpath(OUT)}")


if __name__ == "__main__":
    main()
