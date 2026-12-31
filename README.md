# THE MOON IS IN A BUCKET

[Watch the 20-second in-engine reel](Art/Moonrise.mp4) | [Windows download](MoonBucket-Windows.zip) | [Linux download](MoonBucket-Linux.tar.gz) | [Blender library](Art/Underbough.blend)

You stole the moon. The forest is coming to set it free. Keep the bucket intact for 5 minutes 20 seconds and banish the remaining forest spirits to bind the moon to your spell.

## Alone

The two spirits below also visit solo nights, one at a time. The first Songbird comes at 0:38 and the first Acorn Witch at 1:36.

## Two witches

When a second player joins, a second sling appears across from the first. Either witch can use either sling. Leave each aimed down a different lane for automatic fire. Research benefits both. Acorns, toadstools and stumps have more health in co-op. If your partner disconnects, surviving ground enemies keep their health percentage and the co-op reinforcements disappear.

- **Acorn Witch** is a tall, thin thing on five root stilts, nearly twice the height of an acorn, with a drilling snout and a lit nut dangling from her crooked hat. She stops beyond the outer gate. Watch for the nut to flare: she rears up, drives her snout into the ground and calls up a marching acorn every 3.6 seconds until defeated.
- **Songbird** circles above the clearing and dives through the moon every five seconds. One wand hit brings it down. It is too quick for a sling, aimed or automatic, so climb down to deal with it. Watch the dive warning and aim across its path. Each dive that lands costs the bucket 2% of its health.

## Know your spirits

Spirits set out from hollows behind the ridge north of the clearing. Past the arches each lane bends away through the trees and over the top, so you see them only once they are on their way. Counts and warnings start when they reach the clearing.

- **Acorn** marches in and gnaws. It wears down wicker, then the bucket, for as long as it lives.
- **Toadstool** bounds along in great hops, glowing lime. It never gnaws. When wicker or the bucket stops it, it roots, swells for 1.6 seconds and bursts, taking a third of a gate or 7% of the bucket in one blow. Shoot it first and it pops over its own side instead, hurting every ground spirit within 2.8 metres. Wait until it is in a crowd. A ward swallows a burst on the bucket. On one lane it leaps the outer gate along the high root.
- **Stump** is slow, tough and breaks wicker quickly.

## Start a game

- **Windows x64** — Run [Play/MoonBucket.exe](Play/MoonBucket.exe) with [raylib.dll](Play/raylib.dll) and the complete [Data folder](Play/Data) beside it. You can also unzip the Windows download and launch the executable inside. Choose **Learn to play** for the guided night, **Single Player** to start, or **Settings** to change the controls and display. Press M to toggle sound for the current window. The standalone player runs the Unity project's shared C# game and view code through raylib.
- **Linux x64** — Extract [MoonBucket-Linux.tar.gz](MoonBucket-Linux.tar.gz) and run `MoonBucket/MoonBucket`. It needs OpenGL 3.3, glibc 2.29 or later and X11, or XWayland on a Wayland desktop. There is nothing else to install.
- **Unity** — Open [MoonBucket](MoonBucket) in a licensed Unity 6000.7.0f1 Editor. Open [Clearing.unity](MoonBucket/Assets/Clearing.unity) and press Play. The scene starts empty and [MoonGame.cs](MoonBucket/Assets/MoonGame.cs) creates the game at runtime. Use **Moon → Build Windows** for the Unity player. Editor startup was blocked here by a missing license.
- **Menu** — Use the mouse, the arrow keys or W/S with **Enter**, or a gamepad's D-pad and **A**. **Esc** or **B** goes back.
- **Seed** — On the Single Player page or as host in the lobby, type digits to replace the seed, press **Backspace** to erase or **N** to roll one. Try **205** or **206**. Selecting the seed row lets the arrows or D-pad change one digit at a time.
- **Host** — Choose **Multiplayer**, then **Host a game**. The lobby shows the seed, the address to share and who is there. Press **Start the night** when your partner has joined, or start alone and let them join later. A notice appears whenever a partner joins or leaves.
- **Join** — Choose **Multiplayer**, then **Join a game**, type the host's address and choose **Join**. Ctrl+V pastes. Add `:port` only if the host uses a port other than 27961.
- **Two windows on one PC** — Leave the address empty. In co-op, each window keeps its assigned controller in the background. For keyboard plus controller, host with the keyboard, join with the controller in the second window, then click back into the host.

Both players need the same version. Windows and Linux players can join each other. The host's PC may ask to allow the game through Windows Firewall the first time. Allow it, or nobody else can connect. Playing over the internet needs TCP port 27961 forwarded to the host's PC, or a shared VPN. The connection is not encrypted.

