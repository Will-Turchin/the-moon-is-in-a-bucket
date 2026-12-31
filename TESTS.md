# Demo verification

**Unity 6000.7.0f1** — The runtime and build scripts passed compilation against the installed Unity and .NET Standard 2.1 assemblies. The Editor stopped before import with “No valid Unity Editor license found” and exit code 198 on the latest build attempt. Unity scene import, shader compilation, sound, Play Mode and the native Unity build remain unverified.

**Windows standalone** — The player passed a graphical smoke test. Separate host and guest processes ran scripted controls through the same C# game session, collision rules, networking and view code as Unity. The test advances one acknowledged 1/60-second tick at a time over real loopback TCP, faster than wall time. Each process renders sampled frames in a hidden raylib window. The test compares a rolling checksum of all serialized snapshots on each side.

| Seed | Turnip chamber | First outer gate / high root | Loaded ascent | Outcome | Matching trace |
| --- | --- | --- | --- | --- | --- |
| 205 | East, 4 across and 9 in | East / west | 3.52 s with winch | Win, 109 kills, 100% health | 04E65C8C |
| 206 | West, 6 across and 7 in | West / east | 21.99 s without winch | Win, 109 kills, 100% health | 23EC95C9 |
| 206 | Both idle | No gate / east | — | Loss at 89 s | 3111C8AA |

Chambers are given in blocks from the lift. Lift times exclude walking. Both wins covered 19,505 ticks through the moon rise. The host climbs down to shoot each Songbird.

- The guest tried to walk through stone, mined a bag of gems, banked it, dug to the turnip, dropped it and carried it back through the tunnel. A second dig supplied another bag and the guest built an inner barricade.
- The host built the first gate, widened the arc, left the sling firing unattended during probes and resumed manual fire. For seed 205 the host walked to the winch during the second knock. For 206 the host stayed at the sling. On both seeds the guest used the ward and landed wand hits before mounting the second sling. Both slings were staffed during the final attack. Separate checks exercise the summoner, repeat dives, ward immunity, swapped sling ownership and co-op health scaling on join and disconnect.
- A separate controlled defender with one gate and one aimed shot every 47 ticks kept 100% health through knock one and lost in knock two on both seeds. Focused tests passed for climber bypass, runner delay, stump breach, the inner fallback, ward expiry, arc coverage and preventing shots through the mine ceiling.
- Seeds 0–9,999 passed mine layout and approach checks. Host-only loss, replay, late join, new seed propagation, paired restart, disconnect and synthetic gamepad input passed.

- Across 100 seeds, the mining checks cover blocks filling every floor, gem counts, how few gems show at the start, reachability, research locks, floor-specific collision, pick speed, underground banking and the return to the surface. A separate session test replicates a partially mined B3 seam and Deep Bore to the guest. Tests use port 27962 to avoid taking the live game port.

**Still to playtest** — The bots follow scripts, use precise aim and spend some time waiting for the planned handoff. They establish that both strategies work. They cannot tell us whether people choose them naturally or spend about 80% of a run independently. Physical gamepad use, simultaneous human controls and real-time network feel remain untested.

## Linux checks

- The whole suite passed on Linux in a container (`PackageLinux.cmd check`), drawn in software. All three paired traces above are identical on Linux and Windows.
- Both systems grew the same rocks, waves and pads, bit for bit, on seeds 0 to 29,999. Before spirits arriving at the same instant were given a fixed order, seed 2842 differed.
- The packed copy ran as a new user on a plain Ubuntu 22.04 container without .NET. The title, menu keys, opening film and trailer frame pipe worked. A missing asset and a missing display each left a crash log.
- Not tested on Linux: a real graphics card, a Wayland desktop, a physical controller, sound by ear, and a live game between a Windows and a Linux computer.

## Network checks

