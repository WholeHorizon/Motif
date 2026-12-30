# Motif stabilization checklist

Baseline v0.12.0.10 · 30 December 2026 · [Audit](README.md) · [Evidence](verification.md)

## 0.12.1 · Maintenance candidate

- [x] Compare remote main, source tag and Alpha feed. Reconcile both histories on a review branch.
- [x] Retain the main download dashboard, badge and artwork. Preserve Alpha runtime behavior.
- [x] Link the architecture, performance runbook, decision log and release record from the repository.
- [x] Exercise both routes against the compiled DLL and add an independent release gate.
- [x] Verify the new checks reject a missing deadline reset on each route independently.
- [x] Pass Windows release checks without exceptions. See [candidate evidence](release-record.md).
- [x] Reviewed and merged in [PR #15](https://github.com/WholeHorizon/Motif/pull/15).
- [ ] Verify native redraw, emote requests, restoration and audience results with two clients.
- [ ] Record the approved release digest, immutable tag and distribution revision after approval.

## Next engineering increments

- [x] 0.12.2 tests cover pack and slot expiry at the exact boundary, failed restoration, and automatic retry. See [evidence](release-record.md).

- [ ] Triage five nullable warnings and one extracted playback field warning in the soundtrack project.
- [ ] 0.12.2 · Characterize the full lifecycle before extracting phase ownership.
- [ ] 0.12.3 · Retain per-host evidence beyond 250 events. Keep remote results unknown without an observer.
- [ ] 0.12.4 · Replace fragile source substitutions incrementally. Start with service adapters and expected anchor counts.
- [ ] Before feature work resumes, reassess risk and verify a clean checkout can reproduce the current candidate.

Update the checkboxes in the same change as the work. Attach evidence to the release record. A candidate passing automated checks does not complete in-game acceptance.
