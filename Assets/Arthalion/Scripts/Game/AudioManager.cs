// Arthalion RPG - dźwięk: muzyka zależna od miejsca i sytuacji (płynne przenikanie), tła otoczenia (ptaki, świerszcze,
// wiatr, kapanie wody, gwar osady) i efekty (ciosy, zaklęcia, drzwi, monety…). Głośności w Opcjach (PlayerPrefs).
// Pliki: Resources/Arthalion/Audio/{music,ambient,sfx}/*.ogg – generuje je Tools/audiogen/build_all.py.
using System.Collections.Generic;
using UnityEngine;

namespace Arthalion.UnityGame
{
    public class AudioManager
    {
        readonly GameObject go;
        readonly AudioSource[] mus = new AudioSource[2], amb = new AudioSource[2];
        readonly List<AudioSource> sfx = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        int musCur, ambCur;
        string musName, ambName;
        float musT = 1f, ambT = 1f;
        const float MusFade = 2.5f, AmbFade = 3f;

        public float master = 0.8f, music = 0.55f, effects = 0.8f, ambience = 0.6f;

        // ---- zmienna muzyka: pula utworów dla sytuacji (miejsce, walka, podróż); po utworze następny albo chwila ciszy
        string poolKey;
        string[] pool;
        bool poolRests;
        float trackStart, playFor, restUntil = -1f;
        string lastTrack;   // ostatni utwór przed ciszą – po przerwie zagra inny
        /// <summary>Utwór, który teraz gra (null – cisza).</summary>
        public string CurrentMusic => musName;

        /// <summary>Utwór gra co najmniej tyle sekund (krótkie pętle – 2–3 razy), potem zmiana.</summary>
        public const float MinPlay = 120f;

        public AudioManager(GameObject parent)
        {
            go = new GameObject("Audio");
            go.transform.SetParent(parent.transform, false);
            for (int i = 0; i < 2; i++)
            {
                mus[i] = go.AddComponent<AudioSource>(); mus[i].loop = true; mus[i].playOnAwake = false; mus[i].volume = 0;
                amb[i] = go.AddComponent<AudioSource>(); amb[i].loop = true; amb[i].playOnAwake = false; amb[i].volume = 0;
            }
            for (int i = 0; i < 10; i++) { var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; sfx.Add(s); }
            Load();
        }

        public void Load()
        {
            master = PlayerPrefs.GetFloat("arth_vol_master", 0.8f);
            music = PlayerPrefs.GetFloat("arth_vol_music", 0.55f);
            effects = PlayerPrefs.GetFloat("arth_vol_sfx", 0.8f);
            ambience = PlayerPrefs.GetFloat("arth_vol_amb", 0.6f);
        }

        public void Save()
        {
            PlayerPrefs.SetFloat("arth_vol_master", master); PlayerPrefs.SetFloat("arth_vol_music", music);
            PlayerPrefs.SetFloat("arth_vol_sfx", effects); PlayerPrefs.SetFloat("arth_vol_amb", ambience);
            PlayerPrefs.Save();
        }