The host runs the night. The guest's own movement is predicted and everything else is smoothed, so walking and aiming stay steady on a slow line. The guest's shots, building and lift calls still take one round trip to show. The network code sits behind two small interfaces in [Wire.cs](MoonBucket/Assets/Game/Wire.cs), so another transport can be added beside TCP.

## Package the Windows download

Run `Package.cmd` from the repository root. It rebuilds the player, stops if a file is missing, empty or out of date, runs the packed copy, then replaces [MoonBucket-Windows.zip](MoonBucket-Windows.zip). A failure leaves the old zip in place.

- **Version** - Change it in [Tools/Launcher.cs](Tools/Launcher.cs) and `bundleVersion` in the Unity project settings. Packaging stops if they differ.
- **Icon** - After changing [assets/icon.svg](assets/icon.svg), run `powershell -ExecutionPolicy Bypass -File Tools\MakeIcon.ps1`, then `Package.cmd`. It needs Microsoft Edge and writes the player icon and the Unity project icon.
- **Crash log** - The player saves crashes to `%LOCALAPPDATA%\MoonBucket\crash.log` and shows the player where.
- **Signing** - The executable is not signed, so Windows SmartScreen may warn people who download it.

## Package the Linux download

On Windows, start Docker Desktop and run `PackageLinux.cmd`. On Linux, run `./BuildLinux.sh` with the .NET 10 SDK installed, plus `xvfb` if there is no display. Either one builds the player, stops if an asset is missing, runs the packed copy, then replaces [MoonBucket-Linux.tar.gz](MoonBucket-Linux.tar.gz). Add `check` to run the test suite on Linux instead. In a container that takes several minutes, because everything is drawn without a graphics card.

- **Code** - It is the same C#, compiled for .NET 10 by [Tools/Linux/MoonBucket.csproj](Tools/Linux/MoonBucket.csproj) with `LINUX` defined. .NET is packed inside the executable. `libraylib.so` is from the official raylib 5.5 release.
- **Files** - Saves and settings live in `~/.config/MoonBucket`, the crash log in `~/.local/share/MoonBucket/crash.log`.
- **Crash log** - A fault inside raylib or the graphics driver ends the game without a crash log on Linux. Errors in the game itself, missing files and a window that cannot open are logged.

## Controls

| Action | Mouse and keyboard | XInput gamepad |
| --- | --- | --- |
| Move and look | WASD and mouse | Left and right sticks |
| Jump | Space | RB |
| Wand above ground, pickaxe in mine, sling while mounted | Hold left mouse | RT |
| Mount or leave sling, ride or call lift, take or use turnip, use or read things in the house | E | A |
| Drop turnip, or send loaded lift up without riding | Q | B |
| Build between gold posts for 4 stone | B | X |
| Descend at a mine lift when unlocked | B | X |
| Widen sentry arc for 10 stone | U near sling | Y |
| Help a rising lift | Hold F at surface winch | LB |
| Map | Tab | Start |
| Open/close shared research anywhere | T | D-pad up or Back opens, B or Back closes |
| Select and buy research | Click a gold price, or arrow keys then U or Enter | D-pad or left stick, LB/RB change columns, A or Y buys |
| Toggle all sound for this window | M | Options, then X |
| Toggle music, keeping effects and ambience | K | Options, then LB |
| Settings, from the title menu or while paused | Settings in the menu; O while paused | Start while paused |

In the menu, the D-pad or left stick moves, **A** selects, **B** goes back, **Y** rolls a seed where one is shown and **Back** opens quit confirmation. With the seed row selected, press **A**, then D-pad left/right to choose a digit and up/down to change it.

Press **D-pad down** during play for controls and options. **A** resumes, **B** returns to the title and **Y** starts a new seed for the host. After a win or loss, the host can also press **A** to replay the same seed. **B** closes the map or research board.

**Settings** has fullscreen, master, music and effects volume, mouse sensitivity, invert Y and every keyboard and mouse binding in the table above. Work it with the mouse, the arrow keys and Enter, or a gamepad. Choose an action and press its new key. If another action had that key, the two swap. Gamepad buttons are fixed. Invert Y applies to the right stick too. Settings are kept in `%APPDATA%\MoonBucket\settings.ini` (`~/.config/MoonBucket` on Linux) and shared by every window you open. Mutes last until you close the window.

