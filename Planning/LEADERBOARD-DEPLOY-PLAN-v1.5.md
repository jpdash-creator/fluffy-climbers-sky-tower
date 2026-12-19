# Leaderboard deploy plan for v1.5 (rules version 15: failed level runs count)

Written 2026-12-19 (owner decision 2026-12-19). **EXECUTED 2026-12-19: steps 0 to 4 (automated part) done, revision `fluffy-leaderboard-00018-c2q`, see `LEADERBOARD-DEPLOY-LOG.md`.** Open: the real-score checks, step 6 (close the door) and step 7 (watch). Code state: `LeaderboardContract.SimVersion` 15, `LeaderboardContract.FailedLevelRunsFromVersion` 15, service default and `config.default.json` list the versions, 156 service tests pass (2026-12-19, after the limits and prize-coin change).

## What changes
- A LEVEL run that ends without the goal is replayed and checked exactly like a completed one (ticket, replay, claim compare of floors, ticks, score, crown). From version 15 it counts its crown for its (level, setting) slot: best crown of the slot per week, failed or completed alike; a lower run never replaces a higher one.
- Versions below 15 keep the old rule: a failed level run answers `counted:false, reason:"level_not_completed"` (old apps never send them).
- Version 15 replays the same as 14 (same Rival Race pace table). Endless and Time Attack are unchanged. The content hash CHANGES (the manifest was regenerated for the new prices and rewards): the live service shows `cab81036...`, the new manifest and the service built from it show `4ceeafe2098b634513fce53e75d38d2b3adce7d982af0da3a1392ccb185ba932`. The hash is only reported by `/healthz/`, replays do not depend on it.
- The client must send `simVersion` 15 (it reads `LeaderboardConfig.SimVersion`) and no new field: the claim is the same four numbers.

## Where things stand (before)
| | |
|---|---|
| Store app v1.4.183 | sends rules version 14 |
| Live service | revision `fluffy-leaderboard-00017-d68` at 100 percent traffic (read 2026-12-19 18:xx: this is the rollback target) |
| Firestore `config/leaderboard` | `simVersions` [12, 13, 14] |

## The one rule
**Do not roll out the v1.5 app before the new service is live and accepts 15.** Otherwise every updated player gets HTTP 426 on every score.

## Steps
`$A` = `--project=fluffy-climbers-tower-jump --account=<owner account, as in LEADERBOARD-DEPLOY-LOG.md>`

### 0. Look first (read only)
```
gcloud run services describe fluffy-leaderboard --region=asia-south1 --format="value(status.traffic)" $A
curl https://fluffy-leaderboard-763742589585.asia-south1.run.app/healthz/
```
Note the serving revision (rollback target) and the `config/leaderboard` fields in the Firebase console.

### 1. Test on the release commit
```
dotnet test Tests/LeaderboardService
```
156 passed on 2026-12-19.

### 2. Open the door (BEFORE the deploy)
Firestore `config/leaderboard`, set only: `simVersions: [12, 13, 14, 15]` (the new code default is [15]; without this field edit, 12 to 14 would be refused after the deploy).

### 3. Deploy
Stage the same files as `LEADERBOARD-DEPLOY-PLAN-v1.4.183.md` step 3 (service, Simulation/Content/Economy `*.cs`, Core/Sim and Core/Economy `*.cs`, content manifest, Dockerfile from the deploy log; note `Assets/_Game/Economy/LeaderboardContract.cs` changed), then:
```
gcloud run deploy fluffy-leaderboard --source . --region=asia-south1 --max-instances=5 --min-instances=0 --cpu=1 --memory=512Mi --timeout=60 --concurrency=40 --allow-unauthenticated --service-account=fluffy-leaderboard-run@fluffy-climbers-tower-jump.iam.gserviceaccount.com --set-env-vars=FIREBASE_PROJECT=fluffy-climbers-tower-jump --set-secrets=LB_PID_SALT=lb-pid-salt:latest $A --quiet
```

### 4. Verify
- `/healthz/` 200, content hash `4ceeafe2...` (new; the old live value was `cab81036...`); `/start-run`, `/my-week` without token 401; no new error log lines.
- v1.4.183 (version 14): clear a level, score appears; a failed level run posts nothing (as before).
- v1.5 build (internal track): fail a level after earning floors; the crown appears in My week, the Levels board and Overall; fail again lower: no change; clear it higher: slot grows.
If an app cannot post, roll back.

### 5. Release the app
Upload v1.5 (record per `RELEASE-AAB-CHECKLIST.md`, last section, with the new revision in `--server-revision`).

### 6. Close the door later
7 to 14 days after v1.5 is at 100 percent: `simVersions` [14, 15], then [15] once 14 is gone (best just after the weekly reset, Monday 00:00 UTC). Drop 12 and 13 sooner (open from the v1.4.183 plan).

### 7. Watch
Prize entry limits (owner 2026-12-19, measured in `LEADERBOARD-LIMITS-2026-12-19.md`): Overall 85,000, Regions 75,000, Endless 11,000, ranks 1-3 keep 1.5x (127,500 / 112,500 / 16,500). The code defaults and `config.default.json` carry them. Re-check after the first live week of version 15 scores.

**OWNER STEP (not executed): update the Firestore document `config/leaderboard` as part of this deploy:** `overallEntryLimit` 85000, `levelsEntryLimit` 75000, `endlessEntryLimit` 11000 (`topThreeFactorPercent` stays 150). The live document wins over the code and JSON, so the old values stay in force until this is done. Each closed week freezes the limit it used.

## Rollback
```
gcloud run services update-traffic fluffy-leaderboard --region=asia-south1 --to-revisions=<revision from step 0>=100 $A
```
Then set `simVersions` back to [12, 13, 14] and halt the app rollout in Play Console. Crowns already counted from failed runs stay in the slots (they are valid best-of-slot values); a removal would need a manual weekly rebuild, not planned.


## Prepared on 2026-12-19 (nothing deployed)
- Staging folder (143 files incl. Dockerfile, built and `dotnet publish`ed locally without errors, bin/obj removed afterwards): `D:\claude\temp\claude\s\120766201428\scratchpad\lb_stage`. It holds the service, the game `*.cs` (Simulation, Content, Economy, Core/Sim, Core/Economy) and the regenerated manifest. If the working copy changes before the deploy, restage it (the same script was used; list in this plan, step 3).
- gcloud: `E:\dev-tools\google-cloud-sdk\bin` (put it on PATH), active account `jpdash.creator@gmail.com`, project `fluffy-climbers-tower-jump`.
- Step 0 was run (read only): serving revision `fluffy-leaderboard-00017-d68` at 100 percent, `/healthz/` ok, week key 2026-12-14, content hash `cab81036...` (old).
- New prize coins: Levels and Endless ranks 4 to 10 pay 4,500 coins (was 3,000) in `LeaderboardContract`; the service uses the same table.
- Order on release day: 1 Firestore `simVersions` [12,13,14,15] and the three entry limits (`overallEntryLimit` 85000, `levelsEntryLimit` 75000, `endlessEntryLimit` 11000); 2 deploy from the staging folder with the command in step 3; 3 verify (step 4, hash must be `4ceeafe2...`); 4 only then roll out the v1.5 AAB.
