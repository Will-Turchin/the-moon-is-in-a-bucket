# THE MOON IS IN A BUCKET

[Watch the 20-second in-engine reel](Art/Moonrise.mp4) | [Windows download](MoonBucket-Windows.zip) | [Blender library](Art/Underbough.blend)

Protect the moon for 5 minutes 20 seconds, then clear any surviving pests. The moon rises for five seconds. A broken bucket ends the run immediately.

## Start a game

- **Windows x64** — Run [Play/MoonBucket.exe](Play/MoonBucket.exe) with [raylib.dll](Play/raylib.dll) and the complete [Data folder](Play/Data) beside it. You can also unzip the Windows download and launch the executable inside. Press H to start. Press M to toggle sound for the current window. The standalone player runs the Unity project's shared C# game and view code through raylib.
- **Unity** — Open [MoonBucket](MoonBucket) in a licensed Unity 6000.7.0f1 Editor. Open [Clearing.unity](MoonBucket/Assets/Clearing.unity) and press Play. The scene starts empty and [MoonGame.cs](MoonBucket/Assets/MoonGame.cs) creates the game at runtime. Use **Moon → Build Windows** for the Unity player. Editor startup was blocked here by a missing license.
- **Host** — Press **H** to begin alone or accept a second player. Backspace clears digits in the menu. Try **205** or **206**, or press **N** to roll a seed.
- **Join** — Launch a second instance and press **J**. The host listens only on 127.0.0.1 port 27961. Use **P** in the guest window to assign the first XInput gamepad, then click back into the host. Keep both windows visible. Without a gamepad, switch focus for one-at-a-time testing.

## Controls

| Action | Mouse and keyboard | Guest gamepad |
| --- | --- | --- |
| Move and look | WASD and mouse | Left and right sticks |
| Wand or mounted sling | Hold left mouse | RT |
| Mine purple stone or blue rock | Hold right mouse | LT |
| Mount or leave sling, ride or call lift, take or use turnip | E | A |
| Drop turnip immediately | Q | B |
| Build between gold posts for 4 stone | B | X |
| Widen sentry arc for 10 stone | U near sling | Y |
| Help a rising lift | Hold F at surface winch | LB |
| Field notes and map | Tab | Start |
| Toggle sound | M | Keyboard |

**R** replays the seed and **N** starts a fresh one for both players. Only the host can restart. **Esc** frees the mouse. Click to return or press Esc again to leave. Time keeps running.

## First run

1. The defender starts with enough stone for one barricade. Guard the exposed approach. Climbers use the high root to bypass the outer barrier. A stump breaks wicker quickly. Save space for an inner fallback.
2. The miner heads south to the blue lift. Dig the shallow purple strip and walk back onto the deck to bank the bag of 12 for both players. Follow the north tunnel through the rich seam and back toward the turnip. Cut the blue wall from the chamber side to shorten later trips.
3. Point the sling down a lane before dismounting. The mint lines show what it covers. Widening the arc from 38 to 114 degrees helps it watch both paths. Manual shots hit harder and fire faster.
4. Carry the turnip up alone in 15 seconds or call for a short crank at the winch east of the lift. Use it at the bucket for a 26-second ward. Drop it if a climber gets through. There is only one turnip.

[Playtest results and verification](TESTS.md) include the two paired runs and the outstanding checks.

## Art and sound

The clearing and mine use a library of 62 Blender mesh parts. Mesh pivots, vertex pigments and light tags feed both renderers. The camera, character poses, attack curves, lift, winch, sling, moonrise, particles and sound cues run in the shared C# view. The attack schedule and two-player simulation are unchanged. The menu shows a live scene with both goblins. Open field notes to see the map, seeds and team status.

See [Art/README.md](Art/README.md) for source and rebuild notes. The [credits](Play/CREDITS.txt) list the music, effects, adaptations and licenses. Keep those credits, the [Alegreya font license](Play/ALEGREYA-LICENSE.txt) and [raylib license](Play/RAYLIB-LICENSE.txt) with the player.
