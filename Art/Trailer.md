# The Sickbed: trailer direction

80 seconds, 4800 frames at 60 fps, 48 bars at 144 BPM. One beat is 25 frames and one bar is 100. Cuts and blows land on beats.

**The idea.** It plays as a heist, then as a siege, and turns out to be a rescue. The moon was dying. Two small witches stole it to nurse it better, and the forest, frightened of the dark, comes to take it back. At the climax they do the hard thing: they open their hands. The healed moon goes home, and becomes the O in MOON.

**Tone.** A storybook with real stakes: tender, funny, a little eerie. Never cynical, never a gameplay montage. Every shot has one subject, one move and one reason to exist, and hands something to the next (a matching shape, direction, colour or sound).

**The forest's motif is two knocks.** Knock, knock. It returns in the hush, on the Stump, and as the last joke.

**Words on screen, and no others:** "The moon was getting smaller." / "So we stole it." / "The forest wants it back." / "We only meant to mend it." / the title.

**Colour.** I: ink blue, one warm window. II: silver and violet. Hush: black, with cream from the bucket. III: teal night against amber lamps and violet spells, then the mine floors in order: violet, jade, ember. IV: the moon turns ember red as the forest closes in, mint for the ward, then clean moon-white. Title: deep night, cream and gold.

**Frame.** Acts I and II are 2.39:1. The bars open to full 16:9 over the first beat of the drop, frame 1800. They stay open.

## Shots

| Frames | Take | What we see |
| --- | --- | --- |
| 0-500 | Lake | From black. Still water, eleven lamplit cottages south of the clearing. Slow crane up from the lake to a small, thin moon, much too small for its sky, over the hill and its one warm window. Line 1 near frame 170, gone by 400. |
| 500-800 | Hearth | Inside the witches' house. One unbroken macro dolly: the hearth and Gran's portrait holding a bucket, past Thimble the cat lifting an eye, to the music box where two tiny witches turn under a tiny moon. The score has been coming from this box. |
| 800-1000 | Vow | Low angle in the clearing. The two real witches stand exactly like the figurines (match cut), the bucket between them, the small moon high above. They raise their wands in unison. Line 2 near 880. |
| 1000-1200 | Snare | Spell ropes, violet and mint, leave the wands on frame 1000. The camera rides up a rope into the sky and swings round as the nooses close on the moon at 1150. |
| 1200-1400 | Haul_ | They heave. It resists for a bar, then comes. Firs bow after it. Low camera, heels sliding, the moon swelling to fill the sky behind them. |
| 1400-1500 | Plunge_ | Straight down over the bucket. The moon falls past the lens. Splash on frame 1475. Then every sound stops. |
| 1500-1700 | Hush | Macro at the waterline, inside the bucket. The moon settles, dim and frail. Rings spread. Slow push in. Knock at 1625, knock at 1650: each shivers the water. |
| 1700-1800 | Eyes | The black forest. A pair of eyes opens. Then hundreds. Line 3 at 1710. A held breath on the last beat. |
| 1800-2000 | March | THE DROP. Bars open. A sweeping crane through a root arch reveals the whole army pouring down both lanes toward the tiny lit bucket. The widest, richest frame so far. |
| 2000-2100 | Wickers | Wicker springs out of the ground on the beat, one gate, then the other. Acorns pile into it. A witch slides in casting. |
| 2100-2400 | Descent | One continuous drop down the lift shaft with a witch on the deck: violet Shale Hollow, jade galleries, Ember Basin, each floor opening like a curtain and hitting on a bar. |
| 2400-2500 | Vein | A pick swings in close-up. Contact on frame 2450, time stretches, the sunstone breaks and the shards hang in the light. |
| 2500-2600 | Hoist | The cart rockets up past us, overflowing. Match cut on the gems to upgrades snapping onto the sling, one per beat. |
| 2600-2800 | Slings | The sling fires on 2600. Ride just behind the bolt down the lane into a toadstool. It swells and pops, and its neighbours go in a chain, in slow motion, on beats. |
| 2800-2900 | Dive | From above, over a songbird's back as it folds and dives at the glowing bucket. A wand bolt meets it at the last instant, frame 2888. |
| 2900-3100 | Hazel | The music thins. Their sister Hazel, the Acorn Witch, stands in flowers at the far gate. She does not look evil, she looks sorry. She raises her wand, and acorns rise behind her. |
| 3100-3300 | Stump | Knock, knock, at 3100 and 3125. The Stump fills the frame. It walks through a gate as if it were paper on 3225. |
| 3300-3500 | Breach | It is going wrong. Shots shorten: 1 bar, then half, then beats. Acorns at the rim. The staves split and leak light. The moon burns ember red. The witches are back to back. |
| 3500-3700 | Wards | A witch plants the turnip on 3525. A mint shell slams out around the witches and holds while the spirits bounce off it. On 3600 it lets go and sweeps the whole forest in near-silence, knocking every spirit off its feet. |
| 3700-3800 | Stand | Stillness. The moon lies hurt between the two witches. Its last dark cracks close and its missing edge fills in, until it is round and white. Line 4, "We only meant to mend it." They look at each other, open their hands, and the threads holding it dissolve. |
| 3800-4100 | Moonrise | The moon bursts up out of the bucket on 3800 with the whole orchestra. White light races over the forest. Every spirit looks up. The Stump sits down. Hazel stands beside her sisters. The camera climbs with the moon. |
| 4100-4550 | Title | The moon glides into place as the first O of MOON, and the rest of the title is struck out of its light around it. Hold it. This is the poster. |
| 4550-4800 | Sting | Quiet. The empty bucket. One small acorn waddles up, looks in, and knocks. Knock, knock. A hat rises out of the water: one witch, dripping. Black on 4775. |

## Rules for every shot

- Compose. Foreground, subject, background. Give faces, silhouettes and the moon clean space. No subject hidden by a trunk, no camera inside a mesh, no far plane edge, no floating feet.
- The camera has weight. It eases, or it is cut while already moving. No linear starts, no drifting for its own sake, no whip that hides nothing. `Track` keys use as few marks as will do.
- Use lens language: 24-35 degrees vertical for faces and reveals of scale, 45-60 for sweeping moves. Set `focus` and `aperture` in every shot (macro .02-.04, medium .03-.08, vistas 0).
- Only `Step` may change state. `Shoot`, `Orb`, `Act`, `Grade` and `Overlay` run many times per frame at fractional times and must be pure functions of t. No system clock, no unseeded Random.
- Prefer the real game: `s.Tick` with scripted Orders, real pests, gates, slings, upgrades. Stage by hand only what the rules cannot do in time.
- Print stills across your shot, at least every 25 frames, look at them, and fix what is weak. Then do it again.
- The game itself must not change. Trailer code lives in Trailer*.cs. If you need a hook in shared code, guard it with `film==3`.
