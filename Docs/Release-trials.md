# Three techniques under load

The current player build uses autonomous summons and optional damage scaling. Original remains the default. The [earlier tests](Native-trials.md) record a different targeting model. The [damage guide](Damage.md) explains how settings reach a hit.

## Ordinary combat

RimWorld 1.7.5041 rev1065 on Windows, RTX 2080 SUPER, Vulkan, 1440 × 900. Core, Royalty, Harmony, Vanilla Expanded Framework, Vanilla Psycasts Expanded, Chickenmancy and a private measurement mod. Tests used a disposable copy with its own saves, settings and early logs. The map fixture was made in 1.7.5028 and produced a version warning.

The observer timed whole game ticks, frame intervals, map updates and render command recording, and counted active objects every six ticks. No video, audio capture, per-method probes or detailed spell logging ran in these comparisons. Each row is one fresh launch. The control is Watch, the previous playable build with autonomous summons. The order was control, current for one caster, then current, control for three. All four used the same terrain, camera and order schedule. The stopwatch includes combat AI, pathing, native damage, the test director and the rest of the game.

| First exchange, ticks 40–999 | Ticks/s | Mean tick ms | Tick p99 ms | Frame p99 ms | Worst frame ms | Process MB/s allocated |
|---|---:|---:|---:|---:|---:|---:|
| Control, one caster | 59.99 | 1.40 | 9.54 | 11.70 | 36.46 | 2.14 |
| Current, one caster | 59.99 | 1.41 | 10.10 | 11.54 | 36.07 | 2.15 |
| Control, three casters | 59.98 | 2.08 | 11.92 | 15.59 | 39.92 | 3.05 |
| Current, three casters | 59.96 | 2.18 | 13.09 | 16.65 | 41.54 | 3.11 |

The three-caster case is deliberately demanding. One caster used 100% sensitivity in the first pair. All three used 500% in the second. Focus was replenished between exchanges. The first exchange includes the arrival of the attackers. A first hit or a sudden cluster of injuries can still produce a noticeable frame. A separate instrumented fight measured one native TakeDamage call at 21.23 ms inside a 23.04 ms flock contact. Those are nested times from a different run. Native damage, armour and reactions remain intact.

## Repeating the engagement

1. Use a flat open yard with a three-cell wall running north to south at the centre. Place the caster twelve cells west. Add two others at four cells north and south for the pressure case. Keep thirty hostile adults out of range.
2. Give each caster ordinary VEF orders at ticks 60, 141 and 215 for the flock, great hen and brood. Use columns seven, four and one cell west of centre. Split the three groups across the centre and two lines five cells north and south. Shift the middle brood three cells north. Allow the validator to find a free nearby spot.
3. At tick 330 place the thirty attackers in five columns starting four cells east, rows spaced two cells apart. Send them jogging west through the yard. Order a charge at 490. At 940 withdraw surviving mobile enemies. Recall remaining birds at 1,030. Repeat at 1,080-tick intervals twice in the pressure case. Request Superfast from 2,160 and move the camera away at 2,740, returning at 3,010.
4. Count deaths and downings as well as throughput. Surviving enemies remain injured. Windows from the same encounter do not have equivalent loads. Keep the clock running until the last coat, mark and projectile have expired.

The current three-caster trial accepted 36 orders. Peaks sampled at six-tick intervals included 29 small hens, three clutches, 41 small wet spots, 30 tracked pawns, 173 marks and 354 loose feathers. These maxima occurred at different times. The second exchange averaged 59.96 ticks/s with 21 returning enemies. The third averaged 360.08 ticks/s with seven returning enemies. The last observed active entry was at tick 3,726 and all ten collections were empty by the final sample at 5,898. Timings measure throughput on one machine. They do not establish a performance improvement or universal frame rate.

At 500% sensitivity, Linear and Fixed 10× each left no standing attackers to return in this concentrated three-caster test. The engine slowed both fights from the requested Superfast speed to normal during combat. These settings make an already strong combination much more lethal. They are elective.

## Continuity

A fresh process reloaded an older fixed-target clutch with both broods active. All five old landings matched their previous ticks and offsets. Another run resumed the previous autonomous version during a hold. On returning to the menu during an active volley, the game disposed of the map and reached the entry scene. Short-lived surface decoration and pose interpolation can disappear on reload. Test results do not guarantee migration from every experimental build, removal from a running save, multiplayer or compatibility with arbitrary mod combinations.