        AudioClip Clip(string path)
        {
            if (path == null) return null;
            if (cache.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>("Arthalion/Audio/" + path);
            cache[path] = c;
            return c;
        }

        /// <summary>Muzyka dla sytuacji: key – sytuacja i miejsce (zmiana klucza = nowe miejsce), tracks – pula utworów,
        /// prefer – który utwór zagra najpierw (np. stały dla danego miejsca; &lt;0 – losowo), rests – przerwy ciszy między utworami.</summary>
        public void SetMusicPool(string key, string[] tracks, int prefer, bool rests)
        {
            if (key == poolKey) return;
            poolKey = key; pool = tracks; poolRests = rests; restUntil = -1f;
            if (tracks == null || tracks.Length == 0) { SetMusic(null); return; }
            string want = tracks[prefer < 0 ? Random.Range(0, tracks.Length) : prefer % tracks.Length];
            // nowe miejsce – nowy utwór (gdy wypada ten sam, co gra, np. sąsiednia wieś tego samego królestwa – inny z puli)
            if (want == musName) { var other = NextInPool(); if (other == musName) { ScheduleNext(); return; } want = other; }
            StartTrack(want);
        }

        void StartTrack(string name)
        {
            lastTrack = name;
            SetMusic(name);
            ScheduleNext();
        }

        void ScheduleNext()
        {
            trackStart = Time.unscaledTime;
            var clip = mus[musCur].clip;
            float len = clip != null ? clip.length : 60f;
            playFor = Mathf.Max(len, Mathf.Ceil(MinPlay / Mathf.Max(1f, len)) * len) - MusFade * 0.5f;
        }

        string NextInPool()
        {
            if (pool == null || pool.Length == 0) return null;
            var other = new List<string>();
            foreach (var t in pool) if (t != musName && t != lastTrack && !other.Contains(t)) other.Add(t);
            if (other.Count == 0) foreach (var t in pool) if (t != musName && !other.Contains(t)) other.Add(t);
            return other.Count > 0 ? other[Random.Range(0, other.Count)] : pool[0];
        }

        void TickPool()
        {
            if (pool == null || pool.Length == 0) return;
            float now = Time.unscaledTime;
            if (restUntil > 0f)
            {
                if (now >= restUntil) { restUntil = -1f; StartTrack(NextInPool()); }
                return;
            }
            if (musName == null || now - trackStart < playFor) return;
            bool single = pool.Length == 1 || NextInPool() == musName;
            if (poolRests && Random.value < 0.6f)
            {
                SetMusic(null);                                   // chwila samego tła otoczenia
                restUntil = now + Random.Range(25f, 60f);
            }
            else if (!single) StartTrack(NextInPool());
            else ScheduleNext();                                  // jeden utwór (menu, Wymiar Umarłych) – gra dalej w pętli
        }

        /// <summary>Ustaw utwór (null = cisza); zmiana płynnie przenika.</summary>
        public void SetMusic(string name)
        {
            if (name == musName) return;
            musName = name;
            musCur = 1 - musCur;
            var src = mus[musCur];
            src.clip = Clip(name != null ? "music/" + name : null);
            src.volume = 0;
            if (src.clip != null) src.Play(); else src.Stop();
            musT = 0f;
        }

        public void SetAmbience(string name)
        {
            if (name == ambName) return;
            ambName = name;
            ambCur = 1 - ambCur;
            var src = amb[ambCur];
            src.clip = Clip(name != null ? "ambient/" + name : null);
            src.volume = 0;
            if (src.clip != null) src.Play(); else src.Stop();
            ambT = 0f;
        }

        public void Tick(float dt)
        {
            TickPool();
            musT = Mathf.Min(1f, musT + dt / MusFade);
            ambT = Mathf.Min(1f, ambT + dt / AmbFade);
            float mv = master * music, av = master * ambience;
            mus[musCur].volume = mv * musT; mus[1 - musCur].volume = mv * (1 - musT);
            amb[ambCur].volume = av * ambT; amb[1 - ambCur].volume = av * (1 - ambT);
            if (musT >= 1f && mus[1 - musCur].clip != null && mus[1 - musCur].volume <= 0.001f) { mus[1 - musCur].Stop(); mus[1 - musCur].clip = null; }
            if (ambT >= 1f && amb[1 - ambCur].clip != null && amb[1 - ambCur].volume <= 0.001f) { amb[1 - ambCur].Stop(); amb[1 - ambCur].clip = null; }
        }

        /// <summary>Efekt dźwiękowy. Ten sam efekt nie gra częściej niż co minGap sekund (np. wiele trafień naraz).</summary>
        public void Play(string name, float vol = 1f, float pitchVar = 0.06f, float minGap = 0.05f)
        {
            if (string.IsNullOrEmpty(name) || vol <= 0.01f || master * effects <= 0.001f) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out var t) && now - t < minGap) return;
            lastPlayed[name] = now;
            var clip = Clip("sfx/" + name);
            if (clip == null) return;
            AudioSource src = null;
            foreach (var s in sfx) if (!s.isPlaying) { src = s; break; }
            if (src == null) src = sfx[Random.Range(0, sfx.Count)];
            src.clip = clip;
            src.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            src.volume = Mathf.Clamp01(vol) * master * effects;
            src.Play();
        }
    }
}
