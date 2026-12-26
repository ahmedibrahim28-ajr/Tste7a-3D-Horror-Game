using System;

// Realistic pictures for the roof, made with code. Each one has a colour picture and a matching
// normal map (the small bumps: brick mortar, roof grit, wood grain, cloth weave) so light catches the surface.
//   r_membrane  bitumen roofing felt with grit, lap seams, patches and water stains   (one picture = 3 m)
//   r_brick     old red brick with sunken mortar, chips and soot                       (one picture = 0.95 m)
//   r_concrete  weathered concrete with pores and streaks                              (one picture = 1 m)
//   r_wood      sun-bleached, cracked planks                                           (one picture = 0.75 m)
//   r_metal     galvanized steel with spangles and rust runs                           (one picture = 1 m)
//   r_fabric    woven cloth (tinted by the material colour)                            (one picture = 0.4 m)
//   r_citywin / r_citywin_e   office and flat windows for the city around you (colour / glow)
//   r_nightsky  the whole night sky as a 2:1 panorama: stars, the Milky Way, the moon, clouds, city glow
public static partial class TexGen
{
    // where the setting sun is in the sunset sky of the opening scene (low, in the west)
    public static readonly float[] SunDir = Norm(new float[] { -0.93f, 0.09f, 0.35f });

    // where the moon is in the sky (the moonlight in the scene shines from here)
    public static readonly float[] MoonDir = Norm(new float[] { -0.52f, 0.5f, 0.69f });

