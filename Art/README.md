# Art source

Open [Underbough.blend](Underbough.blend) in Blender 5.3.1 for the editable asset library. Each separate object has a local origin for placement or articulation. The grid is an inspection layout. One Blender unit is one metre. Vertex colors are in Pigment and the per-face Light attribute marks emission. The procedural grain uses object-space position. UV islands are available for further editing.

## Rebuild

Run these commands from the repository root. The checked-in art and audio are sufficient to play or run Verify.cmd without Python or Blender.

- Run `blender -b --factory-startup --python-exit-code 1 -P Art/forge.py` to regenerate the Blender file and the triangle stream. This overwrites the generated library, so save hand edits elsewhere first. The exporter writes each mesh name, vertex count and triangle corners as position, normal, RGB and light tag.
- Run `python Art/lighting.py` to rebuild the GLSL and Unity shaders from one source.
- For the HUD bake, install Pillow and NumPy and run `python Art/illuminate.py`.
- The 44 mastered Ogg files in Resources/Grove are the game assets. Rebuilding them with `python Art/audio.py` requires NumPy, SoundFile, imageio-ffmpeg, and the local source recordings under Art/Source/Sound. These WAVs and the original Kenney, rubberduck and ViRiX archives in Art/Source are excluded from version control. The script uses RPGsounds_Kenney.zip, 100-CC0-SFX_0.zip and magic.zip. See [credits](../Play/CREDITS.txt) for sources and adaptations. The music and ambience import as stereo streams, and effects import as short mono samples.
- Run [Verify.cmd](../Verify.cmd) to copy the payload into Play/Data, compile both C# backends and test the Windows build. The Unity shader and audio imports require a licensed Editor for validation.
- Run the player with `--review --audio` to write nine review images into its working directory. For the movie, use the Windows compiler invocation from Verify.cmd with `-target:exe -define:REEL -main:Reel -out:Play/ReelCheck.exe` and include Tests/Reel.cs. Install imageio-ffmpeg, then run `python Art/reel.py` with Art/Source present.

## Animation

The meshes use rigid articulated parts. The game owns timing and placement, including distance-driven player steps and networked hit, tool and lift states. There are no baked skeletal Actions in the Blender file. See [Motion.cs](../MoonBucket/Assets/Game/Motion.cs) for normalized weight curves and [View.cs](../MoonBucket/Assets/Game/View.cs) for poses and cues.

| Subject | Motion |
| --- | --- |
| Goblins | Breathing, head tracking, gait, tool use, sling, lift crank, carry |
| First person | Walk sway, cast, mine, crank, carry and mounted recoil |
| Acorns, caps and stump | Approach, cap sway, stepping, attack anticipation, contact, hit recoil and dispersal on defeat |
| Equipment | Wicker construction and damage, sling draw and release, winch rotation, moving platform and rope payout |
| Magic | Drifting lights, crystal chips, spell trails, ward orbit and moonrise |

