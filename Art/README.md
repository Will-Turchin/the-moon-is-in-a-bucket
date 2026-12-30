# Art source

Open [Underbough.blend](Underbough.blend) in Blender 5.3.1 for the editable asset library. Each separate object has a local origin for placement or articulation. The grid is an inspection layout. One Blender unit is one metre. Vertex colors are in Pigment and the per-face Light attribute marks emission. The procedural grain uses object-space position. UV islands are available for further editing.

## Rebuild

Run these commands from the repository root. The checked-in art and audio are sufficient to play or run Verify.cmd without Python or Blender.

- Run `blender -b --factory-startup --python-exit-code 1 -P Art/forge.py` to regenerate the Blender file and the triangle stream. This overwrites the generated library, so save hand edits elsewhere first. The exporter writes each mesh name, vertex count and triangle corners as position, normal, RGB and light tag.
- [wilds.py](wilds.py) holds the forest, rock, crystal, mine timber and forest spirit meshes. forge.py runs it before exporting, and its meshes replace earlier ones of the same name.
- [charms.py](charms.py) holds the upgrade parts, each modelled in the space of the item it fits. It runs after wilds.py. [toadstool.py](toadstool.py) holds the toadstool. [house.py](house.py) holds the witches' house, its rooms and moving parts. [acornwitch.py](acornwitch.py) holds the Acorn Witch and runs last. Her joints must agree with AcornWitch in View.cs. [Upgrades.cs](../MoonBucket/Assets/Game/Upgrades.cs) places and animates them.
- Run `python Art/lighting.py` to rebuild the GLSL and Unity shaders from one source.
- For the HUD bake, install Pillow and NumPy and run `python Art/illuminate.py`. It also draws the research icons, in the order of Night.TechNames.
- Run `python Art/soundtrack.py` with NumPy and imageio-ffmpeg to master the ten `score_night_*` game streams and [album](Soundtrack/Album) from the 48 kHz stereo WAVs in [Soundtrack](Soundtrack). It checks the decoded length and peak of each export. The continuous WAV is generated locally. Run `BuildPlayer.cmd` after changing the streams.
- [audio.py](audio.py) rebuilds the effects, ambience and earlier recordings used in the trailer. It requires NumPy, SoundFile, imageio-ffmpeg, and local source recordings under Art/Source/Sound. Those recordings and the original RPGsounds_Kenney.zip, 100-CC0-SFX_0.zip and magic.zip archives in Art/Source are excluded from version control. See [credits](../Play/CREDITS.txt) for sources and adaptations. The music and ambience import as stereo streams, and effects import as short mono samples.
- Run [Verify.cmd](../Verify.cmd) to copy the payload into Play/Data, compile both C# backends and test the Windows build. The Unity shader and audio imports require a licensed Editor for validation.
- Run the player with `--review --audio` to write nine review images into its working directory. For the movie, use the Windows compiler invocation from Verify.cmd with `-target:exe -define:REEL -main:Reel -out:Play/ReelCheck.exe` and include Tests/Reel.cs. Install imageio-ffmpeg, then run `python Art/reel.py` with Art/Source present.

## Clearing and caverns

[Wilds.cs](../MoonBucket/Assets/Game/Wilds.cs) lays out the clearing from the seed: its edge, hills, pond, stone circle, arches, lamps and trees. Collision and the view both read it, so change a solid prop there. [Scenery.cs](../MoonBucket/Assets/Game/Scenery.cs) builds the terrain, flagstones, lake, far cottages and the open caverns around each mine floor, then merges small props into square plots when a seed loads.

Each face carries a light tag that selects its shading: 0 matte, 1 lit, 2 halo, 3 shadow, 4 sky, 5 moonbeam, 6 aura, 7 beacon, 8 foliage, 9 water, 10 lava, 11 wet cave floor, 12 waterfall, 13 hearth fire, 14 small flame, 15 coals and burning logs, 16 chimney smoke, 17 clear crystal. The nearest 16 lamps light each pixel.

## The house

[House.cs](../MoonBucket/Assets/Game/House.cs) holds the plan: walls, stairs, furniture, and where each fixture and page sits. house.py models the same plan in the same metres, so change both together. [Cottage.cs](../MoonBucket/Assets/Game/Cottage.cs) draws the moving parts, lights and pages, and [Lore.cs](../MoonBucket/Assets/Game/Lore.cs) holds the text. In lighting.py, `indoors` keeps lamps and moonlight on their own side of the walls. Run the player with `--house` to write 22 views, shot200.png to shot221.png, into its working directory. Give audio.py sound names to rebuild only those, such as `python Art/audio.py purr door`.

## Light and fire

lighting.py adds light in linear units and converts to display colours at the end, with a soft shoulder that pales the hottest parts. A surface with no lamp near it keeps the colour it was painted. Lamps outdoors and in the mine have a set reach. The seven flames and lanterns in the house have a strength instead: they fade with the square of distance and cast shadows.

- [Firelight.cs](../MoonBucket/Assets/Game/Firelight.cs) runs the fire and the shadow atlas. The atlas is 4096 x 4096 and holds distance from each flame in six square views, 1024 pixels each for the hearth and 512 for the rest. The Umbra shader draws it. `berth` in lighting.py and `Shade` in Firelight.cs must agree on the layout.
- The hearth's shadows are redrawn every frame because the flame moves. They sharpen near whatever casts them and blur with distance. Lanterns are redrawn only when a door or a witch moves, two per frame.
- The flames are a volume of small blocks inside the Blaze box. `burning` shapes them. `logs` must match the three logs in house.py, so the fire passes behind them. Candles and the fire under the pot use the smaller Flame box.
- Sparks, pops and chimney smoke are placed in Firelight.cs. Firelight bounced off the floor is an estimate, not a second pass.
- Run the player with `--fire` to write 14 views, shot240.png to shot253.png, and print the frame time at the hearth.

## Moon and water

[Bucket.cs](../MoonBucket/Assets/Game/Bucket.cs) builds the hollow bucket, moon and water meshes at load and replaces the Pail and Luna meshes from the Blender library. [Moon.cs](../MoonBucket/Assets/Game/Moon.cs) bakes the lunar relief and simulates the moon and waves. The Lunar shader, generated by lighting.py, traces reflected and refracted rays against the moon, staves and bucket floor. Everything outside the bucket comes from a 1024-pixel view rendered upward from the water, skipped when the bucket is far away or out of sight.

## Animation

The meshes use rigid articulated parts. The game owns timing and placement, including distance-driven player steps and networked hit, tool and lift states. There are no baked skeletal Actions in the Blender file. See [Motion.cs](../MoonBucket/Assets/Game/Motion.cs) for normalized weight curves and [View.cs](../MoonBucket/Assets/Game/View.cs) for poses and cues.

| Subject | Motion |
| --- | --- |
| Goblins | Breathing, head tracking, gait, tool use, sling, lift crank, carry |
| First person | Walk sway, cast, mine, crank, carry and mounted recoil |
| Acorn Witch | Five-legged gait with planted tips, idle sway and tapping, rearing up, snout strike, hit recoil, victory dance, swinging lure |
| Toadstool | Crouch, bound, squash on landing, drifting spores, holding its breath and burst |
| Acorns and stump | Approach, stepping, attack anticipation, contact, hit recoil and dispersal on defeat |
| Equipment | Wicker construction and damage, sling draw and release, winch rotation, moving platform and rope payout |
| Moon and water | Floating body, 64 x 64 wave simulation, mood, phase, droplets, moonrise and escape |
| Magic | Drifting lights, crystal chips, spell trails, ward orbit and moonrise |

