# Motif stabilization checklist

Baseline v0.12.0.10 · 30 December 2026 · [Audit](README.md) · [Evidence](verification.md)

## Backend improvements

Working notes for the release author. Live observations are tracked separately from automated checks.

### 0.12.14 | Alpha candidate

- Plan and monitor character paths per original emote. Identify incompatible replacements by block, time and character codes.
- Preserve native loop bytes and keep the secondary clip intact when rebinding supported two-clip Songbird files to spare Cheers.

### 0.12.13 | Alpha

- **Movement duration.** The PAP reader checks the character bone map and encoded transform count when multiple animations share a file. A shorter body loop can win over a longer accessory. Saved timing overrides remain authoritative.

### 0.12.12 | Alpha

- **Dance variations.** Named source ranges live in profile preferences and use the existing backup and recovery path. Failed writes restore the previous list. Applied ranges remain independent of later library deletions.
- **Trim controls.** A shared scrubber supports editing before preview and fine adjustments on a 30 Hz grid. Live comparison keeps the draft intact and retains measured duration for the open editor.

### 0.12.11 | Alpha

- **Dance editing.** Timeline and inspector use the same source duration lookup and trim editor. Markers follow the stored range through edits and undo without adding fields to saved sets. Guided movement panels share available width and stack on small windows.

### 0.12.10 | Alpha

- **Guided tours.** Keep the existing activity checks and show disabled controls with an explanation. Regression coverage checks that clicks preserve saved progress and Home preferences while the changelog remains usable.

### 0.12.9 | Alpha

- **Diagnostic previews.** New activity is flagged even when the event count stays at 250 or only host evidence changes. Reports count older events that have rolled off. Copy and Save preserve the displayed snapshot.
- **History protection.** Clearing both host summaries and recent events takes confirmation. Refreshing the preview cancels the pending clear.
- **Release checks.** Both compiled Soundcheck routes verify the rollover count. The [Beta checklist](../../Motif-In-Game-Acceptance.md) records live observations separately from automated results.
- **Credits.** Added Dakota F. and Genavieve D. to About.

### 0.12.8 | Alpha live testing

- **Profile migration.** Preserve unfamiliar browser.json settings through loading, saving and portable restores. Remap music paths with either slash style and ignore null entries in legacy favorites and removed lists.
- **Recovery.** Check all affected files before beginning rollback and recheck each before changing it. New journals record checksums for original copies. Older journals remain readable, without that extra integrity check.
- **Stress tests.** Interrupt portable restore before each of six writes, four times each. Verify existing catalogs, assignments, preferences and music, then retry. Test malformed journals, damaged original copies and conflicting local edits separately.

### 0.12.7 | Alpha live testing

- **Cue playback.** Stage and Wardrobe track the next cue in sorted timelines. Stage keeps its high-water mark. Wardrobe still reconstructs the outfit after a seek. Playback reuses the local and shared Wardrobe callbacks.
- **Waveforms.** Switching sets now evicts stale entries down to a target of 32 while retaining tracks needed by the active set. Unloading disposes the waveform cancellation source even if cancellation throws.
- **Resource checks.** The compiled plugin test simulates four half-hour cue schedules. Soundtrack checks exercise 100 decoder lifetimes and 20 preparation and cleanup cycles on disposable files.

### 0.12.6 | Alpha live testing

- **Wardrobe Equip.** Check live equipment when the cue fires. Skip occupied slots by default without marking the run changed. Allow an explicit override and preserve existing Replace cues and action numbers.
- **Restoration.** Recognize empty slot IDs and clear stale standard dyes when restoring an originally empty slot.

### 0.12.5 | Alpha live testing

- **Group countdowns.** The first poll can have no prior state. A full room still needs a waiting response before accepting a countdown.
- **Upload diagnostics.** Tests distinguish an unavailable log from a missing monitor. Preparation can continue without a log.
- **Playback errors.** The plugin and standalone tests now share the stop handler. A late device error belongs to the original track. A normal stop preserves any existing error.
- **Build checks.** Soundtrack compiler warnings now fail the build. No warnings were suppressed.

### 0.12.4 | Alpha live testing

- **Service adapters.** Production and test builds share playback, ownership and recovery decisions. Typed bindings select game services or fixtures for timeline slots, clocks, chat, emotes, wardrobe, dialogs, clipboard and audio devices.
- **Smoke tests.** The runner compiles its harness separately and leaves the production DLL alone. The shipping check verifies the native timeline type and checks for leaked test fields.
- **UI checks.** Missing or extra widget matches stop instrumentation before test files are generated. Regression tests cover both cases and duplicate assembly headers.

