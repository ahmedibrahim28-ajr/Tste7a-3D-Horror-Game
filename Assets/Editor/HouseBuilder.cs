using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;

// Builds the whole haunted house ONCE as real objects in the scene.
// After that you can move / delete / duplicate anything by hand.
public static partial class HouseBuilder
{
    const float T = 1.5f;   // one tile = 1.5 m
    static Dictionary<string, Material> mats = new Dictionary<string, Material>();

    // ------------------------------------------------------------------
    //  Floor plan: a grid of tiles. Letters mean:
    //  # wall   . floor   S start   D stairs door   U stairs   C cat
    //  b battery   W wardrobe/crate (hide)   T table (hide)   B bed (search)
    //  K haunted rocking chair   R drawers/box (search)   L chandelier   P symbol panel   Y laundry   O ball
    //  Roof only:  J rotten boards (trap: you fall back to the 2nd floor)   j old boards that look the same but hold
    //              I glass skylight   V air-conditioning box   Q water tank
    // ------------------------------------------------------------------
    class Plan
    {
        public const int W = 16, H = 11;
        public char[,] g = new char[W, H];
        public string name;
        public bool cat, roof;

        public Plan(string n)
        {
            name = n;
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) g[x, y] = '#';
        }
        public void Rect(int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) g[x, y] = '.';
        }
        public void Set(int x, int y, char c) { g[x, y] = c; }
        public bool IsFloor(int x, int y)
        {
            return x >= 0 && y >= 0 && x < W && y < H && g[x, y] != '#';
        }
    }

    // The house is built like a real house: a hallway in the middle, small rooms on both sides.
    // One tile is 1.5 m, so a room of 3 x 3 tiles is about 4.5 x 4.5 m.
    static void Doors(Plan p, params int[] xy)
    {
        for (int i = 0; i < xy.Length; i += 2) p.Set(xy[i], xy[i + 1], 'o');
    }

    static Plan PlanGround()
    {
        Plan p = new Plan("GROUND FLOOR");
        p.cat = true;
        p.Rect(1, 5, 12, 5);                                   // hallway
        p.Rect(1, 1, 3, 3); p.Rect(5, 1, 7, 3); p.Rect(9, 1, 11, 3);   // kitchen, dining room, study
        p.Rect(1, 7, 7, 9); p.Rect(9, 7, 11, 9);               // living room, bedroom
        Doors(p, 2, 4, 6, 4, 10, 4, 2, 6, 6, 6, 10, 6, 4, 2, 8, 2, 8, 8);

        p.Set(1, 5, 'S'); p.Set(3, 5, 'b'); p.Set(9, 5, 'L');
        p.Set(12, 5, 'C'); p.Set(13, 5, 'D'); p.Set(14, 5, 'U');

        // kitchen
        p.Set(1, 1, 'Z'); p.Set(2, 1, 'Z'); p.Set(1, 3, 'R'); p.Set(3, 3, 'E'); p.Set(3, 1, 'R');
        // dining room
        p.Set(6, 2, 'T'); p.Set(5, 1, 'W'); p.Set(7, 1, 'G'); p.Set(6, 1, 'E'); p.Set(7, 3, 'R');
        // study
        p.Set(10, 1, 'H'); p.Set(11, 1, 'H'); p.Set(9, 3, 'R'); p.Set(11, 3, 'K'); p.Set(11, 2, 'R');
        // living room
        p.Set(1, 7, 'W'); p.Set(1, 9, 'K'); p.Set(3, 9, 'F'); p.Set(5, 9, 'F'); p.Set(7, 9, 'H'); p.Set(5, 8, 'L'); p.Set(3, 8, 'g'); p.Set(7, 7, 'R');
        // bedroom
        p.Set(9, 7, 'W'); p.Set(11, 7, 'R'); p.Set(10, 9, 'B'); p.Set(9, 9, 'N'); p.Set(11, 9, 'E');
        return p;
    }

    static Plan PlanSecond()
    {
        Plan p = new Plan("SECOND FLOOR");
        p.Rect(1, 5, 12, 5);                                   // hallway
        p.Rect(1, 1, 3, 3); p.Rect(5, 1, 11, 3);               // bathroom, master bedroom
        p.Rect(1, 7, 3, 9); p.Rect(5, 7, 7, 9); p.Rect(9, 7, 11, 9);   // kid's room, library, panel room
        Doors(p, 2, 4, 6, 4, 10, 4, 2, 6, 6, 6, 10, 6, 4, 8, 8, 8);

        p.Set(1, 5, 'S'); p.Set(5, 5, 'L');
        p.Set(13, 5, 'D'); p.Set(14, 5, 'U');

        // bathroom
        p.Set(1, 1, 'X'); p.Set(3, 1, 'R'); p.Set(2, 1, 'Z');
        // master bedroom
        p.Set(8, 1, 'B'); p.Set(7, 1, 'N'); p.Set(9, 1, 'N'); p.Set(5, 1, 'W'); p.Set(11, 1, 'R');
        p.Set(11, 3, 'K'); p.Set(8, 3, 'F'); p.Set(10, 2, 'L');
        // kid's room
        p.Set(1, 9, 'B'); p.Set(1, 7, 'W'); p.Set(3, 9, 'R'); p.Set(3, 7, 'E');
        // library
        p.Set(5, 9, 'H'); p.Set(6, 9, 'H'); p.Set(7, 9, 'H'); p.Set(5, 7, 'W'); p.Set(7, 7, 'K');
        // panel room
        p.Set(11, 8, 'P'); p.Set(9, 7, 'R'); p.Set(9, 9, 'R'); p.Set(11, 7, 'W');
        // more places to search: the roof door has three locks, so two keys are hidden on this floor
        p.Set(1, 3, 'R'); p.Set(5, 3, 'R'); p.Set(10, 9, 'R');
        return p;
    }

    // The roof is built for play: a glass skylight blocks the way straight out of the start, so you must go round it,
    // chimneys, an AC box and water tanks split the roof into lanes, and two laundry curtains hide the ball.
    // Rotten patches of boards (J) sit on the most tempting short cuts - the gap in the laundry, the middle lane
    // and the tile right in front of the ball. Harmless patches (j) look exactly the same, so the only tell is
    // the creaking of rotten wood when you come close. A safe way always exists (the cat knows it).
    static Plan PlanRoof()
    {
        Plan p = new Plan("THE ROOF");
        p.roof = true;
        p.Rect(1, 1, 14, 9);

        // tall brick chimneys
        int[] chim = { 5, 2, 5, 3, 5, 7, 5, 8, 11, 8, 11, 9, 11, 1, 11, 2 };
        for (int i = 0; i < chim.Length; i += 2) p.Set(chim[i], chim[i + 1], '#');
        // a long glass skylight right in front of the start
        for (int y = 4; y <= 6; y++) p.Set(4, y, 'I');
        // air-conditioning boxes and water tanks
        p.Set(7, 7, 'V'); p.Set(7, 8, 'V'); p.Set(9, 1, 'Q'); p.Set(9, 2, 'Q');
        // laundry: a curtain with a tempting gap in the middle, and a curtain in front of the ball
        for (int y = 1; y <= 9; y++) if (y != 5) p.Set(8, y, 'Y');
        for (int y = 2; y <= 8; y++) p.Set(12, y, 'Y');

        p.Set(1, 5, 'S'); p.Set(14, 5, 'O');
        p.Set(1, 1, 'W'); p.Set(1, 9, 'W'); p.Set(14, 7, 'W');                                  // hiding places
        p.Set(3, 1, 'R'); p.Set(3, 9, 'R'); p.Set(14, 1, 'R'); p.Set(14, 9, 'R'); p.Set(10, 9, 'R');   // trunks

        // rotten boards that give way...
        int[] traps = { 2, 7, 3, 3, 6, 5, 8, 5, 6, 9, 9, 6, 10, 4, 13, 5, 12, 9, 7, 2 };
        for (int i = 0; i < traps.Length; i += 2) p.Set(traps[i], traps[i + 1], 'J');
        // ...and old patches that look the same but hold your weight
        int[] fakes = { 2, 3, 6, 6, 9, 8, 10, 6, 13, 3, 2, 1 };
        for (int i = 0; i < fakes.Length; i += 2) p.Set(fakes[i], fakes[i + 1], 'j');
        return p;
    }

    // The safe way from the start to the ball for the guide cat: never over any board patch, furniture or obstacle,
    // and it avoids walking through laundry when it can. Returns only the corners, in the floor's own space.
    static Vector3[] SafeCatPath(Plan p)
    {
        Vector2Int start = new Vector2Int(-1, -1), goal = new Vector2Int(-1, -1);
        for (int x = 0; x < Plan.W; x++)
            for (int y = 0; y < Plan.H; y++)
            {
                if (p.g[x, y] == 'S') start = new Vector2Int(x, y);
                if (p.g[x, y] == 'O') goal = new Vector2Int(x, y);
            }
        if (start.x < 0 || goal.x < 0) return new Vector3[0];

        const string blocked = "#VQIWRJj";
        int[,] dist = new int[Plan.W, Plan.H];
        Vector2Int[,] prev = new Vector2Int[Plan.W, Plan.H];
        for (int x = 0; x < Plan.W; x++) for (int y = 0; y < Plan.H; y++) dist[x, y] = int.MaxValue;
        dist[start.x, start.y] = 0;
        List<Vector2Int> open = new List<Vector2Int> { start };
        Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        while (open.Count > 0)
        {
            int bi = 0;
            for (int i = 1; i < open.Count; i++) if (dist[open[i].x, open[i].y] < dist[open[bi].x, open[bi].y]) bi = i;
            Vector2Int c = open[bi];
            open.RemoveAt(bi);
            if (c == goal) break;
            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if (!p.IsFloor(n.x, n.y)) continue;
                char ch = p.g[n.x, n.y];
                if (blocked.IndexOf(ch) >= 0) continue;
                int nd = dist[c.x, c.y] + (ch == 'Y' ? 3 : 1);
                if (nd < dist[n.x, n.y]) { dist[n.x, n.y] = nd; prev[n.x, n.y] = c; if (!open.Contains(n)) open.Add(n); }
            }
        }
        if (dist[goal.x, goal.y] == int.MaxValue) { Debug.LogWarning("Roof: no safe way to the ball!"); return new Vector3[0]; }

        List<Vector2Int> tiles = new List<Vector2Int>();
        for (Vector2Int c = goal; ; c = prev[c.x, c.y]) { tiles.Add(c); if (c == start) break; }
        tiles.Reverse();
        tiles.RemoveAt(tiles.Count - 1);              // the cat stops next to the ball, not on it

        List<Vector3> corners = new List<Vector3>();
        for (int i = 0; i < tiles.Count; i++)
        {
            bool corner = i == 0 || i == tiles.Count - 1 || (tiles[i] - tiles[i - 1]) != (tiles[i + 1] - tiles[i]);
            if (corner) corners.Add(new Vector3(tiles[i].x * T, 0f, tiles[i].y * T));
        }
        return corners.ToArray();
    }

    // ------------------------------------------------------------------
    [MenuItem("Tste7a/Build Game")]
    public static void Build()
    {
        mats.Clear();
        texCache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupWorld();

        Plan[] plans = { PlanGround(), PlanSecond(), PlanRoof() };
        LevelInfo[] levels = new LevelInfo[3];
        for (int i = 0; i < 3; i++)
            levels[i] = BuildFloor(plans[i], i, new Vector3(i * 100f, 0, 0));   // floors sit side by side

        PlayerController player = CreatePlayer(levels[0].playerStart);

        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.player = player;
        gm.levels = levels;
        gm.moonLight = roofMoon;
        gm.roofSky = roofSkyMat;

        // the opening scene: the street football final at sunset
        gm.intro = BuildStreet();
        gm.streetSun = introSun;
        gm.streetSky = introSky;

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        const string scenePath = "Assets/Scenes/Tste7a.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        // the game's name and version (shown on the game window and in the built game), and the scene to build
        PlayerSettings.productName = GameManager.GameTitle;
        PlayerSettings.bundleVersion = GameManager.Version;
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(scenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log(GameManager.GameTitle + " " + GameManager.Version + " built! Look at the Hierarchy: Floor 1, Floor 2, Roof. Press Play to test.");
    }

    static void SetupWorld()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.03f, 0.032f, 0.045f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.045f;
        RenderSettings.fogColor = new Color(0.01f, 0.012f, 0.02f);
    }

    // ---------------- player ----------------
    static PlayerController CreatePlayer(Transform start)
    {
        GameObject p = new GameObject("Player");
        p.transform.position = start.position;
        p.transform.rotation = start.rotation;
        CharacterController cc = p.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0, 0.9f, 0);
        PlayerController pc = p.AddComponent<PlayerController>();

        GameObject camObj = new GameObject("Camera");
        camObj.tag = "MainCamera";
        camObj.transform.SetParent(p.transform, false);
        camObj.transform.localPosition = new Vector3(0, 1.6f, 0);
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
        cam.fieldOfView = 70;
        cam.nearClipPlane = 0.05f;
        camObj.AddComponent<AudioListener>();
        pc.cam = camObj.transform;

        // a real flashlight: narrow bright beam from your hand that casts shadows
        Light flash = AddLight(camObj.transform, "Flashlight Light", LightType.Spot, new Color(1f, 0.95f, 0.8f), 4f, 22f, new Vector3(0.22f, -0.18f, 0.4f));
        flash.spotAngle = 48f;
        flash.shadows = LightShadows.Soft;
        flash.shadowStrength = 0.95f;
        flash.intensity = 0f;
        pc.flashlight = flash;

        // the flashlight you hold in your hand (only the device; the light above is unchanged)
        MakeFlashlightModel(camObj.transform, flash);

        // tiny glow so you are never in 100% black
        AddLight(p.transform, "Tiny Glow", LightType.Point, new Color(0.6f, 0.65f, 1f), 0.25f, 3f, new Vector3(0, 1.5f, 0));
        return pc;
    }

    // ---------------- one floor ----------------
    static LevelInfo BuildFloor(Plan p, int index, Vector3 origin)
    {
        GameObject rootGo = new GameObject("Floor " + (index + 1) + " - " + p.name);
        rootGo.transform.position = origin;
        LevelInfo info = rootGo.AddComponent<LevelInfo>();
        info.floorName = p.name;
        info.tilesX = Plan.W;
        info.tilesY = Plan.H;
        info.hasCat = p.cat;
        info.isRoof = p.roof;

        Transform walls = Folder("Walls", rootGo.transform);
        walls.gameObject.AddComponent<BlocksGhost>();
        Transform floors = Folder("Floor", rootGo.transform);
        Transform ceilings = Folder("Ceiling", rootGo.transform);
        Transform stuff = Folder("Furniture", rootGo.transform);
        Transform laundry = null;
        if (p.roof) { laundry = Folder("Laundry", rootGo.transform); info.laundryParent = laundry; }

        SetupFloorMaterials(p);
        Material ceilM = Mat("CeilingT", new Color(0.7f, 0.68f, 0.65f), false, 0.05f, "ceiling");

        List<Interactable> searches = new List<Interactable>();
        string answer = RandomAnswer();

        for (int x = 0; x < Plan.W; x++)
        {
            for (int y = 0; y < Plan.H; y++)
            {
                char c = p.g[x, y];
                Vector3 pos = new Vector3(x * T, 0, y * T);

                if (c == '#')
                {
                    if (p.roof) MakeRoofWallReal(p, x, y, walls, pos);
                    else MakeWallTile(p, x, y, walls, pos);
                    continue;
                }

                if (c != 'J')      // a rotten patch brings its own boards (with nothing under them)
                {
                    GameObject fl = Prim(PrimitiveType.Cube, "Floor", floors, pos + new Vector3(0, -0.5f, 0), new Vector3(T, 1f, T), floorMats[RoomAt(x, y)], true, true);
                    if (p.roof) UVBox(fl, 3f);    // roofing felt in real size: one roll is a metre wide
                }
                if (!p.roof)
                    Prim(PrimitiveType.Cube, "Ceiling", ceilings, pos + new Vector3(0, 3.1f, 0), new Vector3(T, 0.2f, T), ceilM, false, true);

                switch (c)
                {
                    case 'S':
                        GameObject start = new GameObject("PlayerStart");
                        start.transform.SetParent(rootGo.transform, false);
                        start.transform.localPosition = pos;
                        start.transform.localRotation = Quaternion.Euler(0, 90, 0);
                        info.playerStart = start.transform;
                        break;
                    case 'b': MakeBattery(stuff, pos); break;
                    case 'W': MakeHideout(p, x, y, stuff, pos, p.roof); break;
                    case 'T': MakeTable(stuff, pos); break;
                    case 'B': searches.Add(MakeBed(p, x, y, stuff, pos)); break;
                    case 'R': searches.Add(MakeBox(p, x, y, stuff, pos, p.roof)); break;
                    case 'L': MakeChandelier(stuff, pos); break;
                    case 'K': MakeRockingChair(p, x, y, stuff, pos); break;
                    case 'o': MakeDoorway(p, x, y, stuff, pos); break;
                    case 'H': MakeBookshelf(p, x, y, stuff, pos); break;
                    case 'F': MakeSofa(p, x, y, stuff, pos); break;
                    case 'N': MakeNightstand(p, x, y, stuff, pos); break;
                    case 'G': MakeClock(p, x, y, stuff, pos); break;
                    case 'X': MakeBathtub(p, x, y, stuff, pos); break;
                    case 'Z': MakeCounter(p, x, y, stuff, pos); break;
                    case 'E': MakeChair(stuff, pos); break;
                    case 'g': MakeRug(stuff, pos); break;
                    case 'P': MakePanel(p, x, y, stuff, pos, answer); break;
                    case 'Y': MakeLaundry(p, x, y, laundry, stuff, pos); break;
                    case 'C': MakeCat(stuff, pos); break;
                    case 'D': MakeDoor(walls, pos); break;
                    case 'U': info.stairsTrigger = MakeStairs(rootGo.transform, pos); break;
                    case 'O': MakeSoccerBall(stuff, pos); break;
                    case 'J': MakeBoardPatch(stuff, pos, x, y, true); break;
                    case 'j': MakeBoardPatch(stuff, pos, x, y, false); break;
                    case 'I': MakeSkylight(walls, pos); break;
                    case 'V': MakeACUnit(walls, pos, x, y); break;
                    case 'Q': MakeWaterTank(walls, pos); break;
                }
            }
        }

        if (!p.roof) { MakePaintings(p, index, stuff); MakeWindows(p, index, stuff); }
        else { BuildRoofWorld(rootGo.transform, p); MakeGuideCat(rootGo.transform, p); }
        MakeDecay(p, index, stuff);
        FillSearchSpots(index, searches, answer);
        MakeGhosts(index, rootGo.transform);
        return info;
    }

    // ---------------- hidden items ----------------
    static void FillSearchSpots(int index, List<Interactable> spots, string answer)
    {
        List<Interactable> list = new List<Interactable>(spots);
        // shuffle
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Interactable tmp = list[i]; list[i] = list[j]; list[j] = tmp;
        }

        List<ItemType> items = new List<ItemType>();
        List<string> noteTexts = new List<string>();
        if (index == 0) { items.Add(ItemType.Key); items.Add(ItemType.CatFood); items.Add(ItemType.Battery); }
        if (index == 1)
        {
            items.Add(ItemType.Battery);
            items.Add(ItemType.Key); items.Add(ItemType.Key);
            items.Add(ItemType.Note); items.Add(ItemType.Note); items.Add(ItemType.Note);
            noteTexts.Add("Torn paper: symbol number 1 is  " + answer[0]);
            noteTexts.Add("Torn paper: symbol number 2 is  " + answer[1]);
            noteTexts.Add("Torn paper: symbol number 3 is  " + answer[2]);
        }
        if (index == 2) { items.Add(ItemType.Battery); }

        int note = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (i < items.Count)
            {
                list[i].item = items[i];
                if (items[i] == ItemType.Note) { list[i].noteText = noteTexts[note]; note++; }
            }
            else list[i].item = ItemType.Nothing;
        }
    }

    static string RandomAnswer()
    {
        List<char> sym = new List<char> { '@', '#', '$', '%', '&', '*' };
        string s = "";
        for (int i = 0; i < 3; i++)
        {
            int k = Random.Range(0, sym.Count);
            s += sym[k];
            sym.RemoveAt(k);
        }
        return s;
    }

    // ---------------- furniture ----------------
    // Turns the furniture so its front faces the room and its back is against a wall.
    static float FaceYaw(Plan p, int x, int y, out Vector3 backShift)
    {
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        backShift = Vector3.zero;   // unit vector that points to the wall behind the furniture
        for (int i = 0; i < 4; i++)
        {
            int o = (i + 2) % 4;
            if (p.IsFloor(x + dx[i], y + dy[i]) && !p.IsFloor(x + dx[o], y + dy[o]))
            {
                backShift = new Vector3(dx[o], 0, dy[o]);
                return i * 90f;
            }
        }
        for (int i = 0; i < 4; i++)
            if (p.IsFloor(x + dx[i], y + dy[i])) return i * 90f;
        return 0f;
    }

    // Puts furniture with the given half-depth flat against the wall behind it.
    static Vector3 Place(Vector3 pos, Vector3 back, float halfDepth)
    {
        return pos + back * (T / 2f - halfDepth - 0.02f);
    }

    static GameObject Piece(string name, Transform parent, Vector3 pos, float yaw)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return g;
    }

    static Transform Child(Transform parent, string name, Vector3 localPos)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        return g.transform;
    }

    // Small helper: a primitive with a rotation.
    static GameObject PrimR(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material m, bool collider = false)
    {
        GameObject g = Prim(t, name, parent, pos, scale, m, collider, false);
        g.transform.localRotation = Quaternion.Euler(euler);
        return g;
    }

    // ---------- animated furniture (see Scripts/Openable.cs) ----------
    // A part that swings open around its hinge object (the hinge object should sit on the edge it turns on).
    static Openable.Part Swing(Transform t, Vector3 openEuler, float lag = 0f, float minX = 0f)
    {
        Openable.Part p = new Openable.Part();
        p.t = t; p.closedPos = t.localPosition; p.openPos = t.localPosition;
        p.closedEuler = Vector3.zero; p.openEuler = openEuler;
        p.lag = lag; p.minX = minX; p.maxX = 1f;
        return p;
    }

    // A part that slides out (a drawer).
    static Openable.Part Slide(Transform t, Vector3 delta, float lag = 0f)
    {
        Openable.Part p = new Openable.Part();
        p.t = t; p.closedPos = t.localPosition; p.openPos = t.localPosition + delta;
        p.closedEuler = Vector3.zero; p.openEuler = Vector3.zero;
        p.lag = lag; p.minX = 0f; p.maxX = 1f;
        return p;
    }

    static Openable AddOpenable(GameObject go, float stiffness, float damping, float bounce, float creak,
        string openSnd, string closeSnd, string stopSnd, float volume, float restOpen, params Openable.Part[] parts)
    {
        Openable o = go.AddComponent<Openable>();
        o.parts = parts;
        o.stiffness = stiffness; o.damping = damping; o.bounce = bounce; o.creakiness = creak;
        o.openSound = openSnd; o.closeSound = closeSnd; o.stopSound = stopSnd;
        o.volume = volume; o.restOpen = restOpen;
        return o;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = false)
    {
        return Prim(PrimitiveType.Cube, name, parent, pos, scale, m, collider, false);
    }

    // ---------- wardrobe / big crate (you can hide inside) ----------
    static Interactable MakeHideout(Plan p, int x, int y, Transform parent, Vector3 pos, bool roof)
    {
        Vector3 back;
        float yaw = FaceYaw(p, x, y, out back);
        bool shed = roof && ((x + y) % 2 == 0);
        GameObject w = Piece(roof ? (shed ? "Tool Shed" : "Big Crate") : "Wardrobe", parent, Place(pos, back, roof ? (shed ? 0.65f : 0.9f) : 0.5f), yaw);
        float depth;
        if (roof && shed) { BuildShed(w.transform); depth = 1.3f; }
        else if (roof) { BuildTarpCrate(w.transform); depth = 1.8f; }
        else { BuildWardrobe(w.transform); depth = 0.9f; }

        Interactable it = w.AddComponent<Interactable>();
        it.kind = InteractKind.Hide;
        it.label = roof ? (shed ? "Hide in the shed" : "Hide under the tarp") : "Hide in the wardrobe";
        it.findChance = roof ? 0.35f : 0.25f;
        it.hidePoint = Child(w.transform, "HidePoint", Vector3.zero);
        it.exitPoint = Child(w.transform, "ExitPoint", new Vector3(0, 0, Mathf.Min(depth / 2f + 0.6f, 1.3f)));
        return it;
    }

    // An old, tall wardrobe: carved top, one door hanging open into the dark, a cracked mirror and claw marks.
    static void BuildWardrobe(Transform t)
    {
        Material wood = Mat("Wardrobe", new Color(0.25f, 0.14f, 0.07f));
        Material dark = Mat("WardrobeDark", new Color(0.13f, 0.07f, 0.035f));
        Material trim = Mat("WardrobeTrim", new Color(0.33f, 0.19f, 0.1f));
        Material voidM = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material mirror = Mat("Mirror", new Color(0.16f, 0.2f, 0.22f), false, 0.9f);
        Material crack = Mat("Crack", new Color(0.7f, 0.75f, 0.78f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Material claw = Mat("Scratch", new Color(0.5f, 0.35f, 0.2f));

        Box("Body", t, new Vector3(0, 1.3f, 0), new Vector3(1.6f, 2.6f, 0.9f), wood, true);          // the part you bump into
        Box("Plinth", t, new Vector3(0, 0.09f, 0), new Vector3(1.72f, 0.18f, 1.02f), dark);
        Box("Cornice", t, new Vector3(0, 2.64f, 0), new Vector3(1.72f, 0.14f, 1.02f), trim);
        Box("Crown", t, new Vector3(0, 2.76f, 0), new Vector3(1.8f, 0.1f, 1.1f), dark);
        Box("Crown Top", t, new Vector3(0, 2.86f, -0.05f), new Vector3(1.3f, 0.12f, 0.7f), trim);
        Box("Side Panel L", t, new Vector3(-0.81f, 1.4f, 0), new Vector3(0.03f, 2.3f, 0.7f), dark);
        Box("Side Panel R", t, new Vector3(0.81f, 1.4f, 0), new Vector3(0.03f, 2.3f, 0.7f), dark);
        float[] fx = { -0.78f, 0.78f };
        foreach (float ax in fx) Box("Front Post", t, new Vector3(ax, 1.3f, 0.46f), new Vector3(0.06f, 2.4f, 0.04f), trim);
        Box("Door Seam", t, new Vector3(0, 1.3f, 0.462f), new Vector3(0.03f, 2.3f, 0.02f), voidM);

        // right door: hinged on its right edge, with a cracked mirror and claw marks
        Transform hr = Child(t, "Right Door Hinge", new Vector3(0.76f, 1.3f, 0.47f));
        Box("Open Dark R", t, new Vector3(0.4f, 1.3f, 0.462f), new Vector3(0.7f, 2.25f, 0.02f), voidM);
        Box("Door R", hr, new Vector3(-0.36f, 0, 0), new Vector3(0.72f, 2.3f, 0.04f), trim);
        Box("Door R Lower Panel", hr, new Vector3(-0.36f, -0.7f, 0.025f), new Vector3(0.52f, 0.8f, 0.02f), dark);
        Box("Mirror", hr, new Vector3(-0.36f, 0.45f, 0.025f), new Vector3(0.52f, 1.0f, 0.02f), mirror);
        PrimR(PrimitiveType.Cube, "Crack 1", hr, new Vector3(-0.4f, 0.5f, 0.038f), new Vector3(0.008f, 0.62f, 0.004f), new Vector3(0, 0, 25f), crack);
        PrimR(PrimitiveType.Cube, "Crack 2", hr, new Vector3(-0.3f, 0.38f, 0.038f), new Vector3(0.008f, 0.4f, 0.004f), new Vector3(0, 0, -40f), crack);
        PrimR(PrimitiveType.Cube, "Crack 3", hr, new Vector3(-0.46f, 0.25f, 0.038f), new Vector3(0.008f, 0.3f, 0.004f), new Vector3(0, 0, 70f), crack);
        for (int i = 0; i < 4; i++)
            PrimR(PrimitiveType.Cube, "Claw " + i, hr, new Vector3(-0.51f + i * 0.08f, -0.68f, 0.037f), new Vector3(0.012f, 0.55f, 0.004f), new Vector3(0, 0, 12f), claw);
        Prim(PrimitiveType.Sphere, "Knob R", hr, new Vector3(-0.64f, 0, 0.05f), Vector3.one * 0.08f, brass, false, false);

        // left door: hinged on its left edge. It never quite closes: it always hangs a little open into the dark.
        Transform hl = Child(t, "Left Door Hinge", new Vector3(-0.76f, 1.3f, 0.49f));
        Box("Open Dark", t, new Vector3(-0.4f, 1.3f, 0.466f), new Vector3(0.7f, 2.25f, 0.02f), voidM);
        Box("Door L", hl, new Vector3(0.36f, 0, 0), new Vector3(0.72f, 2.3f, 0.04f), trim);
        Box("Door L Panel Up", hl, new Vector3(0.36f, 0.6f, 0.025f), new Vector3(0.5f, 0.8f, 0.02f), dark);
        Box("Door L Panel Low", hl, new Vector3(0.36f, -0.55f, 0.025f), new Vector3(0.5f, 0.8f, 0.02f), dark);
        Prim(PrimitiveType.Sphere, "Knob L", hl, new Vector3(0.62f, 0, 0.05f), Vector3.one * 0.08f, brass, false, false);

        // heavy old doors: slow, a little uneven, the right one follows the left one
        AddOpenable(t.gameObject, 20f, 5.5f, 0.22f, 0.6f, "hinge", "latch", "", 0.7f, 0f,
            Swing(hl, new Vector3(0, -105f, 0), 0f, 0.3f), Swing(hr, new Vector3(0, 105f, 0), 0.12f, 0f));

        // a torn scrap of cloth hanging out of the dark gap
        Box("Cloth Scrap", t, new Vector3(-0.2f, 0.95f, 0.5f), new Vector3(0.12f, 0.5f, 0.01f), Mat("WardrobeCloth", new Color(0.35f, 0.08f, 0.08f)));
    }

    // Big wooden crate on the roof: planks, iron bands and a crooked lid.
    static void BuildCrate(Transform t)
    {
        Material wood = Mat("Crate", new Color(0.3f, 0.2f, 0.1f));
        Material dark = Mat("CrateDark", new Color(0.12f, 0.08f, 0.04f));
        Material band = Mat("CrateBand", new Color(0.1f, 0.1f, 0.11f), false, 0.3f);
        Box("Body", t, new Vector3(0, 0.7f, 0), new Vector3(1.8f, 1.4f, 1.8f), wood, true);
        float[] c = { -0.88f, 0.88f };
        foreach (float ax in c) foreach (float az in c)
                Box("Post", t, new Vector3(ax, 0.7f, az), new Vector3(0.1f, 1.44f, 0.1f), dark);
        Box("Band Low", t, new Vector3(0, 0.25f, 0), new Vector3(1.84f, 0.1f, 1.84f), band);
        Box("Band High", t, new Vector3(0, 1.15f, 0), new Vector3(1.84f, 0.1f, 1.84f), band);
        for (int i = 0; i < 4; i++)
        {
            Transform side = Child(t, "Side " + i, Vector3.zero);
            side.localRotation = Quaternion.Euler(0, i * 90f, 0);
            for (int k = -1; k <= 1; k++)
                Box("Plank Gap", side, new Vector3(k * 0.45f, 0.7f, 0.903f), new Vector3(0.02f, 1.3f, 0.01f), dark);
            if (i % 2 == 0)
                PrimR(PrimitiveType.Cube, "Brace", side, new Vector3(0, 0.7f, 0.915f), new Vector3(0.09f, 1.7f, 0.03f), new Vector3(0, 0, 38f), dark);
        }
        PrimR(PrimitiveType.Cube, "Lid", t, new Vector3(0, 1.43f, 0), new Vector3(1.95f, 0.1f, 1.95f), new Vector3(0, 5f, 0), dark);
    }

    // ---------- table (you can hide under it) ----------
    static Interactable MakeTable(Transform parent, Vector3 pos)
    {
        Material wood = Mat("Table", new Color(0.3f, 0.2f, 0.12f));
        Material dark = Mat("TableDark", new Color(0.16f, 0.1f, 0.06f));
        Material cloth = Mat("Cloth", new Color(0.42f, 0.4f, 0.33f));
        Material blood = Mat("Blood", new Color(0.25f, 0.02f, 0.02f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Material wax = Mat("Wax", new Color(0.75f, 0.7f, 0.55f));
        Material flame = Mat("Flame", new Color(1f, 0.6f, 0.15f), true);

        GameObject t = Piece("Table", parent, pos, 0);
        Box("Top", t.transform, new Vector3(0, 0.8f, 0), new Vector3(2f, 0.1f, 1.2f), wood, true);
        Box("Top Edge", t.transform, new Vector3(0, 0.74f, 0), new Vector3(2.06f, 0.04f, 1.26f), dark);
        Box("Apron Front", t.transform, new Vector3(0, 0.68f, 0.52f), new Vector3(1.8f, 0.12f, 0.05f), dark);
        Box("Apron Back", t.transform, new Vector3(0, 0.68f, -0.52f), new Vector3(1.8f, 0.12f, 0.05f), dark);
        Box("Apron Left", t.transform, new Vector3(-0.88f, 0.68f, 0), new Vector3(0.05f, 0.12f, 1.0f), dark);
        Box("Apron Right", t.transform, new Vector3(0.88f, 0.68f, 0), new Vector3(0.05f, 0.12f, 1.0f), dark);

        // turned legs: block, spindle, ball foot
        float[] sx = { -0.9f, 0.9f };
        float[] sz = { -0.5f, 0.5f };
        foreach (float ax in sx)
            foreach (float az in sz)
            {
                Box("Leg Top", t.transform, new Vector3(ax, 0.68f, az), new Vector3(0.14f, 0.14f, 0.14f), dark);
                Prim(PrimitiveType.Cylinder, "Leg", t.transform, new Vector3(ax, 0.36f, az), new Vector3(0.09f, 0.3f, 0.09f), wood, false, false);
                Prim(PrimitiveType.Sphere, "Leg Ball", t.transform, new Vector3(ax, 0.42f, az), new Vector3(0.14f, 0.1f, 0.14f), dark, false, false);
                Prim(PrimitiveType.Sphere, "Foot", t.transform, new Vector3(ax, 0.05f, az), new Vector3(0.15f, 0.1f, 0.15f), dark, false, false);
            }

        // old torn tablecloth, with ragged strips hanging down
        PrimR(PrimitiveType.Cube, "Cloth", t.transform, new Vector3(0, 0.862f, 0), new Vector3(1.8f, 0.012f, 1.3f), new Vector3(0, 5f, 0), cloth);
        float[] stripX = { -0.75f, -0.35f, 0.2f, 0.65f };
        float[] stripLen = { 0.5f, 0.32f, 0.6f, 0.25f };
        for (int i = 0; i < stripX.Length; i++)
        {
            PrimR(PrimitiveType.Cube, "Cloth Strip", t.transform, new Vector3(stripX[i], 0.85f - stripLen[i] / 2f, 0.66f), new Vector3(0.26f, stripLen[i], 0.012f), new Vector3(6f, 0, 0), cloth);
            PrimR(PrimitiveType.Cube, "Cloth Strip", t.transform, new Vector3(stripX[i] + 0.15f, 0.85f - stripLen[i] / 2.4f, -0.66f), new Vector3(0.22f, stripLen[i] * 0.8f, 0.012f), new Vector3(-6f, 0, 0), cloth);
        }
        Box("Stain", t.transform, new Vector3(0.35f, 0.869f, 0.15f), new Vector3(0.45f, 0.004f, 0.32f), blood);
        Prim(PrimitiveType.Sphere, "Stain Drop", t.transform, new Vector3(0.62f, 0.869f, 0.34f), new Vector3(0.16f, 0.004f, 0.12f), blood, false, false);

        // melted candle in a brass holder, with its own tiny light
        Prim(PrimitiveType.Cylinder, "Holder", t.transform, new Vector3(-0.55f, 0.885f, 0.05f), new Vector3(0.12f, 0.012f, 0.12f), brass, false, false);
        Prim(PrimitiveType.Cylinder, "Candle", t.transform, new Vector3(-0.55f, 0.98f, 0.05f), new Vector3(0.05f, 0.08f, 0.05f), wax, false, false);
        Prim(PrimitiveType.Sphere, "Flame", t.transform, new Vector3(-0.55f, 1.09f, 0.05f), new Vector3(0.035f, 0.07f, 0.035f), flame, false, false);
        AddLight(t.transform, "Candle Light", LightType.Point, new Color(1f, 0.65f, 0.3f), 0.45f, 4f, new Vector3(-0.55f, 1.15f, 0.05f));

        Interactable it = t.AddComponent<Interactable>();
        it.kind = InteractKind.Hide;
        it.label = "Hide under the table";
        it.findChance = 0.5f;
        it.hidePoint = Child(t.transform, "HidePoint", Vector3.zero);
        it.exitPoint = Child(t.transform, "ExitPoint", new Vector3(0, 0, 1.1f));
        return it;
    }

    // ---------- broken iron bed (search under it) ----------
    static Interactable MakeBed(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back;
        float yaw = FaceYaw(p, x, y, out back);
        Material wood = Mat("Bed", new Color(0.22f, 0.16f, 0.12f));
        Material iron = Mat("BedIron", new Color(0.07f, 0.07f, 0.08f), false, 0.3f);
        Material sheet = Mat("BedSheet", new Color(0.35f, 0.33f, 0.3f));
        Material blanket = Mat("BedBlanket", new Color(0.27f, 0.1f, 0.1f));
        Material pillow = Mat("Pillow", new Color(0.5f, 0.48f, 0.42f));
        Material blood = Mat("Blood", new Color(0.25f, 0.02f, 0.02f));

        GameObject b = Piece("Broken Bed", parent, Place(pos, back, 1.1f), yaw);

        // the sagging, tilted sleeping part (one side is broken)
        Transform sl = Child(b.transform, "Sleeper", Vector3.zero);
        sl.localRotation = Quaternion.Euler(0, 0, 8f);
        Box("Frame", sl, new Vector3(0, 0.35f, 0), new Vector3(1.5f, 0.3f, 2.2f), wood, true);
        Box("Mattress", sl, new Vector3(0, 0.58f, 0), new Vector3(1.4f, 0.18f, 2.1f), sheet);
        Box("Mattress Stain", sl, new Vector3(0.2f, 0.674f, 0.25f), new Vector3(0.5f, 0.005f, 0.65f), blood);
        Box("Blanket", sl, new Vector3(0, 0.7f, 0.55f), new Vector3(1.46f, 0.07f, 1.0f), blanket);
        Transform blanketHinge = Child(sl, "Blanket Hinge", new Vector3(0.74f, 0.71f, 0.55f));
        Box("Blanket Hanging", blanketHinge, new Vector3(0, -0.21f, 0), new Vector3(0.04f, 0.42f, 0.9f), blanket);
        Box("Blanket Rag 1", blanketHinge, new Vector3(0, -0.51f, -0.3f), new Vector3(0.03f, 0.25f, 0.18f), blanket);
        Box("Blanket Rag 2", blanketHinge, new Vector3(0, -0.49f, 0.25f), new Vector3(0.03f, 0.3f, 0.22f), blanket);
        Prim(PrimitiveType.Sphere, "Pillow", sl, new Vector3(0.05f, 0.77f, -0.8f), new Vector3(0.6f, 0.17f, 0.38f), pillow, false, false);
        Prim(PrimitiveType.Sphere, "Pillow Stain", sl, new Vector3(0.12f, 0.846f, -0.8f), new Vector3(0.22f, 0.02f, 0.16f), blood, false, false);

        // iron headboard: low panel, bars, posts with round tips
        Box("Headboard", b.transform, new Vector3(0, 0.55f, -1.05f), new Vector3(1.5f, 0.5f, 0.1f), wood, true);
        for (int i = -3; i <= 3; i++)
            Box("Bar", b.transform, new Vector3(i * 0.22f, 1.1f, -1.05f), new Vector3(0.03f, 0.6f, 0.03f), iron);
        Box("Head Rail", b.transform, new Vector3(0, 1.42f, -1.05f), new Vector3(1.56f, 0.05f, 0.05f), iron);
        float[] px = { -0.76f, 0.76f };
        foreach (float ax in px)
        {
            Box("Head Post", b.transform, new Vector3(ax, 0.75f, -1.05f), new Vector3(0.07f, 1.5f, 0.07f), iron);
            Prim(PrimitiveType.Sphere, "Head Tip", b.transform, new Vector3(ax, 1.54f, -1.05f), Vector3.one * 0.12f, iron, false, false);
            Box("Foot Post", b.transform, new Vector3(ax, 0.5f, 1.05f), new Vector3(0.07f, 1.0f, 0.07f), iron);
            Prim(PrimitiveType.Sphere, "Foot Tip", b.transform, new Vector3(ax, 1.03f, 1.05f), Vector3.one * 0.11f, iron, false, false);
        }
        Box("Foot Rail", b.transform, new Vector3(0, 0.88f, 1.05f), new Vector3(1.5f, 0.05f, 0.05f), iron);
        Box("Foot Rail Low", b.transform, new Vector3(0, 0.5f, 1.05f), new Vector3(1.5f, 0.04f, 0.04f), iron);

        // the snapped leg lying on the floor
        PrimR(PrimitiveType.Cube, "Broken Leg", b.transform, new Vector3(0.95f, 0.04f, 0.6f), new Vector3(0.07f, 0.55f, 0.07f), new Vector3(90f, 25f, 0), iron);

        // the hanging blanket is lifted and flops back down
        AddOpenable(b, 24f, 3.5f, 0.15f, 0f, "flap", "flap", "", 0.5f, 0f, Swing(blanketHinge, new Vector3(0, 0, 80f)));

        Interactable it = b.AddComponent<Interactable>();
        it.kind = InteractKind.Search;
        it.label = "Look under the bed";
        return it;
    }

    // ---------- dresser with a cracked mirror / wooden box (search) ----------
    static Interactable MakeBox(Plan p, int x, int y, Transform parent, Vector3 pos, bool roof)
    {
        Vector3 back;
        float yaw = FaceYaw(p, x, y, out back);
        GameObject d = Piece(roof ? "Wooden Box" : "Drawers", parent, Place(pos, back, roof ? 0.35f : 0.4f), yaw);
        if (roof) BuildTrunk(d.transform); else BuildDresser(d.transform);

        Interactable it = d.AddComponent<Interactable>();
        it.kind = InteractKind.Search;
        it.label = roof ? "Open the trunk" : "Search the drawers";
        return it;
    }

    static void BuildDresser(Transform t)
    {
        Material body = Mat("DresserBody", new Color(0.16f, 0.1f, 0.06f));
        Material front = Mat("Drawer", new Color(0.28f, 0.18f, 0.1f));
        Material dark = Mat("DrawerDark", new Color(0.1f, 0.07f, 0.04f));
        Material voidM = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Material mirror = Mat("Mirror", new Color(0.16f, 0.2f, 0.22f), false, 0.9f);
        Material crack = Mat("Crack", new Color(0.7f, 0.75f, 0.78f));
        Material cloth = Mat("Cloth", new Color(0.42f, 0.4f, 0.33f));

        Box("Body", t, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1f, 0.7f), body, true);
        Box("Plinth", t, new Vector3(0, 0.05f, 0.02f), new Vector3(1.46f, 0.1f, 0.76f), dark);
        Box("Top", t, new Vector3(0, 1.03f, 0.02f), new Vector3(1.52f, 0.06f, 0.8f), dark);

        float[] ys = { 0.22f, 0.5f, 0.78f };
        float[] pull = { 0.1f, 0.4f, 0.18f };        // how far each drawer slides out while you search
        float[] lagd = { 0.18f, 0f, 0.32f };
        Openable.Part[] dp = new Openable.Part[3];
        for (int i = 0; i < 3; i++)
        {
            Box("Drawer Hole " + (i + 1), t, new Vector3(0, ys[i], 0.352f), new Vector3(1.24f, 0.22f, 0.01f), voidM);
            Transform dr = Child(t, "Drawer " + (i + 1), new Vector3(0, ys[i], 0.37f));
            Box("Front", dr, Vector3.zero, new Vector3(1.28f, 0.24f, 0.04f), front);
            Prim(PrimitiveType.Sphere, "Knob", dr, new Vector3(-0.3f, 0, 0.04f), Vector3.one * 0.07f, brass, false, false);
            Prim(PrimitiveType.Sphere, "Knob", dr, new Vector3(0.3f, 0, 0.04f), Vector3.one * 0.07f, brass, false, false);
            Box("Tray Floor", dr, new Vector3(0, -0.09f, -0.26f), new Vector3(1.16f, 0.02f, 0.5f), dark);
            Box("Tray Side L", dr, new Vector3(-0.58f, -0.02f, -0.26f), new Vector3(0.02f, 0.16f, 0.5f), dark);
            Box("Tray Side R", dr, new Vector3(0.58f, -0.02f, -0.26f), new Vector3(0.02f, 0.16f, 0.5f), dark);
            dp[i] = Slide(dr, new Vector3(0, 0, pull[i]), lagd[i]);
        }
        Box("Hanging Cloth", t, new Vector3(0.25f, 0.4f, 0.545f), new Vector3(0.2f, 0.28f, 0.01f), cloth);
        // the middle drawer goes first (it makes the sound), the other two follow as you rummage
        AddOpenable(t.gameObject, 28f, 7f, 0.12f, 0.5f, "drawer", "latch", "", 0.6f, 0f, dp[1], dp[0], dp[2]);

        // tall cracked mirror leaning over it
        PrimR(PrimitiveType.Cube, "Mirror Frame", t, new Vector3(0, 1.8f, -0.28f), new Vector3(1.0f, 1.45f, 0.06f), new Vector3(-8f, 0, 0), dark);
        PrimR(PrimitiveType.Cube, "Mirror Glass", t, new Vector3(0, 1.8f, -0.248f), new Vector3(0.86f, 1.3f, 0.02f), new Vector3(-8f, 0, 0), mirror);
        PrimR(PrimitiveType.Cube, "Crack 1", t, new Vector3(-0.1f, 1.85f, -0.235f), new Vector3(0.01f, 0.8f, 0.004f), new Vector3(-8f, 0, 22f), crack);
        PrimR(PrimitiveType.Cube, "Crack 2", t, new Vector3(0.12f, 1.7f, -0.232f), new Vector3(0.01f, 0.55f, 0.004f), new Vector3(-8f, 0, -35f), crack);
        PrimR(PrimitiveType.Cube, "Crack 3", t, new Vector3(0.0f, 1.95f, -0.234f), new Vector3(0.01f, 0.4f, 0.004f), new Vector3(-8f, 0, 75f), crack);
    }

    static void BuildWoodenBox(Transform t)
    {
        Material wood = Mat("Crate", new Color(0.3f, 0.2f, 0.1f));
        Material dark = Mat("CrateDark", new Color(0.12f, 0.08f, 0.04f));
        Material band = Mat("CrateBand", new Color(0.1f, 0.1f, 0.11f), false, 0.3f);
        Box("Body", t, new Vector3(0, 0.45f, 0), new Vector3(1f, 0.9f, 1f), wood, true);
        Box("Band Low", t, new Vector3(0, 0.18f, 0), new Vector3(1.04f, 0.08f, 1.04f), band);
        Box("Band High", t, new Vector3(0, 0.72f, 0), new Vector3(1.04f, 0.08f, 1.04f), band);
        float[] c = { -0.49f, 0.49f };
        foreach (float ax in c) foreach (float az in c)
                Box("Post", t, new Vector3(ax, 0.45f, az), new Vector3(0.08f, 0.92f, 0.08f), dark);
        PrimR(PrimitiveType.Cube, "Lid", t, new Vector3(0.03f, 0.94f, 0), new Vector3(1.1f, 0.08f, 1.1f), new Vector3(0, 7f, 0), dark);
    }

    // ---------- NEW: haunted rocking chair with a doll that watches you ----------
    static void MakeRockingChair(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back;
        float yaw = FaceYaw(p, x, y, out back);
        Material wood = Mat("ChairWood", new Color(0.2f, 0.12f, 0.07f));
        Material shawl = Mat("Shawl", new Color(0.3f, 0.3f, 0.26f));
        Material dress = Mat("DollDress", new Color(0.55f, 0.5f, 0.45f));
        Material porc = Mat("Porcelain", new Color(0.8f, 0.78f, 0.72f));
        Material hair = Mat("DollHair", new Color(0.04f, 0.03f, 0.03f));
        Material eyeM = Mat("DollEye", new Color(0f, 0f, 0f));
        Material lip = Mat("DollLip", new Color(0.4f, 0.05f, 0.05f));

        GameObject chair = Piece("Haunted Rocking Chair", parent, Place(pos, back, 0.45f), yaw);
        BoxCollider col = chair.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.55f, 0);
        col.size = new Vector3(0.8f, 1.1f, 0.9f);

        Transform r = Child(chair.transform, "Rocker", Vector3.zero);   // this part rocks back and forth

        float[] sx = { -0.32f, 0.32f };
        foreach (float ax in sx)
        {
            // curved runner built from three pieces
            Box("Runner Mid", r, new Vector3(ax, 0.05f, 0), new Vector3(0.05f, 0.06f, 0.5f), wood);
            PrimR(PrimitiveType.Cube, "Runner Front", r, new Vector3(ax, 0.1f, 0.38f), new Vector3(0.05f, 0.06f, 0.32f), new Vector3(-22f, 0, 0), wood);
            PrimR(PrimitiveType.Cube, "Runner Back", r, new Vector3(ax, 0.1f, -0.38f), new Vector3(0.05f, 0.06f, 0.32f), new Vector3(22f, 0, 0), wood);
            Box("Leg Front", r, new Vector3(ax, 0.28f, 0.26f), new Vector3(0.05f, 0.4f, 0.05f), wood);
            Box("Leg Back", r, new Vector3(ax, 0.28f, -0.26f), new Vector3(0.05f, 0.4f, 0.05f), wood);
            Box("Arm Post", r, new Vector3(ax, 0.6f, 0.24f), new Vector3(0.04f, 0.3f, 0.04f), wood);
            Box("Arm", r, new Vector3(ax, 0.76f, 0.0f), new Vector3(0.06f, 0.04f, 0.56f), wood);
            Box("Back Post", r, new Vector3(ax, 1.0f, -0.28f), new Vector3(0.05f, 1.0f, 0.05f), wood);
        }
        Box("Seat", r, new Vector3(0, 0.48f, 0), new Vector3(0.7f, 0.06f, 0.6f), wood);
        for (int i = -2; i <= 2; i++)
            PrimR(PrimitiveType.Cube, "Slat", r, new Vector3(i * 0.12f, 0.95f, -0.3f), new Vector3(0.05f, 0.7f, 0.02f), new Vector3(-8f, 0, 0), wood);
        Box("Top Rail", r, new Vector3(0, 1.5f, -0.3f), new Vector3(0.7f, 0.07f, 0.04f), wood);
        PrimR(PrimitiveType.Cube, "Shawl", r, new Vector3(0.1f, 0.95f, -0.33f), new Vector3(0.4f, 0.5f, 0.02f), new Vector3(-8f, 0, 8f), shawl);

        // the doll sitting on the seat
        Box("Doll Body", r, new Vector3(0, 0.67f, -0.05f), new Vector3(0.22f, 0.3f, 0.14f), dress);
        Box("Doll Leg L", r, new Vector3(-0.06f, 0.54f, 0.1f), new Vector3(0.07f, 0.07f, 0.22f), porc);
        Box("Doll Leg R", r, new Vector3(0.06f, 0.54f, 0.1f), new Vector3(0.07f, 0.07f, 0.22f), porc);
        PrimR(PrimitiveType.Cube, "Doll Arm L", r, new Vector3(-0.14f, 0.66f, 0.02f), new Vector3(0.05f, 0.05f, 0.22f), new Vector3(20f, 0, 0), dress);
        PrimR(PrimitiveType.Cube, "Doll Arm R", r, new Vector3(0.14f, 0.66f, 0.02f), new Vector3(0.05f, 0.05f, 0.22f), new Vector3(20f, 0, 0), dress);
        Transform head = Child(r, "Doll Head", new Vector3(0, 0.93f, -0.05f));
        Prim(PrimitiveType.Sphere, "Face", head, Vector3.zero, Vector3.one * 0.22f, porc, false, false);
        Prim(PrimitiveType.Sphere, "Hair", head, new Vector3(0, 0.04f, -0.03f), Vector3.one * 0.235f, hair, false, false);
        Prim(PrimitiveType.Sphere, "Eye L", head, new Vector3(-0.045f, 0.01f, 0.095f), Vector3.one * 0.045f, eyeM, false, false);
        Prim(PrimitiveType.Sphere, "Eye R", head, new Vector3(0.045f, 0.01f, 0.095f), Vector3.one * 0.045f, eyeM, false, false);
        Box("Smile", head, new Vector3(0, -0.055f, 0.1f), new Vector3(0.07f, 0.012f, 0.01f), lip);

        RockingChair rc = chair.AddComponent<RockingChair>();
        rc.rocker = r;
        rc.dollHead = head;
    }

    // ---------------- textures, rooms and materials ----------------
    static Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    static int[,] curRoom;
    static int roomCount, hallRoom;
    static Material[] wallMats, floorMats;
    static Material wainMat;

    static readonly Color[] wallTints =
    {
        new Color(0.62f, 0.72f, 0.58f), new Color(0.82f, 0.68f, 0.52f), new Color(0.55f, 0.64f, 0.8f),
        new Color(0.82f, 0.5f, 0.5f), new Color(0.9f, 0.82f, 0.56f), new Color(0.62f, 0.58f, 0.5f)
    };
    static readonly Color[] floorTints =
    {
        new Color(1f, 0.9f, 0.8f), new Color(0.9f, 0.8f, 0.7f), new Color(0.85f, 0.85f, 0.95f),
        new Color(1f, 0.8f, 0.8f), new Color(0.9f, 0.95f, 0.8f), new Color(0.75f, 0.7f, 0.65f)
    };

    // Makes the picture (once) and saves it in Assets/Textures.
    static Texture2D Tex(string n)
    {
        Texture2D t;
        if (texCache.TryGetValue(n, out t) && t != null) return t;
        if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
        string path = "Assets/Textures/House_" + n + ".png";
        byte[] rgb = TexGen.Make(n);
        int tw = TexGen.Width(n), th = TexGen.Height(n);
        Color32[] px = new Color32[tw * th];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2], 255);
        Texture2D tmp = new Texture2D(tw, th, TextureFormat.RGB24, false);
        tmp.SetPixels32(px);
        tmp.Apply();
        File.WriteAllBytes(path, tmp.EncodeToPNG());
        Object.DestroyImmediate(tmp);
        AssetDatabase.ImportAsset(path);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null) { ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport(); }
        t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        texCache[n] = t;
        return t;
    }

    // every room (and the hallway) gets its own number, so each one can have its own wallpaper colour
    static void ComputeRooms(Plan p)
    {
        curRoom = new int[Plan.W, Plan.H];
        for (int x = 0; x < Plan.W; x++) for (int y = 0; y < Plan.H; y++) curRoom[x, y] = -1;
        roomCount = 0;
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        for (int x = 0; x < Plan.W; x++)
            for (int y = 0; y < Plan.H; y++)
            {
                char c = p.g[x, y];
                if (c == '#' || c == 'o' || curRoom[x, y] >= 0) continue;
                Queue<Vector2Int> q = new Queue<Vector2Int>();
                q.Enqueue(new Vector2Int(x, y));
                curRoom[x, y] = roomCount;
                while (q.Count > 0)
                {
                    Vector2Int a = q.Dequeue();
                    for (int i = 0; i < 4; i++)
                    {
                        int nx = a.x + dx[i], ny = a.y + dy[i];
                        if (!p.IsFloor(nx, ny) || p.g[nx, ny] == 'o' || curRoom[nx, ny] >= 0) continue;
                        curRoom[nx, ny] = roomCount;
                        q.Enqueue(new Vector2Int(nx, ny));
                    }
                }
                if (c == 'S') hallRoom = roomCount;
                roomCount++;
            }
    }

    // room number of a tile (a doorway uses the room next to it)
    static int RoomAt(int x, int y)
    {
        if (curRoom[x, y] >= 0) return curRoom[x, y];
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        for (int i = 0; i < 4; i++)
        {
            int nx = x + dx[i], ny = y + dy[i];
            if (nx >= 0 && ny >= 0 && nx < Plan.W && ny < Plan.H && curRoom[nx, ny] >= 0 && curRoom[nx, ny] != hallRoom) return curRoom[nx, ny];
        }
        return hallRoom;
    }

    static void SetupFloorMaterials(Plan p)
    {
        ComputeRooms(p);
        wallMats = new Material[roomCount + 1];
        floorMats = new Material[roomCount + 1];
        for (int k = 0; k <= roomCount; k++)
        {
            if (p.roof)
            {
                wallMats[k] = RBrickMat();
                floorMats[k] = MembraneMat();
            }
            else
            {
                int ti = (k == hallRoom) ? 5 : (k % 5);
                wallMats[k] = Mat("WallT" + ti, wallTints[ti], false, 0.05f, "wallpaper");
                floorMats[k] = Mat("FloorT" + ti, floorTints[ti], false, 0.15f, "floor");
            }
        }
        wainMat = Mat("WainT", new Color(0.9f, 0.85f, 0.8f), false, 0.1f, "wainscot");
    }

    // ---------- walls that look thin like real walls (the collider still fills the whole tile) ----------
    static void MakeWallTile(Plan p, int x, int y, Transform walls, Vector3 pos)
    {
        GameObject col = Prim(PrimitiveType.Cube, "Wall", walls, pos + new Vector3(0, 1.5f, 0), new Vector3(T, 3f, T), wallMats[0], true, false);
        Object.DestroyImmediate(col.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(col.GetComponent<MeshFilter>());

        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        float th = 0.2f;
        for (int i = 0; i < 4; i++)
        {
            if (!p.IsFloor(x + dx[i], y + dy[i])) continue;
            Material wm = wallMats[RoomAt(x + dx[i], y + dy[i])];
            Vector3 dir = new Vector3(dx[i], 0, dy[i]);
            bool alongX = dy[i] != 0;
            Vector3 size = alongX ? new Vector3(T + th, 3f, th) : new Vector3(th, 3f, T + th);
            Prim(PrimitiveType.Cube, "Wall Face", walls, pos + dir * (T / 2f - th / 2f) + new Vector3(0, 1.5f, 0), size, wm, false, false);
            Vector3 size2 = alongX ? new Vector3(T + th, 1f, th) : new Vector3(th, 1f, T + th);
            Prim(PrimitiveType.Cube, "Wainscot", walls, pos + dir * (T / 2f - th / 2f + 0.03f) + new Vector3(0, 0.5f, 0), size2, wainMat, false, false);
            Vector3 size3 = alongX ? new Vector3(T + th, 0.08f, th) : new Vector3(th, 0.08f, T + th);
            Prim(PrimitiveType.Cube, "Wainscot Rail", walls, pos + dir * (T / 2f - th / 2f + 0.04f) + new Vector3(0, 1.02f, 0), size3, wainMat, false, false);
            Box("Baseboard", walls, pos + dir * (T / 2f - th / 2f + 0.05f) + new Vector3(0, 0.06f, 0), alongX ? new Vector3(T + th, 0.12f, th) : new Vector3(th, 0.12f, T + th), wainMat);
        }
    }

    // a door opening: frame posts and a beam above it
    static void MakeDoorway(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Material trim = Mat("DoorTrim", new Color(0.14f, 0.08f, 0.045f));
        Material wallM = wallMats[RoomAt(x, y)];
        Box("Door Beam", parent, pos + new Vector3(0, 2.6f, 0), new Vector3(T, 0.8f, T), wallM);
        bool wallsOnX = !p.IsFloor(x - 1, y) && !p.IsFloor(x + 1, y);   // you walk through along z
        float s = T / 2f - 0.14f;
        if (wallsOnX)
        {
            Box("Door Post", parent, pos + new Vector3(-s, 1.1f, 0), new Vector3(0.14f, 2.2f, 0.3f), trim);
            Box("Door Post", parent, pos + new Vector3(s, 1.1f, 0), new Vector3(0.14f, 2.2f, 0.3f), trim);
            Box("Door Top", parent, pos + new Vector3(0, 2.25f, 0), new Vector3(T, 0.12f, 0.3f), trim);
        }
        else
        {
            Box("Door Post", parent, pos + new Vector3(0, 1.1f, -s), new Vector3(0.3f, 2.2f, 0.14f), trim);
            Box("Door Post", parent, pos + new Vector3(0, 1.1f, s), new Vector3(0.3f, 2.2f, 0.14f), trim);
            Box("Door Top", parent, pos + new Vector3(0, 2.25f, 0), new Vector3(0.3f, 0.12f, T), trim);
        }
    }

    // ---------------- moonlit windows (boarded up) ----------------
    static void MakeWindows(Plan p, int index, Transform parent)
    {
        System.Random r = new System.Random(900 + index);
        Material frame = Mat("WindowFrame", new Color(0.12f, 0.08f, 0.05f));
        Material glass = Mat("WindowGlass", new Color(0.12f, 0.18f, 0.32f), true);
        Material board = Mat("WindowBoard", new Color(0.2f, 0.14f, 0.09f));
        Material curtain = Mat("Curtain", new Color(0.3f, 0.07f, 0.07f));
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        int made = 0;
        for (int x = 0; x < Plan.W && made < 5; x++)
            for (int y = 0; y < Plan.H && made < 5; y++)
            {
                if (p.g[x, y] != '.') continue;
                for (int i = 0; i < 4; i++)
                {
                    int nx = x + dx[i], ny = y + dy[i];
                    if (p.IsFloor(nx, ny)) continue;
                    if (!(nx == 0 || ny == 0 || nx == Plan.W - 1 || ny == Plan.H - 1)) continue;   // only on the outside walls
                    if (r.NextDouble() > 0.45) continue;
                    Vector3 dir = new Vector3(dx[i], 0, dy[i]);
                    Vector3 c = new Vector3(x * T, 1.55f, y * T) + dir * (T / 2f - 0.2f - 0.04f);
                    float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                    GameObject w = Piece("Window", parent, c, yaw);
                    Box("Frame Top", w.transform, new Vector3(0, 0.58f, 0), new Vector3(1.0f, 0.09f, 0.1f), frame);
                    Box("Frame Bottom", w.transform, new Vector3(0, -0.58f, 0), new Vector3(1.0f, 0.09f, 0.1f), frame);
                    Box("Frame L", w.transform, new Vector3(-0.46f, 0, 0), new Vector3(0.09f, 1.16f, 0.1f), frame);
                    Box("Frame R", w.transform, new Vector3(0.46f, 0, 0), new Vector3(0.09f, 1.16f, 0.1f), frame);
                    Box("Glass", w.transform, new Vector3(0, 0, -0.03f), new Vector3(0.84f, 1.08f, 0.02f), glass);
                    Box("Bar V", w.transform, new Vector3(0, 0, 0.0f), new Vector3(0.03f, 1.1f, 0.04f), frame);
                    Box("Bar H", w.transform, new Vector3(0, 0.1f, 0.0f), new Vector3(0.9f, 0.03f, 0.04f), frame);
                    PrimR(PrimitiveType.Cube, "Board 1", w.transform, new Vector3(0, 0.3f, 0.07f), new Vector3(1.05f, 0.14f, 0.04f), new Vector3(0, 0, 5f), board);
                    PrimR(PrimitiveType.Cube, "Board 2", w.transform, new Vector3(0.02f, -0.2f, 0.075f), new Vector3(1.05f, 0.14f, 0.04f), new Vector3(0, 0, -7f), board);
                    if (r.NextDouble() < 0.5) Box("Torn Curtain", w.transform, new Vector3(0.38f, -0.1f, 0.1f), new Vector3(0.3f, 1.3f, 0.02f), curtain);
                    // the cold blue light that falls into the room
                    Light l = AddLight(w.transform, "Moon Light", LightType.Spot, new Color(0.45f, 0.55f, 1f), 1.6f, 7f, new Vector3(0, 0, 0.2f));
                    l.spotAngle = 85f;
                    l.transform.localRotation = Quaternion.Euler(22f, 0, 0);
                    made++;
                    break;
                }
            }
    }

    // ---------------- blood, papers and broken boards on the floor ----------------
    static void MakeDecay(Plan p, int index, Transform parent)
    {
        System.Random r = new System.Random(1300 + index);
        Material blood = Mat("Blood", new Color(0.25f, 0.02f, 0.02f), false, 0.7f);
        Material paper = Mat("Paper", new Color(0.55f, 0.53f, 0.45f));
        Material wood = Mat("DebrisWood", new Color(0.18f, 0.11f, 0.06f));
        List<Vector2Int> tiles = new List<Vector2Int>();
        for (int x = 0; x < Plan.W; x++)
            for (int y = 0; y < Plan.H; y++)
                if (p.g[x, y] == '.' && !(index == 0 && curRoom[x, y] == hallRoom && x < 4)) tiles.Add(new Vector2Int(x, y));
        if (tiles.Count == 0) return;
        System.Func<Vector3> spot = () =>
        {
            Vector2Int t = tiles[r.Next(tiles.Count)];
            return new Vector3(t.x * T + (float)(r.NextDouble() - 0.5) * 0.9f, 0f, t.y * T + (float)(r.NextDouble() - 0.5) * 0.9f);
        };

        for (int i = 0; i < 5; i++)          // blood pools with a drag mark
        {
            Vector3 c = spot();
            float yaw = (float)r.NextDouble() * 360f;
            GameObject g = Piece("Blood", parent, c, yaw);
            Prim(PrimitiveType.Cylinder, "Pool", g.transform, new Vector3(0, 0.008f, 0), new Vector3(0.7f + (float)r.NextDouble() * 0.5f, 0.004f, 0.6f + (float)r.NextDouble() * 0.4f), blood, false, false);
            Prim(PrimitiveType.Cylinder, "Pool", g.transform, new Vector3(0.3f, 0.009f, 0.2f), new Vector3(0.35f, 0.004f, 0.3f), blood, false, false);
            Box("Drag Mark", g.transform, new Vector3(-0.8f, 0.007f, 0), new Vector3(1.1f, 0.003f, 0.14f), blood);
            for (int k = 0; k < 4; k++)
                Prim(PrimitiveType.Cylinder, "Drop", g.transform, new Vector3(0.6f + k * 0.18f, 0.009f, (float)(r.NextDouble() - 0.5) * 0.5f), new Vector3(0.07f, 0.003f, 0.07f), blood, false, false);
        }
        for (int i = 0; i < 16; i++)         // papers
        {
            Vector3 c = spot();
            PrimR(PrimitiveType.Cube, "Paper", parent, c + new Vector3(0, 0.006f + (float)r.NextDouble() * 0.01f, 0), new Vector3(0.21f, 0.004f, 0.29f), new Vector3(0, (float)r.NextDouble() * 360f, 0), paper);
        }
        for (int i = 0; i < 6; i++)          // broken boards
        {
            Vector3 c = spot();
            float yaw = (float)r.NextDouble() * 360f;
            PrimR(PrimitiveType.Cube, "Broken Board", parent, c + new Vector3(0, 0.03f, 0), new Vector3(0.9f, 0.04f, 0.12f), new Vector3(0, yaw, 0), wood);
            PrimR(PrimitiveType.Cube, "Broken Board", parent, c + new Vector3(0.1f, 0.07f, 0.05f), new Vector3(0.6f, 0.04f, 0.1f), new Vector3(0, yaw + 40f, 6f), wood);
        }
    }

    // ---------------- roof: moon light ----------------
    // ---------------- roof: laundry on lines ----------------
    static void MakeLaundry(Plan p, int x, int y, Transform laundry, Transform props, Vector3 pos)
    {
        bool lineAlongZ = (x % 4 == 0);
        System.Random r = new System.Random(x * 131 + y * 17);
        Material wire = Mat("Wire", new Color(0.08f, 0.08f, 0.08f));
        Material peg = WoodMat();
        Material wood = WoodMat();

        GameObject g = new GameObject("Hanging Laundry");
        g.transform.SetParent(laundry, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0, lineAlongZ ? 0f : 90f, 0);
        PrimR(PrimitiveType.Cylinder, "Wire", g.transform, new Vector3(0, 2.15f, 0), new Vector3(0.012f, T / 2f + 0.01f, 0.012f), new Vector3(90f, 0, 0), wire);
        Transform hang = Child(g.transform, "Hang", new Vector3(0, 2.15f, 0));

        int kind = r.Next(6);
        int seed = x * 131 + y * 17;
        if (kind <= 2) BuildSheetCloth(hang, r, kind == 2, seed);
        else if (kind == 3) BuildDressCloth(hang, seed);
        else BuildShirtsCloth(hang, r, seed);
        Box("Peg", hang, new Vector3(0, 0.0f, -0.42f), new Vector3(0.05f, 0.09f, 0.04f), peg);
        Box("Peg", hang, new Vector3(0, 0.0f, 0.42f), new Vector3(0.05f, 0.09f, 0.04f), peg);

        LaundrySway sway = hang.gameObject.AddComponent<LaundrySway>();
        sway.phase = (float)r.NextDouble() * 20f;
        sway.strength = 0.8f + (float)r.NextDouble() * 0.5f;

        // posts at the two ends of each line
        int px = lineAlongZ ? x : x - 1, py = lineAlongZ ? y - 1 : y;
        int qx = lineAlongZ ? x : x + 1, qy = lineAlongZ ? y + 1 : y;
        Vector3 axis = lineAlongZ ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0);
        if (!IsLaundry(p, px, py)) MakePost(props, pos - axis * (T / 2f - 0.06f), wood);
        if (!IsLaundry(p, qx, qy)) MakePost(props, pos + axis * (T / 2f - 0.06f), wood);
    }

    static bool IsLaundry(Plan p, int x, int y) { return x >= 0 && y >= 0 && x < Plan.W && y < Plan.H && p.g[x, y] == 'Y'; }

    static void MakePost(Transform parent, Vector3 pos, Material wood)
    {
        RBox("Line Post", parent, pos + new Vector3(0, 1.2f, 0), new Vector3(0.09f, 2.4f, 0.09f), wood, 0.75f);
        Box("Line Post Foot", parent, pos + new Vector3(0, 0.08f, 0), new Vector3(0.28f, 0.16f, 0.28f), Mat("PostFoot", new Color(0.3f, 0.3f, 0.3f)));
        PrimR(PrimitiveType.Cube, "Line Post Brace", parent, pos + new Vector3(0, 0.45f, 0), new Vector3(0.05f, 0.7f, 0.05f), new Vector3(0, 0, 30f), wood);
    }

    // ---------- roof hiding spot: a metal tool shed ----------
    static void BuildShed(Transform t)
    {
        Material rust = Mat("ShedRust", new Color(0.95f, 0.9f, 0.85f), false, 0.3f, "rust");
        Material wood = Mat("ShedWood", new Color(0.2f, 0.13f, 0.08f));
        Material voidM = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material iron = Mat("BedIron", new Color(0.07f, 0.07f, 0.08f), false, 0.3f);

        Box("Body", t, new Vector3(0, 1.05f, 0), new Vector3(1.4f, 2.1f, 1.3f), rust, true);
        float[] cx = { -0.71f, 0.71f };
        foreach (float ax in cx) foreach (float az in new float[] { -0.66f, 0.66f })
                Box("Corner Post", t, new Vector3(ax, 1.07f, az), new Vector3(0.09f, 2.14f, 0.09f), wood);
        PrimR(PrimitiveType.Cube, "Roof", t, new Vector3(0, 2.17f, 0), new Vector3(1.6f, 0.06f, 1.55f), new Vector3(5f, 0, 0), rust);
        Box("Roof Edge", t, new Vector3(0, 2.1f, 0.74f), new Vector3(1.5f, 0.1f, 0.05f), wood);

        // the open door frame, with darkness inside
        Box("Dark Inside", t, new Vector3(0, 0.95f, 0.655f), new Vector3(0.62f, 1.82f, 0.02f), voidM);
        Box("Door Frame L", t, new Vector3(-0.37f, 0.95f, 0.67f), new Vector3(0.07f, 1.9f, 0.06f), wood);
        Box("Door Frame R", t, new Vector3(0.37f, 0.95f, 0.67f), new Vector3(0.07f, 1.9f, 0.06f), wood);
        Box("Door Frame Top", t, new Vector3(0, 1.9f, 0.67f), new Vector3(0.82f, 0.08f, 0.06f), wood);
        // the door hangs open on one hinge
        GameObject hinge = new GameObject("Door Hinge");
        hinge.transform.SetParent(t, false);
        hinge.transform.localPosition = new Vector3(-0.4f, 0.95f, 0.7f);
        Box("Door", hinge.transform, new Vector3(0.36f, 0, 0), new Vector3(0.72f, 1.85f, 0.05f), wood);
        for (int i = 1; i <= 3; i++) Box("Door Plank Gap", hinge.transform, new Vector3(0.12f * i * 2f - 0.02f, 0, 0.026f), new Vector3(0.015f, 1.8f, 0.005f), voidM);
        Box("Door Brace", hinge.transform, new Vector3(0.36f, 0.4f, 0.03f), new Vector3(0.7f, 0.1f, 0.02f), iron);
        Box("Door Brace", hinge.transform, new Vector3(0.36f, -0.5f, 0.03f), new Vector3(0.7f, 0.1f, 0.02f), iron);
        // broken padlock hanging from the frame
        Box("Hasp", t, new Vector3(0.37f, 0.95f, 0.71f), new Vector3(0.05f, 0.12f, 0.02f), iron);
        Prim(PrimitiveType.Sphere, "Padlock", t, new Vector3(0.37f, 0.8f, 0.72f), new Vector3(0.07f, 0.09f, 0.04f), iron, false, false);

        // boards nailed over a hole on the side wall
        PrimR(PrimitiveType.Cube, "Side Board", t, new Vector3(0.72f, 1.0f, 0), new Vector3(0.04f, 1.5f, 0.14f), new Vector3(40f, 0, 0), wood);
        PrimR(PrimitiveType.Cube, "Side Board", t, new Vector3(0.72f, 1.0f, 0), new Vector3(0.04f, 1.5f, 0.14f), new Vector3(-40f, 0, 0), wood);

        // the iron-braced door hangs open on one hinge; it swings shut when you hide and is left ajar when you leave
        AddOpenable(t.gameObject, 16f, 5f, 0.2f, 0.7f, "hinge", "latch", "latch", 0.7f, 0.75f, Swing(hinge.transform, new Vector3(0, -100f, 0)));
    }

    // ---------- roof hiding spot: a big crate under a tarp ----------
    static void BuildTarpCrate(Transform t)
    {
        BuildCrate(t);
        Material tarp = Mat("Tarp", new Color(0.14f, 0.22f, 0.3f));
        Material rope = Mat("Rope", new Color(0.3f, 0.25f, 0.15f));
        Material brick = Mat("WeightBrick", new Color(0.35f, 0.16f, 0.12f));
        PrimR(PrimitiveType.Cube, "Tarp Top", t, new Vector3(0, 1.5f, 0), new Vector3(1.95f, 0.04f, 1.95f), new Vector3(2f, 10f, 1.5f), tarp);
        Transform tarpHinge = Child(t, "Tarp Hinge", new Vector3(0, 1.5f, 0.95f));
        PrimR(PrimitiveType.Cube, "Tarp Front", tarpHinge, new Vector3(0, -0.4f, 0), new Vector3(1.7f, 0.8f, 0.03f), new Vector3(6f, 0, 0), tarp);
        PrimR(PrimitiveType.Cube, "Tarp Side", t, new Vector3(0.95f, 1.0f, 0.1f), new Vector3(0.03f, 0.9f, 1.5f), new Vector3(0, 0, -6f), tarp);
        Box("Tarp Flap", t, new Vector3(-0.95f, 1.2f, -0.3f), new Vector3(0.03f, 0.5f, 0.6f), tarp);
        PrimR(PrimitiveType.Cube, "Rope", t, new Vector3(0, 1.53f, 0), new Vector3(2.0f, 0.03f, 0.05f), new Vector3(0, 30f, 0), rope);
        PrimR(PrimitiveType.Cube, "Rope", t, new Vector3(0, 1.53f, 0), new Vector3(2.0f, 0.03f, 0.05f), new Vector3(0, -30f, 0), rope);
        Box("Weight Brick", t, new Vector3(0.5f, 1.56f, 0.4f), new Vector3(0.22f, 0.08f, 0.1f), brick);
        Box("Weight Brick", t, new Vector3(-0.4f, 1.56f, -0.3f), new Vector3(0.22f, 0.08f, 0.1f), brick);

        // the front of the tarp lifts as you crawl under it and drops back behind you
        AddOpenable(t.gameObject, 30f, 5f, 0.1f, 0f, "flap", "flap", "", 0.6f, 0f, Swing(tarpHinge, new Vector3(-70f, 0, 0)));
    }

    // ---------- roof search spot: an old trunk ----------
    static void BuildTrunk(Transform t)
    {
        Material wood = Mat("TrunkWood", new Color(0.24f, 0.15f, 0.08f));
        Material band = Mat("CrateBand", new Color(0.1f, 0.1f, 0.11f), false, 0.3f);
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Box("Body", t, new Vector3(0, 0.3f, 0), new Vector3(1.0f, 0.6f, 0.7f), wood, true);
        Transform lidHinge = Child(t, "Lid Hinge", new Vector3(0, 0.6f, -0.35f));
        PrimR(PrimitiveType.Cylinder, "Lid", lidHinge, new Vector3(0, 0, 0.35f), new Vector3(0.7f, 0.5f, 0.7f), new Vector3(0, 0, 90f), wood);
        Box("Inside", t, new Vector3(0, 0.601f, 0), new Vector3(0.9f, 0.004f, 0.62f), Mat("Void", new Color(0.005f, 0.005f, 0.005f)));
        float[] bx = { -0.35f, 0.35f };
        foreach (float ax in bx)
        {
            Box("Band", t, new Vector3(ax, 0.3f, 0), new Vector3(0.06f, 0.62f, 0.72f), band);
            PrimR(PrimitiveType.Cylinder, "Lid Band", lidHinge, new Vector3(ax, 0, 0.35f), new Vector3(0.72f, 0.03f, 0.72f), new Vector3(0, 0, 90f), band);
        }
        Box("Lock Plate", t, new Vector3(0, 0.5f, 0.36f), new Vector3(0.12f, 0.16f, 0.02f), brass);
        Prim(PrimitiveType.Sphere, "Keyhole", t, new Vector3(0, 0.49f, 0.375f), Vector3.one * 0.03f, Mat("Void", new Color(0.005f, 0.005f, 0.005f)), false, false);
        float[] fx = { -0.45f, 0.45f };
        foreach (float ax in fx) foreach (float az in new float[] { -0.3f, 0.3f })
                Box("Corner", t, new Vector3(ax, 0.05f, az), new Vector3(0.1f, 0.1f, 0.1f), band);

        // the heavy lid lifts on its back hinges and thumps against the stop
        AddOpenable(t.gameObject, 24f, 4.5f, 0.3f, 0.35f, "hinge", "latch", "latch", 0.7f, 0f, Swing(lidHinge, new Vector3(-110f, 0, 0)));
    }

    // creepy portraits on some walls
    static void MakePaintings(Plan p, int index, Transform parent)
    {
        System.Random r = new System.Random(500 + index);
        Material frame = Mat("PaintFrame", new Color(0.18f, 0.12f, 0.05f));
        Material[] canvas = { Mat("Paint1", new Color(0.12f, 0.14f, 0.1f)), Mat("Paint2", new Color(0.16f, 0.1f, 0.08f)), Mat("Paint3", new Color(0.08f, 0.1f, 0.15f)) };
        Material face = Mat("PaintFace", new Color(0.55f, 0.5f, 0.42f));
        Material dot = Mat("PaintEye", new Color(0.02f, 0.02f, 0.02f));
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        for (int x = 0; x < Plan.W; x++)
            for (int y = 0; y < Plan.H; y++)
            {
                if (p.g[x, y] != '.') continue;
                for (int i = 0; i < 4; i++)
                {
                    if (p.IsFloor(x + dx[i], y + dy[i])) continue;
                    if (r.NextDouble() > 0.16) continue;
                    Vector3 dir = new Vector3(dx[i], 0, dy[i]);
                    Vector3 c = new Vector3(x * T, 1.7f, y * T) + dir * (T / 2f - 0.2f - 0.03f);
                    float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                    GameObject pic = Piece("Portrait", parent, c, yaw);
                    pic.transform.localRotation = Quaternion.Euler(0, yaw, (float)(r.NextDouble() * 14 - 7));
                    Box("Frame", pic.transform, Vector3.zero, new Vector3(0.75f, 0.95f, 0.05f), frame);
                    Box("Canvas", pic.transform, new Vector3(0, 0, 0.03f), new Vector3(0.62f, 0.82f, 0.02f), canvas[r.Next(3)]);
                    Prim(PrimitiveType.Sphere, "Face", pic.transform, new Vector3(0, 0.07f, 0.045f), new Vector3(0.26f, 0.34f, 0.02f), face, false, false);
                    Prim(PrimitiveType.Sphere, "Eye", pic.transform, new Vector3(-0.055f, 0.1f, 0.055f), new Vector3(0.05f, 0.04f, 0.01f), dot, false, false);
                    Prim(PrimitiveType.Sphere, "Eye", pic.transform, new Vector3(0.055f, 0.1f, 0.055f), new Vector3(0.05f, 0.04f, 0.01f), dot, false, false);
                    Box("Body", pic.transform, new Vector3(0, -0.28f, 0.04f), new Vector3(0.4f, 0.22f, 0.015f), dot);
                }
            }
    }

    static void MakeBookshelf(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back; float yaw = FaceYaw(p, x, y, out back);
        GameObject s = Piece("Bookshelf", parent, Place(pos, back, 0.2f), yaw);
        Material wood = Mat("ShelfWood", new Color(0.17f, 0.1f, 0.06f));
        Material[] bk = { Mat("BookA", new Color(0.3f, 0.08f, 0.08f)), Mat("BookB", new Color(0.08f, 0.15f, 0.1f)), Mat("BookC", new Color(0.12f, 0.1f, 0.2f)),
                          Mat("BookD", new Color(0.25f, 0.2f, 0.1f)), Mat("BookE", new Color(0.18f, 0.18f, 0.16f)) };
        Box("Body", s.transform, new Vector3(0, 1.15f, -0.05f), new Vector3(1.4f, 2.3f, 0.3f), wood, true);
        Box("Side L", s.transform, new Vector3(-0.7f, 1.15f, 0), new Vector3(0.05f, 2.3f, 0.4f), wood);
        Box("Side R", s.transform, new Vector3(0.7f, 1.15f, 0), new Vector3(0.05f, 2.3f, 0.4f), wood);
        Box("Top", s.transform, new Vector3(0, 2.32f, 0), new Vector3(1.5f, 0.05f, 0.44f), wood);
        for (int r = 0; r < 4; r++)
        {
            float baseY = 0.1f + r * 0.55f;
            Box("Board", s.transform, new Vector3(0, baseY - 0.03f, 0.02f), new Vector3(1.4f, 0.04f, 0.4f), wood);
            float bx = -0.62f;
            while (bx < 0.6f)
            {
                if (Random.value < 0.12f) { bx += 0.14f; continue; }      // a missing book
                float w = Random.Range(0.05f, 0.11f);
                float h = Random.Range(0.26f, 0.43f);
                GameObject b = Box("Book", s.transform, new Vector3(bx + w / 2f, baseY + h / 2f - 0.01f, 0.12f), new Vector3(w, h, 0.2f), bk[Random.Range(0, bk.Length)]);
                if (Random.value < 0.12f) b.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-18f, 18f));
                bx += w + 0.005f;
            }
        }
    }

    static void MakeSofa(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back; float yaw = FaceYaw(p, x, y, out back);
        GameObject s = Piece("Old Sofa", parent, Place(pos, back, 0.45f), yaw);
        Material fab = Mat("SofaFabric", new Color(0.24f, 0.1f, 0.08f));
        Material cush = Mat("SofaCushion", new Color(0.3f, 0.14f, 0.11f));
        Material leg = Mat("ChairWood", new Color(0.2f, 0.12f, 0.07f));
        Material stuff = Mat("Stuffing", new Color(0.6f, 0.58f, 0.5f));
        Box("Base", s.transform, new Vector3(0, 0.27f, 0), new Vector3(1.8f, 0.34f, 0.9f), fab, true);
        Box("Back", s.transform, new Vector3(0, 0.78f, -0.36f), new Vector3(1.8f, 0.6f, 0.18f), fab);
        Box("Arm L", s.transform, new Vector3(-0.87f, 0.55f, 0.02f), new Vector3(0.14f, 0.5f, 0.9f), fab);
        Box("Arm R", s.transform, new Vector3(0.87f, 0.55f, 0.02f), new Vector3(0.14f, 0.5f, 0.9f), fab);
        Box("Cushion L", s.transform, new Vector3(-0.42f, 0.52f, 0.08f), new Vector3(0.8f, 0.14f, 0.66f), cush);
        PrimR(PrimitiveType.Cube, "Cushion R", s.transform, new Vector3(0.42f, 0.5f, 0.08f), new Vector3(0.8f, 0.14f, 0.66f), new Vector3(0, 0, -7f), cush);
        float[] lx = { -0.8f, 0.8f };
        float[] lz = { -0.35f, 0.35f };
        foreach (float ax in lx) foreach (float az in lz)
                Box("Foot", s.transform, new Vector3(ax, 0.05f, az), new Vector3(0.08f, 0.1f, 0.08f), leg);
        Box("Tear", s.transform, new Vector3(0.3f, 0.85f, -0.265f), new Vector3(0.3f, 0.03f, 0.01f), Mat("Void", new Color(0.005f, 0.005f, 0.005f)));
        Prim(PrimitiveType.Sphere, "Stuffing", s.transform, new Vector3(0.45f, 0.82f, -0.28f), new Vector3(0.14f, 0.08f, 0.06f), stuff, false, false);
    }

    static void MakeNightstand(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back; float yaw = FaceYaw(p, x, y, out back);
        GameObject s = Piece("Nightstand", parent, Place(pos, back, 0.2f), yaw);
        Material wood = Mat("DresserBody", new Color(0.16f, 0.1f, 0.06f));
        Material front = Mat("Drawer", new Color(0.28f, 0.18f, 0.1f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Material shade = Mat("LampShade", new Color(0.9f, 0.6f, 0.25f), true);
        Box("Body", s.transform, new Vector3(0, 0.28f, 0), new Vector3(0.5f, 0.56f, 0.4f), wood, true);
        Box("Top", s.transform, new Vector3(0, 0.58f, 0), new Vector3(0.56f, 0.04f, 0.46f), front);
        Transform nd = Child(s.transform, "Drawer", new Vector3(0, 0.38f, 0.205f));
        Box("Drawer Hole", s.transform, new Vector3(0, 0.38f, 0.202f), new Vector3(0.38f, 0.18f, 0.01f), Mat("Void", new Color(0.005f, 0.005f, 0.005f)));
        Box("Front", nd, Vector3.zero, new Vector3(0.4f, 0.2f, 0.02f), front);
        Prim(PrimitiveType.Sphere, "Knob", nd, new Vector3(0, 0, 0.025f), Vector3.one * 0.04f, brass, false, false);
        Box("Tray Floor", nd, new Vector3(0, -0.07f, -0.16f), new Vector3(0.36f, 0.02f, 0.32f), wood);
        Box("Tray Side L", nd, new Vector3(-0.17f, -0.01f, -0.16f), new Vector3(0.02f, 0.14f, 0.32f), wood);
        Box("Tray Side R", nd, new Vector3(0.17f, -0.01f, -0.16f), new Vector3(0.02f, 0.14f, 0.32f), wood);
        Openable nso = AddOpenable(s, 30f, 7f, 0.12f, 0.5f, "drawer", "latch", "", 0.5f, 0f, Slide(nd, new Vector3(0, 0, 0.22f)));
        nso.haunted = true; nso.hauntRange = 3.5f;       // it slides open by itself when you walk past
        Prim(PrimitiveType.Cylinder, "Lamp Base", s.transform, new Vector3(0, 0.62f, 0), new Vector3(0.1f, 0.015f, 0.1f), brass, false, false);
        Prim(PrimitiveType.Cylinder, "Lamp Stem", s.transform, new Vector3(0, 0.7f, 0), new Vector3(0.02f, 0.08f, 0.02f), brass, false, false);
        PrimR(PrimitiveType.Cylinder, "Lamp Shade", s.transform, new Vector3(0, 0.82f, 0), new Vector3(0.16f, 0.07f, 0.16f), new Vector3(0, 0, 8f), shade);
        AddLight(s.transform, "Lamp Light", LightType.Point, new Color(1f, 0.65f, 0.3f), 0.3f, 3.5f, new Vector3(0, 0.85f, 0));
    }

    static void MakeClock(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back; float yaw = FaceYaw(p, x, y, out back);
        GameObject c = Piece("Grandfather Clock", parent, Place(pos, back, 0.21f), yaw);
        Material wood = Mat("ClockWood", new Color(0.14f, 0.08f, 0.04f));
        Material faceM = Mat("ClockFace", new Color(0.7f, 0.68f, 0.58f));
        Material dark = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Box("Body", c.transform, new Vector3(0, 1.05f, 0), new Vector3(0.5f, 2.1f, 0.35f), wood, true);
        Box("Base", c.transform, new Vector3(0, 0.12f, 0), new Vector3(0.6f, 0.24f, 0.42f), wood);
        Box("Hood", c.transform, new Vector3(0, 2.2f, 0), new Vector3(0.62f, 0.3f, 0.42f), wood);
        Box("Crown", c.transform, new Vector3(0, 2.4f, 0), new Vector3(0.68f, 0.1f, 0.46f), wood);
        PrimR(PrimitiveType.Cylinder, "Face", c.transform, new Vector3(0, 1.82f, 0.18f), new Vector3(0.34f, 0.01f, 0.34f), new Vector3(90f, 0, 0), faceM);
        PrimR(PrimitiveType.Cube, "Hour Hand", c.transform, new Vector3(0.03f, 1.85f, 0.195f), new Vector3(0.015f, 0.1f, 0.008f), new Vector3(0, 0, -50f), dark);
        PrimR(PrimitiveType.Cube, "Minute Hand", c.transform, new Vector3(-0.04f, 1.87f, 0.195f), new Vector3(0.012f, 0.15f, 0.008f), new Vector3(0, 0, 30f), dark);
        Box("Glass Window", c.transform, new Vector3(0, 0.95f, 0.18f), new Vector3(0.28f, 0.85f, 0.01f), dark);
        Transform pivot = Child(c.transform, "Pendulum", new Vector3(0, 1.3f, 0.19f));
        Box("Rod", pivot, new Vector3(0, -0.3f, 0), new Vector3(0.012f, 0.6f, 0.01f), brass);
        PrimR(PrimitiveType.Cylinder, "Bob", pivot, new Vector3(0, -0.62f, 0), new Vector3(0.14f, 0.008f, 0.14f), new Vector3(90f, 0, 0), brass);
        GrandfatherClock gc = c.AddComponent<GrandfatherClock>();
        gc.pendulum = pivot;
    }

    static void MakeBathtub(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back; float yaw = FaceYaw(p, x, y, out back);
        GameObject t = Piece("Bathtub", parent, Place(pos, back, 0.4f), yaw);
        Material porc = Mat("BathPorc", new Color(0.62f, 0.62f, 0.56f));
        Material water = Mat("BloodWater", new Color(0.22f, 0.03f, 0.03f), false, 0.8f);
        Material dark = Mat("TableDark", new Color(0.16f, 0.1f, 0.06f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Box("Shell", t.transform, new Vector3(0, 0.3f, 0), new Vector3(1.7f, 0.55f, 0.8f), porc, true);
        Box("Water", t.transform, new Vector3(0, 0.58f, 0), new Vector3(1.5f, 0.02f, 0.6f), water);
        Box("Rim Front", t.transform, new Vector3(0, 0.6f, 0.36f), new Vector3(1.74f, 0.05f, 0.12f), porc);
        Box("Rim Back", t.transform, new Vector3(0, 0.6f, -0.36f), new Vector3(1.74f, 0.05f, 0.12f), porc);
        Box("Rim L", t.transform, new Vector3(-0.81f, 0.6f, 0), new Vector3(0.12f, 0.05f, 0.84f), porc);
        Box("Rim R", t.transform, new Vector3(0.81f, 0.6f, 0), new Vector3(0.12f, 0.05f, 0.84f), porc);
        float[] fx = { -0.7f, 0.7f };
        float[] fz = { -0.3f, 0.3f };
        foreach (float ax in fx) foreach (float az in fz)
                Prim(PrimitiveType.Sphere, "Claw Foot", t.transform, new Vector3(ax, 0.05f, az), new Vector3(0.14f, 0.1f, 0.14f), dark, false, false);
        Prim(PrimitiveType.Cylinder, "Faucet", t.transform, new Vector3(0.7f, 0.75f, -0.33f), new Vector3(0.04f, 0.1f, 0.04f), brass, false, false);
        PrimR(PrimitiveType.Cylinder, "Spout", t.transform, new Vector3(0.7f, 0.86f, -0.25f), new Vector3(0.03f, 0.06f, 0.03f), new Vector3(90f, 0, 0), brass);
        Box("Hand Print", t.transform, new Vector3(-0.3f, 0.62f, 0.43f), new Vector3(0.1f, 0.12f, 0.005f), water);
    }

    static void MakeCounter(Plan p, int x, int y, Transform parent, Vector3 pos)
    {
        Vector3 back; float yaw = FaceYaw(p, x, y, out back);
        GameObject c = Piece("Counter", parent, Place(pos, back, 0.3f), yaw);
        Material body = Mat("DresserBody", new Color(0.16f, 0.1f, 0.06f));
        Material top = Mat("CounterTop", new Color(0.33f, 0.31f, 0.27f));
        Material dark = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);
        Material plate = Mat("Plate", new Color(0.6f, 0.58f, 0.5f));
        Box("Body", c.transform, new Vector3(0, 0.46f, 0), new Vector3(1.5f, 0.92f, 0.6f), body, true);
        Box("Top", c.transform, new Vector3(0, 0.95f, 0.02f), new Vector3(1.56f, 0.05f, 0.66f), top);
        Box("Door Seam", c.transform, new Vector3(0, 0.45f, 0.302f), new Vector3(0.02f, 0.8f, 0.01f), dark);
        Box("Door Seam", c.transform, new Vector3(-0.5f, 0.45f, 0.302f), new Vector3(0.02f, 0.8f, 0.01f), dark);
        Transform cd = Child(c.transform, "Cabinet Door Hinge", new Vector3(-0.5f, 0.45f, 0.31f));
        Box("Cabinet Dark", c.transform, new Vector3(-0.25f, 0.45f, 0.3f), new Vector3(0.46f, 0.78f, 0.01f), dark);
        Box("Cabinet Door", cd, new Vector3(0.245f, 0, 0), new Vector3(0.48f, 0.8f, 0.02f), body);
        Prim(PrimitiveType.Sphere, "Handle", cd, new Vector3(0.44f, 0.05f, 0.025f), Vector3.one * 0.04f, brass, false, false);
        Openable cso = AddOpenable(c, 20f, 5.5f, 0.15f, 0.6f, "hinge", "latch", "", 0.5f, 0f, Swing(cd, new Vector3(0, -100f, 0)));
        cso.haunted = true; cso.hauntRange = 4f;
        Prim(PrimitiveType.Sphere, "Handle", c.transform, new Vector3(0.06f, 0.5f, 0.32f), Vector3.one * 0.04f, brass, false, false);
        Box("Sink", c.transform, new Vector3(0.35f, 0.975f, 0.04f), new Vector3(0.5f, 0.03f, 0.36f), dark);
        Prim(PrimitiveType.Cylinder, "Faucet", c.transform, new Vector3(0.35f, 1.08f, -0.2f), new Vector3(0.03f, 0.08f, 0.03f), brass, false, false);
        PrimR(PrimitiveType.Cylinder, "Plate", c.transform, new Vector3(-0.5f, 1.0f, 0.0f), new Vector3(0.3f, 0.012f, 0.3f), new Vector3(0, 0, 8f), plate);
    }

    // a chair that has been knocked over / left in the middle of the room
    static void MakeChair(Transform parent, Vector3 pos)
    {
        Material wood = Mat("ChairWood", new Color(0.2f, 0.12f, 0.07f));
        bool fallen = Random.value < 0.5f;
        GameObject c = Piece("Old Chair", parent, pos + new Vector3(Random.Range(-0.2f, 0.2f), fallen ? 0.25f : 0f, Random.Range(-0.2f, 0.2f)), Random.Range(0f, 360f));
        if (fallen) c.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 88f);
        BoxCollider bc = c.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 0.45f, 0);
        bc.size = new Vector3(0.5f, 0.9f, 0.5f);
        Box("Seat", c.transform, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.45f), wood);
        Box("Back", c.transform, new Vector3(0, 0.78f, -0.21f), new Vector3(0.45f, 0.6f, 0.04f), wood);
        Box("Slat", c.transform, new Vector3(0, 0.78f, -0.21f), new Vector3(0.1f, 0.5f, 0.05f), Mat("DoorTrim", new Color(0.14f, 0.08f, 0.045f)));
        float[] o = { -0.2f, 0.2f };
        foreach (float ax in o) foreach (float az in o)
                Box("Leg", c.transform, new Vector3(ax, 0.22f, az), new Vector3(0.04f, 0.44f, 0.04f), wood);
    }

    static void MakeRug(Transform parent, Vector3 pos)
    {
        Material rug = Mat("Rug", new Color(0.22f, 0.05f, 0.06f));
        Material border = Mat("RugBorder", new Color(0.1f, 0.04f, 0.03f));
        GameObject r = Piece("Old Rug", parent, pos, Random.Range(-15f, 15f));
        Box("Border", r.transform, new Vector3(0, 0.01f, 0), new Vector3(2.4f, 0.02f, 1.7f), border);
        Box("Rug", r.transform, new Vector3(0, 0.02f, 0), new Vector3(2.15f, 0.02f, 1.45f), rug);
        Box("Stain", r.transform, new Vector3(0.3f, 0.035f, 0.1f), new Vector3(0.5f, 0.005f, 0.4f), Mat("Blood", new Color(0.25f, 0.02f, 0.02f)));
    }

    static void MakeChandelier(Transform parent, Vector3 pos)
    {
        MeshGen.Parts parts = MeshGen.Chandelier();
        GameObject c = Piece("Chandelier", parent, new Vector3(pos.x, 2.9f, pos.z), 0);
        MeshPart("Iron", c.transform, Vector3.zero, parts["Iron"], "Chandelier_Iron", Mat("ChandIron", new Color(0.16f, 0.13f, 0.1f), false, 0.55f), false);
        MeshPart("Crystals", c.transform, Vector3.zero, parts["Crystal"], "Chandelier_Crystal", Mat("ChandCrystal", new Color(0.8f, 0.9f, 1f), false, 0.95f), false);
        MeshPart("Wax", c.transform, Vector3.zero, parts["Wax"], "Chandelier_Wax", Mat("ChandWax", new Color(0.78f, 0.72f, 0.55f), false, 0.25f), false);
        MeshPart("Flames", c.transform, Vector3.zero, parts["Flame"], "Chandelier_Flame", Mat("ChandFlame", new Color(1f, 0.62f, 0.2f), true), false);
        AddLight(c.transform, "Candle Light", LightType.Point, new Color(1f, 0.7f, 0.3f), 0.8f, 5f, new Vector3(0, -0.4f, 0));

        FallingObject f = c.AddComponent<FallingObject>();
        f.groundY = 0.78f;
        f.triggerDistance = 1.8f;
    }

    static void MakePanel(Plan p, int x, int y, Transform parent, Vector3 pos, string answer)
    {
        Vector3 back;
        float yaw = FaceYaw(p, x, y, out back);
        GameObject g = Piece("Symbol Panel", parent, Place(pos, back, 0.15f), yaw);
        Prim(PrimitiveType.Cube, "Body", g.transform, new Vector3(0, 0.9f, 0), new Vector3(1f, 1.6f, 0.3f), Mat("Panel", new Color(0.08f, 0.08f, 0.1f)), true, false);
        Prim(PrimitiveType.Cube, "Screen", g.transform, new Vector3(0, 1.2f, 0.16f), new Vector3(0.7f, 0.5f, 0.02f), Mat("PanelScreen", new Color(0.1f, 0.9f, 0.3f), true), false, false);
        AddLight(g.transform, "Panel Light", LightType.Point, new Color(0.2f, 1f, 0.4f), 0.6f, 4f, new Vector3(0, 1.2f, 0.6f));

        Interactable it = g.AddComponent<Interactable>();
        it.kind = InteractKind.Puzzle;
        it.label = "Use the symbol panel";
        it.answer = answer;
    }

    static void MakeBattery(Transform parent, Vector3 pos)
    {
        float yaw = (Mathf.Abs(pos.x * 37.1f + pos.z * 91.7f) % 1f) * 360f;
        GameObject b = MeshPart("Battery", parent, pos + new Vector3(0, 0.1f, 0), MeshGen.Battery(), "Battery",
            Mat("Battery", Color.white, false, 0.65f, "battery"), false);
        b.transform.localScale = Vector3.one * 1.6f;
        b.transform.localRotation = Quaternion.Euler(0, yaw, 90);
        AddLight(b.transform, "Battery Glow", LightType.Point, new Color(1f, 0.85f, 0.2f), 0.4f, 2.5f, new Vector3(0, 0.1f, 0.1f));
        Interactable it = b.AddComponent<Interactable>();
        it.kind = InteractKind.Pickup;
        it.item = ItemType.Battery;
        it.label = "Take the battery";
    }

    static void MakeSheet(Transform parent, Vector3 pos, int x)
    {
        Material m = Mat("Laundry", new Color(0.6f, 0.6f, 0.55f));
        bool acrossX = (x % 4 == 0);   // lines at x = 4, 8, 12 face the player
        Vector3 scale = acrossX ? new Vector3(0.1f, 1.8f, T * 0.9f) : new Vector3(T * 0.9f, 1.8f, 0.1f);
        Prim(PrimitiveType.Cube, "Sheet", parent, pos + new Vector3(0, 1.4f, 0), scale, m, false, false);
    }

    // The hungry cat on the ground floor. It sits in the hallway and will not move until you feed it.
    static void MakeCat(Transform parent, Vector3 pos)
    {
        GameObject cat = Piece("Hungry Cat", parent, pos, 0);
        BoxCollider col = cat.AddComponent<BoxCollider>();   // blocks the corridor
        col.center = new Vector3(0, 1f, 0);
        col.size = new Vector3(T, 2f, T);

        CatAnim anim = BuildCatModel(cat);
        anim.turnToPlayer = true;

        Interactable it = cat.AddComponent<Interactable>();
        it.kind = InteractKind.Cat;
        it.label = "Feed the cat";
    }

    // The same cat on the roof. It only shows up after you fell through the roof once, and walks you to the ball
    // the safe way. It has no collider, so it never gets in your way.
    static void MakeGuideCat(Transform root, Plan p)
    {
        Vector3[] path = SafeCatPath(p);
        GameObject cat = Piece("Guide Cat", root, path.Length > 1 ? path[1] : Vector3.zero, 0);
        CatAnim anim = BuildCatModel(cat);
        anim.turnToPlayer = false;
        CatGuide g = cat.AddComponent<CatGuide>();
        g.path = path;
        g.anim = anim;
        cat.SetActive(false);
    }

    // A small, round ginger cat with white socks, big shiny eyes, a pink nose and a red collar with a golden bell.
    // Every part that moves (head, eyes, legs, tail) sits on its own pivot for CatAnim.
    static CatAnim BuildCatModel(GameObject cat)
    {
        MeshGen.Parts parts = MeshGen.Cat();
        Material fur = Mat("CatGinger", new Color(1f, 0.97f, 0.92f), false, 0.12f, "catfur");
        Material cream = Mat("CatCream", new Color(0.95f, 0.91f, 0.83f), false, 0.1f);
        Material pink = Mat("CatPink", new Color(0.96f, 0.56f, 0.63f), false, 0.3f);
        Material iris = Mat("CatIris", new Color(0.42f, 0.82f, 0.36f), false, 0.85f);
        Emit(iris, new Color(0.07f, 0.18f, 0.05f));            // a gentle glow so you see its eyes in the dark
        Material pupil = Mat("CatPupil", new Color(0.02f, 0.02f, 0.03f), false, 0.95f);
        Material shine = Mat("CatShine", new Color(1f, 1f, 1f), true);
        Material mouth = Mat("CatMouth", new Color(0.24f, 0.09f, 0.09f), false, 0.2f);
        Material whisk = Mat("CatWhiskerSoft", new Color(0.92f, 0.92f, 0.9f), false, 0.3f);
        Material collar = Mat("CatCollar", new Color(0.8f, 0.08f, 0.1f), false, 0.45f);
        Material bell = Mat("CatBell", new Color(0.95f, 0.72f, 0.2f), false, 0.85f);
        Emit(bell, new Color(0.15f, 0.1f, 0.02f));

        GameObject model = new GameObject("Model");
        model.transform.SetParent(cat.transform, false);
        MeshPart("Fur", model.transform, Vector3.zero, parts["Fur"], "Cat_Body", fur, true);
        MeshPart("White Bib", model.transform, Vector3.zero, parts["Cream"], "Cat_Cream", cream, false);
        MeshPart("Collar", model.transform, Vector3.zero, parts["Collar"], "Cat_Collar", collar, false);
        MeshPart("Bell", model.transform, Vector3.zero, parts["Bell"], "Cat_Bell", bell, false);

        Transform head = Child(model.transform, "Head", V3(MeshGen.CatHeadPivot));
        MeshPart("Head Fur", head, Vector3.zero, parts["Head"], "Cat_Head", fur, true);
        MeshPart("Muzzle", head, Vector3.zero, parts["HeadCream"], "Cat_Muzzle", cream, false);
        MeshPart("Nose Ears Cheeks", head, Vector3.zero, parts["Pink"], "Cat_Pink", pink, false);
        MeshPart("Smile", head, Vector3.zero, parts["Mouth"], "Cat_Mouth", mouth, false);
        MeshPart("Whiskers", head, Vector3.zero, parts["Whisker"], "Cat_Whiskers2", whisk, false);
        Vector3 eyeC = new Vector3(-0.155f, 0.086f, 0f);       // the eyes squash around their own centre when it blinks
        Transform eyes = Child(head, "Eyes", eyeC);
        MeshPart("Iris", eyes, -eyeC, parts["Iris"], "Cat_Iris", iris, false);
        MeshPart("Pupil", eyes, -eyeC, parts["Pupil"], "Cat_Pupil", pupil, false);
        MeshPart("Sparkle", eyes, -eyeC, parts["Shine"], "Cat_Shine", shine, false);

        string[] legNames = { "Leg Front Left", "Leg Front Right", "Leg Back Left", "Leg Back Right" };
        Transform[] legs = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            legs[i] = Child(model.transform, legNames[i], V3(MeshGen.CatLegPivots[i]));
            MeshPart("Leg", legs[i], Vector3.zero, parts["Leg"], "Cat_Leg", fur, true);
            MeshPart("White Sock", legs[i], Vector3.zero, parts["Paw"], "Cat_Paw", cream, false);
        }

        Transform tail = Child(model.transform, "Tail", V3(MeshGen.CatTailRoot));
        MeshPart("Tail Fur", tail, Vector3.zero, parts["Tail"], "Cat_Tail", fur, true);
        MeshPart("Tail Tip", tail, Vector3.zero, parts["TailTip"], "Cat_TailTip", cream, false);

        // a small warm light so you can always see how cute it is
        AddLight(cat.transform, "Cat Glow", LightType.Point, new Color(1f, 0.82f, 0.6f), 0.4f, 2.4f, new Vector3(-0.3f, 0.9f, 0f));

        CatAnim anim = cat.AddComponent<CatAnim>();
        anim.model = model.transform;
        anim.head = head;
        anim.eyes = eyes;
        anim.legs = legs;
        anim.tail = tail;
        return anim;
    }

    static Vector3 V3(float[] a) { return new Vector3(a[0], a[1], a[2]); }

    // ---------------- roof: rotten boards (trap) and harmless old patches ----------------
    // Both look exactly the same: a patch of weathered planks nailed over the tar.
    // The real trap has nothing under its planks but a dark drop to the floor below.
    static void MakeBoardPatch(Transform parent, Vector3 pos, int x, int y, bool real)
    {
        System.Random r = new System.Random(x * 73 + y * 31 + 5);
        Material plank = MatPBR("PatchPlank", new Color(0.92f, 0.86f, 0.8f), 0.1f, "r_wood");
        Material plankDark = MatPBR("PatchPlankDark", new Color(0.7f, 0.64f, 0.58f), 0.1f, "r_wood");
        Material nail = Mat("PatchNail", new Color(0.12f, 0.12f, 0.12f), false, 0.5f);
        Material voidM = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material moss = Mat("PatchMoss", new Color(0.12f, 0.16f, 0.08f), false, 0.05f);

        GameObject g = Piece(real ? "Rotten Boards (trap)" : "Old Boards", parent, pos, 0);
        RoofTrap trap = g.AddComponent<RoofTrap>();
        trap.real = real;

        // what you stand on: for the real trap this is the only floor here, and it goes away when the boards break
        BoxCollider stand = g.AddComponent<BoxCollider>();
        stand.center = new Vector3(0, -0.5f, 0);
        stand.size = new Vector3(T, 1f, T);
        trap.floorCollider = stand;

        Transform boards = Child(g.transform, "Boards", Vector3.zero);
        trap.boards = boards;
        // the real trap has no roof under it, only a thin tar skin (so from every angle it looks like a fake patch)
        if (real) RBox("Tar Skin", boards, new Vector3(0, -0.01f, 0), new Vector3(T, 0.02f, T), floorMats[RoomAt(x, y)], 3f);

        float w = T / 5f;
        bool alongX = true;                                          // planks are built along x...
        if (r.Next(2) == 0) boards.localRotation = Quaternion.Euler(0, 90f, 0);   // ...and half the patches are turned
        for (int i = 0; i < 5; i++)
        {
            float off = -T / 2f + w * (i + 0.5f);
            float len = T - 0.06f - (float)r.NextDouble() * 0.12f;
            float h = 0.012f + (float)r.NextDouble() * 0.012f;
            Vector3 c = alongX ? new Vector3(0, h, off) : new Vector3(off, h, 0);
            Vector3 sz = alongX ? new Vector3(len, 0.035f, w - 0.025f) : new Vector3(w - 0.025f, 0.035f, len);
            GameObject b = PrimR(PrimitiveType.Cube, "Plank", boards, c, sz, new Vector3(0, (float)(r.NextDouble() - 0.5) * 3f, (float)(r.NextDouble() - 0.5) * 2f), i % 2 == 0 ? plank : plankDark);
            UVBox(b, 0.75f);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 np = alongX ? new Vector3(k * (len / 2f - 0.08f), h + 0.02f, off) : new Vector3(off, h + 0.02f, k * (len / 2f - 0.08f));
                Prim(PrimitiveType.Cylinder, "Nail", boards, np, new Vector3(0.025f, 0.004f, 0.025f), nail, false, false);
            }
            if (r.NextDouble() < 0.35)
                Prim(PrimitiveType.Sphere, "Moss", boards, c + new Vector3((float)(r.NextDouble() - 0.5) * 0.5f, 0.02f, (float)(r.NextDouble() - 0.5) * 0.5f), new Vector3(0.18f, 0.015f, 0.12f), moss, false, false);
            b.name = "Plank " + (i + 1);
        }

        if (!real) return;

        // the drop under the boards: a dark shaft (no colliders, you fall straight through)
        Transform pit = Child(g.transform, "Pit", Vector3.zero);
        float hw = T / 2f - 0.02f;
        Box("Pit Side", pit, new Vector3(hw, -2f, 0), new Vector3(0.04f, 4f, T), voidM);
        Box("Pit Side", pit, new Vector3(-hw, -2f, 0), new Vector3(0.04f, 4f, T), voidM);
        Box("Pit Side", pit, new Vector3(0, -2f, hw), new Vector3(T, 4f, 0.04f), voidM);
        Box("Pit Side", pit, new Vector3(0, -2f, -hw), new Vector3(T, 4f, 0.04f), voidM);
        Box("Pit Bottom", pit, new Vector3(0, -4f, 0), new Vector3(T, 0.04f, T), voidM);

        // after the boards break: splintered ends around the hole, and an invisible fence so you do not walk in again
        GameObject rim = new GameObject("Broken Rim");
        rim.transform.SetParent(g.transform, false);
        for (int side = 0; side < 4; side++)
        {
            Transform sdT = Child(rim.transform, "Edge", Vector3.zero);
            sdT.localRotation = Quaternion.Euler(0, side * 90f, 0);
            for (int k = 0; k < 4; k++)
            {
                float len = 0.12f + (float)r.NextDouble() * 0.22f;
                PrimR(PrimitiveType.Cube, "Splinter", sdT, new Vector3(-T / 2f + 0.2f + k * 0.36f, -0.02f, T / 2f - len / 2f), new Vector3(0.12f, 0.03f, len),
                    new Vector3(-10f - (float)r.NextDouble() * 25f, (float)(r.NextDouble() - 0.5) * 20f, 0), k % 2 == 0 ? plank : plankDark);
            }
        }
        Box("Tar Edge", rim.transform, new Vector3(0, -0.02f, 0), new Vector3(T + 0.02f, 0.02f, 0.02f), voidM);
        rim.SetActive(false);
        trap.brokenRim = rim;

        BoxCollider fence = g.AddComponent<BoxCollider>();
        fence.center = new Vector3(0, 1f, 0);
        fence.size = new Vector3(T * 0.9f, 2f, T * 0.9f);
        fence.enabled = false;
        trap.barrier = fence;
    }

    // ---------------- roof: glass skylight (warm light from the house below shines up through it) ----------------
    static void MakeSkylight(Transform walls, Vector3 pos)
    {
        Material curb = ConcreteMat();
        Material frame = DarkMetalMat();
        Material glass = Mat("SkyGlass", new Color(0.55f, 0.42f, 0.22f), true);
        GameObject g = Piece("Skylight", walls, pos, 0);
        RBox("Curb", g.transform, new Vector3(0, 0.25f, 0), new Vector3(1.3f, 0.5f, T), curb, 1f, true);
        PrimR(PrimitiveType.Cube, "Glass", g.transform, new Vector3(0, 0.6f, 0), new Vector3(1.2f, 0.03f, T - 0.06f), new Vector3(0, 0, 12f), glass);
        for (int i = -1; i <= 1; i++)
            PrimR(PrimitiveType.Cube, "Glazing Bar", g.transform, new Vector3(0, 0.62f, i * 0.48f), new Vector3(1.24f, 0.05f, 0.05f), new Vector3(0, 0, 12f), frame);
        PrimR(PrimitiveType.Cube, "Ridge", g.transform, new Vector3(0, 0.62f, 0), new Vector3(0.05f, 0.05f, T), new Vector3(0, 0, 12f), frame);
        AddLight(g.transform, "Light From Below", LightType.Point, new Color(1f, 0.7f, 0.35f), 0.7f, 4f, new Vector3(0, 1.1f, 0));
    }

    // ---------------- roof: air-conditioning box with a fan on top ----------------
    static void MakeACUnit(Transform walls, Vector3 pos, int x, int y)
    {
        Material metal = MetalMat();
        Material dark = Mat("Void", new Color(0.005f, 0.005f, 0.005f));
        Material grille = Mat("ACGrille", new Color(0.12f, 0.12f, 0.13f), false, 0.5f);
        GameObject g = Piece("AC Unit", walls, pos, ((x + y) % 2) * 90f);
        RBox("Body", g.transform, new Vector3(0, 0.55f, 0), new Vector3(1.25f, 1.1f, 1.1f), metal, 1f, true);
        Box("Base", g.transform, new Vector3(0, 0.05f, 0), new Vector3(1.35f, 0.1f, 1.2f), grille);
        Prim(PrimitiveType.Cylinder, "Fan Hole", g.transform, new Vector3(0, 1.105f, 0), new Vector3(0.8f, 0.01f, 0.8f), dark, false, false);
        Prim(PrimitiveType.Cylinder, "Fan Guard", g.transform, new Vector3(0, 1.12f, 0), new Vector3(0.84f, 0.01f, 0.84f), grille, false, false);
        for (int k = 0; k < 4; k++)
            PrimR(PrimitiveType.Cube, "Fan Blade", g.transform, new Vector3(0, 1.08f, 0), new Vector3(0.7f, 0.01f, 0.1f), new Vector3(0, k * 45f, 8f), grille);
        for (int k = 0; k < 6; k++)
            Box("Side Vent", g.transform, new Vector3(0, 0.3f + k * 0.12f, 0.556f), new Vector3(1.0f, 0.04f, 0.01f), grille);
        PrimR(PrimitiveType.Cylinder, "Pipe", g.transform, new Vector3(-0.7f, 0.3f, 0.3f), new Vector3(0.08f, 0.3f, 0.08f), new Vector3(0, 0, 90f), grille);
    }

    // ---------------- roof: old water tank on legs ----------------
    static void MakeWaterTank(Transform walls, Vector3 pos)
    {
        Material wood = WoodMat();
        Material iron = Mat("BedIron", new Color(0.07f, 0.07f, 0.08f), false, 0.3f);
        GameObject g = Piece("Water Tank", walls, pos, 0);
        BoxCollider col = g.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 1.4f, 0);
        col.size = new Vector3(T * 0.92f, 2.8f, T * 0.92f);
        float[] lc = { -0.5f, 0.5f };
        foreach (float ax in lc) foreach (float az in lc)
                Box("Leg", g.transform, new Vector3(ax, 0.6f, az), new Vector3(0.1f, 1.2f, 0.1f), iron);
        PrimR(PrimitiveType.Cube, "Brace", g.transform, new Vector3(0, 0.6f, 0.5f), new Vector3(1.3f, 0.05f, 0.05f), new Vector3(0, 0, 38f), iron);
        PrimR(PrimitiveType.Cube, "Brace", g.transform, new Vector3(0, 0.6f, -0.5f), new Vector3(1.3f, 0.05f, 0.05f), new Vector3(0, 0, -38f), iron);
        Prim(PrimitiveType.Cylinder, "Tank", g.transform, new Vector3(0, 1.9f, 0), new Vector3(1.3f, 0.7f, 1.3f), wood, false, false);
        Prim(PrimitiveType.Cylinder, "Hoop", g.transform, new Vector3(0, 1.55f, 0), new Vector3(1.33f, 0.04f, 1.33f), iron, false, false);
        Prim(PrimitiveType.Cylinder, "Hoop", g.transform, new Vector3(0, 2.25f, 0), new Vector3(1.33f, 0.04f, 1.33f), iron, false, false);
        Prim(PrimitiveType.Cylinder, "Lid", g.transform, new Vector3(0, 2.65f, 0), new Vector3(1.38f, 0.06f, 1.38f), iron, false, false);
    }

    static void MakeDoor(Transform walls, Vector3 pos)
    {
        Material wood = Mat("Door", new Color(0.35f, 0.2f, 0.08f));
        Material dark = Mat("DoorDark", new Color(0.16f, 0.09f, 0.04f));
        Material iron = Mat("BedIron", new Color(0.07f, 0.07f, 0.08f), false, 0.3f);
        Material brass = Mat("Brass", new Color(0.4f, 0.3f, 0.12f), false, 0.4f);

        // The door is inside the Walls folder so the ghosts cannot walk through it.
        // It hangs on a hinge at one edge, so it can swing open slowly when you unlock it.
        GameObject hinge = new GameObject("Stairs Door Hinge");
        hinge.transform.SetParent(walls, false);
        hinge.transform.localPosition = pos + new Vector3(0, 0, -T / 2f + 0.02f);

        GameObject d = Prim(PrimitiveType.Cube, "Stairs Door", hinge.transform, new Vector3(0, 1.5f, T / 2f - 0.02f),
            new Vector3(0.14f, 3f, T - 0.04f), wood, true, false);

        // planks, iron bands and knobs on both faces (they are not children of the scaled cube)
        Transform decor = Child(hinge.transform, "Door Decor", new Vector3(0, 1.5f, T / 2f - 0.02f));
        for (int side = -1; side <= 1; side += 2)
        {
            float fx = 0.075f * side;
            for (int k = -2; k <= 2; k++)
                Box("Plank Gap", decor, new Vector3(fx, 0, k * 0.27f), new Vector3(0.01f, 2.9f, 0.012f), dark);
            Box("Iron Band", decor, new Vector3(fx, 0.9f, 0), new Vector3(0.02f, 0.12f, T - 0.1f), iron);
            Box("Iron Band", decor, new Vector3(fx, -0.9f, 0), new Vector3(0.02f, 0.12f, T - 0.1f), iron);
            Prim(PrimitiveType.Sphere, "Door Knob", decor, new Vector3(0.11f * side, -0.1f, 0.55f), Vector3.one * 0.09f, brass, false, false);
        }

        // heavy: slow to swing, thumps against the wall at the end
        AddOpenable(hinge, 5.5f, 2.8f, 0.12f, 0.7f, "hinge", "latch", "latch", 0.9f, 0f, Swing(hinge.transform, new Vector3(0, -100f, 0)));

        Interactable it = d.AddComponent<Interactable>();
        it.kind = InteractKind.Door;
        it.label = "Open the stairs door";
    }

    static Transform MakeStairs(Transform root, Vector3 pos)
    {
        GameObject s = new GameObject("Stairs");
        s.transform.SetParent(root, false);
        s.transform.localPosition = pos;
        Material m = Mat("Steps", new Color(0.2f, 0.2f, 0.22f));
        for (int i = 0; i < 4; i++)
        {
            float h = 0.3f * (i + 1);
            Prim(PrimitiveType.Cube, "Step " + (i + 1), s.transform, new Vector3(-0.45f + i * 0.3f, h / 2f, 0), new Vector3(0.3f, h, 1.3f), m, false, false);
        }
        AddLight(s.transform, "Stairs Light", LightType.Point, new Color(0.3f, 1f, 0.5f), 0.6f, 5f, new Vector3(0, 2f, 0));
        return s.transform;
    }

    // ---------------- ghosts ----------------
    static void MakeGhosts(int index, Transform root)
    {
        if (index == 0)
        {
            MakeGhost(root, "Ghost (Wraith)", GhostType.Wraith, 2.8f, 22f, 14f, 30f, new Vector2Int(10, 2));
        }
        else if (index == 1)
        {
            MakeGhost(root, "Ghost (Bloody Wraith)", GhostType.Wraith, 3.2f, 26f, 10f, 20f, new Vector2Int(10, 8));
            MakeGhost(root, "Ghost (Shadow)", GhostType.Shadow, 2.6f, 22f, 12f, 40f, new Vector2Int(2, 2));
        }
        else
        {
            MakeGhost(root, "Ghost (Runner)", GhostType.Runner, 5.0f, 12f, 6f, 12f, new Vector2Int(13, 2));
            MakeGhost(root, "Ghost (Blinker)", GhostType.Blinker, 2.8f, 30f, 10f, 25f, new Vector2Int(13, 8));
        }
    }

    static void MakeGhost(Transform root, string name, GhostType type, float speed, float chase, float hide, float delay, Vector2Int tile)
    {
        GameObject ghost = new GameObject(name);
        ghost.transform.SetParent(root, false);
        ghost.transform.localPosition = new Vector3(tile.x * T, 0, tile.y * T);

        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(ghost.transform, false);
        Color lc; float li;

        Material eyeBlack = Mat("GhostEyeBlack", new Color(0.01f, 0.01f, 0.012f), false, 0.9f);
        switch (type)
        {
            case GhostType.Shadow:      // the tall stalker
            {
                MeshGen.Parts p = MeshGen.Stalker();
                Material cloth = Mat("GhostShade", Color.white, false, 0.1f, "shade");
                GameObject body = MeshPart("Body", vis.transform, Vector3.zero, p["Body"], "Stalker_Body", cloth, true);
                MeshPart("Arm Left", vis.transform, new Vector3(-0.24f, 1.6f, 0.02f), p["ArmL"], "Stalker_ArmL", cloth, true).name = "ArmL";
                MeshPart("Arm Right", vis.transform, new Vector3(0.24f, 1.6f, 0.02f), p["ArmR"], "Stalker_ArmR", cloth, true).name = "ArmR";
                Material glow = Mat("StalkerEye", new Color(0.9f, 0.95f, 1f), true);
                for (int s = -1; s <= 1; s += 2)
                    MeshPart("Eye", body.transform, new Vector3(s * 0.045f, 2.04f, 0.41f), MeshGen.Ellipsoid(0.022f, 0.008f, 0.01f, 10, 6), "Eye_Slit", glow, false).transform.localRotation = Quaternion.Euler(0, 0, -s * 14f);
                lc = new Color(0.5f, 0.5f, 0.7f); li = 0.25f;
                break;
            }
            case GhostType.Runner:      // porcelain doll
            {
                MeshGen.Parts p = MeshGen.Doll();
                GameObject body = new GameObject("Body");
                body.transform.SetParent(vis.transform, false);
                MeshPart("Head", body.transform, new Vector3(0, 1.02f, 0), p["Head"], "Doll_Head", Mat("DollPorcelain", Color.white, false, 0.75f, "porcelain"), false);
                MeshPart("Dress", body.transform, Vector3.zero, p["Dress"], "Doll_Dress", Mat("DollDress", new Color(0.4f, 0.1f, 0.12f), false, 0.1f, "sheet"), true);
                MeshPart("Limbs", body.transform, Vector3.zero, p["Limbs"], "Doll_Limbs", Mat("DollPorcelain", Color.white, false, 0.75f, "porcelain"), false);
                MeshPart("Hair", body.transform, new Vector3(0, 1.02f, 0), p["Hair"], "Doll_Hair", Mat("DollHair", new Color(0.02f, 0.02f, 0.025f), false, 0.4f), true);
                Material glow = Mat("DollEye", new Color(1f, 0.1f, 0.05f), true);
                for (int s = -1; s <= 1; s += 2)
                    MeshPart("Eye", body.transform, new Vector3(s * 0.04f, 1.02f, 0.055f), MeshGen.Ellipsoid(0.014f, 0.014f, 0.014f, 8, 6), "Doll_EyeGlow", glow, false);
                vis.transform.localScale = Vector3.one * 1.3f;
                lc = new Color(1f, 0.35f, 0.3f); li = 0.5f;
                break;
            }
            default:                    // the wraith: Wraith = pale and silent, Blinker / Bloody = blood from the eyes and mouth
            {
                bool blood = type == GhostType.Blinker || name.Contains("Bloody");
                MeshGen.Parts p = MeshGen.Wraith(blood ? 7 : 3, blood);
                string tag = blood ? "Bloody" : "Pale";
                Material robe = Mat("WraithRobe", new Color(0.075f, 0.075f, 0.085f), false, 0.12f, "shade");
                Material skin = blood ? Mat("WraithSkinBloody", new Color(0.5f, 0.5f, 0.48f), false, 0.35f, "porcelain")
                                      : Mat("WraithSkin", new Color(0.6f, 0.63f, 0.58f), false, 0.35f, "porcelain");
                Material socket = Mat("WraithSocket", new Color(0.004f, 0.004f, 0.005f), false, 0.1f);
                Material eyes = blood ? Mat("WraithEyeRed", new Color(1f, 0.12f, 0.08f), true) : Mat("WraithEyePale", new Color(0.85f, 0.9f, 0.72f), true);
                Material mouth = Mat("WraithMouth", new Color(0.012f, 0.002f, 0.002f), false, 0.3f);
                Material teeth = Mat("WraithTeeth", new Color(0.62f, 0.56f, 0.42f), false, 0.5f);
                Material hair = Mat("WraithHair", new Color(0.012f, 0.012f, 0.014f), false, 0.7f);
                Material bloodM = Mat("WraithBlood", new Color(0.3f, 0.01f, 0.01f), false, 0.85f);
                Material claw = Mat("WraithClaw", new Color(0.08f, 0.07f, 0.06f), false, 0.6f);

                GameObject body = new GameObject("Body");
                body.transform.SetParent(vis.transform, false);
                MeshPart("Robe", body.transform, Vector3.zero, p["Robe"], "Wraith_Robe_" + tag, robe, true);
                MeshPart("Hood", body.transform, Vector3.zero, p["Hood"], "Wraith_Hood_" + tag, robe, true);
                MeshPart("Face", body.transform, Vector3.zero, p["Skin"], "Wraith_Skin_" + tag, skin, true);
                MeshPart("Eye Sockets", body.transform, Vector3.zero, p["Socket"], "Wraith_Socket_" + tag, socket, false);
                MeshPart("Pupils", body.transform, Vector3.zero, p["Eye"], "Wraith_Eye_" + tag, eyes, false);
                MeshPart("Mouth", body.transform, Vector3.zero, p["Mouth"], "Wraith_Mouth_" + tag, mouth, false);
                MeshPart("Teeth", body.transform, Vector3.zero, p["Teeth"], "Wraith_Teeth_" + tag, teeth, false);
                MeshPart("Hair", body.transform, Vector3.zero, p["Hair"], "Wraith_Hair_" + tag, hair, true);
                if (blood) MeshPart("Blood", body.transform, Vector3.zero, p["Blood"], "Wraith_Blood_" + tag, bloodM, false);

                float[] sh = MeshGen.WraithShoulder;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    string side = sd < 0 ? "ArmL" : "ArmR";
                    GameObject arm = MeshPart(side, vis.transform, new Vector3(sh[0] * sd, sh[1], sh[2]), p[side], "Wraith_" + side + "_" + tag, robe, true);
                    MeshPart("Arm", arm.transform, Vector3.zero, p[side + "_Skin"], "Wraith_" + side + "Skin_" + tag, skin, true);
                    MeshPart("Claws", arm.transform, Vector3.zero, p[side + "_Claw"], "Wraith_" + side + "Claw_" + tag, claw, false);
                    if (blood) MeshPart("Blood", arm.transform, Vector3.zero, p[side + "_Blood"], "Wraith_" + side + "Blood_" + tag, bloodM, false);
                }
                lc = blood ? new Color(1f, 0.35f, 0.3f) : new Color(0.55f, 0.68f, 0.9f); li = 0.55f;
                break;
            }
        }
        AddLight(vis.transform, "Ghost Light", LightType.Point, lc, li, 3.5f, new Vector3(0, 1.2f, 0));
        vis.AddComponent<GhostAnim>();

        Ghost g = ghost.AddComponent<Ghost>();
        g.type = type;
        g.speed = speed;
        g.chaseTime = chase;
        g.hideTime = hide;
        g.firstDelay = delay;
    }

    // ---------------- procedural meshes ----------------
    static Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

    static Mesh SaveMesh(string name, Geo g)
    {
        Mesh m;
        if (meshCache.TryGetValue(name, out m) && m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
        int n = g.N;
        Vector3[] v = new Vector3[n];
        Vector2[] uv = new Vector2[n];
        for (int i = 0; i < n; i++) { v[i] = new Vector3(g.V[i * 3], g.V[i * 3 + 1], g.V[i * 3 + 2]); uv[i] = new Vector2(g.UV[i * 2], g.UV[i * 2 + 1]); }
        m = new Mesh();
        m.name = "House_" + name;
        if (n > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = v;
        m.uv = uv;
        m.triangles = g.T.ToArray();
        m.RecalculateNormals();
        m.RecalculateTangents();      // needed for the bumps (normal maps) to light correctly
        m.RecalculateBounds();
        string path = "Assets/Meshes/House_" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        meshCache[name] = m;
        return m;
    }

    // one object with a generated mesh. Uses the saved mesh if this name was already built.
    static GameObject MeshPart(string name, Transform parent, Vector3 localPos, Geo g, string meshName, Material mat, bool castShadow)
    {
        Mesh m = SaveMesh(meshName, g);
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static void Emit(Material m, Color c)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c);
        EditorUtility.SetDirty(m);
    }

    static void MakeFlashlightModel(Transform cam, Light beam)
    {
        MeshGen.Parts p = MeshGen.Flashlight();
        GameObject root = new GameObject("Flashlight In Hand");
        root.transform.SetParent(cam, false);
        root.transform.localPosition = new Vector3(0.27f, -0.24f, 0.25f);
        root.transform.localRotation = Quaternion.Euler(0f, -2f, 0f);

        MeshPart("Body", root.transform, Vector3.zero, p["Body"], "Flash_Body", Mat("FlashBody", new Color(0.1f, 0.1f, 0.12f), false, 0.55f), false);
        MeshPart("Ring", root.transform, Vector3.zero, p["Ring"], "Flash_Ring", Mat("FlashRing", new Color(0.55f, 0.45f, 0.2f), false, 0.85f), false);
        MeshPart("Reflector", root.transform, Vector3.zero, p["Reflector"], "Flash_Reflector", Mat("FlashChrome", new Color(0.85f, 0.85f, 0.88f), false, 0.97f), false);
        MeshPart("Bulb", root.transform, Vector3.zero, p["Bulb"], "Flash_Bulb", Mat("FlashBulb", new Color(1f, 0.95f, 0.8f), true), false);
        MeshPart("Switch", root.transform, Vector3.zero, p["Switch"], "Flash_Switch", Mat("FlashSwitch", new Color(0.45f, 0.04f, 0.04f), false, 0.3f), false);
        GameObject lens = MeshPart("Lens", root.transform, Vector3.zero, p["Lens"], "Flash_Lens", Mat("FlashLens", new Color(0.75f, 0.88f, 0.95f), false, 1f), false);
        MeshPart("Glove Hand", root.transform, Vector3.zero, p["Hand"], "Flash_Hand", Mat("FlashGlove", new Color(0.09f, 0.065f, 0.05f), false, 0.3f), false);

        FlashlightModel fm = root.AddComponent<FlashlightModel>();
        fm.beam = beam;
        fm.lens = lens.GetComponent<Renderer>();
    }

    // ---------------- small helpers ----------------
    static Transform Folder(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m, bool collider, bool isStatic)
    {
        GameObject g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        if (isStatic) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        return g;
    }

    static Light AddLight(Transform parent, string name, LightType type, Color c, float intensity, float range, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        Light l = go.AddComponent<Light>();
        l.type = type;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    static Material Mat(string name, Color c, bool glow = false, float smooth = -1f, string tex = null)
    {
        Material m;
        if (mats.TryGetValue(name, out m)) return m;

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");

        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        m = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
        Object.DestroyImmediate(tmp);

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (tex != null)
        {
            Texture2D tt = Tex(tex);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tt);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tt);
        }
        if (smooth >= 0f)
        {
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        }
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 1.5f);
        }

        string path = "Assets/Materials/House_" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        mats[name] = m;
        return m;
    }
}
