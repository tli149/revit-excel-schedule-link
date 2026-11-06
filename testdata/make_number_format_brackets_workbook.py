"""Generate testdata/NumberFormatBrackets.xlsx, an English test workbook for
comparing Excel's display with the Revit schedule for bracket tags in number
formats: elapsed time, currency, locale, color, literal brackets, conditions
and DBNum.

Usage: python testdata/make_number_format_brackets_workbook.py   (requires openpyxl)
"""
import os
from datetime import datetime

from openpyxl import Workbook
from openpyxl.styles import Font


OUT = os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "NumberFormatBrackets.xlsx"
)
T = 1 / 86400


CASES = [
    ("E1", "[h]:mm", 1.5, "36:00", ""),
    ("E2", "[h]:mm", 8.5 / 24, "8:30", ""),
    ("E3", "[h]:mm:ss", 1.5, "36:00:00", "Stored as built-in format 46"),
    ("E4", "[hh]:mm", 3 / 24, "03:00", ""),
    ("E5", "[mm]:ss", 60 * T, "01:00", ""),
    ("E6", "[m]", 2.5 / 24, "150", ""),
    ("E7", "[s]", 60 * T, "60", ""),
    ("E8", "[h]:m", 1.5, "36:0", ""),
    (
        "E9",
        "[h]:mm",
        37799 * T,
        "10:29",
        "10:29:59; seconds are not rounded into minutes",
    ),
    ("E10", "[h]:mm:ss", 3600.6 * T, "1:00:01", "1:00:00.6 rounds to the second"),
    ("E11", "[h]:mm", 100, "2400:00", ""),
    ("E12", "[Red][h]:mm", 1.5, "36:00", "Color is not shown in Revit"),
    ("E13", "[$-411][h]:mm", 1.5, "36:00", ""),
    (
        "E14",
        "[h]:mm",
        -1.5,
        "-1.5",
        "By design: Excel shows ####; Revit shows the plain value",
    ),
    ("C1", "[$¥-411]#,##0", 1500, "¥1,500", ""),
    ("C2", "[$¥-411]#,##0", -1500, "-¥1,500", ""),
    ("C3", "#,##0.00 [$€-407]", 1234.5, "1,234.50 €", ""),
    ("C4", "[$USD] #,##0.00", 1234.5, "USD 1,234.50", ""),
    (
        "C5",
        '"¥"#,##0;[Red]"¥"-#,##0',
        1500,
        "¥1,500",
        "Excel's usual yen currency format",
    ),
    ("L1", "[$-411]#,##0", 1500, "1,500", ""),
    ("L2", "[$-411]yyyy/m/d", datetime(2026, 6, 10), "2026/6/10", ""),
    ("L3", "[$-409]h:mm AM/PM", 0.75, "6:00 PM", ""),
    ("K1", "[Red]0.0", 12.34, "12.3", "Color is not shown in Revit"),
    ("K2", '0.0 "[kW]"', 12.34, "12.3 [kW]", ""),
    ("K3", r"0.0 \[kW\]", 12.34, "12.3 [kW]", ""),
    (
        "Q1",
        "[>=1000]#,##0;0.00",
        12.345,
        "12.345",
        "By design: Excel shows 12.35; Revit shows the plain value",
    ),
    (
        "D1",
        "[DBNum1]0.0",
        12.34,
        "12.3",
        "By design: Excel may show other digit shapes; Revit shows 0-9",
    ),
]


def main():
    wb = Workbook()
    ws = wb.active
    ws.title = "Formats"

    headers = ["Case", "Format code", "Value", "Expected in Revit", "Note"]
    ws.append(headers)
    for cell in ws[1]:
        cell.font = Font(bold=True)

    for case_id, format_code, value, expected, note in CASES:
        ws.append([case_id, format_code, value, expected, note])
        row = ws.max_row
        ws.cell(row=row, column=1).number_format = "@"
        ws.cell(row=row, column=2).number_format = "@"
        ws.cell(row=row, column=3).number_format = format_code
        ws.cell(row=row, column=4).number_format = "@"
        ws.cell(row=row, column=5).number_format = "@"

    for column_cells in ws.iter_cols(min_row=1, max_row=ws.max_row, max_col=5):
        longest = max(len(str(cell.value)) for cell in column_cells)
        column_letter = column_cells[0].column_letter
        ws.column_dimensions[column_letter].width = longest + 2

    wb.save(OUT)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
