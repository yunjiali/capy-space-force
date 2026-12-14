using System.Collections;
using System.Collections.Generic;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.AudioSynth;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// All sound in the game. Nothing is loaded from audio files: effects are rendered once from the procedural
    /// <see cref="SfxLibrary"/> into AudioClips (and cached), and music is streamed from the adaptive
    /// <see cref="MusicEngine"/>. Every sound is therefore original to this project.
    ///
    /// Mixing rules that keep a busy bullet-hell listenable: per-sound voice limits and retrigger intervals come
    /// from the library; the music ducks under important stingers; and nothing ever plays louder because many
    /// copies were requested in one frame.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const int Voices = 20;

        private sealed class ClipEntry
        {
            public AudioClip Clip;
            public SfxInfo Info;
            public float LastPlayed = -99f;
            public int Playing;
        }

        private sealed class LoopEntry
        {
            public AudioSource Source;
            public string Id;
            public float Target;
        }

        private readonly Dictionary<string, ClipEntry> _clips = new Dictionary<string, ClipEntry>(160);
        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private readonly string[] _voiceIds = new string[Voices];
        private readonly Dictionary<string, LoopEntry> _loops = new Dictionary<string, LoopEntry>(8);
        private readonly Queue<string> _prewarm = new Queue<string>(64);
        private readonly object _musicLock = new object();

        private MusicEngine _music;
        private AudioSource _musicSource;

        // A browser has no audio thread that could pull PCM from the music engine, so there the music is rendered
        // a little ahead on the main thread and queued as short clips that follow one another exactly.
        private const int ChunkSources = 5;
        private const double ChunkSeconds = 0.5, ChunkLookahead = 1.2;
        private bool _chunked;
        private AudioSource[] _chunkSources;
        private float[] _chunk;                  // one chunk, interleaved stereo
        private int _chunkFrames, _chunkFilled, _chunkNext;
        private double _chunkStart;              // audio-clock time at which the next chunk begins
        private int _sampleRate = 44100;
        private int _sfxRate = 32000;
        private float _master = 1f, _musicVolume = 0.8f, _sfxVolume = 1f, _uiVolume = 0.9f;
        private float _duck, _duckTarget;
        private uint _rng = 0xC0FFEEu;
        private bool _ready;

        public bool Muted { get; set; }
        public string CurrentTrack { get; private set; } = "";
        public int ClipsRendered => _clips.Count;

        public void Initialise()
        {
            if (_ready) return;
            _ready = true;
            _sampleRate = Mathf.Clamp(AudioSettings.outputSampleRate, 22050, 48000);
            _sfxRate = Mathf.Min(_sampleRate, 32000);
            for (int i = 0; i < Voices; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f; s.loop = false;
                _voices[i] = s;
            }
            _music = new MusicEngine(_sampleRate);
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false; _musicSource.spatialBlend = 0f; _musicSource.loop = true; _musicSource.priority = 0;
            _chunked = Application.platform == RuntimePlatform.WebGLPlayer;
            if (_chunked)
            {
                _chunkFrames = (int)(_sampleRate * ChunkSeconds);
                _chunk = new float[_chunkFrames * 2];
                _chunkSources = new AudioSource[ChunkSources];
                for (int i = 0; i < ChunkSources; i++)
                {
                    AudioSource s = gameObject.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.spatialBlend = 0f; s.loop = false; s.priority = 0;
                    _chunkSources[i] = s;
                }
            }
            else
            {
                // A streamed clip: Unity pulls PCM from the music engine on its audio thread.
                _musicSource.clip = AudioClip.Create("CZF Music", _sampleRate * 2, 2, _sampleRate, true, OnMusicRead);
                _musicSource.Play();
            }
            StartCoroutine(PrewarmLoop());
        }

        public void ApplySettings(GameSettings s)
        {
            _master = Mathf.Clamp01(s.MasterVolume);
            _musicVolume = Mathf.Clamp01(s.MusicVolume);
            _sfxVolume = Mathf.Clamp01(s.SfxVolume);
            _uiVolume = Mathf.Clamp01(s.UiVolume);
        }

        // ---- music -----------------------------------------------------------------------------------------------------
        private void OnMusicRead(float[] data)
        {
            lock (_musicLock) { _music.Read(data, 0, data.Length / 2, 2); }
        }

        /// <summary>
        /// Browser only: keeps about a second of music queued. Rendering is spread over frames (at most twice real
        /// time per call), so that no single frame pays for a whole chunk.
        /// </summary>
        private void PumpMusicChunks()
        {
            double now = AudioSettings.dspTime;
            // Fell behind (a long hitch, a hidden tab): everything queued has played, so start again just ahead.
            if (_chunkStart < now + 0.05) _chunkStart = now + 0.15;
            int budget = Mathf.Clamp((int)(_sampleRate * Time.unscaledDeltaTime * 2f), 512, 4096);
            while (budget > 0 && _chunkStart - now < ChunkLookahead)
            {
                int n = Mathf.Min(budget, _chunkFrames - _chunkFilled);
                lock (_musicLock) { _music.Read(_chunk, _chunkFilled * 2, n, 2); }
                _chunkFilled += n;
                budget -= n;
                if (_chunkFilled < _chunkFrames) break;

                AudioSource s = _chunkSources[_chunkNext];
                _chunkNext = (_chunkNext + 1) % _chunkSources.Length;
                if (s.clip != null) { s.Stop(); Destroy(s.clip); }
                AudioClip clip = AudioClip.Create("CZF Music", _chunkFrames, 2, _sampleRate, false);
                clip.SetData(_chunk, 0);
                s.clip = clip;
                s.PlayScheduled(_chunkStart);
                _chunkStart += (double)_chunkFrames / _sampleRate;
                _chunkFilled = 0;
            }
        }

        public void PlayMusic(string trackId, float fadeSeconds = 1.5f)
        {
            if (!_ready || string.IsNullOrEmpty(trackId) || trackId == CurrentTrack) return;
            CurrentTrack = trackId;
            lock (_musicLock) { _music.Play(trackId, fadeSeconds); }
        }

        /// <summary>Combat intensity 0..1 (adds layers) and Zen blend 0..1 (calm arrangement).</summary>
        public void SetMusicState(float intensity, float zenBlend)
        {
            if (!_ready) return;
            lock (_musicLock) { _music.Intensity = Mathf.Clamp01(intensity); _music.ZenBlend = Mathf.Clamp01(zenBlend); }
        }

        /// <summary>Briefly lowers the music so that a stinger or an important cue reads clearly.</summary>
        public void DuckMusic(float amount = 0.6f) => _duckTarget = Mathf.Clamp01(amount);

        // ---- effects ---------------------------------------------------------------------------------------------------
        private float Next()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFF) / 65536f;
        }

        private ClipEntry Entry(string id, bool renderNow)
        {
            if (_clips.TryGetValue(id, out ClipEntry e)) return e;
            SfxInfo info = SfxLibrary.Info(id);
            if (info == null) { _clips[id] = null; return null; }      // unknown id: remember, stay silent
            if (!renderNow) { if (!_prewarm.Contains(id)) _prewarm.Enqueue(id); return null; }
            float[] pcm = SfxLibrary.Render(id, _sfxRate);
            if (pcm == null || pcm.Length == 0) { _clips[id] = null; return null; }
            AudioClip clip = AudioClip.Create(id, pcm.Length, 1, _sfxRate, false);
            clip.SetData(pcm, 0);
            e = new ClipEntry { Clip = clip, Info = info };
            _clips[id] = e;
            return e;
        }

        /// <summary>Queues sounds for background rendering so that their first use does not hitch.</summary>
        public void Prewarm(IEnumerable<string> ids)
        {
            foreach (string id in ids) if (!string.IsNullOrEmpty(id) && !_clips.ContainsKey(id) && !_prewarm.Contains(id)) _prewarm.Enqueue(id);
        }

        private IEnumerator PrewarmLoop()
        {
            while (true)
            {
                float start = Time.realtimeSinceStartup;
                while (_prewarm.Count > 0 && Time.realtimeSinceStartup - start < 0.004f) Entry(_prewarm.Dequeue(), true);
                yield return null;
            }
        }

        /// <summary>Plays a one-shot. <paramref name="pan"/> is −1..1 (use the world x / 4.5).</summary>
        public void Play(string id, float pan = 0f, float volume = 1f, float pitch = 1f)
        {
            if (!_ready || Muted || string.IsNullOrEmpty(id)) return;
            // Rapid-fire and swarm sounds wait for the background renderer; one-off cues render on demand.
            ClipEntry e = Entry(id, true);
            if (e == null) return;
            SfxInfo info = e.Info;
            float now = Time.unscaledTime;
            if (now - e.LastPlayed < info.MinInterval) return;
            int playing = 0, free = -1, oldest = -1; float oldestLeft = float.MaxValue; int lowest = -1; int lowestPriority = -1;
            for (int i = 0; i < Voices; i++)
            {
                AudioSource s = _voices[i];
                if (!s.isPlaying) { if (free < 0) free = i; continue; }
                if (_voiceIds[i] == id)
                {
                    playing++;
                    float left = s.clip != null ? s.clip.length - s.time : 0f;
                    if (left < oldestLeft) { oldestLeft = left; oldest = i; }
                }
                if (s.priority > lowestPriority) { lowestPriority = s.priority; lowest = i; }
            }
            int slot = free;
            if (playing >= Mathf.Max(1, info.MaxVoices)) slot = oldest;                 // recycle this sound's own oldest voice
            else if (slot < 0 && lowest >= 0 && lowestPriority >= info.Priority) slot = lowest;   // steal a less important voice
            if (slot < 0) return;

            float bus = info.Bus == "ui" ? _uiVolume : _sfxVolume;
            AudioSource v = _voices[slot];
            v.Stop();
            v.clip = e.Clip;
            v.volume = Mathf.Clamp01(info.Volume * volume * bus * _master);
            v.pitch = pitch * (1f + (Next() * 2f - 1f) * info.PitchJitter);
            v.panStereo = Mathf.Clamp(pan, -1f, 1f) * 0.7f;
            v.priority = Mathf.Clamp(info.Priority, 0, 255);
            v.loop = false;
            v.Play();
            _voiceIds[slot] = id;
            e.LastPlayed = now;
        }

        /// <summary>Starts, retunes or stops a sustained loop (beam bodies, Zen ambience). Volume 0 fades it out.</summary>
        public void SetLoop(string key, string id, float volume)
        {
            if (!_ready) return;
            if (!_loops.TryGetValue(key, out LoopEntry l))
            {
                if (volume <= 0f || string.IsNullOrEmpty(id)) return;
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f; s.loop = true; s.volume = 0f; s.priority = 64;
                l = new LoopEntry { Source = s };
                _loops[key] = l;
            }
            if (volume > 0f && !string.IsNullOrEmpty(id) && l.Id != id)
            {
                ClipEntry e = Entry(id, true);
                if (e == null) { l.Target = 0f; return; }
                l.Id = id;
                l.Source.clip = e.Clip;
                l.Source.volume = 0f;
                l.Source.Play();
            }
            l.Target = Muted ? 0f : Mathf.Clamp01(volume);
        }

        public void StopAllLoops()
        {
            foreach (var kv in _loops) kv.Value.Target = 0f;
        }

        private void Update()
        {
            if (!_ready) return;
            float dt = Time.unscaledDeltaTime;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, dt * 4f);
            _duckTarget = Mathf.MoveTowards(_duckTarget, 0f, dt * 0.9f);
            float musicVolume = Muted ? 0f : _musicVolume * _master * (1f - 0.7f * _duck);
            _musicSource.volume = musicVolume;
            if (_chunked)
            {
                for (int i = 0; i < _chunkSources.Length; i++) _chunkSources[i].volume = musicVolume;
                PumpMusicChunks();
            }
            foreach (var kv in _loops)
            {
                LoopEntry l = kv.Value;
                float target = l.Target * _sfxVolume * _master * 0.8f;
                l.Source.volume = Mathf.MoveTowards(l.Source.volume, target, dt * 5f);
                if (l.Source.volume <= 0.001f && l.Target <= 0f && l.Source.isPlaying) { l.Source.Stop(); l.Id = null; }
            }
        }

        // ---- convenient ids --------------------------------------------------------------------------------------------
        private static readonly string[] BeamNames = { "solar_lance", "arc_lightning", "mystic_void", "frost_ray", "verdant_pulse", "phoenix_inferno", "prism_needle", "zen_nova" };
        private static readonly string[] SpecialIds =
        {
            "special_orange_burst", "special_bamboo_storm", "special_carpet_bomb", "special_bubble_dome", "special_thunder_overload", "special_rainbow_dash",
            "special_absolute_zero", "special_phoenix_ascension", "special_singularity", "special_emerald_sanctuary", "special_dreamscape", "special_solar_dominion",
        };
        private static readonly string[] PickupIds =
        {
            "pickup_xp", "pickup_xp_big", "pickup_coin", "pickup_heart", "pickup_shield", "pickup_zen_orange", "pickup_magnet", "pickup_animal",
            "pickup_energy", "pickup_bomb", "pickup_sweet", "pickup_fragment",
        };

        public static string BeamSound(BeamType type, string part)
        {
            int i = (int)type;
            return i >= 0 && i < BeamNames.Length ? "beam_" + BeamNames[i] + "_" + part : null;
        }

        public static string SpecialSound(AircraftDef aircraft)
        {
            int i = (int)aircraft.SpecialAbility;
            return i >= 0 && i < SpecialIds.Length ? SpecialIds[i] : "special_ready";
        }

        public static string PickupSound(PickupKind kind)
        {
            int i = (int)kind;
            return i >= 0 && i < PickupIds.Length ? PickupIds[i] : "pickup_xp";
        }

        public static string ShotSound(int visualId)
        {
            switch (visualId)
            {
                case 100: return "shot_orange_vulcan";
                case 101: return "shot_bamboo_burst";
                case 102: return "shot_coconut_mortar";
                case 103: return "shot_bubble_blaster";
                case 104: return "shot_star_seeker";
                case 204: return "sec_gravity_orbs";
                default: return null;
            }
        }
    }
}
