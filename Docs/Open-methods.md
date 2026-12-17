# From a thought to a footprint

The central design decision is where each part of the effect lives. A chicken can be a pawn, a timed performance or one instant of a larger image. Choose according to what the world needs to do to it.

| Question | Owner | What to inspect |
|---|---|---|
| Can a raider hit the distraction? | Hen, a Pawn | [Instinct](../Source/Instinct.cs), [Company](../Source/Company.cs) |
| Which way is the chicken looking? | Tick-dependent pose and body drawing | [Pose](../Source/Pose.cs), [HenInk](../Mod/Shaders/HenInk.frag.glsl) |
| What does a tail do as its owner turns? | Individual rotary clock | [Display](../Source/Display.cs), [HenInk](../Mod/Shaders/HenInk.frag.glsl) |
| Where was the great hen when an egg departed? | A clutch and its sampled pose | [Plan](../Source/Clutch.cs), [Performance](../Source/Performance.cs) |
| Can a projectile hit the tree first? | In-flight egg and map | [Volley](../Source/Volley.cs) |
| Who owns wetness when a pawn turns? | A hediff and its map-side drawing record | [Transfer](../Source/Transfer.cs) |
| How does a wall differ from a boot? | Contact-specific fragment calculations | [Transfer shader](../Mod/Shaders/Transfer.frag.glsl) |

## Motion that explains a decision

A single persistent forage job makes decisions at controlled intervals. Most ticks have nothing new to decide. A planted bird can turn its head without changing its real route. Commitment happens later. On damage, preserve enough of the old displacement to recoil from that pose. When a chicken leans over a fence its next real path cell still has to be legal. The visible hop cannot open a route.

The flock shares a caller and a hard expiry. Each bird has an individual performance clock. Spread birth clocks, sample separate reaction delays and use a local pseudo-random stream per bird. Compare how much the head moves against the body on a run and during a glance. Charge selection penalises an already popular target. A second hen can still join in. Expiry is tied to the actual pawns. Dismissing an old group can never clear a new one.

A rotary bird counts the firing intervals that fit her former uninterrupted display before she sees an enemy. The same private sequence drives the actual releases. A turn, obstruction or loss of sight can delay a release without spending it. Save the sequence state, remaining breaths and index along with the wheel and pose.

The rotating fan uses the hen's own ink and plumage. A tail that turns into a separate gold disc reads as a magical attachment. Start at the rump, flare the feathers, rotate a set of distinct vanes and compress them back into the original silhouette. Time a dry wing pulse with the increasing cadence and let the spin die while the body catches up. The emission point is beneath the train. Keep the yolk out of the flight shader.

## A large hen and a small piece of time travel

Shell Shock needs neither a second pather nor a damageable pawn. Breakfast owns a list of clutches. Each stores the nest, start time, author, faction, performance variant, remaining ammunition and individual flight records. Choose an exposed hostile again on the **release tick** and save the socket and destination once. Each shot retains its own mark and landing clock. Nearby pools can share one shader pass even when the next target is on the other side of the nest. Using the current pose drags airborne eggs along with the recoil. Match the perceived effort to the spacing between releases. A quick second impulse can interrupt a recovery.

Tile modes in [Porcelain](../Mod/Shaders/Porcelain.frag.glsl) separate shadow, egg, launch, chips and strings. Transform the shell's local coordinates and its antialiasing width together. Clamp the taper outside the silhouette. A negative tapered radius in an oval distance function can fill detached corners of the entire quad. Repeat at the steepest angle and near the edge of a shadow. Keep the flight endpoints fixed.

## Wetness is local

* [Albumen](../Mod/Shaders/Albumen.frag.glsl) combines multiple splats on one plane. The white outruns the yolk. Give them different shapes, travel and highlight behaviour. Later impacts send a short wave across earlier ones. Reducing the yellow dome independently preserves the extent of the white and the readable warning of sticky ground.
* Build the nearby obstacle mask from the map. Use it to clip the spill and create separate vertical marks on scenery. A wall streak stretches downwards. A boot draws a taper in the direction of travel. Mark only real contact. Remove a supported mark with its support.
* Body deposits keep a bounded layer count. A loose feather intersecting a sticky pawn can be spent on that pawn. This produces a visible consequence without another debuff. Check the same two casts in reverse order. A feather that has flown away cannot attach retroactively.
* The large spill and planned shots are gameplay state. The fast small eggs persist in flight too. State on the victim includes the expiring coating, embedded quills and the recent hit clock. Short-lived loose feathers, bursts, ground decoration from small eggs, wall marks, foot trails and pose interpolation are transient. A reload can thin the scene or interrupt a gesture. It cannot roll a new clutch.

## Performance and debugging

Read [the trial ledger](Native-trials.md) before changing timings. Inspect the map component lists, their maxima and their final counts. Initialise materials before their first visible use. Reuse draw-property arrays, composite adjacent small splashes in bounded groups, and keep frequently visited loops free of closures. Where damage can remove a pawn during traversal, take a safe snapshot. Avoid optimising away a necessary copy.

Suppress sound outside the active visible map, isolate sound randomness and cap concurrent voices. A loop of rapid wingbeats may indicate a failing route, even if the animation is obscured by a crowd. Count consecutive start attempts for the same bird, position and target before revising the sound. A path failure and a successful arrival short of contact both need a retry policy.

The job is observable even between targets. A mod may ask for CurrentEffectiveVerb when a pawn starts a job. Set canMeleeAttack on the pawn kind to false for the summoned hens. CanAttackWhenPathingBlocked covers only one caller. Keep the conventional attack list empty and the custom peck in the job.

The static diagnostic delegate in Trial.cs is null in normal play. A private observer can set it by reflection for event traces. Leave it null for timings. Keep the observer, incoming game files, test saves and captures separate from published source.
