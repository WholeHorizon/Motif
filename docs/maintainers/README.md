# Motif maintainer guide

**Baseline Alpha 0.12.0.10 · 30 December 2026 · static review of WholeHorizon/Motif at 1a992c86bba9b7d81bfc11433fdc98fb642abb63**

See the [running list of backend improvements](roadmap.md) for release planning.

Start here when a show fails or you inherit a release. The audit below describes the tagged snapshot. Check the [living roadmap](roadmap.md) and [candidate evidence](release-record.md) for subsequent work. Refresh the evidence before relying on it for a later build.

## First ten minutes

1. Identify the installed version and channel. From a trusted checkout, run `pwsh -NoProfile -File ./docs/maintainers/tools/Show-MotifSnapshot.ps1 -Repo . -Ref HEAD` to inspect the current commit. Substitute a release tag to inspect an older version. This reads committed files. WorkingTreeEntries always refers to the active checkout.
2. Compare the source tag, manifest and feed. A mismatch can be expected during development. Resolve it before reproducing a released bug. The tool never fetches. Verify remote refs separately when freshness matters.
3. Read [the system map](architecture.md) for code ownership, [the performance runbook](performance.md) for live failures, or [the evidence matrix](verification.md) for test scope. Use [the decision log](decisions.md) when changing behavior.
4. In the source tree read AGENTS.md, CONTRIBUTING.md and BUILD.md. Use a disposable profile. Follow RELEASING.md for distribution and Motif-In-Game-Acceptance.md for real clients. Motif-Wiki.md is performer guidance. Sync.md describes a historical simulator. Use relay/README.md for the live relay.

## Six-month risk register

These are forecasts based on code inspection. They do not establish that a defect occurred.

| Priority | Likely regret | Evidence | First action and completion test |
|---|---|---|---|
| 1 | A passing release misses a failure between redraw and Soundcheck | The shipping panel and integration subject have different source inputs | Exercise the shipping orchestration with fake time and service boundaries. A deliberately broken deadline reset must fail the test. |
| 2 | A fix starts from obsolete source | Cached main, feed and source tag differ | Record the authoritative source commit beside every binary. A second developer can locate and build the correct source from the installed version. |
| 3 | A cancellation restores only part of a performance | Two preparation paths use shared fields and different deadlines. Recovery can remain pending after phase zero. | Capture lifecycle tests before extracting state. Simulate restore failure followed by retry, and verify the original collection and files. |
| 4 | Local success is mistaken for audience success during support | UploadWatch reads local log text. The report retains 250 events. | Preserve a compact per-host summary across the full run. Reproduce with an observer and a long event stream. |
| 5 | A harmless rename silently changes the test fixture | 66 textual Replace call sites in integration-tests.ps1 | Check expected match counts for dangerous substitutions first. Then inject a clock and movement interface. A changed anchor must fail loudly. |

## Keep the guide current

The change author updates a linked page in the same PR when behavior, ownership, integrations or build inputs change. The reviewer checks one referenced method against the diff. The release owner attaches [a release record](release-record.md) to each candidate and verifies recovery evidence. Every fourth release, walk one incident from the installed version back to the test and close or re-rank one risk. Archive dated records. Keep the current map short.
