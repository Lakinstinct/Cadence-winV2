# The two workflows

Both are in `.github/workflows/` and both need a repository with Actions, which this machine cannot push to.

## `capture-macos-reference.yml` - the primary route

Automatic, on a push to `ui` or by hand. Builds the macOS app from source on a macOS runner, redraws every screen and
state through the app's own renderer, compares them against the committed references, renders frame-by-frame filmstrips
for the mark and Tempo animations, then probes real window and video capture. It fails loudly if the runner cannot show a
window, and it uploads its artifacts either way. See `tools/mac-capture/README.md`.

## `macos-interactive.yml` - so he can click the app himself

Manual only (`workflow_dispatch`), 45 minutes by default, 50 at most. It enables Screen Sharing on the runner, sets its
password from a secret, opens an ngrok TCP tunnel on 5900 and prints the connection address in the run summary. It fails
before doing anything if either secret is missing, because a session nobody can reach is worse than none.

Secrets it needs, set in the repository settings and never in the YAML:

| Secret | What it is |
|---|---|
| `VNC_PASSWORD` | The VNC login password, at least 8 characters |
| `TUNNEL_TOKEN` | An ngrok authtoken, so the tunnel has a stable identity |

The password is registered with the runner's log mask first, so if anything were to echo it the log shows `***`. The
workflow itself prints the address and the username, never the password.

Cadence is a menu-bar app, so it opens with no window: the mark appears at the top right of the menu bar. The app is
already built at `vendor/cadence-mac/build/Cadence.app` when the session starts.
