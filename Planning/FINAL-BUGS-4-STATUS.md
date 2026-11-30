# Final Bugs 4 - status (started 2026-11-30)

Estimates are Claude work time and rough (+-50%). "Waiting" = needs an owner answer.

| # | Task | Status | Est. left |
|--|--|--|--|
| 1 | Gradual width/gap, new targets, narrow art widths | Done, final tests passed | - |
| 2 | One reusable pause / game-over pop-up, revive rules, ads on retry | Done, final tests passed | - |
| 3 | Platform behaviour, all regions | Done, final tests passed | - |
| 4 | Narrow special art | Done: 65 new pieces, approved (Unity import at final tests) | - |
| 5 | Hero change (Legendary 23.0, one 0.95-1.05 limit) | Done; 138 hero tests passed after the limit change | - |
| 5b | Still gameplay background | Done (region 5 softened) | - |
| 6 | End-to-end tests | Done: Not-ranked box fixed; PlayMode 137/0, EditMode 1086/0, on-demand 26/0 | - |
| 7 | Laptop run (125 levels, 5 settings, region Common hero) | Done: 1225 of 1225 runs solved | - |
| 8 | CLAUDE.md, version bump, commit all to origin main, push | Done: pushed 0df4f530 (v0.74); old copies removed | - |
| 9 | Build APK | Done: v0.74.145 (22:06), not installed (owner installs it) | - |

All tasks done. Owner steps: redeploy the leaderboard service, Firestore simVersions [7] and maxRevives 500, legal review, phone playtest.

## Owner decisions (2026-11-30)
- Revive (ad and gem) on every game-over pop-up in every mode EXCEPT One Life levels (server rules must change).
- Level-complete results pop-up stays as it is.
- Levels 1-3: width 6 stepping down to 4 within the level (no new art).
- "Gradual": gap grows a little every row; width stays for a block of rows then steps down once, never back up.
- Ads: every 2nd exit, 60 s minimum gap, a blocked ad stays pending (not thrown away).
- Pop-up shows reason, floors, stars, coins, time. No close X. Results pop-up unchanged.
- Revive: Wall touch continues with rule on; Rings/Rival rewind about 10 floors; Time Attack "Time up" +30 s.
- Revived runs count for records, including time and pace records.
- Endless/Time Attack: one long ramp, never easier again.
- Plain platforms ramp gradually; specials nearest allowed size; paint narrower art for wide specials.
- Movers: visible and acting by 4 rows early, never stop. About half of movers share a row; Clover pair, Crystal ball, Beetle, circle/diagonal movers are always alone. Vertical movers may go diagonal/circular.
- R1: Clover non-stop swapping; Crystal random targets, changing speed, full row; Dragonfly fast dart and normal glide back; Beetle and drifting ledge full free row, same speed; Hives randomly vertical/diagonal/circular; others unchanged.
- R2: slippery much more slide; squish pulses, charge 0.5 s; sprout always vertical/diagonal/circle; puff higher jump + slow fall; orbit keep; dizzy visible swirl; spore pop every 2.5 s by itself; teeter tips left/right; fog bigger+stronger AND carries hero.
- R3: surf stronger AND moves across row; clam higher launch; raft bobbing AND drifting, still sinks; turtle full row short pauses; kelp sways; puffer every 2 s harder; jelly pulses; pier faster wider; undertow drags to one side; foam slippery in 0.8 s, slicker; drifting full row; blinking, sandcastle unchanged.
- R4: Sticky next platform close (next row or same row); Sprinkler bigger jet every 1.5 s; Floss slow glide fall with steering; Ice more slide; Fizz vent wider; Candy bowl strong pull; Jelly always shaking; Pinwheel and magnet visible always and stronger; taffy, belt, scoop, glass unchanged.
- R5: Mist cloud bigger, drifting, stronger; Lantern always floating (vertical/diagonal/circle); Flick platform slides while waiting; Koi clearly higher jump; Ridge stronger slide; Scroll rolls all the time; Torii unchanged; Tipper 1 s and harder; Swing plank full row and faster; Mallet and Log faster and bigger.
- Narrow art: generated image A for bamboo flick / koi (R5) and seesaw (R1); 60 credits used (balance 11,550).
- Owner: no separate repo copies; work in the main repo, otherwise stay sequential.
- Final stage: end-to-end tests, then a laptop run of every level of all 5 regions with ONLY that region's Common hero, then commit all to origin main (push), then build the APK.
- Narrow art approved (all 63); cut scroll half-roll and scoop melted poses (free).
- Background (owner): gameplay shows ONE still picture of the region's three (far/mid/near), random every attempt, levels + Endless + Time Attack; walls/platforms unchanged; region 4 skips the near picture.
- Region 5 backgrounds get a stronger soft veil. Laptop run = headless, all 125 levels, all 5 settings, region Common hero.
- Results 'Not ranked' box fix approved. Commit the regenerated test report files. Remove the two old worktree folders after commit and push.
- Legendary: stats unchanged; its home forgiveness upper limit alone becomes 1.07 (others 0.95-1.05).
- Later: Legendary launch lowered to 23.0 (home limit stays 1.07).
- Latest: the home limit is back to 1.05, the same 0.95-1.05 rule for every rarity (no stat change).
