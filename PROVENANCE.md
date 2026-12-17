# Asset ledger

Psycast Studio directed this work with OpenAI Codex. Code, writing, choreography, shaders and sound design were made with AI assistance. See the [licence boundaries](LICENSE.md). No game textures, reference concept sheets, third-party audio files or compiled dependencies are supplied here.

| Input | Output and method |
|---|---|
| [Frontispiece](Art/Frontispiece.png) | Original OpenAI image generation. An ivory hen in a gold astronomical diagram above a ruined academy. The title belongs to the illustration. The static player preview is a 1024 × 576 indexed PNG made from this master. |
| [Insignia](Art/Insignia.cjs) | Studio vector drawing for Boom and the Yard background. Run `node Art/Insignia.cjs Build/Icons` with sharp 0.35.6 available. Keep the supplied textures as the comparison reference. |
| Clutch.png and Whorl.png | Original studio icons from earlier performances, retained at shipping resolution. Run [Clutch](Art/Clutch.cjs) and [Whorl](Art/Whorl.cjs) with the same output argument as Insignia to reproduce the other two icons. |
| Mod/Shaders | The bodies, eggs, flashes, tail fans and feather flights are drawn at runtime. The adapted world-space shader interface retains afbqwer's MIT notice. |
| Audio/Score.py | Daybreak studio noise synthesis for Peck, Land and Rake. |
| Audio/Foley.py | Moult cloth, wing, wind, pressure, eggshell and wetness synthesis. |
| Audio/Flutter.py and Audio/Breathe.py | Later rotary and large-hen performances, using the common noise and envelope functions in Foley. |
| Voice.cs and the sound definitions | References to in-game poultry calls, resolved from a player's installation. Other one-shots use the supplied procedural recordings. |

## Reproduce the one-shots

From the project root, run `python -B Audio/Rebuild.py Build/Listen` with NumPy and an unused output directory. This makes samples in isolation and compares each WAV and float master byte for byte. The 37 float masters are raw little-endian mono 32-bit float at 48 kHz. The shipped files are mono 16-bit PCM at the same rate. Keep the generator and the sample together. Floating-point and FFT implementations can vary. Compare decoded waveforms before replacing an asset.

The original sessions also adjusted the sound definitions. The shipped XML is authoritative for pitch, level, voices and use of native calls. The generator replay checks the audio assets. It never samples RimWorld, never edits the installed game and never needs a login.

The preview and demonstration film are prepared separately. Gameplay capture rights and third-party assets remain with their owners. No synthetic substitute for a native playtest is included.
