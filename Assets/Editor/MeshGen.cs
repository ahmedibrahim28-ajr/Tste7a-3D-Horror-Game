using System;
using System.Collections.Generic;

// Builds 3D shapes with code: ghosts, chandelier, battery, flashlight.
// Pure geometry (no Unity types), so every shape is a list of points and triangles.
public class Geo
{
    public List<float> V = new List<float>();
    public List<float> UV = new List<float>();
    public List<int> T = new List<int>();
    public int N { get { return V.Count / 3; } }

    public int Add(float x, float y, float z, float u, float v)
    {
        V.Add(x); V.Add(y); V.Add(z); UV.Add(u); UV.Add(v);
        return N - 1;
    }
    public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

    public Geo Move(float dx, float dy, float dz)
    {
        for (int i = 0; i < V.Count; i += 3) { V[i] += dx; V[i + 1] += dy; V[i + 2] += dz; }
        return this;
    }
    public Geo Scale(float sx, float sy, float sz)
    {
        for (int i = 0; i < V.Count; i += 3) { V[i] *= sx; V[i + 1] *= sy; V[i + 2] *= sz; }
        return this;
    }
    public Geo RotX(float deg)
    {
        float c = (float)Math.Cos(deg * Math.PI / 180), s = (float)Math.Sin(deg * Math.PI / 180);
        for (int i = 0; i < V.Count; i += 3) { float y = V[i + 1], z = V[i + 2]; V[i + 1] = y * c - z * s; V[i + 2] = y * s + z * c; }
        return this;
    }
    public Geo RotY(float deg)
    {
        float c = (float)Math.Cos(deg * Math.PI / 180), s = (float)Math.Sin(deg * Math.PI / 180);
        for (int i = 0; i < V.Count; i += 3) { float x = V[i], z = V[i + 2]; V[i] = x * c + z * s; V[i + 2] = -x * s + z * c; }
        return this;
    }
    public Geo RotZ(float deg)
    {
        float c = (float)Math.Cos(deg * Math.PI / 180), s = (float)Math.Sin(deg * Math.PI / 180);
        for (int i = 0; i < V.Count; i += 3) { float x = V[i], y = V[i + 1]; V[i] = x * c - y * s; V[i + 1] = x * s + y * c; }
        return this;
    }
    public Geo Merge(Geo o)
    {
        int b = N;
        V.AddRange(o.V); UV.AddRange(o.UV);
        foreach (int t in o.T) T.Add(t + b);
        return this;
    }
    // make it visible from both sides (cloth)
    public Geo Double()
    {
        int n = N;
        int tc = T.Count;
        for (int i = 0; i < n; i++) Add(V[i * 3], V[i * 3 + 1], V[i * 3 + 2], UV[i * 2], UV[i * 2 + 1]);
        for (int i = 0; i < tc; i += 3) Tri(T[i] + n, T[i + 2] + n, T[i + 1] + n);
        return this;
    }
    public Geo Clone() { Geo g = new Geo(); g.Merge(this); return g; }
}

public static class MeshGen
{
    const float PI = 3.1415927f;
    public delegate void Warp(float theta, float t, ref float y, ref float r);

    // ---------------------------------------------------------------- tools
    static float Hash(int a, int b, int s)
    {
        unchecked
        {
            int h = a * 374761393 + b * 668265263 + s * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }
    // smooth 1D noise on a loop (so ragged edges join up all around)
    static float LoopNoise(float theta, int cells, int seed)
    {
        float x = (theta + PI) / (2 * PI) * cells;
        int x0 = (int)Math.Floor(x);
        float t = x - x0; t = t * t * (3 - 2 * t);
        float a = Hash(((x0 % cells) + cells) % cells, 0, seed), b = Hash((((x0 + 1) % cells) + cells) % cells, 0, seed);
        return a + (b - a) * t;
    }

    static float[] CR(float[] p0, float[] p1, float[] p2, float[] p3, float t)
    {
        float[] r = new float[3];
        float t2 = t * t, t3 = t2 * t;
        for (int i = 0; i < 3; i++)
            r[i] = 0.5f * ((2 * p1[i]) + (-p0[i] + p2[i]) * t + (2 * p0[i] - 5 * p1[i] + 4 * p2[i] - p3[i]) * t2 + (-p0[i] + 3 * p1[i] - 3 * p2[i] + p3[i]) * t3);
        return r;
    }

    // smooth curve through control points
    public static float[][] Spline(float[][] c, int per)
    {
        List<float[]> o = new List<float[]>();
        for (int i = 0; i < c.Length - 1; i++)
        {
            float[] p0 = c[Math.Max(i - 1, 0)], p1 = c[i], p2 = c[i + 1], p3 = c[Math.Min(i + 2, c.Length - 1)];
            for (int s = 0; s < per; s++) o.Add(CR(p0, p1, p2, p3, s / (float)per));
        }
        o.Add(c[c.Length - 1]);
        return o.ToArray();
    }

    // ---------------------------------------------------------------- shapes
    // A tube that follows a curve. rad has one radius per control point.
    public static Geo Tube(float[][] ctrl, float[] rad, int per, int sides, bool capStart = true, bool capEnd = true)
    {
        float[][] P = Spline(ctrl, per);
        int n = P.Length;
        float[] R = new float[n];
        for (int k = 0; k < n; k++)
        {
            float f = k / (float)(n - 1) * (ctrl.Length - 1);
            int i = Math.Min((int)f, ctrl.Length - 2);
            R[k] = rad[i] + (rad[i + 1] - rad[i]) * (f - i);
        }
        Geo g = new Geo();
        float[] Nn = null;
        float[][] Tn = new float[n][];
        for (int k = 0; k < n; k++)
        {
            float[] a = P[Math.Max(k - 1, 0)], b = P[Math.Min(k + 1, n - 1)];
            Tn[k] = Norm(new float[] { b[0] - a[0], b[1] - a[1], b[2] - a[2] });
        }
        float[] ax = Math.Abs(Tn[0][1]) < 0.9f ? new float[] { 0, 1, 0 } : new float[] { 1, 0, 0 };
        Nn = Norm(Cross(Tn[0], ax));
        int cols = sides + 1;
        for (int k = 0; k < n; k++)
        {
            float d = Dot(Nn, Tn[k]);
            Nn = Norm(new float[] { Nn[0] - Tn[k][0] * d, Nn[1] - Tn[k][1] * d, Nn[2] - Tn[k][2] * d });
            float[] Bn = Cross(Tn[k], Nn);
            // end caps shrink to a point
            float rr = R[k];
            for (int j = 0; j <= sides; j++)
            {
                float ph = 2 * PI * j / sides;
                float c = (float)Math.Cos(ph), s = (float)Math.Sin(ph);
                g.Add(P[k][0] + rr * (c * Nn[0] + s * Bn[0]), P[k][1] + rr * (c * Nn[1] + s * Bn[1]), P[k][2] + rr * (c * Nn[2] + s * Bn[2]), j / (float)sides, k / (float)(n - 1));
            }
        }
        for (int k = 0; k < n - 1; k++)
            for (int j = 0; j < sides; j++)
            {
                int p00 = k * cols + j, p01 = p00 + 1, p10 = (k + 1) * cols + j, p11 = p10 + 1;
                g.Tri(p00, p01, p11); g.Tri(p00, p11, p10);
            }
        // close the ends with a fan
        if (capStart) Cap(g, 0, cols, sides, P[0], true);
        if (capEnd) Cap(g, (n - 1) * cols, cols, sides, P[n - 1], false);
        return g;
    }

    static void Cap(Geo g, int ringStart, int cols, int sides, float[] center, bool start)
    {
        int c = g.Add(center[0], center[1], center[2], 0.5f, start ? 0f : 1f);
        for (int j = 0; j < sides; j++)
        {
            if (start) g.Tri(c, ringStart + j + 1, ringStart + j);
            else g.Tri(c, ringStart + j, ringStart + j + 1);
        }
    }

    // A shape spun around the Y axis. profile = list of (radius, y). zs stretches it front-to-back.
    public static Geo Revolve(float[][] profile, int seg, Warp warp = null, float zs = 1f, bool capBottom = false)
    {
        int n = profile.Length;
        float[] arc = new float[n];
        for (int i = 1; i < n; i++)
        {
            float dr = profile[i][0] - profile[i - 1][0], dy = profile[i][1] - profile[i - 1][1];
            arc[i] = arc[i - 1] + (float)Math.Sqrt(dr * dr + dy * dy);
        }
        float total = Math.Max(arc[n - 1], 0.0001f);
        Geo g = new Geo();
        int cols = seg + 1;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            for (int j = 0; j <= seg; j++)
            {
                float th = -PI + 2 * PI * j / seg;
                float r = profile[i][0], y = profile[i][1];
                if (warp != null) warp(th, t, ref y, ref r);
                g.Add(r * (float)Math.Sin(th), y, r * (float)Math.Cos(th) * zs, j / (float)seg, 1f - arc[i] / total);
            }
        }
        bool down = profile[n - 1][1] < profile[0][1];
        for (int i = 0; i < n - 1; i++)
            for (int j = 0; j < seg; j++)
            {
                int p00 = i * cols + j, p01 = p00 + 1, p10 = (i + 1) * cols + j, p11 = p10 + 1;
                if (down) { g.Tri(p00, p11, p01); g.Tri(p00, p10, p11); }
                else { g.Tri(p00, p01, p11); g.Tri(p00, p11, p10); }
            }
        if (capBottom)
        {
            int ring = (n - 1) * cols;
            int c = g.Add(0, profile[n - 1][1], 0, 0.5f, 0f);
            for (int j = 0; j < seg; j++) { if (down) g.Tri(c, ring + j + 1, ring + j); else g.Tri(c, ring + j, ring + j + 1); }
        }
        return g;
    }

