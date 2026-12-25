# Demo verification

**Unity 6000.7.0f1** — The runtime and build scripts passed compilation against the installed Unity and .NET Standard 2.1 assemblies. The Editor stopped before import with “No valid Unity Editor license found” and exit code 198 on the latest build attempt. Unity scene import, shader compilation, sound, Play Mode and the native Unity build remain unverified.

**Windows standalone** — The player passed a graphical smoke test. Separate host and guest processes ran scripted controls through the same C# game session, collision rules, networking and view code as Unity. The test advances one acknowledged 1/60-second tick at a time over real loopback TCP, faster than wall time. Each process renders sampled frames in a hidden raylib window. The test compares a rolling checksum of all serialized snapshots on each side.

| Seed | Guest route | First outer gate / high root | Loaded ascent | Outcome | Matching trace |
| --- | --- | --- | --- | --- | --- |
| 205 | East, 88 m to 16 m | East / west | 3.52 s with winch | Win, 111 kills | 7D40558C |
| 206 | West, 80 m to 24 m | West / east | 15.01 s solo | Win, 110 kills | 4B627CBC |
| 206 | Both idle | No gate / east | — | Loss at 84 s | 36E2A44B |

Distances are grid centreline lengths before and after digging. Lift times exclude walking. Each win covered 19,505 ticks through the moon rise. Both sides finished with 100% bucket health under scripted aim.

- The guest mined the strip, banked stone, took the long route, dropped the turnip, tried to walk through sealed rock, dug the shortcut and walked through. A second trip supplied rich ore and the guest built an inner barricade.
- The host built the first gate, widened the arc, left the sling firing unattended during probes and resumed manual fire. For seed 205 the host walked to the winch during the second knock. For 206 the host stayed at the sling. On both seeds the guest used the ward and landed wand hits before mounting the second sling. Both slings were staffed during the final attack. Separate checks exercise the summoner, repeat dives, ward immunity, swapped sling ownership and co-op health scaling on join and disconnect.
- A separate controlled defender with one gate and one aimed shot every 47 ticks kept 100% health through knock one and lost in knock two on both seeds. Focused tests passed for climber bypass, runner delay, stump breach, the inner fallback, ward expiry, arc coverage and preventing shots through the mine ceiling.
- Seeds 0–9,999 passed mine reachability, shortcut savings and approach checks. Host-only loss, replay, late join, new seed propagation, paired restart, disconnect and synthetic gamepad input passed.

- Across 100 seeds, the mining checks cover deep deposit reachability, research locks, floor-specific collision, pick speed, underground banking and the return to the surface. A separate session test replicates a partially mined B3 seam and Deep Bore to the guest. Tests use port 27962 to avoid taking the live game port.

**Still to playtest** — The bots follow scripts, use precise aim and spend some time waiting for the planned handoff. They establish that both strategies work. They cannot tell us whether people choose them naturally or spend about 80% of a run independently. Physical gamepad use, simultaneous human controls and real-time network feel remain untested.

## Art and animation checks

- Reopened the saved Blender 5.3.1 library and inspected each mesh separately. The exported stream contains 62 meshes and 49,196 triangles. The generator rejects invalid meshes and zero-area triangles. The desktop copies match the Unity resources byte for byte.
- Blender QA at 1 mm reported close parallel surfaces in Luna, Crag, Briar, Root, Lodge, Face and Stump. At 0.05 mm no overlapping coplanar pairs remained. Scree has intentionally disconnected pebbles. The source uses n-gons and some coincident leaf bases. No inward shells, missing UVs or missing material slots remained. The checks do not guarantee absence of flicker at all camera positions.
- The Windows audio smoke run initialized WASAPI and loaded ten stereo streams and 34 mono effects. All 44 Ogg files decoded to finite, non-silent samples. Shared score tests check overlap during transitions, mine depth, return to the same surface stream, warning and field note levels, music mute, surviving pests, the first stump, late entry, replay and one-shot endings.
- The Windows review run compiled both OpenGL shaders. The script samples three action curves at 301 times each and checks joint axes and the winch orbit at 361 angles.
- [Moonrise](Art/Moonrise.mp4) contains 600 frames at 30 fps with AAC sound. The reel uses staged encounters and scripted camera moves. Its offline sound mix uses the gameplay cue log. Sampled frames were examined across wind-up, strike, recovery, lift travel, enemy attacks, sling fire and the finale. The animation checks cover representative poses. Physical controller play and exhaustive collision checks remain open.

## Reproduce

Close any game sessions and run [Verify.cmd](Verify.cmd) on Windows x64 with Unity 6000.7.0f1 installed. If necessary set UNITY_DATA to the Editor's Data directory. The command recompiles the desktop player and checks, runs the smoke test, and prints both sides of each trace. [Tests/Pair.cs](Tests/Pair.cs) contains the paired scripts and [Tests/Checks.cs](Tests/Checks.cs) contains the isolated tests. The verification command does not launch the Unity Editor.