Press **P** to assign the first free controller or release the current one. After releasing with **P**, press it again to enable the controller. A click or WASD switches back to mouse and keyboard. If the controller disconnects, reconnect and press **A** to resume. Losing the controller pauses you like **Esc** does.

**N** starts a fresh seed for both players. Only the host can restart. **Esc** frees the mouse. Click to return, or press Esc again to leave.

### Pausing

- **Alone**, the night freezes when you press Esc, lose your controller, or the window loses focus. It stays frozen until you click (or press **A**). A background controller does nothing until you return to the window.
- **With a partner**, the night never freezes. Pausing only suspends your own controls, and the pause panel says so. Your partner may be mid-fight, and with two windows on one PC one of them is always unfocused. A partner who joins while the host is paused sets the night running again. If they leave, a paused host's night freezes again.
- The map and research board do not pause.
- Leaving for the menu or closing the window during a night asks first: **Enter** (gamepad **A**) leaves, **Esc** (gamepad **B**) stays. The opening counts as part of the night. Finished nights and the title screen close at once.

## Measure a wave

Run `WaveLab.cmd --open` to simulate every wave across accuracies, crews and upgrades, and see expected damage and time. It also tests waves you write yourself. See [Tools/WaveLab](Tools/WaveLab/README.md).

## Opening and ending

Every night opens on the theft: both witches rope the moon out of the sky, plunge it into the bucket, and the whole forest wakes. If the forest wins, its creatures dance around the bucket while the moon floats home. Each runs under ten seconds in the live game world. The night clock waits for the opening.

Skip with **Space**, **E**, **click** or **Esc**, or **A** on a gamepad. In co-op, either witch can skip the opening for both. Each skips the ending alone. **N** starts a new seed straight from either one.

## Saves

Leave a night whenever you like. **Continue**, the top row of the title menu, resumes it alone, paused until you click. To bring a partner back, choose **Multiplayer**, then **Host saved night**. The host's game saves every ten seconds, when you return to the title and when you close the window. A new night replaces the saved one once it has lasted ten seconds, and a finished night clears it. A co-op night continues with one witch, and the other can join again.

The title also shows your best night alone and together. A win beats a loss, then bucket health and spirits banished decide. Between losses, the longest wins.

Saves live in `%APPDATA%\MoonBucket`, or `~/.config/MoonBucket` on Linux: `profile.sav` holds pages and best nights, `night.sav` the night in progress. Each keeps its previous copy as `.bak`. A damaged file is renamed to `.bad` and the copy is used instead. Files from a newer version are left untouched. Set `MOON_SAVE_DIR` to use another folder.
## Guided night

Choose **Learn to play** on the title menu. Eight steps cover moving, defending with the wand, aiming the sling, mining, banking, building, researching and one last mixed wave. The clock is stopped: spirits only come when a step calls them, and the next step waits until this one is done. The bucket cannot be lost.

**Backspace** or **D-pad right** skips one step. To skip the whole thing, press **Esc** then **N** (the New seed key), or **D-pad down** then **Y**, which starts a real night. At the end you can play a real night, go through it again or return to the title. The guided night is solo, always uses the same layout and leaves your seed alone.

## First run

1. The defender starts with enough stone for one barricade. Guard the exposed approach. Toadstools use the high root to bypass the outer barrier. A stump breaks wicker quickly. Save space for an inner fallback.
2. The miner heads south to the blue lift. Dig the shallow purple strip and walk back to the docked lift to deposit your bag of 12. Send it up with **Q / B** to fund early defenses, then call it back with **E / A**. Follow the north tunnel through the rich seam and back toward the turnip. Cut the blue wall from the chamber side to shorten later trips.
3. Point the sling down a lane before dismounting. The mint lines show what it covers. Widening the arc from 38 to 114 degrees helps it watch both paths. Manual shots hit harder and fire faster.
4. Carry the turnip up in 22 seconds unaided in co-op (15 solo), or call for a 3.5-second crank at the winch east of the lift. Use it at the bucket for a 26-second ward. Drop it if a toadstool gets through. There is only one turnip.

## Read the moon

The moon floats in the bucket and reacts to the night. It never changes the rules, but it is worth a glance.

| What you see | What it means |
| --- | --- |
| It drifts to one side and lights that lane | Spirits are on that side, or will knock there within seven seconds |
| Cream turns to ember, silver veins pulse, motes stream out | The forest is close. The brighter it burns, the nearer they are |
| Rings close in from the staves | A stump is walking |
| It leaps in the water | A songbird is diving |
| The water drops, and light leaks between the staves | The bucket is losing health |
| Mint light and glassy water | The turnip ward is active |
| Crescent growing to full | Time passed. A full moon means the binding is complete |

