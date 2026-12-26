using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Everything that makes the roof (level 3) look real:
//   * real surfaces with bumps (roofing felt, brick, concrete, weathered wood, galvanized metal, cloth)
//     mapped by real size, so bricks are brick-sized everywhere instead of stretched
//   * a night sky with stars, the moon and clouds, and moonlight that casts shadows
//   * the city all around you, lit windows, streets far below, and the walls of the house going down
//   * small details: the stair hut you came out of, chimney pots, a TV antenna, a satellite dish,
//     vent pipes, a roof drain, puddles, leaves
//   * laundry that hangs in soft folds, and a real soccer ball
public static partial class HouseBuilder
{
    static Light roofMoon;          // switched on by the GameManager while you are on the roof
    static Material roofSkyMat;     // the night sky (used as the skybox on the roof)

    // ---------------------------------------------------------------- materials
    static Texture2D TexNormal(string n)
    {
        string key = n + "_n";
        Texture2D t;
        if (texCache.TryGetValue(key, out t) && t != null) return t;
        if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
        string path = "Assets/Textures/House_" + key + ".png";
        int w = TexGen.Width(n), h = TexGen.Height(n);
        byte[] rgb = TexGen.MakeRoof(n, true);
        Color32[] px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2], 255);
        Texture2D tmp = new Texture2D(w, h, TextureFormat.RGB24, false);
        tmp.SetPixels32(px);
        tmp.Apply();
        System.IO.File.WriteAllBytes(path, tmp.EncodeToPNG());
        Object.DestroyImmediate(tmp);
        AssetDatabase.ImportAsset(path);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.anisoLevel = 8;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.SaveAndReimport();
        }
        t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        texCache[key] = t;
        return t;
    }

    // a material with a colour picture, its normal map (bumps), smoothness and metal
    static Material MatPBR(string name, Color c, float smooth, string tex, float metallic = 0f, float bump = 1f)
    {
        Material m = Mat(name, c, false, smooth, tex);
        if (tex != null && TexGen.HasNormal(tex) && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", TexNormal(tex));
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bump);
            m.EnableKeyword("_NORMALMAP");
        }
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
        return m;
    }

    // a material whose lit parts glow (city windows)
    static Material MatGlowTex(string name, string tex, string glowTex, Color glow)
    {
        Material m = Mat(name, Color.white, false, 0.55f, tex);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", glow);
        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", Tex(glowTex));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MembraneMat() { return MatPBR("RoofMembrane", new Color(1f, 1f, 1f), 0.22f, "r_membrane", 0f, 1f); }
    static Material RBrickMat() { return MatPBR("RoofBrickReal", new Color(1f, 1f, 1f), 0.12f, "r_brick", 0f, 1.1f); }
    static Material ConcreteMat() { return MatPBR("RoofConcrete", new Color(1f, 1f, 1f), 0.15f, "r_concrete", 0f, 0.9f); }
    static Material WoodMat() { return MatPBR("RoofWood", new Color(1f, 1f, 1f), 0.1f, "r_wood", 0f, 1f); }
    static Material MetalMat() { return MatPBR("RoofGalvanized", new Color(1f, 1f, 1f), 0.45f, "r_metal", 0.65f, 0.6f); }
    static Material DarkMetalMat() { return MatPBR("RoofDarkMetal", new Color(0.3f, 0.3f, 0.32f), 0.4f, "r_metal", 0.7f, 0.6f); }

    // ---------------------------------------------------------------- real-size texture mapping
    // Swaps a cube's mesh for one whose texture coordinates follow real size: one picture = 'meters'.
    // Neighbouring pieces line up because their position is taken into account.
    static void UVBox(GameObject g, float meters)
    {
        MeshFilter mf = g.GetComponent<MeshFilter>();
        if (mf == null) return;
        Vector3 s = g.transform.localScale, o = g.transform.localPosition;
        Vector3 off = new Vector3(Wrap(o.x, meters), Wrap(o.y, meters), Wrap(o.z, meters));
        string key = "UVBox_" + R2(s.x) + "_" + R2(s.y) + "_" + R2(s.z) + "_" + R2(off.x) + "_" + R2(off.y) + "_" + R2(off.z) + "_" + R2(meters);
        Geo geo = new Geo();
        UVFace(geo, new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1), s, off, meters);
        UVFace(geo, new Vector3(0, -1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, -1), s, off, meters);
        UVFace(geo, new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 1, 0), s, off, meters);
        UVFace(geo, new Vector3(-1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, 1, 0), s, off, meters);
        UVFace(geo, new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), s, off, meters);
        UVFace(geo, new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0), s, off, meters);
        mf.sharedMesh = SaveMesh(key, geo);
    }

    static float Wrap(float v, float m) { float r = v % m; return r < 0 ? r + m : r; }
    static string R2(float v) { return Mathf.RoundToInt(v * 100f).ToString(); }

    // one side of a unit cube; t = across (u), b = up (v); corners go round so the side faces outward
    static void UVFace(Geo geo, Vector3 n, Vector3 t, Vector3 b, Vector3 s, Vector3 off, float m)
    {
        int start = geo.N;
        for (int k = 0; k < 4; k++)
        {
            float a = (k == 0 || k == 1) ? -0.5f : 0.5f;
            float bb = (k == 0 || k == 3) ? -0.5f : 0.5f;
            Vector3 p = n * 0.5f + t * a + b * bb;
            Vector3 w = Vector3.Scale(p, s) + off;
            geo.Add(p.x, p.y, p.z, Vector3.Dot(w, t) / m, Vector3.Dot(w, b) / m);
        }
        geo.Tri(start, start + 1, start + 2);
        geo.Tri(start, start + 2, start + 3);
    }

    // a cube with real-size texture mapping
    static GameObject RBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material m, float meters, bool collider = false)
    {
        GameObject g = Prim(PrimitiveType.Cube, name, parent, pos, scale, m, collider, false);
        UVBox(g, meters);
        return g;
    }

    // ---------------------------------------------------------------- parapets and chimneys
    static void MakeRoofWallReal(Plan p, int x, int y, Transform walls, Vector3 pos)
    {
        Material brick = RBrickMat();
        Material conc = ConcreteMat();
        Material metal = MetalMat();
        bool border = x == 0 || y == 0 || x == Plan.W - 1 || y == Plan.H - 1;
        if (!border)
        {
            // a chimney: brick, a band of sticking-out bricks, a concrete cap and two clay pots blackened by soot
            GameObject col = Prim(PrimitiveType.Cube, "Chimney", walls, pos + new Vector3(0, 1.5f, 0), new Vector3(T, 3f, T), brick, true, false);
            UVBox(col, 0.95f);
            RBox("Chimney Stack", walls, pos + new Vector3(0, 3.7f, 0), new Vector3(T * 0.8f, 1.4f, T * 0.8f), brick, 0.95f);
            RBox("Chimney Band", walls, pos + new Vector3(0, 4.2f, 0), new Vector3(T * 0.86f, 0.14f, T * 0.86f), brick, 0.95f);
            RBox("Chimney Cap", walls, pos + new Vector3(0, 4.46f, 0), new Vector3(T * 0.95f, 0.12f, T * 0.95f), conc, 1f);
            Material clay = Mat("ChimneyPot", new Color(0.55f, 0.27f, 0.17f), false, 0.15f);
            Material soot = Mat("Soot", new Color(0.03f, 0.03f, 0.03f), false, 0.05f);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 pp = pos + new Vector3(k * 0.28f, 4.52f, 0);
                Prim(PrimitiveType.Cylinder, "Chimney Pot", walls, pp + new Vector3(0, 0.25f, 0), new Vector3(0.24f, 0.25f, 0.24f), clay, false, false);
                Prim(PrimitiveType.Cylinder, "Pot Rim", walls, pp + new Vector3(0, 0.5f, 0), new Vector3(0.28f, 0.03f, 0.28f), clay, false, false);
                Prim(PrimitiveType.Cylinder, "Pot Soot", walls, pp + new Vector3(0, 0.531f, 0), new Vector3(0.2f, 0.005f, 0.2f), soot, false, false);
            }
            return;
        }

        GameObject c = Prim(PrimitiveType.Cube, "Wall", walls, pos + new Vector3(0, 1.5f, 0), new Vector3(T, 3f, T), brick, true, false);
        Object.DestroyImmediate(c.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(c.GetComponent<MeshFilter>());

        // the stair hut you came out of: a small brick building with a steel door (left side, around the start)
        if (x == 0 && y >= 4 && y <= 6)
        {
            RBox("Stair Hut", walls, pos + new Vector3(0, 1.4f, 0), new Vector3(T, 2.8f, T), brick, 0.95f);
            RBox("Stair Hut Roof", walls, pos + new Vector3(0.05f, 2.86f, 0), new Vector3(T + 0.2f, 0.12f, T + 0.02f), conc, 1f);
            if (y == 5)
            {
                Material steel = DarkMetalMat();
                RBox("Roof Door", walls, pos + new Vector3(T / 2f + 0.02f, 1.05f, 0), new Vector3(0.05f, 2.1f, 0.95f), steel, 1f);
                RBox("Door Frame", walls, pos + new Vector3(T / 2f + 0.03f, 2.14f, 0), new Vector3(0.06f, 0.08f, 1.1f), steel, 1f);
                PrimR(PrimitiveType.Cylinder, "Door Handle", walls, pos + new Vector3(T / 2f + 0.07f, 1.0f, 0.36f), new Vector3(0.03f, 0.07f, 0.03f), new Vector3(0, 0, 90f), metal);
                // a caged bulb over the door
                Material bulb = Mat("CagedBulb", new Color(1f, 0.75f, 0.4f), true);
                Prim(PrimitiveType.Sphere, "Bulb", walls, pos + new Vector3(T / 2f + 0.14f, 2.42f, 0), Vector3.one * 0.1f, bulb, false, false);
                Box("Bulb Cage", walls, pos + new Vector3(T / 2f + 0.14f, 2.42f, 0), new Vector3(0.14f, 0.16f, 0.14f), Mat("CageWire", new Color(0.05f, 0.05f, 0.05f)));
                Light l = AddLight(walls, "Door Lamp", LightType.Point, new Color(1f, 0.72f, 0.42f), 1.1f, 7f, pos + new Vector3(T / 2f + 0.35f, 2.35f, 0));
                l.shadows = LightShadows.Soft;
            }
            return;
        }

        // the low wall round the edge: brick, a galvanized flashing strip at the bottom, a concrete coping on top
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        float th = 0.3f;
        for (int i = 0; i < 4; i++)
        {
            if (!p.IsFloor(x + dx[i], y + dy[i])) continue;
            Vector3 dir = new Vector3(dx[i], 0, dy[i]);
            bool alongX = dy[i] != 0;
            Vector3 face = pos + dir * (T / 2f - th / 2f);
            RBox("Parapet", walls, face + new Vector3(0, 0.55f, 0), alongX ? new Vector3(T + th, 1.1f, th) : new Vector3(th, 1.1f, T + th), brick, 0.95f);
            RBox("Coping", walls, face + new Vector3(0, 1.15f, 0), alongX ? new Vector3(T + th + 0.02f, 0.1f, th + 0.14f) : new Vector3(th + 0.14f, 0.1f, T + th + 0.02f), conc, 1f);
            Vector3 fl = face + dir * (th / 2f + 0.012f);
            RBox("Flashing", walls, fl + new Vector3(0, 0.12f, 0), alongX ? new Vector3(T + th, 0.24f, 0.02f) : new Vector3(0.02f, 0.24f, T + th), metal, 1f);
        }
    }

    // ---------------------------------------------------------------- laundry that really hangs
    static readonly Color[] clothTints = {
        new Color(0.9f, 0.89f, 0.85f), new Color(0.87f, 0.81f, 0.69f), new Color(0.56f, 0.66f, 0.79f),
        new Color(0.83f, 0.67f, 0.67f), new Color(0.66f, 0.78f, 0.7f) };

    static Material ClothMat(int i)
    {
        i = ((i % clothTints.Length) + clothTints.Length) % clothTints.Length;
        return MatPBR("Cloth" + i, clothTints[i], 0.05f, "r_fabric", 0f, 0.5f);
    }

    static void BuildSheetCloth(Transform hang, System.Random r, bool bloody, int seed)
    {
        Material m = bloody ? Mat("ClothBloody", new Color(0.9f, 0.88f, 0.84f), false, 0.08f, "r_fabricblood") : ClothMat(r.Next(clothTints.Length));
        float len = 1.3f + (float)r.NextDouble() * 0.25f;
        Geo g = MeshGen.Cloth(1.38f, 1.4f, len, 2.2f + (float)r.NextDouble(), 0.05f, seed, 1.4f);
        MeshPart("Sheet", hang, new Vector3(0, -0.02f, 0), g, "Cloth_Sheet_" + seed, m, true);
    }

    static void BuildDressCloth(Transform hang, int seed)
    {
        Material m = ClothMat(3);
        Geo g = MeshGen.Cloth(0.3f, 0.72f, 1.15f, 3f, 0.035f, seed, 1.2f);
        MeshPart("Dress", hang, new Vector3(0, -0.12f, 0), g, "Cloth_Dress_" + seed, m, true);
        Box("Strap", hang, new Vector3(0, -0.06f, -0.1f), new Vector3(0.008f, 0.13f, 0.025f), m);
        Box("Strap", hang, new Vector3(0, -0.06f, 0.1f), new Vector3(0.008f, 0.13f, 0.025f), m);
    }

    static void BuildShirtsCloth(Transform hang, System.Random r, int seed)
    {
        for (int i = 0; i < 2; i++)
        {
            Material m = ClothMat(r.Next(clothTints.Length));
            float z = (i == 0 ? -0.33f : 0.33f);
            Geo body = MeshGen.Cloth(0.4f, 0.38f, 0.62f, 1.5f, 0.025f, seed + i * 3, 0.6f);
            MeshPart("Shirt", hang, new Vector3(0, -0.02f, z), body, "Cloth_Shirt_" + (seed + i * 3), m, true);
            for (int k = -1; k <= 1; k += 2)
            {
                Geo sl = MeshGen.Cloth(0.14f, 0.12f, 0.3f, 1f, 0.01f, seed + i * 3 + k + 7, 0.3f);
                GameObject s = MeshPart("Sleeve", hang, new Vector3(0, -0.05f, z + k * 0.2f), sl, "Cloth_Sleeve_" + (seed + i * 3 + k + 7), m, true);
                s.transform.localRotation = Quaternion.Euler(-35f * k, 0, 0);
            }
        }
    }

    // ---------------------------------------------------------------- the ball
    static void MakeSoccerBall(Transform parent, Vector3 pos)
    {
        const float radius = 0.17f;     // a big ball, easy to see (a real size-5 football is 0.11)
        GameObject b = new GameObject("Ball");
        b.transform.SetParent(parent, false);
        b.transform.localPosition = pos + new Vector3(0.15f, radius, -0.1f);
        b.transform.localRotation = Quaternion.Euler(17f, 38f, -12f);
        MeshGen.Parts parts = MeshGen.SoccerBall(radius);
        Material white = Mat("BallLeather", new Color(0.86f, 0.85f, 0.81f), false, 0.5f);
        Material black = Mat("BallPanel", new Color(0.045f, 0.045f, 0.05f), false, 0.55f);
        MeshPart("White Panels", b.transform, Vector3.zero, parts["White"], "SoccerBall_White", white, true);
        MeshPart("Black Panels", b.transform, Vector3.zero, parts["Black"], "SoccerBall_Black", black, true);
        Interactable it = b.AddComponent<Interactable>();
        it.kind = InteractKind.Pickup;
        it.item = ItemType.Ball;
        it.label = "Pick up the BALL!";
    }

    // ---------------------------------------------------------------- sky, moon, city and small details
    static void BuildRoofWorld(Transform root, Plan p)
    {
        // moonlight: soft shadows from the moon in the sky picture (off until you reach the roof)
        GameObject moonGo = new GameObject("Moonlight");
        moonGo.transform.SetParent(root, false);
        Vector3 md = new Vector3(TexGen.MoonDir[0], TexGen.MoonDir[1], TexGen.MoonDir[2]);
        moonGo.transform.rotation = Quaternion.LookRotation(-md);
        Light moon = moonGo.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.62f, 0.71f, 0.95f);
        moon.intensity = 0.5f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.85f;
        moonGo.SetActive(false);
        roofMoon = moon;

        // the night sky
        Shader pano = Shader.Find("Skybox/Panoramic");
        if (pano != null)
        {
            Material sky = new Material(pano);
            sky.SetTexture("_MainTex", Tex("r_nightsky"));
            if (sky.HasProperty("_Mapping")) sky.SetFloat("_Mapping", 1f);       // latitude / longitude picture
            if (sky.HasProperty("_ImageType")) sky.SetFloat("_ImageType", 0f);   // full 360 degrees
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1f);
            string path = "Assets/Materials/House_NightSky.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(sky, path);
            roofSkyMat = sky;
        }
        else Debug.LogWarning("Skybox/Panoramic shader not found: the roof will have a plain dark sky.");

        BuildCity(root);
        BuildRoofDetails(root, p);
    }

    // the city around the house: blocks of flats and offices with lit windows, streets far below
    static void BuildCity(Transform root)
    {
        Transform city = Child(root, "City", Vector3.zero);
        float ground = -14f;
        Vector3 c = new Vector3((Plan.W - 1) * T / 2f, 0, (Plan.H - 1) * T / 2f);
        Material win = MatGlowTex("CityWindows", "r_citywin", "r_citywin_e", new Color(1.4f, 1.4f, 1.4f));
        Material roofTop = MembraneMat();
        Material conc = ConcreteMat();
        Material asphalt = MatPBR("Asphalt", new Color(0.3f, 0.3f, 0.32f), 0.25f, "r_concrete", 0f, 0.6f);
        Material brick = RBrickMat();
        Material lamp = Mat("StreetLamp", new Color(1f, 0.62f, 0.3f), true);
        Material red = Mat("AviationRed", new Color(1f, 0.08f, 0.05f), true);

        // the street and the walls of this house going down
        RBox("Street", city, new Vector3(c.x, ground - 0.1f, c.z), new Vector3(160f, 0.2f, 160f), asphalt, 4f);
        float x0 = -0.75f, x1 = (Plan.W - 1) * T + 0.75f, z0 = -0.75f, z1 = (Plan.H - 1) * T + 0.75f;
        float hh = -ground;
        // 1.2 m thick, so they fill the strip behind the low wall (no gap to look down through)
        RBox("House Wall", city, new Vector3((x0 + x1) / 2f, ground / 2f - 0.05f, z0 + 0.6f), new Vector3(x1 - x0, hh, 1.2f), brick, 0.95f);
        RBox("House Wall", city, new Vector3((x0 + x1) / 2f, ground / 2f - 0.05f, z1 - 0.6f), new Vector3(x1 - x0, hh, 1.2f), brick, 0.95f);
        RBox("House Wall", city, new Vector3(x0 + 0.6f, ground / 2f - 0.05f, (z0 + z1) / 2f), new Vector3(1.2f, hh, z1 - z0), brick, 0.95f);
        RBox("House Wall", city, new Vector3(x1 - 0.6f, ground / 2f - 0.05f, (z0 + z1) / 2f), new Vector3(1.2f, hh, z1 - z0), brick, 0.95f);

        // blocks around, none too close to the roof
        System.Random r = new System.Random(42);
        List<Rect> taken = new List<Rect> { new Rect(x0 - 7f, z0 - 7f, (x1 - x0) + 14f, (z1 - z0) + 14f) };
        List<Vector3> tall = new List<Vector3>();
        int made = 0;
        for (int tries = 0; tries < 600 && made < 46; tries++)
        {
            float ang = (float)(r.NextDouble() * Mathf.PI * 2f);
            float rad = 20f + (float)r.NextDouble() * 26f;
            float w = 7f + (float)r.NextDouble() * 9f, d = 7f + (float)r.NextDouble() * 9f;
            float cx = c.x + Mathf.Cos(ang) * rad, cz = c.z + Mathf.Sin(ang) * rad;
            Rect rc = new Rect(cx - w / 2f - 2.5f, cz - d / 2f - 2.5f, w + 5f, d + 5f);     // leave streets between blocks
            bool clash = false;
            foreach (Rect t in taken) if (t.Overlaps(rc)) { clash = true; break; }
            if (clash) continue;
            taken.Add(rc);
            made++;

            float top = -9f + (float)(r.NextDouble() * r.NextDouble()) * 30f;              // most are lower than you, a few towers
            if (r.NextDouble() < 0.12) top += 12f;
            float h = top - ground;
            Vector3 bc = new Vector3(cx, ground + h / 2f, cz);
            RBox("Building", city, bc, new Vector3(w, h, d), win, 24f);
            RBox("Building Roof", city, new Vector3(cx, top + 0.1f, cz), new Vector3(w + 0.3f, 0.2f, d + 0.3f), roofTop, 3f);
            RBox("Building Parapet", city, new Vector3(cx, top + 0.45f, cz - d / 2f), new Vector3(w + 0.3f, 0.5f, 0.25f), conc, 1f);
            RBox("Building Parapet", city, new Vector3(cx, top + 0.45f, cz + d / 2f), new Vector3(w + 0.3f, 0.5f, 0.25f), conc, 1f);

            // things on top: water tanks, AC boxes, antennas
            double k = r.NextDouble();
            if (k < 0.35)
            {
                Prim(PrimitiveType.Cylinder, "Water Tank", city, new Vector3(cx + w * 0.2f, top + 1.6f, cz), new Vector3(2f, 1f, 2f), WoodMat(), false, false);
                Box("Tank Stand", city, new Vector3(cx + w * 0.2f, top + 0.4f, cz), new Vector3(1.6f, 0.6f, 1.6f), DarkMetalMat());
            }
            else if (k < 0.7)
            {
                for (int a = 0; a < 3; a++)
                    RBox("Roof AC", city, new Vector3(cx - w * 0.25f + a * 1.6f, top + 0.6f, cz + d * 0.15f), new Vector3(1.2f, 1f, 1f), MetalMat(), 1f);
            }
            if (top > 6f)
            {
                Box("Antenna", city, new Vector3(cx, top + 3f, cz), new Vector3(0.12f, 6f, 0.12f), DarkMetalMat());
                tall.Add(new Vector3(cx, top + 6.1f, cz));
            }

            // street lamps along the front of the block
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Sphere, "Street Lamp", city, new Vector3(cx + s * w * 0.35f, ground + 4.5f, cz - d / 2f - 1.6f), Vector3.one * 0.35f, lamp, false, false);
        }

        // red warning lights on the tall towers, blinking slowly
        foreach (Vector3 tp in tall)
        {
            GameObject bl = Prim(PrimitiveType.Sphere, "Warning Light", city, tp, Vector3.one * 0.35f, red, false, false);
            Light l = AddLight(bl.transform, "Warning Glow", LightType.Point, new Color(1f, 0.1f, 0.05f), 1.2f, 8f, Vector3.zero);
            Blinker b = bl.AddComponent<Blinker>();
            b.glow = l;
            b.period = 1.6f + (float)r.NextDouble() * 0.8f;
            b.offset = (float)r.NextDouble();
        }
    }

    // small things that make it look lived in
    static void BuildRoofDetails(Transform root, Plan p)
    {
        Transform d = Child(root, "Roof Details", Vector3.zero);
        Material metal = MetalMat();
        Material dark = DarkMetalMat();
        Material water = MatPBR("Puddle", new Color(0.03f, 0.035f, 0.045f), 0.97f, null, 0f);
        Material leaf = Mat("DeadLeaf", new Color(0.32f, 0.2f, 0.09f), false, 0.1f);
        Material leaf2 = Mat("DeadLeaf2", new Color(0.22f, 0.16f, 0.08f), false, 0.1f);
        Material grate = Mat("DrainGrate", new Color(0.06f, 0.06f, 0.06f), false, 0.4f);
        System.Random r = new System.Random(9);

        // puddles of rain water (they shine in the moonlight)
        int[] pud = { 3, 6, 10, 2, 13, 8, 9, 4, 7, 4, 2, 2 };
        for (int i = 0; i < pud.Length; i += 2)
        {
            int px = pud[i], py = pud[i + 1];
            if (p.g[px, py] != '.') continue;
            float sx = 0.6f + (float)r.NextDouble() * 0.6f, sz = 0.5f + (float)r.NextDouble() * 0.5f;
            Vector3 c = new Vector3(px * T + (float)(r.NextDouble() - 0.5) * 0.4f, 0.004f, py * T + (float)(r.NextDouble() - 0.5) * 0.4f);
            PrimR(PrimitiveType.Cylinder, "Puddle", d, c, new Vector3(sx, 0.002f, sz), new Vector3(0, (float)r.NextDouble() * 180f, 0), water);
            PrimR(PrimitiveType.Cylinder, "Puddle", d, c + new Vector3(sx * 0.3f, 0, sz * 0.25f), new Vector3(sx * 0.6f, 0.002f, sz * 0.5f), new Vector3(0, (float)r.NextDouble() * 180f, 0), water);
        }

        // dead leaves blown against the low walls
        for (int x = 1; x < Plan.W - 1; x++)
            for (int y = 1; y < Plan.H - 1; y++)
            {
                if (p.g[x, y] != '.') continue;
                bool nearEdge = x == 1 || y == 1 || x == Plan.W - 2 || y == Plan.H - 2;
                if (!nearEdge || r.NextDouble() < 0.4) continue;
                for (int k = 0; k < 5; k++)
                {
                    float lx = x * T + (float)(r.NextDouble() - 0.5) * T, lz = y * T + (float)(r.NextDouble() - 0.5) * T;
                    if (x == 1) lx = x * T - T / 2f + (float)r.NextDouble() * 0.4f;
                    if (x == Plan.W - 2) lx = x * T + T / 2f - (float)r.NextDouble() * 0.4f;
                    if (y == 1) lz = y * T - T / 2f + (float)r.NextDouble() * 0.4f;
                    if (y == Plan.H - 2) lz = y * T + T / 2f - (float)r.NextDouble() * 0.4f;
                    PrimR(PrimitiveType.Cube, "Leaf", d, new Vector3(lx, 0.006f, lz), new Vector3(0.07f, 0.004f, 0.045f),
                        new Vector3((float)(r.NextDouble() - 0.5) * 20f, (float)r.NextDouble() * 360f, 0), r.NextDouble() < 0.5 ? leaf : leaf2);
                }
            }

        // vent pipes with rain caps, against the low walls
        int[] vents = { 2, 9, 13, 9, 13, 1 };
        for (int i = 0; i < vents.Length; i += 2)
        {
            int vx = vents[i], vy = vents[i + 1];
            if (p.g[vx, vy] != '.') continue;
            float zo = vy >= Plan.H - 2 ? 0.5f : -0.5f;
            Vector3 b = new Vector3(vx * T + 0.3f, 0, vy * T + zo);
            Prim(PrimitiveType.Cylinder, "Vent Pipe", d, b + new Vector3(0, 0.45f, 0), new Vector3(0.13f, 0.45f, 0.13f), metal, false, false);
            Prim(PrimitiveType.Cylinder, "Vent Collar", d, b + new Vector3(0, 0.04f, 0), new Vector3(0.24f, 0.04f, 0.24f), dark, false, false);
            Prim(PrimitiveType.Cylinder, "Vent Cap", d, b + new Vector3(0, 0.98f, 0), new Vector3(0.28f, 0.03f, 0.28f), metal, false, false);
            Box("Vent Cap Leg", d, b + new Vector3(0, 0.93f, 0), new Vector3(0.02f, 0.08f, 0.15f), metal);
        }

        // a roof drain in a corner
        Vector3 dr = new Vector3(13 * T + 0.45f, 0.003f, 8 * T + 0.45f);
        if (p.g[13, 8] == '.')
        {
            Prim(PrimitiveType.Cylinder, "Drain", d, dr, new Vector3(0.3f, 0.003f, 0.3f), Mat("Void", new Color(0.005f, 0.005f, 0.005f)), false, false);
            for (int k = -2; k <= 2; k++) Box("Drain Bar", d, dr + new Vector3(k * 0.05f, 0.006f, 0), new Vector3(0.015f, 0.01f, 0.28f), grate);
        }

        // an old TV antenna on the chimney in the top right, with its cable hanging down
        Vector3 ant = new Vector3(11 * T, 4.52f, 9 * T);
        if (p.g[11, 9] == '#')
        {
            Box("Antenna Mast", d, ant + new Vector3(0, 1.4f, 0), new Vector3(0.05f, 2.8f, 0.05f), dark);
            for (int k = 0; k < 3; k++)
            {
                float hy = 1.9f + k * 0.35f, len = 1.2f - k * 0.25f;
                Box("Antenna Boom", d, ant + new Vector3(0, hy, 0), new Vector3(len, 0.03f, 0.03f), dark);
                for (int e = -2; e <= 2; e++) Box("Antenna Element", d, ant + new Vector3(e * len / 5f, hy, 0), new Vector3(0.02f, 0.02f, 0.5f - k * 0.08f), dark);
            }
            PrimR(PrimitiveType.Cylinder, "Antenna Cable", d, ant + new Vector3(-0.4f, -0.6f, -0.8f), new Vector3(0.012f, 1.25f, 0.012f), new Vector3(42f, 0, -20f), Mat("Wire", new Color(0.08f, 0.08f, 0.08f)));
        }

        // a satellite dish on the right-hand wall, pointing at the sky
        Vector3 sat = new Vector3((Plan.W - 1) * T - T / 2f + 0.15f, 1.25f, 3 * T);
        GameObject dishRoot = Piece("Satellite Dish", d, sat, 0);
        dishRoot.transform.localRotation = Quaternion.Euler(0, -125f, 0);
        Material dishMat = Mat("Dish", new Color(0.78f, 0.78f, 0.76f), false, 0.35f);
        Box("Dish Bracket", dishRoot.transform, new Vector3(0, 0, 0), new Vector3(0.06f, 0.3f, 0.06f), dark);
        PrimR(PrimitiveType.Sphere, "Dish", dishRoot.transform, new Vector3(0, 0.25f, 0.25f), new Vector3(0.62f, 0.62f, 0.1f), new Vector3(-30f, 0, 0), dishMat);
        PrimR(PrimitiveType.Cylinder, "LNB Arm", dishRoot.transform, new Vector3(0, 0.12f, 0.45f), new Vector3(0.02f, 0.22f, 0.02f), new Vector3(60f, 0, 0), dark);
        Box("LNB", dishRoot.transform, new Vector3(0, 0.02f, 0.62f), new Vector3(0.06f, 0.06f, 0.1f), dark);
    }
}