    public static float[][] Prof(params float[] rY)
    {
        float[][] p = new float[rY.Length / 2][];
        for (int i = 0; i < p.Length; i++) p[i] = new float[] { rY[i * 2], rY[i * 2 + 1], 0 };
        return p;
    }

    // smooth a (radius,y) profile with a spline
    public static float[][] SmoothProf(float[][] p, int per)
    {
        float[][] c = new float[p.Length][];
        for (int i = 0; i < p.Length; i++) c[i] = new float[] { p[i][0], p[i][1], 0 };
        float[][] s = Spline(c, per);
        for (int i = 0; i < s.Length; i++) s[i][0] = Math.Max(s[i][0], 0f);
        return s;
    }

    public static Geo Ellipsoid(float rx, float ry, float rz, int seg, int rings, Warp warp = null)
    {
        float[][] prof = new float[rings + 1][];
        for (int k = 0; k <= rings; k++)
        {
            float a = PI * k / rings;
            prof[k] = new float[] { (float)Math.Sin(a) * rx, (float)Math.Cos(a) * ry, 0 };
        }
        return Revolve(prof, seg, warp, rz / rx);
    }

    public static Geo Torus(float R, float r, int segU, int segV)
    {
        Geo g = new Geo();
        for (int i = 0; i <= segU; i++)
        {
            float a = 2 * PI * i / segU;
            for (int j = 0; j <= segV; j++)
            {
                float b = 2 * PI * j / segV;
                float rr = R + r * (float)Math.Cos(b);
                g.Add(rr * (float)Math.Sin(a), r * (float)Math.Sin(b), rr * (float)Math.Cos(a), i / (float)segU, j / (float)segV);
            }
        }
        int cols = segV + 1;
        for (int i = 0; i < segU; i++)
            for (int j = 0; j < segV; j++)
            {
                int p00 = i * cols + j, p01 = p00 + 1, p10 = (i + 1) * cols + j, p11 = p10 + 1;
                g.Tri(p00, p11, p01); g.Tri(p00, p10, p11);
            }
        return g;
    }

