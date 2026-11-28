using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Sound
{
    public string id;
    public AudioClip clip;
    public bool loop;
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    private const string PrefMusicVol = "CardMedieval_MusicVol";
    private const string PrefSfxVol = "CardMedieval_SfxVol";

    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("Loop SFX Pool")]
    public int loopSourceCount = 3;
    private readonly List<AudioSource> loopSources = new List<AudioSource>();

    [Header("BGM List")]
    public Sound[] bgmList;

    [Header("SFX List")]
    public Sound[] sfxList;

    private Dictionary<string, Sound> bgmDict;
    private Dictionary<string, Sound> sfxDict;

    private float musicVolume = 0.65f;
    private float sfxVolume = 0.85f;
    private bool isDucked;

    public float MusicVolume => musicVolume;
    public float SFXVolume => sfxVolume;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Initialize()
    {
        musicVolume = PlayerPrefs.GetFloat(PrefMusicVol, 0.65f);
        sfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, 0.85f);

        bgmDict = new Dictionary<string, Sound>();
        sfxDict = new Dictionary<string, Sound>();

        if (bgmList != null)
        {
            foreach (Sound s in bgmList)
            {
                if (s != null && !string.IsNullOrEmpty(s.id) && !bgmDict.ContainsKey(s.id))
                    bgmDict.Add(s.id, s);
            }
        }

        if (sfxList != null)
        {
            foreach (Sound s in sfxList)
            {
                if (s != null && !string.IsNullOrEmpty(s.id) && !sfxDict.ContainsKey(s.id))
                    sfxDict.Add(s.id, s);
            }
        }

        RegisterSynthesizedDefaults();

        for (int i = 0; i < loopSourceCount; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            loopSources.Add(src);
        }

        ApplyVolumes();
    }

    private void RegisterSynthesizedDefaults()
    {
        RegisterSynthIfMissing("card_hover", SynthesizeBlip(740f, 960f, 0.045f, 0.16f));
        RegisterSynthIfMissing("card_play",  SynthesizeBlip(520f, 920f, 0.095f, 0.28f));
        RegisterSynthIfMissing("card_draw",  SynthesizeNoiseBurst(0.055f, 0.14f, 0.5f));
        RegisterSynthIfMissing("ui_click",   SynthesizeNoiseBurst(0.025f, 0.22f, 0.35f));
        RegisterSynthIfMissing("error",      SynthesizeBlip(210f, 140f, 0.12f, 0.26f));
        RegisterSynthIfMissing("shield_block", SynthesizeBlip(1040f, 680f, 0.09f, 0.28f));
        RegisterSynthIfMissing("milestone",  SynthesizeTriadSting(new[] { 523.25f, 659.25f, 783.99f }, 0.12f, 0.28f));
    }

    private void RegisterSynthIfMissing(string id, AudioClip clip)
    {
        if (sfxDict.ContainsKey(id) || clip == null) return;
        sfxDict.Add(id, new Sound { id = id, clip = clip, loop = false });
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefMusicVol, musicVolume);
        ApplyVolumes();
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
        ApplyVolumes();
    }

    public void SetPausedDuck(bool ducked)
    {
        isDucked = ducked;
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        float duckMult = isDucked ? 0.5f : 1f; // ~ -6 dB when paused
        if (bgmSource != null) bgmSource.volume = musicVolume * duckMult;
        if (sfxSource != null) sfxSource.volume = sfxVolume;
        for (int i = 0; i < loopSources.Count; i++)
        {
            if (loopSources[i] != null) loopSources[i].volume = sfxVolume;
        }
    }

    public void PlayBGM(string id)
    {
        if (bgmSource == null || !bgmDict.TryGetValue(id, out Sound sound) || sound.clip == null)
        {
            return;
        }

        if (bgmSource.clip == sound.clip && bgmSource.isPlaying) return;

        bgmSource.clip = sound.clip;
        bgmSource.loop = true;
        ApplyVolumes();
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    public void PlaySFX(string id)
    {
        if (sfxSource == null || !sfxDict.TryGetValue(id, out Sound sound) || sound.clip == null)
        {
            return;
        }

        if (sound.loop)
        {
            PlayLoopSFX(sound);
        }
        else
        {
            sfxSource.pitch = Random.Range(0.94f, 1.06f);
            sfxSource.PlayOneShot(sound.clip, sfxVolume);
        }
    }

    private void PlayLoopSFX(Sound sound)
    {
        foreach (AudioSource src in loopSources)
        {
            if (src.clip == sound.clip && src.isPlaying) return;
        }

        foreach (AudioSource src in loopSources)
        {
            if (!src.isPlaying)
            {
                src.clip = sound.clip;
                src.volume = sfxVolume;
                src.Play();
                return;
            }
        }
    }

    public void StopLoopSFX(string id)
    {
        if (!sfxDict.TryGetValue(id, out Sound sound)) return;

        foreach (AudioSource src in loopSources)
        {
            if (src.clip == sound.clip)
            {
                src.Stop();
                return;
            }
        }
    }

    // --- Synthesized Placeholder Clips (5ms fade envelopes to prevent clicks) ---

    private static AudioClip SynthesizeBlip(float startFreq, float endFreq, float duration, float amp)
    {
        const int sampleRate = 44100;
        int samples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        int fadeSamples = Mathf.Min(samples / 4, Mathf.RoundToInt(sampleRate * 0.005f));

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float env = (1f - t) * FadeEnvelope(i, samples, fadeSamples);
            data[i] = Mathf.Sin(phase) * amp * env;
        }

        AudioClip clip = AudioClip.Create($"SynthBlip_{startFreq}", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeNoiseBurst(float duration, float amp, float smoothing)
    {
        const int sampleRate = 44100;
        int samples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * duration));
        float[] data = new float[samples];
        int fadeSamples = Mathf.Min(samples / 4, Mathf.RoundToInt(sampleRate * 0.005f));
        float prev = 0f;
        System.Random rng = new System.Random(1337);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            prev = Mathf.Lerp(white, prev, smoothing);
            float env = (1f - t) * FadeEnvelope(i, samples, fadeSamples);
            data[i] = prev * amp * env;
        }

        AudioClip clip = AudioClip.Create("SynthNoise", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthesizeTriadSting(float[] notes, float noteDuration, float amp)
    {
        const int sampleRate = 44100;
        float overlap = 0.03f;
        float totalDur = notes.Length * (noteDuration - overlap) + overlap + 0.12f;
        int totalSamples = Mathf.RoundToInt(sampleRate * totalDur);
        float[] data = new float[totalSamples];
        int noteSamples = Mathf.RoundToInt(sampleRate * (noteDuration + 0.1f));
        int fadeSamples = Mathf.RoundToInt(sampleRate * 0.005f);

        for (int n = 0; n < notes.Length; n++)
        {
            int offset = Mathf.RoundToInt(n * (noteDuration - overlap) * sampleRate);
            float freq = notes[n];
            for (int i = 0; i < noteSamples && (offset + i) < totalSamples; i++)
            {
                float t = (float)i / noteSamples;
                float env = Mathf.Pow(1f - t, 1.4f) * FadeEnvelope(i, noteSamples, fadeSamples);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * i / sampleRate) * 0.8f
                           + Mathf.Sin(4f * Mathf.PI * freq * i / sampleRate) * 0.2f;
                data[offset + i] += wave * amp * env;
            }
        }

        for (int i = 0; i < totalSamples; i++)
        {
            data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create("SynthMilestoneSting", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float FadeEnvelope(int i, int total, int fadeSamples)
    {
        if (fadeSamples <= 0) return 1f;
        if (i < fadeSamples) return (float)i / fadeSamples;
        int rem = total - 1 - i;
        if (rem < fadeSamples) return (float)rem / fadeSamples;
        return 1f;
    }
}