- [Tests/LinkChecks.cs](Tests/LinkChecks.cs) runs with Checks.cs, or alone with `Play\Pair.exe link`. It covers a different version, a different build of the same version, nonsense and silent callers, a third witch, leaving, rejoining, a host that goes silent, and refused, unknown, malformed and unanswered addresses. No frame waits for the network.
- A reader that stops reading never holds up the sender, and gets the newest snapshot once it resumes.
- A delayed in-memory transport compares the guest's screen with and without smoothing at up to 200 ms round trip. Her own steps show in the same frame, steady running stays even, and both sides agree once everyone stops. At 160 ms, 12 of 12 shots aimed at a songbird land, against none without smoothing.
- Two copies of the Windows player on one PC joined through its LAN address. Two separate PCs, a firewall prompt and a real internet connection have not been tested.
- The paired traces are the same before and after the network rewrite.

## House checks

- [Tests/HouseChecks.cs](Tests/HouseChecks.cs) runs as part of Checks.cs. On four seeds it floods every place a witch can stand: the shut door keeps her out, the open one leads to the loft and all but the hidden room, and every fixture and page comes within reach once the bookcase and trunk are open. There is a way back out from the loft and the hidden room.
- A scripted witch climbs the porch and stairs, jumps on the stairs, runs at the loft rail, and tries to shut the door on herself. While everyone is indoors, 15 seconds of casting at a nearby acorn changes nothing outside. The night resumes when she steps out, and never stops while a co-op partner is outside.
- A host and guest over loopback share the bookcase. Reading, turning pages, closing one with Esc, the telescope and starting a new night are covered too.
- The trace values above changed because snapshots now carry the state of the house. Ticks, kills, health and lift times did not.
- One-off checks, not part of Verify.cmd: all 12 pages were viewed on screen, and on seeds 0-399 a walk from the lift reaches the porch, both sides of the house, the pond, stone circle, lookout, gates and lanes. The west arch was moved off the front of the house. Twelve seeds have a sliver of about 0.5 square metres behind the stone circle that nobody can walk into.
- The house was viewed from 22 fixed positions on seed 205 in the Windows player. It has not been played by hand or run in a Unity Editor, and its sounds have not been judged by ear.

## Light and fire checks

- The hearth was viewed burning, banked, down to coals and catching again, along with its shadows, the candles, the chimney smoke and the open door at night, from 14 fixed positions on seed 205 in the Windows player. The clearing and all three mine floors were compared side by side with the previous lighting.
- The hearth view, the heaviest in the house, takes about 3.2 ms per frame at 1280 x 800 on a Radeon RX 6900 XT, shadows included. Slower graphics hardware has not been measured.
- The Lantern, Firefly, Lunar and Umbra shaders compile as HLSL with fxc against a stub of UnityCG.cginc, and the Unity scripts compile. The shadow atlas has not been run in a Unity Editor.

## Toadstool checks

- Checks.cs covers the hop and its average pace, rooting at wicker from every timing offset, the 1.6-second fuse, single bursts on a gate and the bucket, ward and research effects, hopping on through a fallen gate, and pops that hurt and chain through neighbours.
- The paired bots shoot every toadstool before it bursts, so bursts are covered only by the focused checks. The pressure on a human player has not been judged.

## Acorn Witch checks

- Checks.cs samples a whole summoning count: the acorn appears as she starts her strike, and she rears up again without a jump, and the pose holds while her acorns are at their limit.
- Her idle, walk, summons, recoil, victory dance and trailer shots were viewed on seed 205 in the Windows player, and she was viewed standing in both lanes. She has not been run in a Unity Editor.
- Shots now aim at the middle of her taller body. That changed the paired trace values above. Ticks, kills, health and lift times did not change.

## Core loop prototype

- Checks.cs covers aimed reloads with Quick Release and Winch Alarm, the Broad Arc fork, a bird dodging the sling, and the solo raids. A lone defender who never leaves the sling loses on seeds 205 and 206.
- Simulated solo nights with a 0.35 s reaction time, 100 for each figure, at 70% and 90% aim: never leaving the sling won 0% and 0%, climbing down for birds without upgrades 4% and 61%, one trip after the first load 43% and 88%, three trips 50% and 83%. Before the change, on the older short lanes, never leaving the sling won 29.5% and 98.5% of 200.
- These bots compare plans. No person has played the new balance.

