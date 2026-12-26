using UnityEngine;
using System.Collections.Generic;

// Makes all the sound effects with code, so you do not need any audio files.
// The sounds are built from filtered noise, resonances, formants and a small room reverb,
// so they sound like real wood, metal, breath and voices instead of plain beeps.
public static class SoundFX
{
    const int SR = 44100;
    const float PI2 = 6.2831853f;
    static Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static System.Random rnd = new System.Random(7);

    // Overall loudness of every sound effect. Lower it if the game still feels too loud.
    public const float Master = 0.8f;

    // sounds that have several versions, so they never sound exactly the same twice
    static Dictionary<string, int> variants = new Dictionary<string, int>
    {
        { "step", 5 }, { "creak", 3 }, { "whisper", 3 }, { "hiss", 2 }, { "meow", 2 },
        { "knock", 2 }, { "tick", 2 }, { "flap", 2 }, { "thud", 3 }, { "drip", 3 }, { "click", 2 },
        { "glass", 3 }, { "snap", 2 }, { "hinge", 2 }, { "drawer", 2 }, { "latch", 2 }, { "rummage", 2 }, { "shout", 3 }
    };
    static string[] single = { "pickup", "buzz", "unlock", "crash", "scare", "blink", "purr", "heartbeat", "win", "drone", "wind",
                               "kick", "bounce", "lampon", "crickets" };

    // Builds every sound at the start of the game so nothing stutters later.
    public static void Prewarm()
    {
        foreach (var kv in variants)
            for (int i = 0; i < kv.Value; i++) GetVariant(kv.Key, i);
        foreach (string s in single) GetVariant(s, 0);
    }

    public static void Play2D(AudioSource src, string name, float vol = 1f)
    {
        if (src != null) src.PlayOneShot(Get(name), vol * Master);
    }

    public static void Play3D(string name, Vector3 pos, float vol = 1f)
    {
        PlayAt(Get(name), pos, vol);
    }

    // like PlayClipAtPoint, but the sound fades out naturally with distance and has a little pitch variation
    static AudioSource PlayAt(AudioClip clip, Vector3 pos, float vol)
    {
        GameObject go = new GameObject("SFX " + clip.name);
        go.transform.position = pos;
        AudioSource a = go.AddComponent<AudioSource>();
        a.clip = clip;
        a.volume = vol * Master;
        a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Logarithmic;
        a.minDistance = 2f;
        a.maxDistance = 26f;
        a.pitch = Random.Range(0.95f, 1.05f);
        a.Play();
        Object.Destroy(go, clip.length / a.pitch + 0.2f);
        return a;
    }

    public static AudioClip Get(string name)
    {
        int n;
        if (variants.TryGetValue(name, out n)) return GetVariant(name, Random.Range(0, n));
        return GetVariant(name, 0);
    }

    static AudioClip GetVariant(string name, int v)
    {
        string key = name + "#" + v;
        AudioClip c;
        if (cache.TryGetValue(key, out c) && c != null) return c;
        rnd = new System.Random(1000 + v * 37 + name.Length * 101 + name[0]);
        c = Build(name, v);
        cache[key] = c;
        return c;
    }

    // ------------------------------------------------------------------
    //  tools
    // ------------------------------------------------------------------
    static float Noise() { return (float)(rnd.NextDouble() * 2.0 - 1.0); }
    static float Rand(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

    // simple resonant filter (biquad): band-pass, low-pass or high-pass
    class Filter
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        public Filter Band(float f, float q) { Set(0, f, q); return this; }
        public Filter Low(float f, float q = 0.7f) { Set(1, f, q); return this; }
        public Filter High(float f, float q = 0.7f) { Set(2, f, q); return this; }
        public void Set(int type, float f, float q)
        {
            f = Mathf.Clamp(f, 20f, SR * 0.45f);
            float w = PI2 * f / SR;
            float cw = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q);
            float a0 = 1f + al;
            if (type == 0) { b0 = al / a0; b1 = 0; b2 = -al / a0; }
            else if (type == 1) { b0 = (1f - cw) / 2f / a0; b1 = (1f - cw) / a0; b2 = b0; }
            else { b0 = (1f + cw) / 2f / a0; b1 = -(1f + cw) / a0; b2 = b0; }
            a1 = -2f * cw / a0;
            a2 = (1f - al) / a0;
        }
        public float P(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    // a sine that glides from f0 down (or up) to f1 - the body of every thump
    static float Chirp(float t, float f0, float f1, float rate)
    {
        float phase = f1 * t + (f0 - f1) * (1f - Mathf.Exp(-rate * t)) / rate;
        return Mathf.Sin(PI2 * phase);
    }

    static float Env(float t, float attack, float decay)
    {
        return Mathf.Min(1f, t / Mathf.Max(0.0001f, attack)) * Mathf.Exp(-t / decay);
    }

    // a clip made of many tiny ringing "tings" (glass, metal) - strikes: time, frequency, loudness
    static void Ring(float[] d, float start, float freq, float amp, float decay, float inharm)
    {
        int s = (int)(start * SR);
        for (int i = s; i < d.Length; i++)
        {
            float t = (i - s) / (float)SR;
            float e = Mathf.Exp(-t / decay);
            if (e < 0.001f) break;
            float v = Mathf.Sin(PI2 * freq * t) + 0.5f * Mathf.Sin(PI2 * freq * (1f + inharm * 1.42f) * t) + 0.25f * Mathf.Sin(PI2 * freq * (1f + inharm * 2.9f) * t);
            d[i] += v * amp * e * Mathf.Min(1f, t * 3000f);
        }
    }

    // small room echo (Schroeder reverb)
    static void Reverb(float[] d, float wet, float feedback)
    {
        int[] cd = { 1557, 1617, 1491, 1422, 1277, 1356 };
        float[] dry = (float[])d.Clone();
        float[] sum = new float[d.Length];
        foreach (int dl in cd)
        {
            float[] buf = new float[dl];
            int idx = 0;
            float damp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float o = buf[idx];
                damp += (o - damp) * 0.35f;          // each echo gets darker, like a real room
                buf[idx] = dry[i] + damp * feedback;
                idx = (idx + 1) % dl;
                sum[i] += o;
            }
        }
        // two all-pass filters make the echoes smoother
        int[] ad = { 225, 556 };
        foreach (int dl in ad)
        {
            float[] buf = new float[dl];
            int idx = 0;
            for (int i = 0; i < sum.Length; i++)
            {
                float bo = buf[idx];
                float inp = sum[i];
                float o = -inp + bo;
                buf[idx] = inp + bo * 0.5f;
                sum[i] = o;
                idx = (idx + 1) % dl;
            }
        }
        for (int i = 0; i < d.Length; i++) d[i] = dry[i] + sum[i] * wet * 0.25f;
    }

