# Motif Live relay 0.7.3.3

To share loop position, update both plugins and the relay to 0.7.3.3. Preserve X-Motif-Position and X-Motif-Sync request headers. POST /create-position enables format 4, adding two little-endian integers to format 3 for loop position and duration in milliseconds. Two zeros indicate unavailable timing. Older listeners receive format 3 or 2.

Motif Relay by Cilian. AGPL-3.0-only. See LICENSE. The complete relay source is relay.cjs.

For private testing only. Requires Node.js 24. No npm packages needed.

## Group countdown (0.12 preview)

Restart the updated relay before testing. Forward POST /group/create, /group/poll, /group/start and /group/leave with Authorization, X-Dancer, X-Length, X-Count and X-Delay. Use HTTPS for separate PCs. Keep the host key with the leader. Only share the one-use group code with your dancers.

1. Each dancer opens their role at 00:00. In Run Set choose Dance only or local audio, review permissions and use active mods. Choose Keep settings for bundled music if needed. Open Group start near Perform in game.
2. The leader selects Lead this group, enters the host key, sets 2–10 dancers including themselves and chooses 3, 6, 10 or 15 seconds. Create the group and copy the code.
3. Each other dancer enters the same relay address and the group code and selects Join and ready up. Check roles verbally. The relay checks duration and counts connected sessions. It cannot verify identities or role assignments.
4. Stay idle on Run Set. The leader can start once all slots are ready. Withdrawing during countdown cancels the room. A last-second disconnect or cancellation may reach others too late. After launch each dancer stops independently.

The countdown carries timing and anonymous session data only. Each PC runs its own timeline. Network delay, frame stalls and audio startup can affect timing. Waiting rooms expire after five minutes. Recreate the room for each attempt.

## One PC
Stop any older relay before launching this version. Extract the archive. On Windows double-click Start-Relay.cmd with Node.js installed, or open PowerShell in this folder and run:

    node .\relay.cjs

On each client, enable **Settings > Mods > Advanced > Show Motif Live**. Experimental rooms and the Motif Live and Hybrid performance modes are hidden by default in Alpha 0.12.0.10.

Keep the console open. Copy its temporary host key into Motif Live on this PC. The default address is http://127.0.0.1:17871. Create a room and broadcast a demo to hear the returned stream. Press Ctrl+C in the console when finished. The host key changes on restart unless MOTIF_HOST_KEY is set to 32 lowercase hexadecimal characters.

## Separate PCs
Run the relay once on a host you control. It binds only to 127.0.0.1. Put an HTTPS reverse proxy on the same machine using a trusted certificate and a dedicated hostname. Both clients use that HTTPS origin. Do not expose the plain HTTP port. Example Caddyfile after configuring DNS (replace the example hostname):

    live.example.org {
        reverse_proxy 127.0.0.1:17871 {
            flush_interval -1
        }
    }

Forward Authorization, disable buffering, caching and compression, and allow streaming responses for at least six minutes. Avoid logging credentials or request bodies. Restrict access to testers. The relay operator can access audio. This prototype has bearer invites, no accounts and no end-to-end encryption. Keep keys private. A publisher needs a round trip under 250 ms to sustain playback.

Only the broadcaster needs the host key. Listeners receive the room code. For a set, use Run set > Local or Motif Live > Performance mode > Motif Live or Hybrid > Create broadcast room. Share the room code, then perform. For a demo, use Motif Live. Sets require 0.7.2 or later. For optional timing use 0.7.3 on both PCs and preserve the X-Motif-Sync request header. Format 3 appends three little-endian integers to each set packet (emote ID, planned speed in tenths of a percent, set clock in milliseconds). Older listeners receive format 2 without timing extras. Preserve the X-Motif-Format response header. Each room allows nine listeners plus the host monitor. Expect approximately 0.71 Mbps per stream plus overhead. Rooms end after one demo or one performance (maximum eight hours including pauses), five minutes waiting, or five seconds of stalled upload. No audio files are written by the relay.