## Lift checks

- Solo rises keep their 5 and 15 second timings. Co-op rises take 9 and 22 seconds unattended, and 3.5 with the winch in either mode.
- Quick Bank checks cover its reach for depositing, calling and sending, both witches sharing a pile, a bag that just misses the lift, piles on separate floors, a lift passing through, Homing Lift, disconnecting and both endings. Forty random two-witch nights confirm that no stone appears or vanishes, and that nothing piles up without the upgrade. A session test replicates the piles to the guest.
- The Quick Bank pile and prompts were viewed on all three floors in the Windows player, not in a Unity Editor. Nobody has played with the upgrade by hand.
- Homing Lift returns to B1, B2 and B3 after a send. It waits for a witch or turnip on the deck, gives way to a manual call, and does nothing solo or before purchase.

## Moon checks

- On seeds 205 and 206 the moon stays inside the staves and the wave field stays bounded through calm, an undefended loss and a replay. It leans toward the next lane before the knock, brightens for a swarm, calms under a ward, and leaves the bucket on both endings. Two independent copies fed the same night agree.
- The Lunar, Lantern and Firefly shaders compile as HLSL with fxc against a stub of UnityCG.cginc. They have not been run in a Unity Editor.

## Research tree checks

- Run the player with `--research` to write shot100.png to shot108.png into its working directory. They cover a poor start, partial and complete trees, solo and co-op, and the buy, preview, locked and too-expensive states. All were reviewed at 1280 x 800 in the Windows player. The tree has not been run in a Unity Editor.
- Checks.cs covers every cost and prerequisite, card positions, route totals, pointing, clicking, the panel button, arrow keys and gamepad movement.

## Settings checks

- Tests/SettingsChecks.cs drives the screen through the game session with mouse, keyboard and gamepad input, from the title and from pause. It covers sliders, dragging, held arrows, rebinding, key swaps, refused keys, reset, and closing back to where it opened.
- It also saves and reloads the file, ignores damaged lines and reports a file it cannot write.
- Run the player with `--settings` to write shot300.png to shot309.png into its working directory.

## Opening and ending checks

- The opening lasts 9.2 seconds and the ending 9.4. The night stays at zero during the opening. Host and guest both see a new night's opening, either can skip it, and a late guest goes straight to the game. A click left over from the fight does not skip the ending.
- Frames of both were reviewed on seeds 205, 7777 and 31337 in the Windows player. They have not been run in a Unity Editor, and the sound has not been judged by ear.

## Clearing and cavern checks

- On seeds 0-399 a walk from the lift reaches the winch, sling, gate posts, both lanes, the pond, the stone circle and the lookout, and no solid prop closes off a pocket of the clearing. This check was a one-off and is not part of Verify.cmd.
- The larger clearing leaves all three paired traces unchanged.
- At 1280 x 800 on a Radeon RX 6900 XT, views took 0.5 to 1.4 ms per frame, and loading a new seed took about 0.65 seconds. Slower graphics hardware has not been measured.
- Views of all three mine floors and the clearing were examined on seeds 205 and 7777 in the Windows player. Nothing has been run in a Unity Editor.
- A one-off sweep on seeds 205, 7777 and 31337 cleared the screen to magenta and looked around from every open mine square, down the lift ride and into the shaft from each floor with the lift parked elsewhere. None of about 6,860 views showed undrawn background. It is not part of Verify.cmd.
- On the same seeds, sampled planting heights stay within 0.6 m of the drawn ground out to 100 m.

## Lane checks

