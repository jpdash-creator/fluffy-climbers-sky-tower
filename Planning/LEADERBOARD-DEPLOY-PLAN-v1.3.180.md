# Leaderboard deploy plan for v1.3.180 (rules version 13)

Written 2026-12-16. **Nothing here has been run.** Each step that touches Firestore or Cloud Run is done only after the owner says go.

## Where things stand

| | Today |
|---|---|
| Store app (v1.2.167 and older) | Leaderboard **ON** (`AndroidReleaseBuild` switches it on for every AAB), sends rules version **12** |
| New app (v1.3.180) | Leaderboard **ON**, sends rules version **13** |
| Live service `fluffy-leaderboard` | Last logged revision `fluffy-leaderboard-00015-v86`, accepts **[12]** |
| Firestore `config/leaderboard` | Did not exist at the last check; if present, its `simVersions` overrides the code default. The service re-reads it every 60 s |

What differs between 12 and 13: only Endless and Time Attack layouts. Level layouts are byte-identical.

## The one rule

**Do not roll out v1.3.180 before the server accepts 13.** Otherwise every updated player gets HTTP 426 ("update the app") on every score.

And do not switch the server to 13 *only* while players are still on v1.2.167, or all of them get the same error. So the server accepts both for a while.

## What players see

| Phase | On v1.2.167, levels | On v1.2.167, Endless / Time Attack | On v1.3.180 |
|---|---|---|---|
| Today | counts | counts | refused (426) |
| After step 3, accepts [12, 13] | counts | often refused (old layout replayed on new rules) | counts |
| After step 6, accepts [13] | refused, forced update takes them to v1.3.180 | refused | counts |

## Steps

`$A` = `--project=fluffy-climbers-tower-jump --account=<owner account, as in LEADERBOARD-DEPLOY-LOG.md>`

### 0. Look before touching anything (read only)
```
gcloud run services describe fluffy-leaderboard --region=asia-south1 --format="value(status.traffic)" $A
curl https://fluffy-leaderboard-763742589585.asia-south1.run.app/healthz/
```
Write down the serving revision (it is the rollback target) and the content hash. In the Firebase console, check whether `config/leaderboard` exists and note its fields.

### 1. Test the service on the release commit
```
dotnet test Tests/LeaderboardService
```
All tests must pass.

### 2. Open the door for both versions
In Firestore, create or edit `config/leaderboard` and set **only** this field, as an array of two numbers:
```
simVersions: [12, 13]
```
Leave any other existing field alone. Do this **before** step 3: the new code defaults to [13], and without the document the deploy would lock out every current player at once.

### 3. Deploy the service from the release commit
The staging recipe in the old deploy log **no longer builds**: the refactor moved linked sources into `Assets/_Game/Core`. Verified 2026-12-16: the old file list fails with CS2001, the list below publishes cleanly.

Stage these tracked files into an empty folder, same relative paths, plus the Dockerfile from `LEADERBOARD-DEPLOY-LOG.md` step 2:
- `Tools/leaderboard_service/**` (no `bin`, no `obj`)
- `*.cs` of `Assets/_Game/Simulation`, `Assets/_Game/Content`, `Assets/_Game/Economy`
- `*.cs` of `Assets/_Game/Core/Sim` and `Assets/_Game/Core/Economy`  **(new)**
- `Assets/Resources/Content/content_manifest.json`

Then deploy with the unchanged command (deploy log, step 6), from the staged folder:
```
gcloud run deploy fluffy-leaderboard --source . --region=asia-south1 --max-instances=5 --min-instances=0 --cpu=1 --memory=512Mi --timeout=60 --concurrency=40 --allow-unauthenticated --service-account=fluffy-leaderboard-run@fluffy-climbers-tower-jump.iam.gserviceaccount.com --set-env-vars=FIREBASE_PROJECT=fluffy-climbers-tower-jump --set-secrets=LB_PID_SALT=lb-pid-salt:latest $A --quiet
```

### 4. Verify (about 15 minutes)
- `/healthz/` answers 200 and its content hash equals `contentHash` in the shipped `content_manifest.json`.
- `POST /start-run` and `GET /my-week` without a token answer 401.
- No new error lines in the Cloud Run log.
- With the **store app (v1.2.167)**: clear a level signed in; the score appears on the leaderboard.
- With **v1.3.180** (Play internal testing track): clear a level and play one Endless run; both scores appear.

If either app cannot post a score, roll back (below) before going on.

### 5. Release the app
Upload v1.3.180 to production. A staged rollout (10 percent, then 50, then 100) is safe, because the server takes both versions. Record the release as usual (`RELEASE-AAB-CHECKLIST.md`, last section) with the new Cloud Run revision in `--server-revision`.

### 6. Close the door on 12
About 7 to 14 days after the rollout reaches 100 percent, set `simVersions: [13]` in `config/leaderboard`. The forced-update card already moves remaining players to v1.3.180. Best done just after the weekly reset, Monday 00:00 UTC (05:30 IST).

### 7. Re-measure the prize entry limits
Endless and Time Attack layouts changed, so reachable crowns may have. Compare a week of real scores against Overall 250k, Regions 100k, Endless 150k (ranks 1-3 need 1.5x) and adjust in `config/leaderboard` if needed. Not a blocker for the release.

## Rollback
Takes under a minute and loses no data:
```
gcloud run services update-traffic fluffy-leaderboard --region=asia-south1 --to-revisions=<revision from step 0>=100 $A
```
The `[12, 13]` document can stay; the old service simply replays with the old rules. If v1.3.180 is already rolling out, halt the rollout in Play Console as well.

## Decisions for the owner
1. **How long to accept 12.** Recommended: 7 to 14 days after 100 percent.
2. **Endless scores from old apps during the overlap** will often be refused. Recommended: accept it, it is short. The alternative is a code change that replays 12 with the old tower rules.
3. **When to deploy.** Any time works with the overlap. A weekday morning IST is easiest to watch.
