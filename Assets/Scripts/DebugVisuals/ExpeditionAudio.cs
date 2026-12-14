using System.Runtime.InteropServices;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    internal static class ExpeditionAudio
    {
        public const int Step = 1, Pulse = 2, Reveal = 3, Beat = 4;
#if UNITY_WEBGL && BURMALDA_CRAZYGAMES_BASIC && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ExpeditionAudioInit();
        [DllImport("__Internal")] private static extern void ExpeditionAudioLoad(int id, float[] samples, int length, int rate);
        [DllImport("__Internal")] private static extern int ExpeditionAudioPlay(int id, float volume);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => ExpeditionAudioInit();
#endif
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
