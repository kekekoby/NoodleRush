using UnityEngine;

namespace NoodleRush
{
    public enum Sfx { Click, Start, Success, Close, Miss, Wrong, ShiftClear, GameOver }

    /// <summary>
    /// Persistent audio singleton. Sound effects are generated procedurally so the project works with
    /// no audio files. Background music loads Resources/Music/bgm if present, otherwise a generated tune plays.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SampleRate = 22050;

        private static AudioManager instance;
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private AudioClip[] sfxClips;
        private AudioClip musicClip;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("AudioManager");
                    go.AddComponent<AudioManager>();   // Awake assigns 'instance'
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            BuildClips();
            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (instance == this) GameSettings.Changed -= ApplyVolumes;
        }

        public void PlaySfx(Sfx sfx)
        {
            sfxSource.PlayOneShot(sfxClips[(int)sfx], GameSettings.SfxVolume);
        }

        public void PlayMusic()
        {
            if (musicSource.isPlaying) return;
            musicSource.clip = musicClip;
            musicSource.Play();
        }

        public void StopMusic() { musicSource.Stop(); }

        private void ApplyVolumes()
        {
            musicSource.volume = GameSettings.MusicVolume;
        }

        // ---------- audio clips ----------

        private void BuildClips()
        {
            sfxClips = new AudioClip[8];
            sfxClips[(int)Sfx.Click] = Sequence("click", 0.05f, 880f);
            sfxClips[(int)Sfx.Start] = Sequence("start", 0.05f, 520f, 700f);
            sfxClips[(int)Sfx.Success] = Sequence("success", 0.07f, 659f, 880f, 1175f);
            sfxClips[(int)Sfx.Close] = Sequence("close", 0.09f, 440f, 440f);
            sfxClips[(int)Sfx.Miss] = Sequence("miss", 0.12f, 196f, 147f);
            sfxClips[(int)Sfx.Wrong] = Sequence("wrong", 0.07f, 160f, 160f);
            sfxClips[(int)Sfx.ShiftClear] = Sequence("clear", 0.12f, 523f, 659f, 784f, 1047f);
            sfxClips[(int)Sfx.GameOver] = Sequence("over", 0.25f, 392f, 330f, 262f, 196f);

            // Custom background music: put a file at Assets/Resources/Music/bgm (mp3, wav or ogg).
            var custom = Resources.Load<AudioClip>("Music/bgm");
            musicClip = custom != null ? custom : BuildMusic();
        }

        private static AudioClip Sequence(string name, float noteLength, params float[] freqs)
        {
            float duration = noteLength * freqs.Length;
            int count = (int)(duration * SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                int note = Mathf.Min((int)(t / noteLength), freqs.Length - 1);
                float local = t - note * noteLength;
                float env = Mathf.Min(local / 0.004f, 1f) * Mathf.Clamp01((noteLength - local) / 0.02f);
                data[i] = 0.3f * Mathf.Sin(2f * Mathf.PI * freqs[note] * t) * env;
            }
            return MakeClip(name, data);
        }

        /// <summary>An 8 second loop: a pentatonic melody over a slow bass line (fallback when no bgm file exists).</summary>
        private static AudioClip BuildMusic()
        {
            float[] scale = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f };
            int[] melody =
            {
                0, -1, 2, -1, 3, -1, 4, 3,   2, -1, 0, -1, 2, 3, -1, -1,
                4, -1, 5, -1, 4, 3, 2, -1,   3, 2, 0, -1, 2, -1, -1, -1
            };
            float[] bass = { 130.81f, 98.00f, 110.00f, 98.00f, 130.81f, 98.00f, 146.83f, 98.00f };

            const float step = 0.25f;
            float duration = melody.Length * step;
            int count = (int)(duration * SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                int s = Mathf.Min((int)(t / step), melody.Length - 1);
                float local = t - s * step;
                float sample = 0f;

                if (melody[s] >= 0)
                    sample += 0.22f * Mathf.Sin(2f * Mathf.PI * scale[melody[s]] * t) * Mathf.Exp(-local * 7f);

                int b = Mathf.Min((int)(t / 1f), bass.Length - 1);
                float bLocal = t - b;
                sample += 0.25f * Mathf.Sin(2f * Mathf.PI * bass[b] * t) * Mathf.Exp(-bLocal * 2.5f);

                data[i] = sample;
            }
            return MakeClip("music", data);
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}