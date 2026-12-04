using UnityEngine;

namespace WarnetTycoon.Audio
{
    /// <summary>Lightweight generated ambience and UI click cues; no downloaded audio assets are included yet.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public bool SoundEnabled { get; private set; } = true;
        private AudioSource ambienceSource;
        private AudioSource effectsSource;
        private AudioClip ambienceClip;
        private AudioClip clickClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.loop = true;
            ambienceSource.volume = 0.08f;
            ambienceSource.spatialBlend = 0f;
            effectsSource = gameObject.AddComponent<AudioSource>();
            effectsSource.volume = 0.22f;
            effectsSource.spatialBlend = 0f;
            ambienceClip = CreateCafeHum();
            clickClip = CreateTone(620f, 0.045f);
            ambienceSource.clip = ambienceClip;
            ambienceSource.Play();
        }

        public void SetSoundEnabled(bool enabled)
        {
            SoundEnabled = enabled;
            AudioListener.volume = enabled ? 1f : 0f;
            if (enabled && ambienceSource != null && !ambienceSource.isPlaying) ambienceSource.Play();
            if (!enabled && ambienceSource != null) ambienceSource.Stop();
        }

        public void PlayUiClick()
        {
            if (SoundEnabled && effectsSource != null && clickClip != null) effectsSource.PlayOneShot(clickClip);
        }

        private static AudioClip CreateCafeHum()
        {
            const int sampleRate = 22050;
            const int length = sampleRate * 4;
            float[] samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float fade = Mathf.Min(1f, i / 500f, (length - i) / 500f);
                samples[i] = (Mathf.Sin(t * Mathf.PI * 2f * 58f) * 0.30f + Mathf.Sin(t * Mathf.PI * 2f * 117f) * 0.12f) * fade;
            }
            AudioClip clip = AudioClip.Create("Generated cafe computer ambience", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateTone(float frequency, float duration)
        {
            const int sampleRate = 22050;
            int length = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                float envelope = 1f - (float)i / length;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * i / sampleRate) * envelope * 0.3f;
            }
            AudioClip clip = AudioClip.Create("Generated UI click", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (ambienceClip != null) Destroy(ambienceClip);
            if (clickClip != null) Destroy(clickClip);
            if (Instance == this) Instance = null;
        }
    }
}
