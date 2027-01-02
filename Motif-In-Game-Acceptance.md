# Motif 0.12.14 Alpha | In-game acceptance

## Beta readiness

Use a disposable profile for upgrade and recovery. Record the exact build on both clients, date, route, playback channel, expected outcome, actual outcome and any diagnostic run and host numbers. Keep the performer and observer results separate. Mark a row passed only after testing it on this candidate. Record blocked cases and failures with steps to reproduce. Leave private identifiers out of shared notes.

| Scenario | Performer check | Independent check | Status |
| --- | --- | --- | --- |
| Pack replacements | Soundcheck, start, interrupt and stop | Observer sees each assigned dance, hears music and confirms restoration | Pending |
| Slot replacements | Repeat with two dances sharing one emote and let the set finish | Observer confirms both transitions, audio and cleanup | Pending |
| Wardrobe | Start barefoot, equip shoes, protect an occupied slot, override it and restore | Observer sees the intended item and dyes, then bare feet. Check early stop and natural end | Pending |
| Device loss | Disconnect the test output while paused and muted in separate runs | Check position, reconnect and restart without skipping a song | Pending |
| Venue session | Repeat several sets, large library changes and preparation cycles over two hours | Compare frame pacing and memory at start and end. Check audience playback and cleanup after the final set | Pending |
| Upgrade and rollback | Follow the Alpha upgrade rehearsal below on a copy | Reopen restored routines and compare music, cues, settings and bookings | Pending |
| Diagnostic handoff | Leave a preview open, cause a new event, copy, refresh and save | Verify the earlier copy is stable. Cancel a clear, then confirm it and check saved files remain | Pending |

Repeat replacement tests with SFX / Enhanced and BGM / Jingle. Compare Dance Only against the same movements. Include Emote Bypass where available. Treat unexpected loss of data, incorrect audience playback or incomplete restoration as reasons to hold promotion until investigated.

## Mixed emote replacements

- Run Soundcheck and Run Set with both BADDEST versions (Songbird and Popoto Step) in both orders alongside two replacements for another emote with different character paths. Check transfer details and uploads.
- Repeat with a different Songbird first to force a spare Cheer. Verify movement, props and audio on performer and observer for the full loop. Stop mid-block and confirm restoration on both clients.
- Try incompatible replacements on the same emote. Check that the warning identifies the block, time and character codes before playback.

## Movement duration

Check a paired character and accessory animation. Compare the detected duration with the live loop and a newly inserted block. Verify an existing manual duration remains intact until you choose **Use detected duration** and **Save changes**. Check a single-animation pack for comparison.

## Dance variations

1. On a disposable profile, open Trim dance before previewing. Drag both handles, seek, step each edge and check the 250 ms minimum. Check a long loop and a block with an unknown duration.
2. Start preview from idle. Switch between **Loop original** and **Loop selection** at 50% and 100%, including in Mini. Check that the cut stays intact, the full source plays from zero and the selection restarts at In. Release the pose and verify restoration.
3. Save a named variation, cancel and reload Motif. Load the section into a second set with the same source. Verify that the first set is unchanged, that a different linked dance on the same emote has a separate list and that an incompatible shorter loop refuses the range.
4. Apply and save the second set. Delete the variation after checking **Keep**. Reopen the set and confirm its saved range still plays. Check a disposable profile backup and restore with a saved variation.

## Trim dance

1. In a disposable set, select one movement and right-click another supported dance. Choose **Trim dance**, change the start and cancel. Confirm both blocks are unchanged.
2. Apply a shorter range. Compare the preview and local playback with the times shown on hover and in the movement panel. Reopen through both entry points and check the same times after saving and reopening the set.
3. Zoom out, scroll through a clipped block and resize the studio. Check the amber marker, label clearance, equal columns and stacked layout. Check that unsupported emotes explain why trimming is unavailable.
4. Clear the range, undo and redo. Check the marker follows the saved range and the next dance still starts as expected.

## Guided tours

Open **Settings > Help & Updates** during playback. Check that all four tour controls are visible and disabled with an explanation. Open and close the changelog, stop playback and check that the explanation clears and tour controls work again. Verify a paused tour still resumes at the saved step.

