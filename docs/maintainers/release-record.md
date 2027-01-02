# Release evidence record

[Guide](README.md) · Copy once per candidate. Use pass, fail, blocked or untested. Attach the evidence behind each pass.

## 0.12.1.0 candidate · 30 December 2026

The local stabilization/0.12.1 branch contains merge 454cf9d with parents 444cd2d and 1a992c8. GitHub branch checks matched main, test-012010 and alpha-feed to the baseline IDs below. The only merge conflict was README.md. The result retains the dashboard, artwork and Alpha guide. Recheck main before merging. Leave alpha-feed separate.

Both deadline faults were detected in disposable builds. Removing only the pack refresh failed the pack completion deadline assertion. Removing only the slot refresh failed the slot assertion. The original Windows run exposed a mixed-line-ending license fixture. The revised test normalizes line endings and still compares the full trimmed license text.

**Automated result for e41832c** · Windows release-check.ps1 -Offline passed using restored dependencies. No coverage exceptions. Repository and policy tests passed 23/23. The separate soundtrack suite passed. Its build emitted five nullable warnings in PerformanceClock.cs, CountdownChecks.cs and PreparationChecks.cs plus CS0649 in extracted Playback.g.cs. These inputs were unchanged from the baseline. Review nullable annotations before extending group start behavior. VSTest also reported an artifact directory fallback. Coverage reports were present and validated.

| Suite | Passed | Measured lines | Measured branches |
|---|---:|---:|---:|
| Timing | 32 | 53/53 | 74/74 |
| Instrumented Windows integration | 907 | 7,863/7,863 | 11,854/11,854 |
| Relay | 9/9 functions covered | 94/94 | 144/144 |
| Compiled DLL Soundcheck | 16 scenarios | Unmeasured | Unmeasured |

No release tag, upload or feed change. Native emote handling, remote rendering and restoration after real redraw require live acceptance. No saved-data changes. If the refactor regresses performance, revert the candidate through review and retest with a fresh version. Keep the 0.12.0.10 release available.

## Example from the 30 December 2026 static review

| Item | Evidence |
|---|---|
| Source | v0.12.0.10 resolves locally to 1a992c86bba9b7d81bfc11433fdc98fb642abb63. Clean test-012010 checkout. |
| Distribution | Cached origin/alpha-feed at deebc8268dfbd96006d70ae443104624df78ad3b lists 0.12.0.10 in repo.json. Its root Motif.json says 0.8.0.0. |
| Development | Cached origin/main at 444cd2d has manifest 0.8.7.0. Four commits unique to main and 24 unique to the reviewed source. Inspect both histories before merging. |
| Local checks | Source tag and manifest match. Snapshot tool exercised. No remote refresh, downloaded binary comparison, release suite or in-game certification in this review. |

## Candidate record

- Version / channel / date / owner / reviewer
- Source branch / commit / tag target / clean status / comparison with main
- Manifest / assembly / package.ps1 Alpha guard and release URL / feed version and commit
- Built ZIP digest / downloaded ZIP digest / retained source / prior known-good release
- User-visible change / changed lifecycle states / saved-data implications / updated decisions
- Timing lines and branches / integration lines and branches / relay lines, branches and functions / soundtrack suite / build log
- Unmeasured paths / specific risk / mitigation / follow-up owner
- Performer check / paired observer movement / paired observer audio / interruption and restoration
- Release decision / outstanding blockers / rollback trigger / recovery evidence

Follow RELEASING.md for rollback. Preserve the known-good package and source. Revert through review with a fresh version and repeat checks. Verify saved routines and music on disposable copies before recommending a downgrade.

## 0.12.1 Alpha distribution