### 0.12.3 | Alpha live testing

- **Per-host evidence.** A separate summary keeps the last two runs with host activity. It survives the 250-event limit. The first problem stays visible alongside the latest local results, even after a later confirmation.
- **Assignment and dispatch.** The report pairs numeric source and host IDs for replacement slots, counts native requests and command dispatches, and separates Soundcheck, individual tests and performance cues. It retains fixed status labels rather than chat or raw errors.
- **Issue review.** Hosts with issues appear first. The issue filter affects only host rows. Refresh, copy and save use the preview. Clearing history removes the in-memory summaries.
- **Live checks pending.** Compare a long set with a paired observer. Confirm that host IDs and routes match, that early problems survive log rollover, and that upload activity is never presented as remote success.

### 0.12.2 | Alpha live testing

- **Shared performance lifecycle.** Pack and replacement slot preparation now share code for redraw, readiness, Soundcheck deadlines and starting playback. A completed Soundcheck still grants a fresh five minutes. The routes retain their distinct preparation timeouts.
- **Exact expiry.** Pack Soundcheck could request movement at the deadline. Both routes now reject new checks and late confirmations at expiry. Compiled plugin tests cover the final valid millisecond and the cutoff.
- **Isolated cleanup retries.** If Penumbra removal fails, Motif immediately clears readiness and keeps its recovery ticket and temporary animation files. It retries removal every five seconds without repeating playback shutdown.
- **Recovery feedback.** Successful retries clear the pending message and preserve the reason a set failed to start. A newer editor message takes priority.
- **Regression coverage.** Compiled Soundcheck scenarios increased from 16 to 22. Windows fixtures cover the phase sequence on both routes and repeated removal failures followed by success. See [test evidence](release-record.md).
- **Live verification pending.** Check native redraw, movement and audio with a paired observer. Test stopping and natural completion separately and verify that original animations and music return.

### 0.12.1 | Alpha live testing

- Reconciled source history while preserving artwork and the download dashboard.
- Added a compiled plugin check to the release process. Deliberately removing either route's deadline refresh failed its corresponding check.
- Added a maintainer guide, recovery runbook and release evidence record. Existing routines and preferences keep their formats.

## 0.12.1 · Maintenance candidate

- [x] Compare remote main, source tag and Alpha feed. Reconcile both histories on a review branch.
- [x] Retain the main download dashboard, badge and artwork. Preserve Alpha runtime behavior.
- [x] Link the architecture, performance runbook, decision log and release record from the repository.
- [x] Exercise both routes against the compiled DLL and add an independent release gate.
- [x] Verify the new checks reject a missing deadline reset on each route independently.
- [x] Pass Windows release checks without exceptions. See [candidate evidence](release-record.md).
- [x] Reviewed and merged in [PR #15](https://github.com/WholeHorizon/Motif/pull/15).
- [ ] Verify native redraw, emote requests, restoration and audience results with two clients.
- [x] Recorded the Alpha ZIP digest and pinned distribution revision in the [release record](release-record.md).

## Next engineering increments

- [x] 0.12.2 tests cover pack and slot expiry at the exact boundary, failed restoration, and automatic retry. See [evidence](release-record.md).

- [x] 0.12.5 · Triage five nullable warnings and one extracted playback field warning in the soundtrack project.
- [x] 0.12.2 · Characterized both preparation routes and extracted phase and deadline management.
- [x] 0.12.3 · Retain per-host evidence beyond 250 events. Keep remote results unknown without an observer.
- [x] 0.12.4 · Replace fragile source substitutions incrementally. Start with service adapters and expected anchor counts.
- [x] 0.12.5 · Reassess risk and verify the candidate builds from a clean checkout. See [evidence](release-record.md).

### Remaining risks after 0.12.5

1. **Audience playback and restoration.** Highest priority for live testing. Exercise pack and slot routes on two clients. Confirm the observer sees movement and hears music after redraw, then check restoration after both cancellation and natural completion.
2. **Audio device loss.** Automated checks cover callback ownership. Verify a real device change during playback and a subsequent restart.
3. **Test drift.** UI counts can miss a relocated call. Review changed widget locations alongside fixtures. The clean build used cached dependencies on the development machine. Independent machine verification remains useful.

Update the checkboxes in the same change as the work. Attach evidence to the release record. A candidate passing automated checks does not complete in-game acceptance.