## Emote Bypass compatibility

- Test a locked movement with a registered game command and a compatible command handler. Confirm the command works manually. Turn compatibility on in Playback, prepare replacements, test individually, run Soundcheck and perform. Verify one command per locked request and compare assigned host IDs with local confirmations and a paired observer.
- Confirm an unlocked spare wins when available. Disable compatibility and reprepare. Check locked spares stay out of the plan. With the handler unavailable, verify the manual test and Soundcheck report an unconfirmed request and never claim success.

## Replacement animations with a paired observer

- Use two different linked dances sharing an emote. Include Bomb Dance (#109) as a temporary host when available. Establish the observer's baseline with the same mod in Penumbra.
- In Dance Only and again with a PlayerSync soundtrack, enable **Watch PlayerSync animation uploads** before preparing. Compare each Soundcheck emote with the observer's view during Soundcheck and the set. Record the actual host ID, route and activity. Repeat with cached files and observation off. No upload event alone proves a failure or success.
- Restore after a stop and after a natural ending. Verify temporary copies disappear, original animations and music are unchanged, and observation stops.

All checks start unverified. Record pass, fail or blocked for each row, along with the build, date, Windows playback device, installed sync plugins and any timing offset. Use a disposable profile and two consenting testers. Keep character names, paths, room codes and host keys out of shared screenshots.

## Set up a repeatable show

1. With Motif unloaded, copy the entire configuration folder, including Music, somewhere outside the active profile. Use the test copy only. Keep the original untouched.
2. Use two demo tracks, two different dances and a short lead-in. Set the idle countdown longer than the lead-in. Add a marker and speed keys for 100%, 75%, 100%, 186% and 100%. Leave several seconds between changes. Save, reopen and note the start times.
3. Run the first pass with Compatible Sync off. Use a private test relay. The listener should have the same dance mods and no local copy of the first song. Start at a comfortable volume.

## Performer

- [ ] In Audio Studio, Ctrl-click a marker and Shift-drag a trim edge. Undo and redo each once. The opposite edge stays fixed and the marker retains its time.
- [ ] Pause a selection preview. Seek inside it, then outside. The first seek retains pause and the second leaves preview.
- [ ] In a copy of the set, trim a song with Fixed and then Ripple. Fixed keeps cue times. Ripple shifts later cues by the duration change. A cut crossing a movement must be rejected. Undo and verify the original track still plays in full.
- [ ] Check Review at narrow and wide window sizes. Seeking should work without dragging blocks, keys or markers out of position.
- [ ] Enable automatic Mini Player. Rehearse stays in Studio. Perform opens the Mini Player only after the first confirmed dance. Restore Studio without restarting the set.
- [ ] Interrupt the dance with another emote. Verify the selected Stop, Pause, Free or Rejoin behavior in separate runs. Stop and restore between runs. Confirm temporary replacements disappear and speed returns to normal.
- [ ] Start a PlayerSync countdown from the middle of a set and let XIV settle into a different standing pose. Check that the first movement starts once. Repeat from the beginning.
- [ ] In Dance only and PlayerSync, let Pose and Flower Shower finish before a later movement. Verify the timeline continues and the next movement starts on time. Repeat with Stop during the idle gap and verify no further cues play.
- [ ] With detailed cue logging enabled, repeat a transition from Pose into a looping dance. If XIV declines it, compare the retry events with the visible result. Check that switching to a different emote still interrupts the set.

- [ ] After a blocked soundtrack cleanup, reopen Run Set. Check recovery, prepare and stop twice, and verify that existing sets, music and unrelated files are unchanged.

## Performer and listener

- [ ] First host without sharing dance timing. Join with Watch & Listen. Confirm audio works and follow controls are absent. Switch pages, minimize and change listener volume. The listener stays connected and the performer volume stays independent.
- [ ] Start a new room with dance timing enabled. Target the performer, compare and follow speed. Observe the full speed sequence. Record the visible animation and the reported speed separately.
- [ ] Switch targets mid-slowdown, then clear the target. Following stops, the new target is unaffected and audio continues. Reacquire the performer and explicitly re-enable following.
- [ ] Pause, seek across a song boundary, then resume. Verify an old timing packet never triggers a new correction. End the broadcast and confirm the listener releases the override.
- [ ] Interrupt only the test relay. Confirm local playback continues, the listener leaves cleanly and both can use a new room. No automatic rejoin is expected.
- [ ] With explicit pose-sharing consent, run a separate Compatible Sync pass. Disable Motif following on the observer. Check 75%, 100%, 186% and normal speed on stop. Repeat with a gear change and note any observer-only animation restart.
- [ ] During muted playback and again while paused, disconnect the test output device. If Windows reports an early stop, verify the set holds its position without skipping ahead. Reconnect and resume manually.

## Emote Replacements in 0.7.4.6

- [ ] Use a dedicated character collection and a test set. Link distinct Hum loops A and B, then repeat A. Verify Run set shows Emote Replacements, rehearse and perform. Check A, B, A with a viewer and stop and restore. Reopen the saved set and verify all three blocks still use 187.
- [ ] Repeat with two Confirm mods and ID 188. Verify an A-only repeat needs no extra slot. Check the collection and original files after stopping.

- [ ] Link two distinct loops for the same Cheer variant. Leave another looping Cheer unlocked and unused. Check the proposed spare, perform both blocks, and ask the viewer to check props, color, speed and cleanup. Repeat with Confirm in the same set. Verify ordinary /cheer never appears as a spare.

## Movement selection

- [ ] In a disposable mod folder, scan a copy of a dance with no saved loop duration. Move only the copied animation outside the test folder before selecting it in New Performance. Verify Motif offers a rescan or manual duration and clears any previous loop length. Put the copy back, rescan and confirm the movement is selectable.
- [ ] Save a custom loop duration in Movement Library. Reopen New Performance and select the same option. Verify the saved duration takes precedence and other options retain their own timing.

## Recovery

- [ ] Export a ZIP with music. Review and restore it in a separate disposable profile. Reload the plugin. Compare set timing, speed keys, bookings, movement aliases, playlist order and song playback with the baseline.
- [ ] Unload and reload after a rehearsal. Confirm one /motif command opens one window and no audio, redirect or speed override persists.

If a check fails, stop and restore before continuing. Preserve recovery files and report the row, expected result, actual result, set timestamp and reproduction steps. Do not attach a private backup to a public issue.

## Alpha upgrade rehearsal

Use a separate test environment. Keep each tester's files private. Run these checks once per consenting tester, starting with a fresh working copy each time.

- [ ] With Motif unloaded, make a dated copy of the entire profile including Music, hidden files, Backups, .bak and .tmp files. Keep external music and movement mods separately. Preserve one untouched copy outside the test environment. Stop if RestorePending exists and resolve recovery first.
- [ ] Confirm the working copy has its own music and mod paths. Never point a deletion or restore test at live data. Record set and booking counts, a trimmed song, one repeated emote, one speed ramp, a playlist and any silent ending. Use private notes.
- [ ] Upgrade the working copy. Confirm the version backup is readable and the baseline still matches after reload. Rehearse across the speed change and track boundary. Stop if any linkage or timing changed.
- [ ] On the working copy, rename a routine, restore the pre-upgrade archive, then reload. Confirm the original name and choreography. Restore the BeforeRestore safety archive and check the rename returns.
- [ ] On a separate synthetic profile only, leave a draft of assignments.json.tmp or browser.json.tmp before startup. Confirm the warning, preserved draft and appropriate save lock. For assignments, confirm permanent deletion is unavailable. Preserve the draft separately and reload before retesting saves.

## Historical 0.7.4.7 upgrade checks

- [ ] Confirm About displays 0.7.4.7. On a disposable profile, reopen an existing routine and verify the timeline, bookings and music.
- [ ] Search for /hum in Guided and Studio. Check that the search field stands out at rest and while typing.
- [ ] With Ripple Editing off, try a range that overlaps the next movement. Confirm a warning and no change to the routine.
- [ ] Try an Originals import, then interrupt a private broadcast. Confirm local playback continues and speed returns to normal on stop.