- Checks.cs looks from every 2 m of the clearing, at the top of a jump, and from the loft, on seeds 0-59. The ridge alone has to hide the tallest spirit at its lair and for its first 5 m, with half a metre to spare. Trees are ignored.
- It also plays six co-op nights and requires every spirit to start at its lair and reach the clearing on schedule, within 0.1 seconds, or one hop for toadstools. A night saved before the lanes grew resumes with nobody lost or repeated.
- Run the player with `--lanes` to write shot400.png to shot448.png into its working directory. They look for the lairs from the clearing and then follow the east lane back to one. A selection was reviewed on seed 205 in the Windows player. The new lanes have not been run in a Unity Editor.

## Menu and lobby checks

- Run the player with `--menu` to write shot300.png to shot310.png into its working directory. They cover every title page, both sides of the lobby and the join and leave notices. Set `MOON_TEST_PORT` to choose its port. All were reviewed at 1280 x 800 in the Windows player. The menu has not been run in a Unity Editor.
- Checks.cs drives the menu by key, mouse and synthetic gamepad: seed entry, a solo night that opens no port, joining, leaving and closing a lobby, starting together, and leaving and rejoining a running night.

## Upgrade part checks

- All 19 parts stay hidden until researched, wait while the board is open, then snap in and settle at full size. This was a one-off check of the fitting animation and is not part of Verify.cmd.
- The pickaxe, wand, sling, gates, lift, winch, turnip and satchel were viewed with no upgrades, several partial sets and all upgrades on seed 205. The paired traces are unchanged.

## Art and animation checks

- The exported stream contains 163 meshes and 156,492 triangles. The generator rejects invalid meshes and zero-area triangles. The desktop copies match the Unity resources byte for byte.
- An earlier Blender QA pass, made before the clearing and cavern overhaul and not repeated on the new meshes, reported at 1 mm close parallel surfaces in Luna, Crag, Briar, Root, Lodge, Face and Stump. At 0.05 mm no overlapping coplanar pairs remained. Scree has intentionally disconnected pebbles. The source uses n-gons and some coincident leaf bases. No inward shells, missing UVs or missing material slots remained. The checks do not guarantee absence of flicker at all camera positions.
- The Windows audio smoke run initialized WASAPI and loaded ten stereo streams and 34 mono effects, before the nine house sounds were added. Those 44 Ogg files decoded to finite, non-silent samples. Shared score tests check overlap during transitions, mine depth, return to the same surface stream, warning and field note levels, music mute, surviving pests, the first stump, late entry, replay and one-shot endings.
- The Windows review run compiled both OpenGL shaders. The script samples three action curves at 301 times each and checks joint axes and the winch orbit at 361 angles.
- [Moonrise](Art/Moonrise.mp4) contains 600 frames at 30 fps with AAC sound. The reel uses staged encounters and scripted camera moves. Its offline sound mix uses the gameplay cue log. Sampled frames were examined across wind-up, strike, recovery, lift travel, enemy attacks, sling fire and the finale. The animation checks cover representative poses. Physical controller play and exhaustive collision checks remain open.

## Guided night checks

- [Tests/GuideChecks.cs](Tests/GuideChecks.cs) plays the whole guided night from the title through the normal input path, once with keyboard and mouse and once with a synthetic XInput pad. It idles on steps to confirm nothing attacks, ignores a wave for a minute without losing, leaves the sling facing the wrong way, replays, skips every step and skips the lesson. It is part of Verify.cmd.
- `Pair.exe guide key` and `Pair.exe guide pad` run the same script with the Windows renderer and save a screenshot of each step. No physical controller was used.

## Mine balance

The mines were filled with stone and compared with the open tunnels they replaced, using WaveLab on the same seeds.

| Measure | Open tunnels | Solid stone |
| --- | --- | --- |
| Gem value on B1 / B2 / B3 | 53 / 70 / 111 | 53 / 70 / 110 |
| Solo stone after 60 / 120 / 300 s, no upgrades | 27 / 50 / 53 | 30 / 51 / 53 |
| Solo stone after 60 / 120 / 300 s, all upgrades | 44 / 78 / 191 | 40 / 79 / 191 |
| Turnip dug out and carried to the lift, no upgrades | 36 s | 33 s |

