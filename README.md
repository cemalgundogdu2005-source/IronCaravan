# Iron Caravan

A 3D train and trade game made with Unity for a data structures course. You carry passengers and goods between stations, fight off bandits and upgrade your train.

![Journey](Belgeler/ekran/08_journey.png)

| Market | Map |
|---|---|
| ![Market](Belgeler/ekran/03_market.png) | ![Map](Belgeler/ekran/06_map.png) |

## Play without Unity

1. Download the game: **[IronCaravan_Windows.zip](https://github.com/cemalgundogdu2005-source/IronCaravan/raw/main/Indir/IronCaravan_Windows.zip)** (72 MB, Windows).
2. Right-click the file and choose **Extract All**.
3. Open `IronCaravan.exe`. If Windows shows a warning, choose **More info > Run anyway**.

The game menus are in Turkish.

Other downloads:

- [Developer version](https://github.com/cemalgundogdu2005-source/IronCaravan/raw/main/Indir/IronCaravan_Dev_Windows.zip): jump to any station, start raids, first-person battle mode
- [Presentation in English](https://github.com/cemalgundogdu2005-source/IronCaravan/raw/main/Indir/IronCaravan_Presentation_EN.pptx)
- [Presentation in Turkish](https://github.com/cemalgundogdu2005-source/IronCaravan/raw/main/Indir/IronCaravan_Sunum_TR.pptx)

## How to open in Unity

1. Install **Unity 2022.3.48f1**.
2. Click **Code > Download ZIP** and extract it, or clone the repository.
3. In Unity Hub choose **Add**, select the folder and open it. The first import takes a few minutes.
4. Open the **World** scene and press Play.

## Controls

| Key | Action |
|---|---|
| W / S | Drive forward / backward |
| Space | Brake |
| V | Take the first shortcut track ahead (press again to cancel) |
| Left click | Shoot bandits |
| T (hold) | Rewind the last 10 seconds |
| Ctrl+Z / Ctrl+Y | Undo / redo in the canyon puzzle |

**Win:** earn 12,000 akçe. **Lose:** stay without wagons for 60 seconds.

## Data structures and algorithms

All of these are written by hand, without the built-in collections. File names and comments are in Turkish.

| Structure / algorithm | File | Used for |
|---|---|---|
| Stack | `DiziYigin.cs` | Undo and redo |
| Queue | `HalkaKuyruk.cs` | Passengers on the platform |
| Doubly linked list | `CiftBagliListe.cs` | Wagons |
| Min-heap | `OncelikKuyrugu.cs` | Governors board first, timed events |
| Ring buffer | `HalkaTampon.cs` | Rewinding time |
| Insertion, Merge, Quick Sort | `Siralama.cs` | Cargo, market table, leaderboard |
| Dijkstra, BFS | `RotaBulucu.cs` | Fastest route with 4 shortcut tracks and storms, number of stops |
| Greedy | `OtomatikYukleyici.cs` | Auto buy |

## Code layout

`Assets/_Project/Scriptler` has layers that depend in one direction only:

- `1_VeriYapilari`: data structures and sorting, no Unity code
- `2_OyunKurallari`: game rules, no Unity code
- `3_UnityTarafi`: scenes, input, UI and sound
- `4_EditorAraclari`: editor tools

Tests are in `Assets/_Project/Testler`. Run them from **Window > General > Test Runner**.

## Tools used

Unity, Claude (code and documents) and Meshy (3D models).
