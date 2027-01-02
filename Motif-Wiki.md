# Motif user guide

**0.12.14 · Alpha · By Cilian**

For a silent shared performance, enable **Watch PlayerSync uploads for this soundtrack** before preparing. The diagnostic report counts matching local upload starts and ends, shows the last reported duration and records local character rebuilds. A cached file may have no upload event. Ask listeners to check Transfers and confirm playback separately.

Under **Settings > Appearance**, mix Harmony (full sidebar), Studio (compact navigation and timeline preview) or Gallery (top navigation and set covers) with any of ten colour themes. Toggle Light mode or Compact spacing independently. Studio here changes the workspace, leaving Guided and Studio editing choices alone. The Sebastriel theme keeps the warm colours of Golden Hour. For deep hunter green, select Inara Edition with Light mode off. Choose Auto, Top or Sidebar independently under Navigation. Top navigation fits on one row and uses icons with hover labels in narrow windows. The sliders icon beside volume opens loop and shuffle. Use the sidebar arrow to switch between labels and icons. Hover over an icon for its name. The colour dots on Home offer five shortcuts. Restore appearance defaults returns to Harmony and Motif Classic.

Type `/motif` to open Studio and type it again to close. During set playback, closing Studio switches to the mini player. Type `/motif` again to restore Studio. Start with the thing you want to do tonight. If you’re trying the plugin for the first time, you can rehearse a short set using only the included music and two standard emotes.

