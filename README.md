# THE MOON IS IN A BUCKET

[Watch the 20-second in-engine reel](Art/Moonrise.mp4) | [Windows download](MoonBucket-Windows.zip) | [Blender library](Art/Underbough.blend)

You stole the moon. The forest is coming to set it free. Keep the bucket intact for 5 minutes 20 seconds and banish the remaining forest spirits to bind the moon to your spell.

## Two witches

When a second player joins, a second sling appears across from the first. Either witch can use either sling. Leave each aimed down a different lane for automatic fire. Research benefits both. Acorns, caps and stumps have more health in co-op. If your partner disconnects, surviving ground enemies keep their health percentage and the co-op reinforcements disappear.

- **Acorn Witch** stops beyond the outer gate. Watch for her glowing wand. She summons marching acorns every 3.6 seconds until defeated.
- **Songbird** circles above the clearing and dives through the moon every five seconds. One wand or sling hit brings it down. Automatic fire ignores birds. Watch the dive warning and aim across its path.

## Start a game

- **Windows x64** — Run [Play/MoonBucket.exe](Play/MoonBucket.exe) with [raylib.dll](Play/raylib.dll) and the complete [Data folder](Play/Data) beside it. You can also unzip the Windows download and launch the executable inside. Press H to start. Press M to toggle sound for the current window. The standalone player runs the Unity project's shared C# game and view code through raylib.
- **Unity** — Open [MoonBucket](MoonBucket) in a licensed Unity 6000.7.0f1 Editor. Open [Clearing.unity](MoonBucket/Assets/Clearing.unity) and press Play. The scene starts empty and [MoonGame.cs](MoonBucket/Assets/MoonGame.cs) creates the game at runtime. Use **Moon → Build Windows** for the Unity player. Editor startup was blocked here by a missing license.
- **Host** — Press **H** to begin alone or accept a second player. Backspace clears digits in the menu. Try **205** or **206**, or press **N** to roll a seed.
- **Join** — Launch a second instance and press **J**. The host listens only on 127.0.0.1 port 27961. Press **X** on a free Windows XInput controller to join directly. Each window keeps its assigned controller in the background. For keyboard plus controller, start with **H**, join with **X** in the second window, then click back into the host. Keep both windows visible. Without a gamepad, switch focus for one-at-a-time testing.

## Controls

| Action | Mouse and keyboard | XInput gamepad |
| --- | --- | --- |
| Move and look | WASD and mouse | Left and right sticks |
| Jump | Space | RB |
| Wand above ground, pickaxe in mine, sling while mounted | Hold left mouse | RT |
| Mount or leave sling, ride or call lift, take or use turnip | E | A |
| Drop turnip, or send loaded lift up without riding | Q | B |
| Build between gold posts for 4 stone | B | X |
| Descend at a mine lift when unlocked | B | X |
| Widen sentry arc for 10 stone | U near sling | Y |
| Help a rising lift | Hold F at surface winch | LB |
| Map | Tab | Start |
| Open/close shared research anywhere | T | D-pad up or Back opens, B or Back closes |
| Select and buy research | Click a node, then click BUY (U buys selection) | D-pad or left stick, LB/RB change columns, A or Y buys |
| Toggle all sound for this window | M | Options, then X |
| Toggle music, keeping effects and ambience | K | Options, then LB |

On the title screen, **A** hosts or plays solo, **X** joins, **Y** rolls a seed and **Back** opens quit confirmation. Use D-pad left/right to choose a digit, up to append it and **B** to erase.

Press **D-pad down** during play for controls and options. **A** resumes, **B** returns to the title and **Y** starts a new seed for the host. After a win or loss, the host can also press **A** to replay the same seed. **B** closes the map or research board.

Press **P** to assign the first free controller or release the current one. After releasing with **P**, press it again to enable the controller. A click or WASD switches back to mouse and keyboard. If the controller disconnects, reconnect and press **A** to resume. The night continues while controls are suspended.

**N** starts a fresh seed for both players. Only the host can restart. **Esc** frees the mouse. Click to return or press Esc again to leave. Time keeps running.

## First run

