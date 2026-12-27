# Level editor code review

Date: 2026-12-27. Scope: `tools/Robotron2084.LevelEditor/**`, the level-editor tests, and the
`WaveTableFile`/`AtomicFile` persistence used directly by the editor. The review is strict and
presumes that clean-code and separation-of-concerns defects are worth fixing before they become
larger failures.

## Validation

- `dotnet test tests/Robotron2084.LevelEditor.Tests/Robotron2084.LevelEditor.Tests.csproj --no-restore`
  passed: 102 tests, 0 failures.
- Existing tests cover validation, dialogs, copy/paste, single-table saving, and preventing a
  save across the folder when one table is invalid.
- No editor, persistence, or test files were changed before this review document.

## Must fix

### 1. A save across the three tables is not a folder transaction

**Severity: critical**

`WaveTableFolderViewModel.Save()` validates every table, then writes each changed table in sequence.
Each call to `WaveTableViewModel.Save()` uses `AtomicFile`, so one file is never left half
written. It does not make the three-file save atomic as a set.

If the first table succeeds and the second or third fails, the folder is left with one old file
and one new file. The editor reports the persistence failure, but it cannot tell the user which
tables were committed or offer a rollback. Worse, successful tables become marked saved while a
later table remains unsaved, so the application state and disk state disagree.

**Fix:** Add an explicit transaction for folder saves: serialize and stage every changed file first,
then publish/replace all staged files, with compensation or a documented all-or-nothing strategy
for publication failures. The VM should not mark any table saved until the folder transaction
succeeded. Add tests that fail the second and third writes and assert that every original file
is unchanged.

Relevant code:

- `tools/Robotron2084.LevelEditor/WaveTableFolderViewModel.cs:Save()`
- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:Save()`
- `src/Robotron2084.WaveFiles/Persistence/AtomicFile.cs:WriteAllText()`

### 2. Loading does not protect against overwriting a file changed outside the editor

**Severity: high**

The editor keeps a snapshot of every table but never remembers file identity or modification state.
After a table is loaded, another process can edit or replace the JSON file. `Save()` then silently
replaces it with the editor's snapshot.

This is a real data-loss boundary, especially for a game install or repository folder that may be
open in another editor. The current load/success state cannot distinguish "changed here" from
"changed here and elsewhere."

**Fix:** Snapshot each file's fingerprint (at minimum size and last-write timestamp, preferably a
hash) at load and verify it before the first staged write. If it changed, stop the folder save,
report the file and offer Reload or Overwrite explicitly. Do not silently overwrite.

Relevant code:

- `tools/Robotron2084.LevelEditor/WaveTableFolderViewModel.cs:Load()`
- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:FilePath`
- `tools/Robotron2084.LevelEditor/MainWindow.xaml.cs:SaveTables()`

### 3. The folder view model has a hidden fixed persistence policy

**Severity: high**

`WaveTableFolderViewModel` privately constructs exactly three named tables and knows their file names,
titles, types, and tab order. Adding a new playable table requires changing this one concrete VM and
there is no catalog or repository boundary describing the invariant set.

That mixes folder orchestration, game/product knowledge, and persistence selection into a single
class. It also means tests can only exercise the one hard-coded folder shape and cannot vary a table
set or persistence implementation.

**Fix:** Move table definitions and file names into an explicit wave-table catalog/factory. Have the
folder VM depend on an abstraction for loading and saving tables, or on a small list of typed table
descriptors. Keep the UI responsible only for presenting the resulting VM collection.

Relevant code:

- `tools/Robotron2084.LevelEditor/WaveTableFolderViewModel.cs`
- `tools/Robotron2084.LevelEditor/ClassicWaveTableViewModel.cs`
- `tools/Robotron2084.LevelEditor/ExtendedWaveTableViewModel.cs`

## Major

### 4. The `ChangeTogether` exception contract is unsafe

**Severity: major**

`WaveTableViewModel.ChangeTogether()` sets `_isChangingTogether = true`, runs `change()`, then
sets it back to false and recomputes problems. It does not use `try/finally`.

`change()` currently comes from row paste and is not expected to throw, but this is a state machine
with an externally observable invariant. Any future paste/row operation that throws leaves
`_isChangingTogether` permanently true. After that, every `RecordChange()` updates `HasUnsavedChanges`
but never recomputes `Problems` or raises `Changed`, making the UI unable to recover validation state
without a reload.

**Fix:** Wrap `change()` in `try/finally`, ending the batch in `finally`, and then recompute once
after a successful batch. Do not expose a private batching primitive whose state can remain corrupt
after an exception.

Relevant code:

- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:ChangeTogether()`
- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:RecordChange()`

### 5. Public paste APIs do not enforce their selected-row precondition

**Severity: major**

`GetPasteProblem()` and `Paste()` accept `selectedRows`, but neither method rejects an empty array.
The UI normally prevents this via `FindWhetherRowsAreSelected()`, so the defect is hidden behind
normal control flow rather than removed.

