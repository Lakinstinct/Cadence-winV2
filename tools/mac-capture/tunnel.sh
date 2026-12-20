#!/bin/bash
# Opens a public TCP tunnel to the runner's VNC port with no account and no token, so the macOS session can be reached
# from outside. It tries the no-account providers in order, proves the local port is listening before it starts, prints
# exactly what the provider said when one fails, and holds the tunnel open until the caller's deadline.
#
#   tunnel.sh <local-port> <minutes> <summary-file> <log-file>
#
# Exit codes: 0 the session ran and finished; 1 nothing could carry the tunnel, with the reason in the log.
set -uo pipefail

PORT="${1:-5900}"
MINUTES="${2:-45}"
SUMMARY="${3:-/dev/stdout}"
LOG="${4:-/tmp/tunnel.log}"
SSH_OPTS=(-o StrictHostKeyChecking=no -o UserKnownHostsFile=/dev/null -o ServerAliveInterval=20 -o ServerAliveCountMax=3 -o ExitOnForwardFailure=yes)

: > "$LOG"

if ! lsof -nP -iTCP:"$PORT" -sTCP:LISTEN >/dev/null 2>&1; then
  echo "nothing is listening on $PORT, so a tunnel would lead nowhere" | tee -a "$LOG"
  exit 1
fi

# The no-account providers, in the order they are tried. Each prints the address it was given on stdout.
try_provider() {
  local name="$1"; shift
  echo "=== $name: $*" >> "$LOG"
  "$@" > "$LOG.$name" 2>&1 &
  local pid=$!
  local address=""
  for _ in $(seq 1 30); do
    sleep 2
    # pinggy prints tcp://host:port; localhost.run prints an https://host. Take the first address we can find.
    address=$(grep -Eo 'tcp://[A-Za-z0-9._-]+:[0-9]+' "$LOG.$name" | head -1)
    [ -z "$address" ] && address=$(grep -Eo '[A-Za-z0-9._-]+\.(pinggy\.link|lhr\.life|localhost\.run)(:[0-9]+)?' "$LOG.$name" | head -1)
    if [ -n "$address" ]; then
      if kill -0 "$pid" 2>/dev/null; then
        echo "$name|$address|$pid" > /tmp/tunnel.chosen
        return 0
      fi
    fi
    if ! kill -0 "$pid" 2>/dev/null; then
      echo "--- $name exited before giving an address; its output follows" >> "$LOG"
      sed -n 1,40p "$LOG.$name" >> "$LOG"
      return 1
    fi
  done
  kill "$pid" 2>/dev/null
  echo "--- $name gave no address in 60 s" >> "$LOG"
  sed -n 1,40p "$LOG.$name" >> "$LOG"
  return 1
}

CHOSEN=""
if try_provider pinggy ssh -p 443 "${SSH_OPTS[@]}" -R0:localhost:"$PORT" tcp@a.pinggy.io; then
  CHOSEN=pinggy
elif try_provider localhost.run ssh "${SSH_OPTS[@]}" -R 80:localhost:"$PORT" nokey@localhost.run; then
  CHOSEN="localhost.run"
fi

if [ -z "$CHOSEN" ]; then
  {
    echo "## The session could not be opened"
    echo ""
    echo "No no-account tunnel carried the connection. What each provider said:"
    echo ""
    echo '```'
    sed -n 1,80p "$LOG"
    echo '```'
  } >> "$SUMMARY"
  exit 1
fi

IFS='|' read -r NAME ADDRESS PID < /tmp/tunnel.chosen
HOSTPORT="${ADDRESS#tcp://}"

{
  echo "## Interactive macOS session"
  echo ""
  echo "Connect with any VNC client: Finder, Go, Connect to Server, or a VNC app on a phone."
  echo ""
  echo "- Address: \`vnc://${HOSTPORT}\`"
  echo "- Host and port: \`${HOSTPORT}\`"
  echo "- Username: \`runner\`"
  echo "- Password: the VNC_PASSWORD repository secret. It is not printed here."
  echo "- Carried by: ${NAME}, no account needed"
  echo ""
  echo "The app is built at \`vendor/cadence-mac/build/Cadence.app\`. To open it in the session:"
  echo '```'
  echo "open vendor/cadence-mac/build/Cadence.app"
  echo '```'
  echo ""
  echo "Cadence is a menu-bar app: it opens with no window, so look for its mark at the top right of the menu bar."
  echo "The session closes on its own when the job ends."
} >> "$SUMMARY"

echo "tunnel up via $NAME at $HOSTPORT"

for minute in $(seq 1 "$MINUTES"); do
  sleep 60
  if ! kill -0 "$PID" 2>/dev/null; then
    {
      echo ""
      echo "**The tunnel stopped after ${minute} minutes.** The session is over; the job log has the provider's output."
    } >> "$SUMMARY"
    echo "tunnel died after ${minute} minutes"
    exit 1
  fi
  echo "minute ${minute} of ${MINUTES}, tunnel up"
done

echo "the ${MINUTES} minutes are up; the session closes now"
kill "$PID" 2>/dev/null
exit 0
