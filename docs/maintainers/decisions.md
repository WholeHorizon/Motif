# Architecture decision log

[Guide](README.md) · Retrospective observations are reconstructed from source. Proposed changes await review.

## 001 · Distinguish local confirmation from observer evidence

**Observed at v0.12.0.10.** RequestMovement can return true on command dispatch. Panel.txt logs a local result. UploadWatch explicitly leaves server acceptance unknown. A support report needs separate fields for each observation. A single green delivery indicator would hide where evidence stops. Revisit if a supported per-client receipt becomes available. Even a receipt would leave rendering to verify.

## 002 · Give performers a fresh window after Soundcheck

**Observed at v0.12.0.10.** Both routes use PreparedWindowMs. A completed Soundcheck resets the corresponding deadline. This allows a long check without consuming the performer's remaining ready time. Temporary overrides can remain active longer. Preserve the cleanup paths. If the duration becomes configurable, define when a settings change takes effect and test both routes against the same clock.

## 003 · Make shipping orchestration independently testable

**Partially implemented in 0.12.1.** The first step exercises the compiled plugin directly with a fake clock input and service callbacks. The remaining proposal is to extract one coordinator for the Soundcheck lifecycle and compile the same source in production and tests. Keep the two route adapters until evidence shows their behavior can be combined. An alternative is to compile the complete plugin with all host dependencies simulated. That covers more wiring but increases fixture maintenance. Keep the compiled DLL gate when extracting it. Reconsider if defects continue at the UI boundary.

## 004 · Identify release source by an immutable revision

**Proposed.** Treat a verified tag target and recorded commit as the starting point for reproducing an Alpha. Record the binary digest and feed revision separately. Review commits unique to each branch before reconciling main. Avoid resetting main or rebuilding from the distribution branch by assumption. This adds a small release step and makes rollback reviewable.

## New decision template

Number and title · status and date · decision owner · problem · alternatives · chosen behavior · trade-offs · evidence and test · revisit trigger · supersedes.
