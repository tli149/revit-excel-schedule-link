# Changelog

## 0.11.0

Changed:

- Messages, confirmations, labels and tooltips are rewritten. They now say what
  happened, whether anything changed, and what you can do next. Technical causes
  are on a separate **Details** line. The names of the ribbon and dialog buttons
  are unchanged; some choices inside confirmations have new names.
- Confirmations ask one question and say what happens if you cancel. When the
  workbook has changed or cannot be identified, the reload confirmation also
  warns that formatting set on individual cells may be lost.
- **Link Manager** uses plainer words:
  - The **Status** column shows one state per link, for example `Workbook found`,
    `Confirm on reload` or `Workbook not found`.
  - The **Integrity** column is now **Safety**, and an unsafe schedule shows
    `Unsafe - do not open`.
  - The **Source** column is now **Workbook**, and a link without a cell range
    shows `(all cells)`.
- **Reload Link** and **Reload selected** now tell you when a schedule was
  rebuilt from the current table, and that it was not updated from Excel. The
  same message appears when you open an unsafe schedule and choose the rebuild.
- **Check and repair...** shows its summary once instead of twice when no unsafe
  schedule is found.
- After a change, the message for a style check that could not confirm the
  schedule is healthy no longer calls an ordinary reload a repair.
- When Revit cannot confirm that a failed change was undone, the message now
  tells you to close the model without saving and open it again.
- The product name no longer appears twice in the titles of Revit message
  windows.

Fixes:

- **Column Widths** no longer loses the widths you entered when they cannot be
  applied or you cancel a confirmation. **Apply & Close**, and applying while you
  close the dialog or open the schedule view, now close the dialog only after the
  widths were applied. A regeneration failure in Revit still closes it.
- Closing **Column Widths** with the X button while you are still typing a width
  now asks about that change instead of dropping it.
- **Table width** in **Column Widths** now follows the current total until you
  type your own number. Your number stays until you clear the box or close the
  dialog. Before, it kept the total from when the dialog opened, so **Fit to
  Total** could undo the change in width you had just made.
- **Link Manager** now refreshes its list after a schedule was rebuilt because
  you declined access to a network server.

## 0.10.1

Fixes:

- A command that changed the model now always finishes as successful, so Revit
  keeps the change. Before, Revit could undo a change the add-in had already
  made and reported in three cases:
  - repairing the existing schedule after choosing **Open the existing
    schedule** in **Link Excel**;
  - a reload whose final integrity check was not healthy;
  - a rebuild from the current table whose final check was not healthy.
- Number formats with square brackets are now read instead of dropped:
  - Elapsed-time formats such as `[h]:mm`, `[mm]:ss` and `[ss]` show the total.
    For example, 36 hours shows `36:00`, not `12:00`.
  - Currency codes such as `[$¥-411]` keep their symbol, as in `¥1,500`.
  - Color codes are still ignored.
  - A format with a condition such as `[>100]`, or with an unknown bracket
    code, is shown as General.
- A network server (UNC path) approved for the first time stays approved.
  Before, **Link Excel** and **Link Manager** wrote back an older copy of the
  settings when they saved their own settings. That removed the approval, so
  the add-in asked again.
- When a model change fails, the message no longer includes the exception type
  and stack trace; it gives the cause in one line.
- Failure messages now use the same wording for every action. They say that
  nothing was changed only when Revit confirmed the rollback.
- A failed **Column Widths** apply names a column only when the failure
  happened while setting that column.
- A workbook copy that fails part-way no longer leaves a partial file in
  `%TEMP%\ExcelScheduleLink`.
- Cancelling the workbook confirmation after **Apply** in **Column Widths** no
  longer shows "Reload was canceled". The dialog stays open, as it already did
  for the other layout commands.
- Messages about upgrading legacy links and about worksharing no longer mention
  an old version number.
- The installer now writes a valid add-in manifest when the Windows user folder
  name contains `&`, for example `C:\Users\Tom & Jerry`. Before, Revit could not
  read the manifest and the add-in did not load. The installer now checks the
  manifest before copying any file.

For developers:

- `scripts/deploy-probe-manifest.ps1` now works after a normal install. It reads
  the probe template from the repository checkout, and it is now part of the
  source tree.
- The diagnostic workbook copy used by the probe commands also cleans up after a
  failed copy.
- One type, `ModelMutationFailure`, now turns a failed or refused model change
  into the user's message. Static tests keep the calling code from interpreting
  failure statuses or printing exception stack traces.

## 0.10.0

Changed:

- New links request only the workbook, worksheet and optional range. Their initial
  widths are calculated from Excel and the displayed text with a fixed 1.5 factor,
  without a scale question. New links keep their current column widths on later
  reloads. Existing links retain their saved reload policies and width factors;
  factor editing is no longer offered.
