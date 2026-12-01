# Final Bug 5, item 3: platform behaviour (owner decisions 2026-12-01)

| Region | Platform | Change |
|--|--|--|
| 1 | Clover Swap | Both stay exactly on one row and pass through each other (one drawn in front), no vertical arc, continuous, 2 s per swap. A lone clover (no pair fits) must not move vertically: slide left-right on the row. |
| 1 | Dewdrop Mirror Leaf | Dash and stop: 0.3 s dash of 1.5 to 3 u (5 to 10 u/s), 0.4 s stop, repeating, random targets in the free row. |
| 1 | Dragonfly Dart | Darts 12 u/s in BOTH directions, 0.5 s rest at the ends, always faces the way it flies. |
| 1 | Seesaw Leaf | Same logic as today, tilt about 15 degrees and slide 4.5 u/s. |
| 2 | Sprout Lift | Vertical only: never diagonal or circle. |
| 2 | Spore Pop | Own cycle 1.5 s (flat 0.3 s, swollen 0.4 s, pop; the rest calm). |
| 2 | Fog Puff Drift | Stronger slow plus look: inside, sideways as today AND the fall and the rise are slowed (fall at most 4 u/s); bigger cloud filling the whole zone; hero tinted while inside. |
| 5 | Incense Mist Bank | Same as Fog Puff Drift. |
| 5 | Bamboo Water Tipper | Own 1.5 s cycle all the time: fill 0.9 s, tip 0.3 s (pushes a hero standing on it, 6 u/s as today), right itself 0.3 s. Fix the view bug that left the picture "full" for ever. |
| 3 | Surf Boost Wave | Moves only: no bobbing and no shaking. Remove the picture's rocking. |
| 3 | Turtle Shuttle | No change (left-right only is wanted). |
| 3 | Kelp Tangle | Really drifts 1 u sideways each way and bobs 0.3 u; the hero rides it. |
| 4 | Taffy Stretch | Cycle 2x faster (1.75 to 3.25 s); taffies next to a wall are moved in so they can stretch. |
| 4 | Pinwheel Gust | The wheel really rotates, about 2 turns/s (cut from the existing art, no paid generation); push 6.5 u/s, column +-1.4 u. Reduced motion: no rotation animation. |
| 4 | Caramel Magnet | Icon 1.6 u wide, solid, in front of the platform (behind the hero), gentle size pulse (off with reduced motion); pull 5 u/s. |
| 4 | Sugar Glass Ledge | Ends crack after 0.15 s, re-form after 1.2 s. |

No paid image generation. No code-drawn cues on platforms (CUX-7); the hero tint and cloud size for Fog and Mist are the owner's explicit choice.
