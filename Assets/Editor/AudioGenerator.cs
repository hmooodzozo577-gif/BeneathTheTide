using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Synthesises the placeholder audio (ambience, music pads, mechanical and UI sounds) as WAV files under
    /// Assets/Audio and wires them into the AudioLibrary asset. Replace any WAV with final audio and keep the name.
    /// </summary>
    public static class AudioGenerator
    {
        const int Rate = 22050;

        static readonly System.Random Rng = new System.Random(2024);

        /// <summary>Rewrites only the music clips (original compositions, see <see cref="Song"/>) and re-links the audio library.</summary>
        public static void GenerateMusicOnly()
        {
            WriteMusic();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildLibrary();
        }

        static void WriteMusic()
        {
            Write("music_menu", Song(48f, 0));
            Write("music_stage1", Song(48f, 1));
            Write("music_stage2", Song(48f, 2));
            Write("music_stage3", Song(48f, 3));
            Write("ending_restore", Song(48f, 4));
            Write("ending_seal", Song(48f, 5));
        }

        public static void GenerateAll()
        {
            Write("ambience", Ambience());
            Write("rumble", Rumble());
            WriteMusic();

            Write("swim", Swim());
            Write("interact", Blip(new[] { 523f, 784f }, 0.2f, 0.35f));
            Write("ring_turn", RingTurn());
            Write("mech_move", Grind(1.3f, 300f, 70f, 0.5f));
            Write("activate", Rise(0.7f, 200f, 640f));
            Write("solve", Arpeggio(new[] { 523.3f, 659.3f, 784f, 1046.5f }, 0.2f));
            Write("wrong", Buzz());
            Write("gate_open", GateOpen());
            Write("checkpoint", Blip(new[] { 659f, 988f, 1318f }, 0.9f, 0.3f));
            Write("ui_click", Blip(new[] { 1200f }, 0.06f, 0.3f));
            Write("stage_complete", Pad(3.4f, new[] { 130.8f, 196f, 261.6f, 392f, 523.3f }, 0.2f, 7, false));
            Write("discovery", Blip(new[] { 880f, 1318f, 1760f }, 1.0f, 0.3f));
            Write("valve_open", Valve(true));
            Write("valve_close", Valve(false));
            Write("bubble", Bubble());

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildLibrary();
        }

        // ------------------------------------------------------------------------------------------- plumbing

        static void Write(string clipName, float[] samples)
        {
            string assetPath = "Assets/Audio/" + clipName + ".wav";
            string full = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));

            float peak = 0.0001f;
            foreach (var s in samples) peak = Mathf.Max(peak, Mathf.Abs(s));
            float gain = Mathf.Min(1f, 0.85f / peak);

            using (var fs = new FileStream(full, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(Rate);
                w.Write(Rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                foreach (var s in samples) w.Write((short)(Mathf.Clamp(s * gain, -1f, 1f) * 32767f));
            }
        }

        static void BuildLibrary()
        {
            Directory.CreateDirectory(Path.GetFullPath("Assets/Resources"));
            const string path = "Assets/Resources/AudioLibrary.asset";
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(path);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, path);
            }

            lib.ambience = Clip("ambience");
            lib.rumble = Clip("rumble");
            lib.musicMenu = Clip("music_menu");
            lib.musicStage = new[] { Clip("music_stage1"), Clip("music_stage2"), Clip("music_stage3") };
            lib.musicEndingRestore = Clip("ending_restore");
            lib.musicEndingSeal = Clip("ending_seal");
            lib.swim = Clip("swim");
            lib.interact = Clip("interact");
            lib.ringTurn = Clip("ring_turn");
            lib.mechMove = Clip("mech_move");
            lib.activate = Clip("activate");
            lib.solve = Clip("solve");
            lib.wrong = Clip("wrong");
            lib.gateOpen = Clip("gate_open");
            lib.checkpoint = Clip("checkpoint");
            lib.uiClick = Clip("ui_click");
            lib.stageComplete = Clip("stage_complete");
            lib.discovery = Clip("discovery");
            lib.valveOpen = Clip("valve_open");
            lib.valveClose = Clip("valve_close");
            lib.bubble = Clip("bubble");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
        }

        static AudioClip Clip(string clipName) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + clipName + ".wav");

        // ------------------------------------------------------------------------------------------- original music

        struct SongStyle
        {
            public float tonic;      // Hz
            public float[] mode;     // semitones above the tonic
            public int[] chords;     // scale degrees of the pad roots, one per quarter of the piece
            public float voice;      // loudness of the wordless voice
            public float bells;      // loudness of the glassy bells
            public float droneLevel;
            public float rest;       // average silence between phrases, seconds
        }

        static SongStyle StyleFor(int variant)
        {
            switch (variant)
            {
                case 1: // stage 1: open and curious (D Dorian, voice an octave up)
                    return new SongStyle { tonic = 146.83f, mode = new[] { 0f, 2f, 3f, 5f, 7f, 9f, 10f }, chords = new[] { 0, 3, 5, 4 }, voice = 0.9f, bells = 0.5f, droneLevel = 0.5f, rest = 1.6f };
                case 2: // stage 2: darker and more mechanical (B Phrygian)
                    return new SongStyle { tonic = 123.47f, mode = new[] { 0f, 1f, 3f, 5f, 7f, 8f, 10f }, chords = new[] { 0, 1, 0, 5 }, voice = 0.7f, bells = 0.35f, droneLevel = 0.8f, rest = 2.2f };
                case 3: // stage 3: grave and strange (A harmonic minor)
                    return new SongStyle { tonic = 110f, mode = new[] { 0f, 2f, 3f, 5f, 7f, 8f, 11f }, chords = new[] { 0, 5, 3, 4 }, voice = 0.85f, bells = 0.45f, droneLevel = 0.9f, rest = 1.8f };
                case 4: // ending A: the city wakes (D Lydian, brighter, fuller)
                    return new SongStyle { tonic = 146.83f, mode = new[] { 0f, 2f, 4f, 6f, 7f, 9f, 11f }, chords = new[] { 0, 4, 1, 4 }, voice = 1f, bells = 0.8f, droneLevel = 0.4f, rest = 1.2f };
                case 5: // ending B: the city sleeps (D Phrygian, almost nothing)
                    return new SongStyle { tonic = 110f, mode = new[] { 0f, 1f, 3f, 5f, 7f, 8f, 10f }, chords = new[] { 0, 0, 5, 0 }, voice = 0.5f, bells = 0.15f, droneLevel = 1f, rest = 3.4f };
                default: // menu: calm and mysterious (D Dorian)
                    return new SongStyle { tonic = 110f, mode = new[] { 0f, 2f, 3f, 5f, 7f, 9f, 10f }, chords = new[] { 0, 5, 3, 4 }, voice = 0.8f, bells = 0.4f, droneLevel = 0.6f, rest = 2.2f };
            }
        }

        static float Semitones(float tonic, float[] mode, int degree)
        {
            int count = mode.Length;
            int octave = Mathf.FloorToInt(degree / (float)count);
            int step = ((degree % count) + count) % count;
            return tonic * Mathf.Pow(2f, (mode[step] + 12f * octave) / 12f);
        }

        /// <summary>
        /// An original piece (not a recording and not taken from any film): a slow, wordless, voice-like melody floating over a
        /// drone and soft pads, with sparse glassy bells, a slow tide of filtered noise and a long reverb. The six variants change
        /// mode, register and density. It loops: both ends fade through silence.
        /// </summary>
        static float[] Song(float seconds, int variant)
        {
            var st = StyleFor(variant);
            int n = (int)(seconds * Rate);
            var mix = new float[n];
            var rng = new System.Random(900 + variant);

            // drone: tonic and fifth, slowly swelling
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (0.045f * t + variant * 0.1f));
                float d = Mathf.Sin(2f * Mathf.PI * st.tonic * 0.5f * t) + 0.55f * Mathf.Sin(2f * Mathf.PI * st.tonic * 0.75f * t);
                mix[i] += 0.22f * st.droneLevel * swell * d;
            }

            // pads: one triad per quarter, overlapping with long fades
            float quarter = seconds / st.chords.Length;
            for (int c = 0; c < st.chords.Length; c++)
            {
                float start = c * quarter - 1.5f;
                float length = quarter + 3f;
                int root = st.chords[c];
                int[] triad = { root, root + 2, root + 4, root + 6 };
                foreach (int degree in triad)
                {
                    float f = Semitones(st.tonic, st.mode, degree);
                    for (int detune = -1; detune <= 1; detune += 2)
                    {
                        float fd = f * Mathf.Pow(2f, detune * 3f / 1200f);
                        int s0 = Mathf.Max(0, Mathf.RoundToInt(start * Rate));
                        int s1 = Mathf.Min(n, Mathf.RoundToInt((start + length) * Rate));
                        for (int i = s0; i < s1; i++)
                        {
                            float tn = (i / (float)Rate - start) / length;
                            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(tn));
                            env *= env;
                            mix[i] += 0.035f * env * Mathf.Sin(2f * Mathf.PI * fd * (i / (float)Rate));
                        }
                    }
                }
            }

            // the voice: a few long notes with glides, vibrato and a vowel-like spectrum, as a small ensemble
            float voiceBase = variant == 1 || variant == 4 ? st.tonic * 4f : st.tonic * 2f;
            float time = 1.5f + (float)rng.NextDouble();
            int degreeNow = 4 + (variant % 2);
            float prevFreq = 0f;
            while (time < seconds - 4f)
            {
                int[] steps = { -2, -1, -1, 1, 1, 2, 3 };
                degreeNow = Mathf.Clamp(degreeNow + steps[rng.Next(steps.Length)], 0, 9);
                float dur = 3f + (float)rng.NextDouble() * 3.2f;
                float f = voiceBase * Semitones(1f, st.mode, degreeNow) / 1f;
                AddVoiceNote(mix, time, dur, f, prevFreq, 0.11f * st.voice);
                prevFreq = f;
                time += dur * 0.78f + st.rest * (0.4f + (float)rng.NextDouble());
            }

            // bells: soft high notes at irregular moments
            float bellTime = 3f + (float)rng.NextDouble() * 2f;
            while (bellTime < seconds - 3f)
            {
                float f = st.tonic * 4f * Semitones(1f, st.mode, rng.Next(0, 7));
                AddBell(mix, bellTime, f, 0.06f * st.bells);
                bellTime += 3.5f + (float)rng.NextDouble() * 5f;
            }

            // the tide: slowly swelling filtered noise
            var tide = LowPass(Noise(n), 380f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                mix[i] += tide[i] * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.07f * t + variant)) * 0.5f;
            }

            mix = Reverb(mix, 0.6f);

            // loop: pass through silence at both ends
            int fade = Rate * 3 / 2;
            for (int i = 0; i < fade && i < n; i++)
            {
                float k = Mathf.SmoothStep(0f, 1f, i / (float)fade);
                mix[i] *= k;
                mix[n - 1 - i] *= k;
            }
            return mix;
        }

        static void AddVoiceNote(float[] mix, float start, float duration, float freq, float fromFreq, float level)
        {
            int n = mix.Length;
            int s0 = Mathf.Max(0, Mathf.RoundToInt(start * Rate));
            int s1 = Mathf.Min(n, Mathf.RoundToInt((start + duration) * Rate));
            if (s1 <= s0) return;

            // formant weights for an open "ah": peaks near 800, 1250 and 2700 Hz
            const int Harmonics = 14;
            var weight = new float[Harmonics + 1];
            for (int h = 1; h <= Harmonics; h++)
            {
                float fh = h * freq;
                float g = Mathf.Exp(-Mathf.Pow((fh - 800f) / 240f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((fh - 1250f) / 280f, 2f))
                          + 0.25f * Mathf.Exp(-Mathf.Pow((fh - 2700f) / 420f, 2f)) + 0.08f;
                weight[h] = fh > 9000f ? 0f : g / Mathf.Pow(h, 0.7f); // nothing above 9 kHz: the clip's rate is 22 kHz
            }

            float[] detunes = { 0f, 6f, -7f };
            float[] vibratoPhase = { 0f, 1.7f, 3.1f };
            for (int v = 0; v < detunes.Length; v++)
            {
                double phase = 0.0;
                float baseFreq = freq * Mathf.Pow(2f, detunes[v] / 1200f);
                for (int i = s0; i < s1; i++)
                {
                    float tn = i / (float)Rate - start;
                    float glide = fromFreq > 0f ? Mathf.Lerp(fromFreq, freq, Mathf.SmoothStep(0f, 1f, tn / 0.5f)) / freq : 1f;
                    float vib = 1f + 0.0065f * Mathf.Sin(2f * Mathf.PI * 5.2f * tn + vibratoPhase[v]) * Mathf.Clamp01((tn - 0.4f) / 1.2f);
                    phase += 2.0 * Mathf.PI * baseFreq * glide * vib / Rate;
                    if (phase > 2.0 * Mathf.PI) phase -= 2.0 * Mathf.PI; // keep the argument small so float sin stays accurate
                    float sample = 0f;
                    for (int h = 1; h <= Harmonics; h++) sample += weight[h] * Mathf.Sin((float)(phase * h));

                    float attack = Mathf.SmoothStep(0f, 1f, tn / 0.8f);
                    float release = Mathf.SmoothStep(0f, 1f, (duration - tn) / 1.5f);
                    mix[i] += level * 0.33f * attack * release * sample;
                }
            }
        }

        static void AddBell(float[] mix, float start, float freq, float level)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int s1 = Mathf.Min(mix.Length, s0 + Rate * 4);
            for (int i = s0; i < s1; i++)
            {
                float t = (i - s0) / (float)Rate;
                float env = Mathf.Exp(-t * 1.3f) * Mathf.Clamp01(t / 0.01f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t);
                mix[i] += level * env * s;
            }
        }

        static float[] Reverb(float[] input, float wet)
        {
            int[] delays = { 1553, 1867, 2297, 2633, 3203, 3917 };
            float[] feedback = { 0.80f, 0.79f, 0.78f, 0.77f, 0.76f, 0.75f };
            var tail = new float[input.Length];
            for (int c = 0; c < delays.Length; c++)
            {
                var buffer = new float[delays[c]];
                int index = 0;
                for (int i = 0; i < input.Length; i++)
                {
                    float output = buffer[index];
                    buffer[index] = input[i] + output * feedback[c];
                    tail[i] += output;
                    index = (index + 1) % delays[c];
                }
            }
            var result = new float[input.Length];
            for (int i = 0; i < input.Length; i++) result[i] = input[i] * (1f - 0.35f * wet) + tail[i] * wet / delays.Length * 2.2f;
            return result;
        }

        // ------------------------------------------------------------------------------------------- DSP helpers

        static float[] Noise(int length)
        {
            var buf = new float[length];
            for (int i = 0; i < length; i++) buf[i] = (float)(Rng.NextDouble() * 2.0 - 1.0);
            return buf;
        }

        static float[] LowPass(float[] input, float cutoffHz)
        {
            var output = new float[input.Length];
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / Rate;
            float a = dt / (rc + dt);
            float y = 0f;
            for (int i = 0; i < input.Length; i++)
            {
                y += a * (input[i] - y);
                output[i] = y;
            }
            return output;
        }

        static float[] Loopable(float[] source, int length, int fade)
        {
            var output = new float[length];
            for (int i = 0; i < length; i++) output[i] = source[i];
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                output[i] = source[i] * t + source[length + i] * (1f - t);
            }
            return output;
        }

        static float Env(float t, float duration, float attack, float release)
        {
            float a = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
            float r = release > 0f ? Mathf.Clamp01((duration - t) / release) : 1f;
            return a * r;
        }

        // ------------------------------------------------------------------------------------------- recipes

        static float[] Ambience()
        {
            const float seconds = 12f;
            int n = (int)(seconds * Rate);
            int fade = Rate;
            var noise = LowPass(Noise(n + fade), 380f);
            var hiss = LowPass(Noise(n + fade), 1800f);
            var source = new float[n + fade];
            for (int i = 0; i < source.Length; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f);
                source[i] = noise[i] * 0.9f * swell + hiss[i] * 0.05f;
            }
            var loop = Loopable(source, n, fade);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                loop[i] += 0.045f * Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.03f * Mathf.Sin(2f * Mathf.PI * 82.5f * t + 1f);
            }
            return loop;
        }

        static float[] Rumble()
        {
            const float seconds = 4f;
            int n = (int)(seconds * Rate);
            int fade = Rate / 2;
            var noise = LowPass(Noise(n + fade), 110f);
            var loop = Loopable(noise, n, fade);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float wobble = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                loop[i] = (loop[i] * 3.2f + 0.25f * Mathf.Sin(2f * Mathf.PI * 38f * t) + 0.18f * Mathf.Sin(2f * Mathf.PI * 47f * t)) * wobble;
            }
            return loop;
        }

        /// <summary>Slow evolving pad. Frequencies are snapped to whole cycles so looping tracks join seamlessly.</summary>
        static float[] Pad(float seconds, float[] freqs, float sparkle, int seed, bool loop = true)
        {
            int n = (int)(seconds * Rate);
            var buf = new float[n];
            var rng = new System.Random(seed * 77);
            for (int k = 0; k < freqs.Length; k++)
            {
                float f = loop ? Mathf.Round(freqs[k] * seconds) / seconds : freqs[k];
                float tremRate = Mathf.Round((0.08f + 0.05f * k) * seconds) / seconds;
                float phase = (float)rng.NextDouble() * 6.28f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * tremRate * t + phase);
                    float tone = Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * t + 0.5f) + 0.12f * Mathf.Sin(2f * Mathf.PI * f * 3f * t);
                    buf[i] += tone * trem * 0.16f / Mathf.Sqrt(freqs.Length);
                }
            }

            // sparse bell-like notes
            int notes = Mathf.Max(3, (int)(seconds / 4f));
            for (int k = 0; k < notes; k++)
            {
                float start = (k + 0.4f + (float)rng.NextDouble() * 0.4f) / notes * (seconds - 3f);
                float f = freqs[rng.Next(0, freqs.Length)] * 2f;
                int s0 = (int)(start * Rate);
                for (int i = 0; i < Rate * 3 && s0 + i < n; i++)
                {
                    float t = i / (float)Rate;
                    buf[s0 + i] += sparkle * Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 1.6f) * Mathf.Clamp01(t * 60f);
                }
            }

            if (!loop)
            {
                for (int i = 0; i < n; i++) buf[i] *= Env(i / (float)Rate, seconds, 0.6f, 1.2f);
            }
            return buf;
        }

        static float[] Swim()
        {
            int n = (int)(0.5f * Rate);
            var noise = LowPass(Noise(n), 900f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                noise[i] *= Mathf.Sin(Mathf.PI * t / 0.5f) * 1.6f;
            }
            return noise;
        }

        static float[] Blip(float[] freqs, float seconds, float level)
        {
            int n = (int)(seconds * Rate);
            var buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float delay = k * 0.07f * Mathf.Min(1f, seconds);
                    if (t < delay) continue;
                    float lt = t - delay;
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * lt) * Mathf.Exp(-lt * (6f / Mathf.Max(0.05f, seconds)));
                }
                buf[i] = sum * level * Mathf.Clamp01(t * 400f);
            }
            return buf;
        }

        static float[] RingTurn()
        {
            int n = (int)(0.4f * Rate);
            var noise = LowPass(Noise(n), 1100f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float ratchet = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 22f * t));
                noise[i] = noise[i] * ratchet * Mathf.Exp(-t * 5f) * 2.4f;
                if (i < Rate / 20) noise[i] += 0.5f * Mathf.Sin(2f * Mathf.PI * 95f * t) * (1f - i / (Rate / 20f));
            }
            return noise;
        }

        static float[] Grind(float seconds, float cutoff, float rumbleHz, float level)
        {
            int n = (int)(seconds * Rate);
            var noise = LowPass(Noise(n), cutoff);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Env(t, seconds, 0.12f, 0.35f);
                float stutter = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 9f * t);
                noise[i] = (noise[i] * 3.5f * stutter + 0.35f * Mathf.Sin(2f * Mathf.PI * rumbleHz * t)) * env * level;
            }
            return noise;
        }

        static float[] Rise(float seconds, float from, float to)
        {
            int n = (int)(seconds * Rate);
            var buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                phase += 2f * Mathf.PI * f / Rate;
                buf[i] = (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2f)) * 0.3f * Env(t, seconds, 0.05f, 0.25f);
            }
            return buf;
        }

        static float[] Arpeggio(float[] notes, float step)
        {
            float total = step * notes.Length + 1.2f;
            int n = (int)(total * Rate);
            var buf = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int s0 = (int)(k * step * Rate);
                for (int i = 0; s0 + i < n; i++)
                {
                    float t = i / (float)Rate;
                    buf[s0 + i] += (Mathf.Sin(2f * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * t)) * Mathf.Exp(-t * 2.8f) * 0.28f * Mathf.Clamp01(t * 300f);
                }
            }
            return buf;
        }

        static float[] Buzz()
        {
            int n = (int)(0.4f * Rate);
            var buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 98f * t));
                float b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 104f * t));
                buf[i] = (a + b) * 0.12f * Env(t, 0.4f, 0.01f, 0.2f);
            }
            return LowPass(buf, 500f);
        }

        static float[] GateOpen()
        {
            float seconds = 4f;
            var grind = Grind(seconds, 420f, 52f, 0.55f);
            for (int k = 0; k < 6; k++)
            {
                int s0 = (int)((0.3f + k * 0.62f) * Rate);
                for (int i = 0; i < Rate / 6 && s0 + i < grind.Length; i++)
                {
                    float t = i / (float)Rate;
                    grind[s0 + i] += 0.4f * Mathf.Sin(2f * Mathf.PI * (70f - k * 4f) * t) * Mathf.Exp(-t * 20f);
                }
            }
            return grind;
        }

        static float[] Valve(bool open)
        {
            int n = (int)(0.55f * Rate);
            var noise = LowPass(Noise(n), open ? 1400f : 700f);
            var buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float creak = 0.15f * Mathf.Sin(2f * Mathf.PI * (open ? 180f + 220f * t : 360f - 200f * t) * t);
                buf[i] = (noise[i] * 1.8f * Mathf.Sin(Mathf.PI * t / 0.55f) + creak) * 0.7f;
                if (!open && t > 0.38f) buf[i] += 0.5f * Mathf.Sin(2f * Mathf.PI * 85f * (t - 0.38f)) * Mathf.Exp(-(t - 0.38f) * 25f);
            }
            return buf;
        }

        static float[] Bubble()
        {
            int n = (int)(0.14f * Rate);
            var buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(320f, 820f, t / 0.14f) / Rate;
                buf[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 18f) * 0.3f;
            }
            return buf;
        }
    }
}