An empty selection can reach `GetRowsToChange()` and `GetPasteProblem()`, and the latter may
eventually index `selectedRows[0]`. `Paste()` can also be called directly by another view or test
with invalid input and throw a different exception than the documented `InvalidOperationException`.

**Fix:** Return `"No waves are selected."` from `GetPasteProblem()` and make `Paste()` require an
explicit positive selection before invoking `GetRowsToChange()`. Add focused tests for empty and
out-of-table selections.

Relevant code:

- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:GetPasteProblem()`
- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:Paste()`
- `tools/Robotron2084.LevelEditor/WaveTableViewModel.cs:GetRowsToChange()`

### 6. The main window owns dialog construction and game-type branching

**Severity: major**

`MainWindow.CreateDialog()` type-switches on the concrete table VM and constructs either
`ClassicWaveDialog` or `ExtendedWaveDialog`. This is UI orchestration with game-specific branching
embedded in the application shell. It becomes the wrong dependency owner if more game modes or
editor dialogs are added.

The main window currently reaches into grid row VMs, tabs, dialogs, persistence, and save policy.
That makes behavior harder to test outside WPF and makes it too easy for policy to migrate into
event handlers.

**Fix:** Introduce a dialog factory or per-table view-model dialog method, so `MainWindow` no longer
knows which concrete dialog represents which table. Keep the window limited to window choreography:
commands, selected tab, finish editing, confirmation, and user-facing errors.

Relevant code:

- `tools/Robotron2084.LevelEditor/MainWindow.xaml.cs:CreateDialog()`
- `tools/Robotron2084.LevelEditor/MainWindow.xaml.cs:Load()`
- `tools/Robotron2084.LevelEditor/MainWindow.xaml.cs:SaveTables()`

## Moderate

### 7. Persistence is not isolated from view-model serialization

**Severity: moderate**

The editor VMs construct the concrete `ClassicWaves`/`ExtendedWaves` records and call
`WaveTableFile.Save()` directly. Loading does the same through static calls. The view model is
therefore responsible for mapping UI rows into domain records and for persistence policy.

This is not fatal today, but it makes the VMs less reusable and makes persistence requirements harder
to test without the table implementation. It is also inconsistent with the separation implied by the
folder, table, row, and cell classes.

**Fix:** Add a narrow wave-table repository/loader interface and keep JSON details and record
construction behind it. The concrete table VMs should accept or create domain tables, not know the
static file API if a separate persistence class can own that boundary.

Relevant code:

- `tools/Robotron2084.LevelEditor/ClassicWaveTableViewModel.cs:Load/WriteFile`
- `tools/Robotron2084.LevelEditor/ExtendedWaveTableViewModel.cs:Load/WriteFile`
- `src/Robotron2084.WaveFiles/Waves/WaveTableFile.cs`

### 8. The spreadsheet parser treats clipboard structure too permissively in a few boundary cases

**Severity: moderate**

The parser trims every line and column and removes blank lines before validation. This is useful for
Excel, but it makes malformed pasted text harder to diagnose and can silently discard rows or columns
that the editor would otherwise reject. Duplicate headings are reported mainly because of missing or
extra-column checks, not as an explicit duplicate-heading error.

The parser also does not have dedicated tests for CR-only input, duplicate headings when the duplicate
does not displace a required heading, malformed quoted/tabular spreadsheet text, or a pasted text
containing NUL/control characters.

**Fix:** Parse with a clear structural grammar: required heading set, allowed heading set, exact row
width, explicit duplicate/unknown heading errors, and a single interpretation of blank lines. Reject
control characters and ambiguous tabs instead of silently normalizing them. Add round-trip and
malformed-input tests, including duplicate headings and mixed line endings.

Relevant code:

- `tools/Robotron2084.LevelEditor/WaveSpreadsheetText.cs`
- `tools/Robotron2084.LevelEditor/WaveParameter.cs:GetSameSpelling()`
- `tests/Robotron2084.LevelEditor.Tests/WaveTableViewModelTests.cs`

## Test gaps

The focused suite is strong for normal behavior, but these cases should be blocking:

- Folder save failure on table 2 or table 3, with file bytes and VM dirty state checked.
- External modification after load, followed by Save.
- Empty, no-row, and only-headings paste payloads at the public VM API boundary.
- Corrupt custom clipboard payloads and `CopiedWaveRows` with mismatched/file-form paths.
- Clipboard paste with duplicate headings, CR-only endings, NUL/control characters, and inconsistent
  row widths.
- Partial write exceptions and leftover `.tmp` cleanup.
- Save while a grid cell or the repeated-count box has focus, repeated after switching tabs.

## Summary

The editor is unusually well separated for a WPF tool, and the 102-test focused suite is a strong
base. The two findings that deserve immediate action are folder-level save atomicity and protection
against external file changes. The remaining work is boundary-hardening and a cleaner persistence/
dialog factory boundary, not an immediate rewrite.
