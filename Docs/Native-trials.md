# Earlier release trials and balance

These measurements predate autonomous summons and optional damage settings. See [damage options](Damage.md) for the current rules.

Private automated encounters in RimWorld **1.7.5041 rev1065** on Windows x64, Vulkan, RTX 2080 SUPER. Release SDK 10.0.405. Core, Royalty, Harmony 3.0.5.0 with the rc.11 library, Vanilla Expanded Framework and Vanilla Psycasts Expanded. A disposable profile loaded a 1.7.5028 fixture, producing a version warning. Save recovery was separately checked in the current version. A second purchase test enabled The Crucible too. These are repeatable encounter designs, not colony longevity, multiplayer or mod-list compatibility claims.

| Input | SHA-256 |
|---|---|
| Assembly-CSharp.dll, original installation | 031463bb992f011de23fa06302181735c4b80b3546c683d33ada090d3bae28ab |
| 0Harmony.dll | 14f05294c3d35ea3e45b15e73de5ada2e5ffe61c6a867dcefd07dadcea517981 |
| VEF.dll | 02a6c361619a1817d6ea33f6f74d595fc1c1cb072d7bce141b44d359c297d3a3 |
| VanillaPsycastsExpanded.dll | cbe61c510c325f186ab89a0058e1eab1288e83ef0552b61851dcbd5eeb0aaa49 |
| Chickenmancy.dll | c0c918c2621645a4e95b17ad23e366b5daf230f9f5cb009730d908deb0b020f6 |

The Release build omits Git metadata in the informational version. This keeps the DLL identical when built inside a checkout or from an archive. Film and benchmark runs preceded this metadata correction. They used the same C# and definitions.

## The screen and the economy

Use the actual Psycast Studio tab with developer mode off. Unlock the path. Try an upper node before Boom. Buy Boom, then both upper nodes. Try buying an acquired node again. Repeat in the other order. The valid sequence cost four points including path access. Invalid clicks spent none. Combat trials granted the abilities directly, then used ordinary VEF casting jobs. Do not infer availability from a granted icon alone.

| Activation | Level | Focus | Heat | Cooldown ticks | Range |
|---|---:|---:|---:|---:|---:|
| Boom Chicka Licka, each use | 1 | 2% | 7 | 180 | 18 |
| Shell Shock | 2 | 5% | 18 | 660 | 24 |
| Gatling Hen | 2 | 4% | 14 | 360 | 16 |

Values precede pawn modifiers. The complete four-order sequence budgets 13% and 46 heat before dissipation. Installed VPE comparators included Flameball (level 1, 2%, 12 heat), Ice Spike (1, 4%, 12), Frost Ray (2, 12%, 25), Explosion (3, 6%, 42) and Animal Allies (4, 26%, 120). A permanent recruit or a map-wide intervention would warrant a different comparison. The birds take space, time and incoming hits. Use inexpensive short commitments and limit overlapping summons per owner. A right-click on the ordinary flock command dismisses the current group. The two cooldowns run during occupancy.

* Up to five ordinary hens, 42 strength each, roughly 40 seconds. A peck deals 3 blunt. The second mark biases target selection within a 30-cell search. The committed contact applies 10 blunt to visible nearby hostiles in a radius of about 2.3 cells. Several contacts can overlap. A crowd held for successive casts proved very vulnerable with the earlier 14.
* Shell count is 2 plus rounded triple sensitivity, clamped to 3–8. First landing is on the mark. Scattered landings have bounded offsets and can meet scenery. A nearby hostile can take 4 blunt per hit. Active pools last 480 ticks. Walkers including friendlies can acquire a 55% movement factor. The hens are exempt. Body coating applies a single 93% manipulation factor for up to 1,080 ticks after refresh.
* Gatling count is 1 plus rounded double sensitivity, clamped to 2–5. Individual sight range is 17 cells. After preparation a hen has 295–356 ticks of firing time. Blinking multiplies aiming delay by 1.18 for 66 ticks after a hit. A victim's injury clock permits at most 1 blunt per 60 ticks across broods. In the individual film, 73 small eggs broke and 16 injury attempts passed that clock. Ground misses are included in the 73.

## Reproduce the pressure case

Use an open yard with a short three-cell wall at its centre, an unobstructed mark eight cells east and a caster twelve cells west. Stage thirty adult hostile pawns east in five columns at x = 5, 7, 9, 11 and 13. Give them ordinary waiting jobs, then assign a native assault lord and release the survivors. Test one 100% caster, then add 200% casters four cells north and south. Offset each additional caster by four ticks. Cast Boom at 90, Shell at 200, Gatling at 308 and Boom at 419. Release at 399 for the moving fight. Suspending the assault order does not freeze reactions to real damage.

At 1440 × 900, ticks 90–1249, with capture and spell tracing disabled, a single caster averaged 59.79 simulated ticks/s with 10.84 ms frame p99. Three averaged 59.73 with 10.47 ms p99. The earlier four-node control gave 59.77 and 59.82 ticks/s, 8.45 and 12.95 ms p99 respectively. The worst individual frame in each run coincided with the scripted assault release (98–135 ms). The one-caster recording had a 21.61 ms p99 and a much higher allocation rate. The observer clocks include the whole game. Frame rates from different fights cannot isolate the cost of an individual shader.

For a stress test, delay release to tick 2650, repeat orders 1200 ticks later, request superfast speed, take the camera away at 2150, return at 2320 and follow until 4500. Normal speed can be imposed by danger. Two runs had 20 and 23 attackers still available at release. Every observed effect collection returned to zero. In the two ordinary moving trials all thirty were standing at tick 1596. Repeating an order while a charged bird is still alive can fail legitimately. Do not force a recast to improve a benchmark.

## Pathfinding regression

In the tested 1.7 build, PathGridDoorsBlockedJob.Execute reads the pathing pawn’s current job, its definition and then its driver if both collision flags were false. On a worker a driver can change. An earlier experimental build recorded a null reference near the driver read. The log alone could not identify the pawn. The released discipline never assigns an interruption job to the victims. CM_Scratch declares collision on the job definition, so its normal worker branch skips the driver dereference. This is a real collision decision in crowded cells. Test the resulting movement.

Reject invalid routes for downed non-crawlers and avoid reissuing pursuit while a path is outstanding. Back off on failed routes and arrivals that immediately fall short. Reacquire a close legal contact without waiting out the avoidance interval. Verify this with a crowded doorway. One diagnostic hen restarted a rush every tick. In the repeat the entire flock made six starts and five contacts. The release makes no changes to native pathing, other pawn jobs or logging. This addresses the mod's exposure to that branch. It cannot guarantee the absence of a race in another job.

## Persistence and interruption probes

Save with several flying eggs and both kinds of hens. Resume from a fresh process. Compare the remaining landing ticks and offsets. All five large eggs landed in the saved order, beginning seven test ticks after reload. Check that an outstanding brood still occupies its slot. Separately remove every hen between the second order and its completion. No replacement group should appear and the order must not consume additional focus. Test dismissal and re-use, including a Gatling attempt after cooldown but before final recovery. These checks passed in the extracted distribution or its identical build.
