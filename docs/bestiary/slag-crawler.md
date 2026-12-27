# 24. Slag Crawler

<p>
<img src="slag-crawler-design.png" width="49%" alt="Slag Crawler: design picture">
<img src="slag-crawler-in-game.png" width="49%" alt="Slag Crawler: screenshot of it in the game">
</p>

**Left:** the design. The tell: glows brighter, then bites. **Right:** a real screenshot of the game.

A low, wide beast of cooling rock with glowing cracks. *Theme: Cinder Halls.*
- **Numbers:** 22 HP, speed 2.0 (3.0 in lava), damage 5 to 7, reach 1.2, every 60 (warning 14), notices at 7. In `data/levels/balance.cfg`.
- **Element:** fire; what it can cross is in [terrain and elements](../bestiary.md#terrain-and-elements).
- **Decision:** how do I keep it away from the lava?
- **Attack and tell:** wades out, glows brighter, bites. Under half health it goes back and heals 3 HP a second, until whole. It goes to the nearest free spot in lava out of a sword's way (no stone on any side or corner), and on the way bites only a hero who is in its way (in reach and nearer the lava than it is).
- **Beat it:** draw it out, get between it and the lava, finish it on stone.
- **Room:** **lava pools; it lives in them.** **Needs:** lava, and a **home ground** behaviour (built).
- **Art:** our own, modelled and posed by script (`tools/sprites/slag_crawler.py`).

[← Ash Hound](ash-hound.md) · [How to read a sheet](../bestiary.md#how-to-read-a-sheet) · [All monsters](../bestiary.md#at-a-glance) · [Drowned Clutcher →](drowned-clutcher.md)
