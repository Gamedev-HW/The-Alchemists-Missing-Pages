# Q2 - Laws of the Cauldron

**Question:** How many explosions does a player who skips the Laws of the Cauldron cause in each level?

Bot: ApprenticeBot that skips the laws (guesses each pair's order, learns from explosions), 8 runs per level.

| Level | Laws | Recipes | Explosions per level: avg (min-max) | Brews per recipe: avg (min-max) | Fizzled brews | Completed |
| --- | --- | --- | --- | --- | --- | --- |
| Easy | 1 | 2 | 0.5 (0-1) | 1.25 (1-2) | 0 | 8/8 |
| Medium | 3 | 2 | 1.88 (0-3) | 1.94 (1-3) | 0 | 8/8 |
| Hard | 6 | 2 | 4.5 (1-6) | 3.25 (1-4) | 0 | 8/8 |

**First answer:** average explosions per level without reading the laws: Easy 0.5, Medium 1.88, Hard 4.5.
- With the laws read there are none (Q3 checks it), so every explosion here is the price of skipping them.
- A rise from level to level means the number of laws per level (1, 3, 6) makes the laws matter more as it should.

_Game time per frame: 0.03 s. Times are game seconds._