    static float[] Norm(float[] v) { float l = (float)Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]); if (l < 1e-6f) return new float[] { 0, 1, 0 }; return new float[] { v[0] / l, v[1] / l, v[2] / l }; }
    static float[] Cross(float[] a, float[] b) { return new float[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] }; }
    static float Dot(float[] a, float[] b) { return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; }
    static float G(float x, float w) { return (float)Math.Exp(-(x * x) / (w * w)); }
    static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    static float Smooth01(float a, float b, float x) { float t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

    // ---------------------------------------------------------------- GHOST 1 & 2: bedsheet ghosts
    // A bedsheet thrown over a head: smooth dome, soft folds, wavy hem.
    // ragged = torn and jagged hem. reach = arms pushing the sheet forward.
    public static Geo SheetGhost(int seed, bool ragged, bool reach)
    {
        float[][] prof = SmoothProf(Prof(
            0f, 1.80f, 0.11f, 1.77f, 0.19f, 1.70f, 0.225f, 1.60f, 0.215f, 1.50f, 0.21f, 1.42f,
            0.26f, 1.32f, 0.30f, 1.12f, 0.34f, 0.88f, 0.39f, 0.62f, 0.45f, 0.36f, 0.52f, 0.14f, 0.55f, 0.05f), 4);
        int rings = prof.Length;
        Warp w = (float th, float t, ref float y, ref float r) =>
        {
            float yy = y;
            float low = Smooth01(1.4f, 0.1f, yy);                          // folds get deeper toward the hem
            float folds = 0.5f * (float)Math.Cos(5 * th + seed) + 0.3f * (float)Math.Cos(9 * th + seed * 2.3f) + 0.25f * (LoopNoise(th, 11, seed) - 0.5f) * 2f;
            r *= 1f + low * 0.16f * folds + 0.012f * (LoopNoise(th + t * 3f, 17, seed + 5) - 0.5f);
            if (reach)                                                   // two arms under the sheet, pointing forward
            {
                float side = Math.Min(Math.Abs(th - 0.8f), Math.Abs(th + 0.8f));
                float bump = G(side, 0.32f) * G(yy - 1.15f, 0.22f);
                r += 0.2f * bump;
                float front = G(th - 0.55f, 0.3f) + G(th + 0.55f, 0.3f);
                r += 0.09f * front * G(yy - 1.0f, 0.3f);
            }
            // the hem: wavy, and with long hanging tatters if ragged
            float hemLift = 0.05f + 0.06f * (0.5f + 0.5f * (float)Math.Cos(6 * th + seed * 1.7f));
            if (ragged)
            {
                float tat = (float)Math.Pow(LoopNoise(th, 23, seed + 9), 2.2f);
                hemLift = 0.0f + 0.2f * (1f - tat);
            }
            // stretch the lower part down to the hem line
            float k = Smooth01(0.7f, 0.05f, yy);
            y = yy + (hemLift - 0.05f) * k;
        };
        return Revolve(prof, 56, w, 1f, false).Double();
    }

    // ---------------------------------------------------------------- GHOST 1 & 2: the wraith
    // A gaunt floating corpse in a torn hooded robe. Its grey face is sunken, with deep black eye sockets and
    // tiny glowing pupils, and its mouth hangs open far too long, rimmed with jagged teeth. Wet black hair falls
    // over its shoulders, and its long arms reach toward you with clawed fingers. The robe ends in long rags.
    // Faces +Z. bloody = blood running from the eyes and mouth and down the hands.
    //   Robe, Hood, Skin, Socket, Eye, Mouth, Teeth, Hair, Blood      -> body space
    //   ArmL / ArmR + ArmL_Skin / ArmR_Skin / ArmL_Claw ...           -> around the shoulder pivots WraithShoulder
    public static readonly float[] WraithShoulder = { 0.21f, 1.46f, 0.02f };

    public static Parts Wraith(int seed, bool bloody)
    {
        Parts p = new Parts();
        Geo robe = new Geo(), hood = new Geo(), skin = new Geo(), socket = new Geo(), eye = new Geo(), mouth = new Geo(),
            teeth = new Geo(), hair = new Geo(), blood = new Geo();

        // ----- robe: narrow shoulders, hanging in long torn rags that drift above the floor -----
        float[][] prof = SmoothProf(Prof(
            0.06f, 1.47f, 0.16f, 1.46f, 0.235f, 1.43f, 0.24f, 1.32f, 0.215f, 1.15f, 0.225f, 0.9f,
            0.27f, 0.62f, 0.32f, 0.36f, 0.36f, 0.14f, 0.38f, 0.05f), 4);
        Warp rw = (float th, float t, ref float y, ref float r) =>
        {
            float yy = y;
            float low = Smooth01(1.2f, 0.2f, yy);
            float folds = 0.55f * (float)Math.Cos(7 * th + seed) + 0.35f * (float)Math.Cos(13 * th + seed * 1.9f) + 0.4f * (LoopNoise(th, 19, seed) - 0.5f);
            r *= 1f + low * 0.13f * folds;
            // long rags: deep, uneven tears at the hem
            float tat = (float)Math.Pow(LoopNoise(th, 29, seed + 4), 1.6f);
            float tear = (float)Math.Pow(LoopNoise(th, 9, seed + 11), 3f);
            float lift = 0.05f + 0.55f * (1f - tat) * (0.4f + 0.6f * tear);
            float k = Smooth01(0.75f, 0.05f, yy);
            y = yy + (lift - 0.05f) * k;
            r *= 1f + 0.18f * k * (tat - 0.5f);
        };
        robe.Merge(Revolve(prof, 72, rw, 1f, false).Double());

        // ----- hood around the head, open at the front, draping onto the shoulders -----
        hood.Merge(Ellipsoid(0.165f, 0.205f, 0.165f, 22, 16).Move(0f, 1.73f, -0.055f));
        hood.Merge(Ellipsoid(0.2f, 0.11f, 0.15f, 22, 12).Move(0f, 1.47f, -0.07f));
        hood.Merge(Tube(new float[][] { new float[] { -0.13f, 1.86f, 0.06f }, new float[] { -0.16f, 1.7f, 0.1f }, new float[] { -0.15f, 1.55f, 0.08f } },
            new float[] { 0.035f, 0.04f, 0.035f }, 5, 8));
        hood.Merge(Tube(new float[][] { new float[] { 0.13f, 1.86f, 0.06f }, new float[] { 0.16f, 1.7f, 0.1f }, new float[] { 0.15f, 1.55f, 0.08f } },
            new float[] { 0.035f, 0.04f, 0.035f }, 5, 8));

        // ----- the face: long and gaunt, cheeks caved in, jaw hanging -----
        Geo head = Ellipsoid(0.098f, 0.145f, 0.11f, 26, 20).Move(0f, 1.68f, 0.035f);
        for (int i = 0; i < head.V.Count; i += 3)
        {
            float x = head.V[i], y = head.V[i + 1], z = head.V[i + 2];
            if (z > 0.03f)
            {
                // sunken cheeks under the cheekbones
                float cheek = G(Math.Abs(x) - 0.06f, 0.03f) * G(y - 1.62f, 0.04f);
                head.V[i] -= Math.Sign(x) * 0.022f * cheek; head.V[i + 2] -= 0.02f * cheek;
                // deep eye pits
                float pit = G(Math.Abs(x) - 0.042f, 0.022f) * G(y - 1.71f, 0.02f);
                head.V[i + 2] -= 0.03f * pit;
                // sharp cheekbones and brow ridge
                float bone = G(Math.Abs(x) - 0.06f, 0.025f) * G(y - 1.675f, 0.012f) + G(Math.Abs(x) - 0.04f, 0.04f) * G(y - 1.745f, 0.012f);
                head.V[i + 2] += 0.008f * bone;
            }
            // the jaw is stretched down, as if it came loose
            if (y < 1.6f) { float k = (1.6f - y) / 0.1f; head.V[i + 1] -= 0.06f * k; head.V[i] *= 1f - 0.25f * k; }
        }
        skin.Merge(head);
        skin.Merge(Ellipsoid(0.04f, 0.07f, 0.035f, 12, 10).Move(0f, 1.47f, 0.0f));           // thin neck

        // eye sockets (pitch black), with a tiny cold pupil glowing deep inside each
        for (int sd = -1; sd <= 1; sd += 2)
        {
            socket.Merge(Ellipsoid(0.021f, 0.017f, 0.012f, 14, 10).RotZ(-18f * sd).Move(0.041f * sd, 1.707f, 0.117f));
            eye.Merge(Ellipsoid(0.0032f, 0.0032f, 0.003f, 8, 6).Move(0.039f * sd, 1.703f, 0.127f));
        }

        // the mouth: a long black hole, far too big
        mouth.Merge(Ellipsoid(0.03f, 0.068f, 0.016f, 16, 14).Move(0f, 1.565f, 0.118f));
        // jagged teeth along the top and bottom of it, crooked and broken
        Random rnd = new Random(seed * 7 + 1);
        for (int k = -4; k <= 4; k++)
        {
            float fx = k / 4.5f;
            float edge = (float)Math.Sqrt(Math.Max(0f, 1f - fx * fx));
            float x = 0.027f * fx;
            float hTop = 0.018f + 0.012f * (float)rnd.NextDouble(), hBot = 0.016f + 0.012f * (float)rnd.NextDouble();
            teeth.Merge(Cone(0.0045f, hTop, 5).RotX(180f).RotZ((float)(rnd.NextDouble() - 0.5) * 30f).Move(x, 1.565f + 0.062f * edge, 0.124f));
            teeth.Merge(Cone(0.0042f, hBot, 5).RotZ((float)(rnd.NextDouble() - 0.5) * 30f).Move(x, 1.565f - 0.062f * edge, 0.124f));
        }

        // long, wet, stringy black hair falling from under the hood, some strands over the face
        for (int k = 0; k < 40; k++)
        {
            double a = (k / 39.0 - 0.5) * 4.2 + (rnd.NextDouble() - 0.5) * 0.08;                       // around the head, from one cheek to the other
            if (Math.Abs(a) < 0.55) continue;                        // keep the middle of the face clear
            float sx = (float)Math.Sin(a), cz = (float)Math.Cos(a);
            float top = 1.8f + 0.02f * (float)rnd.NextDouble();
            float len = 0.45f + 0.35f * (float)rnd.NextDouble();
            float r0 = 0.105f, r1 = 0.14f + 0.04f * (float)rnd.NextDouble();
            float wob = (float)(rnd.NextDouble() - 0.5) * 0.04f;
            hair.Merge(Tube(new float[][] {
                new float[] { sx * r0, top, cz * r0 + 0.02f },
                new float[] { sx * r1, top - 0.15f, cz * r1 + 0.03f },
                new float[] { sx * (r1 + 0.03f) + wob, top - len * 0.6f, cz * (r1 + 0.04f) + 0.04f },
                new float[] { sx * (r1 + 0.02f) - wob, top - len, cz * (r1 + 0.05f) + 0.05f } },
                new float[] { 0.009f, 0.0075f, 0.005f, 0.0015f }, 4, 5));
        }

        if (bloody)
        {
            // blood running from the eyes and the mouth
            for (int sd = -1; sd <= 1; sd += 2)
            {
                blood.Merge(Tube(new float[][] { new float[] { 0.04f * sd, 1.695f, 0.126f }, new float[] { 0.045f * sd, 1.64f, 0.118f }, new float[] { 0.05f * sd, 1.58f, 0.11f } },
                    new float[] { 0.006f, 0.005f, 0.003f }, 4, 6));
                blood.Merge(Tube(new float[][] { new float[] { 0.02f * sd, 1.5f, 0.12f }, new float[] { 0.022f * sd, 1.44f, 0.09f }, new float[] { 0.02f * sd, 1.4f, 0.06f } },
                    new float[] { 0.007f, 0.006f, 0.003f }, 4, 6));
            }
            blood.Merge(Ellipsoid(0.06f, 0.08f, 0.012f, 12, 10).Move(0f, 1.32f, 0.215f));     // a stain on the chest
        }

        // ----- arms: thin and too long, reaching for you, rags hanging from the sleeves, claws -----
        for (int sd = -1; sd <= 1; sd += 2)
        {
            string side = sd < 0 ? "ArmL" : "ArmR";
            Geo sleeve = new Geo(), arm = new Geo(), claw = new Geo();
            float[][] path = { new float[] { 0f, 0f, 0f }, new float[] { 0.03f * sd, -0.1f, 0.2f }, new float[] { 0.05f * sd, -0.13f, 0.45f }, new float[] { 0.06f * sd, -0.12f, 0.66f } };
            arm.Merge(Tube(path, new float[] { 0.04f, 0.03f, 0.024f, 0.02f }, 6, 10));
            // the sleeve covers the upper arm and hangs down in tatters
            sleeve.Merge(Tube(new float[][] { new float[] { 0f, 0.01f, -0.01f }, new float[] { 0.03f * sd, -0.1f, 0.2f }, new float[] { 0.045f * sd, -0.125f, 0.36f } },
                new float[] { 0.075f, 0.07f, 0.065f }, 5, 10, false, false).Double());
            for (int k = 0; k < 4; k++)
            {
                float z0 = 0.1f + k * 0.08f, x0 = (0.02f + k * 0.008f) * sd;
                float len = 0.15f + 0.12f * (float)rnd.NextDouble();
                sleeve.Merge(Tube(new float[][] { new float[] { x0, -0.12f - k * 0.008f, z0 }, new float[] { x0, -0.12f - len * 0.6f, z0 - 0.02f }, new float[] { x0 + 0.01f * sd, -0.12f - len, z0 - 0.03f } },
                    new float[] { 0.022f, 0.016f, 0.004f }, 4, 5));
            }
            // the hand at the end, fingers pointing at you, long dark nails
            Geo hand = Hand(sd, 0.13f).RotX(-75f).RotY(-10f * sd).Move(0.06f * sd, -0.12f, 0.7f);
            arm.Merge(hand);
            for (int f = 0; f < 4; f++)
            {
                float x = 0.06f * sd + (f - 1.5f) * 0.022f;
                claw.Merge(Cone(0.005f, 0.045f, 5).RotX(85f).Move(x, -0.115f, 0.86f + (f == 1 || f == 2 ? 0.02f : 0f)));
            }
            p[side] = sleeve;
            p[side + "_Skin"] = arm;
            p[side + "_Claw"] = claw;
            if (bloody)
            {
                Geo bh = new Geo();
                bh.Merge(Ellipsoid(0.03f, 0.012f, 0.05f, 10, 8).Move(0.06f * sd, -0.1f, 0.7f));
                bh.Merge(Tube(new float[][] { new float[] { 0.055f * sd, -0.12f, 0.6f }, new float[] { 0.055f * sd, -0.2f, 0.6f }, new float[] { 0.055f * sd, -0.26f, 0.59f } },
                    new float[] { 0.006f, 0.005f, 0.002f }, 4, 5));
                p[side + "_Blood"] = bh;
            }
        }

        p["Robe"] = robe; p["Hood"] = hood; p["Skin"] = skin; p["Socket"] = socket; p["Eye"] = eye;
        p["Mouth"] = mouth; p["Teeth"] = teeth; p["Hair"] = hair; p["Blood"] = blood;
        return p;
    }

    // ---------------------------------------------------------------- GHOST 3: tall shadow stalker
    public class Parts : Dictionary<string, Geo> { }

    static Geo Hand(float side, float fingerLen)
    {
        Geo h = new Geo();
        h.Merge(Ellipsoid(0.035f, 0.05f, 0.012f, 10, 8));
        for (int f = 0; f < 4; f++)
        {
            float x = (f - 1.5f) * 0.022f;
            float len = fingerLen * (f == 1 || f == 2 ? 1.1f : (f == 0 ? 0.9f : 0.8f));
            h.Merge(Tube(new float[][] { new float[] { x, -0.04f, 0 }, new float[] { x * 1.1f, -0.04f - len * 0.5f, 0.015f }, new float[] { x * 1.2f, -0.04f - len, 0.05f } },
                new float[] { 0.008f, 0.006f, 0.0025f }, 5, 5));
        }
        h.Merge(Tube(new float[][] { new float[] { side * 0.03f, -0.01f, 0 }, new float[] { side * 0.06f, -0.06f, 0.02f }, new float[] { side * 0.065f, -0.1f, 0.05f } },
            new float[] { 0.009f, 0.007f, 0.003f }, 5, 5));
        return h;
    }

    public static Parts Stalker()
    {
        Parts p = new Parts();
        // torso, neck and head, hunched forward
        Geo body = new Geo();
        body.Merge(Tube(new float[][] { new float[] { 0, 0.95f, -0.05f }, new float[] { 0, 1.35f, 0 }, new float[] { 0, 1.7f, 0.08f } }, new float[] { 0.17f, 0.2f, 0.11f }, 6, 12, true, false).Move(0, 0, 0));
        body.Merge(Tube(new float[][] { new float[] { 0, 1.65f, 0.08f }, new float[] { 0, 1.85f, 0.2f } }, new float[] { 0.075f, 0.05f }, 6, 10, false, false));
        Geo head = Ellipsoid(0.1f, 0.17f, 0.12f, 20, 14, (float th, float t, ref float y, ref float r) => { r *= 1f - 0.18f * Smooth01(0.6f, 1f, t); });
        head.RotX(-22f).Move(0, 2.0f, 0.3f);
        body.Merge(head);
        // the lower body trails away into long rags of black smoke
        Warp w = (float th, float t, ref float y, ref float r) =>
        {
            float tat = (float)Math.Pow(LoopNoise(th, 14, 4), 1.8f);
            y -= 0.5f * tat * Smooth01(0.4f, 1f, t);
            r *= 1f + 0.18f * (LoopNoise(th, 9, 6) - 0.5f) * Smooth01(0f, 1f, t);
        };
        body.Merge(Revolve(SmoothProf(Prof(0.17f, 1.05f, 0.2f, 0.85f, 0.2f, 0.55f, 0.22f, 0.25f, 0.25f, 0.0f), 4), 32, w).Double());
        p["Body"] = body;
        // arms that hang almost to the floor, with long thin fingers
        for (int s = -1; s <= 1; s += 2)
        {
            Geo arm = new Geo();
            arm.Merge(Tube(new float[][] { new float[] { 0, 0, 0 }, new float[] { s * 0.05f, -0.42f, 0.05f }, new float[] { s * 0.03f, -0.9f, 0.1f }, new float[] { s * 0.02f, -1.25f, 0.2f } },
                new float[] { 0.055f, 0.04f, 0.028f, 0.022f }, 6, 8, true, false));
            arm.Merge(Hand(s, 0.32f).RotX(-8f).Move(s * 0.02f, -1.27f, 0.2f));
            p[s < 0 ? "ArmL" : "ArmR"] = arm;
        }
        return p;
    }

    // ---------------------------------------------------------------- GHOST 4: porcelain doll girl
    public static Parts Doll()
    {
        Parts p = new Parts();
        Geo head = Ellipsoid(0.11f, 0.125f, 0.115f, 28, 20, (float th, float t, ref float y, ref float r) =>
        {
            float eyeL = G(th - 0.42f, 0.2f) * G(t - 0.5f, 0.11f), eyeR = G(th + 0.42f, 0.2f) * G(t - 0.5f, 0.11f);
            r -= 0.04f * (eyeL + eyeR);                                                  // empty eye holes
            r -= 0.012f * G(th, 0.1f) * G(t - 0.6f, 0.06f);                              // small nose
            r *= 1f - 0.08f * Smooth01(0.7f, 1f, t);                                     // chin
        });
        p["Head"] = head;
        Geo dress = Revolve(SmoothProf(Prof(0.0f, 0.92f, 0.07f, 0.9f, 0.09f, 0.82f, 0.075f, 0.74f, 0.15f, 0.6f, 0.24f, 0.35f, 0.31f, 0.12f), 4), 40,
            (float th, float t, ref float y, ref float r) =>
            {
                float tat = (float)Math.Pow(LoopNoise(th, 19, 3), 1.6f);
                float k = Smooth01(0.6f, 1f, t);
                y += -0.1f * tat * k;
                r *= 1f + 0.12f * k * (float)Math.Cos(8 * th);
            }).Double();
        p["Dress"] = dress;
        Geo limbs = new Geo();
        for (int s = -1; s <= 1; s += 2)
        {
            limbs.Merge(Tube(new float[][] { new float[] { s * 0.08f, 0.88f, 0 }, new float[] { s * 0.13f, 0.7f, 0.02f }, new float[] { s * 0.14f, 0.52f, 0.1f } }, new float[] { 0.022f, 0.017f, 0.012f }, 5, 8));
            limbs.Merge(Tube(new float[][] { new float[] { s * 0.06f, 0.35f, 0 }, new float[] { s * 0.06f, 0.2f, 0 }, new float[] { s * 0.06f, 0.05f, 0.03f } }, new float[] { 0.02f, 0.015f, 0.012f }, 5, 8));
        }
        p["Limbs"] = limbs;
        // long black hair
        Geo hair = new Geo();
        for (int i = 0; i < 36; i++)
        {
            float a = i / 36f * 2 * PI;
            float rr = 0.105f;
            float x = (float)Math.Sin(a) * rr, z = (float)Math.Cos(a) * rr;
            float len = 0.35f + Hash(i, 1, 5) * 0.35f;
            float drift = (Hash(i, 2, 5) - 0.5f) * 0.1f;
            hair.Merge(Tube(new float[][] { new float[] { x, 0.1f, z * 0.9f - 0.02f }, new float[] { x * 1.25f + drift, 0f, z * 1.1f - 0.03f }, new float[] { x * 1.35f + drift * 2, -len * 0.5f, z * 1.15f - 0.06f }, new float[] { x * 1.4f + drift * 3, -len, z * 1.1f - 0.05f } },
                new float[] { 0.007f, 0.006f, 0.005f, 0.0015f }, 4, 3, false, true));
        }
        p["Hair"] = hair;
        return p;
    }

    // ---------------------------------------------------------------- chandelier
    public static Parts Chandelier()
    {
        Parts p = new Parts();
        Geo iron = new Geo(), crystal = new Geo(), wax = new Geo(), flame = new Geo();
        // ceiling plate and chain
        iron.Merge(Revolve(Prof(0f, 0.02f, 0.17f, 0.02f, 0.17f, 0f, 0.1f, -0.03f, 0.05f, -0.05f, 0.04f, -0.06f), 24, null, 1f));
        for (int i = 0; i < 5; i++)
        {
            Geo l = Torus(0.028f, 0.007f, 14, 6).Scale(0.7f, 1f, 1.5f);
            l.RotX(90f).Move(0, 0, 0);
            if (i % 2 == 1) l.RotY(90f);
            iron.Merge(l.Move(0, -0.1f - i * 0.065f, 0));
        }
        // central baluster
        iron.Merge(Revolve(SmoothProf(Prof(0.03f, -0.4f, 0.06f, -0.44f, 0.1f, -0.5f, 0.12f, -0.56f, 0.075f, -0.62f, 0.04f, -0.66f, 0.07f, -0.7f, 0.04f, -0.75f, 0f, -0.8f), 3), 24).Double());
        iron.Merge(Revolve(Prof(0.035f, -0.4f, 0.05f, -0.38f, 0.05f, -0.34f), 12));
        // lower ring that holds the crystals
        iron.Merge(Torus(0.33f, 0.012f, 36, 6).Move(0, -0.62f, 0));
        int arms = 6;
        for (int k = 0; k < arms; k++)
        {
            float ang = k * 360f / arms;
            // each arm swings out and curls up to a candle cup
            Geo arm = Tube(new float[][] { new float[] { 0.09f, -0.54f, 0 }, new float[] { 0.2f, -0.6f, 0 }, new float[] { 0.34f, -0.55f, 0 }, new float[] { 0.43f, -0.42f, 0 }, new float[] { 0.45f, -0.34f, 0 } },
                new float[] { 0.014f, 0.012f, 0.011f, 0.01f, 0.009f }, 5, 6);
            arm.RotY(ang);
            iron.Merge(arm);
            Geo cup = Revolve(SmoothProf(Prof(0.01f, -0.36f, 0.04f, -0.33f, 0.062f, -0.3f, 0.03f, -0.32f, 0.012f, -0.33f), 3), 14).Double();
            float cx = 0.45f, cz = 0;
            cup.Move(cx, 0, cz).RotY(ang);
            iron.Merge(cup);
            bool broken = (k == 2);
            float h = broken ? 0.05f : 0.13f;
            Geo candle = Revolve(Prof(0.0f, -0.29f + h, 0.019f, -0.29f + h, 0.021f, -0.29f + h * 0.7f, 0.02f, -0.3f), 10, (float th, float t, ref float y, ref float r) => { r *= 1f + 0.05f * (float)Math.Cos(3 * th); }, 1f, true);
            candle.Move(cx, 0, cz).RotY(ang);
            wax.Merge(candle);
            // melted wax dripping down the side
            Geo drip = Tube(new float[][] { new float[] { 0.02f, -0.29f + h, 0 }, new float[] { 0.023f, -0.29f + h * 0.4f, 0 }, new float[] { 0.022f, -0.29f + h * 0.2f, 0 } }, new float[] { 0.004f, 0.006f, 0.004f }, 3, 4);
            drip.Move(cx, 0, cz).RotY(ang);
            wax.Merge(drip);
            if (k != 1 && k != 4)   // two candles are dead
            {
                Geo fl = Ellipsoid(0.011f, 0.032f, 0.011f, 8, 8, (float th, float t, ref float y, ref float r) => { if (t > 0.5f) r *= 1f - 0.5f * (t - 0.5f) * 2f; });
                fl.Move(cx, -0.29f + h + 0.035f, cz).RotY(ang);
                flame.Merge(fl);
            }
            // crystal strings
            for (int c = 0; c < 3; c++)
            {
                float a2 = (ang + 20f + c * 14f) * PI / 180f;
                Geo dr = Ellipsoid(0.012f, 0.034f, 0.012f, 8, 8).Move((float)Math.Sin(a2) * 0.33f, -0.665f, (float)Math.Cos(a2) * 0.33f);
                crystal.Merge(dr);
                Geo dr2 = Ellipsoid(0.008f, 0.02f, 0.008f, 8, 6).Move((float)Math.Sin(a2) * 0.33f, -0.715f, (float)Math.Cos(a2) * 0.33f);
                crystal.Merge(dr2);
            }
            crystal.Merge(Ellipsoid(0.014f, 0.035f, 0.014f, 8, 8).Move(0.45f * (float)Math.Cos(ang * PI / 180f), -0.4f, -0.45f * (float)Math.Sin(ang * PI / 180f)));
        }
        crystal.Merge(Ellipsoid(0.03f, 0.06f, 0.03f, 12, 10).Move(0, -0.82f, 0));
        p["Iron"] = iron; p["Crystal"] = crystal; p["Wax"] = wax; p["Flame"] = flame;
        return p;
    }

    // ---------------------------------------------------------------- cute cat
    // A small, round, friendly ginger cat with white socks, big shiny eyes, a pink nose and a red collar with a bell.
    // It faces -X (head at -X, tail at +X), feet on y = 0.
    // Parts are built around their own pivots so the game can move them:
    //   body parts            -> model space
    //   head parts  ("Head*") -> around the neck pivot  CatHeadPivot
    //   leg parts   ("Leg", "Paw") -> around the hip pivot (one mesh, used four times, see CatLegPivots)
    //   tail                  -> around its root        CatTailRoot
    static Geo Cone(float r, float h, int seg) { return Revolve(Prof(r, 0f, 0f, h), seg); }

    public static readonly float[] CatHeadPivot = { -0.17f, 0.29f, 0f };
    public static readonly float[] CatTailRoot = { 0.19f, 0.24f, 0f };
    public static readonly float[][] CatLegPivots = {
        new float[] { -0.095f, 0.155f, -0.06f }, new float[] { -0.095f, 0.155f, 0.06f },     // front left, front right
        new float[] { 0.115f, 0.155f, -0.064f }, new float[] { 0.115f, 0.155f, 0.064f } };   // back left, back right

    public static Parts Cat()
    {
        Parts p = new Parts();
        Geo fur = new Geo(), cream = new Geo(), collar = new Geo(), bell = new Geo();
        Geo head = new Geo(), headCream = new Geo(), pink = new Geo(), iris = new Geo(), pupil = new Geo(), shine = new Geo(), mouth = new Geo(), whisk = new Geo();
        Geo leg = new Geo(), paw = new Geo(), tail = new Geo(), tailTip = new Geo();

        // ----- soft round body (short and a little chubby) -----
        fur.Merge(Ellipsoid(0.165f, 0.11f, 0.105f, 20, 14).Move(0.015f, 0.205f, 0));
        fur.Merge(Ellipsoid(0.11f, 0.12f, 0.1f, 18, 12).Move(-0.085f, 0.22f, 0));          // chest
        fur.Merge(Ellipsoid(0.115f, 0.115f, 0.108f, 18, 12).Move(0.11f, 0.21f, 0));        // bottom
        fur.Merge(Ellipsoid(0.072f, 0.08f, 0.07f, 14, 10).Move(-0.14f, 0.27f, 0));         // neck
        cream.Merge(Ellipsoid(0.068f, 0.088f, 0.07f, 14, 10).Move(-0.15f, 0.215f, 0));     // white bib on the chest
        cream.Merge(Ellipsoid(0.13f, 0.05f, 0.078f, 16, 8).Move(0.01f, 0.125f, 0));        // white tummy

        // red collar with a little golden bell (the tag reads ELI)
        collar.Merge(Torus(0.076f, 0.012f, 26, 8).Scale(1f, 1f, 0.95f).RotZ(37f).Move(-0.155f, 0.285f, 0));
        bell.Merge(Ellipsoid(0.021f, 0.021f, 0.021f, 12, 8).Move(-0.213f, 0.226f, 0));
        bell.Merge(Torus(0.008f, 0.003f, 10, 6).RotX(90f).Move(-0.211f, 0.25f, 0));

        // ----- big round head (cute proportions: big head, big eyes) -----
        // all head parts are around the neck pivot so it can turn and tilt
        head.Merge(Ellipsoid(0.125f, 0.11f, 0.132f, 22, 16).Move(-0.06f, 0.065f, 0));
        head.Merge(Ellipsoid(0.055f, 0.052f, 0.06f, 12, 8).Move(-0.04f, 0.03f, -0.085f));   // fluffy cheeks
        head.Merge(Ellipsoid(0.055f, 0.052f, 0.06f, 12, 8).Move(-0.04f, 0.03f, 0.085f));
        // white muzzle and chin
        for (int sd = -1; sd <= 1; sd += 2)
            headCream.Merge(Ellipsoid(0.037f, 0.032f, 0.039f, 12, 8).Move(-0.166f, 0.022f, 0.03f * sd));
        headCream.Merge(Ellipsoid(0.032f, 0.024f, 0.038f, 12, 8).Move(-0.157f, -0.008f, 0));
        // tiny pink nose
        pink.Merge(Ellipsoid(0.012f, 0.01f, 0.017f, 10, 6).Move(-0.199f, 0.046f, 0));

        // a little ":3" smile
        for (int sd = -1; sd <= 1; sd += 2)
            mouth.Merge(Tube(new float[][] {
                new float[] { -0.199f, 0.034f, 0f }, new float[] { -0.203f, 0.014f, 0.009f * sd },
                new float[] { -0.2f, 0.009f, 0.022f * sd }, new float[] { -0.193f, 0.016f, 0.033f * sd } },
                new float[] { 0.003f, 0.003f, 0.003f, 0.0022f }, 4, 5));

        for (int sd = -1; sd <= 1; sd += 2)
        {
            float ez = 0.056f * sd;
            // big round eyes: green iris, huge dark pupil, two sparkles
            iris.Merge(Ellipsoid(0.021f, 0.035f, 0.031f, 14, 10).RotY(18f * sd).Move(-0.152f, 0.086f, ez));
            pupil.Merge(Ellipsoid(0.017f, 0.031f, 0.027f, 14, 10).RotY(18f * sd).Move(-0.159f, 0.085f, ez * 0.98f));
            shine.Merge(Ellipsoid(0.007f, 0.0095f, 0.0095f, 8, 6).Move(-0.172f, 0.099f, ez * 0.88f));
            shine.Merge(Ellipsoid(0.0045f, 0.0045f, 0.0045f, 6, 4).Move(-0.173f, 0.072f, ez * 1.05f));

            // tall, perky ears with pink insides
            head.Merge(Cone(0.05f, 0.09f, 10).Scale(0.5f, 1f, 1f).RotX(16f * sd).Move(-0.04f, 0.145f, 0.068f * sd));
            pink.Merge(Cone(0.034f, 0.066f, 10).Scale(0.3f, 1f, 1f).RotX(16f * sd).Move(-0.059f, 0.148f, 0.069f * sd));

            // rosy cheeks
            pink.Merge(Ellipsoid(0.006f, 0.013f, 0.022f, 8, 6).RotY(60f * sd).Move(-0.135f, 0.045f, 0.098f * sd));

            // whiskers, curving gently
            for (int w = -1; w <= 1; w++)
                whisk.Merge(Tube(new float[][] {
                    new float[] { -0.178f, 0.027f + w * 0.006f, 0.038f * sd },
                    new float[] { -0.188f, 0.032f + w * 0.018f, 0.13f * sd },
                    new float[] { -0.168f, 0.024f + w * 0.03f, 0.2f * sd } },
                    new float[] { 0.0016f, 0.0012f, 0.0006f }, 3, 3));
        }

        // ----- one leg with a white sock (top of the leg is the hip pivot) -----
        leg.Merge(Tube(new float[][] { new float[] { 0f, 0.03f, 0f }, new float[] { 0.003f, -0.05f, 0f }, new float[] { -0.003f, -0.11f, 0f } },
            new float[] { 0.046f, 0.037f, 0.032f }, 4, 10));
        paw.Merge(Tube(new float[][] { new float[] { -0.003f, -0.095f, 0f }, new float[] { -0.005f, -0.128f, 0f } },
            new float[] { 0.033f, 0.034f }, 3, 10, false, false));
        paw.Merge(Ellipsoid(0.044f, 0.026f, 0.038f, 12, 8).Move(-0.013f, -0.13f, 0f));

        // ----- fluffy tail curling up like a question mark (around its root) -----
        float[][] tc = new float[][] {
            new float[] { 0f, 0f, 0f }, new float[] { 0.07f, 0.05f, 0f }, new float[] { 0.11f, 0.15f, 0.01f },
            new float[] { 0.1f, 0.27f, 0f }, new float[] { 0.05f, 0.33f, -0.01f }, new float[] { 0.015f, 0.31f, -0.01f } };
        tail.Merge(Tube(tc, new float[] { 0.034f, 0.036f, 0.034f, 0.032f, 0.03f, 0.024f }, 6, 12, true, false));
        tailTip.Merge(Ellipsoid(0.026f, 0.026f, 0.026f, 10, 8).Move(0.015f, 0.31f, -0.01f));   // white tip

        p["Fur"] = fur; p["Cream"] = cream; p["Collar"] = collar; p["Bell"] = bell;
        p["Head"] = head; p["HeadCream"] = headCream; p["Pink"] = pink; p["Iris"] = iris; p["Pupil"] = pupil; p["Shine"] = shine;
        p["Mouth"] = mouth; p["Whisker"] = whisk; p["Leg"] = leg; p["Paw"] = paw; p["Tail"] = tail; p["TailTip"] = tailTip;
        return p;
    }

    // ---------------------------------------------------------------- a kid (about 11 years old, 1.47 m)
    // A jointed body so KidAnim can move it like a real person. Faces +Z, feet on y = 0.
    //   hips    (KidHips, in kid space)        : Pelvis
    //   torso   (KidTorso, from the hips)      : Torso, Trim, Neck, BackText
    //   head    (KidHead, from the torso)      : Head, Hair, Eyes, Shine, Mouth
    //   upper arm (KidShoulder, from the torso, x mirrored) : Sleeve, Cuff, UpperArm
    //   forearm (KidElbow, from the upper arm) : Forearm (with the hand)
    //   thigh   (KidThigh, from the hips, x mirrored)       : ShortsLeg, Thigh
    //   shin    (KidKnee, from the thigh)      : Shin, Sock
    //   foot    (KidAnkle, from the shin)      : Shoe, Sole
    // hair: 0 short, 1 messy, 2 curly, 3 cap, 4 ponytail, 5 swept fringe (Bassel)
    public static readonly float[] KidHips = { 0f, 0.765f, 0f };
    public static readonly float[] KidTorso = { 0f, 0.06f, 0f };
    public static readonly float[] KidHead = { 0f, 0.41f, 0.01f };
    public static readonly float[] KidShoulder = { 0.165f, 0.3f, 0f };
    public static readonly float[] KidElbow = { 0f, -0.255f, 0f };
    public static readonly float[] KidThigh = { 0.075f, -0.02f, 0f };
    public static readonly float[] KidKnee = { 0f, -0.345f, 0f };
    public static readonly float[] KidAnkle = { 0f, -0.32f, 0f };

    // the torso shape (radius across, by height above the torso pivot); front-to-back it is 72% of that
    static readonly float[] torsoProf = { 0.125f, 0f, 0.12f, 0.08f, 0.135f, 0.18f, 0.15f, 0.25f, 0.16f, 0.3f, 0.13f, 0.345f, 0.06f, 0.37f };
    const float TorsoDepth = 0.72f;
    public static float KidTorsoRadius(float y)
    {
        for (int i = 2; i < torsoProf.Length; i += 2)
            if (y <= torsoProf[i + 1])
            {
                float u = (y - torsoProf[i - 1]) / (torsoProf[i + 1] - torsoProf[i - 1]);
                return torsoProf[i - 2] + (torsoProf[i] - torsoProf[i - 2]) * Math.Max(0f, Math.Min(1f, u));
            }
        return torsoProf[torsoProf.Length - 2];
    }

    public static Parts Kid(int hair, int seed, bool freckles = false, string backName = null, string backNumber = null)
    {
        Parts p = new Parts();
        Random rnd = new Random(seed);

        // ----- hips and torso -----
        Geo pelvis = new Geo();
        pelvis.Merge(Ellipsoid(0.132f, 0.1f, 0.098f, 20, 12).Move(0f, 0.02f, 0f));
        Geo torso = Revolve(SmoothProf(Prof(torsoProf), 3), 28, null, TorsoDepth, false);
        Geo trim = new Geo(), neck = new Geo();
        trim.Merge(Torus(0.062f, 0.011f, 20, 6).Scale(1f, 1f, 0.9f).Move(0f, 0.352f, 0.004f));       // the collar
        neck.Merge(Tube(new float[][] { new float[] { 0f, 0.33f, 0.004f }, new float[] { 0f, 0.43f, 0.012f } }, new float[] { 0.046f, 0.043f }, 2, 12));

        // name and number on the back, raised a hair above the shirt
        Geo text = new Geo();
        if (backName != null) text.Merge(BackText(backName, 0.285f, 0.036f, 0.0065f));
        if (backNumber != null) text.Merge(BackText(backNumber, 0.165f, 0.15f, 0.022f));

        // ----- head: kept simple and friendly - dark oval eyes with a sparkle, brows, a small nose, a smile -----
        Geo head = new Geo(), hairG = new Geo(), eyes = new Geo(), shine = new Geo(), mouth = new Geo();
        head.Merge(Ellipsoid(0.095f, 0.113f, 0.1f, 24, 18).Move(0f, 0.118f, 0f));                    // head
        head.Merge(Ellipsoid(0.072f, 0.05f, 0.07f, 18, 12).Move(0f, 0.05f, 0.02f));                   // jaw and chin
        for (int sd = -1; sd <= 1; sd += 2)
        {
            head.Merge(Ellipsoid(0.011f, 0.024f, 0.016f, 10, 8).Move(0.093f * sd, 0.105f, -0.004f));  // ears
            eyes.Merge(Ellipsoid(0.0105f, 0.0145f, 0.006f, 12, 10).Move(0.034f * sd, 0.112f, 0.098f));
            shine.Merge(Ellipsoid(0.0032f, 0.0032f, 0.002f, 6, 4).Move(0.031f * sd, 0.117f, 0.1035f));
            hairG.Merge(Tube(new float[][] { new float[] { 0.02f * sd, 0.137f, 0.098f }, new float[] { 0.035f * sd, 0.14f, 0.099f }, new float[] { 0.05f * sd, 0.136f, 0.093f } },
                new float[] { 0.0045f, 0.0048f, 0.004f }, 3, 5));                                       // eyebrows (hair coloured)
        }
        head.Merge(Ellipsoid(0.011f, 0.013f, 0.012f, 10, 8).Move(0f, 0.088f, 0.103f));              // small nose
        mouth.Merge(Tube(new float[][] { new float[] { -0.02f, 0.062f, 0.094f }, new float[] { 0f, 0.056f, 0.1f }, new float[] { 0.02f, 0.062f, 0.094f } },
            new float[] { 0.0035f, 0.0038f, 0.0035f }, 4, 5));                                          // a little smile

        // ----- hair -----
        switch (hair)
        {
            case 1:   // short and a bit messy: a few soft tufts on top
                hairG.Merge(Ellipsoid(0.1f, 0.088f, 0.107f, 20, 12).Move(0f, 0.152f, -0.012f));
                for (int k = 0; k < 6; k++)
                {
                    float x = -0.05f + k * 0.02f;
                    hairG.Merge(Ellipsoid(0.026f, 0.03f, 0.03f, 10, 8).Move(x, 0.225f + 0.01f * (k % 2), 0.02f - Math.Abs(x) * 0.3f));
                }
                break;
            case 2:   // curly, one rounded mass
                hairG.Merge(Ellipsoid(0.108f, 0.095f, 0.112f, 20, 12).Move(0f, 0.16f, -0.014f));
                for (int k = 0; k < 14; k++)
                {
                    double a2 = k / 14.0 * Math.PI * 2;
                    hairG.Merge(Ellipsoid(0.035f, 0.035f, 0.035f, 10, 8).Move((float)Math.Sin(a2) * 0.085f, 0.205f, (float)Math.Cos(a2) * 0.085f - 0.02f));
                }
                break;
            case 3:   // baseball cap
                hairG.Merge(Ellipsoid(0.104f, 0.075f, 0.11f, 20, 10).Move(0f, 0.165f, 0.0f));
                hairG.Merge(Ellipsoid(0.086f, 0.007f, 0.075f, 16, 4).RotX(-6f).Move(0f, 0.15f, 0.118f));
                hairG.Merge(Ellipsoid(0.098f, 0.06f, 0.1f, 16, 8).Move(0f, 0.12f, -0.032f));
                break;
            case 4:   // ponytail
                hairG.Merge(Ellipsoid(0.102f, 0.092f, 0.11f, 20, 12).Move(0f, 0.148f, -0.014f));
                hairG.Merge(Tube(new float[][] { new float[] { 0f, 0.16f, -0.1f }, new float[] { 0f, 0.12f, -0.15f }, new float[] { 0f, 0.02f, -0.14f }, new float[] { 0f, -0.06f, -0.12f } },
                    new float[] { 0.026f, 0.03f, 0.022f, 0.008f }, 5, 8));
                break;
            case 5:   // thick hair with a smooth fringe swept to one side (Bassel)
                hairG.Merge(Ellipsoid(0.104f, 0.094f, 0.11f, 20, 12).Move(0f, 0.155f, -0.012f));
                hairG.Merge(Ellipsoid(0.085f, 0.03f, 0.06f, 16, 8).RotZ(-14f).Move(0.012f, 0.205f, 0.05f));
                break;
            default:  // short crop
                hairG.Merge(Ellipsoid(0.1f, 0.088f, 0.107f, 20, 12).Move(0f, 0.152f, -0.012f));
                break;
        }

        // ----- upper arm and forearm with the hand -----
        Geo sleeve = new Geo(), cuff = new Geo(), upper = new Geo(), fore = new Geo();
        sleeve.Merge(Tube(new float[][] { new float[] { 0f, 0.03f, 0f }, new float[] { 0.006f, -0.06f, 0f }, new float[] { 0.01f, -0.13f, 0f } }, new float[] { 0.058f, 0.055f, 0.05f }, 4, 12));
        cuff.Merge(Torus(0.049f, 0.006f, 16, 5).Move(0.01f, -0.128f, 0f));
        upper.Merge(Tube(new float[][] { new float[] { 0.006f, -0.06f, 0f }, new float[] { 0.004f, -0.17f, 0.004f }, new float[] { 0f, -0.25f, 0f } }, new float[] { 0.038f, 0.035f, 0.03f }, 4, 10));
        upper.Merge(Ellipsoid(0.031f, 0.031f, 0.031f, 10, 8).Move(0f, -0.255f, 0f));                // elbow
        fore.Merge(Tube(new float[][] { new float[] { 0f, 0f, 0f }, new float[] { 0f, -0.05f, 0.006f }, new float[] { 0f, -0.21f, 0.004f } }, new float[] { 0.031f, 0.033f, 0.023f }, 4, 10));
        fore.Merge(Ellipsoid(0.02f, 0.05f, 0.033f, 12, 8).Move(-0.002f, -0.262f, 0.006f));            // simple hand
        fore.Merge(Ellipsoid(0.009f, 0.02f, 0.009f, 8, 6).RotX(-25f).Move(-0.004f, -0.255f, 0.036f));  // thumb

        // ----- thigh, shin, foot -----
        Geo shortsLeg = new Geo(), thigh = new Geo(), shin = new Geo(), sock = new Geo(), shoe = new Geo(), sole = new Geo();
        shortsLeg.Merge(Tube(new float[][] { new float[] { 0f, 0.04f, 0f }, new float[] { 0.004f, -0.1f, 0.004f }, new float[] { 0.008f, -0.2f, 0.006f } }, new float[] { 0.078f, 0.074f, 0.07f }, 4, 14));
        thigh.Merge(Tube(new float[][] { new float[] { 0.005f, -0.14f, 0.006f }, new float[] { 0.004f, -0.25f, 0.008f }, new float[] { 0f, -0.34f, 0.006f } }, new float[] { 0.056f, 0.05f, 0.043f }, 4, 12));
        thigh.Merge(Ellipsoid(0.043f, 0.042f, 0.046f, 10, 8).Move(0f, -0.345f, 0.01f));               // knee
        shin.Merge(Tube(new float[][] { new float[] { 0f, 0f, 0.008f }, new float[] { 0f, -0.08f, -0.008f }, new float[] { 0f, -0.2f, -0.002f }, new float[] { 0f, -0.3f, 0f } },
            new float[] { 0.043f, 0.047f, 0.036f, 0.029f }, 5, 12));
        sock.Merge(Tube(new float[][] { new float[] { 0f, -0.15f, -0.002f }, new float[] { 0f, -0.25f, 0f }, new float[] { 0f, -0.33f, 0f } }, new float[] { 0.042f, 0.036f, 0.033f }, 4, 12));
        shoe.Merge(Ellipsoid(0.044f, 0.04f, 0.102f, 14, 10).Move(0f, -0.035f, 0.045f));
        shoe.Merge(Ellipsoid(0.04f, 0.045f, 0.045f, 12, 8).Move(0f, -0.02f, -0.01f));                 // heel
        sole.Merge(Ellipsoid(0.048f, 0.012f, 0.108f, 14, 4).Move(0f, -0.068f, 0.045f));

        p["Pelvis"] = pelvis; p["Torso"] = torso; p["Trim"] = trim; p["Neck"] = neck; p["BackText"] = text;
        p["Head"] = head; p["Hair"] = hairG; p["Eyes"] = eyes; p["Shine"] = shine; p["Mouth"] = mouth;
        p["Sleeve"] = sleeve; p["Cuff"] = cuff; p["UpperArm"] = upper; p["Forearm"] = fore;
        p["ShortsLeg"] = shortsLeg; p["Thigh"] = thigh; p["Shin"] = shin; p["Sock"] = sock; p["Shoe"] = shoe; p["Sole"] = sole;
        return p;
    }

    // ----- block letters for a shirt back: each glyph is a few strokes in a 0.6 x 1 box -----
    static float[][] Glyph(char c)
    {
        switch (c)
        {
            case '7': return new float[][] { new float[] { 0, 1, 0.6f, 1 }, new float[] { 0.6f, 1, 0.18f, 0 } };
            case 'R': return new float[][] { new float[] { 0, 0, 0, 1 }, new float[] { 0, 1, 0.38f, 1 }, new float[] { 0.38f, 1, 0.55f, 0.88f }, new float[] { 0.55f, 0.88f, 0.55f, 0.62f },
                                             new float[] { 0.55f, 0.62f, 0.38f, 0.5f }, new float[] { 0.38f, 0.5f, 0, 0.5f }, new float[] { 0.25f, 0.5f, 0.58f, 0 } };
            case 'O': return new float[][] { new float[] { 0.15f, 0, 0.45f, 0 }, new float[] { 0.45f, 0, 0.6f, 0.2f }, new float[] { 0.6f, 0.2f, 0.6f, 0.8f }, new float[] { 0.6f, 0.8f, 0.45f, 1 },
                                             new float[] { 0.45f, 1, 0.15f, 1 }, new float[] { 0.15f, 1, 0, 0.8f }, new float[] { 0, 0.8f, 0, 0.2f }, new float[] { 0, 0.2f, 0.15f, 0 } };
            case 'N': return new float[][] { new float[] { 0, 0, 0, 1 }, new float[] { 0, 1, 0.58f, 0 }, new float[] { 0.58f, 0, 0.58f, 1 } };
            case 'A': return new float[][] { new float[] { 0, 0, 0.3f, 1 }, new float[] { 0.3f, 1, 0.6f, 0 }, new float[] { 0.12f, 0.38f, 0.48f, 0.38f } };
            case 'L': return new float[][] { new float[] { 0, 1, 0, 0 }, new float[] { 0, 0, 0.5f, 0 } };
            case 'D': return new float[][] { new float[] { 0, 0, 0, 1 }, new float[] { 0, 1, 0.32f, 1 }, new float[] { 0.32f, 1, 0.58f, 0.75f }, new float[] { 0.58f, 0.75f, 0.58f, 0.25f },
                                             new float[] { 0.58f, 0.25f, 0.32f, 0 }, new float[] { 0.32f, 0, 0, 0 } };
            case '1': return new float[][] { new float[] { 0.15f, 0.8f, 0.35f, 1 }, new float[] { 0.35f, 1, 0.35f, 0 } };
            case '0': return Glyph('O');
            default: return new float[0][];
        }
    }

    // text laid onto the curved back of the torso (centred, reading left to right for someone standing behind)
    public static Geo BackText(string s, float yCenter, float h, float stroke)
    {
        Geo g = new Geo();
        float gw = 0.6f * h, gap = 0.22f * h;
        float total = s.Length * gw + (s.Length - 1) * gap;
        float x0 = -total / 2f;
        for (int i = 0; i < s.Length; i++)
        {
            float ox = x0 + i * (gw + gap);
            foreach (float[] st in Glyph(s[i]))
            {
                float ax = ox + st[0] * h, ay = yCenter - h / 2f + st[1] * h, bx = ox + st[2] * h, by = yCenter - h / 2f + st[3] * h;
                float dx = bx - ax, dy = by - ay, l = (float)Math.Sqrt(dx * dx + dy * dy);
                if (l < 0.0001f) continue;
                dx /= l; dy /= l;
                ax -= dx * stroke / 2f; ay -= dy * stroke / 2f; bx += dx * stroke / 2f; by += dy * stroke / 2f;    // square caps close the joints
                float nx = -dy * stroke / 2f, ny = dx * stroke / 2f;
                float[][] q = { new float[] { ax - nx, ay - ny }, new float[] { ax + nx, ay + ny }, new float[] { bx + nx, by + ny }, new float[] { bx - nx, by - ny } };
                int st0 = g.N;
                foreach (float[] c in q)
                {
                    float r = KidTorsoRadius(c[1]) + 0.0035f;
                    float z = -TorsoDepth * (float)Math.Sqrt(Math.Max(0f, r * r - c[0] * c[0]));
                    g.Add(c[0], c[1], z, 0, 0);
                }
                g.Tri(st0, st0 + 1, st0 + 2); g.Tri(st0, st0 + 2, st0 + 3);
                g.Tri(st0, st0 + 2, st0 + 1); g.Tri(st0, st0 + 3, st0 + 2);      // both sides, so it shows whatever the winding
            }
        }
        return g;
    }

    // ---------------------------------------------------------------- hanging cloth
    // A piece of cloth hanging from a line at y = 0: it falls down to y = -length, spans z from -w/2 to w/2
    // (w goes from widthTop to widthBottom) and ripples in x with soft folds that get deeper toward the hem.
    // Both sides are built, so it looks right from the front and from behind.
    public static Geo Cloth(float widthTop, float widthBottom, float length, float folds, float amp, int seed, float uvMeters)
    {
        Geo g = new Geo();
        const int nz = 18, ny = 16;
        Random rnd = new Random(seed);
        float ph1 = (float)(rnd.NextDouble() * 6.28), ph2 = (float)(rnd.NextDouble() * 6.28);
        float sag = (float)(rnd.NextDouble() - 0.5) * 0.06f;
        float[,,] P = new float[nz + 1, ny + 1, 3];
        for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nz; i++)
            {
                float fy = j / (float)ny, fz = i / (float)nz;
                float w = widthTop + (widthBottom - widthTop) * fy;
                float z = (fz - 0.5f) * w;
                float hem = 0.02f * (float)Math.Sin(fz * 9.4f + ph2) * fy;          // the hem is not quite straight
                float y = -length * fy + hem;
                float depth = 0.3f + 0.7f * fy;
                float x = amp * depth * (float)Math.Sin(fz * folds * 6.2832f + ph1)
                        + amp * 0.35f * depth * (float)Math.Sin(fz * folds * 2.3f * 6.2832f + ph2)
                        + sag * fy * fy;
                // pinched where the pegs hold it at the top
                x *= 0.25f + 0.75f * Math.Min(1f, fy * 6f);
                P[i, j, 0] = x; P[i, j, 1] = y; P[i, j, 2] = z;
            }
        for (int side = 0; side < 2; side++)
        {
            int start = g.N;
            float off = side == 0 ? 0f : -0.004f;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nz; i++)
                    g.Add(P[i, j, 0] + off, P[i, j, 1], P[i, j, 2], P[i, j, 2] / uvMeters, P[i, j, 1] / uvMeters);
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nz; i++)
                {
                    int a = start + j * (nz + 1) + i, b = a + 1, c = a + nz + 2, d = a + nz + 1;
                    if (side == 0) { g.Tri(a, b, c); g.Tri(a, c, d); }
                    else { g.Tri(a, c, b); g.Tri(a, d, c); }
                }
        }
        return g;
    }

    // ---------------------------------------------------------------- a real soccer ball
    // The classic ball: 12 black pentagons and 20 white hexagons (a truncated icosahedron) blown up into a sphere.
    // Each panel is slightly puffy and the stitched seams between panels sink in, like real leather.
    public static Parts SoccerBall(float radius)
    {
        // the 12 corners of an icosahedron
        float ph = (1f + (float)Math.Sqrt(5)) / 2f;
        float[][] ico = {
            new float[]{-1, ph, 0}, new float[]{1, ph, 0}, new float[]{-1, -ph, 0}, new float[]{1, -ph, 0},
            new float[]{0, -1, ph}, new float[]{0, 1, ph}, new float[]{0, -1, -ph}, new float[]{0, 1, -ph},
            new float[]{ph, 0, -1}, new float[]{ph, 0, 1}, new float[]{-ph, 0, -1}, new float[]{-ph, 0, 1} };
        int[][] faces = {
            new[]{0,11,5}, new[]{0,5,1}, new[]{0,1,7}, new[]{0,7,10}, new[]{0,10,11},
            new[]{1,5,9}, new[]{5,11,4}, new[]{11,10,2}, new[]{10,7,6}, new[]{7,1,8},
            new[]{3,9,4}, new[]{3,4,2}, new[]{3,2,6}, new[]{3,6,8}, new[]{3,8,9},
            new[]{4,9,5}, new[]{2,4,11}, new[]{6,2,10}, new[]{8,6,7}, new[]{9,8,1} };

        Func<int, int, float[]> cut = (a, b) => new float[] {     // the point a third of the way from corner a to corner b
            ico[a][0] + (ico[b][0] - ico[a][0]) / 3f, ico[a][1] + (ico[b][1] - ico[a][1]) / 3f, ico[a][2] + (ico[b][2] - ico[a][2]) / 3f };

        Geo white = new Geo(), black = new Geo();

        // hexagons: one per icosahedron face, corners in order around the face
        foreach (int[] f in faces)
        {
            float[][] poly = { cut(f[0], f[1]), cut(f[1], f[0]), cut(f[1], f[2]), cut(f[2], f[1]), cut(f[2], f[0]), cut(f[0], f[2]) };
            Panel(white, poly, radius);
        }
        // pentagons: one around each icosahedron corner, built from its 5 neighbours in turn
        for (int v = 0; v < 12; v++)
        {
            // its 5 neighbours (corners that share an edge with it), sorted by angle around it
            List<int> ring = new List<int>();
            foreach (int[] f in faces)
                for (int k = 0; k < 3; k++)
                    if (f[k] == v) { int nb = f[(k + 1) % 3]; if (!ring.Contains(nb)) ring.Add(nb); nb = f[(k + 2) % 3]; if (!ring.Contains(nb)) ring.Add(nb); }
            float[] c = ico[v];
            float[] t1 = Math.Abs(c[1]) < 0.9f * (float)Math.Sqrt(c[0] * c[0] + c[1] * c[1] + c[2] * c[2]) ? Cross(c, new float[] { 0, 1, 0 }) : Cross(c, new float[] { 1, 0, 0 });
            float[] t2 = Cross(c, t1);
            List<int> ordered = new List<int>(ring);
            ordered.Sort((x, y) =>
            {
                float[] dx = { ico[x][0] - c[0], ico[x][1] - c[1], ico[x][2] - c[2] }, dy = { ico[y][0] - c[0], ico[y][1] - c[1], ico[y][2] - c[2] };
                double ax = Math.Atan2(Dot(dx, t2), Dot(dx, t1)), ay = Math.Atan2(Dot(dy, t2), Dot(dy, t1));
                return ax.CompareTo(ay);
            });
            float[][] poly = new float[5][];
            for (int k = 0; k < 5; k++) poly[k] = cut(v, ordered[k]);
            Panel(black, poly, radius);
        }

        Parts p = new Parts();
        p["White"] = white; p["Black"] = black;
        return p;
    }

    // one puffy leather panel: rings from the centre out to the seam, pushed onto the sphere
    static void Panel(Geo g, float[][] poly, float radius)
    {
        int n = poly.Length;
        float cx = 0, cy = 0, cz = 0;
        foreach (float[] q in poly) { cx += q[0]; cy += q[1]; cz += q[2]; }
        cx /= n; cy /= n; cz /= n;

        // make the corners go round the right way (seen from outside)
        float[] e1 = { poly[0][0] - cx, poly[0][1] - cy, poly[0][2] - cz }, e2 = { poly[1][0] - cx, poly[1][1] - cy, poly[1][2] - cz };
        float nx = e1[1] * e2[2] - e1[2] * e2[1], ny = e1[2] * e2[0] - e1[0] * e2[2], nz = e1[0] * e2[1] - e1[1] * e2[0];
        if (nx * cx + ny * cy + nz * cz < 0) Array.Reverse(poly);

        float[] rings = { 0f, 0.3f, 0.55f, 0.72f, 0.84f, 0.92f, 0.965f, 0.99f, 1f };
        int R = rings.Length;
        int start = g.N;
        // centre
        Push(g, cx, cy, cz, radius * 1.004f);
        // rings: n corners, each side split into segments
        const int seg = 4;
        int perRing = n * seg;
        for (int r = 1; r < R; r++)
        {
            float t = rings[r];
            float puff = 1.004f - 0.004f * t * t;                               // a little rounder in the middle
            float seam = 1f - 0.022f * Smooth01((t - 0.9f) / 0.1f);           // the stitched groove
            for (int k = 0; k < n; k++)
            {
                float[] a = poly[k], b = poly[(k + 1) % n];
                for (int s = 0; s < seg; s++)
                {
                    float w = s / (float)seg;
                    float px = a[0] + (b[0] - a[0]) * w, py = a[1] + (b[1] - a[1]) * w, pz = a[2] + (b[2] - a[2]) * w;
                    Push(g, cx + (px - cx) * t, cy + (py - cy) * t, cz + (pz - cz) * t, radius * puff * seam);
                }
            }
        }
        // centre fan
        for (int i = 0; i < perRing; i++) g.Tri(start, start + 1 + i, start + 1 + (i + 1) % perRing);
        // ring strips
        for (int r = 1; r < R - 1; r++)
        {
            int a0 = start + 1 + (r - 1) * perRing, b0 = start + 1 + r * perRing;
            for (int i = 0; i < perRing; i++)
            {
                int i1 = (i + 1) % perRing;
                g.Tri(a0 + i, b0 + i, b0 + i1);
                g.Tri(a0 + i, b0 + i1, a0 + i1);
            }
        }
    }

    static float Smooth01(float x) { x = x < 0 ? 0 : (x > 1 ? 1 : x); return x * x * (3 - 2 * x); }

    static void Push(Geo g, float x, float y, float z, float r)
    {
        float l = (float)Math.Sqrt(x * x + y * y + z * z);
        g.Add(x / l * r, y / l * r, z / l * r, 0f, 0f);
    }

    // ---------------------------------------------------------------- battery (big D cell, lying down along X after the builder turns it)
    public static Geo Battery()
    {
        float R = 0.034f;
        return Revolve(Prof(0f, 0f, 0.024f, 0f, 0.03f, 0.004f, R, 0.012f, R, 0.2f, 0.031f, 0.209f, 0.024f, 0.213f, 0.0145f, 0.214f, 0.0135f, 0.226f, 0f, 0.227f), 28);
    }

    // ---------------------------------------------------------------- flashlight (long axis = Z, tail at 0, lens at about z = 0.26)
    public static Parts Flashlight()
    {
        Parts p = new Parts();
        // body, spun around Y first, then laid down along Z at the end
        Geo body = Revolve(Prof(
            0.0f, 0.0f, 0.022f, 0.0f, 0.03f, 0.006f, 0.032f, 0.02f, 0.03f, 0.03f,
            0.031f, 0.15f, 0.028f, 0.17f, 0.03f, 0.185f, 0.04f, 0.215f, 0.046f, 0.245f, 0.048f, 0.26f, 0.045f, 0.265f, 0.043f, 0.262f, 0.041f, 0.258f), 36,
            (float th, float t, ref float y, ref float r) =>
            {
                // knurled grip: 28 fine ridges along the handle
                if (y > 0.035f && y < 0.15f) r += 0.0013f * (float)Math.Cos(28 * th);
                // chunky cooling fins on the head
                if (y > 0.205f && y < 0.25f) r += 0.0016f * (float)Math.Cos(16 * th);
            }, 1f, false);
        body.RotX(90f);
        p["Body"] = body;
        Geo refl = Revolve(SmoothProf(Prof(0.041f, 0.258f, 0.033f, 0.24f, 0.025f, 0.22f, 0.017f, 0.2f, 0.011f, 0.186f, 0.0f, 0.18f), 3), 36).Double();
        refl.RotX(90f);
        p["Reflector"] = refl;
        Geo lens = Revolve(Prof(0.0f, 0.2665f, 0.02f, 0.2655f, 0.0415f, 0.262f, 0.041f, 0.259f), 36);
        lens.RotX(90f);
        p["Lens"] = lens;
        Geo bulb = Ellipsoid(0.009f, 0.012f, 0.009f, 10, 8).Move(0, 0.19f, 0);
        bulb.RotX(90f);
        p["Bulb"] = bulb;
        // rubber switch on top near the back
        Geo sw = Revolve(Prof(0.0f, 0.007f, 0.011f, 0.007f, 0.012f, 0.0f), 16).RotX(90f).Move(0, 0.06f, -0.03f);
        sw.RotX(90f);
        p["Switch"] = sw;
        Geo ring = Torus(0.034f, 0.0045f, 36, 6).RotX(90f).Move(0, 0.168f, 0);
        ring.RotX(90f);
        p["Ring"] = ring;

        // a leather-gloved hand holding it (in front-view space: Z is forward)
        Geo hand = new Geo();
        hand.Merge(Ellipsoid(0.03f, 0.05f, 0.022f, 14, 10).RotX(90f).Move(0.036f, -0.03f, 0.1f).RotZ(0f));
        float[] fz = { 0.15f, 0.123f, 0.096f, 0.07f };
        for (int f = 0; f < 4; f++)
        {
            float R = 0.04f;
            float[][] c = new float[7][];
            for (int k = 0; k < 7; k++)
            {
                float a = (-20f - k * 28f) * PI / 180f;
                float rr = R + (k == 0 ? 0.004f : 0f);
                c[k] = new float[] { (float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr, fz[f] - k * 0.002f };
            }
            hand.Merge(Tube(c, new float[] { 0.0125f, 0.0115f, 0.011f, 0.0105f, 0.01f, 0.0092f, 0.008f }, 3, 6));
        }
        // thumb lying along the top, ending on the switch
        hand.Merge(Tube(new float[][] { new float[] { 0.04f, -0.01f, 0.14f }, new float[] { 0.032f, 0.02f, 0.115f }, new float[] { 0.012f, 0.04f, 0.085f }, new float[] { 0f, 0.042f, 0.045f } },
            new float[] { 0.0135f, 0.012f, 0.0105f, 0.009f }, 4, 6));
        // wrist and sleeve going back toward the arm
        hand.Merge(Tube(new float[][] { new float[] { 0.05f, -0.045f, 0.03f }, new float[] { 0.08f, -0.08f, -0.12f }, new float[] { 0.15f, -0.17f, -0.4f } },
            new float[] { 0.027f, 0.034f, 0.05f }, 5, 10, false, false));
        p["Hand"] = hand;
        return p;
    }
}
