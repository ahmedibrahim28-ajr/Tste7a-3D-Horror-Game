<div align="center">

# 👻 Tste7a Game

**A first-person 3D horror game about the one thing every kid has lost: the football on the neighbor's roof.**

![Unity](https://img.shields.io/badge/Unity-6-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-.NET-purple?logo=csharp)
![Platform](https://img.shields.io/badge/Platform-Windows-blue?logo=windows)
![Version](https://img.shields.io/badge/Version-1.8-red)

[**⬇️ Download the game**](../../releases/latest) · [How to play](#️-how-to-play) · [The team](#-the-team)

</div>

---

## 📖 The Story

It's sunset in an abandoned neighborhood. A group of kids are playing football in the street, the way they do every evening.

Then **Bassel**, orange hair and a Ronaldo No.7 shirt, goes for a **bicycle kick**.

The ball flies over the keeper, over the goal… and lands on the roof of the old house at the end of the street. The house nobody goes into.

Someone has to get it back. That someone is you.

---

## 🎮 Gameplay

Get through the house **one floor at a time**, all the way up to the roof.

| Level | What's waiting for you |
|---|---|
| 🏚️ **Ground Floor** | Dark rooms, locked doors and the first notes about what happened in this house |
| 🕯️ **Second Floor** | Ghosts that hunt you, hidden keys and notes, and places to hide when they come |
| 🌙 **The Roof** | Moonlight, broken boards and **traps**. Fall through one and you drop back to floor 2 and lose a key |

### Features
- 🎬 **An opening cutscene**: the street match, Bassel's slow-motion bicycle kick, and the ball landing on the roof
- 👻 **Ghosts** that wander the halls and come for you, so hide before they find you
- 🔦 **A flashlight** that needs batteries
- 🔑 **Keys, notes and puzzles** to unlock each floor
- 🕳️ **Roof traps**: fall in and you'll have to find your lost key again
- 🐱 **A cat** that shows up to lead you safely past the traps to the ball
- 🏙️ **An abandoned neighborhood** with ruined buildings, a factory and burned cars
- 🏁 **A start menu, an ending and credits**

---

## 🕹️ How to Play

### Download & run
1. Go to the [**Releases**](../../releases/latest) page and download **`Tste7a.zip`**.
2. **Extract** the zip.
3. Open the folder and run **`Tste7a.exe`**.

> ⚠️ Keep all the files together. `Tste7a.exe` needs the `Tste7a_Data` folder and the `.dll` files next to it to run.
>
> If Windows shows "Windows protected your PC", click **More info → Run anyway**. This happens because the game isn't signed by a publisher.

### Controls
| Key | Action |
|---|---|
| `W` `A` `S` `D` | Move |
| `Mouse` | Look around |
| `Shift` | Run |
| `E` | Use / search / hide |
| `F` | Flashlight on / off |
| `Enter` | Start / continue |

**System requirements:** Windows 10/11 (64-bit) and a DirectX 12 graphics card.

---

## 🛠️ How It's Made

Built with **Unity 6** and written entirely in **C#**.

There are no imported 3D models or asset-store packs. **The whole world is generated from code:**
- 🧱 **Meshes:** the house, furniture, kids, ghosts, cat and ball are all built in code (`MeshGen`)
- 🎨 **Textures:** brick, wood, concrete, the night sky and the city lights are all drawn in code (`TexGen`)
- 🔊 **Sounds:** footsteps, kicks, ghost whispers, crickets and the clock are generated in code (`SoundFX`)
- 🏗️ **The level builder:** one editor menu click builds every floor, the roof and the street scene (`HouseBuilder`)
- 🦴 **Character animation:** a jointed rig with a pose system for running, kicking, the bicycle kick and getting up (`KidAnim`)

### Project structure
```
Assets/
├── Scripts/                  # Runs in the game
│   ├── GameManager.cs        # Story, levels, menu, ending, UI
│   ├── PlayerController.cs   # First-person movement and camera
│   ├── Ghost.cs              # Ghost AI
│   ├── RoofTrap.cs           # Roof traps and falling
│   ├── CatGuide.cs           # Cat that leads the player
│   ├── IntroCutscene.cs      # Opening cutscene timeline
│   ├── KidAnim.cs            # Character poses and animation
│   └── SoundFX.cs            # Procedural sound effects
└── Editor/                   # Builds the world inside Unity
    ├── HouseBuilder*.cs      # Floors, roof and street
    ├── MeshGen.cs            # 3D meshes
    ├── TexGen*.cs            # Textures
    └── BuildExe.cs           # One-click Windows build
```

### Open the project in Unity
1. Download or clone this repository (green **Code** button above).
2. Open the folder in **Unity 6 (6000.6.10f1)** from Unity Hub.
3. From the top menu, choose **Tste7a → Build Game** to generate the scene.
4. Press **Play**, or choose **Tste7a → Build Windows EXE** to make your own build.

---

## 👥 The Team

| | Name |
|---|---|
| 🎮 | **Ahmed Ibrahim** |
| 🎮 | **Omar Nader** |
| 🎮 | **Mohamed Neyazy** |
| 🎮 | **Shahd Mohamed** |

Special thanks to **Dr. Nsrin** for her guidance and support throughout the course. 🙏

---

<div align="center">

*Made with fear, football and a lot of C#.* ⚽👻

</div>