## Mining routes

Use **E / A** to call the lift, ride from the surface to B1, or return directly to the clearing. Use **B / X** underground to ride down one floor. Hold **left click / RT** on a seam. Each mark below the crosshair is one swing with your current pick. The number beside the gem is its Witchstone yield. Return to the docked lift to deposit your bag automatically. You can keep mining and stack multiple bags. Ride up with **E / A** or send the batch up with **Q / B** while staying underground. If holding the turnip, the first press drops it. The team gets all the Witchstone when the lift reaches the surface.

One load is 12 Witchstone. Pull stays at 100% through 18 stone, then decreases to 80% at 24 and about 57% at 36. Extra weight slows ascent only. The last gem stays intact even if it takes your bag over capacity.

**Quick Bank** (10, after Deep Satchel) lets you deposit, call the lift and send it from 10 m away on any mine floor, instead of 2.7 m to deposit and 3.65 m for the controls. If the lift is elsewhere, your stone waits in a pile beside the shaft and loads when the lift next docks on that floor. A lift passing through does not collect it. Riding still means walking up to the deck.

In co-op, an unattended lift climbs slowly: 9 seconds per floor empty and 22 with the turnip, against 5 and 15 solo. Holding the winch brings either down to 3.5, and a **Crank** marker shows the surface witch when it is needed. The co-op-only **Homing Lift** upgrade (10, after Counterweight) sends a raised lift back to the floor it left. It waits 2.5 seconds at the surface, and holds for a witch or turnip on the deck. Calling the lift elsewhere cancels the return.

| Floor | Route and deposits | Access |
| --- | --- | --- |
| B1 Shale Hollow | Amethyst along the near wall, citrine on the longer route and a blue shortcut cut from the turnip side | Available at the start |
| B2 Jade Galleries | Follow the side tunnels through jade to aquamarine. Cut through serpentinite to connect the outer pockets. | Buy Tempered Pick for 8 |
| B3 Ember Basin | Follow the ruby rim or tunnel through basalt toward the central sunstone deposits worth 9 each. | Mine a B2 gem and buy Deep Bore after Vein Sense and Counterweight |

Vein Sense shows gem colors and values on the current floor's map. Deep Bore and Moonsteel Pick each add one point of pick power below B1. A fresh ruby takes 7 or 8 swings with Deep Bore and 5 or 6 with both upgrades. The lift takes longer to return from deeper floors, so watch the wave timer before committing to a trip.

## The witches' house

The house west of the lift is open to walk into. Press **E / A** at the front door, then look at anything with a prompt and press **E / A** again. There is a hearth room, a kitchen, a workbench, a brewing corner and a loft with three beds. One room is hidden, and something on the shelves is not quite straight.

**The night waits while every witch is indoors.** The clock, the forest and the lift all hold still, so it is a safe place to look around. In co-op, one witch still outside keeps the night running. Nothing in the house changes your odds, and you cannot cast at the forest from inside.

The hearth burns for real. Bank it and the flames sink to coals that glow for a while, light it and they climb back. The fire throws the shadow of every chair, stair and witch across the room, and its smoke shows from the chimney outside.

Eleven things can be used: the door, fire, candles, brewing pot, music box, clock, orrery, telescope, trunk, a cat called Thimble and one more. Both witches see what either has lit, opened or wound. Looking through the telescope and reading are private to each player.

Twelve pages tell why the moon was stolen. Hold one up with **E / A** and press it again to put it back. Once you have found several, leaf through them with the **left and right arrows** or **D-pad**. A tin star lights in the loft for each page you have read. Pages stay found for good.

## Research

Press **T** (D-pad up or Back on gamepad) anywhere to open the shared research board. It is a tech tree that runs left to right. Lines join each upgrade to what it needs, and a **+** marks the six that need two. Every card shows its effect and price:

| Card | Meaning |
| --- | --- |
| Green with a tick | Owned |
| Gold price | You can buy it now |
| Pink price | Unlocked, but you need more Witchstone |
| Dark with a padlock | Something it needs is missing |

Point at a card to light the whole route to it. The panel on the right gives the exact change, what it needs, what it leads to, its cost and the total for everything still missing. Click a gold price to buy at once, or click a card to select it and use the panel's button. The arrow keys also move the selection, and **U** or **Enter** buys. On a gamepad use the D-pad or left stick, LB/RB to change columns, A or Y to buy and B to close. Press T/Back again to return to gameplay; Tab/Start toggles the map during play. Research spends shared Witchstone and is replicated to both players. The old U/Y sling-arc purchase remains available at the sling outside the research screen.

