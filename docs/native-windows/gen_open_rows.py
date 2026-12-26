import csv, re, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
old=open("OPEN-ROWS.md").read().split("\n")
curated={}
for ln in old:
    m=re.match(r"^\|\s*([A-Z0-9\-]+)\s*\|\s*(.*?)\s*\|\s*(.*?)\s*\|\s*$", ln)
    if m and ("-" in m.group(1)) and m.group(1)[0] in "FU":
        curated[m.group(1)]=(m.group(2), m.group(3))

ui=list(csv.DictReader(open("UI-PARITY.csv")))
ft=list(csv.DictReader(open("FEATURE-PARITY.csv")))
ui_open=[r for r in ui if r["status"].strip()!="DONE"]
ft_open=[r for r in ft if r["status"].strip()!="DONE"]
uidone=sum(1 for r in ui if r["status"].strip()=="DONE")
ftdone=sum(1 for r in ft if r["status"].strip()=="DONE")

def derive(v, notes):
    v=(v or "").strip()
    for marker in ("What would close","What is left","What a still cannot show","What no sheet can show","What a still cannot","What is not proven"):
        i=v.find(marker)
        if i>=0:
            return v[i:].split(". ")[0].strip() or v[:200]
    return (v.split(". ")[0] if v else (notes or "No closer written yet."))[:240]

def row(r, req_key):
    cid=r["id"]
    if cid in curated:
        req, closer = curated[cid]
        if not req: req=r.get(req_key,"")
        return "| %s | %s | %s |" % (cid, req.strip(), closer.strip())
    return "| %s | %s | %s |" % (cid, (r.get(req_key) or "").strip(), derive(r.get("verification"), r.get("notes")))

desktop = ["CORE-UI-025","CORE-UI-028","CORE-UI-044","CORE-UI-120","CORE-UI-122","CORE-UI-140","CORE-UI-141","CORE-UI-142",
 "UI-TRAY-01","UI-TRAY-02","UI-TRAY-03","UI-TRAY-04","UI-TRAY-05","UI-TRAY-07","UI-TRAY-12","UI-TRAY-14","UI-TRAY-15",
 "UI-PANEL-02","UI-PANEL-03","UI-PANEL-04","UI-PANEL-05","UI-PANEL-20","UI-PANEL-24",
 "UI-CAP-02","UI-CAP-14","UI-WIN-04","UI-WIN-06","UI-WIN-09","UI-WIN-10","UI-INSIGHT-15","UI-RECAP-02","UI-SET-14",
 "UI-A11Y-01","UI-A11Y-06","UI-A11Y-07"]
buildable = ["UI-NOTIF-03","UI-NOTIF-04","UI-NOTIF-05"]
coreblocked = ["UI-CAP-05","UI-CAP-13"]
stated = ["UI-PANEL-01","UI-CAP-01","UI-PANEL-23","UI-TRAY-17","UI-LOG-11","UI-A11Y-08"]
notstarted = ["CORE-UI-152","UI-TRAY-06"]
allids={r["id"] for r in ui_open}
assigned=desktop+buildable+coreblocked+stated+notstarted
assert len(assigned)==len(set(assigned)), "overlap"
assert set(assigned)==allids, ("unassigned", sorted(allids-set(assigned)), "stray", sorted(set(assigned)-allids))