The Alpha feed was updated for two-client testing in [5827ee0](https://github.com/WholeHorizon/Motif/commit/5827ee044d385f5d80e73818b147c6e4ffd72c38). Assets are pinned to 5056cd1f1b5e5747187e40bf59f5446527bf0c9e. Plugin ZIP SHA-256 is f175f5f020a8c826c8ce5a61ec98766df12eabeb9852d43a2cc7cb56eacdbde5. This was a branch-based delivery. No GitHub prerelease tag was created. Observer results remain outstanding.

## 0.12.2 development — 30 December 2026

After the 0.12.1 source merge (fdcd419), the temporaryPacks and runCheck fixtures now advance to one millisecond before expiry and exactly to expiry. They deny pack restoration or slot removal, verify that launch state is cleared while recovery remains pending, and check that retry waits until its deadline and releases the override. The Windows integration suite passed 907/907 with 7,863/7,863 lines and 11,854/11,854 branches. These checks use simulated services. The compiled Soundcheck and native two-client paths remain separate. No runtime or version changes in this increment.

## 0.12.2.0 local candidate | 30 December 2026

Local source cbf17b2. The 0.12.1 baseline reproduced three failures on disposable fixtures. Pack Soundcheck continued at expiry, expired replacement slots stayed marked ready during a failed restore, and the pack notice still reported pending cleanup after success. All three regression checks passed on the candidate.

| Suite | Result | Lines | Branches |
|---|---|---|---|
| Timing | 32 passed | 53/53 | 74/74 |
| Windows integration | 909 passed | 7,895/7,895 | 11,866/11,866 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Compiled Soundcheck | 22 passed | Separate execution | Separate execution |
| Repository and policy | 23 passed | Separate execution | Separate execution |

The soundtrack tests passed with five existing nullable warnings and one unused field warning in extracted playback code. No coverage exceptions. Verified the four staging checksums, versions and embedded archive. All 128 source inputs matched. The extracted source rebuilt and passed 22 compiled checks and 23 repository checks including the download dashboard test.

Plugin ZIP SHA-256 is c8ce43c7e4bfc68dbd617284a757706d9e4cecd9dd00240551b368389fbbb4b3. Source ZIP SHA-256 is 429083c162d97e03feddc1271833ab7e87f8f0589826dea734d698b688429fac.

Local staging only. No feed update. The generated feed uses planned release URLs. Confirm distribution URLs and refresh the checksum before any branch-based publication. Native redraw, paired audience movement and audio, and restoration in game remain open.

## 0.12.3.0 local candidate | 30 December 2026

Source ffc849f on stabilization/0.12.3. The baseline dropped the early failure after 251 events and did not retain all 301 Soundcheck hosts. Both regressions passed on the candidate. In a separate synthetic compiled-plugin run, host 109 timed out at 00:03.000 and host 216 confirmed locally at 00:12.080. Both rows survived 600 subsequent events. Audience status remained unconfirmed.

| Suite | Result | Lines | Branches |
|---|---|---|---|
| Timing | 32 passed | 53/53 | 74/74 |
| Windows integration | 910 passed | 7,951/7,951 | 11,918/11,918 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Compiled Soundcheck | 22 passed | Separate execution | Separate execution |
| Repository and policy | 23 passed | Separate execution | Separate execution |

Soundtrack checks passed with five existing nullable warnings and one extracted playback field warning. No coverage exceptions. All four staging checksums, archive versions, embedded source ZIP and 128 inputs matched. The extracted source rebuilt and passed 22 compiled plugin cases and 23 repository checks.

Plugin SHA-256 d18a5916ad2cc4232c2401b1df961a51cbc98201e7c5fd6f3bdb129883c47d1c. Source SHA-256 c31eb913d9651ce8bd7f8cd54561043eb88d32489f453a79e0e47c46c43a4aa8.

Local candidate only. Alpha remains on 0.12.2.0. Verify real replacement assignments, monitored upload activity, native emote timing and paired playback in game before claiming live results.

## 0.12.4.0 local candidate | 30 December 2026

Source 100b13f on stabilization/0.12.4. The smoke build preserved the production DLL. Binding tests rejected missing and duplicate UI hooks and a duplicate assembly header. The shipping assembly used the native timeline binding.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 911 | 7986/7986 | 11912/11912 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 25 | Separate execution | Separate execution |

Soundtrack checks passed with six existing warnings. All four checksums, archive versions, embedded source and 128 inputs matched. Extracted source rebuilt and passed 22 shipping and 25 repository checks.

Plugin SHA-256 44164d551d44e8855a67f6953e5c2c923b4d1f80a43d7840f3c5e6dcd06400c1. Source SHA-256 b8b61856c30b0f2dc9d7dea125af2ca8308a89ae9cd3c7ff26c164d89aec72f6.

Alpha remains on 0.12.3.0. Two-client XIV checks for 0.12.4.0 are pending.

## 0.12.5.0 local candidate | 30 December 2026

Source 5d977c1 on stabilization/0.12.5. A detached checkout of cdc3d6b reproduced six warnings as errors. The soundtrack suite now builds with warnings treated as errors and reported zero warnings and zero errors.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 911 | 7987/7987 | 11912/11912 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 25 | Separate execution | Separate execution |

A fresh detached checkout restored dependencies from the local NuGet cache and ran the complete Windows package checks. All four hashes, the embedded source ZIP, version fields and 128 source inputs matched. The extracted source rebuilt and passed 22 compiled plugin and 25 repository checks. This verifies functional reproduction on the same Windows host. A deterministic binary match was not tested.

Plugin SHA-256 e17fe70f76e262ec8c2f5cb848864db63e7b82324ddc638b153dbd22b297cfdb. Source SHA-256 cfe36a27d9f86ed9d4e1c427e38d91e30ac27dd3ab9d8668bdd214103165da67.

Alpha remains on 0.12.4.0. Native device loss, redraw, audience playback and restoration remain live checks.

## 0.12.6.0 local candidate | 30 December 2026

Source a82b468 on stabilization/0.12.6. Equip checks occupancy at cue time. Tests cover protected skips, overwrite, unreadable state, Remove followed by Equip, saved options, editor interaction, restoring empty slots and reverting extra footwear dyes.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 915 | 7997/7997 | 11952/11952 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 25 | Separate execution | Separate execution |

Soundtrack checks passed with zero compiler warnings. All four checksums, embedded source, versions and 128 inputs matched. The extracted source rebuilt and passed 22 shipping and 25 repository checks.

Plugin SHA-256 3079c91408b30f0055d1dcd14d407b9d25428e2c3754c6f128a43a49af42a1bc. Source SHA-256 d25784031ae092dc2ee4b594d97486f83db15d19cdab9907e22e47925ff31299.

Alpha remains on 0.12.5.0. Verify barefoot to shoes to barefoot, occupied slot protection and override with Glamourer on two clients. Check cancellation and natural completion separately.

## 0.12.7.0 local candidate | 1 January 2027

Source 7e73ac1 on stabilization/0.12.7. The disposable cache fixture reproduced 2,049 retained waveform entries on .6. The updated code trims the same case to 32 and retains all tracks in a separate 64-track active set.

The compiled DLL exercise uses one warmup and four measured half-hour schedules at 60 simulated frames per second. It delivers 2,400 cues per lane in order with four restorations. Current-thread managed allocations across 432,000 frames fell from 51,840,000 bytes on .6 to zero on .7. Loop elapsed time was 2,267.49 ms on .6, 11.45 ms in the .7 release check and 9.65 ms in the source rebuild. Timings are illustrative. Only StageCursor.Advance and WardrobeRun.Tick with synthetic callbacks are measured. The budget is under 1 MiB for the measured loop.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 915 | 8009/8009 | 11972/11972 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 25 | Separate execution | Separate execution |

Soundtrack checks passed with zero compiler warnings, including 100 decoder lifetimes followed by exclusive file access and 20 preparation and cleanup cycles. All four hashes, archive versions, embedded source and 128 inputs matched. The extracted source rebuilt and passed the cue simulation, 22 shipping and 25 repository checks.

Plugin SHA-256 5b678d4bad1c8e635484c624447f2563338936cbe896a8d05a8f4a47284a15e9. Source SHA-256 499f8a46278b4b8691ccfcb6099a6fddff4443e7f7fe047a89a75bf9306980a6.

Alpha remains on 0.12.6.0. Verify whole-process memory, frame pacing, real Glamourer calls, audio device recovery and audience playback during a live session.

## 0.12.8.0 local candidate | 1 January 2027

Source 98af601 on stabilization/0.12.8. Two disposable fixtures failed against .7. A portable restore dropped an unknown setting and a recovery conflict left a second file rolled back. Both now pass. The 23 backup cases include a stress test with 24 injected interruptions across six write positions, followed by a successful retry. Existing profile files, music and unrelated audio were checked by digest. Legacy recovery journals lack original-copy checksums. Preflight catches existing conflicts but cannot prevent concurrent edits or physical disk failures during rollback.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 919 | 8027/8027 | 11994/11994 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 144/144 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 25 | Separate execution | Separate execution |

Soundtrack checks passed with zero compiler warnings. All four hashes, archive versions, embedded source and 128 inputs matched. The extracted source rebuilt and passed the cue simulation, 22 shipping and 25 repository checks.

Plugin SHA-256 560d1affd13eaf37d60f8e5f661397655fc4a1544006d8386cc672264d3d0358. Source SHA-256 554559dca209534d6e57f87150bac87f80edaff84d19260e4a27d049f713eadc.

Alpha remains on 0.12.7.0. Verify upgrade and portable restore in a separate XIV test profile before Beta.

## 0.12.9.0 Alpha candidate | 2 January 2027

Clean Windows checkout e046f04 on stabilization/0.12.9, offline with cached dependencies. No failures or skipped tests.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 919 | 8044/8044 | 12010/12010 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 145/145 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 26 | Separate execution | Separate execution |

Soundtrack checks passed. All four hashes, manifest and assembly versions, embedded source and 128 inputs matched. The extracted source rebuilt and passed the 432,000-frame cue simulation with zero measured allocations, all 22 shipping scenarios and 26 repository checks.

Plugin SHA-256 d4962b4d928c210291fbe608172687776552c5b6645c4c8504bdca4bb3aa6b42. Source SHA-256 1264281c6d2c8939575e0c6c32e91af646c57da9081c2dbac46b4ec66046e1d4.

Local candidate only. Alpha remains on 0.12.8.0. Hold Beta while all seven [live checks](../../Motif-In-Game-Acceptance.md) await results on this candidate.

## 0.12.10.0 Alpha candidate | 2 January 2027

Clean Windows checkout 7baff77 on stabilization/0.12.10 using cached dependencies. The Spotlight regression reproduced the missing checkbox before the fix. With the fix, all four controls ignored clicks during a busy session, the changelog remained usable and the saved tour resumed.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 919 | 8048/8048 | 12010/12010 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 145/145 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 26 | Separate execution | Separate execution |

Soundtrack checks passed. All four hashes, manifest and assembly versions, embedded source and 128 inputs matched. The extracted source rebuilt and passed the 432,000-frame cue simulation, 22 shipping scenarios and 26 repository tests.

Plugin SHA-256 08563465ad943506e145f0b1b6409cfcd6f54c7f23431f34e0a0f9ff5af20555. Source SHA-256 f9816b5053c5ff9e98f5339832a61cb026598be92b8106299b55abd2148682b8.

Local candidate only. Alpha remains on 0.12.9.0. The [in-game Guided tours check](../../Motif-In-Game-Acceptance.md) is pending.

## 0.12.11.0 Alpha candidate | 2 January 2027

Clean Windows checkout e55b948 using cached dependencies. The new right-click test initially failed because the menu had no Trim dance entry. It now covers cancel, apply, saved source times, clearing, undo, an unsupported emote and the guided panel split. The first package check rejected a checklist fragment in the previous record. The file link and full rerun passed.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 920 | 8076/8076 | 12036/12036 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 145/145 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 26 | Separate execution | Separate execution |

Soundtrack checks passed. Verified four hashes, assembly and manifest versions, embedded source and 128 matching inputs. The source ZIP rebuilt and passed the 432,000-frame cue simulation, 22 shipping scenarios and 26 repository checks.

Plugin SHA-256 08092345c454e051677847626b4bf6f9717cbaa1daf43303aa4bccc9e64ec95e. Source SHA-256 062e48b6a9a82b9402eab67ce34ec8a83f4f39500a6f8b4f7cea0d05985e6141.

Local candidate only. Alpha remains on 0.12.10.0. Check timeline readability and local playback against the [in-game checklist](../../Motif-In-Game-Acceptance.md).

## 0.12.12.0 Alpha candidate | 2 January 2027

Clean Windows checkout 153f128 using cached dependencies. The first run held packaging for three uncovered branches. Added checks for missing source keys and unnamed variations. All checks passed on rerun.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 922 | 8153/8153 | 12108/12108 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 145/145 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 26 | Separate execution | Separate execution |

Verified four hashes, assembly and manifest versions, embedded source and 128 matching inputs. The extracted source rebuilt and passed the 432,000-frame cue simulation, 22 Soundcheck scenarios and 26 repository checks.

Plugin SHA-256 6ad7515dd3d87bd2cbe309286eca94afb1cfc6899947791da4222e2c44cf0c41. Source SHA-256 01143211b0e4e1496cf1c5a6a62a55a2a035157a6314e9702a954c0cfb8eb08b.

Local candidate only. Alpha remains on 0.12.11.0. Verify live preview switching, restoration and variation reuse with the [in-game checklist](../../Motif-In-Game-Acceptance.md).

## 0.12.13.0 Alpha candidate | 2 January 2027

Clean Windows checkout aaea597 using cached dependencies. The packaged reader measured 163 seconds for a paired animation previously reported as 8 seconds. Three single-animation variants retained 163.267 seconds. Regression coverage uses synthetic bytes and includes a shorter body animation and preserved manual timing.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 923 | 8168/8168 | 12130/12130 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 145/145 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 26 | Separate execution | Separate execution |

Verified four hashes, assembly and manifest versions, embedded source and 128 matching inputs. The extracted source rebuilt and passed the cue simulation, 22 Soundcheck scenarios and 26 repository checks.

Plugin SHA-256 816cb994fc2677d11d546f0c091d803f0cf215be24190911885a7b7718e9e84a. Source SHA-256 3f5f43c2f94a3190fb808513070b384daad2bf2f2acaa52e6fd0eabf9046e015.

Local candidate only. Alpha remains on 0.12.12.0. Confirm timing in XIV using the [in-game checklist](../../Motif-In-Game-Acceptance.md).

## 0.12.14.0 Alpha candidate | 2027-01-02

Clean Windows offline release check at 8e3196d. Reproduced the old warning on unrelated emotes in a disposable fixture. No failures in final checks.

| Suite | Passed | Lines | Branches |
| --- | --- | --- | --- |
| Windows integration | 924 | 8194/8194 | 12150/12150 |
| Timing | 32 | 53/53 | 74/74 |
| Relay | 9/9 functions | 94/94 | 145/145 |
| Shipping Soundcheck | 22 | Separate execution | Separate execution |
| Repository and policy | 26 | Separate execution | Separate execution |

Verified four hashes, assembly and manifest versions, embedded source and 128 matching inputs. Extracted source rebuilt and passed cue simulation, independent transfer paths, 22 Soundcheck scenarios and 26 repository checks. In-memory rebinding preserved all bytes outside the two body names and full duration for four BADDEST loops across two packs.

Plugin SHA-256 405448d1663b877876033a74f6a56e2bf575398968932614e8c57c61c5ac1dae. Source SHA-256 0df198f2277ddf427013ee39154188222e3f43467ca3ee16ade3dc27b1ca0094.

Local candidate only. Alpha remains on 0.12.13.0. Confirm mixed emotes and spare Cheer on two clients using the [in-game checklist](../../Motif-In-Game-Acceptance.md).