    // seconds = length of the sound, tail = extra time for the echo to fade
    static AudioClip Make(string name, float seconds, System.Func<float, float, float> f,
                          float peak = 0.8f, float reverb = 0f, float tail = 0f, float fb = 0.8f, float lp = 0f)
    {
        int n = (int)(SR * seconds);
        int total = n + (int)(SR * tail);
        float[] d = new float[total];
        for (int i = 0; i < n; i++) d[i] = f(i / (float)SR, i / (float)n);
        return Finish(name, d, peak, reverb, fb, lp);
    }

    // like Make, but you fill the array yourself
    static AudioClip MakeRaw(string name, float seconds, float tail, System.Action<float[]> fill,
                             float peak = 0.8f, float reverb = 0f, float fb = 0.8f, float lp = 0f)
    {
        float[] d = new float[(int)(SR * (seconds + tail))];
        fill(d);
        return Finish(name, d, peak, reverb, fb, lp);
    }

    static AudioClip Finish(string name, float[] d, float peak, float reverb, float fb, float lp)
    {
        // remove any click at the very start / end
        int fade = 200;
        for (int i = 0; i < fade && i < d.Length; i++) d[i] *= i / (float)fade;

        if (reverb > 0f) Reverb(d, reverb, fb);

        // optional soft low-pass: takes the harsh, digital edge off the sound
        if (lp > 0f)
        {
            float a = 1f - Mathf.Exp(-PI2 * lp / SR), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        for (int i = 0; i < fade && i < d.Length; i++) d[d.Length - 1 - i] *= i / (float)fade;

        float max = 0.0001f;
        for (int i = 0; i < d.Length; i++) { if (float.IsNaN(d[i])) d[i] = 0f; max = Mathf.Max(max, Mathf.Abs(d[i])); }
        float g = peak / max;
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i] * g, -1f, 1f);

        AudioClip clip = AudioClip.Create(name, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }

    // soft saturation: makes sounds fatter and more natural
    static float Soft(float x) { return (float)System.Math.Tanh(x); }