Warded Wicker works for as long as any ward is up, from the turnip or from Moonsteel Pick. Standing gates take 45% less damage and mend 5 health a second, up to full. A broken gate stays broken. It has little to do if the outer gates have already fallen when the ward goes up.

[Playtest results and verification](TESTS.md) include the two paired runs and the outstanding checks.

### What upgrades look like

Each upgrade adds a part to the item it improves, for both witches. Parts snap into place when the research board closes.

| Item | Parts |
| --- | --- |
| Wand | Deep Ward: turning ring of ward crystals and mint bolts. Warden's Vessel: silver horns, a small moon and larger bolts. These mark the ward research and do not change wand damage. |
| Pickaxe | Tempered Pick: wide steel blades with hot tips. Moonsteel Pick: pale crescent. Deep Bore: turning drill. Vein Sense: eyeglass showing the nearest seam's gem. |
| Sling | Broad Arc: toothed ring and long horns. Quick Release: springs and turning cogs. Slingwright's Bench: steel plates, sight and golden bolts. Winch Alarm: bells that ring while the lift moves. |
| Gates | Reinforced Wicker: iron straps and spikes. Rooted Posts: living roots. Warded Wicker: runes that flare under a ward, with motes climbing a gate while it mends. Deep Store: a coffer beside each post, which pays back 3 of the 4 stone each time that gate falls. |
| Lift and winch | Counterweight: hanging iron weights. Winch Gears: meshed cogs. Quick Bank: glowing deposit line and corner hoppers, and a pile of gems by the shaft while stone waits. Homing Lift: compass and guide lights. |
| Turnip and ward | Deep Ward: crystal girdle and a second ring of light. Warden's Vessel: silver cage and a third ring. |
| Bag | Deep Satchel: a leather satchel that fills with gems. |

## Trailer

The 80-second trailer runs live in the game's own engine, scored and cut to the beat. Run `TRAILER.cmd` to play it. **Space** pauses, **left and right arrows** jump between shots, **F** toggles the window and **Esc** leaves.

`TRAILER.cmd record` prints the 3840x2160, 60 fps master with sound to `trailer/trailer.mp4`, and `TRAILER.cmd draft` prints a small quick copy. Recording needs Python with `imageio-ffmpeg`. Every frame is a function of its number, so slow machines print the same film. See [Art/Trailer.md](Art/Trailer.md) for the direction and shot list.

## Art and sound

The [ten-track soundtrack](Art/Soundtrack/Album/MoonBucket-Soundtrack.mp3) runs 12:07. [Download the individual MP3s and playlist](Art/Soundtrack/Album/MoonBucket-Soundtrack.zip).

The title waltz gives way to a plucked preparation theme. *Ride to the Clearing* starts at 0:34 and subsides when the lane is clear after 2:33. The second knock begins at 2:58. The first Stump cues the last stand.

| First night | Second knock | Last stand |
| --- | --- | --- |
| Even seed, try 206 | Two Against the Tide | Hold the Moon |
| Odd seed, try 205 | All the Forest | The Door That Walks |

Replay the same seed during a session to hear the other pair. The host and guest share the same selection. *The Long Way Home* celebrates victory or the forest freeing the moon. After the forest's short film, *Where the Light Fell* plays over the witches' defeat.

Ride the lift to crossfade from the clearing into the crystal mine. Each player hears their own surroundings. The surface music keeps its place underground, and team warnings still carry through the rock. Opening the map lowers the score. Listen for two knocks before a wave, cracking wicker, the turnip ward fading, and a warning when the bucket reaches one-third health.

The clearing opens onto the forest: root arches over the lanes, a wooded ridge to the north, a spring-fed pond to the west, a stone circle to the east, and a lookout behind the lift over a lake and its lamplit cottages. Each mine floor is one large cavern with its own light, water or lava, and crystals beyond the paths.

The clearing and mine use a library of articulated Blender mesh parts. Mesh pivots, vertex pigments and light tags feed both renderers. The camera, character poses, attack curves, lift, winch, sling, moonrise, particles and sound cues run in the shared C# view. The menu shows a live scene with both witches. The map shows your location, partner and seed.

See [Art/README.md](Art/README.md) for source and rebuild notes. The [credits](Play/CREDITS.txt) list the music, effects, adaptations and licenses. Keep those credits, the [Alegreya font license](Play/ALEGREYA-LICENSE.txt) and [raylib license](Play/RAYLIB-LICENSE.txt) with the player.
