# System map and ownership

[Guide](README.md) · Alpha 0.12.0.10 · Line numbers are navigation aids for the tagged revision. Search by symbol after edits.

| Responsibility | Start reading | What crosses the boundary |
|---|---|---|
| Plugin and game loop | Motif.cs, Tick around 442, Dispose around 9882 | Local actor state, emote ID, update timing, cancellation and teardown |
| Library and persistence | Motif.cs, SaveProfileFile, StoreSet, Legacy, CatalogFile.Save | Preferences, assignments, routines and playlists have distinct save paths. Check migration and failure fixtures before changing formats. |
| Editing and playback | Motif.cs, OpenSet, PreviewSet, StartSet, SequenceTick, Score | The editor prepares a plan. During performance the sequence uses the playhead, observed emote and monotonic time. Audio processing is a separate concern. |
| Timing | Core/Timing.cs and Tests/TimingTests.cs | Shared timing logic. Reproduce boundary cases here before introducing game dependencies. |
| Penumbra preparation | Motif.cs, PrepareSlots, PreparePacks, PackTick, RestoreLab | Resolve active paths, apply temporary changes, request redraw, recheck, restore. The collection and ticket matter during recovery. |
| Soundtrack and Soundcheck | Experiments/Soundtrack/Panel.txt, PerformanceClock.cs, SoundPreparation.cs, UploadWatch.cs | The partial plugin connects UI and tick callbacks to the soundtrack helpers. Local log activity and host confirmation are separate observations. |
| Live relay | relay/relay.cjs, relay/README.md, Tests/relay.test.cjs | Live network transport has its own tests. Keep it separate from PlayerSync file upload diagnosis. |

## What actually ships

The root build.ps1 compiles Motif.cs with SOUNDTRACK_LAB defined, Core/Timing.cs, generated assets and six source inputs under Experiments/Soundtrack. Those inputs are Compiler.cs truncated before Main, SetBank.cs, SoundPreparation.cs, UploadWatch.cs, PerformanceClock.cs and Panel.txt. The last file is production C# despite its extension. Follow the build script when classifying a file.

## Following one frame

Tick calls SoundtrackTick before polling backup state. A running backup or required reload can short-circuit the rest. The local-player path samples the emote, advances or holds the observed state, calls LabTick and then TickDanceCheck. The missing-player path has special treatment for redraw. Check the order before moving a callback. SequenceTick passes the current head, live emote and TickCount64 into the sequence and dispatches movement through RequestMovement. Elapsed time can keep moving while set time pauses or seeks.

## Refactoring sequence

1. Characterize one prepared run through both routes using the same inputs. Freeze request count, confirmation, expiration and restore outcomes.
2. Extract deadline calculations into a deterministic component. Keep native calls in the plugin. Compare traces before and after. Keep the initial slot safety limit distinct from the ready window.
3. Introduce named route and phase types behind the existing entry points. Move ownership of temporary files and restoration only after recovery tests cover interruption. Leave unrelated UI, audio and persistence alone.
4. Replace individual text substitutions with explicit interfaces as their areas change. Preserve the existing release thresholds. A smaller Motif.cs alone would not establish safer behavior.

## 0.12.1 delta

ArmCheck captures actor and time for BeginDanceCheck. TickDanceCheck forwards actor, time, ValidateCheckRequest and SendCheckedMovement to AdvanceDanceCheck. The latter owns interruption checks, redraw holds, request timing, local confirmation and deadline refresh. Validation remains ahead of dispatch. ShippingTests.cs loads these methods from the release image. Keep the private method signatures and fixture aligned.
