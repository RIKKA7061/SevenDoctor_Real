using System.Collections;
using System.Collections.Generic;
using SevenDoctors.Core;
using UnityEngine;

namespace SevenDoctors.Audio
{
    /// <summary>
    /// 소리 전부를 한 군데서 냅니다. BGM / 효과음 / 목소리 세 갈래입니다.
    ///
    /// 음원은 Resources/Audio 를 먼저 보고, 없으면 코드로 만들어 씁니다.
    /// 포트레이트가 부위 PNG 없으면 합본으로 돌아가는 것과 같은 구조입니다 —
    /// 사운드 담당이 파일을 넣기 시작하면 넣은 것부터 차례로 진짜 소리로 바뀌고,
    /// 그때 이 파일은 손대지 않아도 됩니다.
    ///
    ///   Resources/Audio/Bgm/{Rooms 탭 BGM 칸}
    ///   Resources/Audio/Sfx/{[sfx:키]}
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Range(0f, 1f)] public float BgmVolume   = 0.50f;
        [Range(0f, 1f)] public float SfxVolume   = 0.55f;
        [Range(0f, 1f)] public float VoiceVolume = 0.40f;

        public float CrossfadeSeconds = 1.1f;

        // ── 플레이어가 설정 창에서 고르는 크기 (0~1) ─────────────────────────
        // 위 BgmVolume · SfxVolume 은 '소리끼리의 균형' (개발자가 맞춤), 이건 그 위에 곱하는 '플레이어 취향'.
        // PlayerPrefs 에 남아 다음 실행에도 그대로입니다. 목소리(대사 삐삐 소리)는 효과음 쪽을 따라갑니다.
        const string PrefBgm = "vol_bgm", PrefSfx = "vol_sfx";
        public static float BgmLevel { get; private set; } = 1f;
        public static float SfxLevel { get; private set; } = 1f;

        public static void SetBgmLevel(float v)
        {
            BgmLevel = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefBgm, BgmLevel);
        }

        public static void SetSfxLevel(float v)
        {
            SfxLevel = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefSfx, SfxLevel);
        }

        /// <summary>설정 창을 닫을 때 한 번 디스크에 씁니다 (막대를 끄는 동안 매번 쓰지 않게).</summary>
        public static void SaveLevels() => PlayerPrefs.Save();

        float BgmTarget => BgmVolume * BgmLevel;

        AudioSource _bgm, _sfx, _voice;
        AudioClip[] _vowels;
        Coroutine _fade;

        string _bgmKey;
        readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();

        void Awake()
        {
            BgmLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgm, 1f));
            SfxLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfx, 1f));

            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.loop = true;
            _bgm.playOnAwake = false;
            _bgm.volume = BgmTarget;

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;

            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;

            _line = gameObject.AddComponent<AudioSource>();
            _line.playOnAwake = false;

            // 모음별로 하나씩 미리 만들어 둡니다. 다섯 개뿐이라 순식간이고,
            // 말하는 도중에 만들면 그 프레임이 눈에 띄게 튑니다.
            _vowels = new AudioClip[AudioSynth.Vowels.Length];
            for (int i = 0; i < _vowels.Length; i++)
            {
                var v = AudioSynth.Vowels[i];
                _vowels[i] = AudioSynth.VoiceBlip($"voice_{v.Name}", v);
            }
        }

        void Update()
        {
            // 인스펙터에서 값을 돌려 가며 맞출 수 있게 합니다. 크로스페이드가
            // 도는 중에는 건드리지 않습니다 — 서로 볼륨을 덮어써서 뚝뚝 끊깁니다.
            if (_fade == null && _bgm != null && _bgm.isPlaying &&
                !Mathf.Approximately(_bgm.volume, BgmTarget))
                _bgm.volume = BgmTarget;
        }

        // ── BGM ───────────────────────────────────────────────────────────────

        /// <summary>같은 곡이면 아무것도 하지 않습니다 — 방을 옮길 때마다 끊기면 안 됩니다.</summary>
        public void PlayBgm(string key)
        {
            if (string.IsNullOrEmpty(key)) { StopBgm(); return; }
            if (key == _bgmKey && _bgm.isPlaying) return;

            var clip = Resolve("Bgm", key);
            if (clip == null) return;

            _bgmKey = key;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(CrossfadeTo(clip));
        }

        public void StopBgm()
        {
            _bgmKey = null;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(CrossfadeTo(null));
        }

        IEnumerator CrossfadeTo(AudioClip next)
        {
            float from = _bgm.volume;

            if (_bgm.isPlaying)
            {
                for (float t = 0f; t < CrossfadeSeconds * 0.5f; t += Time.unscaledDeltaTime)
                {
                    _bgm.volume = Mathf.Lerp(from, 0f, t / (CrossfadeSeconds * 0.5f));
                    yield return null;
                }
                _bgm.Stop();
            }

            _bgm.volume = 0f;
            if (next == null) { _fade = null; yield break; }

            _bgm.clip = next;
            _bgm.Play();

            for (float t = 0f; t < CrossfadeSeconds * 0.5f; t += Time.unscaledDeltaTime)
            {
                _bgm.volume = Mathf.Lerp(0f, BgmTarget, t / (CrossfadeSeconds * 0.5f));
                yield return null;
            }
            _bgm.volume = BgmTarget;
            _fade = null;
        }

        // ── 효과음 ────────────────────────────────────────────────────────────

        public void PlaySfx(string key)
        {
            var clip = Resolve("Sfx", key);
            if (clip == null) return;

            _sfx.pitch = Random.Range(0.96f, 1.04f);   // 같은 소리가 반복돼도 덜 기계적입니다
            _sfx.PlayOneShot(clip, SfxVolume * SfxLevel);
        }

        // ── 목소리 ────────────────────────────────────────────────────────────

        /// <summary>
        /// 글자 하나가 찍힐 때 나는 소리. 인물마다 기본 높이가 다르고,
        /// 글자마다 조금씩 흔들립니다.
        ///
        /// 인물 높이를 ID 해시로 뽑는 건, 시트에 인물이 늘어도 아무 설정 없이
        /// 저마다 다른 목소리를 갖게 하려는 것입니다.
        /// </summary>
        public void PlayVoice(char c, string speakerId)
        {
            // 2026-12-23: 목소리(TTS) 대신 가벼운 '틱' 타자 소리 — Resources/Audio/Sfx/ui_text
            // (Kenney Interface Sounds click_002, CC0). 인물마다 높이만 살짝 다르게. 파일이 없으면 예전 모음 소리.
            if (_textTick == null) _textTick = Resources.Load<AudioClip>("Audio/Sfx/" + TextTickKey);
            if (_textTick != null)
            {
                float p = 0.94f + (SpeakerPitch(speakerId) - 0.88f) / 0.42f * 0.16f;   // 0.94 ~ 1.10
                _voice.pitch = p * (1f + ((c % 3) - 1) * 0.02f);
                _voice.PlayOneShot(_textTick, TextTickVolume * SfxLevel);
                return;
            }
            if (_vowels == null || _vowels.Length == 0) return;

            // 글자마다 다른 모음을 고릅니다. 같은 모음만 이어지면 말이 아니라
            // 신호음처럼 들립니다.
            var clip = _vowels[Mathf.Abs(c) % _vowels.Length];
            if (clip == null) return;

            float basePitch = SpeakerPitch(speakerId);
            float wobble = 1f + ((c % 5) - 2) * 0.035f;   // 글자에 따라 ±7% 남짓

            _voice.pitch = Mathf.Clamp(basePitch * wobble, 0.6f, 2.2f);
            _voice.PlayOneShot(clip, VoiceVolume * SfxLevel);
        }

        /// <summary>
        /// 인물마다 목소리 높이를 다르게. ID 해시에서 뽑는 건, 시트에 인물이
        /// 늘어도 아무 설정 없이 저마다 다른 목소리를 갖게 하려는 것입니다.
        ///
        /// 폭을 넓게 잡으면 포먼트까지 같이 밀려서 사람이 아니라 다람쥐가 됩니다.
        /// 모음이 이미 사람 소리를 만들어 주므로 높이는 좁게만 흔듭니다.
        /// </summary>
        static float SpeakerPitch(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId)) return 1f;

            int h = 0;
            foreach (char ch in speakerId) h = h * 31 + ch;
            h = Mathf.Abs(h);

            return 0.88f + (h % 100) / 100f * 0.42f;   // 0.88 ~ 1.30
        }

        /// <summary>말소리가 이어지는 도중에 화면이 닫히면 남은 소리를 끊습니다.</summary>
        public const string TextTickKey = "ui_text";
        [Range(0f, 1f)] public float TextTickVolume = 0.30f;
        AudioClip _textTick;

        public void StopVoice()
        {
            if (_voice != null) _voice.Stop();
        }

        // ── 대사 음성 (성우 · TTS) ────────────────────────────────────────────
        //
        // Resources/Audio/Voice/<dialogue_id>_<line_no> (예: dlg_prologue_01_1) 가 있으면 그 줄에서 틉니다.
        // 없으면 false — 그 줄은 예전처럼 글자마다 '삑삑' 말소리. 한국어 음성뿐이라 영어로 볼 때는 틀지 않습니다.
        // 파일은 ArtSource/voice/typecast_import.py 가 Typecast 에서 받은 파일 이름을 바꿔 넣어 줍니다.

        [Range(0f, 1.5f)] public float LineVolume = 1.0f;
        AudioSource _line;

        public bool LinePlaying => _line != null && _line.isPlaying;

        public bool PlayLine(string key)
        {
            if (_line == null || Loc.IsEnglish) return false;
            var clip = Resources.Load<AudioClip>("Audio/Voice/" + key);
            if (clip == null) return false;
            _line.Stop();
            _line.clip = clip;
            _line.volume = Mathf.Clamp01(LineVolume * SfxLevel);
            _line.Play();
            return true;
        }

        public void StopLine()
        {
            if (_line != null) _line.Stop();
        }

        /// <summary>메뉴 · 기록을 여는 동안 대사 음성을 잠깐 멈추고, 닫으면 이어서.</summary>
        public void PauseLine(bool paused)
        {
            if (_line == null || _line.clip == null) return;
            if (paused) _line.Pause(); else _line.UnPause();
        }

        // ── 음원 찾기 ─────────────────────────────────────────────────────────

        AudioClip Resolve(string folder, string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            string cacheKey = folder + "/" + key;
            if (_cache.TryGetValue(cacheKey, out var cached)) return cached;

            // 1) 진짜 음원이 들어와 있으면 그걸 씁니다.
            var clip = Resources.Load<AudioClip>($"Audio/{cacheKey}");

            // 2) 없으면 만들어 씁니다. 만들 줄 모르는 키는 조용히 넘어갑니다.
            if (clip == null) clip = Synthesize(folder, key);

            _cache[cacheKey] = clip;
            if (clip == null) Debug.Log($"[Audio] '{cacheKey}' 는 음원도 없고 만들 줄도 모릅니다. 건너뜁니다.");
            return clip;
        }

        static AudioClip Synthesize(string folder, string key)
        {
            if (folder == "Bgm")
            {
                switch (key)
                {
                    // 연구실 — 좁은 화음에 높은 배음. 깨끗하지만 불안합니다.
                    case "bgm_lab":
                        return AudioSynth.Pad(key, 98f, new[] { 1f, 1.5f, 2.25f, 3f }, 8f, 0.8f);

                    // 저택 — 단3도를 넣어 가라앉힙니다.
                    case "bgm_mansion":
                        return AudioSynth.Pad(key, 73.4f, new[] { 1f, 1.2f, 1.5f, 2f }, 8f, 0.35f);

                    // 진실 — 더 낮고, 반음이 부딪히게 둡니다.
                    case "bgm_truth":
                        return AudioSynth.Pad(key, 55f, new[] { 1f, 1.06f, 1.5f, 2.4f }, 8f, 0.25f);
                }
                return null;
            }

            if (folder == "Sfx")
            {
                switch (key)
                {
                    case "lever":  return AudioSynth.Sweep(key, 420f, 70f, 0.32f, 11f, 0.35f);
                    case "alarm":  return AudioSynth.Alarm(key, 880f, 660f, 0.17f, 6);
                    case "step":   return AudioSynth.Noise(key, 0.16f, 26f, 0.06f, 11);
                    case "unlock": return AudioSynth.Sweep(key, 180f, 1400f, 0.18f, 18f, 0.15f);
                }
                return null;
            }

            return null;
        }
    }
}
