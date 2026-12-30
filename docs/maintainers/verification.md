# What a passing build proves

[Guide](README.md) · Alpha 0.12.0.10

| Evidence | What it can establish | What still needs evidence |
|---|---|---|
| Tests/TimingTests.cs | Core timing behavior for tested inputs | Native timing and game frame ordering |
| integration-tests.ps1 and Integration/Subject/Subject.csproj | Instrumented Motif.cs and Core/Timing.cs with simulated dependencies | The production conditional paths, panel orchestration and real game calls |
| Experiments/Soundtrack tests | Helper behavior including clock, preparation and uploads | Full interaction of Panel.txt with the actual plugin tick |
| Tests/relay.test.cjs | Local transport cases and relay coverage | Live clients, remote connectivity and PlayerSync delivery |
| Root build.ps1 | Production compilation and asset checks | Interaction correctness on real clients |
| Motif-In-Game-Acceptance.md | Observations for the tested environment when actually performed | Other environments and unobserved clients |

The Alpha release check requires full measured timing and integration lines and branches plus relay lines, branches and functions. It also runs a separate soundtrack suite. The integration subject lacks the shipping SOUNDTRACK_LAB definition and Panel.txt. The coverage denominator therefore misses the joining code. Preserve the gates while adding a test build that includes that code.

## Candidate 0.12.1

The separate shipping suite loads Motif.dll directly, verifies its assembly version, and exercises BeginDanceCheck and AdvanceDanceCheck from Panel.txt. It supplies an actor ID, monotonic timestamps and fake validation and send callbacks. Real DanceCheck and PerformanceClock code runs. Both routes cover completion, timeout, refusal, validation failure, actor mismatch, cancellation, 301 hosts and changed plan identity. The callback boundary excludes native requests, actual Penumbra checks, music preparation and remote delivery. The fixture bypasses the plugin constructor. No shipping line or branch percentage is claimed.

## Regression backlog

These are test designs. Reconcile with existing fixtures before implementing. Use fake monotonic time, disposable files and recorded adapter responses.

| Case | Stimulus | Expected observation |
|---|---|---|
| Ready deadline | For each route, complete Soundcheck at T. Keep the performer idle. Check at T + 299,999 ms and at T + 300,000 ms in separate runs. | Ready before expiry. No launch at expiry. Restoration attempted. |
| Slow check | Advance beyond the initial ready window during a valid long check inside its extended budget. | Check can complete and earns a fresh five minutes. |
| Missing confirmation | Accept a command without changing observed emote. | No successful local confirmation or completed-list reset. Record the stopped host. |
| Redraw interruption | Lose the actor during expected redraw, then repeat after readiness. | Expected redraw can recover. Unexpected loss prevents stale launch. Verify cleanup on both routes. |
| Restore failure | Fail the first restore, then allow retry. | Pending recovery remains visible. After successful retry original paths resolve and owned temporary files are released. |
| Log format change | Supply unmatched lines and a completed upload with no paired client. | No remote success claim in either run. |
| Long show | Generate more than 250 distinct events. | The recent log rolls over. The host summary retains the first issue, latest local result and request counts. Check filtering, export and clearing separately. |

**Mutation check** — In two disposable copies of the build inputs, omit each deadline refresh separately. Each run must fail at the corresponding completion deadline. Retain a two-client check for actual rendering.

For release evidence run the trusted Windows procedure in BUILD.md and RELEASING.md. Record counts separately and attach the result to [the release record](release-record.md). The baseline audit was static. See the candidate record for executed checks.

## 0.12.4 service boundaries

The serviceAdapters journey checks that two plugin instances keep separate timeline slots, unlock answers, clocks and clipboard output. The compiled DLL check inspects the native timeline return type without calling the game. UI counts detect missing and extra matches, but a moved call can preserve the count. Review UI diffs and verify movement, audio and restoration on two live clients.