head = """# Open rows

Every row that is not done, in its own words, with what would close it. This file is what the completion report reads from: a row that cannot be
shown here is named rather than ticked, because a tick nobody can check is worse than an open row.

At this writing: UI %d done / %d open of %d, features %d done / %d open of %d. The last green run is 51950603230 at 9cdca8f - nine jobs, all
success, the installer exercised, 228 parity sheets drawn and 228 passed, 97 screens drawn and 97 passed.

## Where the %d open UI rows stand, by what would close them

**%d need a real desktop session** - a person, or a machine with an interactive session, because the claim is about what Windows or a person does:
a tray icon in a notification area, a pointer resting on it, a click, an Explorer restart, a second monitor, a tooltip, a file picker, a toast at the
planned time, a sound, a keystroke, a screen reader, Reduce Motion, Windows' contrast theme, a UI-automation tree. No run of this repository can
produce that evidence, and a step that pretends to has already been tried three times and is written up under UI-TRAY-04.

**%d were built on 26 December and now wait on a run** - each has its artifact written and none has been through a run yet:
- UI-NOTIF-03: NotificationCopyTests in the core asks for the words and holds that they carry counts and never an entry title, with a Mirror over
  NotificationFacts so a field that could carry one fails the suite.
- UI-NOTIF-04: the sheet app-icon-sizes draws TempoAppIcon at 16, 32 and 256, with a ladder of minimum ink so an icon drawn once and stretched fails.
- UI-NOTIF-05: the core job now publishes the names of the tests it passes to a core-tests branch, which is the artifact this row was missing.

**%d are blocked on the core contract**: UI-CAP-13 and the inline half of UI-CAP-05 both need the parse answer to carry each chip's character range.
Without it an inline edit or a Backspace would have to search the line for the chip's words and hope it found the right occurrence, and a guess that
removes the wrong words is worse than a key that does nothing.

**%d are stated differences that no run can ever prove**: UI-PANEL-01 and UI-CAP-01 (the floating shadow is a composition drop shadow on a sprite, and
the sheet's own pixels were sampled to prove the limit - the margin is one flat colour up to a hard step onto the card, with nothing between, because
RenderTargetBitmap carries no composition shadow; the shadow is implemented and held by gate check 22, and a person on a real machine is its only
witness), UI-PANEL-23 (Windows' own focus ring instead of the design's two-point capsule), UI-TRAY-17
(the mark drawn once at 32 pixels and scaled by Windows), UI-LOG-11 (the Mac's Log answers no arrow, so there is nothing to port) and UI-A11Y-08 (the
key rule is held by four tests; visible focus is the platform's). Left as they are, parity can never read 100 per cent, and a completion report would
have to say so in words. The question for the owner is whether these get a status of their own - parity by declaration, with the difference named -
or whether the rows are reworded to ask something a check can answer.

**%d are not started at all, and both are deliberate**: CORE-UI-152 wants a store made slow on purpose so a read takes over 100 milliseconds, which
is a fault-injection run this harness does not do; UI-TRAY-06 is the rounded highlight behind the tray icon while the panel is open, which Windows
draws itself and an app can neither suppress nor style, so it has no Windows equivalent to build and is recorded as a deviation for the question
list rather than as work.

## The split the completion report uses

**Moved on the run's own artifact** - the sheet drew, the requirement is asserted, and proven-rows.txt carries the row.

**Waiting on a run** - the assertion exists and the row is wired to the sheet that will prove it.

**Cannot be shown here, and named as such** - the claim is about what Windows or a person does, not what a sheet draws.

**Held by a source check rather than a picture** - a gate check fails the bundle if the code stops doing the thing, and the row says which check.

**A check the project cannot make from this machine** - the feature rows that want a Swift run, a macOS comparison, or a real Claude Code session
against the Windows binary. Each says which.

## Every open feature row, in its own words

| id | row | what would close it |
|---|---|---|
""" % (uidone, len(ui_open), len(ui), ftdone, len(ft_open), len(ft), len(ui_open),
       len(desktop), len(buildable), len(coreblocked), len(stated), len(notstarted))

lines=[head.rstrip("\n")]
lines += [row(r,"feature") for r in ft_open]
lines += ["", "## Every open UI row, in its own words", "", "| id | row | what would close it |", "|---|---|---|"]
lines += [row(r,"state") for r in ui_open]
lines += ["", "_%d open rows: %d in the UI ledger, %d in the feature ledger._" % (len(ft_open)+len(ui_open), len(ui_open), len(ft_open)), ""]
open("OPEN-ROWS.md","w").write("\n".join(lines))
print("written", len(lines), "lines;", len(ft_open)+len(ui_open), "rows;", len(desktop), "desktop,", len(buildable), "buildable,", len(coreblocked), "core,", len(stated), "stated")
