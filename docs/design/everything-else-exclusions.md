# Everything else: excluded apps

Status: approved design, 2026-12-08. A small change; it amends `controls-page.md` §6.2.

## Why

An "Everything else" slider (`SliderMappingType.Unmapped`, "All other apps" on the tile) sets the
volume of every app that no Apps slider lists. Today the only way to keep an app out of it is to put
that app on another slider, which ties up a physical slider the user never moves. The user wants to
name, per slider, the apps "Everything else" leaves alone.

## Goals, non-goals

- **Goal:** an "Everything else" slider has its own list of excluded apps, set in the target
  dialog while choosing Everything else (user, 2026-12-08). Volco never writes an excluded app's
  volume; it keeps whatever Windows has (excluding does not restore anything).
- **Non-goal:** a global exclude list; excluding devices or System Sounds; any firmware, protocol
  or simulator change.
- **Anti-goal:** changing what an Apps row's checkbox means. The Apps section works exactly as
  today.

## Approaches

- **A. An "Except" list under the Everything else row** (picked by the user). Choosing Everything
  else opens, below that row in the Other section, the apps with checkboxes and "Other app…"; a tick
  excludes. Clear meaning; the cost is the app list appearing twice while Everything else is chosen.
- B. Flip the meaning of the Apps section's checkboxes while Everything else is chosen. No second
  list, but one checkbox meaning two opposite things. Rejected.
- C. Edit exclusions from the slider's Controls card instead of the dialog. Simpler dialog, but not
  where the user asked for it. Rejected.

## Design

**Config.** `SliderConfig.ExcludedApps` (`List<string>`, exe names, matched case-insensitively like
`Processes`), optional, default empty; schema stays v8 (an optional field, no migration).
`AppPaths` also holds the excluded apps' exe paths (for their icons while not running). `Clone`,
Swap and everything that copies a slider's target copy the list with it.

**Runtime** (`SliderProcessor`). An Unmapped slider's write uses
`SessionFilter.Unmapped(mapped ∪ slider.ExcludedApps)`; `SessionFilter` and the Windows
`SessionRegistry` don't change. In `OnSessionsChanged` pass 2, an Unmapped slider skips a new
session whose image name it excludes (it may fall to a later Unmapped slider in a hand-edited
config).

**Target dialog** (`TargetDialogViewModel` and its view).

- While the draft's choice is Everything else, an "Except" sub-list shows under that row: the
  running apps (name, icon, exe, meter, as in Apps), then excluded or saved apps that aren't running
  ("Not running"), then "Other app…" (a file picker; the picked exe is ticked as excluded).
- An app that another slider has is shown greyed with that slider's name as a pill and can't be
  ticked: it is already left out.
- Ticking an Except row toggles its exclusion and never changes the choice. Choosing anything else
  hides the list; the draft drops the exclusions (Done writes an empty list for a non-Unmapped
  target).
- The Except rows take part in search (name and exe) and in Up/Down/Enter like any other row.
- `Unchanged()` compares the exclusions too.

**Done** (`SlidersViewModel.SetTarget`). Setting an Apps target also removes its apps from any
Unmapped slider's `ExcludedApps` (an excluded app put on a slider moves there).

**Tile.** The Summary stays "All other apps". The hint (`SetOtherAppsHint`) adds the exclusions:
"Controls every app that no other slider lists (everything except spotify.exe), and leaves out
Discord, Chrome."

**Docs.** `controls-page.md` §6.2 Other gets the Except list; CLAUDE.md's Config paragraph
mentions `excludedApps`.

**Tests.** Core: the Unmapped filter leaves excluded apps out on a move and on a new session.
App: the dialog shows the Except list only for Everything else, greys other sliders' apps, ticks
without changing the choice, drops exclusions when another choice is made, and Done writes them;
`SetTarget` moves an excluded app to an Apps slider; the hint text.

## Left to the builder

The Except list's exact look (indent, header text, spacing) within the dialog's existing card
style, and whether its rows reuse `TargetItem` with a new `TargetKind.Excluded`.
