# The two workflows

Both are in `.github/workflows/` and both need a repository with Actions, which this machine cannot push to.

## `capture-macos-reference.yml` - the primary route

Automatic, on a push to `ui` or by hand. Builds the macOS app from source on a macOS runner, redraws every screen and
state through the app's own renderer, compares them against the committed references, renders frame-by-frame filmstrips
for the mark and Tempo animations, then probes real window and video capture. It fails loudly if the runner cannot show a
window, and it uploads its artifacts either way. See `tools/mac-capture/README.md`.

## `macos-interactive.yml` - so he can click the app himself

Manual only (`workflow_dispatch`), 45 minutes by default, 50 at most. It enables Screen Sharing on the runner, sets its
password from a secret, opens a public TCP tunnel on 5900 and prints the connection address in the run summary. It fails
before doing anything if the password secret is missing, because a session nobody can reach is worse than none.

The tunnel needs no account and no token. `tools/mac-capture/tunnel.sh` proves the VNC port is listening, then tries the
free SSH relays in order (pinggy's TCP relay first, localhost.run second), reads the address each one hands back, prints
the one that worked, and watches it: if the relay drops the session, the step fails and says after how many minutes. If
neither relay can carry it, the summary says so and prints each provider's own output, so the reason is in the run rather
than in a guess.

Secrets it needs, set in the repository settings and never in the YAML:

| Secret | What it is |
|---|---|
| `VNC_PASSWORD` | The VNC login password, at least 8 characters. He chooses it, and it is the only secret needed |

The password is registered with the runner's log mask first, so if anything were to echo it the log shows `***`. The
workflow itself prints the address and the username, never the password.

Cadence is a menu-bar app, so it opens with no window: the mark appears at the top right of the menu bar. The app is
already built at `vendor/cadence-mac/build/Cadence.app` when the session starts.
