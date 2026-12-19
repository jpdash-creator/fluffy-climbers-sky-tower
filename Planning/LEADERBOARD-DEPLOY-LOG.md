# Leaderboard service deploy log (2026-11-12)

Owner approved: deploy now, public Cloud Run endpoint (service checks Firebase ID tokens itself), max 5 instances. The app feature flag stays OFF. Account jpdash.creator@gmail.com, project fluffy-climbers-tower-jump (763742589585), region asia-south1. Every gcloud call used `--project=fluffy-climbers-tower-jump --account=jpdash.creator@gmail.com` (shown as $A); no `gcloud config set`.

1. Local checks: `dotnet build Tools/leaderboard_service --artifacts-path <scratch>`; `FLUFFY_ROOT=E:\Code\fluffy-climbers-sky-tower dotnet test Tests/LeaderboardService --artifacts-path <scratch>`: 30 passed, 0 failed.
2. Build context staged in a scratch folder: `Tools/leaderboard_service` (no bin/obj), the `*.cs` of `Assets/_Game/{Simulation,Content,Economy}` (77 files, same relative paths), `Assets/Resources/Content/content_manifest.json`, and this Dockerfile (no secrets, keystores or google-services.json):
```
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Tools/leaderboard_service/LeaderboardService.csproj -c Release -o /app
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet","FluffyClimbers.LeaderboardService.dll"]
```
3. `gcloud services enable secretmanager.googleapis.com $A` (only new API; Cloud Run source deploy also created the Artifact Registry repo `cloud-run-source-deploy`).
4. Secret: 32 random bytes from python `secrets.token_urlsafe(32)` written to a temp file, then `gcloud secrets create lb-pid-salt --replication-policy=user-managed --locations=asia-south1 --data-file=<temp> $A`; temp file deleted. Value never printed.
5. Runtime identity:
```
gcloud iam service-accounts create fluffy-leaderboard-run --display-name="Fluffy leaderboard Cloud Run runtime" $A
gcloud projects add-iam-policy-binding fluffy-climbers-tower-jump --member=serviceAccount:fluffy-leaderboard-run@fluffy-climbers-tower-jump.iam.gserviceaccount.com --role=roles/datastore.user --condition=None $A
gcloud secrets add-iam-policy-binding lb-pid-salt --member=serviceAccount:fluffy-leaderboard-run@fluffy-climbers-tower-jump.iam.gserviceaccount.com --role=roles/secretmanager.secretAccessor $A
```
6. Deploy (from the staged folder):
```
gcloud run deploy fluffy-leaderboard --source . --region=asia-south1 --max-instances=5 --min-instances=0 --cpu=1 --memory=512Mi --timeout=60 --concurrency=40 --allow-unauthenticated --service-account=fluffy-leaderboard-run@fluffy-climbers-tower-jump.iam.gserviceaccount.com --set-env-vars=FIREBASE_PROJECT=fluffy-climbers-tower-jump --set-secrets=LB_PID_SALT=lb-pid-salt:latest $A --quiet
```
Result: revision `fluffy-leaderboard-00001-zhn`, 100 percent traffic, URL https://fluffy-leaderboard-763742589585.asia-south1.run.app
7. Smoke (curl, no Firestore writes): `GET /healthz/` 200 `{"ok":true,...}` (plain `/healthz` returns Google's 404 page: the run.app front end reserves it, use the trailing slash); `POST /start-run` no token 401; with a fake Bearer 401; `GET /my-week` 401; `POST /admin/tick` 401 (LB_ADMIN_KEY unset).

Not done: Cloud Scheduler tick (needs LB_ADMIN_KEY secret), `config/leaderboard` seeding (defaults come from config.default.json), real-token test, Firebase Auth Play Games provider, client work.
Redeploy after ANY simulation, generator, hero table or manifest change (same commit as the release).

## Pending owner steps (2026-11-22): Final Change 1. Nothing was deployed for it.
The release that carries Final Change 1 needs all of these, in this order, before the leaderboard is used with it (the closed-testing release AAB has the leaderboard ON):
1. **Redeploy** one new Cloud Run revision of `fluffy-leaderboard` from the release commit (same command as step 6). It carries: the new speed rule (steps every 30 s), the crown bonus 0 / 5 / 10 / 15 / 25 percent, the special levels (regenerated level files, golden hashes and content manifest), the top 3 rule for Endless and Time Attack slots (`SlotDoc.runs`, `SlotMath`), the new answers of `/submit-run` and `/my-week`, and rules version 2. It also carries the two pending revisions of 2026-11-17 below. No new env, secret, composite index or rule.
2. **Firestore `config/leaderboard`:** set `simVersions` to `[2]` (the defaults in `LeaderboardRules.cs` and `config.default.json` already say 2). Version 1 apps then get HTTP 426 (update the app).
3. **Old weekly data cannot be converted** (the crown formula inputs changed): delete the open week's `weeks/*` documents, or switch at a Monday 00:00 UTC.
4. **Re-measure the three entry limits** (Overall 250,000, Levels 100,000, Endless 150,000; ranks 1 to 3 need 1.5 x) with the new rules and write them to the code defaults, `config.default.json` and `config/leaderboard` before `leaderboard.enabled` is switched on for players.
5. Run `dotnet test Tests/LeaderboardService` on the release commit first (it includes `TopRunsTests`).
Details: `Planning/LEADERBOARD-DESIGN.md`, last section.

## Pending redeploy (2026-11-17): POST /delete-my-entries
New endpoint for Settings > Reset progress (see LEADERBOARD-DESIGN.md, last section). Needs a new Cloud Run revision of `fluffy-leaderboard` (same command as step 6). No Firestore rules, indexes, env or secret change. Until deployed the app keeps the wipe queued (`leaderboardWipePending`) and retries.

## Pending redeploy (2026-11-17): POST /sync-breakdown and breakdown deletion
New endpoint `POST /sync-breakdown`, `breakdown` field in `GET /my-week?slots=1`, and `/delete-my-entries` now also removes `weeks/*/breakdowns/{uid}`: one new Cloud Run revision of `fluffy-leaderboard` (same command as step 6; the shared `BreakdownMerge.cs` and `LeaderboardSave.cs` are linked from Assets/_Game/Economy). ALSO deploy the Firestore TTL policy: `firebase deploy --only firestore:indexes` (new fieldOverride `breakdowns.expireAt` ttl). No rules change, no composite index, no env or secret change. Same revision also carries the earlier `/delete-my-entries` change.

## Pending owner steps (2026-11-23): Final Change 2. Nothing was deployed for it.
Applies on top of the Final Change 1 steps above (do them once, from the release commit that carries both):
1. **Redeploy** the Cloud Run service from the release commit: the hero tables (`HeroTable.cs`, `HeroVariants.cs`, `HeroRolls.cs`), per-copy powers and the region penalty are compiled into it, and a replay needs the SAME tables the phone used (a variant index means another stat set after the hero rebuild).
2. **Firestore `config/leaderboard`:** set `simVersions` to `[3]` (code default, `config.default.json` and `LeaderboardConfig.SimVersion` already say 3). Version 2 apps get HTTP 426 and their queued runs are dropped by the phone (final answer).
3. Read `Planning/LEADERBOARD-REVIEW-2026-11-23.md` (findings and the entry-limit recommendation) before `leaderboard.enabled` is switched on.

## Rules version 4 (Final Changes 5 and 6, 2026-11-25), NOT deployed
`LeaderboardConfig.SimVersion`, `Limits.SimVersions` and `config.default.json` say 4 (19 new platforms, nine special level types, Moving platform fix, new level layouts and Rival Race ghost paths). Owner steps: redeploy `fluffy-leaderboard` from the release commit, set `simVersions` to `[4]` in Firestore `config/leaderboard`, re-measure the prize entry limits. Version 3 apps then get HTTP 426.

## Deployed 2026-11-27 (owner approved in chat): rules version 4, build v0.71.138
Revision `fluffy-leaderboard-00010-qbg`, 100 percent traffic (previous: `fluffy-leaderboard-00009-j8d`). Source commit e34e8bd, same staging and command as step 6. `dotnet test Tests/LeaderboardService`: 113 passed. Smoke: `/healthz/` content hash equals the shipped manifest (f8530c45...), unauthenticated calls answer 401, no error log lines. Covers the pending items above: rules version 4, `/delete-my-entries`, `/sync-breakdown`, profile upsert on submit, `/v1/save`.
No Firestore `config/leaderboard` document exists, so `simVersions` comes from the deployed defaults. Still open: `firebase deploy --only firestore:indexes` (TTL for breakdowns and saveBackups), publish the POLICY.md/TERMS.md wording, re-measure prize entry limits.

## Rules version 5 (Region 3 funnel removed), NOT deployed
Owner Final Bugs 2 (2026-11-27): the Undertow Pad is a plain platform (no water funnel, no slowing column). Platform layouts are unchanged; the replay physics differs and the Rival Race ghost of `lvl_003_13` was re-baked (level file and its golden hash changed; rebuild the content manifest, which the build does before every player build, before deploying so the service and the app hold the same content). Sky Hoops ring positions follow the physics: the shipped base layouts are identical, a few attempt-seed layouts of `lvl_003_08` / `_17` place rings differently. `LeaderboardConfig.SimVersion`, `Limits.SimVersions` and `config.default.json` say 5. Redeploy `fluffy-leaderboard` from the release commit (same command as step 6); there is no Firestore `config/leaderboard` document, so the deployed defaults apply. Version 4 apps (v0.71.138) then get HTTP 426.

## Deployed 2026-11-27 (owner approved in chat): rules 4 and 5
Revision `fluffy-leaderboard-00011-kx6`, 100 percent traffic (previous: `00010-qbg`). Working tree of Final Bugs 2 (not yet committed), content hash e8cda644..., 113 service tests passed. `simVersions` [4, 5]: phones on v0.71.138 keep counting (no APK was built; drop 4 with the next release). A v0.71.138 Region 3 run that used the old funnel, or level 3-13, may be refused as a mismatch.

## Deployed 2026-11-27 (owner approved, Final Bugs 2 fixes): commit 7a6413a
Revision `fluffy-leaderboard-00012-d4m`, 100 percent traffic (previous: `00011-kx6`). Content hash 650ca4fb... (lvl_001_15 new seed), `simVersions` [4, 5] kept, `/healthz/` ok. v0.71.138 runs on lvl_001_15 or the changed Region 3 physics may be refused as a mismatch.

## Checked 2026-11-27 (release v0.72.142)
Service revision `fluffy-leaderboard-00012-d4m` at 100 percent, content hash 650ca4fb...; Firestore rules equal firestore.rules; 6 composite indexes READY; the 7 TTL policies (including breakdowns and saveBackups) are ACTIVE, so the earlier open item "firebase deploy --only firestore:indexes" is done.

## Rules version 6 (hero rules and level layouts, 2026-11-28), NOT deployed
New hero stat ranges and roll pools (`HeroTable.cs`, `HeroVariants.cs`), region penalty 7/5/10/10, new level layouts of regions 1 to 5. `LeaderboardConfig.SimVersion`, `Limits.SimVersions` and `config.default.json` say 6 only: runs of versions 4 and 5 cannot be replayed on the new data and get HTTP 426. Owner steps: rebuild the content manifest, redeploy `fluffy-leaderboard` from the release commit (same command as step 6; there is no Firestore `config/leaderboard` document, so the deployed defaults apply), re-measure the prize entry limits.

## Deployed 2026-12-02 (owner approved in chat): rules 9, release v0.76.148
Revision `fluffy-leaderboard-00013-w9x`, 100 percent traffic (previous: `00012-d4m`). Source commit 58530b02, same staging and command as step 6. `dotnet test Tests/LeaderboardService`: 124 passed. Smoke: `/healthz/` content hash c5a357b5... equals the shipped manifest, `/start-run`, `/submit-run`, `/my-week` without a token answer 401, no error log lines. `simVersions` [9] from the deployed defaults (no `config/leaderboard` document). Still open: re-measure the prize entry limits.


## Deployed 2026-12-07 (owner approved in chat): rules 11, release v0.79.155
Revision `fluffy-leaderboard-00014-c5r`, 100 percent traffic (previous: `00013-w9x`). Source commit 2cf12326, same staging and command as step 6 (17 service files, 103 game `.cs` files, the shipped manifest, Dockerfile). `dotnet test Tests/LeaderboardService`: 124 passed. Rules 11 = Quick Fixes 1 and 2 (calmer narrow dart, mirror leaf and jelly; 2 u wind petal, thorn bush, sandcastle step, jelly wobble; dizzy spores, spore pop, pinwheel gust from 3 u); `simVersions` [11] comes from the deployed defaults (no Firestore config document), so v0.76.148 clients (rules 9) now get HTTP 426. Smoke: `/healthz/` content hash 460e45e1... equals the shipped manifest `contentHash`, `/start-run`, `/my-week`, `/admin/tick` and a fake Bearer answer 401, no error log lines.

## Deployed 2026-12-10 (owner approved in chat): rules 12, production release v1.0.159
Revision `fluffy-leaderboard-00015-v86`, 100 percent traffic (previous: `00014-c5r`). Source commit 18849e43, same staging and command as step 6 (17 service files, 104 game `.cs` files, the shipped manifest, Dockerfile). Rules 12 = Quick Fixes 3 (pagoda ridge, dragonfly dart, mirror leaf from 3 u); older clients get HTTP 426. Smoke: `/healthz/` content hash 6c42fa08... equals the shipped manifest `contentHash`, unauthenticated `/start-run` and `/my-week` answer 401.

## Deployed 2026-12-16 (owner approved in chat): rules 13, release v1.3.180
Revision `fluffy-leaderboard-00016-q2x`, 100 percent traffic (previous and rollback target: `00015-v86`). Source commit fd878b7c. Before the deploy, Firestore `config/leaderboard` was created with `simVersions` [12, 13], so v1.2.167 players keep posting while v1.3.180 rolls out; set it to [13] 7 to 14 days after the rollout reaches 100 percent (`LEADERBOARD-DEPLOY-PLAN-v1.3.180.md`, step 6).

**Staging changed:** besides the folders in step 2 above, the build context must contain the `*.cs` of `Assets/_Game/Core/Sim` and `Assets/_Game/Core/Economy` (the refactor moved linked sources there; without them the build fails with CS2001). 140 files including the Dockerfile. Deploy command unchanged (step 6).

Verified: `/healthz/` content hash cab81036... equals the shipped manifest `contentHash`; `/start-run`, `/my-week` without a token, `/my-week` with a fake Bearer and `/admin/tick` answer 401; no error log lines on the new revision. Owner confirmed on 2026-12-16 that a real signed-in score was recorded. Still to do: `simVersions` [13] later, re-measure the prize entry limits.

## Deployed 2026-12-17 (owner approved in chat): rules 14, release v1.4.183
Revision `fluffy-leaderboard-00017-d68`, 100 percent traffic (previous and rollback target: `00016-q2x`). Source commit 26879d38, staging of 2026-12-16 (140 files including the Dockerfile), deploy command unchanged. Before the deploy, Firestore `config/leaderboard` `simVersions` was set to [12, 13, 14]; version 13 runs replay with the old Rival Race paces. Verified: `/healthz/` content hash cab81036... equals the shipped manifest; `/start-run`, `/my-week` without a token, `/my-week` with a fake Bearer and `/admin/tick` answer 401; no error log lines on the new revision. Not yet verified: a real signed-in score from v1.4.183. Still to do: drop 12, later 13 (`LEADERBOARD-DEPLOY-PLAN-v1.4.183.md`, step 6), re-measure the prize entry limits.


## Deployed 2026-12-19 (owner approved in chat): rules 15, release v1.5.185
Revision `fluffy-leaderboard-00018-c2q`, 100 percent traffic (previous and rollback target: `00017-d68`). Source commit 6f09d2a0, staging of 2026-12-19 (143 files including the Dockerfile; the manifest copy is the repo one, without the temporary release flag), deploy command unchanged. Before the deploy, Firestore `config/leaderboard` was set (REST PATCH with the owner account) from `simVersions` [12, 13, 14] to [12, 13, 14, 15] and got `overallEntryLimit` 85000, `levelsEntryLimit` 75000, `endlessEntryLimit` 11000 (no limit fields existed before, so rollback = [12, 13, 14] and delete the three fields). `dotnet test Tests/LeaderboardService`: 156 passed. Rules 15 = failed level runs count their crown (best of slot); versions below 15 keep the old rule.
Verified: `/healthz/` content hash `4ceeafe2098b634513fce53e75d38d2b3adce7d982af0da3a1392ccb185ba932` (the old live value was cab81036...) equals the shipped manifest `contentHash`; `/start-run`, `/submit-run` and `/my-week` without a token answer 401; no error log lines in the first 15 minutes. NOT yet checked (needs devices): a real score from v1.4.183 (version 14) and a failed-level crown from the v1.5.185 internal track build.
Release rule: the v1.5.185 AAB (leaderboard ON) may be rolled out only now that this revision serves 100 percent.

Release status 2026-12-19: v1.5.185 was approved by Google and rolled out to players after this deploy. Owner decision: keep `simVersions` [12, 13, 14, 15] for now; cleaning it up (drop 12, 13, 14 when no old app versions remain, ideally just after a weekly reset) is planned for January 2027.
