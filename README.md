# Motif 0.12.13 Alpha

[![Plugin downloads](.github/downloads.svg)](DOWNLOADS.md)

<img src="icon.png" alt="Motif" width="96">

*Every movement deserves a soundtrack.*

Share choreography with **Motif Sets > Export > Export .motif**. Recipients can match their own music, dances and designs before saving a separate copy. Set notes are optional on export. Open them from the editor or Mini Player, or keep a separate studio notebook in Motif Sets.

Motif is a Dalamud plugin for Final Fantasy XIV. Build a dance around one song, choreograph an entire show, or perform alongside a live DJ.

## Getting started

1. In Dalamud Settings, open Experimental and add this custom plugin repository. Enable it and save.

   https://raw.githubusercontent.com/WholeHorizon/Motif/alpha-feed/repo.json

2. Install Motif from the plugin installer and type /motif in chat. Choose **Tour this page** for help anywhere in the studio.
3. Scan your dances in **Movement Library**, then choose **+ Create → Quick Motif Set**. Pick a soundtrack or a live DJ and save your set.
4. Open **Run Set** to rehearse privately or use **Soundcheck** to preload dances for your audience. Review outgoing chat and emote cues before enabling them for a performance.

## Testing a performance

Use the [two-client checklist](Motif-In-Game-Acceptance.md) with a paired observer. After a problem, open **Settings > Support > Diagnostics** before reloading Motif. Choose **Refresh preview**, then **Copy diagnostic report** or **Save report**. Include what the observer saw and heard. A local confirmation alone cannot establish audience playback.

## Run Set in this Alpha

A standing pose change during the PlayerSync countdown no longer cancels your first dance. If **Pose** or **Flower Shower** finishes before the next movement, the timeline keeps running. Use **Stop** to end the set.

Choose **SFX / Enhanced** (priority 220) or **BGM / Jingle** before preparing. Motif remembers the last channel that reached Ready. Check the matching XIV volume on both PCs. At Stop or the natural ending, allow a moment for XIV to accept the return to idle after the soundtrack stops.

Run Set remembers full pose sharing and chat/emote cues independently for each Set on this PC. New, copied and imported Sets start with both off. Review the choices before performing, and uncheck either to disable it for future runs.

Experimental rooms are hidden by default. Enable **Settings > Mods > Advanced > Show Motif Live** to use them. Group choreography is paused while we work on it separately. Individual Set sharing is still available.

## Inside the studio

Share playlists through PlayerSync with a Mini Player. Pick nearby cues by time, shuffle matching tracks in Free Play and see what plays next. Cue text is clearer in Sebastriel and Yuuki.

- Arrange music and movement on the timeline. Add expressions and timed Wardrobe changes with Glamourer.
- Mix any of three layouts with your preferred palette, including Inara Edition, Cherry Blossom, black and crimson Yuuki and Sebastriel (formerly Golden Hour).
- Drag expressions between dances across songs. Expression labels stay readable at boundaries. Drag a Wardrobe marker to move its changes together.
- Settings has five tabs. Find the changelog under **Help & Updates** and review a diagnostic report under **Support** before sharing it. Update notices now cover patch releases too.

- [Start with an eight-second rehearsal](Motif-Wiki.md#first-rehearsal) or open Motif-Wiki.html offline.
- [Build on Windows](BUILD.md) and [find your way around the code](CONTRIBUTING.md).
- [Run the optional audio relay](relay/README.md).

## Before you upgrade

Alpha is opt-in. Unload Motif before copying your files. Enable only one Motif feed at a time. Keep a full copy of your profile, including Music, before testing upgrades.

- [Alpha milestones](Alpha-Milestones.md) and [in-game acceptance](Motif-In-Game-Acceptance.md)
- [Release process](RELEASING.md) and [private reporting](SECURITY.md)

## Development

[Maintainer guide](docs/maintainers/README.md) and [stabilization checklist](docs/maintainers/roadmap.md)

## Licensing

See [LICENSE](LICENSE), [NOTICE](NOTICE.txt) and [third-party notices](THIRD-PARTY-NOTICES.txt).
