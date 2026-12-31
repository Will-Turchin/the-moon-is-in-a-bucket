# WaveLab

Measures how hard a wave is by playing it thousands of times with simulated witches. It reports expected bucket damage and time taken, with 95% margins.

```
WaveLab.cmd --open                                             every shipped wave and crew
WaveLab.cmd --waves Tools/WaveLab/Waves/template.wave --open   your own wave
WaveLab.cmd --waves 7 --crew tw --tech all --accuracy 60       what each upgrade is worth
WaveLab.cmd --upgrades                                         every upgrade, in fights and in the mine
WaveLab.cmd --upgrades --only mining                           income alone, in under a minute
WaveLab.cmd --help                                             everything else
WaveLab.cmd --test                                             check it against the real game
```

## Designing a wave

1. Copy [template.wave](Waves/template.wave). Its comments explain the format.
2. Set the damage you want with `--target 60:5-25`, meaning 5 to 25% damage at 60% accuracy.
3. Run it and read the verdict. **Par** is the lowest accuracy that keeps damage within the target. **Skill gap** is how much damage good aim avoids. A small gap means aim barely matters.
4. Change the wave and run again. Every run uses the same seeds, so a difference comes from your change.
5. Copy the finished lines into `Grove.cs` as `Pack(...)` calls. The game does not read .wave files.

## What is simulated

Every round calls `Night.Tick`, the game's own rules, at the game's 60 steps per second. The tool only decides what the witches do. It is recompiled on each run, so it follows changes to the game.

- **Damage** is the percent of the bucket lost. A round ends when it reaches 100.
- **Time** runs from the first spawn until the wave is cleared, the bucket is lost, or 300 seconds pass after the last spawn. That last case is a stall, usually birds that nobody shoots.
- **Accuracy** is the chance that each shot hits. Witches shoot the moment they can, so time a real player spends hesitating or looking around counts as missing.
- **Crew** has one letter per witch. `t` fires a turret, `w` uses a wand, `a` is away in the mine. Slings without a witch fire by themselves. Solo has one sling and co-op has two.
- **Upgrades**: `all` tries the 168 sets a player could own from the 11 upgrades that affect a fight. The other 8 only help mining. Sets that cannot differ in a situation are simulated once.

## Upgrade study

`--upgrades` plays the same seeds with and without each upgrade. It tests each one **early**, with only what it needs, and **late**, with everything that does not build on it.

- **upgrade-fights.csv** has damage saved in every wave and crew, with outer gates, 8 spare stone and a turnip used at the first damage. `applies` is no when the crew cannot use the upgrade.
- **upgrade-refunds.csv** has the stone Deep Store returns over whole nights, for crews with a wand, at three accuracies and four gate and stone presets. `least_returned_then` is the worst return among nights where 5 or more gates broke.
- **upgrade-mining.csv** has stone banked after 60, 120, 200 and 300 seconds by a simulated miner who walks, digs, banks and sends the lift through the real controls. The miner cannot see buried gems without Vein Sense. They judge from uncovered gems, flecked stone and how many gems are left, dig wherever pays best for the time it costs, and works the floors in the best order for the kit. With Quick Bank the miner deposits, calls and sends from as far off as the rules allow. They also use the best of three habits: wait for the lift, call it and go back to digging, or do that and break off to send it once it has loaded. It also prints how long the turnip takes to dig out and carry back.

## What is assumed

- Witches shoot whatever would reach the bucket soonest, and split targets when they can.
- Witches stay at their posts. A turret witch climbs down to shoot Songbirds with a wand, taking half a second each way. In a pair, one witch does this for both. Only wand witches leave, to rebuild gates with `--stone`. They go only when nobody could reach the bucket until 6 seconds after they are back.
- One automatic sling points at the wave's busier lane. Two take a lane each. Broad Arc points them up the middle.
- A miner keeps the lift moving 45% of the time and breaks a gem every 8 seconds, close to what the simulated miner in `--upgrades` does. Change them with `--lift` and `--gem`.
- Each wave starts with a full bucket and fresh gates. Use `--waves night` for the whole night in one go.

## Speed

Situations stop once damage is known to 2 points and time to 3% or 1 second. Wide sweeps are quicker with `--precision 5`. Upgrade sweeps need only one accuracy.
