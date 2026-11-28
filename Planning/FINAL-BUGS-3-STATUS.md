# Final Bugs 3 - status (started 2026-11-28)

Estimates are Claude work time and rough (+-50%). "Waiting" = needs an owner answer.

| # | Task | Status |
|--|--|--|
| 1-5 | Coins +50%, hero shop (coins and gems), daily, weekly, main rewards | Done |
| 6 | New level layout targets, 125 levels + Endless | Done |
| 7-8 | Hero stat bands with per-copy rolls, region penalty 7/5/10/10 | Done |
| 9 | Ads: 3 revives (30/30/60 s), shared every-2nd counter | Done |
| - | Help, terms, policy, design docs, CLAUDE.md | Done |
| - | Unity EditMode 1080/1081 (1 skipped), PlayMode 129/129 (23 on demand), shop and ads suites passed | Done |
| - | APK v0.73.144 built; commit all and push main | Done |
| - | Final parameter sheet | Presented in chat |

Open owner steps: leaderboard service redeploy and Firestore simVersions [6]; install and playtest on the phone; legal review of hero card wording; repository is still public.

## Owner decisions (2026-11-28)
- Coins +50% applies to level payout AND Endless/Time Attack; round the final total to the nearest 10. Replay = 25% of the new payout, rounded; x2 ad doubles it.
- Level targets: regions 1-5 plus Endless and Time Attack. Layout targets win over the score. Special platforms are NOT reduced. Danger-line speed stays as today; score targets become the measured values. Tune the 12 missed cells.
- Hero cards in rewards: Weekly from all open regions; Main rewards only that region's Common hero. Every region pays the same gems, power-ups and hero cards; only coins scale. Claimed goals stay claimed (game unreleased).
- Daily: keep the free ad power-up.
- Reward totals are split over existing tasks in proportion.
- Hero stats: stats clearly ordered by rarity, forgiveness 0.95 to 1.05 (changed 2026-11-28 after the early table); show the measured table and wait for OK. Region penalty values to follow from the table.
- Hero shop (i) popup shows the odds line (added).
- Hero Shop allows BOTH coins (8,000 / 24,000 / 72,000 / 200,000 / 500,000) and gems (price / 20); replaces "gems only".
- Region 5 fewer swinging gongs accepted.
- Ad revive lengths 30 s, 30 s, 60 s.
- Hero table approved (Uncommon 20.2-21.1, Rare 21.7-22.1, Elite 22.2-23.0, Legendary 23.6-23.7 launch; penalties 7/5/10/10); stats roll per copy including merges.
- Tests, commit, push and APK build run after items 7-8 finish, in one go, without asking again.
- Repository stays PUBLIC for now (legal website is served from it). Commit ALL changes to main and push origin main.
- Penalty popup: only the numbers change.
- Ads: one shared counter for paused and failed/finished exits, every 2nd.
- Delivery: commit to main, push origin/main, build an APK for testing (no phone install, no server deploy).