- Column Widths now owns separate column-width and row-height reload policies.
  With **Fit rows to text on reload**, the add-in sets each header-row height on
  Link, every Reload, and every Column Widths Apply, including Quick Layout; it
  can make rows taller or shorter. With **Keep current row heights**, text
  fitting is disabled; Apply leaves current heights alone, while Reload restores
  captured heights where possible and reports rows Revit could not keep. A
  successful Apply notes that wrapped text may be hidden.
- Link Manager is a six-column register for linked sources, status and integrity,
  with reload and repair actions. Its settings editor and settings-save prompts
  have been removed.
- Fit Content redistributes the current candidate total in Column Widths and the
  current live total in Quick Layout when the total is within the supported
  total-width range. Outside that range it falls back to all-minimum or
  all-maximum column widths and warns that the total cannot be kept. It
  prioritizes number/date/code-like values, reports values or merged cells that
  may wrap, and shows an estimated comfortable width. Long-text caps can produce
  a **(limited estimate)** note. Fit Content does not shrink, truncate or split
  text; widening remains an explicit Table width / Fit to Total action.
- Restore Excel Widths reads the current worksheet and applies workbook-derived
  widths, so it can change the table total.
- Column Widths shows each column as a letter plus a short heading, such as
  `B  Description`. Changed typed widths outside **30.5 to 609.6 mm** or
  **1.20 to 24.00 in** are refused with the column name and range. A pre-existing
  narrower width made by dragging in Revit is preserved when it is not changed in
  the dialog. Non-numeric input marks the cell, explains the problem in the
  status line, and blocks Apply until corrected.
- Successful reloads report changed rendered column counts as a limited hint to
  inspect widths. Fixed ranges, same-count substitutions and capped dimensions
  can evade the hint; equal-count changes are not detected.
- Reload all can process a matching-source link created by another user when its
  saved column policy is Keep. For a link created by another user, or whose
  creator is unknown, a policy that recalculates widths from Excel still
  requires the independent width-risk confirmation for a targeted reload and
  is skipped by Reload all. Changed or unknown source identity still
  requires confirmation and is skipped by Reload all. Source-identity and
  width-risk confirmations remain in place.
- A regeneration failure produces one add-in message. The add-in then stops
  further automatic work for that document session; a change that had already
  completed before the failure remains.

Upgrading from 0.9.x:

- Links created with 0.9.x keep their saved settings. Most use the row setting
  that 0.9.x showed as **Apply Excel / auto heights**, which is now **Fit rows
  to text on reload**. On the next Reload, or the next Column Widths Apply
  including Quick Layout, the add-in fits each header-row height to its text,
  so row heights adjusted by hand are replaced. To keep them, open Column
  Widths, choose **Keep current row heights on reload** and Apply before
  reloading.

Limitations:

- Row and width estimates are approximate. Row fitting was calibrated on screen at
  150% display scaling with Arial; very long Latin prose can wrap one line more
  than estimated. Sheet and PDF output was checked for the tested tables, not for
  every font or table size, and performance for a 500-row table has not yet been
  measured. Inspect wrapped text on sheets and exported output, especially in
  merged cells and manually resized rows.

## 0.9.4

Fixes:

- The built-in Excel time format `h:mm` (format ID 20) now shows 24-hour time,
  for example `13:45`, on every Windows locale. It previously followed the
  machine's short-time pattern, which on English systems showed `1:45 PM`.
  The built-in short-date formats still follow the regional settings, as in
  Excel.
- **Check and repair** treats a cancelled network-server approval the same way
  **Reload Link** and **Link Manager** do. The approval is the workbook-access
  prompt. For a schedule with unsafe cell styles, it now offers the separately
  confirmed **Rebuild from current table** instead of counting the schedule as
  declined.
- If Revit reports a fatal regeneration failure while Link Manager saves link
  settings, Link Manager now stops and closes without reading the model again.
  This also applies when the save is triggered by closing the dialog. Reload
  and the other model changes already behaved this way.

Internal:

- The code that changes the Revit model has been reorganized so that each rule
  lives in one place. This covers:
  - the transaction handling;
  - the reload and repair flow;
  - the open-time warning state.

  Behavior is otherwise unchanged.
- `ARCHITECTURE.md` describes the current code. It includes a table of which
  type owns each rule.

## 0.9.3 - First public release

Excel Schedule Link is a Revit 2024 add-in that displays a read-only Excel
worksheet in a Revit schedule view. It can reload the linked worksheet, manage
multiple links, and adjust column widths while keeping the link data in the
Revit model.

This release also hardens the boundaries around untrusted workbook and install
inputs:

- Workbook reads enforce limits on source size, package expansion, XML
  characters, worksheet structures, strings, coordinates, and the rendered
  500-row by 50-column window.
- Network workbook servers are not contacted until the user approves the
  server for the current Windows account. Approvals are kept in the per-user
  settings file, outside the Revit model.
- Installation writes an exact receipt of the files it copied. Uninstall uses
  that receipt or a fixed package allowlist and leaves unrelated files alone.

The add-in remains a pilot for Autodesk Revit 2024. See the user and developer
documentation for current limitations and verification boundaries.
