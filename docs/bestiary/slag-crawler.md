# 24. Slag Crawler

<p>
<img src="slag-crawler-design.png" width="49%" alt="Slag Crawler: design picture">
<img src="slag-crawler-in-game.png" width="49%" alt="Slag Crawler: mock-up of the look in the game, not built">
</p>

**Left:** the design. The tell: glows brighter, then bites. **Right: a mock-up, not built.** A rough model placed in a real screenshot of the game, at its proposed size beside the hero.

A low, wide beast of cooling rock with glowing cracks. *Theme: Cinder Halls.*
- **Numbers:** 22 HP, speed 2.0 (3.0 in lava), damage 5 to 7, reach 1.2, every 60 (warning 14), notices at 7.
- **Element:** fire (proposed, not yet agreed); what it can cross is in [terrain and elements](../bestiary.md#terrain-and-elements).
- **Decision:** how do I keep it away from the lava?
- **Attack and tell:** wades out, glows brighter, bites. Under half health it goes back and heals 3 HP a second.
- **Beat it:** draw it out, get between it and the lava, finish it on stone.
- **Room:** **lava pools; it lives in them.** **Needs:** lava, and a **home ground** behaviour (M).
- **Art:** easy to make ourselves: a low shape like the Coffer, posed by script.

[← Ash Hound](ash-hound.md) · [How to read a sheet](../bestiary.md#how-to-read-a-sheet) · [All monsters](../bestiary.md#at-a-glance) · [Drowned Clutcher →](drowned-clutcher.md)
