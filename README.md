# Chickenmancy

An independent path for Vanilla Psycasts Expanded on RimWorld 1.7. Three examination questions survive the destruction of the academies' records. Answers are provided in the form of poultry.

Learn **Boom Chicka Licka** to call and then commit a flock. At the next tier, take **Shell Shock** for ground control or **Gatling Hen** to harass exposed enemies. The path lives in the Psycast Studio tab. The Crucible is optional.

Choose where the great hen will stand. She waits for enemies in the open and can lob eggs over walls. Gatling hens need a clear shot. Each caster can have all three summons on duty for up to 40 seconds. Right-click an ability to dismiss its own birds.

Open **Options → Mod Settings → Chickenmancy**. **Original** keeps the playtested damage. Choose **Fixed** for a straight multiplier, or **Linear** or **Custom** to reward higher psychic sensitivity. The preview shows all four hits before armour.

[Damage options](Docs/Damage.md) · [Open Methods](Docs/Open-methods.md) · [Start with one hen](Docs/First-psycast.md)

## Build or explore

Use .NET SDK 10, a local RimWorld 1.7 installation with Royalty, Harmony (2009463077), Vanilla Expanded Framework (2023507013) and Vanilla Psycasts Expanded (2842502659). The workshop root is the 294100 directory. Supply both roots, without copying a single dependency into this repository.

```powershell
dotnet build Source/Chickenmancy.csproj -c Release -p:GamePath="PATH_TO_RIMWORLD" -p:WorkshopPath="PATH_TO_294100"
python -B check.py --built
```

The resulting **Mod** folder is playable. Load Harmony first, then Core and Royalty, Framework, VPE and Chickenmancy. Use one copy. The Workshop preview is optional for a local build. Back up saves before changing mods. No migration from private test versions or safe mid-save removal is promised.

| If your goal is to… | Start here |
|---|---|
| Make your first VPE cast | [One order, one hen](Docs/First-psycast.md) |
| Understand a charge, an arc or a spinning tail | [Stage and simulation](Docs/Open-methods.md) |
| Compare costs or reproduce a failure | [Current measurements](Docs/Release-trials.md) and [earlier trials](Docs/Native-trials.md) |
| Rebuild sounds and graphics | [Asset ledger](PROVENANCE.md) |
| Prepare a patch as a coding agent | [Working agreement](AGENTS.md) |

`python -B check.py` requires only standard Python 3.10+ and checks the unbuilt checkout. Shaders require RimWorld's native renderer. Inspect the code and [licence map](LICENSE.md) before borrowing parts. The studio used OpenAI Codex for development, writing and testing, and OpenAI image generation for the frontispiece. A human directed and reviewed the production.

Portions of the materials used to create this content / mod are trademarks and / or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content / mod is not official and is not endorsed by Ludeon.
