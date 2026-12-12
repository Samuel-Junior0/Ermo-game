using UnityEngine;

namespace Ermo
{
    // Two persisted levels shared by every phase. Each AudioSource receives a
    // small audio-thread filter, so music and effects can be scaled without
    // fighting the volume fades and ducking written by the scenes themselves.
    public static class GameAudio
    {
        const string MusicKey = "ermo.audio.music";
        const string SfxKey = "ermo.audio.sfx";
        static bool loaded;
        static float music = 1f, sfx = 1f;

        public static float MusicVolume
        {
            get { Load(); return music; }
            set { Load(); music = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, music); }
        }

        public static float SfxVolume
        {
            get { Load(); return sfx; }
            set { Load(); sfx = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfx); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Load();
            var host = new GameObject("Audio levels") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(host);
            host.AddComponent<GameAudioRuntime>();
        }

        internal static float Factor(bool isMusic) => isMusic ? music : sfx;

        internal static bool IsMusic(AudioSource source)
        {
            string name = source.gameObject.name.ToLowerInvariant();
            if (name.Contains("radio") || name.Contains("música") || name.Contains("music") || name.Contains("muzak"))
                return true;
            string clip = source.clip != null ? source.clip.name.ToLowerInvariant() : "";
            return clip.Contains("música") || clip.Contains("music") || clip.Contains("muzak");
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, music));
            sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, sfx));
        }
    }

    internal sealed class GameAudioRuntime : MonoBehaviour
    {
        float nextScan;

        void OnApplicationQuit() => PlayerPrefs.Save();

        void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + .25f;

            var sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
            foreach (var source in sources)
            {
                if (source == null || source.GetComponent<GameAudioFilter>() != null) continue;
                var filter = source.gameObject.AddComponent<GameAudioFilter>();
                filter.Music = GameAudio.IsMusic(source);
            }
        }
    }

    internal sealed class GameAudioFilter : MonoBehaviour
    {
        public bool Music;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = GameAudio.Factor(Music);
            if (gain >= .999f) return;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }
    }
}