1. The defender starts with enough stone for one barricade. Guard the exposed approach. Climbers use the high root to bypass the outer barrier. A stump breaks wicker quickly. Save space for an inner fallback.
2. The miner heads south to the blue lift. Dig the shallow purple strip and walk back to the docked lift to deposit your bag of 12. Send it up with **Q / B** to fund early defenses, then call it back with **E / A**. Follow the north tunnel through the rich seam and back toward the turnip. Cut the blue wall from the chamber side to shorten later trips.
3. Point the sling down a lane before dismounting. The mint lines show what it covers. Widening the arc from 38 to 114 degrees helps it watch both paths. Manual shots hit harder and fire faster.
4. Carry the turnip up alone in 15 seconds or call for a short crank at the winch east of the lift. Use it at the bucket for a 26-second ward. Drop it if a climber gets through. There is only one turnip.

## Mining routes

Use **E / A** to call the lift, ride from the surface to B1, or return directly to the clearing. Use **B / X** underground to ride down one floor. Hold **left click / RT** on a seam. Each mark below the crosshair is one swing with your current pick. The number beside the gem is its Witchstone yield. Return to the docked lift to deposit your bag automatically. You can keep mining and stack multiple bags. Ride up with **E / A** or send the batch up with **Q / B** while staying underground. If holding the turnip, the first press drops it. The team gets all the Witchstone when the lift reaches the surface.

One load is 12 Witchstone. Pull stays at 100% through 18 stone, then decreases to 80% at 24 and about 57% at 36. Extra weight slows ascent only. The last gem stays intact even if it takes your bag over capacity.

| Floor | Route and deposits | Access |
| --- | --- | --- |
| B1 Shale Hollow | Amethyst along the near wall, citrine on the longer route and a blue shortcut cut from the turnip side | Available at the start |
| B2 Jade Galleries | Follow the side tunnels through jade to aquamarine. Cut through serpentinite to connect the outer pockets. | Buy Tempered Pick for 8 |
| B3 Ember Basin | Follow the ruby rim or tunnel through basalt toward the central sunstone deposits worth 9 each. | Mine a B2 gem and buy Deep Bore after Vein Sense and Counterweight |

Vein Sense shows gem colors and values on the current floor's map. Deep Bore and Moonsteel Pick each add one point of pick power below B1. A fresh ruby takes 7 or 8 swings with Deep Bore and 5 or 6 with both upgrades. The lift takes longer to return from deeper floors, so watch the wave timer before committing to a trip.

## Research

Press **T** (D-pad up or Back on gamepad) anywhere to open the shared research board. Move the pointer over a node and click its **BUY** button to purchase; clicking elsewhere on a node selects it. Press T/Back again to return to gameplay; Tab/Start toggles the map during play. Use the D-pad or left stick to select an upgrade, LB/RB to change columns, A or Y to buy and B to close. Research spends shared Witchstone and is replicated to both players. Six combined upgrades each require two earlier discoveries. The old U/Y sling-arc purchase remains available at the sling outside the research screen.

[Playtest results and verification](TESTS.md) include the two paired runs and the outstanding checks.

## Art and sound

Eight original instrumental pieces follow the night. The title waltz gives way to a plucked preparation theme. Each knock has its own score, and the first only subsides when the lane is clear after 2:33. The first stump brings in the finale. Moonrise and defeat each play once, leaving the night ambience behind.

Ride the lift to crossfade from the clearing into the crystal mine. Each player hears their own surroundings. The surface music keeps its place underground, and team warnings still carry through the rock. Opening the map lowers the score. Listen for two knocks before a wave, cracking wicker, the turnip ward fading, and a warning when the bucket reaches one-third health.

The clearing and mine use a library of articulated Blender mesh parts. Mesh pivots, vertex pigments and light tags feed both renderers. The camera, character poses, attack curves, lift, winch, sling, moonrise, particles and sound cues run in the shared C# view. The menu shows a live scene with both witches. The map shows your location, partner and seed.

See [Art/README.md](Art/README.md) for source and rebuild notes. The [credits](Play/CREDITS.txt) list the music, effects, adaptations and licenses. Keep those credits, the [Alegreya font license](Play/ALEGREYA-LICENSE.txt) and [raylib license](Play/RAYLIB-LICENSE.txt) with the player.
