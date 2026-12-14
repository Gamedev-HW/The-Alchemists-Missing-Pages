# Q1 - Pour speed

**Question:** What pourSpeed lets a player with a normal reaction time stop inside the silver band 85-95% of the time?

Silver band: 0.4 to 0.62 of the gauge. The game's pourSpeed now: 0.3. Bot: ApprenticeBot, 20 pours per row; it presses STOP one reaction time after the liquid reaches the band.

| Player | Reaction time (s) | pourSpeed | In the band | Too much | Level reached: avg (min-max) |
| --- | --- | --- | --- | --- | --- |
| focused (PC) | 0.25 ± 0.05 | 0.3 | 100% | 0% | 0.49 (0.47-0.51) |
| focused (PC) | 0.25 ± 0.05 | 0.45 | 100% | 0% | 0.52 (0.48-0.55) |
| focused (PC) | 0.25 ± 0.05 | 0.6 | 100% | 0% | 0.57 (0.5-0.62) |
| focused (PC) | 0.25 ± 0.05 | 0.75 | 60% | 40% | 0.6 (0.5-0.67) |
| focused (PC) | 0.25 ± 0.05 | 0.9 | 20% | 80% | 0.65 (0.57-0.75) |
| casual (phone) | 0.35 ± 0.1 | 0.3 | 100% | 0% | 0.52 (0.46-0.57) |
| casual (phone) | 0.35 ± 0.1 | 0.45 | 95% | 5% | 0.56 (0.46-0.64) |
| casual (phone) | 0.35 ± 0.1 | 0.6 | 60% | 40% | 0.61 (0.5-0.68) |
| casual (phone) | 0.35 ± 0.1 | 0.75 | 25% | 75% | 0.67 (0.58-0.77) |
| casual (phone) | 0.35 ± 0.1 | 0.9 | 5% | 95% | 0.75 (0.6-0.96) |

**First answer:**
- focused (PC): up to pourSpeed 0.6 it stays at least 90 % in the band.
- casual (phone): up to pourSpeed 0.45 it stays at least 90 % in the band.
- A speed where the focused player always hits but the casual one sometimes misses keeps the pour a small skill.

_Game time per frame: 0.03 s. Times are game seconds._
