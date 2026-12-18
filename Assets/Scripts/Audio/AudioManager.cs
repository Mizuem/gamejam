using UnityEngine;

namespace UIGame
{
    public enum Sfx
    {
        Step,
        Bump,
        Deny,
        Switch,
        Shatter,
        Key,
        Door,
        Win,
        Lose,
        Tick,
        Click,
    }

    /// <summary>Sound effects with slight pitch variation, and the ambient music loop.</summary>
    public class AudioManager : MonoBehaviour
    {
        [Tooltip("One clip per Sfx value, in enum order.")]
        public AudioClip[] clips = new AudioClip[11];
        public AudioClip music;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float musicVolume = 0.45f;

        // One source per playing sound. AudioSource.pitch applies to everything the source is playing,
        // including earlier PlayOneShot calls, so a shared source let each step re-pitch the sounds still ringing.
        private const int Voices = 10;
        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private AudioSource _music;
        private bool _muted;

        private void Awake()
        {
            for (int v = 0; v < Voices; v++)
            {
                _voices[v] = gameObject.AddComponent<AudioSource>();
                _voices[v].playOnAwake = false;
            }
            _music = gameObject.AddComponent<AudioSource>();
            _music.clip = music;
            _music.loop = true;
            _music.playOnAwake = false;
            _music.volume = musicVolume;
            SetMuted(!SaveSystem.SoundOn);
            if (music != null) _music.Play();
        }

        public void Play(Sfx sfx, float volume = 1f, float pitchJitter = 0.06f)
        {
            int i = (int)sfx;
            if (_muted || i >= clips.Length || clips[i] == null) return;
            var voice = FreeVoice();
            voice.clip = clips[i];
            voice.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            voice.volume = volume * sfxVolume;
            voice.Play();
        }

        /// <summary>A source that is not playing, or else the one closest to finishing.</summary>
        private AudioSource FreeVoice()
        {
            AudioSource best = _voices[0];
            float bestLeft = float.MaxValue;
            foreach (var v in _voices)
            {
                if (!v.isPlaying) return v;
                float left = (v.clip.length - v.time) / Mathf.Max(0.01f, v.pitch);
                if (left < bestLeft) { bestLeft = left; best = v; }
            }
            return best;
        }

        /// <summary>Muffles the music while a menu is open.</summary>
        public void SetMenuMode(bool inMenu)
        {
            _music.volume = musicVolume * (inMenu ? 0.55f : 1f);
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            _music.mute = muted;
            foreach (var v in _voices) v.mute = muted;
        }
    }
}
