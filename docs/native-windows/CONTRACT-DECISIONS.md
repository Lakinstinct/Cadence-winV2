# Cadence.Contracts, first cut: the four answers, and where we disagree

The contract is code, in `Cadence.Contracts/`, and it compiles and passes its tests on this machine with no Windows
toolchain: 10 tests, `dotnet test Cadence.Contracts.Tests`. It carries 51 calls, `Cancel`, and the change stream.

## The four open points

**1. Cancellation: `Cancel(requestId)`, and no token in the contract.** Every request record starts with the id the
caller made (`ContractShapeTests.EveryCallCarriesAnId` proves every request type does). One mechanism, and a view model
can cancel from any thread without holding the task: the search field cancels the query it has already replaced while
the next one is in flight. The bridge keeps the id to token map privately; that is its business and not the contract's.
A token per call would mean a wrapper on every one of the 51 calls for no gain.

**2. `WatchChanges` as `IAsyncEnumerable<ChangeEvent>`.** The shell holds one subscription for the app's lifetime and
fans out to the sections. An event with a subscription handle is the shape that leaks when a view model forgets to
dispose, and there is only ever one legitimate subscriber. Faking it in a test is a `Channel<ChangeEvent>` read as an
enumerable, so nothing is harder. The stream never throws: a store that cannot be read ends it, and the day's own read
reports why, so a change-stream failure can never be mistaken for "nothing changed".

**3. Records with init-only properties, sealed, owned by this assembly.** Interfaces would let the bridge own the shape
and drift away from what the views bind to. Records also give the JSON round trip the bridge, the logs and the snapshot
harness all need, which `ADayRoundTripsThroughJson_WithItsStoryAndContext` checks.

One caveat, written down because it is easy to get wrong: a record holding a collection compares that collection by
reference, so two equal-looking days are not `==`. That is deliberate. With a coalesced change stream a view model does
not diff, it redraws, and a test states the behaviour so nobody relies on the opposite.

**4. The richer DTOs, with one boundary.** Yes to everything the core owns: the 23-state story with its headline,
sentence and voice; the usual range; the nine chapters with their figures and table rows; findings; the streak; the
proof checks. Recomputing any of those in C# would be a second implementation of rules that already have tests behind
them, which is exactly how two UIs come to disagree.

No to the view layer's own composition. In the reference, the panel's header line, its notes and its one action are
computed in `Panel/PanelContent.swift:196-231` from facts, and Today's cards are composed in
`Window/Today/TodayInput.swift`. That is view-model work. So `GetPanelContent` is **not** in this contract: the panel
reads the facts it needs (`GetDay`, `GetPauseState`, `GetCollectorStatus`) and `Cadence.ViewModels` writes the line,
the notes and the action. If it went into the bridge, the bridge would be authoring copy.

## Where we differ, for main to settle

| # | Point | What the request asked | What the contract does | Why |
|---|---|---|---|---|
| D-1 | `GetPanelContent` | A call returning the panel's content | Dropped | The words are view-layer in the reference; the facts it needs already exist as calls |
| D-2 | On call | `DeclareDay(..., onCall?)` as a flag | `SetOnCall(date, OnCallRangeDto?)`, a range | On-call begins and ends. A flag cannot say when, and the mark and the day state both depend on the range |
| D-3 | Timeout error | `Busy` with `message = "timeout"` | `Busy`, message "That took too long.", detail "timeout: <call>" | Same kind, so the failure card needs no new case. The message is what a person reads, and "timeout" is jargon the copy rules exclude (docs/SPEC.md 6.6) |
| D-4 | `EntryDto.attrs` | An untyped map | Not present; typed fields only | An untyped map is a hole in a closed-set contract. Name the attributes and they get typed |
| D-5 | Item ids | `U-047`, `U-098`, `U-126`, `U-127`, `U-144` to `U-150` | Those ids do not exist | `UI-PARITY.csv` uses `UI-<surface>-<n>`. The crosswalk is below |
| D-6 | Missing reads | - | Added `GetStoreFacts`, `GetPrivacyFacts`, and four fields on `DayContextDto` | The Data pane needs a folder, a size and backups; the About pane needs the network and isolation facts; Today's day-length card needs first and last activity, the day-off card needs the week, and the toolbar badge needs the inbox count |
| D-7 | Three day reads | All three listed without distinction | Defined: `GetDay` is the full read with context; `GetDayState` is the light read without it; `GetDayStory` is the words only | The tray polls on every change. Without this it would pull the whole context ten times a second |

**D-5 crosswalk**, so we stop citing ids that are not there:

| The request's id | The real row |
|---|---|
| `U-047`, Link them or Log separately | `UI-CAP-10` |
| `U-098`, under 15 workdays "Your patterns are still forming." | `UI-INSIGHT-14` |
| `U-126`, `U-127`, the Sources pane and its sheet | `UI-SET-07` |
| `U-144` to `U-150`, the seven failure cards | `UI-TODAY-22`, one row; the seven kinds are the `FailureCopy` table at `Window/Today/TodayBandModel.swift:94-140` |

## What is tested here

`dotnet test Cadence.Contracts.Tests` runs 10 tests on this machine, no Windows needed:

1. `DayStates_AreTheTwentyThreeOfTheSpec_InRankOrder` - the 23 states, in rank order, because the order decides the world,
   the words, Tempo's pose and the mark.
2. `ErrorKinds_AreTheEightFailureCards` - eight kinds, named, matching `StoreFailure.Kind`.
3. `Insights_AreNineChapters_InTheOrderTheyAreShown` - nine chapters and nine chart kinds.
4. `EveryCallCarriesAnId` - reflection over every request type: the id is the first constructor argument and a string.
5. `TheBridgeSurfaceIsFixed` - 53 members, one `Cancel`, one change stream, and no call that returns a DTO outside a
   `CadenceResult`.
6. `AFailureIsNeverAnExceptionAndNeverANullPayload` - the failure path, the timeout detail, and `ValueOrThrow`.
7. `Timeouts_AreTheTwoTheContractNames` - 5 s and 60 s.
8. `ADayRoundTripsThroughJson_WithItsStoryAndContext` - the same document back, which is what the bridge, the logs and
   the snapshot harness rely on.
9. `CollectionsCompareByReference_SoAViewModelTreatsEveryDtoAsNew` - the equality caveat, stated.
10. `AChangeEventCarriesItsSequence` - the sequence number survives serialisation.

## What this cut does not settle

- `Cadence.CoreBridge` is not written here and is not mine to write. The interface is the whole of what it has to
  satisfy, and every method is typed so it cannot return a shape the views do not expect.
- The 60 s calls (`RunCollector`, `ExportProof`, `RebuildProjections`, `RestoreBackup`) need a visible busy state keyed by
  request id. That is a view-model concern, noted so it is not forgotten.
- Presence sample frequency and the coalescing window are the core's to decide; the contract only fixes the shapes.
