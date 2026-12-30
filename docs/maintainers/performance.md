# Prepared performance and incident runbook

[Guide](README.md) · Alpha 0.12.0.10

## Diagnose a host in 0.12.3

Open Settings > Support > Diagnostics and refresh. Look for the assigned host in the newest run first. Use **Show only hosts with issues** to narrow the host rows. Copy and Save preserve the displayed snapshot. The event list is independent of the filter.

- Check the source ID and assigned host. Counts are by host for the whole run, including repeat attempts. If the host was remapped, the heading describes its latest mapping. The first issue retains the route at the time of failure.
- Compare Soundcheck, individual testing and actual performance. An accepted request is not a confirmation. A repeated cue can already be active without another request. The latest cue and first issue can legitimately disagree after a retry.
- Compare the paired observer's movement and audio independently. Local upload attempts may be absent for cached files. No remote status can be inferred from this report.
- Save before reloading. HostRun keeps two nonempty runs, keyed by numeric game host ID. The 250-event queue rolls independently. Clear history resets both stores.

## Changes in 0.12.2

PerformanceLifecycle in Motif.cs owns the phase and deadline values. The numeric phase identifiers below remain compatible with the soundtrack adapter. BeginDanceCheck and AdvanceDanceCheck both check expiry before a prepared route can send another movement. A check without a prepared route has no preparation deadline.

RestoreLab ends playback ownership once and clears readiness. While a redirect ticket remains, LabTick calls AttemptRestore with the original collection and the current monotonic time. Failed retries retain the journal and postpone the next attempt by five seconds. Successful removal allows file release and redraw. Only the pending recovery notice is replaced. A successful removal does not establish what another client saw.

## Locate the transition

| Route | Applying | Redraw | Ready | Running | Deadline |
|---|---|---|---|---|---|
| Replacement slots in PairMode | 10 | 11 | 12 | 14 | slotLimit |
| Prepared packs | 20 | 21 | 22 | 23 | labDue |

The numeric states are labPhase values. Phase 13 also serves the A-B-A slot test. Phase 0 can coexist with pending restoration. Confirm lab.Applied and recovery status before declaring cleanup complete.

- **Slots.** PrepareSlots checks consent, collection, idle state, host eligibility and compatible paths. It binds alternate animations to hosts and records temporary files. Motif.cs around 4331 starts a 120-second limit. Around 4370, PairMode reaching ready extends it to at least five minutes from that point. Starting the paired run sets slotLimit to long.MaxValue. The 120-second value alone does not prove a regression.
- **Packs.** PreparePacks sets phase 20. PackTick checks resolved paths and music readiness, requests redraw and waits before phase 22. It expires readiness at now >= labDue. Start rechecks PackTick before entering 23. Check the selected and winning Penumbra paths when these disagree.
- **Soundcheck.** Panel.txt in BeginDanceCheck (formerly ArmCheck) budgets the five-minute window plus ExtraTimeMs. AdvanceDanceCheck requests each host through SendCheckedMovement and RequestMovement. A completed list refreshes the relevant deadline to five minutes from completion. Record a stopped check separately. Never assume it earned that refresh.
- **Recovery.** RestoreLab stops watching, resets checks, releases relevant playback state and attempts restoration. Check the original collection, outstanding redirects and generated files. If restoration is pending, follow the Movement Lab recovery status before retrying. Preserve diagnostic evidence and the recovery ticket. Avoid manually deleting the preparation folder.

## Performer sees the replacement, observer sees vanilla

1. Capture the version, route, run number, set time, host ID and cue index. Save the report promptly. The recent log keeps 250 events and suppresses repeated identical adjacent messages within one second. Per-host rows survive rollover.
2. Verify source selection and resolved path locally. Check host assignment after spare selection. Compare the same host in individual test, Soundcheck and performance. A working direct Penumbra test is useful control evidence.
3. Inspect RequestMovement. An unlocked host or disabled fallback takes the native branch. A locked host with fallback enabled needs a valid command. A command sent still requires local confirmation. Record missing, requested and confirmed separately.
4. Compare UploadWatch for that file. Waiting, sending, ended and unavailable describe local evidence. A changed PlayerSync log format can remove this evidence. An ended attempt leaves server acceptance unknown.
5. Ask a paired observer to identify the movement at that cue and report audio separately. Compare a known-good host in the same session. If the observer differs, preserve both observations and repeat one variable at a time. Local evidence cannot identify the remote root cause by itself.
6. After stop, check restoration. For a repeatable failure, add a sanitized fixture to the closest suite and record the live acceptance case.

### Incident record

Build / route / run / elapsed time / set time / cue / expected host / observed host / native or command / winning path label / upload state / performer result / observer movement / observer audio / restoration result / last known good / single changed variable / next experiment.

Use aliases and relative labels. Remove personal paths, names, room keys and unrelated logs before sharing.
