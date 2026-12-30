# Motif 0.8.0 Alpha checklist

## Before publication

- [ ] Verify the [Windows release checks](BUILD.md) on the candidate and the three GitHub Actions jobs on the new repository.
- [ ] Check a clean install and rehearse a profile upgrade, interrupted save and restore using disposable copies. Confirm saved sets and music links survive a reload.
- [ ] Run the [two-client acceptance checks](Motif-In-Game-Acceptance.md), including a disconnect and restoration of normal speed.
- [ ] Review licenses, contributor guidance, credits and private reporting. Confirm branch protections when available.
- [ ] Follow the [release process](RELEASING.md). Verify public downloads and checksums before publishing the opt-in feed.

## After launch

Review reports of data loss first. Track unmeasured behavior separately from automated coverage. Evaluate [future coverage proposals](Contribution-Standards-DRAFT.md) against real regressions.

## Technical debt

- [x] Centralize Motif diagnostics and provide a readable support report.

  Route structured events through the existing Dalamud `IPluginLog` service and keep a bounded, in-memory history of recent Motif events. Use a per-run identifier, elapsed time, set position, severity, component, action and result. Keep repeated frame events out of the history.

  Cover preparation, Soundcheck, soundtrack start and stop, cue retries, Wardrobe, redraw requests, interruptions and restoration. Distinguish a request from a confirmed result. Mark listener playback as unknown unless independently confirmed.

  In **Settings → Diagnostics**, let users preview, copy, save or clear a plain-text report with the Motif version, relevant API versions, layout and playback mode. Users decide whether and where to submit it. Never automatically upload reports or include raw Dalamud logs.

  Build reports from approved fields only. Exclude character names, chat text, design and song names, paths, room keys, credentials and raw exception messages. Test with synthetic sensitive values, repeated failures, simultaneous cues and a failed export. Verify that logging failures cannot interrupt playback or restoration and retain full measured line and branch coverage.

## 0.12 planning

- Group choreography with shared routines and distinct performer roles.
- Stage Positioning alongside group choreography. Investigate optional per-performer offsets and restoring starting positions. Keep ordinary routines usable without a positioning plugin.
