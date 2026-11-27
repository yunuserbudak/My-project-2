using System;
using UnityEngine;

namespace EkibenStation
{
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource ambientSource;
        private AudioSource chimeSource;

        private AudioClip departureMelodyClip;
        private AudioClip trainWhistleClip;
        private AudioClip foodPlaceClip;
        private AudioClip wrapClip;
        private AudioClip cashClip;
        private AudioClip successClip;
        private AudioClip errorClip;
        private AudioClip ambientStationClip;
        private AudioClip cookSizzleClip;
        private AudioClip cookDingClip;
        private AudioClip spoiledClip;
        private AudioClip boilBubbleClip;
        private AudioClip grillSearClip;
        private AudioClip knifeChopClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.loop = true;
            ambientSource.volume = 0.25f;

            chimeSource = gameObject.AddComponent<AudioSource>();
            chimeSource.playOnAwake = false;
            chimeSource.volume = 0.6f;

            GenerateAudioClips();
        }

        private void Start()
        {
            if (ambientStationClip != null)
            {
                ambientSource.clip = ambientStationClip;
                ambientSource.Play();
            }
        }

        private void GenerateAudioClips()
        {
            departureMelodyClip = CreateStationChimeClip();
            trainWhistleClip = CreateTrainWhistleClip();
            foodPlaceClip = CreateFoodPlaceClip();
            wrapClip = CreateWrapClip();
            cashClip = CreateCashClip();
            successClip = CreateSuccessClip();
            errorClip = CreateErrorClip();
            ambientStationClip = CreateAmbientStationClip();
            cookSizzleClip = CreateCookSizzleClip();
            cookDingClip = CreateCookDingClip();
            spoiledClip = CreateSpoiledClip();
            boilBubbleClip = CreateBoilBubbleClip();
            grillSearClip = CreateGrillSearClip();
            knifeChopClip = CreateKnifeChopClip();
        }

        public void PlayFoodPlaced()
        {
            if (foodPlaceClip != null && sfxSource != null)
                sfxSource.PlayOneShot(foodPlaceClip, 0.7f);
        }

        public void PlayBentoWrapped()
        {
            if (wrapClip != null && sfxSource != null)
                sfxSource.PlayOneShot(wrapClip, 0.85f);
        }

        public void PlayCashRegister()
        {
            if (cashClip != null && sfxSource != null)
                sfxSource.PlayOneShot(cashClip, 0.75f);
        }

        public void PlayStationChime()
        {
            if (departureMelodyClip != null && chimeSource != null)
                chimeSource.PlayOneShot(departureMelodyClip, 0.8f);
        }

        public void PlayTrainWhistle()
        {
            if (trainWhistleClip != null && sfxSource != null)
                sfxSource.PlayOneShot(trainWhistleClip, 0.5f);
        }

        public void PlaySuccess()
        {
            if (successClip != null && sfxSource != null)
                sfxSource.PlayOneShot(successClip, 0.8f);
        }

        public void PlayError()
        {
            if (errorClip != null && sfxSource != null)
                sfxSource.PlayOneShot(errorClip, 0.6f);
        }

        public void PlayCookSizzle()
        {
            if (cookSizzleClip != null && sfxSource != null)
                sfxSource.PlayOneShot(cookSizzleClip, 0.65f);
        }

        public void PlayCookDing()
        {
            if (cookDingClip != null && sfxSource != null)
                sfxSource.PlayOneShot(cookDingClip, 0.72f);
        }

        public void PlaySpoiled()
        {
            if (spoiledClip != null && sfxSource != null)
                sfxSource.PlayOneShot(spoiledClip, 0.65f);
        }

        public void PlayBoilBubble()
        {
            if (boilBubbleClip != null && sfxSource != null)
                sfxSource.PlayOneShot(boilBubbleClip, 0.65f);
        }

        public void PlayGrillSear()
        {
            if (grillSearClip != null && sfxSource != null)
                sfxSource.PlayOneShot(grillSearClip, 0.68f);
        }

        public void PlayKnifeChop()
        {
            if (knifeChopClip != null && sfxSource != null)
                sfxSource.PlayOneShot(knifeChopClip, 0.72f);
        }

        public void PlayStationStart(CookingStationType station)
        {
            switch (station)
            {
                case CookingStationType.BoilingStove: PlayBoilBubble(); break;
                case CookingStationType.CharcoalGrill: PlayGrillSear(); break;
                case CookingStationType.CuttingStation: PlayKnifeChop(); break;
                default: PlayCookSizzle(); break;
            }
        }

        public void SetMute(bool muted)
        {
            sfxSource.mute = muted;
            ambientSource.mute = muted;
            chimeSource.mute = muted;
        }

        // --- Procedural Generation Methods ---

        // Authentic Japanese Train Station Chime (E.g. Shinjuku / Tokyo departure melody style: Do-Sol-Mi-Re-Do-Sol-Do)
        private AudioClip CreateStationChimeClip()
        {
            int sampleRate = 44100;
            // Notes frequencies in Hz: C5=523.25, E5=659.25, G5=783.99, A5=880, B5=987.77, C6=1046.5
            float[] notes = { 523.25f, 659.25f, 783.99f, 659.25f, 880.0f, 783.99f, 1046.5f };
            float noteDuration = 0.28f;
            int totalSamples = (int)(sampleRate * (notes.Length * noteDuration + 0.8f));
            float[] samples = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int startIdx = (int)(n * noteDuration * sampleRate);
                int noteSamples = (int)(sampleRate * 0.7f); // let it ring out with decay

                for (int i = 0; i < noteSamples && (startIdx + i) < totalSamples; i++)
                {
                    float t = (float)i / sampleRate;
                    float decay = Mathf.Exp(-t * 3.5f); // bell-like decay
                    // Bell harmonics: fundamental + 2nd + 3rd harmonic
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f +
                                 Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f +
                                 Mathf.Sin(2f * Mathf.PI * freq * 3.01f * t) * 0.15f;
                    samples[startIdx + i] += wave * decay * 0.22f;
                }
            }

            AudioClip clip = AudioClip.Create("StationChime", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateTrainWhistleClip()
        {
            int sampleRate = 44100;
            float duration = 1.4f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            float f1 = 440f; // A4
            float f2 = 554.37f; // C#5 (Major chord whistle)
            float f3 = 659.25f; // E5

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                // Envelope: smooth rise, sustain, decay
                float env = 0f;
                if (t < 0.2f) env = t / 0.2f;
                else if (t < 1.0f) env = 1f;
                else env = Mathf.Max(0f, 1f - (t - 1.0f) / 0.4f);

                // Slight pitch vibrato
                float vib = 1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 5.5f * t);

                float wave = (Mathf.Sin(2f * Mathf.PI * f1 * vib * t) +
                              Mathf.Sin(2f * Mathf.PI * f2 * vib * t) * 0.8f +
                              Mathf.Sin(2f * Mathf.PI * f3 * vib * t) * 0.6f) / 2.4f;

                // Add breathy noise
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.12f;

                samples[i] = (wave + noise) * env * 0.3f;
            }

            AudioClip clip = AudioClip.Create("TrainWhistle", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateFoodPlaceClip()
        {
            int sampleRate = 44100;
            float duration = 0.14f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * 35f);
                // Warm wooden tap + squishy food placement
                float pitch = 220f - t * 400f;
                float wave = Mathf.Sin(2f * Mathf.PI * Mathf.Max(60f, pitch) * t);
                float click = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.4f;
                samples[i] = (wave * 0.6f + click) * decay * 0.6f;
            }

            AudioClip clip = AudioClip.Create("FoodPlace", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateWrapClip()
        {
            int sampleRate = 44100;
            float duration = 0.35f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Sin(t / duration * Mathf.PI);
                // Paper crinkling & wooden snap
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.5f;
                float snap = Mathf.Sin(2f * Mathf.PI * 480f * t) * Mathf.Exp(-t * 20f) * 0.5f;
                samples[i] = (noise * env * 0.35f + snap) * 0.5f;
            }

            AudioClip clip = AudioClip.Create("WrapBento", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateCashClip()
        {
            int sampleRate = 44100;
            float duration = 0.4f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            float[] freqs = { 1760f, 2637f }; // High brass coin ring

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * 9f);
                float wave = (Mathf.Sin(2f * Mathf.PI * freqs[0] * t) + Mathf.Sin(2f * Mathf.PI * freqs[1] * t)) * 0.5f;
                samples[i] = wave * decay * 0.4f;
            }

            AudioClip clip = AudioClip.Create("CashCoin", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateSuccessClip()
        {
            int sampleRate = 44100;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f }; // C major arpeggio
            float noteDur = 0.1f;
            int totalSamples = (int)(sampleRate * 0.6f);
            float[] samples = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(n * noteDur * sampleRate);
                for (int i = 0; i < sampleRate * 0.3f && (start + i) < totalSamples; i++)
                {
                    float t = (float)i / sampleRate;
                    float decay = Mathf.Exp(-t * 8f);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * t);
                    samples[start + i] += wave * decay * 0.25f;
                }
            }

            AudioClip clip = AudioClip.Create("Success", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateErrorClip()
        {
            int sampleRate = 44100;
            float duration = 0.25f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * 12f);
                // Low buzzer wave
                float wave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 130f * t));
                samples[i] = wave * decay * 0.25f;
            }

            AudioClip clip = AudioClip.Create("Error", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateAmbientStationClip()
        {
            int sampleRate = 44100;
            float duration = 5.0f; // 5-second seamless loop
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                // Deep low mechanical drone
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.08f +
                              Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.04f;
                // Rhythmic train wheel chug (chug-chug ... chug-chug)
                float tempo = 2.0f;
                float beat = Mathf.Repeat(t * tempo, 1.0f);
                float chug = 0f;
                if (beat < 0.15f) chug = Mathf.Sin(beat / 0.15f * Mathf.PI) * (UnityEngine.Random.value * 2f - 1f) * 0.05f;
                else if (beat > 0.25f && beat < 0.40f) chug = Mathf.Sin((beat - 0.25f) / 0.15f * Mathf.PI) * (UnityEngine.Random.value * 2f - 1f) * 0.04f;

                // Soft pink noise background
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.015f;

                samples[i] = drone + chug + noise;
            }

            AudioClip clip = AudioClip.Create("AmbientStation", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateCookSizzleClip()
        {
            int sampleRate = 44100;
            float duration = 0.38f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];
            float smooth = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                float raw = UnityEngine.Random.value * 2f - 1f;
                smooth = Mathf.Lerp(smooth, raw, 0.35f);
                float crackle = Mathf.Abs(raw) > 0.88f ? raw * 0.55f : 0f;
                samples[i] = (smooth * 0.35f + crackle * 0.25f) * env * 0.6f;
            }

            AudioClip clip = AudioClip.Create("CookSizzle", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateCookDingClip()
        {
            int sampleRate = 44100;
            float duration = 0.45f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];
            float[] freqs = { 1318.5f, 1760f }; // E6 -> A6 crisp kitchen timer ding

            for (int n = 0; n < freqs.Length; n++)
            {
                int start = (int)(n * 0.08f * sampleRate);
                for (int i = 0; i < sampleRate * 0.32f && (start + i) < totalSamples; i++)
                {
                    float t = (float)i / sampleRate;
                    float decay = Mathf.Exp(-t * 8f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freqs[n] * t) * 0.7f
                               + Mathf.Sin(2f * Mathf.PI * freqs[n] * 2f * t) * 0.2f;
                    samples[start + i] += wave * decay * 0.28f;
                }
            }

            AudioClip clip = AudioClip.Create("CookDing", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateSpoiledClip()
        {
            int sampleRate = 44100;
            float duration = 0.35f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float p = t / duration;
                float freq = Mathf.Lerp(210f, 95f, p);
                float env = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);
                float tri = 2f * Mathf.Abs(2f * Mathf.Repeat(freq * t, 1f) - 1f) - 1f;
                float saw = 2f * Mathf.Repeat(freq * 1.04f * t, 1f) - 1f;
                samples[i] = (tri * 0.55f + saw * 0.45f) * env * 0.28f;
            }

            AudioClip clip = AudioClip.Create("SpoiledBuzz", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateBoilBubbleClip()
        {
            int sampleRate = 44100;
            float duration = 0.42f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];
            float[] bubbleStarts = { 0.02f, 0.11f, 0.21f, 0.30f };
            float[] baseFreqs = { 260f, 320f, 290f, 360f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float steam = (UnityEngine.Random.value * 2f - 1f) * 0.05f * Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                float pop = 0f;
                for (int b = 0; b < bubbleStarts.Length; b++)
                {
                    float bt = t - bubbleStarts[b];
                    if (bt >= 0f && bt < 0.08f)
                    {
                        float p = bt / 0.08f;
                        float freq = Mathf.Lerp(baseFreqs[b], baseFreqs[b] + 210f, p);
                        pop += Mathf.Sin(2f * Mathf.PI * freq * bt) * Mathf.Exp(-bt * 38f) * 0.34f;
                    }
                }
                samples[i] = (pop + steam) * 0.65f;
            }

            AudioClip clip = AudioClip.Create("BoilBubble", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateGrillSearClip()
        {
            int sampleRate = 44100;
            float duration = 0.40f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];
            float prev = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * Mathf.Exp(-t * 2.2f);
                float raw = UnityEngine.Random.value * 2f - 1f;
                float hp = raw - prev * 0.65f;
                prev = raw;
                float flare = Mathf.Abs(raw) > 0.82f ? raw * 0.55f : 0f;
                samples[i] = (hp * 0.42f + flare * 0.32f) * env * 0.7f;
            }

            AudioClip clip = AudioClip.Create("GrillSear", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateKnifeChopClip()
        {
            int sampleRate = 44100;
            float duration = 0.36f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];
            float[] chopTimes = { 0.00f, 0.11f, 0.22f };

            for (int c = 0; c < chopTimes.Length; c++)
            {
                int start = (int)(chopTimes[c] * sampleRate);
                int chopLen = (int)(0.09f * sampleRate);
                for (int i = 0; i < chopLen && (start + i) < totalSamples; i++)
                {
                    float t = (float)i / sampleRate;
                    float thud = Mathf.Sin(2f * Mathf.PI * (190f - t * 600f) * t) * Mathf.Exp(-t * 65f) * 0.55f;
                    float slice = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-t * 140f) * 0.45f;
                    samples[start + i] += (thud + slice) * 0.7f;
                }
            }

            AudioClip clip = AudioClip.Create("KnifeChop", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
