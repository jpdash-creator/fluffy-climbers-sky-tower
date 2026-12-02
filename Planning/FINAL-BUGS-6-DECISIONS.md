# Final Bug 6: owner decisions (2026-12-02)

1. **One special per row, all regions** (levels, Endless, Time Attack, every generator path): a row holds at most ONE special platform, main or side; every other platform in that row is plain. A Clover Swap pair counts as one special and no other platform shares its row. The level table (Planning/FINAL-BUGS-5-TABLE.md) stays: share of all platforms.
2. Platforms:
   - R1 Bee Hive Lift and R5 Lantern Lift: vertical or diagonal, about half each, never a circle.
   - R2 Dizzy Spores: remove the spinning cloud overlay (the 1 s input lock stays; the painted platform stays).
   - R2 Fog Puff Drift and R5 Incense Mist Bank: cloud zone AND drawn cloud 1.6 u wide and 1.6 u high; effects (slow rise, capped fall, tint) stay.
   - R3 Surf Boost Wave: stays in place (no travel); push 35 u/s2.
   - R3 Sinking Raft: stays in place; keeps sink and spring-back; no drift, no bob.
   - R3 Kelp Tangle: does not move (no drift, no bob, no picture rocking); the 0.6 s jump lock stays.
   - R4 Pinwheel Gust: wheel back to its painted size (about 1.1 u; the scale formula in SpecialPlatformFx is inverted); rotation and push stay.
   - R4 Caramel Magnet: icon 0.9 u wide; pulse, placement and pull stay.
   - R5 Bamboo Flick: does not slide; flick stays.
3. Sizes:
   - Sour Sprinkler burst drawn 1.2 u wide, about 2.3 u tall (push zone unchanged).
   - Clam Shell Pad: the same open height (about 1.3 u) at every width (art re-cut from existing art, no paid generation, no non-uniform scaling; owner approves a contact sheet).
   - Keep as they are: shelter roofs, Sea Foam heap, Torii, gongs, Mallet.

Notes: stationary former movers keep today's mover-row layout rules (least change). Regeneration and a leaderboard rules version 9 are needed.
