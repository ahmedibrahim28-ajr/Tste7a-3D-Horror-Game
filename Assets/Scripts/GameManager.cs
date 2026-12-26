using UnityEngine;
using System.Collections.Generic;

// Controls the whole game: story, floors, items, flashlight, hiding, puzzle, win / lose and the UI.
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Intro, Story, Playing, Puzzle, Falling, Ending, Dead, Won }
    public static GameManager I;

    public State state = State.Menu;
    public PlayerController player;
    public LevelInfo[] levels;               // Ground floor, Second floor, Roof
    public float flashBase = 4f;            // flashlight brightness
    public float batteryLifeSeconds = 300f;  // how long one battery lasts

    [System.NonSerialized] public LevelInfo current;
    [System.NonSerialized] public Interactable hiddenSpot;
    Interactable lastKeySpot;
    [System.NonSerialized] public bool hideSeen;   // true if a ghost saw you go into your hiding place

    public bool IsLive { get { return state == State.Playing || state == State.Puzzle; } }

    // ---------- story ----------
    string[] storyPages =
    {
        "Last day of summer.\nThe final of the Street Cup is tied, and you are the captain.",
        "Ninety seconds left. You take one huge shot...\nand the only ball your team owns sails over the fence.",
        "It lands on the roof of the Hale house, the old place at the end of the street.\nNobody has lived there for thirty years.\nEvery kid knows the rule: never go near it after the streetlights come on.",
        "The streetlights just came on.\n\nMARCO:  \"Captain's ball, captain's problem.\"\nSAMI:  \"We'll wait at the gate. Probably.\"",
        "Your friends will stay outside and shout to you through the broken windows.\nGround floor... second floor... then the roof.\n\nThe grown-ups still whisper about Eli Hale, the boy who vanished\nplaying hide and seek in that house.",
        "WASD = move     Mouse = look     Shift = run\nE = use / search / hide     F = flashlight\n\nWhen they come for you, hide.\nThey are very good at counting."
    };
    int page;

    // ---------- the opening scene: the street football final at sunset ----------
    public IntroCutscene intro;
    public Light streetSun;
    public Material streetSky;
    const int storyAfterIntro = 4;          // the intro shows story pages 0-3, so the cards start from here
    Transform flashModel;

    // ---------- start menu, ending and stats ----------
    float menuTime, endTime, fadeIn;
    int menuPanel;                          // 0 = main menu, 1 = how to play
    bool endTrue;
    string[] endLines = new string[0];
    Vector3 endStart;
    float endYaw;
    float playTime;                         // seconds spent playing this run
    int deaths;
    Texture2D vignette;
    GUIStyle titleStyle, buttonStyle, lineStyle;

    // ---------- credits: the team and a thank-you letter ----------
    public const string GameTitle = "Tste7a";
    public const string Version = "1.8";
    // the team (kept in code, so a change here shows up even without rebuilding the scene)
    [System.NonSerialized] public string[] developers = { "Ahmed Ibrahim", "Omar Nader", "Mohamed Neyazy", "Shahd Mohamed" };
    public string doctorName = "Dr. Nsrin";
    float creditsTime = -1f;                 // < 0 while the ending story is still playing
    float menuCreditsStart;                  // when the Credits panel was opened on the menu

    // (text, kind)  kind: 0 = heading, 1 = name, 2 = letter text, 3 = big title, 4 = gap
    List<KeyValuePair<string, int>> CreditLines()
    {
        var c = new List<KeyValuePair<string, int>>();
        c.Add(new KeyValuePair<string, int>(GameTitle.ToUpper(), 3));
        c.Add(new KeyValuePair<string, int>("VERSION " + Version, 0));
        c.Add(new KeyValuePair<string, int>("", 4));
        c.Add(new KeyValuePair<string, int>("DEVELOPED BY", 0));
        foreach (string d in developers) c.Add(new KeyValuePair<string, int>(d, 1));
        c.Add(new KeyValuePair<string, int>("", 4));
        c.Add(new KeyValuePair<string, int>("A LETTER OF THANKS", 0));
        c.Add(new KeyValuePair<string, int>("Dear " + doctorName + ",", 2));
        string[] letter =
        {
            "Thank you for your guidance, your patience and your support",
            "all through this course.",
            "You taught us not only how to build things,",
            "but how to see them through to the end.",
            "Every room, every ghost and every creaking board in this house",
            "carries something we learned from you.",
            "We hope it scares you just a little, and makes you proud a lot."
        };
        foreach (string l in letter) c.Add(new KeyValuePair<string, int>(l, 2));
        c.Add(new KeyValuePair<string, int>("With all our gratitude,", 2));
        c.Add(new KeyValuePair<string, int>(string.Join(",  ", developers), 2));
        c.Add(new KeyValuePair<string, int>("", 4));
        c.Add(new KeyValuePair<string, int>("THANK YOU FOR PLAYING", 0));
        return c;
    }

    float CreditLineHeight(int kind, float H)
    {
        switch (kind)
        {
            case 3: return H * 0.14f;
            case 0: return H * 0.075f;
            case 1: return H * 0.065f;
            case 2: return H * 0.06f;
            default: return H * 0.08f;
        }
    }

    float CreditsLength()
    {
        float H = Screen.height, total = 0f;
        foreach (var l in CreditLines()) total += CreditLineHeight(l.Value, H);
        return (total + H) / (H * 0.07f) + 2f;      // scroll at 7% of the screen per second, then a short pause
    }

    string[] trueEnding =
    {
        "You lay Eli's three toys on the roof, one by one.",
        "The counting stops.",
        "Small hands wave from every window, and the cat leads you to the door.",
        "A boy's voice, very close:  \"Thanks for playing.\"",
        "Next morning the ball is on your doorstep, still warm, with a note:",
        "\"Rematch next summer. We'll count to ten this time.\""
    };
    string[] normalEnding =
    {
        "You run out of the front door with the ball under your arm.",
        "The streetlights are off. The sun is coming up.",
        "Marco and Sami are asleep on the curb.",
        "\"You were in there for three days,\" Sami whispers.",
        "Behind you, in the dark windows, small shapes watch you leave.",
        "Somewhere inside, a child is still counting."
    };

    // ---------- game data ----------
    int floorIndex;
    float charge, savedCharge;
    bool flashOn, everHadBattery, savedEverHad;
    int keys;                                   // keys in your pocket
    bool hasFood;
    List<string> notes = new List<string>();
    Interactable[] interactables = new Interactable[0];
    FallingObject[] fallers = new FallingObject[0];
    List<Ghost> ghosts = new List<Ghost>();
    Interactable nearest;
    string prompt = "";

    // puzzle
    const string Symbols = "@#$%&*";
    int[] slots = new int[3];
    Interactable puzzleObj;

    // feedback
    string msg = "";
    float msgTimer;
    float danger;
    float nextFlicker, flickerUntil;
    float heartTimer, ambientTimer, hissTimer, flashTimer, deadTime;
    string deathReason = "";

    // ---------- the roof's outdoor look: night sky, moonlight, lighter haze, the city all around ----------
    public Light moonLight;
    public Material roofSky;
    public Color roofFogColor = new Color(0.055f, 0.05f, 0.062f);
    public float roofFogDensity = 0.016f;
    public Color roofAmbient = new Color(0.075f, 0.08f, 0.105f);
    bool indoorSaved;
    Color indoorFog, indoorAmbient, indoorBackground;
    float indoorFogDensity, indoorFar;
    CameraClearFlags indoorClear;
    Material indoorSky;

    // ---------- roof traps, lost key and the guide cat ----------
    int roofFalls;                              // how many times you fell through the roof (the cat guides you after the first)
    int floor2KeysKept;                         // keys you still have on the second floor after a fall
    RoofTrap[] traps = new RoofTrap[0];
    CatGuide guide;
    Interactable lostKeySpot;
    GameObject lostKeyGlint;
    RoofTrap fallTrap;
    Vector3 fallStart;
    float fallTime, fade;
    bool fallLanded;

    // ---------- story ----------
    int toys, loreFound;
    bool[] toyFound = new bool[3], savedToyFound = new bool[3];   // one of Eli's toys per floor
    bool catFed, roofHinted;
    string voice = "";
    float voiceTimer, friendTimer = 40f;
    Interactable searchSpot, ballSpot;
    float searchTimer, exitTimer;
    string deathHint = "";

    string[][] friendLines =
    {
        new string[] {
            "MARCO:  Hey! Did you actually go in?!",
            "SAMI:  Captain! Say something if you're alive!",
            "MARCO:  Just grab the ball and come back! It's a BALL!",
            "SAMI:  Don't touch anything! ...okay, touch things, but quietly.",
            "MARCO:  There's a light moving in the kitchen window. That's you, right? ...Right?",
            "SAMI:  My brother says the house takes one kid every ten years. It's been thirty.",
        },
        new string[] {
            "SAMI:  The upstairs lights just turned on. Marco says it's the moon.",
            "MARCO:  It is NOT the moon. Hurry up!",
            "SAMI:  I can hear someone counting. It's coming from the house.",
            "MARCO:  Stop saying scary stuff! He's trying to concentrate!",
            "SAMI:  Captain, there are kids waving from your window. They're not ours.",
            "MARCO:  If you die I'm keeping your game console.",
        },
        new string[] {
            "MARCO:  I can see the ball from here! It's right there, on the roof!",
            "SAMI:  Don't look at the chimney. Please don't look at the chimney.",
            "MARCO:  You're so close! Grab it and RUN!",
            "SAMI:  It's gone really quiet. That's worse. That's way worse.",
            "MARCO:  Whatever you do... don't count.",
        }
    };
    string[] arrivalLines =
    {
        "MARCO (outside):  You have ten minutes, captain! Then we split your pizza.",
        "SAMI (outside):  Second floor! Wave at the window so we know you're okay!",
        "MARCO (outside):  The roof! The ball is right there! Is it... glowing?"
    };
    string[] fallLines =
    {
        "MARCO (outside):  WHOA! Did the roof just EAT you?!",
        "SAMI (outside):  We heard a CRASH! Captain, are you okay?!",
        "MARCO (outside):  Rule number one of roofs: you stay ON them."
    };
    string[] guideLines =
    {
        "SAMI (outside):  Is that a CAT on the roof?! Follow it, captain!",
        "MARCO (outside):  That cat knows the way. Trust the cat!"
    };
    string[] respawnLines =
    {
        "MARCO (outside):  You're back! We heard that. We ALL heard that.",
        "SAMI (outside):  Don't answer. We don't want to know what it was.",
        "MARCO (outside):  Okay, captain. Again. But smarter this time."
    };
    string[] nothingLines =
    {
        "Just dust. And a dead spider. Hi, spider.",
        "Empty. Something was here once. Now it's only the smell.",
        "Nothing but old newspapers from 1989.",
        "Your hand touches something wet. You decide not to think about it.",
        "A single child's sock. Not yours. Not a pair.",
        "Mouse droppings and a rusty spoon. Great.",
        "Empty... but the wood is scratched from the inside.",
        "Nothing. Behind the wall, something shifts. Nothing.",
    };
    string[] hideLines =
    {
        "You hold your breath. Don't move.",
        "Slow breaths. They can't hear what they can't hear.",
        "Footsteps outside. Count to twenty. Slowly.",
        "Stay still. They are the ones who count here, not you.",
    };
    string[] deathHints =
    {
        "MARCO:  \"I told you not to go in.\"  (He did not.)",
        "Tip: a ghost only sees you if it is close AND looking your way. Hide before it turns.",
        "Tip: wardrobe doors creak when they close. The ghosts have good ears.",
        "SAMI:  \"Captain? ...Captain?\"",
        "Tip: the chandelier groans before it falls. Listen for it.",
        "Tip: the cat is not your enemy. It is only hungry.",
        "Tip: on the roof, rotten boards creak when you get close. Listen before you step.",
    };
    string[][] loreNotes =
    {
        new string[] {
            "A torn photograph: the Hale family on the porch.\nThe boy's face has been scratched out from behind.",
            "A child's drawing: a house, a ball on the roof,\nand many small figures standing in the windows."
        },
        new string[] {
            "A diary page:  \"Eli plays hide and seek in the walls every night.\nHe says the others count so slowly.\"",
            "A letter, never sent:  \"We boarded the windows, but the children\nstill come to the gate at night asking for their ball.\""
        },
        new string[] {
            "Scratched into the wood:  \"ELI'S BALL. Whoever finds it, stay and play.\""
        }
    };
    string[] toyNames =
    {
        "a tin soldier with a missing arm",
        "a wind-up frog that still croaks once",
        "a red marble inside a tiny child's glove"
    };

    static string Pick(string[] a) { return a[Random.Range(0, a.Length)]; }

    // a friend shouts from outside the house
    void FriendSay(string line)
    {
        voice = line;
        voiceTimer = 5.5f;
        Vector2 r = Random.insideUnitCircle.normalized;
        Vector3 at = player.transform.position + new Vector3(r.x, 0.5f, r.y) * 9f;
        SoundFX.Play3D("shout", at, 0.5f);
    }
    bool shadowBlock;

    [System.NonSerialized] public AudioSource sfx;
    AudioSource ambient, wind;
    GUIStyle bigStyle, smallStyle;

    void Awake() { I = this; }

    void Start()
    {
        SoundFX.Prewarm();
        sfx = gameObject.AddComponent<AudioSource>();
        ambient = gameObject.AddComponent<AudioSource>();
        wind = gameObject.AddComponent<AudioSource>();
        wind.clip = SoundFX.Get("wind");
        wind.loop = true;
        wind.volume = 0.14f;
        wind.Play();
        ambient.clip = SoundFX.Get("drone");
        ambient.loop = true;
        ambient.volume = 0.25f;
        ambient.Play();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ResetRun();
        LoadFloor(0, false);
        EnterMenu();
    }

    // ---------------- start menu ----------------
    // The game opens on the moonlit roof: the camera drifts slowly while the menu is shown on top.
    void EnterMenu()
    {
        state = State.Menu;
        menuPanel = 0;
        menuTime = 0f;
        fadeIn = 1f;
        msgTimer = 0f;
        ApplyAtmosphere(true);
        UpdateMenuCamera();
    }

    void UpdateMenuCamera()
    {
        LevelInfo roof = levels[levels.Length - 1];
        float t = menuTime;
        float drift = Mathf.Sin(t * 0.05f) * 1.4f;                         // slides slowly along the edge of the roof
        Vector3 pos = roof.TileToWorld(1, 8) + new Vector3(0.4f + drift, 0.15f, 0.2f);
        float yaw = 118f + Mathf.Sin(t * 0.07f) * 22f;
        float pitch = -7f + Mathf.Sin(t * 0.11f) * 3f;
        player.SetView(pos, yaw, pitch);
    }

    void StartNewGame(bool withStory)
    {
        ResetRun();
        LoadFloor(0, false);
        if (withStory)
        {
            player.canMove = false;
            if (intro != null) StartIntro();
            else { state = State.Story; page = 0; }
        }
        SoundFX.Play2D(sfx, "click", 0.7f);
    }

    // ---------------- the opening scene ----------------
    void StartIntro()
    {
        state = State.Intro;
        msgTimer = 0f;
        ApplyStreetAtmosphere();
        if (ambient != null) ambient.volume = 0f;        // no scary drone yet: it is a summer evening
        if (wind != null) wind.volume = 0.05f;
        intro.Begin();
    }

    void EndIntro()
    {
        intro.Finish();
        intro.gameObject.SetActive(false);
        ApplyAtmosphere(false);
        if (ambient != null) ambient.volume = 0.25f;
        if (wind != null) wind.volume = 0.14f;
        player.Teleport(current.playerStart.position, current.playerStart.eulerAngles.y);
        player.canMove = false;
        state = State.Story;
        page = Mathf.Min(storyAfterIntro, storyPages.Length - 1);
    }

    void ApplyStreetAtmosphere()
    {
        ApplyAtmosphere(false);       // makes sure the indoor settings are saved first
        Camera cam = player.cam.GetComponent<Camera>();
        if (moonLight != null) moonLight.gameObject.SetActive(false);
        if (streetSun != null) streetSun.gameObject.SetActive(true);
        RenderSettings.fogColor = new Color(0.45f, 0.33f, 0.32f);
        RenderSettings.fogDensity = 0.009f;
        RenderSettings.ambientLight = new Color(0.36f, 0.3f, 0.31f);
        if (streetSky != null) RenderSettings.skybox = streetSky;
        if (cam != null)
        {
            cam.clearFlags = streetSky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.33f, 0.32f);
            cam.farClipPlane = 160f;
        }
    }

    // everything back to the start of a brand new run
    void ResetRun()
    {
        charge = 0; savedCharge = 0;
        everHadBattery = false; savedEverHad = false;
        toys = 0; loreFound = 0; catFed = false;
        for (int i = 0; i < toyFound.Length; i++) { toyFound[i] = false; savedToyFound[i] = false; }
        roofFalls = 0; floor2KeysKept = 0;
        playTime = 0f; deaths = 0;
        if (levels != null)
            foreach (LevelInfo l in levels)
                foreach (RoofTrap tr in l.GetComponentsInChildren<RoofTrap>(true)) tr.holeLeft = false;
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------- ending ----------------
    // You grab the ball: the camera rises slowly over the roof and the city while the ending appears line by line.
    void StartEnding()
    {
        state = State.Ending;
        endTime = 0f;
        creditsTime = -1f;
        player.canMove = false;
        toys = Mathf.Min(toys, 3);
        endTrue = toys >= 3;
        endLines = endTrue ? trueEnding : normalEnding;
        endStart = player.cam.position - Vector3.up * 1.6f;
        endYaw = player.yaw;
        msgTimer = 0f;
        SoundFX.Play2D(sfx, "win", 1f);
    }

    float EndLineTime(int i) { return 2.5f + i * 3.4f; }

    void UpdateEnding()
    {
        endTime += Time.deltaTime;
        float k = Mathf.Clamp01(endTime / 18f);
        float e = k * k * (3f - 2f * k);
        Vector3 back = Quaternion.Euler(0, endYaw, 0) * Vector3.back;
        Vector3 pos = endStart + Vector3.up * (16f * e) + back * (7f * e);
        player.SetView(pos, endYaw + 20f * e, Mathf.Lerp(0f, 48f, e));

        // after the story: the credits roll (SPACE skips the story, then the credits)
        if (creditsTime >= 0f)
        {
            creditsTime += Time.deltaTime;
            if (creditsTime > CreditsLength() || (creditsTime > 0.6f && GameInput.NextPressed())) { state = State.Won; fade = 0f; }
            return;
        }
        float done = EndLineTime(endLines.Length - 1) + 4f;
        bool skip = endTime > 1f && GameInput.NextPressed();
        if (endTime > done) fade = Mathf.Clamp01((endTime - done) / 1.5f);
        if (endTime > done + 1.6f || skip) { creditsTime = 0f; fade = 0f; }
    }

    // ---------------- public helpers ----------------
    public void Show(string text, float seconds) { msg = text; msgTimer = seconds; }
    public void Scare() { flashTimer = 0.5f; }

    public void PlayerDied(string reason)
    {
        if (!IsLive) return;
        deaths++;
        state = State.Dead;
        deathReason = reason;
        deadTime = 0;
        deathHint = Pick(deathHints);
        player.canMove = false;
        SoundFX.Play2D(sfx, "scare", 0.8f);
    }

    public void AlertGhosts()
    {
        foreach (Ghost g in ghosts) g.Alert();
        Show("That noise was LOUD... something heard it!", 3f);
    }

    // A ghost only knows you are hiding if it was close, had a clear view AND was looking your way
    // when you went in. A ghost that is far away, behind a wall, or facing elsewhere does not see you.
    bool GhostSeesPlayer()
    {
        Vector3 b = player.transform.position + Vector3.up * 1.2f;
        foreach (Ghost g in ghosts)
        {
            if (!g.IsActive) continue;
            if (g.FlatDistance(player.transform.position) > 7f) continue;

            // must be facing the player (about 70 degrees to each side)
            Vector3 toPlayer = player.transform.position - g.transform.position;
            toPlayer.y = 0;
            Vector3 fwd = g.transform.forward; fwd.y = 0;
            if (toPlayer.sqrMagnitude > 0.01f && Vector3.Angle(fwd, toPlayer) > 70f) continue;

            Vector3 a = g.transform.position + Vector3.up * 1.2f;
            Vector3 dir = b - a;
            bool blocked = false;
            foreach (RaycastHit h in Physics.RaycastAll(a, dir.normalized, dir.magnitude))
                if (h.collider.GetComponentInParent<BlocksGhost>() != null) { blocked = true; break; }
            if (!blocked) return true;
        }
        return false;
    }

    // Puts the key, battery, cat food and notes in different places every time a floor starts.
    void RandomizeItems()
    {
        List<Interactable> spots = new List<Interactable>();
        Interactable panel = null;
        foreach (Interactable it in interactables)
        {
            if (it.kind == InteractKind.Search) spots.Add(it);
            else if (it.kind == InteractKind.Puzzle) panel = it;
        }
        for (int i = spots.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Interactable tmp = spots[i]; spots[i] = spots[j]; spots[j] = tmp;
        }

        // the key never ends up in the same spot as last time
        if (floorIndex == 0 && spots.Count > 1 && spots[0] == lastKeySpot)
        {
            Interactable tmp0 = spots[0]; spots[0] = spots[1]; spots[1] = tmp0;
        }

        // new random symbol code, three different symbols
        List<char> sym = new List<char>(Symbols.ToCharArray());
        string answer = "";
        for (int i = 0; i < 3; i++) { int k = Random.Range(0, sym.Count); answer += sym[k]; sym.RemoveAt(k); }
        if (panel != null) panel.answer = answer;

        // the roof door on the second floor has three locks: one key is behind the symbol panel, two are hidden.
        // After a fall you keep two keys and the panel stays open, so only the lost key is hidden again.
        bool panelSolved = floorIndex == 1 && floor2KeysKept > 0;
        if (panel != null && panelSolved) panel.used = true;

        List<ItemType> items = new List<ItemType>();
        List<string> texts = new List<string>();
        if (floorIndex == 0) { items.Add(ItemType.Key); items.Add(ItemType.CatFood); items.Add(ItemType.Battery); }
        else if (floorIndex == 1)
        {
            items.Add(ItemType.Battery);
            int hiddenKeys = panelSolved ? Mathf.Max(0, 3 - floor2KeysKept) : 2;
            for (int i = 0; i < hiddenKeys; i++) items.Add(ItemType.Key);
            if (!panelSolved)
                for (int i = 0; i < 3; i++) { items.Add(ItemType.Note); texts.Add("Torn paper: symbol number " + (i + 1) + " is  " + answer[i]); }
        }
        else items.Add(ItemType.Battery);

        // optional extras, always last so the important things are never pushed out: one of Eli's toys and some of the story
        if (!toyFound[Mathf.Clamp(floorIndex, 0, toyFound.Length - 1)]) items.Add(ItemType.Toy);
        string[] story = loreNotes[Mathf.Clamp(floorIndex, 0, loreNotes.Length - 1)];
        for (int i = 0; i < story.Length; i++) { items.Add(ItemType.Lore); texts.Add(story[i]); }

        int note = 0;
        for (int i = 0; i < spots.Count; i++)
        {
            spots[i].noteText = "";
            if (i < items.Count)
            {
                spots[i].item = items[i];
                if (items[i] == ItemType.Key) lastKeySpot = spots[i];
                if (items[i] == ItemType.Note || items[i] == ItemType.Lore) { spots[i].noteText = texts[note]; note++; }
            }
            else spots[i].item = ItemType.Nothing;
        }
    }

    // ---------------- floors ----------------
    void LoadFloor(int index, bool respawn)
    {
        floorIndex = index;
        current = levels[index];
        current.ComputeGrid();
        current.stairsOpen = false;

        interactables = current.GetComponentsInChildren<Interactable>(true);
        foreach (Interactable it in interactables) it.ResetState();
        if (lostKeyGlint != null) Destroy(lostKeyGlint);
        lostKeyGlint = null; lostKeySpot = null;

        // checkpoint: you keep what you had when you arrived on this floor
        if (respawn) { charge = savedCharge; everHadBattery = savedEverHad; System.Array.Copy(savedToyFound, toyFound, toyFound.Length); }
        else { savedCharge = charge; savedEverHad = everHadBattery; System.Array.Copy(toyFound, savedToyFound, toyFound.Length); }
        toys = CountToys();
        if (index == 0) floor2KeysKept = 0;      // a fresh start of the house

        RandomizeItems();

        // after a fall the lost key twinkles where it landed
        if (index == 1 && floor2KeysKept > 0)
            foreach (Interactable it in interactables)
                if (it.kind == InteractKind.Search && it.item == ItemType.Key) { MarkLostKey(it); break; }

        // rotten boards on the roof (a hole you already fell through stays open), and the cat that shows you the way
        traps = current.GetComponentsInChildren<RoofTrap>(true);
        foreach (RoofTrap tr in traps) tr.ResetTrap();
        guide = current.GetComponentInChildren<CatGuide>(true);
        bool guiding = current.isRoof && roofFalls > 0 && guide != null;
        if (guide != null) { if (guiding) guide.Begin(); else guide.Stop(); }

        fallers = current.GetComponentsInChildren<FallingObject>(true);
        foreach (FallingObject f in fallers) f.ResetObject();
        foreach (Openable o in current.GetComponentsInChildren<Openable>(true)) o.SnapTo(o.restOpen);   // every door and drawer starts as it was
        ballSpot = null;
        foreach (Interactable it in interactables) if (it.item == ItemType.Ball) ballSpot = it;
        searchSpot = null; exitTimer = 0f; roofHinted = false; voiceTimer = 0f;
        if (index == 0) catFed = false;

        foreach (LevelInfo l in levels)
            foreach (Ghost g in l.GetComponentsInChildren<Ghost>(true))
                g.ResetGhost();
        ghosts = new List<Ghost>(current.GetComponentsInChildren<Ghost>());

        keys = (index == 1) ? floor2KeysKept : 0;
        hasFood = false;
        notes.Clear();
        hiddenSpot = null;
        flashOn = charge > 0;
        danger = 0;

        ApplyAtmosphere(current.isRoof);
        player.Teleport(current.playerStart.position, current.playerStart.eulerAngles.y);
        player.canMove = true;
        player.shake = 0f;
        fade = 0f;
        state = State.Playing;
        friendTimer = 45f;
        if (guiding)
        {
            Show("THE ROOF\nThe cat from downstairs is waiting for you!  Its little bell jingles.\nFollow it. It knows which boards are safe.", 7f);
            SoundFX.Play3D("meow", guide.transform.position, 0.8f);
            FriendSay(Pick(guideLines));
        }
        else
        {
            string extra = (current.isRoof && !respawn) ? "\nCareful: some boards are rotten. Listen for creaking wood." : "";
            Show(current.floorName + "\n" + Objective() + extra, current.isRoof ? 7f : 5f);
            FriendSay(respawn ? Pick(respawnLines) : arrivalLines[Mathf.Clamp(index, 0, arrivalLines.Length - 1)]);
        }
    }

    // indoors: thick dark haze, no sky.  On the roof: the night sky, moonlight with shadows, a thinner haze
    // so you can see the city, and the far view cut at 70 m (the other floors are built 100 m away).
    void ApplyAtmosphere(bool roof)
    {
        Camera cam = player != null && player.cam != null ? player.cam.GetComponent<Camera>() : null;
        if (!indoorSaved)
        {
            indoorSaved = true;
            indoorFog = RenderSettings.fogColor; indoorFogDensity = RenderSettings.fogDensity;
            indoorAmbient = RenderSettings.ambientLight; indoorSky = RenderSettings.skybox;
            if (cam != null) { indoorClear = cam.clearFlags; indoorBackground = cam.backgroundColor; indoorFar = cam.farClipPlane; }
        }
        if (moonLight != null) moonLight.gameObject.SetActive(roof);
        if (streetSun != null) streetSun.gameObject.SetActive(false);
        RenderSettings.fogColor = roof ? roofFogColor : indoorFog;
        RenderSettings.fogDensity = roof ? roofFogDensity : indoorFogDensity;
        RenderSettings.ambientLight = roof ? roofAmbient : indoorAmbient;
        RenderSettings.skybox = (roof && roofSky != null) ? roofSky : indoorSky;
        if (cam != null)
        {
            cam.clearFlags = (roof && roofSky != null) ? CameraClearFlags.Skybox : indoorClear;
            cam.backgroundColor = roof ? roofFogColor : indoorBackground;
            cam.farClipPlane = roof ? 70f : indoorFar;
        }
    }

    int CountToys()
    {
        int n = 0;
        foreach (bool b in toyFound) if (b) n++;
        return n;
    }

    int KeysNeeded() { return floorIndex == 1 ? 3 : 1; }

    // ---------------- roof traps ----------------
    void StartFall(RoofTrap tr)
    {
        state = State.Falling;
        player.canMove = false;
        fallTrap = tr;
        fallTime = 0f;
        fallLanded = false;
        fallStart = player.transform.position;
        tr.Break();
        Show("CRACK!  The rotten boards give way!", 2f);
    }

    void UpdateFall()
    {
        fallTime += Time.deltaTime;
        if (!fallLanded)
        {
            // a split second of wobble, then you drop into the dark
            float t = fallTime;
            Vector3 centre = fallTrap.transform.position; centre.y = fallStart.y;
            Vector3 p = Vector3.Lerp(fallStart, centre, Mathf.Clamp01(t / 0.35f));
            float ft = Mathf.Max(0f, t - 0.18f);
            p.y = fallStart.y - 7f * ft * ft;
            player.SetFallPosition(p);
            player.shake = t < 0.2f ? 0.05f : 0.02f;
            fade = Mathf.Clamp01((t - 0.35f) / 0.45f);
            if (t >= 0.95f)
            {
                fade = 1f;
                FallToSecondFloor();
                fallLanded = true;
                fallTime = 0f;
                SoundFX.Play2D(sfx, "thud", 1f);
                SoundFX.Play2D(sfx, "crash", 0.6f);
                player.shake = 0.12f;
            }
        }
        else
        {
            fade = 1f - Mathf.Clamp01((fallTime - 0.3f) / 0.9f);
            player.shake = Mathf.Max(0f, 0.12f * (1f - fallTime / 0.6f));
            if (fallTime > 1.3f)
            {
                fade = 0f;
                player.shake = 0f;
                state = State.Playing;
                player.canMove = true;
            }
        }
    }

    // You land on the second floor, more or less under the hole. The floor is as you left it,
    // but the roof door has slammed shut and one of your three keys is gone.
    void FallToSecondFloor()
    {
        roofFalls++;
        fallTrap.holeLeft = true;
        Vector2Int fromTile = current.WorldToTile(fallTrap.transform.position);
        if (guide != null) guide.Stop();

        floorIndex = 1;
        current = levels[1];
        interactables = current.GetComponentsInChildren<Interactable>(true);
        fallers = current.GetComponentsInChildren<FallingObject>(true);
        traps = new RoofTrap[0];
        guide = null;
        ballSpot = null; searchSpot = null; hiddenSpot = null;
        exitTimer = 0f; voiceTimer = 0f; danger = 0f;

        // the roof door slams shut and locks again
        current.stairsOpen = false;
        foreach (Interactable it in interactables)
        {
            if (it.kind != InteractKind.Door) continue;
            it.disabled = false;
            it.gameObject.SetActive(true);
            Openable op = it.GetComponentInParent<Openable>();
            if (op != null) op.SnapTo(0f);
        }
        current.ComputeGrid();          // with the door shut again, so the ghosts cannot walk through it

        // one of the three keys flies out of your pocket and lands somewhere on this floor
        keys = Mathf.Max(0, KeysNeeded() - 1);
        floor2KeysKept = keys;
        HideLostKey();

        foreach (LevelInfo l in levels)
            foreach (Ghost g in l.GetComponentsInChildren<Ghost>(true))
                g.ResetGhost();
        ghosts = new List<Ghost>(current.GetComponentsInChildren<Ghost>());

        // this is your new checkpoint
        savedCharge = charge; savedEverHad = everHadBattery;
        System.Array.Copy(toyFound, savedToyFound, toyFound.Length);
        hasFood = false;

        ApplyAtmosphere(false);
        player.Teleport(FindLanding(fromTile), player.yaw);
        friendTimer = 45f;
        Show("You crashed through the roof, back down to the second floor!\nOne of your 3 keys flew out of your pocket, and the roof door slammed shut.\nFind the key!", 7f);
        FriendSay(Pick(fallLines));
    }

    // the free tile nearest to the hole above (never inside furniture, never behind the locked door)
    Vector3 FindLanding(Vector2Int from)
    {
        Vector3 best = current.playerStart.position;
        float bestD = float.MaxValue;
        for (int x = 0; x < current.tilesX; x++)
            for (int y = 0; y < current.tilesY; y++)
            {
                if (!current.IsOpen(x, y)) continue;
                Vector3 w = current.TileToWorld(x, y);
                if (current.stairsTrigger != null)
                {
                    Vector3 ds = current.stairsTrigger.position - w; ds.y = 0;
                    if (ds.magnitude < 1.6f) continue;
                }
                if (!TileClear(w)) continue;
                float d = (x - from.x) * (x - from.x) + (y - from.y) * (y - from.y);
                if (d < bestD) { bestD = d; best = w; }
            }
        return best;
    }

    bool TileClear(Vector3 w)
    {
        foreach (Collider h in Physics.OverlapCapsule(w + Vector3.up * 0.5f, w + Vector3.up * 1.5f, 0.4f))
        {
            if (h.isTrigger || h.transform.IsChildOf(player.transform)) continue;
            return false;
        }
        return true;
    }

    // puts the lost key in a drawer, trunk or bed you already emptied (or one with nothing in it)
    void HideLostKey()
    {
        List<Interactable> spots = new List<Interactable>();
        foreach (Interactable it in interactables)
            if (it.kind == InteractKind.Search && (it.used || it.item == ItemType.Nothing)) spots.Add(it);
        if (spots.Count == 0)
            foreach (Interactable it in interactables)
                if (it.kind == InteractKind.Search && it.item != ItemType.Key && it.item != ItemType.Toy) spots.Add(it);
        if (spots.Count == 0) { keys++; floor2KeysKept = keys; return; }   // nowhere to hide it: you keep it

        Interactable s = spots[Random.Range(0, spots.Count)];
        s.used = false;
        s.item = ItemType.Key;
        s.noteText = "";
        Openable op = s.GetComponentInParent<Openable>();
        if (op != null) op.SnapTo(op.restOpen);   // it was knocked shut
        MarkLostKey(s);
    }

    void MarkLostKey(Interactable s)
    {
        if (lostKeyGlint != null) Destroy(lostKeyGlint);
        lostKeySpot = s;
        lostKeyGlint = new GameObject("Lost Key Glint");
        lostKeyGlint.transform.SetParent(s.transform, false);
        lostKeyGlint.transform.localPosition = new Vector3(0f, 0.75f, 0.55f);
        Light l = lostKeyGlint.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.82f, 0.35f);
        l.range = 2.2f;
        l.intensity = 0.55f;
        l.shadows = LightShadows.None;
        lostKeyGlint.AddComponent<KeyGlint>();
    }

    void NextFloor()
    {
        if (floorIndex < levels.Length - 1)
        {
            SoundFX.Play2D(sfx, "unlock", 0.8f);
            LoadFloor(floorIndex + 1, false);
        }
    }

    void Win() { StartEnding(); }

    // ---------------- every frame ----------------
    void Update()
    {
        if (msgTimer > 0) msgTimer -= Time.deltaTime;
        if (flashTimer > 0) flashTimer -= Time.deltaTime;
        if (fadeIn > 0) fadeIn -= Time.deltaTime * 0.6f;

        // the mouse pointer is free on the menu and the end screen, locked while you play
        bool freeCursor = state == State.Menu || state == State.Won;
        if (Cursor.visible != freeCursor)
        {
            Cursor.visible = freeCursor;
            Cursor.lockState = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
        }
        if (IsLive) playTime += Time.deltaTime;

        // the flashlight in your hand is hidden while the camera is used like a film camera
        if (flashModel == null && player != null && player.cam != null) flashModel = player.cam.Find("Flashlight In Hand");
        if (flashModel != null)
        {
            bool film = state == State.Menu || state == State.Intro || state == State.Ending || state == State.Won || state == State.Story;
            if (flashModel.gameObject.activeSelf == film) flashModel.gameObject.SetActive(!film);
        }

        if (state == State.Intro)
        {
            if (intro.done || (intro.t > 0.6f && GameInput.NextPressed())) EndIntro();
            return;
        }

        if (state == State.Menu)
        {
            menuTime += Time.deltaTime;
            UpdateMenuCamera();
            if (menuPanel == 0 && (GameInput.SubmitPressed() || GameInput.ContinuePressed())) StartNewGame(true);
            else if (menuPanel != 0 && (GameInput.EscapePressed() || GameInput.ClosePressed() || GameInput.ContinuePressed())) menuPanel = 0;
            return;
        }

        if (state == State.Ending) { UpdateEnding(); return; }

        if (state == State.Story)
        {
            if (GameInput.NextPressed())
            {
                page++;
                SoundFX.Play2D(sfx, "click", 0.6f);
                if (page >= storyPages.Length)
                {
                    state = State.Playing;
                    player.canMove = true;
                    Show(current.floorName + "\n" + Objective(), 5f);
                }
            }
            return;
        }

        if (state == State.Falling) { UpdateFall(); return; }

        if (state == State.Dead)
        {
            deadTime += Time.deltaTime;
            if (deadTime > 1f && GameInput.RestartPressed()) LoadFloor(floorIndex, true);
            return;
        }

        if (state == State.Won)
        {
            if (GameInput.RestartPressed()) StartNewGame(false);
            return;
        }

        UpdateFlashlight();
        UpdateAudioAndDanger();

        if (state == State.Puzzle) { UpdatePuzzle(); return; }
        UpdateStoryEvents();

        // ----- hiding -----
        if (player.hidden)
        {
            if (exitTimer > 0f)
            {
                // the doors swing open first, then you step out
                prompt = "";
                exitTimer -= Time.deltaTime;
                if (exitTimer <= 0f && hiddenSpot != null) LeaveHideout();
                return;
            }
            prompt = "[E] Come out";
            if (GameInput.InteractPressed() && hiddenSpot != null)
            {
                Openable hop = hiddenSpot.GetComponentInParent<Openable>();
                if (hop != null) { hop.GoTo(1f); exitTimer = 0.55f; }
                else LeaveHideout();
            }
            return;
        }

        // ----- searching: hands in the drawer -----
        if (searchSpot != null)
        {
            prompt = "";
            searchTimer -= Time.deltaTime;
            if (searchTimer <= 0f)
            {
                Interactable done = searchSpot;
                searchSpot = null;
                player.canMove = true;
                ResolveSearch(done);
            }
            return;
        }

        // ----- laundry slows you down -----
        player.speedMultiplier = 1f;
        if (current.laundryParent != null)
        {
            Vector3 pp = player.transform.position;
            foreach (Transform sheet in current.laundryParent)
            {
                Vector3 d = sheet.position - pp; d.y = 0;
                if (d.magnitude < 1.1f) { player.speedMultiplier = 0.45f; break; }
            }
        }

        // ----- rotten boards on the roof -----
        if (current.isRoof)
            foreach (RoofTrap tr in traps)
                if (tr.real && !tr.broken && tr.Contains(player.transform.position)) { StartFall(tr); return; }

        // ----- nearest thing to use -----
        nearest = null;
        float best = 2.0f;
        Vector3 me = player.transform.position;
        foreach (Interactable it in interactables)
        {
            if (!it.gameObject.activeInHierarchy || it.disabled) continue;
            Vector3 d = it.transform.position - me; d.y = 0;
            if (d.magnitude < best) { best = d.magnitude; nearest = it; }
        }
        prompt = nearest != null ? "[E] " + nearest.label : "";
        if (nearest != null && GameInput.InteractPressed()) Use(nearest);

        // the hungry cat meows at you when you come close
        hissTimer -= Time.deltaTime;
        foreach (Interactable it in interactables)
        {
            if (it.kind != InteractKind.Cat || !it.gameObject.activeInHierarchy) continue;
            Vector3 d = it.transform.position - me; d.y = 0;
            if (d.magnitude < 6f && hissTimer <= 0)
            {
                hissTimer = 6f;
                SoundFX.Play3D("meow", it.transform.position, 0.6f);
            }
        }

        // ----- stairs -----
        if (current.stairsOpen && current.stairsTrigger != null)
        {
            Vector3 d = current.stairsTrigger.position - me; d.y = 0;
            if (d.magnitude < 1.2f) NextFloor();
        }
    }

    void UpdateFlashlight()
    {
        if (GameInput.FlashlightPressed())
        {
            if (charge <= 0) Show(everHadBattery ? "The battery is dead. Find another one!" : "The flashlight does not work. It needs a BATTERY!", 3f);
            else { flashOn = !flashOn; SoundFX.Play2D(sfx, "click", 0.6f); }
        }

        if (flashOn)
        {
            charge -= (100f / batteryLifeSeconds) * Time.deltaTime;
            if (charge <= 0)
            {
                charge = 0;
                flashOn = false;
                Show("The flashlight battery died!", 3f);
            }
        }

        // shadow ghosts kill your light
        shadowBlock = false;
        foreach (Ghost g in ghosts)
            if (g.IsActive && g.type == GhostType.Shadow && g.FlatDistance(player.transform.position) < 8f) shadowBlock = true;

        float intensity = (flashOn && !shadowBlock) ? flashBase : 0f;
        if (intensity > 0)
        {
            if (Time.time > nextFlicker)
            {
                flickerUntil = Time.time + Random.Range(0.05f, 0.2f);
                nextFlicker = Time.time + Random.Range(1.5f, 6f) * (1.1f - danger);
                if (charge < 15f) nextFlicker = Time.time + Random.Range(0.2f, 1f);
            }
            if (Time.time < flickerUntil) intensity = 0.3f;
        }
        player.flashlight.intensity = intensity;
    }

    void UpdateAudioAndDanger()
    {
        float nearestGhost = 999f;
        foreach (Ghost g in ghosts)
            if (g.IsActive) nearestGhost = Mathf.Min(nearestGhost, g.FlatDistance(player.transform.position));
        float target = Mathf.Clamp01(1f - nearestGhost / 12f);
        danger = Mathf.Lerp(danger, target, 3f * Time.deltaTime);

        // heartbeat
        if (danger > 0.2f)
        {
            heartTimer -= Time.deltaTime;
            if (heartTimer <= 0)
            {
                heartTimer = Mathf.Lerp(1.1f, 0.45f, danger);
                SoundFX.Play2D(sfx, "heartbeat", 0.3f + 0.5f * danger);
            }
        }

        // random scary noises somewhere in the house
        ambientTimer -= Time.deltaTime;
        if (ambientTimer <= 0)
        {
            ambientTimer = Random.Range(14f, 32f);
            Vector3 dir = Random.insideUnitSphere; dir.y = 0;
            dir = dir.normalized * Random.Range(5f, 11f);
            string[] pool = { "creak", "whisper", "knock", "thud", "drip", "creak", "thud" };
            string pick = pool[Random.Range(0, pool.Length)];
            SoundFX.Play3D(pick, player.transform.position + dir, pick == "whisper" ? 0.4f : 0.55f);
        }
    }

    void LeaveHideout()
    {
        Openable hop = hiddenSpot.GetComponentInParent<Openable>();
        player.ExitHide(hiddenSpot.exitPoint.position, hiddenSpot.exitPoint.eulerAngles.y);
        if (hop != null) hop.GoTo(hop.restOpen, 1.2f);        // the doors are left half open behind you
        hiddenSpot = null;
        exitTimer = 0f;
    }

    // friends shouting from outside, and a few story moments
    void UpdateStoryEvents()
    {
        if (voiceTimer > 0f) voiceTimer -= Time.deltaTime;
        if (player.hidden || danger > 0.3f) return;

        friendTimer -= Time.deltaTime;
        if (friendTimer <= 0f)
        {
            friendTimer = Random.Range(45f, 80f);
            FriendSay(Pick(friendLines[Mathf.Clamp(floorIndex, 0, friendLines.Length - 1)]));
        }

        if (current.isRoof && catFed && !roofHinted && roofFalls == 0 && ballSpot != null && ballSpot.gameObject.activeInHierarchy)
        {
            Vector3 d = ballSpot.transform.position - player.transform.position; d.y = 0;
            if (d.magnitude < 6f)
            {
                roofHinted = true;
                SoundFX.Play3D("purr", ballSpot.transform.position, 0.8f);
                Show("Somewhere near the ball, a cat purrs.\nIt remembers you.", 5f);
            }
        }
    }

    // ---------------- using things ----------------
    void Use(Interactable it)
    {
        switch (it.kind)
        {
            case InteractKind.Hide:
                hiddenSpot = it;
                hideSeen = GhostSeesPlayer();
                player.EnterHide(it.hidePoint.position, it.hidePoint.eulerAngles.y);
                SoundFX.Play2D(sfx, "click", 0.6f);
                Openable hideOp = it.GetComponentInParent<Openable>();
                if (hideOp != null) hideOp.OpenThen(0f, 0.9f);     // doors open, you slip in, they close behind you
                Show(Pick(hideLines), 3f);
                break;

            case InteractKind.Search:
                Search(it);
                break;

            case InteractKind.Pickup:
                it.gameObject.SetActive(false);
                if (it.item == ItemType.Battery) GiveBattery();
                else if (it.item == ItemType.Ball) Win();
                break;

            case InteractKind.Door:
                int need = KeysNeeded();
                if (keys >= need)
                {
                    if (need == 1) keys = 0;             // the ground floor key stays in its lock
                    current.stairsOpen = true;
                    it.disabled = true;
                    Openable doorOp = it.GetComponentInParent<Openable>();
                    if (doorOp != null) doorOp.GoTo(1f, 0.5f);      // the heavy door swings open slowly
                    else it.gameObject.SetActive(false);
                    SoundFX.Play2D(sfx, "unlock", 1f);
                    Show(need > 1 ? "Click... click... CLICK! All three locks open.\nTake the stairs up to the roof." : "Unlocked! Take the stairs up.", 4f);
                }
                else
                {
                    SoundFX.Play2D(sfx, "buzz", 0.6f);
                    if (need > 1) Show("The roof door has THREE locks.\nYou have " + keys + " / 3 keys.", 3.5f);
                    else Show("The door is locked. You need the KEY.", 3f);
                }
                break;

            case InteractKind.Cat:
                if (hasFood)
                {
                    hasFood = false;
                    catFed = true;
                    it.gameObject.SetActive(false);
                    SoundFX.Play2D(sfx, "purr", 1f);
                    Show("The little cat gobbles it up and purrs, rubbing against your legs.\nThe tag on its red collar reads:  ELI.", 6f);
                }
                else
                {
                    SoundFX.Play3D("meow", it.transform.position, 0.8f);
                    Show("The little cat looks up at you with big eyes and meows.\nIt is so hungry. It needs FOOD.", 4f);
                }
                break;

            case InteractKind.Puzzle:
                if (it.used) { Show("The panel is already open.", 2f); break; }
                puzzleObj = it;
                state = State.Puzzle;
                player.canMove = false;
                break;
        }
    }

    // E on a drawer, trunk or bed: it opens and you find what is inside at once.
    // You can keep moving while it opens (no waiting, no freezing in place).
    void Search(Interactable it)
    {
        if (it.used) { Show("You already searched here.", 2f); return; }
        it.used = true;
        Openable op = it.GetComponentInParent<Openable>();
        if (op != null) op.GoTo(1f);
        else SoundFX.Play3D("creak", it.transform.position, 0.5f);
        SoundFX.Play3D("rummage", it.transform.position, 0.5f);
        ResolveSearch(it);
    }

    void ResolveSearch(Interactable it)
    {
        switch (it.item)
        {
            case ItemType.Key:
                keys++;
                SoundFX.Play2D(sfx, "pickup", 1f);
                if (it == lostKeySpot)
                {
                    if (lostKeyGlint != null) Destroy(lostKeyGlint);
                    lostKeyGlint = null; lostKeySpot = null;
                    floor2KeysKept = keys;
                    Show("There it is! The key you lost in the fall.  (" + keys + " / 3)\nBack to the roof door!", 4f);
                }
                else if (KeysNeeded() > 1) Show("You found a KEY!  (" + keys + " / 3)", 3f);
                else Show("You found a KEY!", 3f);
                break;
            case ItemType.Battery:
                GiveBattery();
                break;
            case ItemType.CatFood:
                hasFood = true;
                SoundFX.Play2D(sfx, "pickup", 1f);
                Show("You found a can of CAT FOOD!", 3f);
                break;
            case ItemType.Note:
                notes.Add(it.noteText);
                SoundFX.Play2D(sfx, "pickup", 1f);
                Show("You found a note:\n" + it.noteText, 5f);
                break;
            case ItemType.Lore:
                loreFound++;
                SoundFX.Play2D(sfx, "pickup", 0.8f);
                Show(it.noteText, 8f);
                break;
            case ItemType.Toy:
                toyFound[Mathf.Clamp(floorIndex, 0, toyFound.Length - 1)] = true;
                toys = CountToys();
                SoundFX.Play2D(sfx, "pickup", 1f);
                Show("You found one of Eli's toys:\n" + toyNames[Mathf.Clamp(toys - 1, 0, toyNames.Length - 1)] + "\n(" + toys + " / 3)", 6f);
                break;
            default:
                Show(Pick(nothingLines), 3f);
                break;
        }
    }

    void GiveBattery()
    {
        charge = 100f;
        everHadBattery = true;
        flashOn = true;
        SoundFX.Play2D(sfx, "pickup", 1f);
        Show("You found a BATTERY! The flashlight works.\n(F = on / off)", 4f);
    }

    void UpdatePuzzle()
    {
        for (int n = 1; n <= 3; n++)
            if (GameInput.NumberPressed(n))
            {
                slots[n - 1] = (slots[n - 1] + 1) % Symbols.Length;
                SoundFX.Play2D(sfx, "click", 0.7f);
            }

        if (GameInput.ClosePressed())
        {
            state = State.Playing;
            player.canMove = true;
            return;
        }

        if (GameInput.SubmitPressed())
        {
            string code = "" + Symbols[slots[0]] + Symbols[slots[1]] + Symbols[slots[2]];
            if (code == puzzleObj.answer)
            {
                puzzleObj.used = true;
                keys++;
                SoundFX.Play2D(sfx, "unlock", 1f);
                Show("CLICK! The panel opens. You got a KEY!  (" + keys + " / " + KeysNeeded() + ")", 4f);
                state = State.Playing;
                player.canMove = true;
            }
            else
            {
                SoundFX.Play2D(sfx, "buzz", 0.8f);
                Show("Wrong code!", 2f);
            }
        }
    }

    // ---------------- text helpers ----------------
    bool CatBlocking()
    {
        foreach (Interactable it in interactables)
            if (it.kind == InteractKind.Cat && it.gameObject.activeInHierarchy) return true;
        return false;
    }

    bool PuzzleUnsolved()
    {
        foreach (Interactable it in interactables)
            if (it.kind == InteractKind.Puzzle && !it.used) return true;
        return false;
    }

    string Objective()
    {
        if (current.isRoof)
            return (guide != null && guide.gameObject.activeSelf) ? "Follow the cat! It knows the safe way to the ball."
                                                                  : "Find the ball behind the laundry! Watch out for rotten boards.";
        if (!everHadBattery) return "Find a battery for your flashlight";
        if (current.stairsOpen) return "Take the stairs up";

        string s = "";
        if (CatBlocking()) s += hasFood ? "Feed the cat.  " : "Find food for the hungry cat.  ";
        int need = KeysNeeded();
        if (keys < need)
        {
            if (need == 1) s += "Find the key.";
            else if (lostKeySpot != null) s += "Find the key you lost in the fall  (" + keys + " / 3)";
            else if (PuzzleUnsolved()) s += "Find 3 keys  (" + keys + " / 3).  One is locked in the symbol panel: find the notes.";
            else s += "Find the keys  (" + keys + " / 3)";
        }
        else
            s += need > 1 ? "Open the roof door with your 3 keys." : "Open the stairs door.";
        return s;
    }

    // ---------------- UI ----------------
    void OnGUI()
    {
        if (current == null) return;

        if (bigStyle == null)
        {
            bigStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
        }
        bigStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.045f);
        smallStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.03f);

        float W = Screen.width, H = Screen.height;
        Rect full = new Rect(0, 0, W, H);

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            buttonStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            lineStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
        }
        titleStyle.fontSize = Mathf.RoundToInt(H * 0.1f);
        buttonStyle.fontSize = Mathf.RoundToInt(H * 0.042f);
        lineStyle.fontSize = Mathf.RoundToInt(H * 0.036f);

        if (state == State.Menu) { DrawMenu(W, H, full); return; }
        if (state == State.Intro) { DrawIntro(W, H, full); return; }
        if (state == State.Ending) { DrawEnding(W, H, full); return; }
        if (state == State.Won) { DrawEndScreen(W, H, full); return; }

        // ----- story -----
        if (state == State.Story)
        {
            DrawRect(full, new Color(0, 0, 0, 1));
            Text(new Rect(W * 0.1f, H * 0.2f, W * 0.8f, H * 0.5f), storyPages[Mathf.Min(page, storyPages.Length - 1)], bigStyle, Color.white);
            Text(new Rect(0, H * 0.85f, W, H * 0.08f), "Press SPACE to continue", smallStyle, new Color(0.6f, 0.6f, 0.6f), true);
            return;
        }

        // ----- red screen when a ghost is close -----
        if (danger > 0.01f) DrawRect(full, new Color(0.6f, 0f, 0f, danger * 0.45f));
        if (flashTimer > 0) DrawRect(full, new Color(1f, 1f, 1f, flashTimer));

        // ----- hiding: only a thin slit to look through -----
        if (player.hidden)
        {
            DrawRect(new Rect(0, 0, W, H * 0.44f), Color.black);
            DrawRect(new Rect(0, H * 0.56f, W, H * 0.44f), Color.black);
        }

        // ----- HUD -----
        Text(new Rect(20, 12, W * 0.6f, 40), current.floorName, smallStyle, Color.white);
        Text(new Rect(20, 12 + H * 0.04f, W * 0.7f, 40), "Goal: " + Objective(), smallStyle, new Color(1f, 0.85f, 0.3f));

        string bat = (charge > 0) ? "Flashlight: " + Mathf.CeilToInt(charge) + "%" + (flashOn ? "" : " (off)") : "Flashlight: no battery";
        Text(new Rect(20, 12 + H * 0.08f, W * 0.6f, 40), bat, smallStyle, charge > 20 ? Color.white : new Color(1f, 0.3f, 0.3f));

        string inv = "";
        if (keys > 0 && !current.isRoof) inv += KeysNeeded() > 1 ? "[KEYS " + keys + " / " + KeysNeeded() + "] " : "[KEY] ";
        if (hasFood) inv += "[CAT FOOD] ";
        if (inv != "") Text(new Rect(20, 12 + H * 0.12f, W * 0.6f, 40), inv, smallStyle, new Color(0.4f, 1f, 0.5f));
        Text(new Rect(20, 12 + H * 0.16f, W * 0.6f, 40), "Eli's toys: " + toys + " / 3", smallStyle, new Color(0.75f, 0.7f, 1f));

        if (notes.Count > 0)
        {
            string n = "NOTES\n";
            foreach (string s in notes) n += "- " + s + "\n";
            Text(new Rect(W * 0.62f, 12, W * 0.36f, H * 0.5f), n, smallStyle, new Color(0.9f, 0.9f, 0.7f));
        }

        // stamina bar
        float barW = W * 0.2f;
        DrawRect(new Rect(20, H - 40, barW, 14), new Color(0, 0, 0, 0.6f));
        DrawRect(new Rect(20, H - 40, barW * (player.stamina / player.maxStamina), 14), new Color(0.3f, 0.8f, 1f, 0.9f));

        // friends shouting from outside
        if (voiceTimer > 0f && state == State.Playing)
            Text(new Rect(W * 0.1f, H * 0.66f, W * 0.8f, H * 0.1f), voice, smallStyle, new Color(0.65f, 0.85f, 1f), true);

        // prompt
        if (prompt != "" && state == State.Playing)
            Text(new Rect(0, H * 0.78f, W, 50), prompt, bigStyle, Color.white);

        // falling through the roof: everything goes black for a moment
        if (fade > 0.001f) DrawRect(full, new Color(0f, 0f, 0f, fade));

        // message
        if (msgTimer > 0 && state != State.Dead)
            Text(new Rect(W * 0.1f, H * 0.15f, W * 0.8f, H * 0.25f), msg, bigStyle, Color.white);

        // ----- puzzle panel -----
        if (state == State.Puzzle)
        {
            DrawRect(full, new Color(0, 0, 0, 0.8f));
            Text(new Rect(0, H * 0.15f, W, 60), "SYMBOL PANEL", bigStyle, new Color(0.3f, 1f, 0.4f));
            for (int i = 0; i < 3; i++)
            {
                Rect box = new Rect(W * 0.5f - W * 0.2f + i * W * 0.14f, H * 0.35f, W * 0.12f, H * 0.2f);
                DrawRect(box, new Color(0.1f, 0.25f, 0.1f, 1f));
                Text(box, "" + Symbols[slots[i]], bigStyle, Color.white);
                Text(new Rect(box.x, box.y + box.height, box.width, 40), "press " + (i + 1), smallStyle, new Color(0.7f, 0.7f, 0.7f), true);
            }
            Text(new Rect(0, H * 0.72f, W, 60), "1 / 2 / 3 = change symbol     ENTER = try     Q = close", smallStyle, Color.white, true);
        }

        // ----- dead -----
        if (state == State.Dead)
        {
            DrawRect(full, new Color(0, 0, 0, Mathf.Clamp01(deadTime)));
            if (deadTime > 1f)
                Text(full, "YOU DIED\n" + deathReason + "\n\n" + deathHint + "\n\nPress R to try again from the checkpoint", bigStyle, new Color(0.9f, 0.1f, 0.1f));
        }
    }

    // ---------------- menu / ending drawing ----------------
    Texture2D Vignette()
    {
        if (vignette != null) return vignette;
        const int n = 128;
        vignette = new Texture2D(n, n, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                float a = Mathf.Clamp01((d - 0.35f) / 0.65f);
                px[y * n + x] = new Color32(0, 0, 0, (byte)(a * a * 235));
            }
        vignette.SetPixels32(px);
        vignette.wrapMode = TextureWrapMode.Clamp;
        vignette.Apply();
        return vignette;
    }

    // a menu entry: text that turns red when the mouse is over it; returns true when clicked
    bool MenuButton(Rect r, string label)
    {
        bool over = r.Contains(Event.current.mousePosition);
        Color c = over ? new Color(1f, 0.25f, 0.2f) : new Color(0.88f, 0.86f, 0.82f);
        Text(r, (over ? "›  " : "   ") + label, buttonStyle, c);
        if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && over)
        {
            Event.current.Use();
            SoundFX.Play2D(sfx, "click", 0.7f);
            return true;
        }
        return false;
    }

    void DrawMenu(float W, float H, Rect full)
    {
        GUI.DrawTexture(full, Vignette());
        DrawRect(new Rect(0, 0, W * 0.5f, H), new Color(0, 0, 0, 0.35f));       // darker on the left, where the menu is

        // the title flickers now and then, like a dying bulb
        float flick = (Mathf.PerlinNoise(Time.time * 3f, 0.3f) > 0.82f) ? 0.35f : 1f;
        float x = W * 0.07f;
        Text(new Rect(x, H * 0.12f, W * 0.8f, H * 0.14f), GameTitle.ToUpper(), titleStyle, new Color(0.78f, 0.07f, 0.05f, flick));
        Text(new Rect(W * 0.8f, H * 0.93f, W * 0.18f, H * 0.05f), "v" + Version, smallStyle, new Color(0.5f, 0.5f, 0.52f));
        Text(new Rect(x + 6, H * 0.255f, W * 0.8f, H * 0.06f), "Your ball is on the roof. Go and get it.", smallStyle, new Color(0.75f, 0.75f, 0.78f));

        if (menuPanel == 0)
        {
            float y = H * 0.42f, step = H * 0.085f, bw = W * 0.35f, bh = H * 0.07f;
            if (MenuButton(new Rect(x, y, bw, bh), "NEW GAME")) StartNewGame(true);
            if (MenuButton(new Rect(x, y + step, bw, bh), "HOW TO PLAY")) menuPanel = 1;
            if (MenuButton(new Rect(x, y + step * 2f, bw, bh), "CREDITS")) { menuPanel = 2; menuCreditsStart = Time.time; }
            if (MenuButton(new Rect(x, y + step * 3f, bw, bh), "QUIT")) QuitGame();
            Text(new Rect(x + 6, H * 0.9f, W * 0.6f, H * 0.05f), "Press ENTER to start", smallStyle, new Color(0.55f, 0.55f, 0.58f));
        }
        else if (menuPanel == 2)
        {
            // the same roll as at the end of the game, going round and round
            DrawRect(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.8f));
            float total = 0f;
            foreach (var l in CreditLines()) total += CreditLineHeight(l.Value, H);
            float scroll = ((Time.time - menuCreditsStart) * H * 0.07f) % (total + H * 0.9f);
            DrawCreditsBlock(W, H, H * 0.85f - scroll);
            DrawRect(new Rect(0, H * 0.86f, W, H * 0.14f), Color.black);
            if (MenuButton(new Rect(W * 0.43f, H * 0.9f, W * 0.3f, H * 0.07f), "BACK")) menuPanel = 0;
        }
        else
        {
            string help =
                "CONTROLS\n" +
                "WASD  move       Mouse  look       Shift  run\n" +
                "E  use / search / hide       F  flashlight\n\n" +
                "HOW TO SURVIVE\n" +
                "Find batteries: without light you will not get far.\n" +
                "When the screen turns red, a ghost is close. Hide in a wardrobe, a bed or a crate.\n" +
                "Search drawers, trunks and beds for keys, notes and Eli's toys.\n" +
                "On the roof, listen: rotten boards creak before they break.\n" +
                "Find all three of Eli's toys for the true ending.";
            Text(new Rect(x, H * 0.36f, W * 0.86f, H * 0.45f), help, smallStyle, new Color(0.85f, 0.85f, 0.85f));
            if (MenuButton(new Rect(x, H * 0.84f, W * 0.3f, H * 0.07f), "BACK")) menuPanel = 0;
        }
        if (fadeIn > 0) DrawRect(full, new Color(0, 0, 0, Mathf.Clamp01(fadeIn)));
    }

    // the names and the letter, centred; scroll = how far the block has moved up (in pixels)
    void DrawCreditsBlock(float W, float H, float top)
    {
        float y = top;
        TextAnchor oldT = titleStyle.alignment, oldB = buttonStyle.alignment;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle.alignment = TextAnchor.MiddleCenter;
        foreach (var l in CreditLines())
        {
            float h = CreditLineHeight(l.Value, H);
            Rect r = new Rect(W * 0.1f, y, W * 0.8f, h);
            if (y > -h && y < H)
            {
                switch (l.Value)
                {
                    case 3: Text(r, l.Key, titleStyle, new Color(0.78f, 0.07f, 0.05f)); break;
                    case 0: Text(r, l.Key, smallStyle, new Color(0.6f, 0.6f, 0.65f), true); break;
                    case 1: Text(r, l.Key, buttonStyle, new Color(0.95f, 0.93f, 0.88f)); break;
                    case 2: Text(r, l.Key, lineStyle, new Color(0.85f, 0.83f, 0.78f)); break;
                }
            }
            y += h;
        }
        titleStyle.alignment = oldT;
        buttonStyle.alignment = oldB;
    }

    void DrawIntro(float W, float H, Rect full)
    {
        float bar = H * 0.11f;
        DrawRect(new Rect(0, 0, W, bar), Color.black);
        DrawRect(new Rect(0, H - bar, W, bar), Color.black);
        float a;
        string sub = intro.Subtitle(out a);
        if (sub.Length > 0)
            Text(new Rect(W * 0.08f, H - bar - H * 0.1f, W * 0.84f, H * 0.09f), sub, lineStyle, new Color(1f, 0.96f, 0.88f, a));
        Text(new Rect(0, H - bar * 0.7f, W, bar * 0.5f), "SPACE to skip", smallStyle, new Color(0.45f, 0.45f, 0.45f), true);
        float f = intro.Fade;
        if (f > 0.001f) DrawRect(full, new Color(0, 0, 0, f));
    }

    void DrawEnding(float W, float H, Rect full)
    {
        if (creditsTime >= 0f)
        {
            DrawRect(full, Color.black);
            DrawCreditsBlock(W, H, H - creditsTime * H * 0.07f);
            Text(new Rect(0, H * 0.94f, W, H * 0.05f), "SPACE to skip", smallStyle, new Color(0.35f, 0.35f, 0.35f), true);
            return;
        }
        GUI.DrawTexture(full, Vignette());
        // black bars like a film
        float bar = H * 0.11f * Mathf.Clamp01(endTime / 1.5f);
        DrawRect(new Rect(0, 0, W, bar), Color.black);
        DrawRect(new Rect(0, H - bar, W, bar), Color.black);

        if (endTime < 2.2f)
            Text(new Rect(0, H * 0.4f, W, H * 0.1f), "YOU GOT THE BALL!", bigStyle, new Color(1f, 0.95f, 0.8f, Mathf.Clamp01(1.5f - Mathf.Abs(endTime - 1.1f))));

        // the story lines appear one by one; only the last few stay on screen
        float y0 = H * 0.52f, lh = H * 0.055f;
        int shown = 0;
        for (int i = 0; i < endLines.Length; i++) if (endTime >= EndLineTime(i)) shown = i + 1;
        int first = Mathf.Max(0, shown - 4);
        for (int i = first; i < shown; i++)
        {
            float a = Mathf.Clamp01((endTime - EndLineTime(i)) / 1.2f);
            if (i < shown - 3) a *= 0.4f;
            Text(new Rect(W * 0.1f, y0 + (i - first) * lh, W * 0.8f, lh), endLines[i], lineStyle, new Color(0.92f, 0.9f, 0.85f, a));
        }
        if (endTime > 1f) Text(new Rect(0, H - bar * 0.75f, W, bar * 0.5f), "SPACE to skip", smallStyle, new Color(0.45f, 0.45f, 0.45f), true);
        if (fade > 0.001f) DrawRect(full, new Color(0, 0, 0, fade));
    }

    void DrawEndScreen(float W, float H, Rect full)
    {
        DrawRect(full, new Color(0, 0, 0, 0.82f));
        GUI.DrawTexture(full, Vignette());
        TextAnchor old = titleStyle.alignment;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        Text(new Rect(0, H * 0.1f, W, H * 0.14f), endTrue ? "TRUE ENDING" : "THE END", titleStyle, endTrue ? new Color(0.6f, 0.88f, 1f) : new Color(0.85f, 0.1f, 0.08f));
        titleStyle.alignment = old;
        string sub = endTrue ? "You set them free." : "Find all of Eli's toys to set them free.";
        Text(new Rect(0, H * 0.25f, W, H * 0.06f), sub, lineStyle, new Color(0.85f, 0.85f, 0.85f));

        int mins = Mathf.FloorToInt(playTime / 60f), secs = Mathf.FloorToInt(playTime % 60f);
        string stats =
            "Time:   " + mins + ":" + secs.ToString("00") + "\n" +
            "Caught by ghosts:   " + deaths + "\n" +
            "Fell through the roof:   " + roofFalls + "\n" +
            "Eli's toys:   " + toys + " / 3";
        Text(new Rect(W * 0.3f, H * 0.36f, W * 0.4f, H * 0.25f), stats, smallStyle, new Color(0.9f, 0.85f, 0.6f), true);

        float bw = W * 0.24f, bh = H * 0.07f, x = W * 0.5f - bw * 0.35f, y = H * 0.64f;
        if (MenuButton(new Rect(x, y, bw, bh), "PLAY AGAIN")) StartNewGame(false);
        if (MenuButton(new Rect(x, y + bh * 1.15f, bw, bh), "MAIN MENU")) { ResetRun(); LoadFloor(0, false); EnterMenu(); }
        if (MenuButton(new Rect(x, y + bh * 2.3f, bw, bh), "QUIT")) QuitGame();
    }

    void DrawRect(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Text(Rect r, string s, GUIStyle style, Color c, bool center = false)
    {
        TextAnchor old = style.alignment;
        if (center) style.alignment = TextAnchor.UpperCenter;
        style.normal.textColor = new Color(0f, 0f, 0f, c.a);    // the shadow fades with the text
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, style);
        style.normal.textColor = c;
        GUI.Label(r, s, style);
        style.alignment = old;
    }
}
