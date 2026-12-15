# 🧂 MELHA — ملحة
**Graphic Design Project · Blender + Unity**

*A tiny grain of salt. A giant kitchen.*
A grain of salt falls out of the salt shaker and must cross a huge kitchen table to get back home.

![Melha models made in Blender](Blender_Models/Melha_Models_Preview.png)

## 🎮 Gameplay
- Reach the **salt shaker** before the 3-minute timer runs out.
- Collect **sugar crystals** (21 in the level). Each one heals a little salt.
- Your **salt bar** goes down when you get hurt, and the grain shrinks with it.
- Level sections: cutting board & fruit → **water drops** from two taps → three **chopping knives** → a **hot frying pan** (jump on the tins!) → a **blender** that pulls you in → the salt shaker.

## ⌨️ Controls
| Key | Action |
|---|---|
| WASD / Arrows | Move |
| Space | Jump |
| Mouse | Look around |
| C | Center camera |
| R | Restart |
| Esc | Free the mouse |

## 📂 Project structure
| Folder | Contents |
|---|---|
| `Melha_Unity_Project/` | Unity **6.7 LTS** project (URP). Scene: `Assets/Melha/Scenes/Melha.unity` |
| `Assets/Melha/Scripts` | Game code (player, camera, hazards, UI, game manager) |
| `Assets/Melha/Editor` | `MelhaBuilder.cs` builds the whole level (menu **Melha → Build Game Scene**) |
| `Blender_Models/` | `Melha_Models.blend` — the 12 models made in Blender + preview render |

## ▶️ How to open
1. Unity Hub → **Add** → select `Melha_Unity_Project` (Unity 6.7 LTS).
2. Open `Assets/Melha/Scenes/Melha.unity` and press **Play**.
3. Press **Space** to start.

## 🎨 Made in Blender
Salt grain (player), salt shaker, sugar crystal, water drop, tap, knife, frying pan, blender, plate, spoon, fork, mug.

## Credits
- Food props, textures and HDRI: [Poly Haven](https://polyhaven.com) (CC0)
- Font: Fredoka (SIL Open Font License — see `OFL.txt`)
- Sound effects: [freesound.org](https://freesound.org)
- Music and lose sound: generated for this project
