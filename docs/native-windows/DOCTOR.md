# The doctor: what it checks, and the run that shows it

Item 8 asks for "a doctor that actually checks the collector agent and the MCP server instead of printing ok". This is
the evidence that it does, and it is a run, not a reading.

`cadence doctor` (`Sources/cadence/AdminCommands.swift`, the Mac's own file) gathers its integration checks from
`AgentChecks.run()` in `core/Sources/CadenceCore/Integration/AgentChecks.swift:63`, which returns six results:
`mcpServer`, `hooks`, `skill`, `spool`, `transcriptRetention`, `collectorAgent`.

`core/scripts/doctor-harness.swift` calls that same `AgentChecks` on a throwaway home, twice: once with nothing set up,
and once with the MCP server registered against a program that exists.

## Nothing set up

```
warn  mcp server: not registered; run cadence setup claude-code --apply
warn  hooks: ~/.claude/settings.json does not exist; run cadence setup claude-code --apply
warn  skill: not installed; run cadence setup claude-code --apply
ok    spool: no hook lines are waiting
warn  transcript retention: cleanupPeriodDays is not set, so Claude Code's default of 30 days applies; set it to at
      least 400 in ~/.claude/settings.json
ok    agent: not applicable on this system
```

## With the MCP server registered

```
ok    mcp server: registered for your user in ~/.claude.json and runs ~/bin/cadence mcp
warn  hooks: ~/.claude/settings.json does not exist; run cadence setup claude-code --apply
warn  skill: not installed; run cadence setup claude-code --apply
ok    spool: no hook lines are waiting
warn  transcript retention: cleanupPeriodDays is not set, ...
ok    agent: not applicable on this system
```

The MCP check changing from a warning to a specific ok — naming the file it found the registration in and the program it
would run — is the difference between a check and a rubber stamp. It reads `~/.claude.json`, decides whether the entry
is `cadence mcp`, and looks for the executable.

## The collector agent

`AgentChecks.collectorAgent` at line 229 dispatches on the platform. On Windows it runs
`C:\Windows\System32\schtasks.exe /Query /TN <label>` with a ten second timeout (line 263) and reports what came back:
a task by that name, no such task with the consequence spelled out, or "unknown" when `schtasks` could not run or did not
answer. On Linux, as in the run above, it says it does not apply rather than claiming ok. On macOS it asks `launchctl`
for the agent.

So the collector-agent check is real on the platform that has a collector agent, and honest on the ones that do not.

## What this does not cover

The store, config and file-mode checks in the same command (`permissionChecks`, `storeChecks`, `configCheck`) are the
Mac's code and are not exercised here: they need a store on a POSIX file system to mean anything. `cadence doctor` as a
whole command has not run, because the CLI does not build on this machine (`core/README.md`); the CI job builds it and
the 117 CLI tests run there.