    // ------------------------------------------------------------------
    //  the sounds
    //  (every sound is a little quieter and darker than a plain synth, so the house
    //   feels real and heavy without being noisy)
    // ------------------------------------------------------------------
    static AudioClip Build(string name, int v)
    {
        switch (name)
        {
            // ---------- footstep on old wooden boards: boot heel, hollow floor, a soft toe tap ----------
            case "step":
            {
                float pitch = Rand(0.85f, 1.2f);
                float m1 = Rand(140f, 210f) * pitch, m2 = Rand(300f, 420f) * pitch, m3 = Rand(620f, 820f) * pitch;
                Filter heel = new Filter().Low(Rand(380f, 650f), 0.7f);
                Filter tap = new Filter().Band(Rand(900f, 1500f), 1.4f);
                Filter toeF = new Filter().Band(Rand(700f, 1100f), 1f);
                float toeAt = Rand(0.075f, 0.11f);
                bool groan = v >= 3;                                        // some steps make the board complain a little
                float gf = Rand(190f, 260f);
                return Make(name, 0.36f, (t, p) =>
                {
                    float n = Noise();
                    float thud = Chirp(t, 125f * pitch, 62f * pitch, 45f) * Mathf.Exp(-t * 34f);
                    float body = heel.P(n) * Mathf.Exp(-t * 55f) * 3.2f;
                    float knock = tap.P(n) * Mathf.Exp(-t * 150f) * 1.2f;
                    float boards = (Mathf.Sin(PI2 * m1 * t) * 0.34f * Mathf.Exp(-t * 15f)
                                  + Mathf.Sin(PI2 * m2 * t) * 0.18f * Mathf.Exp(-t * 22f)
                                  + Mathf.Sin(PI2 * m3 * t) * 0.07f * Mathf.Exp(-t * 32f));
                    float t2 = t - toeAt;
                    float toe = t2 > 0f ? (toeF.P(n) * 1.4f + Chirp(t2, 90f, 60f, 40f) * 0.4f) * Mathf.Exp(-t2 * 55f) * 0.35f : 0f;
                    float g = groan ? Mathf.Sin(PI2 * (gf + 40f * t) * t) * 0.08f * Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 60f) : 0f;
                    return thud * 0.9f + body * 0.8f + knock * 0.35f + boards + toe + g;
                }, 0.5f, 0.3f, 0.25f, 0.7f, 4500f);
            }

            // ---------- picking something up: cloth rustle + a small dull knock ----------
            case "pickup":
            {
                Filter rustle = new Filter().Band(2600f, 0.7f);
                Filter rustle2 = new Filter().High(1200f);
                return MakeRaw(name, 0.2f, 0.7f, d =>
                {
                    for (int i = 0; i < (int)(0.2f * SR); i++)
                    {
                        float t = i / (float)SR;
                        float e = Mathf.Pow(Mathf.Sin(Mathf.PI * t / 0.2f), 1.5f) * (0.55f + 0.45f * Mathf.Sin(PI2 * 31f * t));
                        float n = Noise();
                        d[i] = (rustle.P(n) * 1.4f + rustle2.P(n) * 0.3f) * e * 0.3f;
                    }
                    Ring(d, 0.1f, 940f, 0.16f, 0.2f, 0.12f);
                    Ring(d, 0.1f, 1480f, 0.05f, 0.12f, 0.12f);
                }, 0.4f, 0.25f, 0.7f, 0f);
            }

            // ---------- flashlight switch: dull plastic click-clack ----------
            case "click":
            {
                float f = v == 0 ? 1900f : 1600f;
                Filter hf = new Filter().Band(f, 2f);
                Filter body = new Filter().Band(700f, 3f);
                return Make(name, 0.12f, (t, p) =>
                {
                    float n = Noise();
                    float a = hf.P(n) * Mathf.Exp(-t * 420f) * 2.2f;
                    float b = body.P(n) * Mathf.Exp(-t * 200f) * 1.4f;
                    float t2 = t - 0.045f;
                    float a2 = t2 > 0 ? (hf.P(n) * 0.5f) * Mathf.Exp(-t2 * 520f) * 1.8f : 0f;
                    return a + b + a2;
                }, 0.3f, 0.1f, 0.1f, 0.6f, 5000f);
            }

            // ---------- error / locked: a short dull wooden rattle (no electric buzz) ----------
            case "buzz":
            {
                Filter lp = new Filter().Low(600f, 0.9f);
                return Make(name, 0.32f, (t, p) =>
                {
                    float n = Noise();
                    float rattle = 0f;
                    for (int k = 0; k < 3; k++)
                    {
                        float tk = t - k * 0.07f;
                        if (tk > 0f) rattle += (lp.P(n) * 3f + Chirp(tk, 190f, 120f, 30f) * 0.8f) * Mathf.Exp(-tk * 45f) * (1f - k * 0.25f);
                    }
                    return rattle;
                }, 0.35f, 0.2f, 0.2f, 0.7f, 3500f);
            }

            // ---------- heavy lock: bolt scrape, clunk and a faint iron ring ----------
            case "unlock":
                return MakeRaw(name, 0.5f, 0.9f, d =>
                {
                    Filter scrape = new Filter().Band(2200f, 3f);
                    Filter lowc = new Filter().Low(260f);
                    for (int i = 0; i < (int)(0.9f * SR); i++)
                    {
                        float t = i / (float)SR;
                        float n = Noise();
                        float s = t < 0.18f ? scrape.P(n) * (0.5f + 0.5f * Mathf.Sin(PI2 * 55f * t)) * 0.45f : 0f;
                        float t2 = t - 0.2f;
                        float clunk = t2 > 0 ? (Chirp(t2, 110f, 58f, 40f) + lowc.P(n) * 4f) * Mathf.Exp(-t2 * 20f) : 0f;
                        d[i] = s + clunk * 1.0f;
                    }
                    Ring(d, 0.2f, 560f, 0.16f, 0.35f, 0.22f);
                    Ring(d, 0.2f, 1210f, 0.08f, 0.2f, 0.22f);
                }, 0.6f, 0.3f, 0.75f, 6000f);

            // ---------- creaking wood: floorboard (0), door hinge (1), long groan of a beam (2) ----------
            // wood sticking and slipping: a train of little pulses, run through a moving resonance
            case "creak":
            {
                float dur = v == 0 ? 0.8f : (v == 1 ? 1.3f : 1.8f);
                float f0 = v == 0 ? Rand(170f, 230f) : (v == 1 ? Rand(420f, 520f) : Rand(210f, 290f));
                float rate0 = v == 1 ? Rand(26f, 38f) : Rand(14f, 22f);
                Filter res = new Filter().Band(f0, 6f);
                Filter res2 = new Filter().Band(f0 * 2.4f, 5f);
                Filter low = new Filter().Low(f0 * 0.7f, 0.8f);
                float ph = 0f, jitter = 1f, nextJ = 0f;
                float dir = v == 1 ? -1f : 1f;                              // a hinge drops in pitch, wood rises
                return Make(name, dur, (t, p) =>
                {
                    if (t > nextJ) { jitter = Rand(0.75f, 1.3f); nextJ = t + Rand(0.03f, 0.09f); }
                    float rate = rate0 * (1f + 1.2f * Mathf.Sin(Mathf.PI * p)) * jitter;
                    ph += rate / SR;
                    float pulse = Mathf.Repeat(ph, 1f);
                    float imp = pulse < 0.06f ? 1f : 0f;
                    imp += Noise() * 0.06f;
                    float cf = f0 * (1f + dir * 0.35f * (p - 0.4f) + 0.08f * Mathf.Sin(t * 7f));
                    if (((int)(t * SR)) % 64 == 0) { res.Band(cf, 6f); res2.Band(cf * 2.4f, 5f); }
                    float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(p, 0.8f)), 0.9f);
                    return (res.P(imp) * 1.5f + res2.P(imp) * 0.5f + low.P(imp) * 0.8f) * env;
                }, 0.42f, 0.35f, 0.6f, 0.78f, 3200f);
            }

            // ---------- a chain link giving way: sharp metal tick, a short ring and a groan ----------
            case "snap":
            {
                float f = v == 0 ? 1380f : 1520f;
                Filter tickF = new Filter().Band(3200f, 1.2f);
                Filter low = new Filter().Low(220f);
                return MakeRaw(name, 0.5f, 0.7f, d =>
                {
                    for (int i = 0; i < (int)(0.5f * SR); i++)
                    {
                        float t = i / (float)SR;
                        float n = Noise();
                        float tick = tickF.P(n) * Mathf.Exp(-t * 320f) * 2.6f;
                        float crack = n * Mathf.Exp(-t * 700f) * 0.5f;
                        float tonk = (Chirp(t, 300f, 190f, 14f) * 0.5f + low.P(n) * 2f) * Mathf.Exp(-t * 20f);
                        d[i] = tick + crack + tonk * 0.5f;
                    }
                    Ring(d, 0f, f, 0.25f, 0.2f, 0.15f);
                    Ring(d, 0f, f * 1.68f, 0.14f, 0.14f, 0.15f);
                    Ring(d, 0f, 640f, 0.18f, 0.3f, 0.1f);
                }, 0.6f, 0.3f, 0.75f, 7000f);
            }

            // ---------- a few pieces of crystal and glass tinkling on the floor ----------
            case "glass":
                return MakeRaw(name, 0.5f, 0.9f, d =>
                {
                    int pieces = 4 + v * 2;
                    float t0 = 0f;
                    for (int k = 0; k < pieces; k++)
                    {
                        t0 += Rand(0.01f, 0.1f) * (1f + k * 0.35f);        // they slow down: a rolling piece, then silence
                        float f = Rand(3000f, 7800f);
                        float a = Rand(0.08f, 0.3f) * (1f - k / (float)(pieces + 2));
                        Ring(d, t0, f, a, Rand(0.04f, 0.16f), 0.3f);
                        Ring(d, t0, f * 0.5f, a * 0.35f, Rand(0.05f, 0.1f), 0.3f);
                        int s = (int)(t0 * SR);
                        for (int i = 0; i < 90 && s + i < d.Length; i++) d[s + i] += Noise() * a * 0.25f * Mathf.Exp(-i / 18f);
                    }
                }, 0.4f, 0.5f, 0.8f, 9500f);

            // ---------- chandelier crash: heavy iron hitting wood, the frame ringing, then glass everywhere ----------
            case "crash":
                return MakeRaw(name, 2.2f, 1.3f, d =>
                {
                    Filter low = new Filter().Low(300f);
                    Filter wood = new Filter().Band(1300f, 0.7f);
                    Filter shat = new Filter().High(2800f);
                    for (int i = 0; i < (int)(2.2f * SR); i++)
                    {
                        float t = i / (float)SR;
                        float n = Noise();
                        float boom = Chirp(t, 100f, 38f, 22f) * Mathf.Exp(-t * 8f);
                        float thump = low.P(n) * Mathf.Exp(-t * 12f) * 4.5f;
                        float crunch = wood.P(n) * Mathf.Exp(-t * 24f) * 2.4f;
                        float shatter = shat.P(n) * Mathf.Exp(-t * 18f) * 1.5f * Mathf.Min(1f, t * 400f);
                        d[i] = boom * 1.0f + thump + crunch + shatter * 0.55f;
                    }
                    // the heavy iron frame rings and rattles as it settles
                    Ring(d, 0.00f, 196f, 0.28f, 0.7f, 0.3f);
                    Ring(d, 0.00f, 331f, 0.22f, 0.55f, 0.3f);
                    Ring(d, 0.01f, 587f, 0.12f, 0.4f, 0.3f);
                    for (int k = 0; k < 6; k++)
                        Ring(d, 0.06f + k * Rand(0.06f, 0.15f), Rand(240f, 760f), Rand(0.04f, 0.14f) * (1f - k * 0.12f), Rand(0.2f, 0.5f), 0.3f);
                    // glass: a burst at first, thinning out into single pieces
                    for (int k = 0; k < 70; k++)
                    {
                        float tt = 0.02f + Mathf.Pow(Rand(0f, 1f), 2.2f) * 1.9f;
                        Ring(d, tt, Rand(2400f, 8000f), Rand(0.025f, 0.09f) * (1f - tt / 2.3f), Rand(0.025f, 0.1f), 0.3f);
                    }
                }, 0.85f, 0.4f, 0.82f, 7000f);

            // ---------- jump scare: a deep hit and a dissonant, wailing cry (not a shrill beep) ----------
            case "scare":
            {
                Filter f1 = new Filter().Band(760f, 3.5f);
                Filter f2 = new Filter().Band(1300f, 3f);
                Filter breath = new Filter().Band(2400f, 1.5f);
                Filter low = new Filter().Low(160f);
                float ph1 = 0, ph2 = 0, ph3 = 0;
                return Make(name, 1.5f, (t, p) =>
                {
                    float vib = 1f + 0.025f * Mathf.Sin(PI2 * 6.3f * t) + 0.01f * Mathf.Sin(PI2 * 17f * t);
                    float fr = (560f - 210f * Mathf.SmoothStep(0f, 1f, p)) * vib;     // the cry falls in pitch
                    ph1 += fr / SR; ph2 += fr * 1.414f / SR; ph3 += fr * 0.5f / SR;    // a tritone makes it uneasy
                    float s1 = Mathf.Repeat(ph1, 1f) * 2f - 1f;
                    float s2 = Mathf.Repeat(ph2, 1f) * 2f - 1f;
                    float s3 = Mathf.Repeat(ph3, 1f) * 2f - 1f;
                    float n = Noise();
                    float raw = s1 * 0.55f + s2 * 0.35f + s3 * 0.3f + n * 0.12f;
                    float cry = Soft((f1.P(raw) + f2.P(raw) * 0.8f) * 3.2f);
                    float e = Mathf.Min(1f, t * 60f) * (1f - Mathf.SmoothStep(0.35f, 1f, p));
                    float hit = (Chirp(t, 90f, 34f, 14f) * 1.2f + low.P(n) * 3f) * Mathf.Exp(-t * 5.5f);
                    float air = breath.P(n) * Mathf.Exp(-t * 4f) * 0.5f;
                    return cry * 0.5f * e + hit * 0.9f + air * 0.35f;
                }, 0.8f, 0.3f, 0.6f, 0.8f, 6500f);
            }

            // ---------- cat hiss: airy noise with a soft spit at the start ----------
            case "hiss":
            {
                float dur = 0.8f + v * 0.2f;
                Filter f1 = new Filter().Band(4800f, 0.8f);
                Filter f2 = new Filter().Band(7600f, 1.5f);
                Filter f3 = new Filter().Band(2400f, 1f);
                Filter spit = new Filter().Band(1800f, 1.2f);
                return Make(name, dur, (t, p) =>
                {
                    float n = Noise();
                    float e = (1f - Mathf.Exp(-t * 35f)) * Mathf.Pow(1f - p, 1.5f) * (0.8f + 0.2f * Mathf.Sin(PI2 * 9f * t));
                    float s = t < 0.06f ? spit.P(n) * Mathf.Exp(-t * 60f) * 1.5f : 0f;
                    return (f1.P(n) * 1.1f + f2.P(n) * 0.6f + f3.P(n) * 0.6f) * e + s;
                }, 0.4f, 0.15f, 0.2f, 0.7f, 8500f);
            }

            // ---------- cat meow: a voice model with a rough, angry growl in it ----------
            case "meow":
            {
                float dur = 0.75f + v * 0.15f;
                Filter fa = new Filter(), fb = new Filter(), fc = new Filter();
                float ph = 0;
                float top = v == 0 ? 700f : 600f;
                return Make(name, dur, (t, p) =>
                {
                    float f0 = 380f + (top - 380f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 1.25f)) - 130f * p * p + 8f * Mathf.Sin(PI2 * 6f * t);
                    ph += f0 / SR;
                    float x = Mathf.Repeat(ph, 1f);
                    float glottal = x < 0.4f ? Mathf.Sin(Mathf.PI * x / 0.4f) : 0f;
                    glottal = (glottal - 0.3f) * (0.75f + 0.25f * Mathf.Sin(PI2 * 42f * t)) + Noise() * 0.06f;   // growl
                    float k = p;
                    float F1 = Mathf.Lerp(Mathf.Lerp(420f, 760f, Mathf.Clamp01(k * 2f)), 540f, Mathf.Clamp01(k * 2f - 1f));
                    float F2 = Mathf.Lerp(Mathf.Lerp(2500f, 1350f, Mathf.Clamp01(k * 2f)), 980f, Mathf.Clamp01(k * 2f - 1f));
                    if (((int)(t * SR)) % 32 == 0) { fa.Band(F1, 5f); fb.Band(F2, 6f); fc.Band(3200f, 5f); }
                    float s = fa.P(glottal) * 1.4f + fb.P(glottal) * 0.9f + fc.P(glottal) * 0.25f;
                    float e = Mathf.Min(1f, t * 30f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(p, 0.8f)), 0.7f);
                    return s * e;
                }, 0.45f, 0.15f, 0.2f, 0.75f, 6000f);
            }

            // ---------- purring: soft rumbling pulses ----------
            case "purr":
            {
                Filter low = new Filter().Band(110f, 1.2f);
                Filter mid = new Filter().Band(380f, 1.5f);
                Filter soft = new Filter().Low(800f);
                return Make(name, 2f, (t, p) =>
                {
                    float rate = 24f + 2f * Mathf.Sin(t * 1.7f);
                    float gate = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(PI2 * rate * t), 2.5f);
                    float n = Noise();
                    float s = soft.P(low.P(n) * 4f + mid.P(n) * 1.3f) * gate;
                    return s * Mathf.Sin(Mathf.PI * p);
                }, 0.35f, 0.1f, 0.2f, 0.7f);
            }

            // ---------- ghost whisper: breathy voice, soft "s" sounds, drifting through the room ----------
            case "whisper":
            {
                float dur = 1.7f + v * 0.3f;
                Filter fa = new Filter(), fb = new Filter(), fc = new Filter(), air = new Filter().Band(6000f, 1.2f);
                int syl = 3 + v;
                float[] f1s = new float[syl + 1], f2s = new float[syl + 1];
                for (int i = 0; i <= syl; i++) { f1s[i] = Rand(300f, 760f); f2s[i] = Rand(900f, 2300f); }
                return Make(name, dur, (t, p) =>
                {
                    float pos = p * syl;
                    int si = Mathf.Min(syl - 1, (int)pos);
                    float fr = pos - si;
                    float F1 = Mathf.Lerp(f1s[si], f1s[si + 1], fr);
                    float F2 = Mathf.Lerp(f2s[si], f2s[si + 1], fr);
                    if (((int)(t * SR)) % 32 == 0) { fa.Band(F1, 6f); fb.Band(F2, 8f); fc.Band(3000f, 6f); }
                    float n = Noise();
                    float s = fa.P(n) * 2.2f + fb.P(n) * 1.6f + fc.P(n) * 0.7f;
                    float sib = air.P(n) * Mathf.Pow(Mathf.Clamp01(1f - fr * 6f), 2f) * 0.5f;   // a little "sss" at the start of each word
                    float syl_env = Mathf.Pow(Mathf.Sin(Mathf.PI * fr), 1.3f) * 0.8f + 0.2f;
                    float e = Mathf.Pow(Mathf.Sin(Mathf.PI * p), 1.4f) * syl_env;
                    return (s + sib) * e;
                }, 0.4f, 0.6f, 1.0f, 0.82f, 7000f);
            }

            // ---------- blink / teleport: a soft rising whoosh that ends in a hollow thump ----------
            case "blink":
            {
                Filter sweep = new Filter().Band(300f, 2.5f);
                Filter low = new Filter().Low(180f);
                return Make(name, 0.6f, (t, p) =>
                {
                    float n = Noise();
                    if (((int)(t * SR)) % 32 == 0) sweep.Band(220f + 3600f * p * p, 2.5f);
                    float swell = Mathf.Pow(p, 2f) * (p < 0.7f ? 1f : 0f);
                    float s = sweep.P(n) * 2.4f * swell;
                    float t2 = t - 0.42f;
                    float thump = t2 > 0 ? (Chirp(t2, 130f, 52f, 30f) + low.P(n) * 1.5f) * Mathf.Exp(-t2 * 14f) * 1.1f : 0f;
                    float eerie = Mathf.Sin(PI2 * (500f + 600f * p) * t) * 0.04f * swell;
                    return s + thump + eerie;
                }, 0.6f, 0.5f, 0.6f, 0.8f, 5500f);
            }

            // ---------- heartbeat: lub-dub, muffled chest thump ----------
            case "heartbeat":
            {
                Filter low = new Filter().Low(140f);
                return Make(name, 0.75f, (t, p) =>
                {
                    float n = Noise();
                    float b1 = (Chirp(t, 78f, 44f, 35f) + low.P(n) * 1.4f) * Mathf.Exp(-t * 24f);
                    float t2 = t - 0.2f;
                    float b2 = t2 > 0 ? (Chirp(t2, 68f, 40f, 35f) + low.P(n) * 1.0f) * Mathf.Exp(-t2 * 26f) * 0.72f : 0f;
                    return b1 + b2;
                }, 0.7f, 0.15f, 0.2f, 0.7f, 400f);
            }

            // ---------- victory: soft, sad-sweet music-box notes ----------
            case "win":
                return MakeRaw(name, 1.4f, 1.8f, d =>
                {
                    float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f };
                    float[] times = { 0f, 0.24f, 0.48f, 0.72f, 1.05f, 1.28f };
                    for (int i = 0; i < notes.Length; i++)
                    {
                        Ring(d, times[i], notes[i], 0.3f, 0.6f, 0.0f);
                        Ring(d, times[i], notes[i] * 2.0f, 0.07f, 0.3f, 0.0f);
                        Ring(d, times[i], notes[i] * 5.4f, 0.015f, 0.08f, 0.0f);   // the little metal "tink" of a comb
                    }
                }, 0.5f, 0.7f, 0.85f, 6000f);

            // ---------- knock on wood: heavy, dull knuckle knocks on a door ----------
            case "knock":
            {
                int count = 2 + v;
                Filter low = new Filter().Band(200f, 2f);
                Filter hi = new Filter().Band(1100f, 1.5f);
                float[] times = new float[count];
                float tt = 0f;
                for (int i = 0; i < count; i++) { times[i] = tt; tt += Rand(0.3f, 0.5f); }
                return MakeRaw(name, tt, 1.0f, d =>
                {
                    for (int k = 0; k < count; k++)
                    {
                        float amp = Rand(0.75f, 1f);
                        int s = (int)(times[k] * SR);
                        for (int i = 0; i < SR / 3 && s + i < d.Length; i++)
                        {
                            float t = i / (float)SR;
                            float n = Noise();
                            d[s + i] += (low.P(n) * 3.5f + Chirp(t, 190f, 120f, 40f) * 0.7f) * Mathf.Exp(-t * 30f) * amp
                                      + hi.P(n) * Mathf.Exp(-t * 100f) * 0.55f * amp;
                        }
                    }
                }, 0.6f, 0.5f, 0.78f, 4500f);
            }

            // ---------- clock tick: small hard wooden tock with a hollow body ----------
            case "tick":
            {
                float f = v == 0 ? 1500f : 1200f;
                Filter hi = new Filter().Band(f, 4f);
                Filter body = new Filter().Band(480f, 5f);
                return Make(name, 0.12f, (t, p) =>
                {
                    float n = Noise();
                    return hi.P(n) * Mathf.Exp(-t * 150f) * 2.6f + body.P(n) * Mathf.Exp(-t * 65f) * 2.4f;
                }, 0.35f, 0.4f, 0.5f, 0.78f, 4500f);
            }

            // ---------- cloth snapping in the wind ----------
            case "flap":
            {
                Filter body = new Filter().Band(Rand(420f, 700f), 1.2f);
                Filter air = new Filter().Band(1800f, 0.8f);
                return Make(name, 0.7f, (t, p) =>
                {
                    float n = Noise();
                    float snap = Mathf.Exp(-t * 14f) * Mathf.Min(1f, t * 200f);
                    float flutter = 0.55f + 0.45f * Mathf.Sin(PI2 * 19f * t);
                    float tail = t > 0.15f ? Mathf.Exp(-(t - 0.15f) * 6f) * flutter * 0.35f : 0f;
                    return (body.P(n) * 2.5f + air.P(n) * 1.2f) * (snap + tail);
                }, 0.35f, 0.2f, 0.3f, 0.75f, 4500f);
            }

            // ---------- a heavy thump somewhere in the house ----------
            case "thud":
            {
                Filter low = new Filter().Low(160f + v * 40f);
                float f = Rand(70f, 105f);
                return Make(name, 0.5f, (t, p) =>
                {
                    float n = Noise();
                    return (Chirp(t, f * 1.6f, f * 0.6f, 25f) * 1.2f + low.P(n) * 2.6f) * Mathf.Exp(-t * 12f);
                }, 0.6f, 0.7f, 1.2f, 0.85f, 1200f);
            }

            // ---------- a water drip in an empty room ----------
            case "drip":
            {
                float f = Rand(800f, 1300f);
                return MakeRaw(name, 0.2f, 1.5f, d =>
                {
                    for (int i = 0; i < (int)(0.2f * SR); i++)
                    {
                        float t = i / (float)SR;
                        d[i] = Mathf.Sin(PI2 * (f * t + f * 4f * (1f - Mathf.Exp(-t * 40f)) / 40f)) * Mathf.Exp(-t * 42f) * Mathf.Min(1f, t * 800f);
                    }
                }, 0.28f, 0.9f, 0.88f, 5500f);
            }


            // ---------- an old door hinge: the long, rusty creak (reuses the wood-groan model) ----------
            case "hinge":
                return Build("creak", v == 0 ? 1 : 2);

            // ---------- a heavy wooden drawer sliding out: dry rubbing, then a dull stop ----------
            case "drawer":
            {
                float dur = 0.7f + v * 0.1f;
                float endT = dur - 0.08f;
                Filter lowf = new Filter().Low(900f, 0.8f);
                Filter res = new Filter().Band(Rand(220f, 320f), 3f);
                float ph = 0f;
                return Make(name, dur, (t, p) =>
                {
                    float n = Noise();
                    float speed = Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / endT));
                    ph += (30f + 35f * speed) / SR;
                    float pulse = Mathf.Repeat(ph, 1f) < 0.08f ? 1f : 0f;
                    float rub = (lowf.P(n) * 2.2f + res.P(pulse + n * 0.3f) * 1.6f) * speed * (0.5f + 0.5f * pulse);
                    float te = t - endT;
                    float stop = te > 0f ? (Chirp(te, 150f, 70f, 40f) * 1.1f + lowf.P(n) * 1.5f) * Mathf.Exp(-te * 30f) : 0f;
                    return rub * 0.55f + stop;
                }, 0.5f, 0.3f, 0.3f, 0.7f, 3000f);
            }

            // ---------- a door or lid shutting: dull wooden thud and a soft latch tick ----------
            case "latch":
            {
                float wf = v == 0 ? 170f : 140f;
                Filter low = new Filter().Low(220f);
                Filter click = new Filter().Band(1800f, 3f);
                return Make(name, 0.4f, (t, p) =>
                {
                    float n = Noise();
                    float thud = (Chirp(t, 140f, 60f, 35f) + low.P(n) * 3.5f) * Mathf.Exp(-t * 26f);
                    float wood = Mathf.Sin(PI2 * wf * t) * 0.25f * Mathf.Exp(-t * 14f);
                    float t2 = t - 0.055f;
                    float tick = t2 > 0f ? click.P(n) * Mathf.Exp(-t2 * 220f) * 1.2f : 0f;
                    return thud + wood + tick;
                }, 0.6f, 0.35f, 0.35f, 0.72f, 4500f);
            }

            // ---------- hands going through a drawer: a short pause, then cloth, paper and wood ----------
            case "rummage":
                return MakeRaw(name, 1.3f, 0.5f, d =>
                {
                    Filter f = new Filter().Band(2400f, 0.8f);
                    Filter g = new Filter().Band(900f, 1f);
                    float t0 = 0.35f;
                    for (int k = 0; k < 7; k++)
                    {
                        float dur = Rand(0.05f, 0.16f);
                        float amp = Rand(0.25f, 0.8f);
                        int s0 = (int)(t0 * SR), len = (int)(dur * SR);
                        for (int i = 0; i < len && s0 + i < d.Length; i++)
                        {
                            float e = Mathf.Sin(Mathf.PI * i / len);
                            float n = Noise();
                            d[s0 + i] += (f.P(n) * 1.6f + g.P(n) * 0.9f) * e * amp * 0.4f;
                        }
                        if (k % 3 == 1) Ring(d, t0 + dur * 0.5f, Rand(380f, 700f), 0.12f * amp, 0.07f, 0.2f);
                        t0 += dur + Rand(0.04f, 0.16f);
                    }
                }, 0.4f, 0.25f, 0.7f, 5000f);

            // ---------- a friend shouting from outside the house: muffled by the walls ----------
            case "shout":
            {
                float f0b = v == 0 ? 330f : (v == 1 ? 270f : 400f);
                Filter fa = new Filter(), fb = new Filter(), fc = new Filter();
                float ph = 0f;
                return Make(name, 0.7f, (t, p) =>
                {
                    float f0 = f0b * (1f + 0.18f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 1.3f)) - 0.12f * p) + 6f * Mathf.Sin(PI2 * 5.5f * t);
                    ph += f0 / SR;
                    float xx = Mathf.Repeat(ph, 1f);
                    float glottal = xx < 0.45f ? Mathf.Sin(Mathf.PI * xx / 0.45f) : 0f;
                    glottal = glottal - 0.3f + Noise() * 0.04f;
                    float F1 = Mathf.Lerp(480f, 780f, Mathf.Clamp01(p * 2f));
                    float F2 = Mathf.Lerp(1900f, 1150f, Mathf.Clamp01(p * 2f));
                    if (((int)(t * SR)) % 32 == 0) { fa.Band(F1, 5f); fb.Band(F2, 6f); fc.Band(3000f, 5f); }
                    float s = fa.P(glottal) * 1.4f + fb.P(glottal) * 0.9f + fc.P(glottal) * 0.25f;
                    float e = Mathf.Min(1f, t * 25f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(p, 0.75f)), 0.6f);
                    return s * e;
                }, 0.5f, 0.5f, 0.6f, 0.8f, 1600f);
            }

            // ---------- a hard kick on a football: a deep thump and the slap of leather ----------
            case "kick":
            {
                Filter slap = new Filter().Band(1400f, 1.2f);
                Filter low = new Filter().Low(260f);
                return Make(name, 0.35f, (t, p) =>
                {
                    float n = Noise();
                    float thump = Chirp(t, 160f, 70f, 30f) * Mathf.Exp(-t * 28f) * 1.4f;
                    float leather = slap.P(n) * Mathf.Exp(-t * 90f) * 2.2f;
                    float body = low.P(n) * Mathf.Exp(-t * 40f) * 2f;
                    return thump + leather + body;
                }, 0.9f, 0.15f, 0.2f, 0.6f, 6000f);
            }

            // ---------- the ball bouncing on a hard roof ----------
            case "bounce":
            {
                Filter low = new Filter().Low(320f);
                Filter ping = new Filter().Band(900f, 3f);
                return Make(name, 0.3f, (t, p) =>
                {
                    float n = Noise();
                    return (Chirp(t, 230f, 120f, 35f) * 1.1f + low.P(n) * 1.8f) * Mathf.Exp(-t * 26f) + ping.P(n) * Mathf.Exp(-t * 60f) * 0.6f;
                }, 0.8f, 0.2f, 0.3f, 0.6f, 5000f);
            }

            // ---------- a streetlight switching on: a relay clunk and the buzz of the lamp warming up ----------
            case "lampon":
            {
                Filter clunk = new Filter().Band(600f, 2f);
                return Make(name, 1.2f, (t, p) =>
                {
                    float n = Noise();
                    float c = clunk.P(n) * Mathf.Exp(-t * 70f) * 2.5f + Chirp(t, 120f, 80f, 30f) * Mathf.Exp(-t * 40f);
                    float hum = (Mathf.Sin(PI2 * 100f * t) * 0.5f + Mathf.Sin(PI2 * 200f * t) * 0.3f + Mathf.Sin(PI2 * 300f * t) * 0.15f)
                              * Mathf.Min(1f, t * 3f) * Mathf.Exp(-t * 1.5f) * 0.25f * (0.8f + 0.2f * Mathf.Sin(PI2 * 9f * t));
                    return c + hum;
                }, 0.6f, 0.25f, 0.4f, 0.7f, 4000f);
            }

            // ---------- crickets on a summer evening (played in a loop during the opening scene) ----------
            case "crickets":
            {
                float[] f = { 4300f, 4700f, 3900f, 5100f };
                float[] rate = { 14f, 17f, 12f, 19f };
                float[] ph = { 0f, 0.7f, 1.9f, 2.6f };
                return Make(name, 4f, (t, p) =>
                {
                    float s = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float pulse = Mathf.Max(0f, Mathf.Sin(PI2 * rate[k] * t + ph[k]));
                        float group = Mathf.Max(0f, Mathf.Sin(PI2 * (0.45f + k * 0.13f) * t + ph[k] * 2f));
                        s += Mathf.Sin(PI2 * f[k] * t) * pulse * pulse * group * (k < 2 ? 0.35f : 0.18f);
                    }
                    return s * Mathf.Min(1f, t * 4f) * Mathf.Min(1f, (4f - t) * 4f);
                }, 0.35f, 0.3f, 0.2f, 0.6f, 9000f);
            }

            // ---------- cold wind (loops) ----------
            case "wind":
                return MakeLoop(name, 8f, (t) => 0f, true);

            // ---------- the low scary background hum that loops forever ----------
            case "drone":
                return MakeLoop(name, 8f, (t) => 0f, false);
        }
        return Make(name, 0.1f, (t, p) => 0f);
    }

    // Makes a sound that loops with no click: the end fades into the start.
    static AudioClip MakeLoop(string name, float seconds, System.Func<float, float> unused, bool wind)
    {
        int n = (int)(SR * seconds);
        int m = SR * 2;                      // 2 seconds of crossfade
        float[] raw = new float[n + m];

        Filter w1 = new Filter().Band(380f, 0.9f);
        Filter w2 = new Filter().Band(900f, 1.2f);
        Filter rumble = new Filter().Low(70f, 0.8f);
        Filter windLow = new Filter().Low(1100f, 0.7f);
        Filter dark = new Filter().Low(220f, 0.7f);
        float lfo = Rand(0f, 6f);

        for (int i = 0; i < raw.Length; i++)
        {
            float t = i / (float)SR;
            float nz = Noise();
            float s;
            if (wind)
            {
                // wind: noise whose pitch and loudness slowly drift, with soft gusts - never a steady hiss
                float g = 0.5f + 0.5f * Mathf.Sin(PI2 * 0.11f * t + 1f) * Mathf.Sin(PI2 * 0.07f * t + lfo);
                if ((i & 255) == 0) { w1.Band(220f + 320f * g, 1.0f); w2.Band(480f + 520f * g, 1.3f); }
                s = windLow.P(w1.P(nz) * 2.2f + w2.P(nz) * 0.9f) * (0.15f + 0.85f * g * g);
            }
            else
            {
                // dark drone: slow beating low notes, a distant rumble and a very faint ghostly tone
                float beat = Mathf.Sin(PI2 * 41f * t) * 0.5f + Mathf.Sin(PI2 * 41.6f * t) * 0.5f;
                float fifth = Mathf.Sin(PI2 * 61.5f * t + 0.8f * Mathf.Sin(PI2 * 0.2f * t)) * 0.16f;
                float swell = 0.6f + 0.4f * Mathf.Sin(PI2 * 0.09f * t);
                float ghost = Mathf.Sin(PI2 * (392f + 4f * Mathf.Sin(PI2 * 0.13f * t)) * t) * 0.012f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(PI2 * 0.06f * t + 2f), 3f);
                s = (beat * 0.55f + fifth) * swell + rumble.P(nz) * 1.4f + dark.P(nz) * 0.25f * swell + ghost;
            }
            raw[i] = s;
        }

        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            if (i < m)
            {
                float k = i / (float)m;
                d[i] = raw[i] * Mathf.Sqrt(k) + raw[n + i] * Mathf.Sqrt(1f - k);
            }
            else d[i] = raw[i];
        }

        float max = 0.0001f;
        for (int i = 0; i < n; i++) max = Mathf.Max(max, Mathf.Abs(d[i]));
        float gain = (wind ? 0.4f : 0.5f) / max;
        for (int i = 0; i < n; i++) d[i] *= gain;

        AudioClip clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }
}
