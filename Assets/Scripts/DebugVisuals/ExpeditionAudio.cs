using System.Runtime.InteropServices;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    internal static class ExpeditionAudio
    {
        public const int Arrow = 10, Rock = 11, Wall = 12;
        public const int Step = 1, Pulse = 2, Reveal = 3, Beat = 4;
#if UNITY_WEBGL && BURMALDA_CRAZYGAMES_BASIC && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ExpeditionAudioInit();
        [DllImport("__Internal")] private static extern void ExpeditionAudioLoad(int id, float[] samples, int length, int rate);
        [DllImport("__Internal")] private static extern int ExpeditionAudioPlay(int id, float volume);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => ExpeditionAudioInit();
#endif
        // Little-endian signed mono PCM keeps Unity and the Web Audio bridge in sync.
        private static readonly System.Collections.Generic.Dictionary<int, AudioClip> Sounds = new();

        public static AudioClip Load(int id, string name)
        {
            if (Sounds.TryGetValue(id, out var cached) && cached != null) return cached;
            const int rate = 44100;
            var bytes = Resources.Load<TextAsset>("Ember/" + name).bytes;
            var pcm = new float[bytes.Length / 2];
            for (int i = 0; i < pcm.Length; i++)
                pcm[i] = (short)(bytes[2 * i] | bytes[2 * i + 1] << 8) / 32768f;
            Register(id, pcm, rate);
            var clip = AudioClip.Create(name, pcm.Length, 1, rate, false);
            clip.SetData(pcm, 0);
            return Sounds[id] = clip;
        }

        public static void Register(int id, float[] samples, int rate)
        {
#if UNITY_WEBGL && BURMALDA_CRAZYGAMES_BASIC && !UNITY_EDITOR
            ExpeditionAudioLoad(id, samples, samples.Length, rate);
#endif
        }

        public static void Play(int id, AudioSource source, AudioClip clip, float gain = 1f)
        {
#if UNITY_WEBGL && BURMALDA_CRAZYGAMES_BASIC && !UNITY_EDITOR
            if (AudioListener.pause || source.mute) return;
            if (ExpeditionAudioPlay(id, source.volume * gain * AudioListener.volume) == 1) return;
#endif
            source.PlayOneShot(clip, gain);
        }
    }
}
