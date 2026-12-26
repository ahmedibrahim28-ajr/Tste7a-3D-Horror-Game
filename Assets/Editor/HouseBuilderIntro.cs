using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// The street for the opening scene, built far away from the house floors (300 m to the west):
// a quiet street at sunset with houses on both sides, trees, a parked car and streetlights,
// two schoolbag goals, five kids and a football - and at the dead end, the dark Hale house,
// with laundry hanging on its flat roof where the ball will land.
public static partial class HouseBuilder
{
    static Light introSun;
    static Material introSky;

    static IntroCutscene BuildStreet()
    {
        GameObject root = new GameObject("Opening Scene (street)");
        root.transform.position = new Vector3(-300f, 0f, 0f);
        Transform r = root.transform;
        IntroCutscene cut = root.AddComponent<IntroCutscene>();
        System.Random rnd = new System.Random(5);

        // ---------------- materials ----------------
        Material asphalt = MatPBR("StreetAsphalt", new Color(0.32f, 0.32f, 0.34f), 0.2f, "r_concrete", 0f, 0.6f);
        Material pave = MatPBR("Pavement", new Color(0.85f, 0.83f, 0.8f), 0.1f, "r_concrete");
        Material grass = Mat("Lawn", new Color(0.2f, 0.24f, 0.11f), false, 0.05f);
        Material boardsW = MatPBR("HaleBoards", new Color(0.62f, 0.56f, 0.5f), 0.08f, "r_wood");
        Material dirt = Mat("DeadYard", new Color(0.16f, 0.13f, 0.1f), false, 0.05f);
        Material paint = Mat("RoadPaint", new Color(0.85f, 0.83f, 0.72f), false, 0.2f);
        Material winLit = Mat("HomeWindowLit", new Color(1f, 0.74f, 0.42f), true);
        Material glass = Mat("HomeGlass", new Color(0.08f, 0.1f, 0.13f), false, 0.92f);
        Material frame = Mat("WindowFrame", new Color(0.9f, 0.9f, 0.88f), false, 0.3f);
        Material door = MatPBR("HomeDoor", new Color(0.55f, 0.35f, 0.22f), 0.2f, "r_wood");
        Material tiles = MatPBR("RoofTiles", new Color(0.75f, 0.42f, 0.32f), 0.15f, "r_brick", 0f, 0.8f);
        Material fenceW = Mat("PicketFence", new Color(0.88f, 0.87f, 0.83f), false, 0.2f);
        Material bark = MatPBR("Bark", new Color(0.5f, 0.42f, 0.36f), 0.05f, "r_wood");
        Material leaves = Mat("Leaves", new Color(0.13f, 0.22f, 0.09f), false, 0.1f);
        Material lampOff = Mat("StreetLampOff", new Color(0.35f, 0.33f, 0.3f), false, 0.6f);
        Material lampOn = Mat("StreetLampOn", new Color(1f, 0.72f, 0.4f), true);
        Material pole = DarkMetalMat();
        Color[] plaster = { new Color(0.93f, 0.88f, 0.76f), new Color(0.7f, 0.8f, 0.88f), new Color(0.88f, 0.6f, 0.48f),
                            new Color(0.72f, 0.8f, 0.66f), new Color(0.95f, 0.93f, 0.9f), new Color(0.86f, 0.74f, 0.58f) };

        // ---------------- ground ----------------
        // patchy front lawns (the rest of the ground is dry and dead, see BuildNeighborhood)
        for (int sd = -1; sd <= 1; sd += 2)
            Prim(PrimitiveType.Cube, "Front Lawns", r, new Vector3(-16f, -0.03f, 7.9f * sd), new Vector3(52f, 0.06f, 2.9f), grass, false, false);
        RBox("Road", r, new Vector3(-9f, -0.02f, 0f), new Vector3(62f, 0.06f, 8f), asphalt, 4f);
        for (int sd = -1; sd <= 1; sd += 2)
        {
            RBox("Pavement", r, new Vector3(-10f, 0.06f, 5.25f * sd), new Vector3(60f, 0.14f, 2.5f), pave, 1f);
            RBox("Kerb", r, new Vector3(-10f, 0.07f, 4.05f * sd), new Vector3(60f, 0.16f, 0.12f), pave, 1f);
        }
        for (float x = -38f; x < 18f; x += 4f)
            Box("Road Line", r, new Vector3(x, 0.012f, 0f), new Vector3(1.8f, 0.004f, 0.12f), paint);

        // ---------------- houses along the street ----------------
        float[] hx = { -36f, -26f, -16f, -6f, 4f };
        int n = 0;
        foreach (float x in hx)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                n++;
                Color c = Color.Lerp(plaster[(n * 7) % plaster.Length], new Color(0.55f, 0.53f, 0.5f), 0.35f);    // faded and dirty
                Material wall = MatPBR("Plaster" + (n % plaster.Length), c, 0.08f, "r_concrete", 0f, 0.5f);
                float w = 7.5f + (float)rnd.NextDouble() * 1.5f, d = 7.5f, h = 5.6f + (float)rnd.NextDouble() * 0.8f;
                Vector3 hc = new Vector3(x, 0f, (9f + d / 2f) * sd);
                RBox("House", r, hc + new Vector3(0, h / 2f, 0), new Vector3(w, h, d), wall, 1f);
                GableRoof(r, hc + new Vector3(0, h, 0), w, d, tiles, wall, "House" + n);
                float fz = 9f * sd - 0.04f * sd;      // just in front of the wall
                // two floors of windows, warm light in some of them
                for (int fl = 0; fl < 2; fl++)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        if (fl == 0 && k == 1) continue;
                        bool lit = rnd.NextDouble() < 0.2;                 // only a few families are left
                        Vector3 wp = new Vector3(x + k * w * 0.27f, 1.6f + fl * 2.6f, fz);
                        Box("Window", r, wp, new Vector3(1.2f, 1.3f, 0.06f), lit ? winLit : glass);
                        if (!lit && rnd.NextDouble() < 0.4)
                            for (int b = 0; b < 3; b++)
                                PrimR(PrimitiveType.Cube, "Board", r, wp + new Vector3(0, -0.4f + b * 0.4f, -0.06f * sd), new Vector3(1.35f, 0.17f, 0.04f),
                                    new Vector3(0, 0, ((float)rnd.NextDouble() - 0.5f) * 20f), boardsW);
                        Box("Window Frame", r, wp + new Vector3(0, 0, -0.02f * sd), new Vector3(1.32f, 0.08f, 0.04f), frame);
                        Box("Window Frame", r, wp + new Vector3(0, 0.68f, -0.02f * sd), new Vector3(1.38f, 0.08f, 0.06f), frame);
                        Box("Window Frame", r, wp + new Vector3(0, -0.68f, -0.03f * sd), new Vector3(1.44f, 0.08f, 0.1f), frame);
                    }
                Box("Door", r, new Vector3(x + w * 0.27f, 1.1f, fz), new Vector3(1f, 2.2f, 0.08f), door);
                Box("Step", r, new Vector3(x + w * 0.27f, 0.1f, fz - 0.45f * sd), new Vector3(1.4f, 0.2f, 0.8f), pave);
                // white picket fence along the front garden
                for (float fx = x - w / 2f; fx <= x + w / 2f; fx += 0.32f)
                    if (Mathf.Abs(fx - (x + w * 0.27f)) > 0.7f && rnd.NextDouble() > 0.25)        // some pickets are missing...
                        PrimR(PrimitiveType.Cube, "Picket", r, new Vector3(fx, 0.45f, 7.1f * sd), new Vector3(0.07f, 0.9f, 0.03f),
                            new Vector3(rnd.NextDouble() < 0.15 ? 25f * sd : 0f, 0, ((float)rnd.NextDouble() - 0.5f) * 8f), fenceW);   // ...and some lean
                Box("Fence Rail", r, new Vector3(x, 0.62f, 7.1f * sd), new Vector3(w, 0.06f, 0.04f), fenceW);
                if (rnd.NextDouble() < 0.6) Tree(r, new Vector3(x - w * 0.3f, 0f, 8f * sd), bark, leaves, rnd);
            }

        // a parked car
        Car(r, new Vector3(-21f, 0f, -3.1f), rnd);

        // the run-down neighbourhood all around
        BuildNeighborhood(r, rnd);

        // ---------------- streetlights (they come on during the scene) ----------------
        float[] lx = { -30f, -21f, -12f, -3f, 6f, 15f };
        Renderer[] heads = new Renderer[lx.Length];
        Light[] lights = new Light[lx.Length];
        for (int i = 0; i < lx.Length; i++)
        {
            float sd = (i % 2 == 0) ? 1f : -1f;
            Vector3 b = new Vector3(lx[i], 0f, 4.5f * sd);
            Prim(PrimitiveType.Cylinder, "Lamp Post", r, b + new Vector3(0, 2.7f, 0), new Vector3(0.12f, 2.7f, 0.12f), pole, false, false);
            Box("Lamp Arm", r, b + new Vector3(0, 5.3f, -0.6f * sd), new Vector3(0.08f, 0.08f, 1.3f), pole);
            GameObject head = Box("Lamp Head", r, b + new Vector3(0, 5.22f, -1.2f * sd), new Vector3(0.5f, 0.16f, 0.3f), lampOff);
            heads[i] = head.GetComponent<Renderer>();
            Light l = AddLight(r, "Street Light", LightType.Spot, new Color(1f, 0.7f, 0.4f), 3.2f, 16f, b + new Vector3(0, 5.05f, -1.2f * sd));
            l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            l.spotAngle = 95f;
            l.shadows = LightShadows.None;
            l.enabled = false;
            lights[i] = l;
        }
        cut.lampHeads = heads; cut.lampLights = lights; cut.lampOn = lampOn; cut.lampOff = lampOff;

        // ---------------- the goals: schoolbags and jumpers ----------------
        Color[] bagC = { new Color(0.2f, 0.35f, 0.7f), new Color(0.75f, 0.2f, 0.15f), new Color(0.25f, 0.5f, 0.25f), new Color(0.85f, 0.65f, 0.2f) };
        float[] gx = { 17.2f, -7f };
        int bi = 0;
        foreach (float g in gx)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Material bm = Mat("Bag" + (bi % 4), bagC[bi % 4], false, 0.2f);
                bi++;
                Vector3 p = new Vector3(g, 0f, 1.6f * sd);
                PrimR(PrimitiveType.Cube, "Schoolbag", r, p + new Vector3(0, 0.2f, 0), new Vector3(0.35f, 0.4f, 0.22f), new Vector3(0, 20f * sd, -8f), bm);
                PrimR(PrimitiveType.Cube, "Jumper", r, p + new Vector3(0.2f, 0.04f, 0.15f * sd), new Vector3(0.5f, 0.06f, 0.4f), new Vector3(0, 35f, 0), ClothMat(bi));
            }

        // ---------------- the Hale house at the dead end ----------------
        BuildHaleHouse(r, cut, rnd);

        // ---------------- the kids and the ball ----------------
        Color skinA = new Color(0.88f, 0.68f, 0.55f), skinB = new Color(0.64f, 0.44f, 0.31f), skinC = new Color(0.43f, 0.29f, 0.2f),
              skinD = new Color(0.9f, 0.75f, 0.63f), skinE = new Color(0.74f, 0.53f, 0.39f);
        Color red = new Color(0.78f, 0.12f, 0.12f), blue = new Color(0.15f, 0.32f, 0.72f), keeper = new Color(0.2f, 0.62f, 0.28f);
        Color white = new Color(0.94f, 0.94f, 0.92f), navy = new Color(0.09f, 0.1f, 0.16f), black = new Color(0.06f, 0.06f, 0.07f);
        Color brownEye = new Color(0.33f, 0.2f, 0.1f), darkEye = new Color(0.16f, 0.1f, 0.06f);
        // Bassel: orange hair, freckles, green eyes, a Portugal-style Ronaldo shirt (dark red, green trim, gold RONALDO 7 on the back)
        KidStyle bassel = new KidStyle {
            name = "Bassel", hair = 5, seed = 18, skin = new Color(0.93f, 0.76f, 0.64f), hairC = new Color(0.86f, 0.36f, 0.1f),
            shirt = new Color(0.55f, 0.05f, 0.08f), trim = new Color(0.05f, 0.42f, 0.18f), shorts = new Color(0.05f, 0.36f, 0.16f),
            socks = new Color(0.6f, 0.06f, 0.09f), eyes = new Color(0.3f, 0.5f, 0.24f), freckles = true, backName = "RONALDO", backNumber = "7", team = "CR7" };
        cut.kids = new KidAnim[] {
            BuildKid(r, new KidStyle { name = "Captain (you)", hair = 0, seed = 3, skin = skinB, hairC = new Color(0.08f, 0.06f, 0.05f), shirt = red, trim = white, shorts = white, socks = white, eyes = darkEye, team = "Red" }),
            BuildKid(r, new KidStyle { name = "Marco", hair = 1, seed = 14, skin = skinA, hairC = new Color(0.25f, 0.15f, 0.07f), shirt = red, trim = white, shorts = white, socks = white, eyes = brownEye, team = "Red" }),
            BuildKid(r, new KidStyle { name = "Sami", hair = 2, seed = 25, skin = skinC, hairC = new Color(0.04f, 0.035f, 0.03f), shirt = red, trim = white, shorts = white, socks = white, eyes = darkEye, team = "Red" }),
            BuildKid(r, bassel),
            BuildKid(r, new KidStyle { name = "Defender", hair = 3, seed = 36, skin = skinD, hairC = navy, shirt = blue, trim = white, shorts = navy, socks = navy, eyes = new Color(0.25f, 0.38f, 0.55f), team = "Blue" }),
            BuildKid(r, new KidStyle { name = "Goalkeeper", hair = 4, seed = 47, skin = skinE, hairC = new Color(0.35f, 0.2f, 0.09f), shirt = keeper, trim = black, shorts = black, socks = black, eyes = brownEye, team = "Keeper" }) };

        GameObject ball = new GameObject("Football");
        ball.transform.SetParent(r, false);
        MeshGen.Parts bp = MeshGen.SoccerBall(0.11f);
        MeshPart("White Panels", ball.transform, Vector3.zero, bp["White"], "IntroBall_White", Mat("BallLeather", new Color(0.86f, 0.85f, 0.81f), false, 0.5f), true);
        MeshPart("Black Panels", ball.transform, Vector3.zero, bp["Black"], "IntroBall_Black", Mat("BallPanel", new Color(0.045f, 0.045f, 0.05f), false, 0.55f), true);
        cut.ball = ball.transform;
        cut.roofLand = new Vector3(28.5f, 9.64f, 0.8f);     // on top of the Hale house roof (roof surface at 9.64)
        cut.roofRest = new Vector3(30.4f, 9.64f, 1.8f);
        cut.ballRadius = 0.11f;

        // ---------------- the setting sun and its sky ----------------
        GameObject sunGo = new GameObject("Setting Sun");
        sunGo.transform.SetParent(r, false);
        sunGo.transform.rotation = Quaternion.LookRotation(-new Vector3(TexGen.SunDir[0], TexGen.SunDir[1] + 0.12f, TexGen.SunDir[2]));
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.6f, 0.36f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sunGo.SetActive(false);
        cut.sun = sun;
        introSun = sun;

        Shader pano = Shader.Find("Skybox/Panoramic");
        if (pano != null)
        {
            Material sky = new Material(pano);
            sky.SetTexture("_MainTex", Tex("r_dusksky"));
            if (sky.HasProperty("_Mapping")) sky.SetFloat("_Mapping", 1f);
            if (sky.HasProperty("_ImageType")) sky.SetFloat("_ImageType", 0f);
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1f);
            string path = "Assets/Materials/House_DuskSky.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(sky, path);
            introSky = sky;
        }

        root.SetActive(false);          // only switched on while the opening scene plays
        return cut;
    }

    // ---------------- a kid ----------------
    class KidStyle
    {
        public string name, team, backName, backNumber;
        public int hair, seed;
        public bool freckles;
        public Color skin, hairC, shirt, trim, shorts, socks, eyes;
    }

    static KidAnim BuildKid(Transform parent, KidStyle st)
    {
        GameObject k = new GameObject(st.name);
        k.transform.SetParent(parent, false);
        GameObject model = new GameObject("Model");
        model.transform.SetParent(k.transform, false);
        MeshGen.Parts p = MeshGen.Kid(st.hair, st.seed, st.freckles, st.backName, st.backNumber);
        string id = st.name.Split(' ')[0];

        Material skinM = Mat("KidSkin_" + id, st.skin, false, 0.32f);
        Material hairM = Mat("KidHair_" + id, st.hairC, false, 0.45f);
        Material shirtM = MatPBR("Jersey_" + st.team, st.shirt, 0.18f, "r_fabric", 0f, 0.4f);
        Material trimM = Mat("JerseyTrim_" + st.team, st.trim, false, 0.2f);
        Material shortsM = MatPBR("Shorts_" + st.team, st.shorts, 0.15f, "r_fabric", 0f, 0.4f);
        Material sockM = Mat("Socks_" + st.team, st.socks, false, 0.1f);
        Material shoeM = Mat("KidShoe", new Color(0.1f, 0.1f, 0.12f), false, 0.5f);
        Material soleM = Mat("KidSole", new Color(0.9f, 0.9f, 0.88f), false, 0.3f);
        Material eyesM = Mat("KidEyesSimple", new Color(0.04f, 0.03f, 0.03f), false, 0.9f);
        Material shineM = Mat("KidEyeShine", new Color(1f, 1f, 1f), true);
        Material mouthM = Mat("KidMouthSimple", Color.Lerp(st.skin, new Color(0.25f, 0.08f, 0.07f), 0.7f), false, 0.3f);
        Material goldM = Mat("ShirtGold", new Color(0.95f, 0.78f, 0.3f), false, 0.45f);
        string mk = "Kid_" + id + "_";

        Transform hips = Child(model.transform, "Hips", V3(MeshGen.KidHips));
        MeshPart("Shorts", hips, Vector3.zero, p["Pelvis"], "Kid_Pelvis", shortsM, true);
        Transform torso = Child(hips, "Torso", V3(MeshGen.KidTorso));
        MeshPart("Jersey", torso, Vector3.zero, p["Torso"], "Kid_Torso", shirtM, true);
        MeshPart("Collar", torso, Vector3.zero, p["Trim"], "Kid_Collar", trimM, false);
        MeshPart("Neck", torso, Vector3.zero, p["Neck"], "Kid_Neck", skinM, true);
        if (p["BackText"].T.Count > 0) MeshPart("Name And Number", torso, Vector3.zero, p["BackText"], mk + "BackText", goldM, false);

        Transform head = Child(torso, "Head", V3(MeshGen.KidHead));
        MeshPart("Face", head, Vector3.zero, p["Head"], "Kid_Head", skinM, true);
        MeshPart("Hair", head, Vector3.zero, p["Hair"], mk + "Hair", hairM, true);
        MeshPart("Eyes", head, Vector3.zero, p["Eyes"], "Kid_Eyes", eyesM, false);
        MeshPart("Eye Shine", head, Vector3.zero, p["Shine"], "Kid_Shine", shineM, false);
        MeshPart("Mouth", head, Vector3.zero, p["Mouth"], "Kid_Mouth", mouthM, false);

        float[] sh = MeshGen.KidShoulder, th = MeshGen.KidThigh;
        Transform[] upper = new Transform[2], fore = new Transform[2], thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float sd = i == 0 ? -1f : 1f;
            string side = i == 0 ? " L" : " R";
            upper[i] = Child(torso, "Upper Arm" + side, new Vector3(sh[0] * sd, sh[1], sh[2]));
            MeshPart("Sleeve", upper[i], Vector3.zero, p["Sleeve"], "Kid_Sleeve", shirtM, true);
            MeshPart("Cuff", upper[i], Vector3.zero, p["Cuff"], "Kid_Cuff", trimM, false);
            MeshPart("Arm", upper[i], Vector3.zero, p["UpperArm"], "Kid_UpperArm", skinM, true);
            fore[i] = Child(upper[i], "Forearm" + side, V3(MeshGen.KidElbow));
            MeshPart("Forearm And Hand", fore[i], Vector3.zero, p["Forearm"], "Kid_Forearm", skinM, true);

            thigh[i] = Child(hips, "Thigh" + side, new Vector3(th[0] * sd, th[1], th[2]));
            MeshPart("Shorts Leg", thigh[i], Vector3.zero, p["ShortsLeg"], "Kid_ShortsLeg", shortsM, true);
            MeshPart("Thigh", thigh[i], Vector3.zero, p["Thigh"], "Kid_Thigh", skinM, true);
            shin[i] = Child(thigh[i], "Shin" + side, V3(MeshGen.KidKnee));
            MeshPart("Shin", shin[i], Vector3.zero, p["Shin"], "Kid_Shin", skinM, true);
            MeshPart("Sock", shin[i], Vector3.zero, p["Sock"], "Kid_Sock", sockM, true);
            foot[i] = Child(shin[i], "Foot" + side, V3(MeshGen.KidAnkle));
            MeshPart("Boot", foot[i], Vector3.zero, p["Shoe"], "Kid_Shoe", shoeM, true);
            MeshPart("Sole", foot[i], Vector3.zero, p["Sole"], "Kid_Sole", soleM, true);
        }

        KidAnim anim = k.AddComponent<KidAnim>();
        anim.model = model.transform; anim.hips = hips; anim.torso = torso; anim.head = head;
        anim.upperArmL = upper[0]; anim.upperArmR = upper[1]; anim.forearmL = fore[0]; anim.forearmR = fore[1];
        anim.thighL = thigh[0]; anim.thighR = thigh[1]; anim.shinL = shin[0]; anim.shinR = shin[1]; anim.footL = foot[0]; anim.footR = foot[1];
        return anim;
    }

    // ---------------- the Hale house ----------------
    static void BuildHaleHouse(Transform r, IntroCutscene cut, System.Random rnd)
    {
        Material brick = MatPBR("HaleBrick", new Color(0.5f, 0.45f, 0.45f), 0.1f, "r_brick", 0f, 1.1f);
        Material conc = ConcreteMat();
        Material roofM = MembraneMat();
        Material boards = MatPBR("HaleBoards", new Color(0.62f, 0.56f, 0.5f), 0.08f, "r_wood");
        Material darkGlass = Mat("HaleGlass", new Color(0.02f, 0.025f, 0.03f), false, 0.85f);
        Material winOff = Mat("HaleWindowDark", new Color(0.03f, 0.03f, 0.035f), false, 0.7f);
        Material winOn = Mat("HaleWindowLit", new Color(0.9f, 0.55f, 0.25f), true);
        Material iron = Mat("WroughtIron", new Color(0.04f, 0.04f, 0.045f), false, 0.4f);
        Material dirt = Mat("DeadYard", new Color(0.16f, 0.13f, 0.1f), false, 0.05f);
        Material bark = MatPBR("DeadBark", new Color(0.35f, 0.3f, 0.27f), 0.05f, "r_wood");

        const float x0 = 24f, x1 = 34f, z0 = -6f, z1 = 6f, H = 9.6f;
        // yard
        Box("Dead Yard", r, new Vector3(22f, -0.005f, 0f), new Vector3(4f, 0.02f, 14f), dirt);
        Box("Dead Yard", r, new Vector3(29f, -0.005f, 0f), new Vector3(14f, 0.02f, 16f), dirt);
        // the house: three floors of dark brick, a flat roof with a low wall
        RBox("Hale House", r, new Vector3((x0 + x1) / 2f, H / 2f, 0f), new Vector3(x1 - x0, H, z1 - z0), brick, 0.95f);
        RBox("Roof", r, new Vector3((x0 + x1) / 2f, H + 0.02f, 0f), new Vector3(x1 - x0 - 0.2f, 0.04f, z1 - z0 - 0.2f), roofM, 3f);
        RBox("Parapet", r, new Vector3(x0 + 0.15f, H + 0.5f, 0f), new Vector3(0.3f, 1f, z1 - z0), brick, 0.95f);
        RBox("Parapet", r, new Vector3(x1 - 0.15f, H + 0.5f, 0f), new Vector3(0.3f, 1f, z1 - z0), brick, 0.95f);
        RBox("Parapet", r, new Vector3((x0 + x1) / 2f, H + 0.5f, z0 + 0.15f), new Vector3(x1 - x0, 1f, 0.3f), brick, 0.95f);
        RBox("Parapet", r, new Vector3((x0 + x1) / 2f, H + 0.5f, z1 - 0.15f), new Vector3(x1 - x0, 1f, 0.3f), brick, 0.95f);
        RBox("Coping", r, new Vector3(x0 + 0.15f, H + 1.05f, 0f), new Vector3(0.45f, 0.1f, z1 - z0 + 0.1f), conc, 1f);
        RBox("Chimney", r, new Vector3(31.5f, H + 1.6f, -4f), new Vector3(1.2f, 3.2f, 1.2f), brick, 0.95f);
        RBox("Stair Hut", r, new Vector3(32.5f, H + 1.3f, 4f), new Vector3(2f, 2.6f, 2f), brick, 0.95f);
        // the laundry on the roof (you will see it again)
        Material wire = Mat("Wire", new Color(0.08f, 0.08f, 0.08f));
        Box("Line Post", r, new Vector3(27f, H + 1.2f, -3.5f), new Vector3(0.08f, 2.4f, 0.08f), WoodMat());
        Box("Line Post", r, new Vector3(27f, H + 1.2f, 3.5f), new Vector3(0.08f, 2.4f, 0.08f), WoodMat());
        Box("Washing Line", r, new Vector3(27f, H + 2.3f, 0f), new Vector3(0.015f, 0.015f, 7f), wire);
        for (int k = 0; k < 3; k++)
        {
            Transform hang = Child(r, "Sheet", new Vector3(27f, H + 2.3f, -2.3f + k * 2.3f));
            Geo g = MeshGen.Cloth(1.3f, 1.35f, 1.3f, 2.5f, 0.05f, 900 + k, 1.4f);
            MeshPart("Cloth", hang, Vector3.zero, g, "Cloth_HaleRoof_" + k, k == 1 ? Mat("ClothBloody", new Color(0.9f, 0.88f, 0.84f), false, 0.08f, "r_fabricblood") : ClothMat(k), true);
        }

        // windows: dark, some boarded up, one broken; the top-left one will light up
        float[] wz = { -3.2f, 0f, 3.2f };
        for (int fl = 0; fl < 3; fl++)
            foreach (float z in wz)
            {
                float y = 1.6f + fl * 3.2f;
                if (fl == 0 && z == 0f) continue;          // the front door is here
                Vector3 wp = new Vector3(x0 - 0.03f, y, z);
                bool special = fl == 2 && z < -1f;
                GameObject w = Box("Window", r, wp, new Vector3(0.06f, 1.5f, 1.1f), special ? winOff : darkGlass);
                if (special)
                {
                    cut.haleWindow = w.GetComponent<Renderer>();
                    cut.haleWindowOn = winOn; cut.haleWindowOff = winOff;
                    cut.haleWindowPos = new Vector3(x0, y, z);
                    Light l = AddLight(r, "Window Light", LightType.Point, new Color(1f, 0.55f, 0.25f), 1.6f, 6f, new Vector3(x0 - 0.8f, y, z));
                    l.enabled = false;
                    cut.haleWindowLight = l;
                }
                Box("Sill", r, wp + new Vector3(-0.08f, -0.8f, 0), new Vector3(0.2f, 0.08f, 1.3f), conc);
                Box("Lintel", r, wp + new Vector3(-0.05f, 0.82f, 0), new Vector3(0.14f, 0.14f, 1.3f), conc);
                if (!special && rnd.NextDouble() < 0.6)
                    for (int b = 0; b < 3; b++)
                        PrimR(PrimitiveType.Cube, "Board", r, wp + new Vector3(-0.07f, -0.45f + b * 0.45f, 0), new Vector3(0.04f, 0.18f, 1.35f),
                            new Vector3((float)(rnd.NextDouble() - 0.5) * 22f, 0, 0), boards);
            }
        // front door and a sagging porch
        Box("Front Door", r, new Vector3(x0 - 0.04f, 1.15f, 0f), new Vector3(0.08f, 2.3f, 1.2f), boards);
        RBox("Porch Floor", r, new Vector3(x0 - 1f, 0.15f, 0f), new Vector3(2f, 0.3f, 3.2f), boards, 0.75f);
        for (int sd = -1; sd <= 1; sd += 2)
            Box("Porch Post", r, new Vector3(x0 - 1.85f, 1.4f, 1.45f * sd), new Vector3(0.14f, 2.5f, 0.14f), boards);
        PrimR(PrimitiveType.Cube, "Porch Roof", r, new Vector3(x0 - 1f, 2.75f, 0f), new Vector3(2.3f, 0.1f, 3.5f), new Vector3(0, 0, -12f), boards);
        Box("Porch Step", r, new Vector3(x0 - 2.3f, 0.08f, 0f), new Vector3(0.6f, 0.16f, 1.4f), conc);

        // iron fence with spikes, the gate hanging half open
        for (float z = -7f; z <= 7f; z += 0.22f)
        {
            if (Mathf.Abs(z) < 0.95f) continue;
            Box("Fence Bar", r, new Vector3(20f, 0.85f, z), new Vector3(0.035f, 1.7f, 0.035f), iron);
            PrimR(PrimitiveType.Cube, "Spike", r, new Vector3(20f, 1.74f, z), new Vector3(0.05f, 0.05f, 0.05f), new Vector3(45f, 0, 0), iron);
        }
        for (int sd = -1; sd <= 1; sd += 2)
        {
            Box("Fence Rail", r, new Vector3(20f, 1.5f, 4f * sd), new Vector3(0.04f, 0.04f, 6.1f), iron);
            Box("Fence Rail", r, new Vector3(20f, 0.25f, 4f * sd), new Vector3(0.04f, 0.04f, 6.1f), iron);
            Box("Gate Post", r, new Vector3(20f, 1f, 0.98f * sd), new Vector3(0.1f, 2f, 0.1f), iron);
        }
        Transform gate = Child(r, "Gate", new Vector3(20f, 0f, -0.9f));
        gate.localRotation = Quaternion.Euler(0, 55f, 0);
        for (float z = 0.1f; z < 0.9f; z += 0.2f) Box("Gate Bar", gate, new Vector3(0, 0.8f, z), new Vector3(0.03f, 1.55f, 0.03f), iron);
        Box("Gate Rail", gate, new Vector3(0, 1.45f, 0.45f), new Vector3(0.035f, 0.035f, 0.9f), iron);
        Box("Gate Rail", gate, new Vector3(0, 0.3f, 0.45f), new Vector3(0.035f, 0.035f, 0.9f), iron);

        // a dead tree in the front yard
        Vector3 tb = new Vector3(22f, 0f, -4.6f);
        MeshPart("Dead Tree", r, tb, MeshGen.Tube(new float[][] { new float[] { 0, 0, 0 }, new float[] { 0.1f, 1.8f, 0 }, new float[] { -0.1f, 3.4f, 0.1f }, new float[] { 0.2f, 4.6f, 0.2f } },
            new float[] { 0.22f, 0.16f, 0.1f, 0.04f }, 6, 10), "DeadTreeTrunk", bark, true);
        for (int k = 0; k < 6; k++)
        {
            float a = k * 1.05f, y = 2f + k * 0.4f, len = 1.6f - k * 0.15f;
            float cx = Mathf.Cos(a) * len, cz = Mathf.Sin(a) * len;
            MeshPart("Branch", r, tb, MeshGen.Tube(new float[][] { new float[] { 0, y, 0 }, new float[] { cx * 0.5f, y + 0.5f, cz * 0.5f }, new float[] { cx, y + 0.6f + (k % 2) * 0.3f, cz } },
                new float[] { 0.06f, 0.035f, 0.01f }, 4, 6), "DeadBranch" + k, bark, true);
        }
    }

    // a pitched tiled roof with its two triangle ends, ridge running along x
    static void GableRoof(Transform r, Vector3 baseC, float w, float d, Material tiles, Material wall, string key)
    {
        const float pitch = 32f;
        float rise = d / 2f * Mathf.Tan(pitch * Mathf.Deg2Rad);
        float slab = d / 2f / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.35f;
        for (int sd = -1; sd <= 1; sd += 2)
            PrimR(PrimitiveType.Cube, "Roof", r, baseC + new Vector3(0, rise / 2f + 0.08f, sd * d / 4f), new Vector3(w + 0.4f, 0.14f, slab), new Vector3(pitch * sd, 0, 0), tiles);
        Geo g = new Geo();
        for (int e = -1; e <= 1; e += 2)
        {
            float x = e * w / 2f;
            int s0 = g.N;
            g.Add(x, 0, -d / 2f, 0, 0); g.Add(x, 0, d / 2f, 1, 0); g.Add(x, rise, 0, 0.5f, 1);
            if (e > 0) g.Tri(s0, s0 + 2, s0 + 1); else g.Tri(s0, s0 + 1, s0 + 2);
        }
        MeshPart("Gable Ends", r, baseC, g, "Gable_" + Mathf.RoundToInt(w * 10) + "_" + Mathf.RoundToInt(d * 10), wall, true);
    }

    static void Tree(Transform r, Vector3 p, Material bark, Material leaves, System.Random rnd)
    {
        float h = 3.2f + (float)rnd.NextDouble() * 1.5f;
        Prim(PrimitiveType.Cylinder, "Tree Trunk", r, p + new Vector3(0, h / 2f, 0), new Vector3(0.25f, h / 2f, 0.25f), bark, false, false);
        for (int k = 0; k < 4; k++)
        {
            float s = 1.6f + (float)rnd.NextDouble() * 0.9f;
            Vector3 o = new Vector3((float)(rnd.NextDouble() - 0.5) * 1.4f, h + (float)rnd.NextDouble() * 1.2f, (float)(rnd.NextDouble() - 0.5) * 1.4f);
            Prim(PrimitiveType.Sphere, "Leaves", r, p + o, new Vector3(s, s * 0.85f, s), leaves, false, false);
        }
    }

    static void Car(Transform r, Vector3 p, System.Random rnd)
    {
        Material body = Mat("CarPaint", new Color(0.25f, 0.33f, 0.45f), false, 0.75f);
        Material glassM = Mat("CarGlass", new Color(0.05f, 0.06f, 0.08f), false, 0.95f);
        Material tyre = Mat("Tyre", new Color(0.03f, 0.03f, 0.03f), false, 0.2f);
        Material chrome = Mat("Chrome", new Color(0.8f, 0.8f, 0.8f), false, 0.9f);
        Box("Car Body", r, p + new Vector3(0, 0.55f, 0), new Vector3(4.2f, 0.65f, 1.75f), body);
        Box("Car Cabin", r, p + new Vector3(-0.2f, 1.1f, 0), new Vector3(2.3f, 0.55f, 1.6f), body);
        Box("Windscreen", r, p + new Vector3(0.97f, 1.1f, 0), new Vector3(0.05f, 0.5f, 1.5f), glassM);
        Box("Rear Window", r, p + new Vector3(-1.37f, 1.1f, 0), new Vector3(0.05f, 0.48f, 1.5f), glassM);
        for (int sd = -1; sd <= 1; sd += 2) Box("Side Windows", r, p + new Vector3(-0.2f, 1.12f, 0.81f * sd), new Vector3(2.1f, 0.42f, 0.03f), glassM);
        for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
            {
                PrimR(PrimitiveType.Cylinder, "Wheel", r, p + new Vector3(a * 1.35f, 0.34f, b * 0.85f), new Vector3(0.66f, 0.12f, 0.66f), new Vector3(90f, 0, 0), tyre);
                PrimR(PrimitiveType.Cylinder, "Hub", r, p + new Vector3(a * 1.35f, 0.34f, b * 0.92f), new Vector3(0.3f, 0.02f, 0.3f), new Vector3(90f, 0, 0), chrome);
            }
    }
}

