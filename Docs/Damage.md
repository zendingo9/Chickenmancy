# Damage options

Open **Options → Mod Settings → Chickenmancy**. The choice applies to new summons across colonies. **Restore defaults** selects Original and resets the sliders. For a simple boost at ordinary psychic sensitivity, try **Fixed** at **2×**.

| Mode | Rule | 100% sensitivity | 200% | 500% |
|---|---|---:|---:|---:|
| Original (default) | Playtested damage | 1× | 1× | 1× |
| Linear | Follows sensitivity above 100% with no upper limit | 1× | 2× | 5× |
| Fixed | One multiplier for everyone, 1× to 10× in steps of 0.25× | 2× | 2× | 2× |
| Custom | Follows sensitivity, then gradually approaches a ceiling | 1× | 2× | 2.75× |

The examples use the initial sliders for each mode. Custom begins tapering at 200% and approaches 3×. Pick a starting point between 100% and 500% and a ceiling up to 10×. Match the two values for a hard cap, for example 200% and 2×. Every mode preserves at least the original hit strength.

**Example sensitivity** changes only the preview. The four rows show damage before armour, resistances and the game's injury calculations. A flock peck starts at 3, a detonation at 10, a Shell Shock hit at 4 and a damaging Gatling hit at 1. Gatling Hen keeps the limit of one damaging hit per target per 60 game ticks. Splatter, movement penalties, costs, cooldowns, lifetimes and firing rates keep their existing rules. Higher sensitivity can already provide more birds or ammunition. Linear compounds that advantage, especially with other mods that allow unusually high sensitivity.

## How the choice travels

The mod reads the rule and caster sensitivity when the birds appear. A later charge uses the flock's original multiplier. The great hen keeps hers with her volley, and each small egg carries its own value through flight. Dismissing the birds or changing the setting leaves committed attacks intact. Saves record these multipliers. Missing fields default to 1×. Back up saves before changing builds.

For Custom, let `s` be psychic sensitivity as a factor, `a` the starting point and `b` the ceiling. Through the starting point use `max(1, s)`. Above it use `a + (b - a) / (1 + (b - a) / (s - a))`, or simply `a` if both controls match. The menu and combat use the same function and base values in [DamageSettings.cs](../Source/DamageSettings.cs).