    static float[] Norm(float[] a)
    {
        float l = (float)Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]);
        return new float[] { a[0] / l, a[1] / l, a[2] / l };
    }

    public static int Width(string name)
    {
        if (name == "r_nightsky" || name == "r_dusksky") return 2048;
        if (name.StartsWith("r_")) return 512;
        return N;
    }
    public static int Height(string name) { return (name == "r_nightsky" || name == "r_dusksky") ? 1024 : Width(name); }
    public static bool HasNormal(string name)
    {
        return name == "r_membrane" || name == "r_brick" || name == "r_concrete" || name == "r_wood" || name == "r_metal" || name == "r_fabric";
    }

    delegate void PxH(float u, float v, out float r, out float g, out float b, out float h);

    // the colour picture (normal == false) or the normal map (normal == true); null if the name is not a roof picture
    public static byte[] MakeRoof(string name, bool normal)
    {
        switch (name)
        {
            case "r_membrane": return RenderH(Membrane, 512, normal, 5f);
            case "r_brick": return RenderH(RBrick, 512, normal, 7f);
            case "r_concrete": return RenderH(Concrete, 512, normal, 4f);
            case "r_wood": return RenderH(Wood, 512, normal, 6f);
            case "r_metal": return RenderH(Metal, 512, normal, 2.5f);
            case "r_fabric": return RenderH(Fabric, 512, normal, 3f);
            case "r_fabricblood": return RenderH(FabricBlood, 512, false, 0f);
            case "r_citywin": return RenderH(CityWin, 512, false, 0f);
            case "r_citywin_e": return RenderH(CityWinGlow, 512, false, 0f);
            case "r_ruinwin": return RenderH(RuinWin, 512, false, 0f);
            case "r_ruinwin_e": return RenderH(RuinWinGlow, 512, false, 0f);
            case "r_nightsky": return NightSky(2048, 1024);
            case "r_dusksky": return DuskSky(2048, 1024);
        }
        return null;
    }

    static byte[] RenderH(PxH f, int S, bool normal, float strength)
    {
        byte[] d = new byte[S * S * 3];
        float[] hh = new float[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float r, g, b, h;
                f((x + 0.5f) / S, (y + 0.5f) / S, out r, out g, out b, out h);
                int i = y * S + x;
                hh[i] = h;
                d[i * 3] = (byte)(Clamp01(r) * 255f);
                d[i * 3 + 1] = (byte)(Clamp01(g) * 255f);
                d[i * 3 + 2] = (byte)(Clamp01(b) * 255f);
            }
        if (!normal) return d;

        // normal map from the bumps (wraps around, so it tiles like the colour picture)
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = hh[y * S + (x + 1) % S] - hh[y * S + (x + S - 1) % S];
                float dy = hh[((y + 1) % S) * S + x] - hh[((y + S - 1) % S) * S + x];
                float nx = -dx * strength * S / 256f, ny = -dy * strength * S / 256f, nz = 1f;
                float l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                int i = (y * S + x) * 3;
                d[i] = (byte)((nx / l * 0.5f + 0.5f) * 255f);
                d[i + 1] = (byte)((ny / l * 0.5f + 0.5f) * 255f);
                d[i + 2] = (byte)((nz / l * 0.5f + 0.5f) * 255f);
            }
        return d;
    }

    // jittered cells that wrap: distance to the nearest point, and which cell it was
    static void Voronoi(float u, float v, int n, int seed, out float dist, out float id)
    {
        float x = u * n, y = v * n;
        int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
        dist = 9f; id = 0f;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                int wx = Mod(gx, n), wy = Mod(gy, n);
                float px = gx + H(wx, wy, seed), py = gy + H(wx, wy, seed + 7);
                float dd = (px - x) * (px - x) + (py - y) * (py - y);
                if (dd < dist) { dist = dd; id = H(wx, wy, seed + 13); }
            }
        dist = (float)Math.Sqrt(dist);
    }

    // ---------------------------------------------------------------- roofing felt
    static void Membrane(float u, float v, out float r, out float g, out float b, out float h)
    {
        // mineral grit: tiny stones of slightly different greys
        float grit = H((int)(u * 512), (int)(v * 512), 3);
        float grit2 = H((int)(u * 256), (int)(v * 256), 9);
        float big = FBM(u, v, 3, 41);
        float k = 0.15f + 0.05f * (big - 0.5f) + 0.05f * (grit - 0.5f) + 0.03f * (grit2 - 0.5f);
        r = k; g = k * 0.98f; b = k * 0.97f;
        h = 0.25f * grit + 0.15f * grit2;

        // lap seams every metre (three rolls across one picture): the top roll overlaps, with black bitumen squeezed out
        float su = Frac(u * 3f);
        float seam = Smooth(0.0f, 0.012f, su) * (1f - Smooth(0.035f, 0.05f, su));
        float bleed = Smooth(0.03f, 0.04f, su) * (1f - Smooth(0.05f, 0.065f, su));
        h += 1.2f * Smooth(0.0f, 0.02f, su) - 0.0f;
        h -= 1.2f * Smooth(0.0f, 0.02f, su) * Smooth(0.98f, 1.0f, su);
        float bk = 0.06f;
        r += (bk - r) * bleed * 0.9f; g += (bk - g) * bleed * 0.9f; b += (bk - b) * bleed * 0.9f;
        r -= seam * 0.02f; g -= seam * 0.02f; b -= seam * 0.02f;

        // an old repair patch, a little lighter and newer
        float pu = u - 0.62f, pv = v - 0.28f;
        float patch = Smooth(0.13f, 0.12f, Math.Abs(pu)) * Smooth(0.09f, 0.08f, Math.Abs(pv));
        r += 0.035f * patch; g += 0.035f * patch; b += 0.03f * patch;
        float patchEdge = patch * (1f - Smooth(0.105f, 0.12f, Math.Abs(pu)) * Smooth(0.07f, 0.08f, Math.Abs(pv)));
        h += 0.8f * patch;
        r -= 0.05f * patchEdge; g -= 0.05f * patchEdge; b -= 0.05f * patchEdge;

        // blisters (bubbles under the felt)
        float bd, bid;
        Voronoi(u, v, 7, 77, out bd, out bid);
        if (bid > 0.93f) { float bl = Smooth(0.22f, 0.0f, bd); h += 0.6f * bl * bl; r += 0.02f * bl; g += 0.02f * bl; b += 0.02f * bl; }

        // dried water stains (pale rings) and dirt / moss in the low parts
        float st = FBM(u, v, 4, 63);
        float ring = Smooth(0.03f, 0.0f, Math.Abs(st - 0.55f));
        r += 0.04f * ring; g += 0.04f * ring; b += 0.035f * ring;
        float dirt = Smooth(0.55f, 0.75f, FBM(u + 0.3f, v, 5, 88));
        r = r * (1f - 0.35f * dirt) + 0.06f * dirt; g = g * (1f - 0.35f * dirt) + 0.075f * dirt; b = b * (1f - 0.35f * dirt) + 0.04f * dirt;
        float moss = Smooth(0.68f, 0.8f, FBM(u, v + 0.5f, 6, 17)) * Smooth(0.4f, 0.7f, grit);
        r += (0.12f - r) * moss * 0.6f; g += (0.16f - g) * moss * 0.6f; b += (0.07f - b) * moss * 0.6f;
        h += 0.4f * moss;
    }

    // ---------------------------------------------------------------- brick
    static void RBrick(float u, float v, out float r, out float g, out float b, out float h)
    {
        const int cols = 4, rows = 14;
        float y = v * rows;
        int row = (int)Math.Floor(y);
        float x = u * cols + ((row & 1) == 1 ? 0.5f : 0f);
        int col = Mod((int)Math.Floor(x), cols);
        float fx = Frac(x), fy = Frac(y);
        float mortarX = 0.045f, mortarY = 0.13f;
        float ex = Math.Min(fx, 1f - fx) / mortarX, ey = Math.Min(fy, 1f - fy) / mortarY;
        // chipped corners and edges: the brick shape wobbles
        float wob = 0.35f * (FBM(u, v, 16, 5) - 0.5f);
        float inBrick = Smooth(0.9f, 1.25f, Math.Min(ex, ey) + wob);

        float id = H(col, Mod(row, rows), 11);
        float id2 = H(col, Mod(row, rows), 29);
        // reds, browns and the odd dark over-fired brick
        float br = 0.42f + 0.16f * id, bg = 0.2f + 0.07f * id, bb = 0.13f + 0.05f * id;
        if (id2 > 0.82f) { br *= 0.55f; bg *= 0.6f; bb *= 0.7f; }
        else if (id2 < 0.12f) { br *= 1.1f; bg *= 1.2f; bb *= 1.15f; }
        float speck = H((int)(u * 512), (int)(v * 512), 2);
        float surf = FBM(u, v, 12, 31);
        br *= 0.85f + 0.3f * surf; bg *= 0.85f + 0.3f * surf; bb *= 0.85f + 0.3f * surf;
        if (speck > 0.93f) { br *= 0.7f; bg *= 0.7f; bb *= 0.7f; }

        float m = 0.33f + 0.08f * FBM(u, v, 24, 7) + 0.06f * (speck - 0.5f);
        float mr = m, mg = m * 0.97f, mb = m * 0.9f;

        r = mr + (br - mr) * inBrick; g = mg + (bg - mg) * inBrick; b = mb + (bb - mb) * inBrick;
        h = 0.15f * speck + inBrick * (0.9f + 0.25f * surf);

        // soot and rain streaks running down, pale salt (efflorescence) here and there
        float soot = Smooth(0.5f, 0.85f, FBM(u * 1f, v * 0.25f + u * 0.1f, 4, 51));
        r *= 1f - 0.45f * soot; g *= 1f - 0.45f * soot; b *= 1f - 0.4f * soot;
        float salt = Smooth(0.72f, 0.9f, FBM(u, v, 5, 93)) * (1f - inBrick * 0.5f);
        r += 0.15f * salt; g += 0.15f * salt; b += 0.14f * salt;
    }

    // ---------------------------------------------------------------- concrete
    static void Concrete(float u, float v, out float r, out float g, out float b, out float h)
    {
        float n = FBM(u, v, 4, 15), fine = FBM(u, v, 32, 3);
        float k = 0.42f + 0.12f * (n - 0.5f) + 0.06f * (fine - 0.5f);
        r = k; g = k * 0.99f; b = k * 0.96f;
        h = 0.5f * fine + 0.2f * n;
        // air pores
        float pd, pid;
        Voronoi(u, v, 60, 21, out pd, out pid);
        if (pid > 0.7f) { float p = Smooth(0.18f, 0.06f, pd); h -= 1.2f * p; r -= 0.12f * p; g -= 0.12f * p; b -= 0.12f * p; }
        // dark rain streaks and lichen spots
        float streak = Smooth(0.55f, 0.85f, FBM(u * 2f, v * 0.3f, 4, 71));
        r *= 1f - 0.35f * streak; g *= 1f - 0.35f * streak; b *= 1f - 0.32f * streak;
        float lich = Smooth(0.78f, 0.86f, FBM(u, v, 9, 37));
        r += (0.5f - r) * lich * 0.4f; g += (0.5f - g) * lich * 0.4f; b += (0.35f - b) * lich * 0.4f;
    }

    // ---------------------------------------------------------------- weathered planks (grain runs along u)
    static void Wood(float u, float v, out float r, out float g, out float b, out float h)
    {
        // long, nearly straight grain lines with small wobbles
        float warp = 0.012f * (FBM(u, v, 2, 8) - 0.5f) + 0.004f * (FBM(u, v, 8, 9) - 0.5f);
        float grain = FBM(u, v, 2, 13);
        float ring = Frac((v + warp) * 26f + grain * 0.6f);
        float lines = Smooth(0.0f, 0.15f, ring) * Smooth(1.0f, 0.55f, ring);
        lines = lines * 0.7f + 0.3f * FBM(u * 0.5f, v * 64f > 0 ? v : v, 4, 77);
        float fine = FBM(u, v, 32, 44);
        // knots
        float kd, kid;
        Voronoi(u, v, 3, 66, out kd, out kid);
        float knot = kid > 0.6f ? Smooth(0.12f, 0.02f, kd) : 0f;

        float weather = Smooth(0.3f, 0.8f, FBM(u, v, 4, 90));     // sun bleached to silver-grey in places
        float k = 0.25f + 0.08f * lines + 0.05f * (fine - 0.5f);
        r = k * 1.25f; g = k * 1.0f; b = k * 0.78f;
        float gr = 0.32f + 0.08f * lines;
        r += (gr - r) * weather; g += (gr * 0.97f - g) * weather; b += (gr * 0.92f - b) * weather;
        r -= 0.15f * knot; g -= 0.13f * knot; b -= 0.1f * knot;

        // cracks along the grain
        float crack = Smooth(0.012f, 0.0f, Math.Abs(FBM(u * 0.5f, v * 3f, 4, 101) - 0.5f)) * Smooth(0.45f, 0.6f, FBM(u, v, 2, 5));
        r *= 1f - 0.7f * crack; g *= 1f - 0.7f * crack; b *= 1f - 0.7f * crack;
        h = 0.6f * lines + 0.3f * fine - 1.5f * crack - 0.5f * knot;
    }

    // ---------------------------------------------------------------- galvanized metal
    static void Metal(float u, float v, out float r, out float g, out float b, out float h)
    {
        float sd, sid;
        Voronoi(u, v, 14, 5, out sd, out sid);                     // zinc spangles
        float k = 0.55f + 0.05f * (sid - 0.5f) + 0.04f * (FBM(u, v, 8, 3) - 0.5f);
        r = k * 0.97f; g = k; b = k * 1.02f;
        h = 0.08f * sid;
        // rust running down from the top and from seams
        float run = Smooth(0.6f, 0.85f, FBM(u * 3f, v * 0.35f, 4, 23)) * Smooth(0.3f, 1f, v);
        r += (0.4f - r) * run * 0.7f; g += (0.22f - g) * run * 0.7f; b += (0.12f - b) * run * 0.7f;
        h += 0.4f * run * FBM(u, v, 30, 9);
        float grime = Smooth(0.45f, 0.75f, FBM(u, v, 3, 61));
        r *= 1f - 0.3f * grime; g *= 1f - 0.3f * grime; b *= 1f - 0.3f * grime;
    }

    // ---------------------------------------------------------------- woven cloth (white, the material tints it)
    static void Fabric(float u, float v, out float r, out float g, out float b, out float h)
    {
        float wu = (float)Math.Sin(u * 2f * Math.PI * 160f), wv = (float)Math.Sin(v * 2f * Math.PI * 160f);
        float weave = 0.5f + 0.25f * wu * Math.Sign(wv) + 0.25f * wv * Math.Sign(wu);
        float slub = FBM(u * 0.2f, v, 3, 12);
        float k = 0.82f + 0.08f * (weave - 0.5f) + 0.08f * (slub - 0.5f);
        float stain = Smooth(0.62f, 0.8f, FBM(u, v, 3, 70));
        r = k * (1f - 0.15f * stain); g = k * (1f - 0.18f * stain); b = k * (1f - 0.25f * stain);
        h = weave;
    }

    // the same cloth with an old blood stain, drips and a smeared hand print (for one creepy sheet)
    static void FabricBlood(float u, float v, out float r, out float g, out float b, out float h)
    {
        Fabric(u, v, out r, out g, out b, out h);
        float n = FBM(u, v, 6, 31);
        float du = u - 0.5f, dv = v - 0.58f;
        float blot = Smooth(0.2f, 0.12f, (float)Math.Sqrt(du * du * 1.4f + dv * dv) + 0.12f * (n - 0.5f));
        float drip = 0f;
        for (int k = 0; k < 5; k++)
        {
            float x = 0.38f + k * 0.06f + 0.02f * (float)Math.Sin(k * 7.1f);
            float len = 0.18f + 0.12f * (float)Math.Abs(Math.Sin(k * 3.3f));
            float w = 0.008f + 0.004f * (k % 2);
            if (v < 0.5f && v > 0.5f - len) drip = Math.Max(drip, Smooth(w, w * 0.4f, Math.Abs(u - x)) * Smooth(0.5f - len, 0.5f - len + 0.03f, v));
        }
        float hp = 0f;   // hand print: a palm and four fingers dragged down
        float pu = u - 0.28f, pv = v - 0.72f;
        hp = Math.Max(hp, Smooth(0.06f, 0.045f, (float)Math.Sqrt(pu * pu + pv * pv * 0.7f)));
        for (int f = 0; f < 4; f++)
        {
            float fx = 0.245f + f * 0.024f;
            if (v > 0.74f && v < 0.86f - Math.Abs(f - 1.5f) * 0.02f) hp = Math.Max(hp, Smooth(0.01f, 0.006f, Math.Abs(u - fx)));
        }
        float a = Math.Max(blot * (0.6f + 0.4f * n), Math.Max(drip, hp * 0.85f));
        r += (0.32f - r) * a; g += (0.04f - g) * a; b += (0.035f - b) * a;
    }

    // ---------------------------------------------------------------- city windows (8 x 8 per picture)
    static void CityWinCore(float u, float v, out float r, out float g, out float b, out float glow)
    {
        const int n = 8;
        float x = u * n, y = v * n;
        int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
        float fx = Frac(x), fy = Frac(y);
        bool win = fx > 0.18f && fx < 0.82f && fy > 0.25f && fy < 0.82f;
        float wall = 0.07f + 0.03f * FBM(u, v, 8, 4);
        r = wall; g = wall * 0.98f; b = wall * 1.02f; glow = 0f;
        // floor lines
        if (fy < 0.06f) { r *= 0.7f; g *= 0.7f; b *= 0.7f; }
        if (!win) return;
        float id = H(cx, cy, 17), id2 = H(cx, cy, 51);
        if (id < 0.3f)
        {
            // lit: warm lamps, a few cold TV / office lights, blinds and curtains
            float wr = 1f, wg = 0.72f, wb = 0.42f;
            if (id2 > 0.8f) { wr = 0.65f; wg = 0.8f; wb = 1f; }
            float blind = id2 < 0.35f ? (0.75f + 0.25f * (float)Math.Sin(fy * 70f)) : 1f;
            float curtain = (id2 > 0.35f && id2 < 0.55f) ? Smooth(0.18f, 0.35f, fx) * Smooth(0.82f, 0.65f, fx) * 0.8f + 0.2f : 1f;
            float inner = (0.55f + 0.45f * id / 0.3f) * blind * curtain;
            glow = inner;
            r = wr * inner * 0.9f; g = wg * inner * 0.9f; b = wb * inner * 0.9f;
        }
        else
        {
            // dark glass that catches a little sky
            float refl = 0.05f + 0.06f * fy;
            r = refl * 0.6f; g = refl * 0.7f; b = refl;
        }
    }
    static void CityWin(float u, float v, out float r, out float g, out float b, out float h)
    { float gl; CityWinCore(u, v, out r, out g, out b, out gl); h = 0; }
    static void CityWinGlow(float u, float v, out float r, out float g, out float b, out float h)
    {
        float gl, rr, gg, bb;
        CityWinCore(u, v, out rr, out gg, out bb, out gl);
        r = gl > 0 ? rr : 0f; g = gl > 0 ? gg : 0f; b = gl > 0 ? bb : 0f; h = 0;
    }

    // ---------------------------------------------------------------- abandoned flats (8 x 8 windows per picture)
    // stained concrete, rust and rain streaks under the windows; most windows are broken, black or boarded up,
    // some have torn curtains, and only a very few still have a light on
    static void RuinWinCore(float u, float v, out float r, out float g, out float b, out float glow)
    {
        const int n = 8;
        float x = u * n, y = v * n;
        int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
        float fx = Frac(x), fy = Frac(y);
        float n1 = FBM(u, v, 6, 21), n2 = FBM(u, v, 24, 22);
        float wall = 0.4f + 0.22f * (n1 - 0.5f) + 0.07f * (n2 - 0.5f);
        // dirt streaks running down below each window, and big damp patches
        float streak = Smooth(0.82f, 0.25f, fy) * Smooth(0.34f, 0.18f, Math.Abs(fx - 0.5f)) * (0.4f + 0.6f * FBM(u * 4f, v * 0.5f, 6, 23));
        float damp = Smooth(0.55f, 0.75f, FBM(u, v * 0.6f, 3, 24));
        wall *= 1f - 0.6f * streak - 0.4f * damp;
        float moss = Smooth(0.68f, 0.82f, FBM(u + 0.4f, v, 5, 25)) * Smooth(0.5f, 0.0f, v);    // green damp low down
        wall *= 1f - 0.15f * moss;
        r = wall * 1.02f; g = wall * (1f + 0.06f * moss); b = wall * 0.92f; glow = 0f;
        if (fy < 0.05f) { r *= 0.75f; g *= 0.75f; b *= 0.75f; }                // floor slab line
        bool win = fx > 0.2f && fx < 0.8f && fy > 0.25f && fy < 0.8f;
        // a concrete sill under the window
        if (fx > 0.17f && fx < 0.83f && fy > 0.2f && fy < 0.25f) { r = g = b = 0.5f * (0.8f + 0.2f * n2); }
        if (!win) return;
        float id = H(cx, cy, 71), id2 = H(cx, cy, 73);
        float wx = (fx - 0.2f) / 0.6f, wy = (fy - 0.25f) / 0.55f;
        if (id < 0.015f)
        {   // a light still on behind a dirty curtain
            float c = 0.6f + 0.4f * FBM(u * 3f, v * 3f, 4, 74);
            r = 0.9f * c; g = 0.6f * c; b = 0.3f * c; glow = c;
        }
        else if (id < 0.3f)
        {   // boarded up with planks
            float plank = Frac(wy * 4f + 0.08f * (float)Math.Sin(wx * 3f + id2 * 6f));
            float gap = Smooth(0.0f, 0.06f, plank) * Smooth(1.0f, 0.92f, plank);
            float wood = 0.3f + 0.1f * FBM(u * 2f, v * 8f, 6, 75);
            r = wood * 1.15f * gap; g = wood * 0.95f * gap; b = wood * 0.7f * gap;
        }
        else if (id < 0.42f)
        {   // torn pale curtain hanging in the dark
            float curtain = Smooth(0.5f, 0.3f, Math.Abs(wx - 0.3f - 0.1f * (float)Math.Sin(wy * 9f))) * Smooth(0.0f, 0.3f, wy + 0.2f * FBM(u * 5f, v, 4, 76));
            float dark = 0.03f;
            r = dark + 0.4f * curtain; g = dark + 0.38f * curtain; b = dark + 0.33f * curtain;
        }
        else
        {   // broken glass: black inside, a few jagged shards still in the frame
            float edge = Math.Min(Math.Min(wx, 1f - wx), Math.Min(wy, 1f - wy));
            float shard = Smooth(0.12f, 0.0f, edge + 0.08f * (FBM(u * 6f, v * 6f, 8, 77) - 0.5f)) * (id2 > 0.4f ? 1f : 0f);
            float k = 0.02f + 0.03f * wy;
            r = k + 0.15f * shard; g = k + 0.17f * shard; b = k + 0.2f * shard;
        }
        // window frame
        float fr = Math.Min(Math.Min(wx, 1f - wx), Math.Min(wy, 1f - wy));
        if (fr < 0.04f) { r = g = b = 0.2f; }
    }
    static void RuinWin(float u, float v, out float r, out float g, out float b, out float h)
    { float gl; RuinWinCore(u, v, out r, out g, out b, out gl); h = 0; }
    static void RuinWinGlow(float u, float v, out float r, out float g, out float b, out float h)
    {
        float gl, rr, gg, bb;
        RuinWinCore(u, v, out rr, out gg, out bb, out gl);
        r = gl > 0 ? rr : 0f; g = gl > 0 ? gg : 0f; b = gl > 0 ? bb : 0f; h = 0;
    }

    // ---------------------------------------------------------------- the night sky panorama
    // Mapped like Unity's Skybox/Panoramic: u = 0.5 - atan2(z, x) / 2pi, v = 1 - acos(y) / pi.
    static void DirOf(float u, float v, out float x, out float y, out float z)
    {
        double lon = (0.5 - u) * 2.0 * Math.PI, lat = (1.0 - v) * Math.PI;
        y = (float)Math.Cos(lat);
        x = (float)(Math.Sin(lat) * Math.Cos(lon));
        z = (float)(Math.Sin(lat) * Math.Sin(lon));
    }
    static void UVOf(float x, float y, float z, out float u, out float v)
    {
        u = (float)(0.5 - Math.Atan2(z, x) / (2 * Math.PI));
        v = (float)(1.0 - Math.Acos(Math.Max(-1f, Math.Min(1f, y))) / Math.PI);
        u = Frac(u);
    }

    // the sunset for the opening scene: a low orange sun, warm haze along the horizon, pink and purple clouds,
    // the sky going deep blue overhead and on the side away from the sun
    static byte[] DuskSky(int W, int Hh)
    {
        byte[] d = new byte[W * Hh * 3];
        float sx = SunDir[0], sy = SunDir[1], sz = SunDir[2];
        for (int py = 0; py < Hh; py++)
            for (int px = 0; px < W; px++)
            {
                float u = (px + 0.5f) / W, v = (py + 0.5f) / Hh;
                float x, y, z;
                DirOf(u, v, out x, out y, out z);
                float cosS = x * sx + y * sy + z * sz;
                float toSun = (cosS + 1f) * 0.5f;                                   // 1 facing the sun, 0 facing away
                float up = Math.Max(y, 0f);
                float hz = (float)Math.Exp(-up * 5f);                               // close to the horizon
                // overhead: deep blue-violet; horizon: orange toward the sun, dusty pink-violet away from it
                float zr = 0.1f, zg = 0.12f, zb = 0.3f;
                float hr = 0.5f + 0.5f * toSun * toSun, hg = 0.32f + 0.24f * toSun * toSun, hb = 0.42f - 0.2f * toSun * toSun;
                float r = zr + (hr - zr) * hz, g = zg + (hg - zg) * hz, b = zb + (hb - zb) * hz;
                // glow around the sun
                float ang = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, cosS)));
                float glow = (float)(0.55 * Math.Exp(-ang / 0.25) + 0.9 * Math.Exp(-ang / 0.05));
                r += 1.0f * glow; g += 0.6f * glow; b += 0.25f * glow;
                // the sun itself
                float disc = Smooth(0.03f, 0.024f, ang);
                r += (1.2f - r) * disc; g += (0.95f - g) * disc; b += (0.7f - b) * disc;
                // below the horizon: dark haze (the street and houses cover it anyway)
                if (y < 0) { float k = Math.Min(1f, -y * 5f); r *= 1f - 0.6f * k; g *= 1f - 0.6f * k; b *= 1f - 0.55f * k; }

                // long streaky clouds, lit orange and pink from below near the sun, violet away from it
                float c = FBM(u, v, 6, 31) * 0.6f + FBM(u, v, 18, 32) * 0.4f;
                float cover = Smooth(0.44f, 0.64f, c) * Smooth(0.0f, 0.05f, y) * (1f - Smooth(0.35f, 0.7f, y));
                float lit = (float)Math.Pow(toSun, 3);
                float cr = 0.35f + 0.65f * lit, cg = 0.22f + 0.33f * lit, cb = 0.33f + 0.05f * lit;
                float edge = Smooth(0.6f, 0.68f, c) * (float)Math.Exp(-ang / 0.6);      // bright rims near the sun
                cr += 0.4f * edge; cg += 0.25f * edge; cb += 0.1f * edge;
                r += (cr - r) * cover * 0.85f; g += (cg - g) * cover * 0.85f; b += (cb - b) * cover * 0.85f;

                int i = (py * W + px) * 3;
                d[i] = (byte)(Clamp01(r) * 255f); d[i + 1] = (byte)(Clamp01(g) * 255f); d[i + 2] = (byte)(Clamp01(b) * 255f);
            }
        return d;
    }

    static byte[] NightSky(int W, int Hh)
    {
        float[] r = new float[W * Hh], g = new float[W * Hh], b = new float[W * Hh];
        float[] cloud = new float[W * Hh];
        float mx = MoonDir[0], my = MoonDir[1], mz = MoonDir[2];

        // Milky Way: a soft band along a tilted great circle
        float[] band = Norm(new float[] { 0.3f, 0.55f, -0.78f });

        for (int py = 0; py < Hh; py++)
            for (int px = 0; px < W; px++)
            {
                float u = (px + 0.5f) / W, v = (py + 0.5f) / Hh;
                float x, y, z;
                DirOf(u, v, out x, out y, out z);
                float up = Math.Max(y, 0f);
                // deep blue overhead, lighter and warmer near the horizon (the city lights the haze)
                float t = (float)Math.Pow(up, 0.45);
                float sr = 0.075f + (0.012f - 0.075f) * t, sg = 0.075f + (0.017f - 0.075f) * t, sb = 0.1f + (0.045f - 0.1f) * t;
                float az = FBM(u, 0.5f, 6, 3);
                float glow = (float)Math.Exp(-up * 8f) * (0.6f + 0.5f * az);
                sr += 0.2f * glow; sg += 0.11f * glow; sb += 0.05f * glow;
                if (y < 0) { float d = Math.Min(1f, -y * 6f); sr *= 1f - 0.7f * d; sg *= 1f - 0.7f * d; sb *= 1f - 0.7f * d; }

                // Milky Way glow
                float bd = Math.Abs(x * band[0] + y * band[1] + z * band[2]);
                float mw = (float)Math.Exp(-bd * bd * 60f) * (0.35f + 0.65f * FBM(u, v, 12, 9)) * Smooth(0.0f, 0.35f, y);
                sr += 0.03f * mw; sg += 0.032f * mw; sb += 0.04f * mw;

                // moon halo
                float cosA = x * mx + y * my + z * mz;
                float ang = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, cosA)));
                float halo = (float)(0.25 * Math.Exp(-ang / 0.09) + 0.5 * Math.Exp(-ang / 0.025));
                sr += 0.55f * halo; sg += 0.6f * halo; sb += 0.68f * halo;

                // clouds: thin streaks, thicker near the horizon, gone right overhead
                float cu = u, cv = v;
                float c = FBM(cu * 1f, cv * 1f, 8, 55) * 0.65f + FBM(cu, cv, 24, 56) * 0.35f;
                float cover = Smooth(0.47f, 0.7f, c) * Smooth(-0.02f, 0.06f, y) * (1f - Smooth(0.45f, 0.8f, y));
                cloud[py * W + px] = cover;

                int i = py * W + px;
                r[i] = sr; g[i] = sg; b[i] = sb;
            }

        // stars (more of them along the Milky Way), splatted as tiny soft points
        Random rnd = new Random(7);
        for (int s = 0; s < 9000; s++)
        {
            float x = (float)(rnd.NextDouble() * 2 - 1), y = (float)(rnd.NextDouble() * 2 - 1), z = (float)(rnd.NextDouble() * 2 - 1);
            float l = (float)Math.Sqrt(x * x + y * y + z * z);
            if (l > 1f || l < 0.01f) { s--; continue; }
            x /= l; y /= l; z /= l;
            if (y < 0.02f) continue;
            float bd = Math.Abs(x * band[0] + y * band[1] + z * band[2]);
            if (bd > 0.18f && rnd.NextDouble() < 0.55) continue;
            float bright = (float)Math.Pow(rnd.NextDouble(), 6.0) * 0.9f + 0.04f;
            bright *= Smooth(0.02f, 0.25f, y);                                // fainter in the haze near the horizon
            float tint = (float)rnd.NextDouble();
            float cr = tint < 0.2f ? 0.8f : (tint > 0.85f ? 1f : 0.95f);
            float cb = tint < 0.2f ? 1f : (tint > 0.85f ? 0.75f : 0.95f);
            float u, v;
            UVOf(x, y, z, out u, out v);
            float fx = u * W, fy = v * Hh;
            int ix = (int)fx, iy = (int)fy;
            float rad = bright > 0.4f ? 1.6f : 1.0f;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int qx = Mod(ix + dx, W), qy = iy + dy;
                    if (qy < 0 || qy >= Hh) continue;
                    float ddx = ix + dx + 0.5f - fx, ddy = qy + 0.5f - fy;
                    float w = (float)Math.Exp(-(ddx * ddx + ddy * ddy) / (rad * rad * 0.5f)) * bright;
                    int i = qy * W + qx;
                    r[i] += w * cr; g[i] += w * 0.95f; b[i] += w * cb;
                }
        }

        // the moon: a bright disc with darker seas, softer at the edge
        float moonR = 0.022f;
        for (int py = 0; py < Hh; py++)
            for (int px = 0; px < W; px++)
            {
                int i = py * W + px;
                float u = (px + 0.5f) / W, v = (py + 0.5f) / Hh;
                float x, y, z;
                DirOf(u, v, out x, out y, out z);
                float cosA = x * mx + y * my + z * mz;
                float ang = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, cosA)));
                float c = cloud[i];
                if (ang < moonR * 1.2f)
                {
                    float d = ang / moonR;
                    float disc = Smooth(1.02f, 0.96f, d);
                    // local coordinates on the disc for the seas
                    float sx = x - mx, sy = y - my, sz = z - mz;
                    float a1 = (sx * mz - sz * mx) / moonR, a2 = sy / moonR;
                    float seas = Smooth(0.45f, 0.65f, FBM(a1 * 0.25f + 0.5f, a2 * 0.25f + 0.5f, 4, 12));
                    float limb = 0.75f + 0.25f * (float)Math.Sqrt(Math.Max(0f, 1f - d * d));
                    float mk = (1.15f - 0.35f * seas) * limb;
                    r[i] += (mk * 1.0f - r[i]) * disc; g[i] += (mk * 0.98f - g[i]) * disc; b[i] += (mk * 0.92f - b[i]) * disc;
                }
                // clouds in front: dark and warm underneath (city light), silver near the moon
                float lit = (float)Math.Exp(-ang / 0.25) * 0.5f;
                float cr = 0.05f + 0.06f * (float)Math.Exp(-Math.Max(y, 0f) * 6f) + lit * 0.6f;
                float cg = 0.05f + 0.04f * (float)Math.Exp(-Math.Max(y, 0f) * 6f) + lit * 0.62f;
                float cb = 0.065f + 0.02f * (float)Math.Exp(-Math.Max(y, 0f) * 6f) + lit * 0.68f;
                float a = c * 0.88f;
                r[i] += (cr - r[i]) * a; g[i] += (cg - g[i]) * a; b[i] += (cb - b[i]) * a;
            }

        byte[] d2 = new byte[W * Hh * 3];
        for (int i = 0; i < W * Hh; i++)
        {
            d2[i * 3] = (byte)(Clamp01(r[i]) * 255f);
            d2[i * 3 + 1] = (byte)(Clamp01(g[i]) * 255f);
            d2[i * 3 + 2] = (byte)(Clamp01(b[i]) * 255f);
        }
        return d2;
    }
}