- Fights and Deep Store refunds are identical in every wave, crew and upgrade tested.
- Income over 10 kits, three crews and four times averages 1.00 of the old value. Single cases range from 17% below to 35% above. Vein Sense used to be worth nothing in the mine. Bought early it now adds up to 28% at two minutes.
- In a one-off check after solo raids were added, a simulated miner spent income on three upgrade orders and each wave was fought with whatever had been bought by then. Of 336 combinations of order, crew, accuracy and wave, 334 cost the bucket within 3 points of the damage taken with the old mine. The two others are the last wave at 30% accuracy after buying defences first, 12 points worse alone and 19 worse in a pair.
- Run the player with `--mine` to write shot500.png to shot526.png into its working directory. They cover all three floors untouched, partly dug and on the map. They were reviewed on seed 205 in the Windows player. No person has played the new mines yet.

## Reproduce

Close any game sessions and run [Verify.cmd](Verify.cmd) on Windows x64 with Unity 6000.7.0f1 installed. If necessary set UNITY_DATA to the Editor's Data directory. The command recompiles the desktop player and checks, runs the smoke test, and prints both sides of each trace. [Tests/Pair.cs](Tests/Pair.cs) contains the paired scripts and [Tests/Checks.cs](Tests/Checks.cs) contains the isolated tests. The verification command does not launch the Unity Editor.

## Clipping checks

- [Tests/ClipChecks.cs](Tests/ClipChecks.cs) runs as part of Verify.cmd. `Play\Pair.exe clip` runs it alone in about 20 seconds, and `Play\Pair.exe clip foot` runs only the cases whose method name contains "foot".
- Every case moves witches through the real `Night.Tick` and fails if one ends any tick inside something solid. The stair cases walk, lean and jump on, off, under and against the banisters. The lift cases walk and jump on as it leaves, docks, is sent, is called away by a partner or goes home by itself. Others cover closing doors, thin furniture, spawn points, a partner who drops out and rejoins, and 60 long random nights.
- A witch loaded inside something, for example from an older save, is set down beside it when she tries to walk. `Night.freed` counts this, and every case that plays normally fails if it happens, so the rescue cannot hide a new bug.
- Against the code before these fixes, 18 of the 22 cases fail.
- When you add something solid, or something that moves or closes, add a case for it. Inside the house nothing solid may be thinner than 0.135 m, the spacing at which a witch's sides are checked.

## Save checks

- [Tests/SaveChecks.cs](Tests/SaveChecks.cs) runs as part of Checks.cs in a temporary folder. It fills every field of a night by reflection and fails if one does not survive saving, so a field added to Night later cannot be forgotten. A night saved at 75 seconds and continued for 60 more matches the uninterrupted one exactly.
- Flipped bytes, truncated and oversized files, impossible values, newer versions and an unwritable folder are all refused without an exception. Backups, merging between two windows, best nights, autosave, continuing after a restart and a partner rejoining are covered too.
- Run the player with `--saves` to write shot300.png to shot304.png into its working directory. They show the title without a save, with one, with best nights and with a damaged file, and a new best outcome.
- In the Windows player, a saved night was continued with C from the title, autosaved, and saved again when the window closed. Saving has not been run in a Unity Editor.

## WaveLab checks

- `WaveLab.cmd --test` plays 48 whole nights per crew through the fast simulator and through an unmodified night, and compares damage and time. It also checks that the seven waves hold every spawn, that gates with Warded Wicker regain as much health either way, that skipped upgrade sets play out identically, and that shots land at the requested accuracy.
- Checks.cs confirms that Deep Store pays 3 stone when a burst or a stump breaks a gate, once per break, and again only after the gate is rebuilt.
- The simulated witches have not been compared with recordings of real players.