// ---------------------------------------------------------------- the abandoned neighbourhood around the street
public static partial class HouseBuilder
{
    // places a run-down block of flats: concrete with broken and boarded windows, junk on the flat roof,
    // and sometimes a collapsed corner with rubble below
    static void RuinBlock(Transform r, Vector3 c, float w, float d, float h, System.Random rnd, Material facade, bool ruined)
    {
        Material roofM = ConcreteMat();
        Material rubble = MatPBR("Rubble", new Color(0.55f, 0.52f, 0.5f), 0.05f, "r_concrete");
        RBox("Abandoned Flats", r, c + new Vector3(0, h / 2f, 0), new Vector3(w, h, d), facade, 24f);
        RBox("Flat Roof", r, c + new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.3f, 0.3f, d + 0.3f), roofM, 3f);
        if (ruined)
        {
            // a broken top storey: some walls still standing, others gone
            for (int k = 0; k < 4; k++)
            {
                float px = c.x + ((float)rnd.NextDouble() - 0.5f) * w * 0.7f, pz = c.z + ((float)rnd.NextDouble() - 0.5f) * d * 0.7f;
                float ph = 1f + (float)rnd.NextDouble() * 2.5f;
                RBox("Broken Wall", r, new Vector3(px, h + ph / 2f, pz), new Vector3(1.5f + (float)rnd.NextDouble() * 3f, ph, 0.3f), facade, 24f);
            }
            for (int k = 0; k < 7; k++)
                PrimR(PrimitiveType.Cube, "Rubble", r, c + new Vector3(w * 0.5f + 0.8f + (float)rnd.NextDouble() * 2f, 0.3f, ((float)rnd.NextDouble() - 0.5f) * d),
                    Vector3.one * (0.5f + (float)rnd.NextDouble() * 1.1f), new Vector3((float)rnd.NextDouble() * 60f, (float)rnd.NextDouble() * 90f, (float)rnd.NextDouble() * 60f), rubble);
        }
        else if (rnd.NextDouble() < 0.5)
        {
            Prim(PrimitiveType.Cylinder, "Rusty Water Tank", r, c + new Vector3(w * 0.2f, h + 1.4f, 0), new Vector3(1.8f, 0.9f, 1.8f), MetalMat(), false, false);
            Box("Tank Stand", r, c + new Vector3(w * 0.2f, h + 0.45f, 0), new Vector3(1.4f, 0.6f, 1.4f), DarkMetalMat());
        }
        if (rnd.NextDouble() < 0.45) Box("Bent Antenna", r, c + new Vector3(-w * 0.25f, h + 2f, d * 0.2f), new Vector3(0.08f, 4f, 0.08f), DarkMetalMat());
    }

    static void BuildNeighborhood(Transform r, System.Random rnd)
    {
        Material facade = MatGlowTex("RuinFacade", "r_ruinwin", "r_ruinwin_e", new Color(1.2f, 1.2f, 1.2f));
        Material dry = Mat("DryWeeds", new Color(0.24f, 0.24f, 0.12f), false, 0.05f);
        Material weed = Mat("Weeds", new Color(0.18f, 0.26f, 0.1f), false, 0.05f);
        Material crack = Mat("RoadCrack", new Color(0.05f, 0.05f, 0.05f), false, 0.1f);
        Material bag = Mat("TrashBag", new Color(0.04f, 0.05f, 0.04f), false, 0.7f);
        Material cardboard = Mat("Cardboard", new Color(0.5f, 0.38f, 0.24f), false, 0.1f);
        Material rust = MatPBR("RustyMetal", new Color(0.6f, 0.38f, 0.25f), 0.25f, "r_metal", 0.4f, 0.8f);
        Material burnt = Mat("BurntPaint", new Color(0.09f, 0.07f, 0.06f), false, 0.15f);
        Material tyre = Mat("Tyre", new Color(0.03f, 0.03f, 0.03f), false, 0.2f);
        Material polewood = MatPBR("PoleWood", new Color(0.45f, 0.38f, 0.32f), 0.05f, "r_wood");
        Material wire = Mat("Wire", new Color(0.08f, 0.08f, 0.08f));
        Material brick = MatPBR("FactoryBrick", new Color(0.62f, 0.5f, 0.45f), 0.08f, "r_brick", 0f, 1f);
        Material dead = Mat("DeadLeaves", new Color(0.14f, 0.16f, 0.07f), false, 0.1f);
        Material shutter = MatPBR("RollShutter", new Color(0.55f, 0.55f, 0.58f), 0.3f, "r_metal", 0.5f, 0.6f);

        // dry, dead ground everywhere around
        Prim(PrimitiveType.Cube, "Dead Ground", r, new Vector3(0f, -0.09f, 0f), new Vector3(320f, 0.1f, 320f), dry, false, false);

        // ---------------- a second row of empty houses behind the first ----------------
        Material tilesOld = MatPBR("RoofTilesOld", new Color(0.5f, 0.33f, 0.28f), 0.1f, "r_brick", 0f, 0.8f);
        Material boards = MatPBR("HaleBoards", new Color(0.62f, 0.56f, 0.5f), 0.08f, "r_wood");
        Material darkWin = Mat("HaleGlass", new Color(0.02f, 0.025f, 0.03f), false, 0.85f);
        float[] hx = { -36f, -26f, -16f, -6f, 4f };
        int n = 0;
        foreach (float x in hx)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                n++;
                Material wall = MatPBR("PlasterOld" + (n % 3), new Color(0.6f + 0.08f * (n % 3), 0.57f, 0.5f), 0.05f, "r_concrete", 0f, 0.6f);
                float w = 8f, d = 7f, h = 5.2f + (float)rnd.NextDouble() * 1.2f;
                Vector3 hc = new Vector3(x + 1.5f, 0f, (21f + d / 2f) * sd);
                RBox("Empty House", r, hc + new Vector3(0, h / 2f, 0), new Vector3(w, h, d), wall, 1f);
                if (rnd.NextDouble() < 0.8) GableRoof(r, hc + new Vector3(0, h, 0), w, d, tilesOld, wall, "Old" + n);
                else RBox("Caved-in Roof", r, hc + new Vector3(0, h + 0.1f, 0), new Vector3(w * 0.6f, 0.2f, d * 0.5f), tilesOld, 1f);
                float fz = 21f * sd - 0.04f * sd;
                for (int k = -1; k <= 1; k += 2)
                    for (int fl = 0; fl < 2; fl++)
                    {
                        Vector3 wp = new Vector3(hc.x + k * 2.2f, 1.6f + fl * 2.5f, fz);
                        Box("Window", r, wp, new Vector3(1.2f, 1.3f, 0.06f), darkWin);
                        if (rnd.NextDouble() < 0.6)
                            for (int b = 0; b < 3; b++)
                                PrimR(PrimitiveType.Cube, "Board", r, wp + new Vector3(0, -0.4f + b * 0.4f, -0.05f * sd), new Vector3(1.35f, 0.17f, 0.04f),
                                    new Vector3(0, 0, ((float)rnd.NextDouble() - 0.5f) * 20f), boards);
                    }
            }

        // ---------------- the street ends at a block of empty shops and flats ----------------
        RuinBlock(r, new Vector3(-52f, 0f, 0f), 12f, 30f, 13f, rnd, facade, false);
        Box("Shop Shutter", r, new Vector3(-45.95f, 1.6f, -4f), new Vector3(0.1f, 3f, 5f), shutter);
        Box("Shop Shutter", r, new Vector3(-45.95f, 1.6f, 4f), new Vector3(0.1f, 3f, 5f), shutter);
        Box("Shop Sign", r, new Vector3(-45.9f, 3.6f, 0f), new Vector3(0.12f, 0.8f, 13f), Mat("FadedSign", new Color(0.45f, 0.18f, 0.12f), false, 0.2f));

        // ---------------- abandoned flats all around (none in the street, none too close to the Hale house) ----------------
        List<Rect> taken = new List<Rect> {
            new Rect(-47f, -29.5f, 89f, 59f),        // the street, its houses and the Hale house
            new Rect(-59f, -16f, 14f, 32f),         // the block at the end of the street
            new Rect(53f, -59f, 34f, 22f),          // the old factory
            new Rect(79f, -41f, 10f, 10f),          // its chimney
            new Rect(-46f, 42f, 12f, 12f) };        // the water tower
        int made = 0;
        for (int tries = 0; tries < 900 && made < 34; tries++)
        {
            float ang = (float)(rnd.NextDouble() * Mathf.PI * 2f);
            float rad = 38f + (float)rnd.NextDouble() * 40f;
            float cx = Mathf.Cos(ang) * rad * 1.15f, cz = Mathf.Sin(ang) * rad;
            float w = 10f + (float)rnd.NextDouble() * 12f, d = 9f + (float)rnd.NextDouble() * 8f;
            Rect rc = new Rect(cx - w / 2f - 3f, cz - d / 2f - 3f, w + 6f, d + 6f);
            bool clash = false;
            foreach (Rect t in taken) if (t.Overlaps(rc)) { clash = true; break; }
            if (clash) continue;
            taken.Add(rc);
            made++;
            float h = 9f + (float)(rnd.NextDouble() * rnd.NextDouble()) * 18f;
            if (cx > 38f && Mathf.Abs(cz) < 30f) h += 6f;                    // tall ones behind the Hale house, dark against the sunset
            RuinBlock(r, new Vector3(cx, 0f, cz), w, d, h, rnd, facade, rnd.NextDouble() < 0.3);
            // overgrown bushes at the foot of the walls
            for (int k = 0; k < 3; k++)
            {
                float s = 1f + (float)rnd.NextDouble() * 1.4f;
                Prim(PrimitiveType.Sphere, "Bush", r, new Vector3(cx + ((float)rnd.NextDouble() - 0.5f) * w, s * 0.35f, cz + (d / 2f + 0.8f) * (rnd.NextDouble() < 0.5 ? -1 : 1)),
                    new Vector3(s * 1.4f, s * 0.8f, s), dead, false, false);
            }
        }

        // ---------------- an old factory with a tall chimney, and a water tower ----------------
        Vector3 fc = new Vector3(70f, 0f, -48f);
        RBox("Old Factory", r, fc + new Vector3(0, 5f, 0), new Vector3(30f, 10f, 18f), brick, 0.95f);
        for (int k = 0; k < 5; k++)
            PrimR(PrimitiveType.Cube, "Sawtooth Roof", r, fc + new Vector3(-12f + k * 6f, 11.2f, 0), new Vector3(6.2f, 0.25f, 18.4f), new Vector3(0, 0, 25f), rust);
        Vector3 ch = new Vector3(84f, 0f, -36f);
        GameObject chim = Prim(PrimitiveType.Cylinder, "Factory Chimney", r, ch + new Vector3(0, 16f, 0), new Vector3(2.6f, 16f, 2.6f), brick, false, false);
        for (int k = 0; k < 3; k++) Prim(PrimitiveType.Cylinder, "Chimney Band", r, ch + new Vector3(0, 10f + k * 9f, 0), new Vector3(2.75f, 0.25f, 2.75f), DarkMetalMat(), false, false);
        Vector3 wt = new Vector3(-40f, 0f, 48f);
        float[] lg = { -1.8f, 1.8f };
        foreach (float a in lg) foreach (float b in lg)
                PrimR(PrimitiveType.Cylinder, "Tower Leg", r, wt + new Vector3(a * 0.85f, 7f, b * 0.85f), new Vector3(0.3f, 7f, 0.3f), new Vector3(b * 3f, 0, -a * 3f), rust);
        Prim(PrimitiveType.Cylinder, "Water Tower Tank", r, wt + new Vector3(0, 16f, 0), new Vector3(6f, 2.6f, 6f), rust, false, false);
        Prim(PrimitiveType.Sphere, "Tank Roof", r, wt + new Vector3(0, 18.6f, 0), new Vector3(6.1f, 2.2f, 6.1f), rust, false, false);

        // ---------------- wooden power poles along the street with sagging wires ----------------
        float prevX = 0f; bool first = true;
        for (float x = -40f; x <= 2f; x += 14f)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 b = new Vector3(x, 0f, 6.8f * sd);
                float lean = ((float)rnd.NextDouble() - 0.5f) * 5f;
                PrimR(PrimitiveType.Cylinder, "Power Pole", r, b + new Vector3(0, 4.25f, 0), new Vector3(0.24f, 4.25f, 0.24f), new Vector3(lean, 0, 0), polewood);
                Box("Cross Arm", r, b + new Vector3(0, 7.9f, 0), new Vector3(0.12f, 0.12f, 1.6f), polewood);
                if (!first)
                    for (int wi = -1; wi <= 1; wi += 2)
                    {
                        // each wire: two straight pieces dipping in the middle
                        Vector3 a = new Vector3(prevX, 7.95f, 6.8f * sd + wi * 0.7f), e = new Vector3(x, 7.95f, 6.8f * sd + wi * 0.7f);
                        Vector3 mid = (a + e) * 0.5f + new Vector3(0, -0.7f, 0);
                        WireSeg(r, a, mid, wire); WireSeg(r, mid, e, wire);
                    }
            }
            prevX = x; first = false;
        }

        // ---------------- the street falls apart: cracks, potholes, weeds, rubbish ----------------
        for (int k = 0; k < 40; k++)
        {
            float x = -38f + (float)rnd.NextDouble() * 56f, z = ((float)rnd.NextDouble() - 0.5f) * 7.4f;
            PrimR(PrimitiveType.Cube, "Crack", r, new Vector3(x, 0.012f, z), new Vector3(0.6f + (float)rnd.NextDouble() * 2f, 0.004f, 0.03f), new Vector3(0, (float)rnd.NextDouble() * 180f, 0), crack);
        }
        for (int k = 0; k < 6; k++)
        {
            float x = -36f + (float)rnd.NextDouble() * 30f, z = ((float)rnd.NextDouble() - 0.5f) * 6f;
            Prim(PrimitiveType.Cylinder, "Pothole", r, new Vector3(x, 0.011f, z), new Vector3(0.6f + (float)rnd.NextDouble() * 0.5f, 0.003f, 0.5f + (float)rnd.NextDouble() * 0.4f), crack, false, false);
        }
        for (int k = 0; k < 70; k++)
        {
            float x = -40f + (float)rnd.NextDouble() * 60f;
            float z = (rnd.NextDouble() < 0.5 ? -1f : 1f) * (4.05f + (float)rnd.NextDouble() * 0.2f);
            if (rnd.NextDouble() < 0.3) z = (rnd.NextDouble() < 0.5 ? -1f : 1f) * (6.5f + (float)rnd.NextDouble() * 0.5f);
            float s = 0.15f + (float)rnd.NextDouble() * 0.25f;
            Prim(PrimitiveType.Sphere, "Weeds", r, new Vector3(x, s * 0.4f, z), new Vector3(s, s * 1.2f, s), rnd.NextDouble() < 0.5 ? weed : dry, false, false);
        }
        float[][] trash = { new float[] { -24f, 5.6f }, new float[] { -23.4f, 5.9f }, new float[] { -9f, -5.8f }, new float[] { 1.5f, 5.7f }, new float[] { 19f, -5.6f }, new float[] { -33f, -5.9f } };
        foreach (float[] t in trash)
        {
            Prim(PrimitiveType.Sphere, "Rubbish Bag", r, new Vector3(t[0], 0.4f, t[1]), new Vector3(0.6f, 0.55f, 0.55f), bag, false, false);
            PrimR(PrimitiveType.Cube, "Cardboard Box", r, new Vector3(t[0] + 0.5f, 0.35f, t[1] + 0.2f), new Vector3(0.5f, 0.45f, 0.5f), new Vector3(0, (float)rnd.NextDouble() * 60f, 8f), cardboard);
        }
        // a burned-out car at the far end of the street
        Vector3 bc = new Vector3(-34f, 0f, 3.2f);
        Box("Burnt Car", r, bc + new Vector3(0, 0.5f, 0), new Vector3(4f, 0.6f, 1.7f), burnt);
        Box("Burnt Roof", r, bc + new Vector3(-0.2f, 1.05f, 0), new Vector3(2.1f, 0.06f, 1.55f), rust);
        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
                Box("Pillar", r, bc + new Vector3(-0.2f + a * 1f, 0.95f, b * 0.75f), new Vector3(0.08f, 0.5f, 0.08f), burnt);
        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
                PrimR(PrimitiveType.Cylinder, "Rim", r, bc + new Vector3(a * 1.3f, 0.2f, b * 0.82f), new Vector3(0.38f, 0.1f, 0.38f), new Vector3(90f, 0, 0), rust);
        // rusty barrels and old tyres by the Hale house fence
        for (int k = 0; k < 3; k++)
            Prim(PrimitiveType.Cylinder, "Rusty Barrel", r, new Vector3(19.3f, 0.45f, -6.2f + k * 0.65f), new Vector3(0.58f, 0.45f, 0.58f), rust, false, false);
        for (int k = 0; k < 3; k++)
            PrimR(PrimitiveType.Cylinder, "Old Tyre", r, new Vector3(18.8f, 0.12f + k * 0.2f, 6.3f), new Vector3(0.65f, 0.1f, 0.65f), new Vector3(0, k * 20f, 4f), tyre);
    }

    static void WireSeg(Transform r, Vector3 a, Vector3 b, Material m)
    {
        Vector3 d = b - a;
        GameObject g = Prim(PrimitiveType.Cylinder, "Wire", r, (a + b) * 0.5f, new Vector3(0.025f, d.magnitude / 2f, 0.025f), m, false, false);
        g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
    }
}
