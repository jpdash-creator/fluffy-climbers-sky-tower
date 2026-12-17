# Leaderboard deploy plan for v1.4.183 (rules version 14)

Written 2026-12-17. **Steps 0 to 3 and the automated part of step 4 were run on 2026-12-17** (revision `fluffy-leaderboard-00017-d68`, see the deploy log). Open: the real-score checks of step 4, and steps 6 and 7.

## Where things stand

| | Today |
|---|---|
| Store app v1.2.167 | Leaderboard ON, sends rules version **12** |
| Store app v1.3.180 (released 2026-12-17) | Leaderboard ON, sends rules version **13** |
| New app v1.4.183 | Leaderboard ON (opt-in), sends rules version **14** |
| Live service `fluffy-leaderboard` | Revision `fluffy-leaderboard-00016-q2x` (commit fd878b7c) |
| Firestore `config/leaderboard` | `simVersions` **[12, 13]** (logged 2026-12-16) |

What differs between 13 and 14: only the Rival Race ghost pace. The new service replays a version 13 run with the old paces, so v1.3.180 players keep posting. Content is unchanged (content hash `cab81036...`, same as the live service).

## The one rule

**Do not roll out v1.4.183 before the new service is live and the server accepts 14.** Otherwise every updated player gets HTTP 426 on every score.

## Steps

`$A` = `--project=fluffy-climbers-tower-jump --account=<owner account, as in LEADERBOARD-DEPLOY-LOG.md>`

### 0. Look before touching anything (read only)
```
gcloud run services describe fluffy-leaderboard --region=asia-south1 --format="value(status.traffic)" $A
curl https://fluffy-leaderboard-763742589585.asia-south1.run.app/healthz/
```
The serving revision is the rollback target (expected `00016-q2x`). Read `config/leaderboard` in the Firebase console and note its fields.

### 1. Test the service on the release commit
```
dotnet test Tests/LeaderboardService
```
125 tests passed on 2026-12-17.

### 2. Open the door for all three versions
In Firestore `config/leaderboard` set **only** this field:
```
simVersions: [12, 13, 14]
```
Do this **before** step 3: the new code defaults to [14].

### 3. Deploy the service from the release commit
Stage these tracked files into an empty folder, same relative paths, plus the Dockerfile from `LEADERBOARD-DEPLOY-LOG.md` step 2:
- `Tools/leaderboard_service/**` (no `bin`, no `obj`)
- `*.cs` of `Assets/_Game/Simulation`, `Assets/_Game/Content`, `Assets/_Game/Economy`
- `*.cs` of `Assets/_Game/Core/Sim` and `Assets/_Game/Core/Economy`
- `Assets/Resources/Content/content_manifest.json`

This list was staged from commit 09ac5df3 on 2026-12-17 and `dotnet publish` succeeded.

```
gcloud run deploy fluffy-leaderboard --source . --region=asia-south1 --max-instances=5 --min-instances=0 --cpu=1 --memory=512Mi --timeout=60 --concurrency=40 --allow-unauthenticated --service-account=fluffy-leaderboard-run@fluffy-climbers-tower-jump.iam.gserviceaccount.com --set-env-vars=FIREBASE_PROJECT=fluffy-climbers-tower-jump --set-secrets=LB_PID_SALT=lb-pid-salt:latest $A --quiet
```

### 4. Verify (about 15 minutes)
- `/healthz/` answers 200 with content hash `cab81036...`.
- `POST /start-run` and `GET /my-week` without a token answer 401.
- No new error lines in the Cloud Run log.
- With the **store app (v1.3.180)**: clear a level; the score appears.
- With **v1.4.183** (Play internal testing track): join the boards, clear a normal level and win a Rival Race (region 1, level 12); both scores appear.

If either app cannot post a score, roll back before going on.

### 5. Release the app
Upload v1.4.183 to production. A staged rollout is safe. Record the release (`RELEASE-AAB-CHECKLIST.md`, last section) with the new Cloud Run revision in `--server-revision`.

### 6. Close the door on the old versions
- 7 to 14 days after v1.3.180 reached 100 percent: drop 12, `simVersions: [13, 14]`.
- 7 to 14 days after v1.4.183 reaches 100 percent: drop 13, `simVersions: [14]`.

Best done just after the weekly reset, Monday 00:00 UTC (05:30 IST).

### 7. Watch
While 13 and 14 are both accepted, Rival Race scores against the old fast ghost and the new slow ghost share the same boards. Re-measure the prize entry limits after a week of version 14 scores.

## Rollback
Under a minute, no data lost:
```
gcloud run services update-traffic fluffy-leaderboard --region=asia-south1 --to-revisions=<revision from step 0>=100 $A
```
Then set `simVersions` back to [12, 13]. If v1.4.183 is already rolling out, halt the rollout in Play Console.