| I want to… | Start here |
|---|---|
| Try a dance without performing in public | [First rehearsal](#first-rehearsal) |
| Play one song when I dance | [One dance and one song](#one-dance-and-one-song) |
| Dance freely through a queue | [Playlists and Free Play](#playlists-and-free-play) |
| Build a routine for a live DJ | [Dance without music](#dance-without-music) |
| Make several mods on the same emote work together | [Emote Replacements](#emote-replacements) |
| Hear someone who gave me a code | [Join a show](#join-a-show) |
| Share speed with paired viewers | [Compatible Sync](#compatible-sync) |
| Save a copy or restore my library | [Backup and recovery](#backup-and-recovery) |
| Fix a problem during a show | [Troubleshooting](#troubleshooting) |

## First launch

On Home, expand **Your first set** for a short walkthrough. **Continue editing** opens the current draft or the most recently saved set. Choose **+ Create → Quick Motif Set** to generate a routine. If a draft has unsaved changes, save it, discard it or keep editing. Use **Hide this guide** to hide the walkthrough. To restore it, clear **Hide Your first set on Home** in **Settings > Help & Updates**.

### Install or update Alpha

1. Unload Motif and copy your entire profile, including Music and Backups. Use the Alpha feed linked in the official release announcement once available. Disable the Pre-Alpha feed before adding Alpha in Dalamud’s custom plugin repositories. Install or update Motif, then check your sets before saving edits.
2. For a manual development build, extract the **plugin ZIP** into a dedicated folder. Keep the files together. Add the extracted `Motif.dll` to Dalamud’s development plugin locations and enable the plugin. Avoid loading a second copy from the tester feed.
3. Open `/motif`. Check **About Motif** for the installed version. This guide covers 0.12.14. If the command does nothing, confirm the plugin is enabled and compatible with your installed Dalamud API. This build targets API 15 on Windows.
4. Before changing versions, [back up your library](#backup-and-recovery). If you use a manual build, keep the last working folder until you verify the new one.

### Choose what you need

| Goal | What to have ready |
|---|---|
| Rehearse privately | Motif, a working audio output and a demo song, or a dance-only set |
| Perform standard emotes | Access to those emotes on the character you’re using |
| Use modded dances | Penumbra, the correct collection and the intended mod options |
| Let paired viewers see speed changes | Simple Heels with LivePose on the performer and a compatible sharing setup |
| Listen to a Motif Live room | Enable **Settings > Mods > Advanced > Show Motif Live**. Ask the host for a reachable relay address and a room code. |
| Travel from a booking | Lifestream and a complete housing address |

Home shows your schedule and a changing welcome message. Choose **Motif Sets** to build a routine or **Performances** to pair a single movement with a song. The sidebar keeps Music Library, Playlists and Movement Library together. Experimental **Motif Live** rooms are hidden by default.

### Set up music and movement sources

**Try Motif without importing your own music.** Open **Music Library → Add demo songs**. Motif creates six local WAV tracks offline (about 20 MB). Click **Play** to listen, or use **Velvet Afterglow** for the first rehearsal. Choose **Show all music** to clear the demo search. The same button to add demos is available when choosing a Performance soundtrack.

The six tracks use eight-second patterns at 120 BPM. Try Velvet Afterglow (48 seconds), Tidal Light (36), Cherry Static (32), Midnight Circuit (40), Lavender Sky (52) or Golden Hour (28). Add them again to restore hidden tracks or recreate deleted demos. Existing matching files are reused.

Open **Settings > Mods > Browse...**. Choose the Penumbra mods folder that contains your individual mod folders. If you open a folder and see only one mod’s files, go up one level. Check the path, then click **Save and scan**. You can still paste a path directly. Canceling the browser leaves your previous selection in place.

The **Volume** slider in both players controls Motif audio on this computer. It shows a percentage. A performance has its own **Volume** control. **Fade in (s)** and **Fade out (s)** set how many seconds the audio takes to rise or fall.

> **Quick check** — Play a demo and look for a moving clock. If the clock advances in silence, check Motif’s volume and mute controls before changing your library. If you hear two songs during a dance, disable the soundtrack bundled with the active dance mod.

## Choose what to create

| Choose from + Create | Use it when you want to |
|---|---|
| New Motif Set | Put songs, dance changes and speed cues on a timeline. |
| New Performance | Have a particular emote start a song automatically. |
| New Playlist | Keep music playing while you switch dances yourself. |

Consider a three-song show. If your music should continue no matter which dance you choose, create a playlist. If the chorus needs a particular dance at 01:12, create a set. If you only want one song whenever you start one emote, create a performance.

**New Motif Set** opens Music in both Studio and Guided. If you already have a draft, choose **Save and create**, **Discard and create** or **Keep editing**. For a guided set exercise, see [First rehearsal](#first-rehearsal).

## First rehearsal

**Goal** — Start two different movements eight seconds apart and check the transition without sending a live emote. Use *Velvet Afterglow* and two different emotes your character can perform.

1. Use **Music Library → Add demo songs** or open **Music Library → Import music** and choose a local track at least 20 seconds long. If your dance mod includes its own soundtrack, disable the bundled music before live playback.
2. Go to **Motif Sets → + New set**. Give the set a name such as *First rehearsal*.
3. In **Music → Songs** or **1 Music**, click **+ Add** next to your track. A waveform appears. Choose **Done** in Studio or **Next** in Guided.
4. Return to the start. In **2 Movements**, select **Standard emotes** and add the first dance. In Studio use **+ Movement**. Select the block, open **Edit timing** and set the start to **0 ms** and duration to **8000 ms**.
5. Leave that block selected. Add the second movement. It should begin immediately after the first. Give it a duration of **8000 ms**. If the timeline extends beyond the music, check that you edited the duration of both blocks.
6. Save the set. In Guided, choose **3 Review**. Choose **Return to start → Run set → Practice → Rehearse**.

| Playhead | What to watch |
|---|---|
| 00:00 | First cue appears. You hear the start of the song. |
| 00:08 | The cue changes to the second movement. Your character stays under your control. |
| 00:16 | There are no further dance cues. The song can keep playing. |

**Stop** ends rehearsal. If the first cue never appeared, return to the beginning before opening Run set again. To perform the routine in game, read [Run a set](#run-a-set).

### Reading times

A **playhead** marks your position in the entire set. A **block** reserves time on the timeline. A **loop** is one pass through the animation. A **cue** asks for a movement to begin. A **marker** is a label for your own reference.

| Time shown on the ruler | Seconds | Milliseconds for Edit timing |
|---|---:|---:|
| 00:00.500 | 0.5 | 500 |
| 00:08.000 | 8 | 8000 |
| 01:12.500 | 72.5 | 72500 |

## Music Library

Choose **Edit** beside a song to change its title, artist or album and add rehearsal notes. Blank fields use the file metadata. **Reset metadata** clears the three display overrides and leaves notes alone. Choose **Save changes** to commit. Motif stores these edits in the local profile and its backups. The audio file stays unchanged.

Search by notes in Music Library or the Music tab. Hover a marked song title or a song row in Music to read the notes. Choose **+ Playlist** to start with that song selected, or **Select multiple** to build a selection from scratch.

### Import your own soundtrack

1. Choose **Music Library → Import music**. Select a local track or a group of tracks. Keep your originals until you have checked playback.
2. Wait for import to finish. Motif checks whether each file can be read. When it imports a copy, a file with the same contents and extension already in its Music folder can be reused even if the original filename differs.
3. Search for the song and play it. If you just added demos, choose **Show all music** to clear the demo filter. Use **Refresh metadata** if the displayed track details need another pass.
4. Add the song to a set or playlist. If you selected a file directly during performance creation, check whether you used the local file or imported a copy before moving that original.

**Example** — Two different recordings called *Opening.wav* can both matter. Preview the intro and compare the running time before adding one. If you import an identical copy under a new name, look for the existing recording.

## Playlists and Free Play

### Build a warm-up queue

1. Open **Playlists**. Enter *Warm-up* and choose **Create playlist**. Open the list if needed.
2. Choose **+ Tracks**. Add *Velvet Afterglow* and *Tidal Light*. Use **Up** and **Down** to put the quieter opening first.
3. Turn Shuffle off for this check. Choose **Play**. Switch dances while the music is playing. The queue keeps its place.
4. Use **Repeat** if the queue should continue after the last entry. Use **Shuffle** to vary the remaining order. For an exact running order, leave Shuffle off.
5. Duplicate the playlist before revising it for a second night. **Remove** takes an entry out of the list. Deleting a playlist is a separate action with confirmation.

### Share a playlist with PlayerSync

1. Open a playlist and choose **PlayerSync soundtrack**. Local **Play** remains private. The shared file plays once in saved order, including repeated entries, for up to one hour. Shuffle, repeat and skip controls apply to local playback only.
2. Check the tracks and refresh any missing durations in Music Library. Use a dedicated Penumbra collection. Paired listeners may receive the entire soundtrack, so only share music you have permission to distribute.
3. Confirm sharing and choose **Prepare soundtrack**. Check PlayerSync transfers with a listener. Local readiness cannot confirm their download. Both players need the selected XIV volume enabled. Use Sound Effects for SFX / Enhanced or Background Music for BGM / Jingle.
4. Once ready, choose **Mini Player** to free up screen space. **Play** sends /beam and starts an estimated timer for the current and next songs. **Stop** sends /smirk. Typing the commands yourself bypasses the timer.
5. Choose **Open playlist** or close the mini window to return without releasing the soundtrack. Stop playback before restoring or leaving Playlists. Removing the temporary files alone cannot stop audio already playing.

**Free Play** starts from Music Library. Turn on Shuffle in the player controls to enable Free Play. Check Next above the track list. Search and Favorites change which tracks play. Use it to try tracks from your current selection without making a saved queue. If the same few tracks keep returning, clear the search and Favorites filter before restarting Free Play.

## One dance and one song

Use **+ Create → New Performance**. A performance links an emote to audio. It can start when you perform that emote in game.

1. **Movement.** Choose **Standard emotes** to search by name, category, command or ID. Select an emote and adjust **Loop seconds** before choosing **Next**. The initial value is your fallback duration, usually 8 seconds. For a mod, choose **Mod packs** and select the pack, group, option and animation that match your Penumbra setup. If the emote ID is missing or incorrect, perform the dance in XIV and click **Detect movement** while it is active. Check the duration of one loop in seconds, then choose **Next**.
2. **Soundtrack.** Choose **Choose file** for music on your computer. In the library, **Play** lets you listen and **Use** selects a track for editing.
3. **Fine-tune.** Drag the violet handles to the desired section. **Loop selection** repeats the audio selection. **Preview dance** lets you hear when it will restart with the movement. Choose **Review**.
4. **Review.** Check the emote ID, track and loop length. **Preview loop** lets you listen once more. Saving disables any other active performance for that emote. Choose **Save performance**, mute the mod’s bundled music in Penumbra and restart the emote to test.

### Make a loop sound intentional

Suppose the dance takes 16 seconds and the first downbeat in your song lands three seconds in. Try a selection from **00:03 to 00:19**. Listen through the join twice. If the beginning sounds right but the restart cuts a lyric, move both ends together and preview again. A short fade can soften the join. Fade times are in seconds.

If two mod options use the same emote, switching the active mod in Penumbra can change the visible dance while the emote trigger stays the same. For deliberate switches inside one routine, use [Emote Replacements](#emote-replacements).

## Movement Library

Search by notes, variant or emote. Keep **Favorites** and **Ready for Sets** handy. Open **More filters** for All animations, assignment and duration filters. **Needs emote** finds missing assignments. **Minimum seconds** uses known loop durations. Packs with favorites appear first. Expand **Dances from recently saved sets** for direct links.

An **[Audio]** label means Motif detected sound files or music options. Right-click a movement and choose **Perform in game** to try the assigned emote with your current mods. This can be visible and audible to others. It leaves your Penumbra settings alone. Move in XIV to stop.

Choose **Standard emotes** to browse named game emotes by category or search by name, command or ID. In Guided, open **2 Movements**. In Studio, open **+ Movement** or **Music → Dance mods** and choose **Standard emotes** to add one. Your character still needs access to the emote. Active Penumbra replacements still apply. Check the block length when the game provides no duration.

Choose **Mod packs** for installed animations. Start with the game emote name. Motif groups recognized race and intro variants within the same pack, group, option and motion, favoring the loop. Saved mappings and unresolved files stay separate. Turn on **Show file variants** to find a specific file or compare versions with different timing.

### When the loop is too short

A dance file can include a secondary animation with its own duration. If you previously saved a short value, open that entry in Movement Library, choose **Use detected duration**, verify the seconds and choose **Save changes**. You can also enter the loop duration manually. Check a newly inserted block. Existing blocks retain their saved timing, so review their **Animation range** and **Edit timing** separately.

### When a dance is missing

Try **All animations**, clear the search and favorites filters, then check hidden packs and options in Settings. If you see an entry in the library but cannot add it to a set, open its details and check the emote assignment. Marking a movement as a dance affects filtering only.

For example, if two active performances use the same movement name with different IDs and the game offers no match, Motif leaves the ID unresolved. Perform the intended emote, capture it in the movement editor and save. Try the set picker again. A saved assignment takes priority over automatic suggestions.

### Edit a movement

1. Choose a movement in **Mod packs**. Check its pack, option, assigned emote and loop duration in the summary.
2. Enter a display name you can recognize mid-show, such as *Verse – slow turn*. This is a Motif nickname.
3. Enter a measured loop duration in **seconds** or choose **Use detected duration**. Zero means unknown. For a loop lasting 14.333 seconds, enter **14.333** here. A 14.333-second block in Edit timing uses **14333**.
4. To fix the emote, perform the intended animation in XIV and choose **Capture emote** while it is active. If the button is unavailable, wait for the game to report the emote. **Use automatic ID** repeats the lookup.
5. Check **Advanced details** if two options look identical. Compare the pack, animation, file and race IDs. Enter a manual ID only if you know the correct one.
6. Choose **Save changes**. Existing blocks retain their IDs. Check the block you plan to perform and relink it if necessary.

### Keep movement notes

Carrie suggested keeping reminders beside each movement. Open the movement, type a note such as “Intro lasts 8 seconds. Start on the second beat.” and choose **Save changes**. In Motif Sets, look for **Notes** on the movement row and hover over the name to read it. The compact movement picker also shows notes on hover.

Notes belong to the library entry. They never change playback timing. To remove a note, clear the field and save. **Reset to defaults** keeps the note.

### Mark a movement as a dance

Motif recognizes Hum through its game emote mapping. A shared idle animation file alone won't hide a Hum dance. The dance list skips entries labeled as idles or poses unless they also have a dance label or dance motion. Use **More filters > All animations** to see those entries. If a replacement is missing, open **Movement Library → Mod packs**, enable **All animations**, find the option and open its editor. Check **Mark as dance** and choose **Save changes**. Turn All animations off to verify. Hidden options still stay hidden.

If the emote is missing or wrong, perform the intended emote and choose **Capture emote** before saving. A valid assignment is required for the set picker. Marking a dance does not change the assigned emote. For a Hum conversion that actually replaces Bee’s Knees, keep the Bee’s Knees assignment.

Use **Advanced details** to inspect file variants or enter an ID manually. **Use detected duration** restores the measured loop length. **Reset to defaults** previews the automatic settings until you save. Cancel leaves the previous mapping intact.

### Hide and restore movements

1. Open **Movement Library → Mod packs**. Expand a pack with **+** or search for a movement.
2. Click **Hide** at the far right of the row. In **Hide from browsing**, check the name beside each choice before you click. The change takes effect immediately.
3. Choose how much to hide. The choices depend on the row you opened.

| Choose | What disappears from browsing |
|---|---|
| **Option** | All animation files for that option, including its race variants. Other options stay visible. |
| **Group** | Every option in that group within the pack. |
| **Pack** | The entire mod pack. |

To keep one favorite dance from a pack, hide the unwanted **Options** individually. Even on a single file row, **Option** hides every file in that option.

Hiding affects browsing in Motif, including the movement pickers in Sets. It leaves your Penumbra mods, saved mappings and existing Sets intact. **Standard emotes** do not have a Hide button.

**To bring something back**, open **Settings > Mods** and click **Restore** beside the entry in **Hidden mod packs** for a whole pack or **Hidden categories and options** for a group or option. Wait for the scan to finish after restoring a pack. If a movement is still missing, check whether its parent pack or group is also hidden. **Show file variants** and **All animations** respect hidden items.

## Motif Sets

### Share a routine

If you receive an older group file, ask the sender to export your individual Set as a .motif file. Keep the original group file for later.

In **Motif Sets**, choose **Export** beside **Run set**. Choose whether to include notes, then click **Export .motif**. Edit the suggested filename and choose a location. Existing files are protected, so use a new filename for each revision. In the editor, **More > Export .motif** includes your latest edits. Review the routine first. Song filenames, movement names, markers, performance text and Wardrobe references are visible in the file. Set notes are optional. Music, mods and studio notes stay local.

In Motif Sets, choose **Import .motif**. Review **Songs**, **Movements**, **Wardrobe** and **Cues** separately. A check means matched and an exclamation mark means a local match is needed. Hover over a matched filename for its library path. Use **Match** and type part of a name to narrow the list. New exports include a fingerprint of each mod link without its local path. Re-export the original set for best results. Older shares use unique name and emote matches. Choose **Modded dance** for a particular animation. Matching several rows to one **Standard emote** plays the active mod for all of them. Check track lengths and rehearse replacement movements. Wardrobe designs must be matched locally. No Glamourer design files or mods are transferred. Choose whether to bring over performance and Wardrobe cues. **Open as new set** creates an editable draft. Save it under a name you recognise.

### Keep notes

Open **Set notes** from the editor or Mini Player. Save the set in Studio to keep changes. For reminders across routines, open **Studio notes** from the Motif Sets list and choose **Save studio notes**. Both notebooks are stored in your local sets data.

Quick Motif Set counts distinct eligible emotes, grouping variants on the same emote. A minimum can require extra file checks during generation. Motif remembers the settings from a successful generation. **Regenerate dances** changes only the choreography of a music draft, preserving song order and trims.

### Build a Quick Motif Set

Open **+ Create → Quick Motif Set** or choose **Quick Motif Set** on the Motif Sets page. Choose **15 min**, **20 min**, **30 min** or enter minutes and seconds. A slot can run from one second to three hours.

1. Choose **My music** for the Music Library or a playlist. Choose **Live DJ** to fill your slot with dancing only.
2. Pick **All dances** for visible mapped dances, **Favorites** for starred ones or **Standard dances** for unlocked game dances. Your active mods still determine what plays. Quick sets use one variant per emote, so you can start without configuring replacements.
3. Choose **Full Dances** (default) for complete animation passes with only the last one shortened as needed. **Match Songs** assigns one block per song and loops or cuts the dance to fit. It requires music. **Variety** uses shorter blocks for more frequent changes. Standard dances have no measured duration, so they default to Variety.
4. Choose **Generate set**. Review the duration and selections. **Regenerate** tries a new arrangement. **Open in editor** creates a normal unsaved set. Adjust blocks, rehearse and save when ready.

For a 20-minute show with a DJ, select **20 min → Live DJ → Standard dances → Generate set**. For a show with your own music, keep trimming enabled to fill the slot. Disable trimming to use only whole tracks. If the songs finish early, the dances finish with them. The optional final fade lasts up to three seconds. Source files stay unchanged.

**Minimum animation length** defaults to **Any length**. Choose 1, 2, 3 or 5 minutes, or type a custom minimum in seconds (for example, 90 for a minute and a half). A two-minute minimum requires a known pass of at least 120 seconds. Motif checks unread animation files in the background and generates the set automatically when the check finishes. Short loops and unknown lengths are skipped. Choose **Any length** for Standard dances. A qualifying animation can still be cut short to fit the set.

Even with **Any length**, Motif checks unread modded animations before generation. Full Dances skips unknown lengths. Variety gives unknown dances 45 seconds. Small libraries can repeat. A single dance can loop through the set. The final dance fills the remaining time. Select a block to change its timing mode. If no songs appear, let indexing finish and check for missing files. If no dances qualify, check your mappings or try **Standard dances**.

### Find a saved routine

Open **Motif Sets**. If an editor is open, use **< Sets** to return to the list. Each card shows the total duration, track and movement counts, speed keys and the next scheduled appearance. The upper teal strip shows songs. Violet blocks below show when movements start and end. Gaps between blocks can hold the last dance.

Search by set name or check **Upcoming shows only** to put your next appearance first. Each set appears once, even with several bookings. Choose **Edit** to make changes, **Run set** to prepare a performance or **Schedule** to book a show. Use **Show all sets** if a search returns no results.

### Delete a saved set

On **Motif Sets**, click **Delete** on the card. Check its name and the number of linked bookings, then choose **Confirm delete** or **Cancel**. Deleting a set also removes its bookings. Your music stays in the library. To cancel a single show, use **Edit → Remove** on Home instead.

### Dance without music

**Dancing without a soundtrack** — Choose **Start without music** in a new set, then add your first movement. The timeline grows to the end of the last dance. Use **Preview timing** to watch the playhead, or **Run set** to rehearse or perform. Pause and seek work without audio. You can add music later through **1 Music** or **Music**. Intentional dance-only sets save without a warning. A set with a song that ends before the choreography still warns you.

**Example for a live DJ** — Add three movements lasting 16, 32 and 16 seconds. With no gaps the end time is **01:04**. Preview timing, pause at **00:16**, then seek to **00:48** to check your final cue. The DJ’s audio and Motif’s clock run independently. Agree on a count-in with the DJ.

## Editor map

Right-click a song on the editable timeline or its row in the Music tab running order to trim that occurrence. The original audio file stays unchanged. Use **+ Cue** beside **+ Wardrobe** to add a timed command. Hover over a colored cue marker to read the full command, click the marker to edit it or drag it to change its time. Click the text beside a marker to add a separate cue there. Turn off **Snap** for closely spaced cues.

Right-click a supported movement block and choose **Trim dance** to edit its source range. A shortened range shows an amber edge and, when space allows, a **Trimmed** label. Hover over the block or select it to see the source start and end times. Changing the timeline duration alone leaves the source range alone.

Right-click a movement block to copy, paste, duplicate, replace or remove it. Choose **Remove block** to delete it. Undo restores it. **Replace dance** and **Paste dance here** keep the block start, duration and expressions, reset the source range and use fixed duration. The clipboard holds one dance during this session. Undo with Ctrl+Z and redo with Ctrl+Y or Ctrl+Shift+Z when the editor has focus. Under **More**, hide the empty chat cue lane to save space. Show it again to add the first cue.

### Choose a layout

Open **Settings > Playback > Motif Sets layout**. Your choice saves automatically for all sets. Return to **Motif Sets** to resume the same draft, playhead, selection and undo history.

- **Studio** is available in Settings. Add music in the Music tab and choose **Done**. Wide windows put movements on the left, the timeline in the middle and the selected block on the right. Narrower windows move panels below the timeline. At the smallest size, expand **Movement Library** or use **+ Movement**.
- **Guided** is the default for new layouts. Saved Studio choices stay in place. New sets open at **1 Music**. Add a song and choose **Next**, or choose **Start without music**. In **2 Movements**, add dances and adjust timing. Choose **3 Review** to check cue times, pick a starting point and open **Run set**. Select any available step to return to it. Sets with music open at **2 Movements**.

Look directly below the timeline for **+ Cue**, **+ Wardrobe**, **Trim song** and **Snap** while arranging dances. Zoom and pan remain above the tracks.

In **Guided → 2 Movements**, choose **Mod packs**, **Standard emotes** or **Performances**. Search, then click **+ Add** beside a result. The browser stays open for your next choice. You can also drag a result onto the movement lane. A saved performance adds its movement while keeping the set soundtrack. **Options** contains the fallback duration and mod filters.

| What you want to do | Where to look |
|---|---|
| Rename or save | Edit the name at the top. **Save** with an asterisk indicates unsaved changes. |
| Try a variation | Save first, then choose **More → Duplicate**. |
| Remove a saved set | **More → Delete saved set**, then confirm. Music stays in the library. |
| Add tracks or linked dance mods | **Music → Songs** or **Movements**. **Done** returns to editing. |
| Shorten music | Click the waveform. Check the mint outline and the track number and title below the timeline before choosing **Trim song**. At a boundary the next song is selected. |
| Find a precise moment | Scroll over the timeline to zoom. Use **Pan** to move the visible window. |
| Hear the soundtrack | **Play preview** plays audio from the playhead. |
| Edit a dance | Select its block. **Movements** shows the selected movement controls. |
| Add a cue point, tempo or speed change | Under the movement tracks, use **+ Marker**, **Beat grid** and **+ Speed**. |
| Recover an edit | **Undo** reverses the last edit. **Redo** restores it. |

If the editing tools are hidden, stop playback and select Movements. When a speed editor is open, apply or cancel the change first.

### Join two tracks

Add two songs in playback order. Select the first waveform and check the highlighted song name before choosing **Trim song**. If you keep 30 seconds of the first song, the second begins at **00:30**. Rehearse from **00:27** to hear the join. After trimming or reordering songs, verify your blocks and markers against the new waveform.

### Fade a song in or out

Select the song on the timeline and choose **Trim song**. Enter **Fade in (s)** or **Fade out (s)** in seconds. Set either value to **0** to turn that fade off. Mint slopes show the fade regions. Each fade is limited to the selected duration. When the slopes overlap, both fades reduce the volume.

For example, keep **00:10** through **00:40** and enter **3** for Fade out. The music starts fading at **00:37** in the source and ends at **00:40**. **Preview ending** plays the final five seconds or starts a second before a longer fade. **Preview cut** plays from the selection start.

Choose **Apply trim**, then save the set. Changing fades alone leaves all cues in place. The same song can have different fades in different parts of a set. Listeners on Motif Live hear the fades at their own listening volume. **Reset to full song** clears both fades and restores the full selection. **Cancel** discards the edits.

## Choreography

In **Movements**, use the controls directly under the tracks to add a speed key, expression or marker, or set up the beat grid. The movement browser stays below playback. The insertion time appears above the Guided results or beside the Studio movement controls. Select a block to reveal **Split block** and **Repeat phrase**. In Guided, use the large numbered buttons above the timeline to switch steps.

### Edit a movement

Select a dance to open the movement inspector. The timeline and inspector show your custom display name or the linked mod name. Look beside the emote in the inspector for the selected variant. Type **00:35.315** in Start and press Enter to move it to 35.315 seconds. Change End or Duration to resize it. A manual resize switches Full animation to Fixed duration. Fit to block keeps fitting the pass to the new length.

Choose **Fixed duration** to keep the time slot, **Full animation** to play one pass at the current speed, or **Fit to block** to adjust playback speed. A 60-second pass needs 375% speed for a 16-second block. Motif accepts 25–200%, so trim the animation to 32 seconds or lengthen the block to at least 30 seconds.

Open **Animation range** to trim or correct the loop length, **Speed** to edit a starting key, **Transitions** to finish a loop, or **Advanced** to check the source and relink compatible dances.

### Add facial expressions

Place the playhead inside a dance and choose **+ Expression**. The first cue reveals a rose lane under the dances. Click a cue to change its face, drag it horizontally to adjust its time within that dance, or right-click to insert at the pointer. The shaded area is a five-second guide clipped at the next cue or dance end. It does not set the face duration in XIV.

Select a dance in Guided or Studio and open **Expressions**. Choose **At start** for the opening face. For a later change, use **At playhead** or enter the time from the start of that dance in milliseconds. Click a face to save the cue in your draft. Pick another face at the same time to replace it. **Remove** deletes a cue. Save the set when finished.

For example, start a dance at **00:12** with **/smile** at **0 ms**. Add **/beam** at **8000 ms** to beam at **00:20**. When markers overlap in the Wardrobe, chat or expression lanes, click the cluster and choose a timestamp to edit. Zoom in to drag a single marker. Drag a rose diamond onto another dance, even in another song. A gap or occupied timestamp leaves the expression in place. Drag a Wardrobe marker within its lane to move all changes at that time together. Splitting the dance puts each cue in the correct half. Shortening the block keeps later cues marked **outside block** and skips them until the block is extended again.

**Perform** requests each expression once, after the dance is confirmed. XIV controls how long the face lasts and some animations override it. **Rehearse** sends no emotes. Starting partway through a dance skips earlier expressions.

### Add a full movement

Select a block and use **+ Add** in Guided or **+ Movement** in Studio to insert directly after it. The new block becomes selected. Later movements shift only where needed, using available gaps. Music, markers and speed keys stay fixed. **Undo** reverses the insertion and its shifts in one step. If the dance extends beyond the music, the timeline grows to show the rest of the dance.

With no block selected, Add uses the playhead. Drag a movement to an empty spot to place it manually. A new block uses one full known loop at normal speed. For example, a 172.167-second Ball Dance occupies 2 minutes and 52.167 seconds. The zoom level stays where you set it. Existing blocks keep their edits.

Open **Options** in Guided or **+ Movement** in Studio to set **If unknown (seconds)**. This duration applies only when there is no duration, including an unlinked **Current emote**. If you need a shorter block, use **Edit timing** after placing it. **Copy block** preserves the edited length.

### Resizing a dance

Drag either edge and hold **Shift** for fine adjustments without snapping. Check the neighboring blocks before you resize. Move the next block first if you need more room.

Applying or clearing a trim fits the block to one pass by default. Relinking a known source also fits its duration. In **Edit timing**, changing only **Loop (ms)** resizes an untrimmed block. Enter a different **Duration (ms)** at the same time to specify the length yourself.

If a movement would cross another block, Motif shows the required and available times. Choose **Fit to gap** to shorten only this insertion, or **Cancel insert** and make room. Fitting preserves the source loop timing. If the start is occupied, choose an empty spot first.

Drag the middle of a movement to move it. If you trim dance A and leave a gap, drag B slightly over A. B lines up exactly with the end of A, even with **Snap** off. Dragging right into the next dance works the same way. Neither dance changes length. To change the order, drag the middle of a dance past the center of its neighbor. If the gap is too small, the preview shows which dances will shift to make room. Release to commit the new order or use **Undo** to reverse the whole move. Expression cues follow their dance. Music, markers and speed keys stay in place. You can still drag across another dance into an open space. Drag an edge to resize it. For exact values choose **Edit timing**. Times are in milliseconds. A block must last at least 100 ms and cannot overlap another block.

**Block duration** determines when the next movement can take over. Shortening a block does not choose a different starting frame inside an animation. **Trim song** edits audio only. Gaps hold the previous dance, so an empty space does not create a rest.

### Insert a bridge between two dances

Start with A from **0–8 s** and B from **12–20 s**. Select A and add a six-second bridge. The new block starts at **8 s**. Four seconds fit in the gap. B needs to move two seconds, so it now starts at **14 s**. Check the music and speed keys at the join. Undo once to return to the old arrangement.

### Repeat a chorus

1. Select the first block of a phrase. Choose **Repeat phrase**.
2. Set **Blocks in phrase** to the number of consecutive blocks. Set **Extra copies** to 2 for three performances in total.
3. Tick **Copy speed keys** if the repeats need the same speed instructions. Check the destination time and choose **Add copies**.
4. Rehearse from a few seconds before the first repeat. **Undo** removes the entire batch.

Copies preserve linked dances and gaps inside the phrase. They start immediately after the final selected block. Copies can extend beyond the music. Existing movements, conflicting speed keys or ramps that cross the selection can prevent copying.

### Change the second half of a dance

Select a block, choose **Split block**, and enter an offset measured from its start. An offset of 4000 ms splits an eight-second block in half. Choose **Split and select second half**. Both halves initially use the original dance. **Relink** can choose another compatible replacement for the same emote. Splitting alone does not force the emote to restart.

### Finish a loop

Use **Finish loop** when the next different dance should wait for a loop boundary. Verify **Loop (ms)** in **Edit timing**. Motif estimates the handoff using the speed instructions. If waiting would skip the following block, extend that block or turn off **Finish loop**.

## Trim a dance

Choose the control that matches the edit you want.

| Goal | Control | Time is measured from |
|---|---|---|
| Start the chorus at a particular moment in the set | **Edit timing** | Start of the set |
| Use the middle of a dance | **Trim dance** | Start of the animation loop |
| Shorten the soundtrack | **Trim song** | Start of the source audio |

### Save a variation across sets

Right-click a supported block and choose **Trim dance**. Drag the two handles before starting a preview. The ticks divide the loop into tenths. Drag below the handles to seek. Use **In -1f**, **In +1f**, **Out -1f** and **Out +1f** to adjust one edge on a 30-step-per-second grid. The source can have a different frame rate. Leave at least 250 ms between the handles. When the source length is unknown, the strip starts with the block duration. Check the live loop before relying on its timing.

1. Open **Variations / Save or load**. Enter a name such as **Chorus** and choose **Save as variation**. This saves the times to your profile. You can cancel the block edit and keep the variation.
2. Open the same dance and emote in another set. Choose **Variations / Save or load**, then **Load**. Preview the draft before choosing **Apply range**. Save the set to keep that copy.
3. Choose **Delete** and **Confirm delete** to remove a variation from the list. Existing sets retain their applied ranges. Choose **Keep** to cancel.

Variations store the In and Out times. Each set controls speed and timeline duration separately. Linked dances on the same emote have separate lists. Unlinked movements share a list by emote, so verify the active mod. If a section is longer than the current loop, check the live duration. Each name must be unique within its list.

### Pick a pose visually

Save your set before previewing. Preview uses the currently active in-game replacement for the selected emote. It does not prepare Emote Replacements. If several mods share an emote, first activate the intended one in your character’s Penumbra collection.

1. Stop audio playback and restore any prepared slots. Open **Movements**, select a supported block and choose **Trim dance**.
2. Choose **Start in-game preview** from idle. Motif verifies the linked animation and temporarily redirects its loop if needed. Stay idle through the redraw. Other players may see the emote. Unlinked blocks use the active emote and can preview a dance already in progress. Wait for the intro to finish and the live loop length to appear.
3. Drag the lower part of the scrub strip until you see the first pose you want. Use **− 1/30 s** or **+ 1/30 s** for small adjustments. These are time steps, independent of the source frame rate. Choose **Set In**.
4. Move to the end of the section and choose **Set Out**. The end is exclusive. Leave at least 250 ms between the two points. **Full loop** resets the draft to the entire live loop.
5. Choose **Loop original** to play from the beginning without changing the cut. Switch to **Loop selection** to restart at In and repeat the cut at the selected speed. Choose **Hold pose** or drag the strip to pause. This preview does not follow the song or set speed keys.
6. Choose **Apply range**, then **Save**. Choose **Cancel** instead to discard the draft. **Release pose** leaves the draft open and lets the emote continue. Cancel the emote in XIV to stop dancing.

The hold is local. Other players may see the ordinary dance. Closing the editor, changing emotes or reaching the two-minute limit releases the hold. You can restart preview from the same panel. Releasing the preview removes its temporary override. If verification fails, rescan the Movement Library and relink the block under **Advanced**.

Saved dance trims apply automatically when performing. Clear a trim in the editor to play the full loop again.

### Detach the scrubber or hide the studio

From **Movements → Trim dance**, choose **Detach editor** for a movable window beside the timeline, or **Mini + hide studio** to keep just the controller over XIV. Drag the title bar to move it. You can switch views before or during preview.

- **Restore studio** or **Edit range** brings back the main window and the detached editor with your current selection. The command `/motif` also restores the studio.
- To keep the edit, choose **Edit range → Apply range**, then **Save** in the studio. **Discard** or the detached window’s close button abandons the draft and releases the pose. Use Mini instead of closing the main window to continue previewing.
- Drag the lower part of the strip to scrub. The white cursor shows the current pose. Hold **Shift before pressing the mouse button** for relative movement at 1/20 of normal sensitivity. This helps when searching backward through a long dance.
- Drag a mint handle at the top to adjust the start or end. The lighter section will loop. The end is exclusive, so its handle previews the last millisecond inside the selection. Use **Set In** and **Set Out** for closely spaced handles.
- Choose **25%, 50%, 75% or 100%** before or during **Loop selection**. Preview speed does not change the music, saved speed keys or performance speed.

### Example — repeat a 14-second section

1. Select a movement in **Motif Sets**. In **Movements**, choose **Trim dance**. You can try this with Ball Dance (emote 103) or another supported loop lasting at least 38 seconds.
2. Enter **24000** in **Start (ms)** and **38000** in **End (ms)**. These numbers stay the same even if the block begins several minutes into the set.
3. Leave **Match one pass at timeline speed** on to fit 14 seconds at normal speed if space allows. Turn it off to keep your existing block length.
4. Choose **Apply range** and **Save**. For a 30-second block at 100% speed, the timing preview covers two full passes and two seconds of the third. Gaps can hold the dance beyond the block.
5. Choose **Run set → Rehearse** to check the clock. This shows the planned position without moving your character.
6. Open **Run set**. Saved dance trims apply automatically. Choose **Perform in game** for the active mod or **Emote Replacements** for compatible linked replacements.

The game's intro can play before Motif takes control of the matching loop. The range changes local playback only. It leaves the source file intact. Other players may see a different portion of the dance.

**Speed matters.** At 200%, a 14-second section takes seven seconds. At 50%, it takes 28 seconds. The one-pass checkbox follows the speed curve. To remove the range, open **Trim dance → Clear range**. If you resized the block, adjust its duration separately. Relinking a block clears its range.

### Which dances work?

Motif checks the active character animation against known loops. A replacement can support trimming without being eligible to host another dance. Always verify the actual mod on the character who will perform.

| What you see | What to do |
|---|---|
| Manual timing or unknown loop | Enter the times yourself. End defaults to the block length if the source length is unknown. Use at least 250 ms within the first hour and stay inside the actual loop. |
| No verified character loop | Check the emote assignment in Movement Library. Entering a duration cannot add a missing binding. |
| Full loop plays | Confirm the trim was saved and the active replacement matches the selected movement. |
| Waiting for matching loop | Let the intro finish. If the message persists, check that the active replacement matches the expected emote. |
| Range exceeds the live loop | Reduce End to the reported length or earlier. Different replacements can have different durations. |

## Timing

### Movement duration and Ripple Editing

Select a dance in Guided or Studio. The timing menu appears under Start, End and Duration. A 60-second dance takes 80 seconds at 75% or 40 seconds at 150%.

- **Full animation** sizes the block for one pass of the source or trimmed range. Motif accounts for speed keys and gradual ramps. New dances with a known duration use this mode. Existing blocks matching one source pass are treated as Full on a speed edit. Opening an older set leaves its timing intact.
- **Fixed duration** keeps the length you chose. Dragging an edge, entering a different duration or choosing Fit to gap normally selects this mode. Unknown durations start here. Enter **Loop (ms)** in Edit timing to supply a missing source length.
- **Fit to block** plays one pass in the space you choose. Resize the block to recalculate its speed. For example, a 60-second source in an 80-second slot plays at 75%. Fit overrides speed keys inside that block, then the underlying curve resumes. Speeds outside 25–200% are rejected. Enable dance ranges when performing trimmed choreography.

**Ripple Editing** starts off. Enable it beside the timing menu or in the speed editor before applying a speed change. With Ripple on, later movements shift by the total change in duration, preserving gaps. Songs, speed keys and markers stay at their existing times. Use **Reset at next movement** to limit the speed change to one dance.

With Ripple off, later movements stay anchored. An overlap with another movement cancels the edit. Make room, choose Fixed duration, or enable Ripple and retry. Undo and Redo cover the whole edit. The music tempo never changes.

### Freeze a dance without pausing the song

Speed keys accept 0–200%. Choose **Fixed duration** for a hold that keeps the next block in place. To hold a pose from 00:10 to 00:13 inside one dance:

1. At 00:13, add a **100%** speed key to resume.
2. At 00:10, choose **+ Speed → Freeze → Add key**. Leave **Gradual** off for an immediate stop.
3. Perform locally or with **Compatible Sync**. The song and cue clock continue through the hold.

For a softer stop, start the Freeze key at 00:08 with a two-second ramp. **Reset at next movement** clears the hold when the next movement begins. Otherwise the speed carries forward until another key changes it.

**Full animation** needs a later resume key to complete a frozen pass. Add that key first and leave room for the longer block. **Fit to block** overrides speed keys. Motif Live's separate listener speed follower still supports 25–200%. For synchronized freezes use Compatible Sync with consenting pairs.

### Work out the length before you edit

For a constant speed, divide the source duration by the speed multiplier. The following examples use a 24-second dance.

| Desired effect | Setting | Time for one pass |
|---|---|---:|
| Stretch the phrase | 75% | 32 seconds |
| Keep the original timing | 100% | 24 seconds |
| Finish sooner | 150% | 16 seconds |
| Fill a 20-second slot | Fit to block, 20 seconds | 120% speed |

A ramp changes speed over time. For example, a four-second linear ramp from 100% to 150% advances the animation by five seconds. Check the transition in rehearsal and in a live test, especially after changing the length mode.

### Estimate tempo automatically

Click the song on the timeline and open **Beat grid**. Motif analyzes the waveform locally, using up to the first 90 seconds of the trimmed track. Allow time for waveform loading. The meter defaults to four beats per bar for a new grid.

Choose **Use estimate** to fill in the BPM and suggested downbeat. Check the pulse against the waveform. Use **Half BPM** or **Double BPM** if the pulse is off by a factor of two. To correct the downbeat, place the playhead on a clear accent before opening the panel and choose **Use playhead** after filling in the estimate. Choose **Apply grid** and save the set.

Quiet introductions, syncopation and changing tempos can mislead the detector. Enter a manual value if the estimate is missing or drifts. Applying a grid does not change audio or movement lengths.

### Line up a downbeat

Move the playhead to a clear downbeat. Choose **Beat grid → Use playhead**. Enter the tempo and beats per bar, then **Apply grid**. Turn on **Snap** to align edits to nearby beats or named markers. At 120 BPM, eight beats last four seconds.

The grid uses one tempo for the whole set. Check alignment again after trimming or rearranging songs. For tempo changes, use named markers or turn Snap off and place blocks manually.

### Mark a chorus

Click the ruler, then in the marker field under the tracks type *Chorus 1* and click **+ Marker**. Select a marker to rename or remove it. A marker is a reference point. It does not trigger a dance.

### Change dance speed

Choose **+ Speed**. Pick 100% for normal speed, 50% for half speed or 150% for one and a half times normal. **Gradual** lets you enter a ramp duration in seconds. **Reset at next movement** returns to normal at the next movement. Otherwise the speed carries forward. Choose **Add key** or **Apply**.

Speed keys affect animation playback. Music keeps its original tempo. Rehearsal displays the intended values. To edit overlapping keys, select a speed key and use **Jump to key**.

### Dancing past the music

Add a dance at its full length even when the soundtrack is shorter. The amber **No music** section shows where the soundtrack ends. You can add another track, drag a block edge, or open **Trim dance** to select the section you want.

Select a block that crosses the end of the music and choose **End at music** to shorten it in one step. This switches to Fixed duration and preserves the source loop and trim range. The button requires at least 100 ms of music in that block. Move any later speed keys, ramps or markers inside the new end first. Use Undo to restore the full block.

To keep a silent ending, choose **Save** and review the duration without music. **Save anyway** keeps the full choreography. **Cancel** returns to editing. Preview, rehearsal and performance continue through the silent section. Pause and seek still work. At the end, cancel the last emote in XIV if needed.

Back up sets.json before downgrading. Older builds may reject a library that includes dances extending beyond the soundtrack.

### Wardrobe changes

Place the playhead and choose **+ Wardrobe**. You can also click the Wardrobe lane. Click the thin marker to edit a change or add another item at the same time. Click farther along the label to schedule a separate change. For **Apply saved design**, open **Design** and type part of the name to filter the list.

Choose **Equip...**, select a **Slot**, then search **Item** by name or ID and choose dyes. **Leave occupied slot alone** is checked by default. Motif checks the slot when the cue runs, so an earlier Remove can make room. Uncheck it to equip even when an item is already worn. Existing **Replace with...** cues still replace the item.

For example, start barefoot, add **Equip...** for Feet at 00:15, then add **Restore individual slot** for Feet at 00:45 to return to bare feet. Restore uses the start of the performance, even if another cue changed the slot in between.

**Remove glasses** clears facewear. **Restore glasses** returns the glasses worn when the set began. **Hide weapon** and **Show weapon** change visibility for props such as microphones. They leave the equipped weapon and job alone. **Restore weapon visibility** returns to the opening visibility setting. Glasses and weapon cues can share a timestamp with clothing changes. This does not change character customization.

Enable Wardrobe in Run Set. Choose separately whether to restore your opening outfit when you stop early and when the set reaches its scheduled end. Both options start enabled. Motif remembers these choices across sets, while enabling Wardrobe remains per performance. Clear either option to keep your last look in that situation. Timeline restore cues still run. When restoring footwear, Motif asks Glamourer to revert extra advanced dye rows absent from the opening outfit. Shared music applies the starting outfit before the selected countdown. If an outfit is due, stay idle for an extra 1.5 seconds. During shared playback, Wear uses equipment and advanced equipment dyes from the selected design. Linked designs and associated mod changes are skipped. External redraws can still interrupt shared music. Restore individual slot uses both standard dyes and the advanced material rows captured by Glamourer for that slot.

## Run a set

In **Settings > Appearance**, adjust **Studio opacity** from 30% to 100% to see your character through Studio during Soundcheck. Mini Player opacity is separate.

**Settings > Playback > Emote Bypass compatibility** replaces **Try game emote commands for locked movements** and keeps its saved value. It defaults to off. Enable it if you use a compatible command handler such as BypassEmote. Emote Replacements prefers unlocked spare hosts. For locked movements, Soundcheck, individual tests and performances send the assigned emote's registered game command once and wait for its live ID. Other players may see the emote. Check diagnostics for the source and host IDs, request method and local result. A paired observer must confirm the animation.

Follow the numbered steps for your performance type. When different dances share an emote, use **Emote Replacements** to prepare temporary slots. Review the suggested mapping before applying changes. If preparation fails, wait for restoration, then choose **Reopen Run Set** to rerun checks. Mini Player settings include a compact view that hides the set title and time readout while keeping upcoming cues visible.

Run Set opens **PlayerSync** when the set has music and **Dance only** otherwise. Choose Dance only for a DJ, or **Local options** to use your own audio. With experimental rooms enabled the button reads **Local or Motif Live**. Opening Run Set shares nothing.

- **Practice** selects local audio to play songs on your PC. Drag the Studio bar to check a transition immediately.
- **PlayerSync soundtrack** uses the audio encoder included with Motif. You need PlayerSync to share the music with paired listeners. Only share material you have permission to distribute. Prepare ahead of time and check transfers with your listener. Local readiness cannot confirm audience downloads. Leave /beam and /smirk free for starting and stopping. If XIV declines the stop cue, Motif retries up to twice for the same performer. On Stop or a natural ending, Motif gives XIV time to finish the soundtrack command before requesting idle. Allow a moment for the dance to stop and your outfit to return. If audio persists after cleanup, use /smirk. Wait for your selected countdown.
- During shared playback, drag the Studio bar and choose **Stop and set start** to prepare from another position. **Keep playing** cancels that selection.

If two packs compete for a supported dance loop, Motif tries the selected file on its original emote before redrawing. Stop restores temporary settings. If verification fails, look for **Set did not start** on Review.

### Before your first shared performance

1. Use a dedicated Penumbra collection. In **PlayerSync**, check the start time and choose **3, 6, 10 or 15 seconds** under **Performance countdown** before preparing. Motif remembers your choice. The default is six seconds. A longer countdown gives you more time to get into position. The three-second option leaves less time for the preparation redraw. Restore the soundtrack and prepare again to change the delay. Only share songs and dances you have permission to distribute. A pair can receive the entire prepared soundtrack.
2. Choose **Prepare soundtrack** before the show. Motif sends /beam and redraws you. You or a listener may hear music during preparation. Leave Run Set open and let your pairs finish downloading.
3. Motif plans Emote Replacements for shared emotes and priority conflicts. Confirm temporary slots if prompted. Soundcheck is optional. Ask a listener to confirm the downloads and review sharing and cues on the same screen. Check the saved pose and cue choices, especially if your audience or cue list has changed.
4. Return to a standing idle. Choose **Perform** with your selected countdown once. Let Motif trigger the soundtrack. Manually repeating /beam can start a second copy.
5. Use **Stop performance** to end early. If music continues, use /smirk before restoring the soundtrack. Wait for restoration before unloading Motif.

### PlayerSync soundtrack volume

In **Run Set → PlayerSync**, choose **Soundtrack audio** before preparing. The same controls appear when preparing a shared playlist. Motif remembers the last channel that reached **Soundtrack ready** on this PC. Restore the soundtrack and prepare again to change it. Listeners only need PlayerSync and the matching volume enabled in **XIV → System Configuration → Sound Settings**.

- **SFX / Enhanced** is the default. It plays through **Sound Effects** at priority 220. You can lower or mute Background Music separately. The XIV Sound Effects slider in Motif changes all effects on your PC and stays set after Stop.
- **BGM / Jingle** plays through **Background Music** and can work indoors with an orchestrion playing the Silence roll. Other music may play alongside it. Check Background Music on both clients.

This applies to the compiled PlayerSync soundtrack. Regular local playback and Motif Live use their own audio controls. If a dance also plays its own song, use **Silence recognized bundled music** and check packs without a recognized switch in Penumbra.

### Performance setup

**Waiting for your first dance?** If your character changes idle poses during the lead-in, Motif may report a movement change and stop. Set your XIV idle pose delay longer than the wait to the first dance, or start at the first cue. Motif leaves your game settings alone.

In Guided, choose **3 Review**. In Studio, choose **Review set** below the timeline. Both show the movement order, start and end times, and the same playback options. Choose what happens if you change or cancel a dance. For example, **Pause set** holds your place until you resume. In Studio, choose **Back to editing** to return to the movement tools.

**Run set** starts from the playhead. Choose **Return to start** for the whole routine. Check the first cue and any quick-change warning.

| Choice | What happens |
|---|---|
| Rehearse | Plays local music and displays cues. No game emotes or speed changes. |
| Emote Replacements | Opens readiness checks for linked replacements that share an emote. Preparation and live playback are separate steps. |
| Perform in game | Requests real emotes using the currently active mod for each emote. Other players may see the emotes. |

Use rehearsal to test cue order without triggering emotes. **Perform in game** issues live emotes that other people may see. Pick a [sharing mode](#choose-how-to-share-a-performance) before performing.

### Mini player for a running set

In **Settings > Playback**, adjust **Mini Player background opacity** from 30% to 100%. Move the player where you want it, then enable **Lock Mini Player position**. Unlock it to move it again. The cue countdown turns violet at five seconds and amber at two.

For automatic switching, enable **Open Mini Player when the first live dance starts** in **Settings > Playback** or under **Playback** on the Review page. This preference starts off and is saved across sessions. During a live run, including emote replacements, the controller opens once the first dance is confirmed. Rehearsal and preview stay in Studio. If you return to Studio, later cues leave it open.

During a set preview, rehearsal or performance, click **Mini Player** in the center of the bottom controls or type `/motif live`. Closing the main Studio window during set playback also switches to the mini player. Drag its title bar to move it.

The mini player shows elapsed and remaining time. Rehearsal and live playback also show the current cue, a countdown to the next dance and the next scheduled expression. The expression countdown pauses with playback and hides while cues are suspended. Use **Pause**, **Resume**, **Mute** or **Volume** without opening Studio. Pausing the soundtrack and cues does not freeze the in-game dance. If cues are suspended, **Music only** resumes audio and **Resume cues** rejoins the choreography.

- **Open studio** or `/motif` restores the full editor without restarting the set. Use the full editor to seek.
- **Stop** ends music and future cues. **Stop + restore** in Studio or **Stop slots** in the mini window also restores emote replacements. Motif asks XIV to return to your standing pose. If a listener still sees a dance loop, take a step in XIV.
- Closing the mini window with **X** stops playback and closes Motif. At the end of a set the mini window stays small.

### If you change or cancel a dance

If **Pose** or **Flower Shower** has been active for at least 1.5 seconds when XIV returns to standing idle, Motif keeps the timeline running until the next cue. Canceling one of those emotes yourself can look the same to Motif. Use **Stop** to end the performance.

For local playback or **Dance only**, choose how to handle other interruptions in **Review**. Shared PlayerSync performances use **Stop set**.

| Setting | How to recover |
|---|---|
| Stop set | Music and cues stop. Choose a starting point and run again. |
| Pause set | Use **Resume cues** to rejoin at the paused position. |
| Keep music, suspend cues | The song continues. Choose **Resume cues** when ready. |
| Rejoin at next cue if idle | Motif tries once at the next cue. If another emote is active or the window passes, resume manually. |

If XIV declines a dance, Motif tries up to two more times, 300 ms apart, while the cue is current. A brief return to idle between attempts can give the next dance time to start. After three declines, use **Resume cues** in Studio or the Mini Player. Shared music keeps playing. Motif skips retries if the dance starts or you change emotes. Chat messages are never retried by this feature.

Drag the bottom seek bar and release to jump. Motif selects the movement for that moment, including a held dance in a gap. For an enabled dance range, Motif also estimates the position inside the selected section using elapsed time and speed keys. Exact frame alignment is not guaranteed. **Stop** ends audio and future cues. At Stop or a natural ending, Motif tries to return its own dance to your standing pose. It does not turn on autorun. Have a listener check the result and take a step in XIV if they still see the dance.

## Emote Replacements

Open **Run set** to check which files Penumbra resolves for linked dance loops. A warning can mean a disabled mod, a different option or a higher priority mod on any listed character path. After changing Penumbra, click **Recheck dances**. Check unsupported animations and unlinked emotes manually.

In **Run Set**, choose **Show details** under **Performance readiness** to see why a linked animation needs attention. Motif checks the file Penumbra resolves first. If it differs, Motif checks saved pack settings for disabled mods and unselected options. Choose **Recheck dances** after making changes in Penumbra. Unlinked blocks are outside this check.

### Sets with both shared and original emotes

Use **Emote Replacements** when several variants compete for one animation path. **HOST** rows show assigned slots. **ORIGINAL** rows show linked dances that keep their own emote. For example, four dances can use replacement slots while two blocks of the same Ball Dance variant share one original entry.

**Prepare slots and redraw** temporarily enables the original packs in your dedicated collection, selects the linked options and raises pack priority. Motif checks their animation paths together with the replacement slots. If a file does not resolve, preparation stops. Check the link and any competing overrides before retrying. Use **Stop and restore** to remove temporary changes.

### Soundcheck and PlayerSync

In **Dance Only**, choose **Soundcheck dances** to test the mods currently active. If you change temporary pack settings, check again after preparation to test what will actually play. In **PlayerSync**, prepare the PlayerSync soundtrack first. Neither flow requires Emote Replacements.

Choose **Start soundcheck** while standing idle. Motif tries each distinct remaining dance emote in order from your chosen start, including any prepared replacements. Set 1–30 seconds per dance. Motif remembers the duration. Give slower connections more time.

Other players can see the dances and may hear bundled mod sounds. Soundcheck skips chat cues and the set soundtrack. It gives PlayerSync a chance to transfer files. Ask a listener to confirm they see the intended dances before performing. If the final dance keeps looping, move in XIV to return to idle.

Run Set stays open inside Studio while you click back into XIV. All 20 Change Pose variants and base chair, ground and bed idles allow preparation. Return to standing before launching from seated, resting, weapon or accessory poses. Standing idles #91, #92, #107, #108, #218 and #219 can remain active through launch. A change between standing poses during the PlayerSync countdown is allowed. Stop active dances first. Use **Close Run Set** or **Cancel** to leave without starting.

Rescan the Movement Library after updating. Open **Run set** and review the packs under bundled music. Choose **Silence music** (default), **Keep settings**, or, for a set without a soundtrack, **Use dance music**. These choices take effect when you **Prepare temporary pack settings**. Use a dedicated character collection. A music checkbox can also control related effects and animation timing for the whole pack.

Motif recognizes specific Music or BGM selectors and checkboxes. Check ambiguous packs and sounds without a switch manually. Motif does not replace sound files. For **Silence music**, preparation checks that Penumbra no longer redirects the recognized sound paths. A remaining redirect stops preparation and identifies the pack and sound path. Listen for any additional audio. Use **Keep settings** for direct playback. **Emote Replacements** also applies **Silence music** to recognized enabled packs during **Prepare slots and redraw**. The check includes linked dances outside the replacement slots. For packs used only by replacement slots, a music override preserves pack priority and other options. Original emotes use the pack preparation settings described above. Stop restores temporary changes.

For a two-player test, use one dance with bundled music and no Motif soundtrack. Leave Motif Live disconnected.

1. Both players should agree to sound sharing and check their PlayerSync permissions. Target each other and click **Check PlayerSync target** in Run set. This reads a snapshot of the current target. Repeat after changing targets. A positive result cannot confirm permissions or audio delivery.
2. Prepare with **Silence music**. Perform once and compare what each player hears. Stop and verify the original settings return.
3. Repeat with **Use dance music**. Check for missing, doubled or late audio on both clients. Verify restoration again after stopping.

PlayerSync may share the dance mod's sound assets. Motif Live still carries your own soundtrack. Motif never changes PlayerSync permissions.

### Prepare temporary pack settings

**If you return to Review before playback**, look for **Set did not start** above the editor. It stays there until dismissed or you try again. A verification failure can identify an animation or sound path. Check which mod wins that path in Penumbra. For two variants on the same emote, try **Emote Replacements**. If preparation expired, prepare again and choose **Start prepared set** within five minutes. If restoration is pending, keep Penumbra enabled. Motif can leave a verified empty soundtrack folder in place. If cleanup still fails, save your set, copy diagnostics and restart XIV. Leave the temporary files intact.

Use **Prepare temporary pack settings** if a linked dance is disabled or the wrong variant plays. Use a dedicated character collection. Stop dancing before you prepare. Everyone using that collection can be affected until Motif restores it.

1. Choose **Run set → Show details**. Check the movement links first. Unlinked emotes keep using the active collection.
2. Choose **Prepare temporary pack settings**. Motif temporarily enables affected packs, selects options and raises the priority of the **entire pack**. This can also affect unrelated files in the pack. Other saved option groups are carried over.
3. Wait for verification and a character redraw. Check your appearance. Choose **Start prepared set** within five minutes or **Stop and restore** to cancel.
4. When playback ends or you leave Sets, Motif requests removal of its temporary settings. If Penumbra is offline, bring it back online so cleanup can retry. Check your character after the restoration redraw.

For example, a disabled dance pack with **Dance → Mantra** and **Outfit → Blue** can temporarily play Mantra with Blue preserved. A multi-choice group keeps its current choices and adds the required options. If two dances need different single-choice options or the same animation path, try **Emote Replacements** for supported loops instead. Motif leaves another tool’s temporary settings alone.

If verification fails, check your pack options and conflicts in Penumbra. **Perform in game** still uses your current settings without preparing packs.

For example, if your chosen Hum loop loses to another mod, choose **Emote Replacements**. Review the listed loops and confirm your dedicated collection before preparing. Motif uses temporary file redirects and restores them when stopped. Your permanent mod settings stay untouched. **Perform in game** uses your current collection as it stands.

**Two dances on /hum or /confirm** — Add the two distinct mod options from the movement library. For existing blocks, use **Link dance** or **Relink** on each one. Both should have the same emote ID (187 for Hum or 188 for Confirm) and different linked loop files. Repeating the same linked movement does not require an extra slot.

**Songbird replacements** - Link each Songbird dance to its own movement block using Songbird #149. For two distinct Songbird animations, leave one supported looping Cheer unused and unlocked. Run Emote Replacements and Soundcheck before performing. Songbird itself is never assigned as a spare. A spare carries the loop animation and may omit effects, facial animations or a separate intro.

**Looping Cheer replacements** — For two different mods on the same looping Cheer, link each mod to a separate block. Leave one other unlocked looping Cheer unused as a spare. Three different mods on the same Cheer need two spares. Check the props and animation on a viewer before a show. Plain `/cheer` is a one-shot and cannot be routed this way.

Supported Cheer commands include `/cheeronblue`, `/cheerwaveyellow`, `/cheerjumpred`, `/cheeronbright`, `/cheerwaveviolet`, `/cheerjumpgreen`, `/cheerrhythmred`, `/cheerlightyellow`, `/cheeronorange`, `/cheerwavepink`, `/cheerjumpindigo`, `/cheerrhythmviolet`, `/cheerrhythmbright`, `/cheerlightblue`, `/cheerlightgreen`.

Motif accepts 32 other standard loop sources in addition to its dance hosts. If a mod is missing from the dance filter, enable **All animations** and use **Mark as dance**. A start animation alone cannot supply a loop. Dances replacing the same emote need compatible files, a shared character path and an eligible spare dance. Different emotes can use different character paths. If a conflict appears, check the indicated block and time and choose a compatible variant for that emote. Test on a dedicated collection first.

Choose **Emote Replacements** when two different mods replace the same dance. Motif temporarily assigns the dances to separate in-game emotes. For example, a verse and chorus may both replace Bee's Knees. Standard playback uses the same active replacement for both.

1. Add each replacement from **Music → Dance mods**. For an older block, select it and choose **Link dance** or **Relink**.
2. Choose **Run set → Local options → Emote Replacements**. Check the proposed host emotes, tracks, movement files and timing. A host is an unlocked dance Motif can temporarily use for another replacement.
3. Use **Rehearse without changes** to preview the routed cues. Return to Emote Replacements for a live run.
4. Confirm the Penumbra collection is dedicated to your character. Temporary redirects affect everyone using that collection. If it is shared, back out before preparing.
5. Cancel any current emote. Choose **Prepare slots and redraw**. Wait until your character is fully visible and the paths are verified.
6. Confirm the live emote prompt and choose **Perform prepared set**. Keep Motif Sets open during playback.
7. Choose **Stop and restore** when finished. Cancel any remaining dance in XIV. Follow any restoration notice before preparing another set.

There is no fixed four-dance limit. Capacity depends on the supported dance families, eligible hosts, emotes reserved elsewhere in the set and compatible character animation files.

### Example for a verse and chorus

Both *Verse* and *Chorus* replace Bee’s Knees. If you use ordinary playback, you may see the same active replacement twice. Link each block to its intended file, review the proposed alternate emote and rehearse. Prepare the temporary replacements only after confirming the dedicated collection. After restoration, check that your usual Bee’s Knees replacement is back.

## Choose how to share a performance

Run Set remembers **Allow full pose sharing with all connected pairs** and **Send chat and emote cues for this performance** independently for each Set on this PC. Both start off for a new, copied or imported Set. Clear either checkbox to turn it off for future runs. Before performing, review your connected pairs and the lines in **Review cues**. Rehearsal previews cues locally.

To share audio alone, clear **Compatible Sync** before starting the PlayerSync countdown. Choose **Practice** before preparing to keep the soundtrack local. The experimental Motif Live and Hybrid modes below require **Settings > Mods > Advanced > Show Motif Live**. If you already created a room, choose **Close room and change mode** before switching. Ordinary in-game emotes and other sync plugins work independently.

| Performance mode | Who hears the music? | Who gets dance timing? |
| --- | --- | --- |
| Local | You | Motif shares no timing |
| Compatible Sync | You | Compatible paired viewers receive speed via LivePose |
| Motif Live | You and room listeners | Room listeners if you enable timing |
| Hybrid | You and room listeners | Compatible pairs receive speed and room listeners can receive timing |

### Compatible Sync

**Compatible Sync shares your entire current LivePose state with potentially all connected pairs, including people outside a private room.** Only enable it when comfortable sharing that state. No Motif room, audio or automatic position correction is included in Compatible Sync alone.

1. Enable Simple Heels and LivePose on the performer and start at normal speed. Use a willing paired viewer with compatible sync software. To isolate this path, leave Motif Live disconnected on the viewer.
2. Choose **Compatible Sync** or **Hybrid**, then check **Allow automatic pose sharing for this set run**. For Hybrid, also prepare a broadcast room as described below. Choose **Perform in game** or complete Emote Replacements.
3. Test sustained 75%, 100% and 185.9% cues. Motif sends whole percentages (186% for 185.9%). During ramps it samples changes at most twice per second. The counter measures local tag updates. Only the viewer can confirm delivery.
4. Pause during a slow cue and verify normal speed. Resume and verify the cue returns. **Stop sharing pose** leaves the performance running with local speed control. **End broadcast** ends the room only. Stop the set to finish both.
5. Motif tries to return LivePose to 100% on interruption or stop. If the plugin becomes unavailable, the character disappears or another tool changes the override, check speed manually. Use the LivePose GUI to restore normal speed and confirm with your partner. Previously shared data cannot be recalled.

Hybrid viewers should use 0.7.4.1 or later before enabling speed following. Motif checks the target's LivePose tag periodically and pauses its own slot control when it sees a custom speed or cannot decode the tag. Brief overlap is possible. If playback looks too fast or slow, stop following speed and listen to audio only. Loop correction requires sharing timing and position.

**Example for two audience members** — One viewer already receives your shared LivePose data. Another only wants the music. In Hybrid mode the first may see speed changes without a room code. The second joins the room and can leave speed following off. Ending the audio broadcast does not stop pose sharing. Use **Stop sharing pose** separately or stop the whole set.

## Join a show

Both the host and each listener must turn on **Settings > Mods > Advanced > Show Motif Live** to use these experimental rooms. Regular PlayerSync performances work with this switch off.

1. Ask the performer for the relay address and the **room code**. You do not need the host key or a copy of the songs.
2. In **Motif Live**, paste the address and audience code. Select **Watch & Listen**. A connected room can be quiet until the host starts.
3. Set your own volume. If you just want music, you’re done. You can browse other pages while listening.
4. To compare timing, target the consenting performer and choose **Compare current target**. Keep them targeted. If the room is audio-only, the performer must create another room with timing enabled.
5. Choose **Leave room** to disconnect. Do this before testing a different room.

### Audience mini player and volume

When connected, browse other pages or close Studio to switch to the small audience player. You can also choose **Mini player** in the bottom bar when no other local track is playing. **Open Motif** returns to Studio. Choose **Leave room** or close the audience mini player to disconnect.

**Volume** and **Mute** control all Motif audio on your computer, including the live stream. The volume slider on Motif Live, the bottom player and the audience mini player use the same setting. If you start local music while listening, you can hear both sources.

Performers can adjust **Broadcast level** in Run Set or beside the on-air controls during a performance. It starts at 100% for each new run. Lower it to reduce the audio sent to every listener. At zero, the room stays connected in silence. Listeners may hear changes after a short buffering delay. Your local mute and volume remain independent.

### Compare and follow a dancer

Keep the same person targeted for both readings.

1. Hold 100%, 75% and 125% for several seconds each. Compare planned speed with the local animation slot on each plateau. A planned 75% and observed 100% gives a gap of +25 percentage points. If the emote differs, wait for the transition or check the target.
2. Set time is sampled when preparing audio. Audio packet time marks the packet start. Neither measures network delay or exact animation phase. Samples arrive about four times per second. Comparison alone leaves the animation unchanged and cannot identify which sync plugin delivered a change.

Speed alone works with the 0.7.3.0 relay. After comparing, confirm you have the correct performer targeted. Matching emote IDs alone cannot establish identity. Enable **Follow performer animation speed** to change how that dance plays on your PC. Leave it off for read-only comparison. No PlayerSync or Simple Heels integration is required for speed following. Custom dance assets still need to be available locally.

- Keep the performer targeted while browsing or listening in the mini player. Switching targets stops following. To stop manually, choose **Stop following speed**, choose **Stop comparing**, or use **Stop following speed** in the mini player.
- Motif follows samples between 25% and 200% on a matching timeline. Ramps update about four times a second. Speed alone cannot align animation frames.
- On pause, stale timing or a mismatch, Motif waits for matching samples. It attempts to restore the original speed only while the same player, emote, timeline and last applied speed still match. If the slot returns to 100%, Motif retries while following and counts normal speed resets. This can also override another tool deliberately restoring 100%. Stop following before using other speed controls. A different unexpected speed stops following. Check the local slot before re-enabling.
- Test at 75%, 100% and 185.9%. During 75%, turn following off and check that the local slot returns to 100% while music continues.

### Correct loop drift

1. Update the relay and both plugins. Before creating a room, enable **Share dance timing** and **Share loop position and duration**. The room receives elapsed loop time and duration in milliseconds. No animation files are transferred.
2. Join during the dance, target the performer, compare and follow speed. Check **Loop gap** before enabling **Correct loop drift**. Positive means the viewer is behind by the shortest path around the loop. A slot snapshot can show 100% between retries even when movement visibly speeds up.
3. Correction requires matching emotes, verified loops and equal durations. After two consecutive gaps of at least 140 ms in the same direction, Motif can reposition the local animation. It waits at least 1.5 seconds between corrections. A visible jump is possible. Turning correction off leaves speed following active and keeps the current position.
4. Network transit and audio device latency are unmeasured. Treat the gap as an estimate. If the count climbs continually or movement jumps repeatedly, turn correction off. A matching duration cannot establish that both clients loaded identical mods.

**Example** — If the dancer is at 0.05 s in a 10-second loop while you see 9.95 s, the difference across the loop boundary is just 0.10 s. This is below the correction threshold. A single snapshot is not an end-to-end latency measurement.

## Host a broadcast

Use the 0.7.3.3 relay for this build. For a private rehearsal start with two PCs and a single invited listener. The relay operator can access the audio. Share only music you have permission to broadcast.

### Prepare the room

1. Start the relay using the included README. For local tests, the default address is **http://127.0.0.1:17871**. Different PCs need a shared HTTPS relay. Use only a trusted relay and keep its private host key to yourself.
2. As performer, open a set and choose **Run set → Local or Motif Live → Performance mode → Motif Live**. Enter the relay address and host key. Confirm you have permission to share every track. Choose **Create broadcast room**.
3. Choose **Copy room code**. Send that invitation and the shared relay address privately to listeners. Anyone with a valid code can listen. The unused room expires after five minutes.
4. As listener, open **Motif Live**, enter the relay address and the code under **Audience room code**, then choose **Watch & Listen**. You can browse other pages while listening. The waiting room is quiet until the performer starts.
5. As performer, choose **Perform in game** or finish the **Emote Replacements** workflow and perform. Rehearsing closes the prepared room and stays local. Look for **ON AIR** in the player. The count updates once audio starts.
6. To listen from the middle, join with the same code. Listeners follow the current set position, including trimmed tracks, song changes, pauses, seeks and silent choreography. The audience hears buffered audio with a short delay. The displayed position is the received timestamp.
7. Each listener controls **Volume** and **Mute** on their own PC. The performer's local volume and mute do not affect the stream. **End broadcast** leaves the local performance running. Stopping the performance or reaching the end closes the room. **Leave room** disconnects a listener.

### Decide what to share

- **Audio** carries the set’s selected soundtrack in quarter-second packets. Motif does not capture your microphone or the game’s sound mix.
- **Share dance timing** adds the confirmed emote ID, planned speed and set time.
- **Share loop position and duration** adds the current animation clock for supported loops. Both participants need compatible versions.
- **Compatible Sync** is separate. It can share the full current LivePose state with existing pairs outside your room. Keep it off for a private audio-only broadcast.

### Check the connection

A relay on your PC can be tested at `http://127.0.0.1:17871`. On a second PC that address points back to the listener. Use a shared HTTPS address for a remote test. If you use a private network, confirm that both machines are connected and authorized. Keep the Node relay and any foreground proxy running.

If the host restarts the relay, create a fresh room. A generated host key can also change. Send listeners the new audience code privately. Never include the host key in a screenshot or bug report. See **relay/README.md** in the source archive for setup and limits.

### Try a standalone demo

On **Motif Live**, enter the host key and choose **Create demo room**. Copy the code for your listeners, choose an original song, then **Broadcast demo**. You hear the returned audio. Demo hosts must stay on Motif Live while broadcasting. Listeners can browse and use the mini player.

## Scheduling

1. Save your Motif Set. On **Home**, select the performance date and choose **+ Booking**. You can also choose **Schedule** beside a saved set or **More → Schedule** in the editor.
2. Choose the set, enter the club and either a location note or a housing address, and check the date (YYYY-MM-DD) and local time (24-hour HH:mm). For a 9 PM show, enter **21:00**. Save the booking.
3. On Home, mint dots mark booked days. Select a day to see its bookings in time order. Click the time and set name to open the editor. If another draft has unsaved changes, choose **Save and open** or **Keep editing**.

Bookings use local clock time and never start playback automatically. Add another booking to use the same set at a second venue. To reschedule, choose **Edit** on the original booking. Removing a booking leaves the set intact.

Renaming a set keeps its bookings. Duplicating a set leaves the dates with the original. Deleting a set removes its bookings. Back up **sets.json** before switching to an older build that cannot preserve bookings.

### Travel to a booking

1. On **Home**, select the booked day and choose **Edit**. Existing location notes stay in place. For travel, add the address separately under **Lifestream travel**.
2. Choose the **Server** and **Housing district**, then type the ward (1–30) and plot (1–60). Check the command preview and save the booking.
3. When you are ready to travel, choose **Take me there** on the Home booking. Hover to preview the command. For example, Balmung, Mist, ward 1, plot 30 sends `/li Balmung mist 1 30` to Lifestream. Travel begins only on click. Lifestream handles the trip and any travel restrictions.

If you see **Enable Lifestream**, enable the plugin in Dalamud. For venues without a house, choose **Clear address** and enter directions in **Location or notes**. Motif never sends notes as commands.

**Example** — Book *Friday opener* for Friday at 21:30 local time. Select Friday on Home, open the booking and check the set name. If the venue moves, edit the address on the booking. Your choreography stays the same. Confirm local time with remote dancers before the event.

## Backup and recovery

### Settings and recovery points

Open **Settings > Support** and expand **Backup & Restore**. Finish your set, stop playback and wait for imports and scans to finish. Save your edits first. If you see a temporary redirect warning, resolve it before restoring.

- **Back up now** saves the existing sets and bookings, playlists, movement mappings, performance assignments and preferences in a ZIP under **Backups** in the Motif configuration folder.
- **Export ZIP...** lets you choose another folder. Enable **Include music in export** to include supported audio inside Motif's Music folder, including hidden copies. Keep external songs and Penumbra mods separately. Linked folders, cover caches and redirect recovery tickets are excluded.
- On the first launch of a different plugin version, Motif backs up existing saved data before importing or loading the library. It keeps five automatic archives. Manual and pre-restore archives stay until you remove them. Automatic backups exclude music. If a backup fails, preserve a separate copy and reload to retry.

**Example** — Before updating, export your library with music to another drive. Keep that ZIP private. It may contain audio, local paths, performance names and venue details.

### Restore a saved library

1. Choose **Review** beside a recovery point or **Choose backup...** for a trusted Motif ZIP.
2. Check the date, version, list of documents and song count. Restoring a listed document replaces it in full. For example, restoring an older sets.json also replaces its bookings. Documents absent from the archive stay as they are.
3. Choose **Cancel restore** to leave everything alone, or **Confirm restore** to proceed. Motif checks file contents and backs up existing saved documents first. A song at the same path with different contents blocks the restore. Existing songs are never overwritten.
4. Wait for the result. After success disable and re-enable Motif in Dalamud, then check your set, music, movement mappings and schedule. When moving computers, check your Penumbra folder and external paths in Settings.

**Alpha 0.8.0** also checks for unfinished performance assignments and preferences. If Motif finds `assignments.json.tmp` at startup, it locks performance saves and permanent music deletion. If it finds `browser.json.tmp`, settings changes are temporary. The last saved file and the unfinished draft can contain different work. An automatic backup does not include the draft.

For example, if your most recent emote pairing is missing after a crash, unload Motif and copy the whole profile, including Music, Backups and every .tmp and .bak file, to a separate dated folder. Keep that copy untouched. Compare the saved and unfinished files on a disposable copy. Only move an unfinished file aside after preserving it. Reload Motif and confirm which edits survived before saving again. Never replace the saved file blindly with a draft.

If you see an unfinished save warning, preserve the entire profile and the .tmp file before moving the unfinished save out of the active folder. After an interrupted restore, leave **Backups/RestorePending** in place. Motif attempts rollback before loading the library. If another program has changed a file, keep all copies and seek help before retrying.

### Before updating

1. Finish your performance and choose **Stop and restore** if using Emote Replacements. Resolve any pending restore message first.
2. Close the game or unload Motif after playback stops. Locate Motif’s plugin configuration folder in your XIVLauncher profile. Look for the files below. The folder containing the development DLL is a separate location.
3. Copy the entire configuration folder, including **Music** and its subfolders, to a dated backup. Keep your Penumbra mods separately. If you used external audio, keep the originals as well.
4. After the update, verify one playlist, one saved set, one edited movement and one booking before deleting any old copy.

| File or folder | What you would miss |
|---|---|
| `sets.json` | Timelines and linked bookings |
| `movements.json` | Movement nicknames, assignments, duration overrides, favorites and manual dance marks |
| `assignments.json` | Single-emote performances |
| `playlists.json` | Saved queues |
| `browser.json` | Preferences and exclusions |
| `Music` | Imported copies and generated tracks |
| `motif-lab-recovery.json` | Information about an outstanding temporary redirect, when present |

### If a restore is pending

Keep the recovery file. Enable **Settings > Mods > Advanced → Show Movement Lab** and check restoration status. Avoid preparing another set or replacing the configuration folder until the temporary redirects are resolved. If you need help, report the exact message and how the performance ended.

If recovery pauses after a restore, keep the entire profile, including **Backups/RestorePending**. Close Motif and copy the folder before troubleshooting. Keep any locally edited files separately. A damaged recovery copy needs a known good replacement. Avoid deleting the pending folder or editing its journal.

For an ordinary backup restore after a bad update, keep a separate copy of the current folder first. With Motif unloaded and no recovery pending, restore the complete matching backup. Reopen Motif and check the same four items. If files are missing, avoid saving over the affected set while you investigate.

### Retry after repairing a playlist or set file

In the development build, a damaged playlist or set catalog locks changes to that catalog. Keep a separate copy of the entire folder, including the damaged file and any backup. If a performance or temporary redirect is active, stop and restore it first.

1. Check the affected filename. Playlists use **playlists.json** and Motif Sets use **sets.json**. The matching **.bak** file, when present, contains an earlier version.
2. Restore a known good copy under the original filename. Keep the backup intact. An older copy may be missing recent edits.
3. On **Playlists**, choose **Retry loading playlists**. On **Motif Sets**, choose **Retry loading sets**. Each button rereads its own file. Neither automatically replaces your data.
4. Check the playlist order or set timeline and scheduled dates before saving. If the file is missing or still unreadable, the retry keeps changes locked. Keep your backups and avoid editing the damaged file in place.

## Troubleshooting

### Share a diagnostic report

A PlayerSync warning about a local redraw during playback means shared audio may have been interrupted. Check whether the music continued. For comparison, repeat the same routine with the same starting outfit and change just one effect, such as animated glow. A redraw alone cannot confirm sound loss.

1. After the problem, open **Settings > Support > Diagnostics** before reloading Motif. If you're already on the page, choose **Refresh preview**.
2. Review the snapshot. Each line identifies the run, elapsed time since opening Run Set, timeline position, severity and action. A request alone does not confirm that the game or another player received it.
3. Choose **Copy diagnostic report** or **Save report**. The file is saved as `Motif-report-….txt` in Motif's plugin configuration folder, next to `browser.json`. Share just the report and what you expected to happen. For sensitive issues follow SECURITY.md.
4. For timing issues, enable **Detailed cue logging for this session** before starting another run. Reproduce the issue, then refresh the preview.

#### Read the host summary

A host is the emote ID Motif asks XIV to play. With replacements, the original dance and the assigned host can have different IDs. Look up the host number first. For example, if a dance was assigned to Bomb Dance, look for **Host #109**.

- **Run** starts when you open Run Set. The summary keeps the last two runs with host activity in memory. Opening an empty setup does not displace a report. Rehearsal does not count as a live cue.
- **First issue** preserves the earliest problem for each host, even if a retry succeeds. Read the last cue and confirmation counts to see what happened afterward. A decline followed by a confirmation can indicate a successful retry.
- **Soundcheck** and **Individual test** show their latest local results separately. Native and command counts include requests from tests and playback. A dispatched command does not establish that XIV played the dance.
- **Upload** reflects local PlayerSync log activity when monitoring was enabled. A cached file can produce no event. An ended attempt cannot establish receipt. Ask a paired observer what they saw and heard.
- **Show only hosts with issues** filters the host rows, leaving the recent event list intact. Copy and Save use the displayed snapshot. Turn the filter off to include all hosts.

The report counts earlier events that have rolled off the 250-event history. Both host summaries survive rollover. **New activity** means the preview is behind. Copy and Save use the displayed snapshot. Choose **Refresh preview** to include the latest results. Changing the host filter or detailed logging also refreshes the snapshot.

Save a report before reloading Motif. Nothing is uploaded automatically. Reports exclude chat contents, character and design names, song titles, local paths, room keys and raw Dalamud logs. Choose **Clear history** and then **Confirm clear** to remove both host summaries and all session events, including new activity since the preview. **Keep history** cancels. Saved reports, the clipboard and Dalamud logs are unchanged.

| Symptom | First thing to check |
|---|---|
| Only the last few cues play | Run set uses the current playhead. Choose **Return to start**. |
| Music plays but the character stands still | Preview and rehearsal are local. Check the selected playback mode. |
| Another player still sees the dance after Stop or a natural ending | Stand still for a few seconds and ask what they see. Compare the same final movement in **PlayerSync** and **Dance only**. In **Diagnostics**, **Waiting for standing pose** means XIV blocked idle after the soundtrack stop cue. Motif checks again during cleanup. **Standing emote accepted** records local acceptance. **Local fallback** only resets your view. Take a step to end the loop if needed. |
| Two blocks play the same replacement | Verify the linked files differ and use Emote Replacements. |
| Emote Replacements is absent | Check for different linked replacements of the same supported emote. Repeating one linked dance does not require slots. |
| Not enough hosts | Review locked dances, hosts already used in the set and missing loop files. Try fewer conflicting replacements. |
| A transition is late | Check **Finish loop**, loop duration and the quick-change warning. |
| No room to add a block | Move the playhead into empty space, shorten a neighbor or add music. |
| A song is missing | Restore the local audio file before starting the set. |
| Restoration is pending | Enable **Settings > Mods > Advanced → Show Movement Lab** and check **Movement Lab** for recovery status before starting another performance. |
| Hum or another replacement is missing | Enable All animations, check the assignment, then use Mark as dance. Check hidden groups if it still does not appear. |
| I can hear the set but cannot follow speed | Check timing sharing, your selected target and whether the viewer has an existing LivePose override. |
| Audio works on the host only | Check the listener’s network access and relay address before trying a fresh room code. |
| The first dance is interrupted during a long intro | Increase XIV’s idle animation delay beyond the lead-in or start the first cue earlier. |

**Playback reports an MMDeviceEnumeratorComObject cast error.** Version 0.6.8.7 automatically tries opening the default Windows playback device directly. Keep your existing music and try **Music Library → Play** again. If playback still fails, note the time and exact error. Check the Dalamud log for **Motif audio** to see whether the fallback ran.

**A live set stops unexpectedly.** Open **Settings > Support > Diagnostics** and enable **Detailed cue logging for this session**. Repeat just the transition, click **Refresh preview** and check the last movement events before playback closed. Record the set time and whether you ran with PlayerSync, local audio or Dance only.

For a looping dance, a brief idle reading usually has 300 ms to recover. With Emote Replacements, an idle reading that begins within 1.5 seconds of the first confirmed dance gets up to 900 ms. Motif does not restart a cancelled loop. For a movement that ends a few seconds in, use a longer Soundcheck to see how long it stays active.

### Send a useful bug report

Include your version, editor layout, performance mode, expected behavior, actual behavior and the smallest repeatable example. Say whether the issue appears on the performer, a listener or both. Redact character names, account details, private paths, room codes and host keys.

> **Example report** — “0.7.4.6, Guided, Local, dance-only. Add two eight-second blocks. Rehearse from 00:00, pause at 00:07 and resume. I expected the second cue at 00:08. The first cue stayed selected. Reproduced twice.”

## Advanced tests

### Show Motif Live

Experimental rooms are hidden by default, including after an upgrade. Turn on **Settings > Mods > Advanced > Show Motif Live** to reveal the page and the Motif Live and Hybrid modes in Run Set. Turning it off closes your active room or disconnects you from the show. The choice persists across restarts. The Mini Player shortcut `/motif live` works either way.

### Show Movement Lab

Movement Lab is hidden by default, including after an upgrade. For experimental tests, sync diagnostics or recovery, open **Settings > Mods > Advanced** and check **Show Movement Lab**. The sidebar updates immediately. Clear the checkbox to hide it again. Motif saves this choice across restarts.

You can use the Movement Library, trim dances, run emote replacements and share a set while Movement Lab is hidden.

### Test LivePose sharing without a room

This optional experiment requires Simple Heels with LivePose enabled on the performer. Pair with a willing viewer using compatible sync software. Leave Motif Live disconnected. The viewer can test without Motif. **Publishing replaces your local LivePose tag. Existing sync services may share your full pose with all connected pairs.** Use only when comfortable sharing that state.

1. Start at normal speed. Dance and run `/heels livepose speed 50`. Keep the LivePose GUI closed.
2. Open **Movement Lab → Sync check**. Under **Manual publish test**, check **Share my current pose and speed once** and choose **Publish current LivePose**.
3. Check the status and ask the viewer what changed. Local verification only confirms the tag on your computer. It cannot establish remote delivery or which service carried it.
4. Return to normal with `/heels livepose speed 100` and repeat publication. If necessary restore normal speed in the LivePose GUI. Closing the lab does not reset speed or retract previously shared data.

No automatic set updates are sent through this experiment. The existing Motif Live relay stays on 0.7.3.3.

## About Motif

### Spotlight tours

In **Settings > Help & Updates**, the guided tour controls stay visible but disabled during setup, playback, Soundcheck or a performance. They become available automatically when Motif is idle. **Reset tour progress** clears your saved tour step and leaves your Home checklist preference unchanged.

On your first visit to Home, Spotlight highlights **Tour this page**. Choose **Take the Home tour** to begin or **Got it** to dismiss the welcome. Use **Settings > Help & Updates > Replay welcome** to see the card again. Returning users can start from **Settings > Help & Updates > Replay introduction**. Choose **Tour this page** in the sidebar to highlight controls in the current workspace. The Home tour covers the sidebar, the calendar and **+ Booking**. Save a set to unlock bookings. In **Motif Sets**, start a tour in the library, **Quick Motif Set** or import review. In a guided draft, **Music**, **Movements** and **Review** each have a separate tour. Studio has its own editing tour and shares the playback walkthrough when you choose **Review set**. In **Run Set**, choose **Tour this page** for help with the current mode and preparation stage. Tours pause during soundcheck, countdown and playback.

Use **Back** and **Next** to move between steps. Clicking outside the card pauses a tour. Return to the same page and choose **Resume tour** to pick up where you left off. **Skip tour** clears the saved step. Tours only point to controls. They never press them or start a performance.

### Release announcements

Open **Settings > Help & Updates > Changelog** to read recent updates. Returning users see a one-time announcement on Home after installing each new version. Choose **View changelog** to see the details or **Got it** to dismiss it. To skip future announcements, check **Hide update announcements** in the changelog.

Open **About Motif** below Settings to check the installed version, read the credits, or expand **Third-party licenses**. The plugin ZIP includes **THIRD-PARTY-NOTICES.txt** and **NAudio-LICENSE.txt**.

*Inspired by Inara M.*  
*Stay Shiny.*

With thanks to Yuuki S., Sebastriel S., and anyone who has ever heard a song and been unable to stop themselves from moving.

## Release notes

**0.12.14 Alpha** checks paths per emote and preserves paired Songbird animations when assigning spare Cheers.

**0.12.13 Alpha** improves loop detection for dances packaged with secondary animations.

**0.12.12 Alpha** adds reusable dance variations, pre-preview trimming, separate frame adjustments for In and Out, and live comparison with the original loop.

**0.12.11 Alpha** adds **Trim dance** to the movement menu, marks trimmed ranges on the timeline and gives the library and selected movement equal space in the guided editor.

**0.12.10 Alpha** keeps guided tour controls visible and explains why they are disabled while Motif is busy.

**0.12.9 Alpha** flags new diagnostic activity, counts older events outside the preview and asks before clearing history. The About page includes Dakota F. and Genavieve D.

**0.12.8 Alpha** preserves unfamiliar settings when moving a profile and checks for conflicting edits before rolling back an interrupted restore.

**0.12.7 Alpha** reduces repeated work during long sets and releases unused waveform data when switching sets. Existing cues need no changes.

**0.12.6 Alpha** adds **Equip** for empty Wardrobe slots. You can leave occupied slots alone or allow replacement.

**0.12.5 Alpha** adds checks for group countdowns and audio device errors. No settings changes are needed.

**0.12.4 Alpha** improves automated checks for game services and playback. Your settings stay the same.

**0.12.3 Alpha** adds a per-host diagnostic summary. Early issues remain visible after the 250-event log rolls over.

**0.12.2 Alpha** stops Soundcheck at the preparation deadline. If Penumbra removal fails, Motif clears readiness immediately and retries cleanup every five seconds. Keep Penumbra enabled until restoration finishes.

**0.12.1 Alpha** adds developer checks for Soundcheck preparation and recovery. No changes to saved routines are required.

**0.12.0.10 Alpha** gives you five minutes after verification or a completed Soundcheck to start a prepared set. It also adds opt-in support for locked emotes during replacement preparation and individual tests. Soundcheck and performances use the same request method. Diagnostics identify the assigned host and distinguish requests from local confirmation.

**0.12.0.9 Alpha** stages Dance Only replacements in Penumbra's mod directory. Under Emote Replacements, enable **Watch PlayerSync animation uploads** before preparing in either mode. **Animation transfer details** shows each host emote and observed upload activity. Cached files may show no upload. Neither a local check nor an upload confirms what another player sees. Ask a paired listener to verify the dance.

**0.12.0.8 Alpha** improves soundtrack recovery. If Windows keeps an empty PlayerSync soundtrack folder open, Motif can now prepare the next set in a fresh folder. Locked files and unresolved replacements still block cleanup.

**0.12.0.7 Alpha** keeps the opening dance ready through standing pose changes during the countdown. Pose and Flower Shower can finish before the next movement. Motif allows a brief idle gap during a retry and reports more detail when playback stops.

**0.12.0.6 Alpha** improves dance endings for paired viewers. Run Set remembers your PlayerSync channel and saves pose and cue choices per Set. Motif Live is opt-in. Group choreography is paused. To share a routine, export a single Set.

**0.8.7 Alpha** adds Performance Cues. Click an empty spot in the Cues lane or choose **+ Cue**. Choose Say, Yell, Shout or Custom emote and type the text without a command. For Game emote, enter a command such as /wave. Game emotes can interrupt dances. Use Expressions for faces. Click a cue to edit, duplicate or delete it. Drag to move it. Leave two seconds between cues.

Review the lines in Run Set. Check the saved **Send chat and emote cues for this performance** choice before performing. Rehearsal previews cues locally. The Mini Player shows the next cue. Seeking skips crossed cues and going back never resends them. Stop and start a fresh run to repeat a cue. Use public channels responsibly.

**0.8.6 Alpha** adds Dance only and Dance + music. Prepare a PlayerSync soundtrack, choose the time spent checking each dance, and use Freeze to hold a pose. Practice with local music to scrub through a transition.

**0.8.5.3 Alpha** keeps Run Set open while you interact with XIV, recognizes idle poses during preparation and prepares linked original dances alongside Emote Replacements. Stop and restore reverses temporary changes.

**0.8.5.2 Alpha** moves playback preferences to Review, preselects Compatible Sync with per-run consent and applies Silence music during Emote Replacements.

**0.8.5.1 Alpha** keeps Run Set open on outside clicks and checks for remaining music redirects during temporary preparation.

**0.8.5 Alpha** adds temporary bundled music controls and a read-only PlayerSync target check. Sound delivery needs two-player testing.

**0.8.4 Alpha** adds movement notes and optional temporary Penumbra pack preparation. Check your character after preparation and restoration.

**0.8.3.1 Alpha** fixes minimum animation length checks for unread dances in Quick Sets. The timeline and inspector now use custom labels or mod names and the inspector keeps variant details.

**0.8.3 Alpha** adds a Penumbra dance check, temporary loop priority, mini player expression countdowns and a minimum animation length for Quick Sets. Dance titles are clearer and /motif toggles Studio.

**0.8.2 Alpha** adds Quick Motif Sets, drag-to-reorder dances, editable movement timing and a facial expression lane.

**0.8.1 Alpha** adds song fades, dance expressions, larger editing controls and edge snapping when dragging dances. Test facial expressions in game before a show.

**0.8.0 Alpha** adds recovery checks for interrupted saves and protects music referenced by saved work. Rehearse a copy of an existing set before performing.

### Earlier builds
 Use the chapters above for current controls.

- **0.7.4.7** highlights movement search in Guided and Studio. It also counts the final partial waveform bucket toward the size limit and checks backup metadata before restoring files.
- **0.7.4.6** adds 15 looping Cheer variants and 32 other standard loop sources for Emote Replacements, including /hum and /confirm, and keeps saved loop timing when a mod file becomes unavailable. Without a saved duration, New Performance offers a rescan or manual timing. The source includes the expanded automated tests and in-game checklist.
- **0.7.4.5** recognizes Hum, adds Mark as dance and simplifies the movement editor, Create menu and Mini Player opacity control.
- **0.7.4.4** adds set cards with timeline previews, search and upcoming bookings, a reordered sidebar, page introductions and changing Home messages.
- **0.7.4.3** adds music-free sets, defaults to Guided for new layouts, applies saved trims automatically and renames Performance Slots to Emote Replacements.
- **0.7.4.2** hides Movement Lab by default and groups sharing choices in the Performance mode menu.
- **0.7.4.1** adds per-run Compatible Sync, Hybrid mode and listener checks for LivePose speed overrides.
- **0.7.4.0** adds an opt-in manual LivePose publication test.
- **0.7.3.3** adds opt-in loop timing, drift correction and an audio-only status message.
- **0.7.3.2** retries normal speed resets and adds explicit follow and stop buttons.
- **0.7.3.1** adds experimental viewer-side speed following for the selected performer.
- **0.7.3.0** adds optional read-only speed comparison alongside live audio.
- **0.7.2.1** keeps listeners connected across pages, adds an audience mini player and separates local volume from Broadcast level.
- **0.7.2.0** adds private audio broadcasting for Motif Sets. Both listener and performer need the new plugin. Update the relay before creating a set room.
- **0.7.1.3** allows silent endings with a save warning and adds End at music. Credits now use surname initials.
- **0.7.1.2** adds speed-aware timing, Fit to block and optional Ripple Editing. Plugin and relay code use AGPL-3.0-only.
- **0.7.1.1** adds the About page, credits and third-party license notices.

- **0.7.1.0** introduces Motif Live private demo audio rooms with a separate relay.
- **0.7.0.0** adds an optional group timing simulation in rehearsal with two delayed followers and an interruption test.
- **0.6.9.1** adds optional Lifestream travel for bookings and confirmed deletion from the Motif Sets list.
- **0.6.9.0** adds a Home calendar, bookings for saved sets, Mini Player position lock and opacity, cue colors and an idle countdown reminder.

- **0.6.8.7** adds a second way to open the default Windows playback device when NAudio reports a cast error.
- **0.6.8.6** adds live cue diagnostics and a short startup grace period for Emote Replacements.
- **0.6.8.5** enlarges the playback controls and adds automatic Mini Player opening for live sets.
- **0.6.8.4** adds a floating mini player for running sets.
- **0.6.8.3** adds the Guided movement browser and moves track controls below the timeline.
- **0.6.8.2** adds six optional Motif Originals demo songs.
- **0.6.8.1** enlarges Guided steps and groups playback and editing controls below the timeline.
- **0.6.8.0** adds Studio and Guided under Settings > Playback > Motif Sets layout.
- **0.6.7.12** updated the Motif logo and clarified performance volume and fade units.
- **0.6.7.11** added standard emotes to Performance creation and insertion after a selected block.
- **0.6.7.10** added standard emotes, compact mod choices and automatic block fitting.
- **0.6.7.9** added folder browsing, labeled volume controls, set creation from the sidebar and step-by-step performance guidance.
- **0.6.7.8** added automatic full-length movement placement, optional gap fitting and tempo suggestions.
- **0.6.7.7** added the detached editor, Mini controller, precision dragging, range handles and preview speeds.
- **0.6.7.6** added experimental visual scrubbing, pose hold, In and Out points, and loop preview.
- **0.6.7.5** expanded trimming to named and special emotes.
- **0.6.7.4** added duration estimates for predictive, spline and quantized animation files, plus manual timing.
- **0.6.7.3** introduced experimental local dance ranges.
- **0.6.7.2** highlighted the song selected for audio trimming.
- **0.6.7.1** separated movement and timing tools and redesigned Run set.
