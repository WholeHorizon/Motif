## What changed for users?

## Tests and reproduction steps

Include the pre-fix failure where applicable. Identify in-game or two-client checks separately.

## Saved data and rollback

For changes to storage, upgrades or playback, explain how to recover from an interruption. Describe what survives a reload and how you verified it on a disposable profile.

## Coverage and exceptions

List affected components, unmeasured paths and any requested exception with mitigation and follow-up.

- [ ] Included tests for every component with new or modified code, including refactors
- [ ] Covered the expected result and a failure or boundary condition, with a regression case for each fix
- [ ] Reported before and after line and branch counts for affected suites, or explained any unrun checks
- [ ] Reviewed warnings and relevant test results
- [ ] Updated documentation and attribution where needed
- [ ] Removed identifying details and secrets from evidence

## Maintainer handoff

- [ ] Link affected [lifecycle and decision notes](../docs/maintainers/README.md) or explain why behavior is unchanged.
- [ ] Separate measured coverage, compiled DLL scenarios and paired observations.
- [ ] Update the stabilization checklist and recovery evidence where relevant.
