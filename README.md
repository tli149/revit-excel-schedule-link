# Excel Schedule Link for Revit 2024

Show an Excel table in Revit as a schedule view. When the workbook changes,
reload the table to update it.

Use it for schedules, equipment lists, area tables or load calculations that you
keep in Excel and need on your Revit sheets.

![An Excel worksheet and the same table as a Revit 2024 schedule view](docs/images/excel-to-revit.png)

> **Pilot release (0.11.0), for Autodesk Revit 2024 only.** Try it on a copy of
> your project first, and keep backups. Check the result before you save or sync.
> I maintain this in my spare time, so I can't guarantee support.

## Why I built it

Vendors and subcontractors sent me product schedules in Excel, such as door
hardware, fixtures and equipment lists. I had to turn each file into a PDF and
link it into Revit. That was a pain, so I built this to draw the Excel table
directly in Revit.

## What you can do

- **Put an Excel table on your sheets.** Choose an `.xlsx` file and a worksheet,
  or only a range of cells. You get a schedule view that you can place on sheets,
  print and export to PDF.
- **Update it when the workbook changes.** Save the workbook, open the schedule
  in Revit, and click **Reload Link**. After you confirm, the table updates and
  stays where you placed it on your sheets.
- **Keep numbers the way Excel shows them.** This includes thousands separators,
  percentages, dates, leading zeros, fractions and units such as `12.3 A`. Merged
  cells stay merged. A few formats show as plain values. See
  [what comes across from Excel](docs/USER_GUIDE.md#what-comes-across-from-excel).
- **Set the column widths.** Fit them to the text, make them all equal, or type
  exact widths. Row heights can fit the text too. Some wrapped text may still be
  hidden, so check the sheet before you print.
- **See all your links in one list.** **Link Manager** shows the workbook for
  each schedule and whether it can be found. You can also reload and repair
  schedules there.
- **Keep your workbook as it is.** The add-in never changes your Excel file, and
  you can leave the file open in Excel. If a model points to a network server you
  haven't used before, you're asked before the add-in connects to it.

![Link Manager](docs/images/link-manager.png)

## What it doesn't do

- **Copy Excel's look.** Fonts, colors, borders and row heights don't come
  across. You can [style the table in Revit](docs/USER_GUIDE.md#styling-the-table)
  instead.
- **Change your Excel file.** Edits go one way, from Excel to Revit.
- **Update by itself.** The table changes only when you reload it.
- **Open `.xls` or `.csv` files.** Save them as `.xlsx` first.
- **Show more than 500 rows × 50 columns in one table.** For a bigger worksheet,
  link separate cell ranges as separate schedules.

## Install

It takes about five minutes, and you don't need administrator rights.

1. Open **[Releases](../../releases)**. Under **Assets**, download
   `ExcelScheduleLink_v0.11.0.zip`. Don't use the green **Code → Download ZIP**
   button. It gives you the source code, not the add-in.
2. Before you extract the ZIP, right-click it → **Properties** → tick
   **Unblock** → **OK**. If you skip this, the add-in may not appear in Revit.
   No **Unblock** box? Go to the next step.
3. Extract the ZIP, and close Revit.
4. In the extracted folder, right-click `scripts\install-revit2024.ps1` →
   **Run with PowerShell**.
5. Start Revit 2024. You'll see a new ribbon tab called **Excel Schedule Link**.

Windows may show a warning because the files are **not digitally signed**. The
[installation guide](docs/INSTALL.md) explains the warnings, how to check your
download, and how to uninstall.

## Guides

| What you want to do | Where to look |
|---|---|
| Install the add-in and link your first worksheet | [Quick Start](docs/QUICKSTART.md) |
| Update, uninstall, or understand a Windows warning | [Installation](docs/INSTALL.md) |
| Learn every feature and its limits | [User Guide](docs/USER_GUIDE.md) |
| Fix a problem | [Troubleshooting](docs/TROUBLESHOOTING.md) |

## Feedback and contributing

- **Tried it?** Tell me how it went with the
  [pilot feedback form](docs/PILOT_FEEDBACK.md).
- **Found a bug, or have an idea?** Open an [issue](../../issues). Please do
  **not** attach client or project files. See
  [how to report a problem](docs/TROUBLESHOOTING.md#reporting-a-problem).
- **Found a security problem?** Report it privately. See the
  [security policy](SECURITY.md).
- **Want to change the code?** Open an issue to discuss it first. See
  [how to contribute](CONTRIBUTING.md) and the
  [developer guide](docs/DEVELOPMENT.md).

## License and trademarks

Released under the [MIT License](LICENSE). Third-party components are listed in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

Autodesk and Revit are registered trademarks or trademarks of Autodesk, Inc.,
in the USA and/or other countries. Excel is a trademark of the Microsoft group
of companies. This project is independent and is not affiliated with,
sponsored by, or endorsed by Autodesk or Microsoft.
