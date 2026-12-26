using System;

// Makes the wall / floor / ceiling pictures with code (no image files needed).
// Every picture repeats without a visible seam.
public static partial class TexGen
{
    public const int N = 256;

    static float H(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    static int Mod(int a, int m) { return ((a % m) + m) % m; }

    // smooth random blobs that wrap around (so the picture tiles)
    static float VN(float u, float v, int fx, int fy, int seed)
    {
        float x = u * fx, y = v * fy;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        float tx = x - x0, ty = y - y0;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        int xa = Mod(x0, fx), xb = Mod(x0 + 1, fx), ya = Mod(y0, fy), yb = Mod(y0 + 1, fy);
        float a = H(xa, ya, seed), b = H(xb, ya, seed), c = H(xa, yb, seed), d = H(xb, yb, seed);
        return (a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty;
    }

    static float FBM(float u, float v, int f, int seed)
    {
        float s = 0, a = 0.5f, tot = 0;
        for (int o = 0; o < 5; o++)
        {
            s += a * VN(u, v, f << o, f << o, seed + o * 17);
            tot += a; a *= 0.5f;
        }
        return s / tot;
    }

    static float Clamp01(float x) { return x < 0 ? 0 : (x > 1 ? 1 : x); }
    static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    static float Frac(float x) { return x - (float)Math.Floor(x); }

    delegate void Px(float u, float v, out float r, out float g, out float b);

    static byte[] Render(Px f)
    {
        byte[] d = new byte[N * N * 3];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float r, g, b;
                f((x + 0.5f) / N, (y + 0.5f) / N, out r, out g, out b);
                int i = (y * N + x) * 3;
                d[i] = (byte)(Clamp01(r) * 255f);
                d[i + 1] = (byte)(Clamp01(g) * 255f);
                d[i + 2] = (byte)(Clamp01(b) * 255f);
            }
        return d;
    }

    public static byte[] Make(string name)
    {
        byte[] pbr = MakeRoof(name, false);      // the realistic roof pictures (TexGenRoof.cs)
        if (pbr != null) return pbr;
        switch (name)
        {
            case "wallpaper": return Render(Wallpaper);
            case "floor": return Render(Floor);
            case "ceiling": return Render(Ceiling);
            case "wainscot": return Render(Wainscot);
            case "tar": return Render(Tar);
            case "brick": return Render(Brick);
            case "rust": return Render(Rust);
            case "sheet": return Render(Sheet);
            case "sheetblood": return Render(SheetBlood);
            case "porcelain": return Render(Porcelain);
            case "battery": return Render(BatteryLabel);
            case "shade": return Render(Shade);
            case "catfur": return Render(CatFur);
        }
        return Render((float u, float v, out float r, out float g, out float b) => { r = g = b = 0.5f; });
    }

    // old striped wallpaper with a pattern, water stains, mold and peeling
    static void Wallpaper(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.74f;
        k *= Frac(u * 8f) < 0.5f ? 1f : 0.9f;
        float lx = Math.Abs(Frac(u * 4f) - 0.5f), ly = Math.Abs(Frac(v * 6f) - 0.5f);
        if (lx * 1.0f + ly * 0.75f < 0.17f) k *= 0.84f;
        if (lx * 1.0f + ly * 0.75f < 0.08f) k *= 1.1f;

        float streak = VN(u, v, 7, 2, 5);                       // long drips running down from the top
        k *= 1f - Smooth(0.55f, 0.85f, streak) * 0.45f * Smooth(0.2f, 1f, v);
        float mold = FBM(u, v, 4, 9);
        k *= 1f - (float)Math.Pow(1f - v, 3) * Smooth(0.4f, 0.8f, mold) * 0.55f;   // mold at the bottom
        k *= 0.82f + 0.3f * FBM(u, v, 16, 3);
        k *= 0.94f + 0.12f * H((int)(u * N), (int)(v * N), 7);

        r = k; g = k * 0.97f; b = k * 0.9f;

        float peel = FBM(u, v, 3, 31);                           // peeling patches that show the plaster
        if (peel > 0.72f)
        {
            float e = Smooth(0.72f, 0.75f, peel);
            float pl = 0.5f + 0.1f * FBM(u, v, 20, 2);
            r += (pl - r) * e; g += (pl * 0.95f - g) * e; b += (pl * 0.88f - b) * e;
            if (peel < 0.74f) { r *= 0.6f; g *= 0.6f; b *= 0.6f; }  // dark curled edge
        }
    }

    // wooden floor boards: grain, gaps, joints, stains
    static void Floor(float u, float v, out float r, out float g, out float b)
    {
        float rows = 8f;
        int row = (int)Math.Floor(v * rows);
        float fv = Frac(v * rows);
        float ofs = H(row, 0, 1);
        float su = u * 2f + ofs;
        int seg = Mod((int)Math.Floor(su), 2);
        float fu = Frac(su);

        float tone = 0.65f + 0.45f * H(row, seg, 3);
        float grain = 0.8f + 0.35f * VN(u, v, 4, 70, row + seg * 7) + 0.1f * VN(u, v, 16, 140, 4);
        float k = tone * grain;
        if (fv < 0.07f || fv > 0.95f) k *= 0.2f;
        if (fu < 0.012f || fu > 0.99f) k *= 0.25f;
        k *= 0.55f + 0.6f * FBM(u, v, 3, 11);                    // dirt
        float stain = FBM(u, v, 2, 77);
        if (stain > 0.62f) k *= 1f - 0.5f * Smooth(0.62f, 0.75f, stain);

        r = 0.4f * k; g = 0.27f * k; b = 0.17f * k;
        if (stain > 0.7f) { r *= 0.9f; g *= 0.6f; b *= 0.6f; }  // a dark, wet-looking patch
    }

    static void Ceiling(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.62f * (0.85f + 0.3f * FBM(u, v, 6, 2));
        float st = FBM(u, v, 3, 90);
        if (st > 0.68f) { float e = Smooth(0.68f, 0.76f, st); k *= 1f - 0.35f * e; r = k * (1f - 0.05f * e); g = k * (1f - 0.12f * e); b = k * (1f - 0.3f * e); return; }
        k *= 0.95f + 0.1f * H((int)(u * N), (int)(v * N), 4);
        r = k; g = k * 0.97f; b = k * 0.92f;
    }

    // dark wooden panels on the lower part of the wall
    static void Wainscot(float u, float v, out float r, out float g, out float b)
    {
        float boards = 8f;
        int bi = (int)Math.Floor(u * boards);
        float fu = Frac(u * boards);
        float k = (0.65f + 0.5f * H(bi, 0, 5)) * (0.8f + 0.35f * VN(u, v, 48, 4, 8 + bi));
        if (fu < 0.05f || fu > 0.96f) k *= 0.25f;
        if (v > 0.88f && v < 0.93f) k *= 0.5f;                      // groove near the top
        k *= 0.6f + 0.5f * FBM(u, v, 4, 21);
        r = 0.32f * k; g = 0.21f * k; b = 0.13f * k;
    }

    // wet black roof tar with gravel
    static void Tar(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.2f + 0.12f * FBM(u, v, 8, 3);
        float sp = H((int)(u * N), (int)(v * N), 12);
        if (sp > 0.93f) k += 0.18f * sp;
        float pud = FBM(u, v, 3, 44);
        if (pud > 0.66f) { float e = Smooth(0.66f, 0.72f, pud); k = k * (1f - 0.4f * e); r = k * 0.8f; g = k * 0.95f; b = k * 1.3f; return; }
        r = k; g = k * 1.02f; b = k * 1.08f;
    }

    static void Brick(float u, float v, out float r, out float g, out float b)
    {
        float rows = 10f;
        int row = (int)Math.Floor(v * rows);
        float fv = Frac(v * rows);
        float su = u * 4f + (row % 2) * 0.5f;
        int col = Mod((int)Math.Floor(su), 4);
        float fu = Frac(su);
        float k = 0.6f + 0.6f * H(col, row, 2);
        k *= 0.7f + 0.45f * FBM(u, v, 8, 6);
        if (fv < 0.1f || fu < 0.05f) { r = g = b = 0.22f + 0.05f * H((int)(u * N), (int)(v * N), 3); return; }
        r = 0.45f * k; g = 0.2f * k; b = 0.15f * k;
        float grime = FBM(u, v, 3, 50);
        r *= 1f - 0.4f * grime; g *= 1f - 0.4f * grime; b *= 1f - 0.4f * grime;
    }

    static void Rust(float u, float v, out float r, out float g, out float b)
    {
        float rib = 0.85f + 0.15f * (float)Math.Cos(u * 6.2831853f * 8f);
        float rs = FBM(u, v, 5, 14);
        float streak = VN(u, v, 20, 3, 4);
        float k = rib * (0.6f + 0.6f * streak);
        r = (0.28f + 0.35f * rs) * k; g = (0.2f + 0.12f * rs) * k; b = (0.16f + 0.05f * rs) * k;
        if (rs < 0.35f) { r = 0.3f * k; g = 0.31f * k; b = 0.3f * k; }  // bare grey metal showing through
    }

    // scruffy ginger tabby: dark stripes, long hair streaks, patches of dirt and matted fur
    static void CatFur(float u, float v, out float r, out float g, out float b)
    {
        float warp = 0.07f * (FBM(u, v, 4, 31) - 0.5f);
        float s = Frac((v + warp) * 6f);
        float stripe = Smooth(0.32f, 0.48f, s) * (1f - Smooth(0.58f, 0.74f, s));
        stripe *= 0.5f + 0.5f * FBM(u, v, 6, 12);
        float hair = VN(u, v, 96, 8, 5);                       // fine hairs running along the body
        float k = 0.78f + 0.4f * hair;
        k *= 0.85f + 0.3f * FBM(u, v, 5, 77);
        float lr = 0.92f, lg = 0.55f, lb = 0.24f;              // warm, clean ginger
        float dr = 0.62f, dg = 0.3f, db = 0.1f;                // soft darker stripe
        float dirt = Smooth(0.6f, 0.78f, FBM(u, v, 3, 99));
        k *= 1f - 0.06f * dirt;                                 // a well-loved cat: almost no grime
        r = (lr + (dr - lr) * stripe) * k;
        g = (lg + (dg - lg) * stripe) * k;
        b = (lb + (db - lb) * stripe) * k;
    }

    // old bedsheet: woven cloth, soft wrinkles, grey dirt toward the bottom
    static void Sheet(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.86f;
        k *= 0.95f + 0.05f * (float)Math.Sin(u * N * 6.2832f / 2f) * (float)Math.Sin(v * N * 6.2832f / 2f);
        k *= 0.88f + 0.2f * FBM(u, v, 4, 41);
        k *= 1f - 0.25f * Smooth(0.5f, 1f, v) * FBM(u, v, 6, 8);
        k *= 1f - 0.18f * Smooth(0.6f, 0.9f, VN(u, v, 9, 3, 12));
        r = k; g = k * 0.98f; b = k * 0.93f;
    }

    // the same sheet, soaked in blood: splatters, long drips, a few big stains
    static void SheetBlood(float u, float v, out float r, out float g, out float b)
    {
        Sheet(u, v, out r, out g, out b);
        float a = 0f;
        float blob = FBM(u, v, 5, 77);
        a = Math.Max(a, Smooth(0.58f, 0.64f, blob) * (0.55f + 0.45f * Smooth(0.2f, 0.8f, v)));
        float drip = VN(u, v, 22, 3, 90);
        a = Math.Max(a, Smooth(0.6f, 0.72f, drip) * Smooth(0.1f, 0.6f, 1f - v) * 0.9f);
        float spl = FBM(u, v, 14, 53);
        a = Math.Max(a, Smooth(0.7f, 0.74f, spl));
        float t = 0.5f + 0.5f * FBM(u, v, 8, 5);
        float rr = 0.42f * t, gg = 0.02f, bb = 0.02f;
        r += (rr - r) * a; g += (gg - g) * a; b += (bb - b) * a;
    }

    // cracked old china
    static void Porcelain(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.82f + 0.1f * FBM(u, v, 4, 15);
        float c1 = Math.Abs(VN(u, v, 6, 6, 3) - 0.5f), c2 = Math.Abs(VN(u, v, 11, 11, 8) - 0.5f);
        float crack = 1f - Smooth(0.0f, 0.018f, Math.Min(c1, c2));
        k *= 1f - 0.55f * crack;
        k *= 1f - 0.2f * Smooth(0.6f, 0.9f, FBM(u, v, 5, 61));
        r = k; g = k * 0.95f; b = k * 0.86f;
    }

    // battery wrap: black label, gold stripes, copper top
    static void BatteryLabel(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.09f; r = k; g = k; b = k * 1.1f;
        if (v > 0.85f) { r = 0.72f; g = 0.45f; b = 0.2f; return; }
        if (v < 0.04f) { r = 0.6f; g = 0.6f; b = 0.62f; return; }
        if (Math.Abs(v - 0.7f) < 0.025f || Math.Abs(v - 0.3f) < 0.025f) { r = 0.9f; g = 0.65f; b = 0.1f; return; }
        if (v > 0.45f && v < 0.62f && u > 0.1f && u < 0.9f) { r = 0.85f; g = 0.6f; b = 0.08f; float l = (float)Math.Abs(Frac(u * 14f) - 0.5f); if (l < 0.2f) { r = g = b = 0.1f; } }
        float w = 0.9f + 0.2f * H((int)(u * N), (int)(v * N), 3);
        r *= w; g *= w; b *= w;
        r += 0.05f * FBM(u, v, 8, 2);
    }

    // smoky black cloth for the stalker
    static void Shade(float u, float v, out float r, out float g, out float b)
    {
        float k = 0.03f + 0.07f * FBM(u, v, 5, 21) * FBM(u, v, 9, 4);
        r = k; g = k; b = k * 1.3f;
    }
}
