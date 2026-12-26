using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ExcelScheduleLink.Layout;
using ExcelScheduleLink.Revit2024.Link;

namespace ExcelScheduleLink.Revit2024.UI
{
    /// <summary>What the user asked for when the Column Widths dialog closed.</summary>
    internal enum LayoutDialogAction
    {
        Cancelled,
        ApplyAndClose,
        DiscardAndClose,
        ApplyAndOpenSchedule,
        DiscardAndOpenSchedule
    }

    /// <summary>
    /// The requested action and, after a successful closing apply, its message.
    /// </summary>
    internal sealed class LayoutDialogOutcome
    {
        public LayoutDialogAction Action = LayoutDialogAction.Cancelled;
        public string AppliedMessage;
    }

    /// <summary>
    /// Column Widths dialog (design v0.8.0 10): a one-way modal that edits
    /// CANDIDATE values only. Fit Content / Distribute Evenly / Restore Excel
    /// Widths / Fit to Total update the grid. The command-supplied callback applies
    /// candidates without transferring Revit ownership to the dialog.
    ///
    /// Each grid row keeps its immutable schedule column index in its Tag, and
    /// sorting/reordering is disabled, so candidates are rebuilt by column index
    /// and never by display order. The "A/B/C" labels are cosmetic.
    /// </summary>
    internal sealed class LayoutDialog : Form
    {
        private enum LayoutApplyAttempt
        {
            Applied,
            StillEditing,
            Fatal
        }

        private sealed class RowState
        {
            public int ColumnIndex;   // immutable identity of the schedule column
            public double Feet;       // current candidate (internal units)
            public bool Invalid;      // last edit could not be parsed
        }

        private const string WidthColumnName = "width";

        private readonly LengthUnitChoice _unit;
        private readonly string[] _columnHeadings;
        private readonly Func<double[], FitContentResult> _fitContent;
        private readonly Func<ExcelWidthResult> _restoreExcel;
        private readonly Func<double[], ColumnWidthMode, RowHeightMode, LayoutSourceSnapshot, LayoutApplyResult> _applyNow;
        private readonly int _columnCount;
        private readonly TableLayoutPanel _root;
        private readonly Control _buttonRow;

        private readonly DataGridView _grid;
        private readonly TextBox _targetTotal;
        private readonly Label _status;
        private readonly RadioButton _policyKeep;
        private readonly RadioButton _policyRecalculate;
        private readonly RadioButton _rowPolicyDefault;
        private readonly RadioButton _rowPolicyKeep;
        private readonly Button _applyClose;
        private Label _comfortableWidth;

        private bool _dirty;
        private bool _suppressEvents;
        private bool _updatingContentMinimum;
        private bool _applying;
        private bool _fatalRegenerationFailure;
        private bool _settingTargetTotal;
        private bool _targetTotalTyped;
        private LayoutSourceSnapshot _sourceSnapshot;
        private FixedTotalFitResult _fitContentDiagnostics;

        public LayoutDialogOutcome Outcome { get; private set; }

        public LayoutDialog(
            string scheduleName,
            double[] currentFeet,
            ColumnWidthMode currentMode,
            RowHeightMode currentRowMode,
            LengthUnitChoice unit,
            IReadOnlyList<string> columnHeadings,
            Func<double[], FitContentResult> fitContentProvider,
            Func<ExcelWidthResult> restoreExcelProvider,
            Func<double[], ColumnWidthMode, RowHeightMode, LayoutSourceSnapshot, LayoutApplyResult> applyNowProvider)
        {
            _unit = unit;
            _columnHeadings = NormalizeColumnHeadings(columnHeadings,
                currentFeet != null ? currentFeet.Length : 0);
            _fitContent = fitContentProvider;
            _restoreExcel = restoreExcelProvider;
            _applyNow = applyNowProvider;
            _columnCount = currentFeet != null ? currentFeet.Length : 0;
            Outcome = new LayoutDialogOutcome();

            // DPI: deliberately no AutoScaleMode and no explicit Font here. Doing
            // nothing about DPI - inheriting Revit's own awareness and WinForms'
            // default font scaling - is what renders crisply on a 4K monitor;
            // forcing AutoScaleMode.Dpi made this dialog soft. Same rule for every
            // dialog in this add-in.
            Text = UserMessages.LayoutDialogTitle;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            MinimumSize = new Size(620, 580);
            ClientSize = new Size(640, 620);

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                Padding = new Padding(12),
                AutoScroll = true // scroll content instead of letting rows overlap
            };
            _root = root;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // never auto-expand
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // schedule label
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // grid
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // quick layout
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // reload policies
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // status
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // buttons

            root.Controls.Add(new Label
            {
                Text = UserMessages.LayoutDialogScheduleLabel + " " + scheduleName,
                AutoSize = true,
                AutoEllipsis = true,
                Margin = new Padding(3, 0, 3, 6)
            }, 0, 0);

            _grid = BuildGrid();
            root.Controls.Add(_grid, 0, 1);
            root.Controls.Add(BuildQuickGroup(), 0, 2);
            root.Controls.Add(BuildPolicyGroup(
                currentMode, currentRowMode,
                out _policyKeep, out _policyRecalculate,
                out _rowPolicyDefault, out _rowPolicyKeep), 0, 3);

            _status = new Label
            {
                AutoSize = true,
                Margin = new Padding(3, 6, 3, 6),
                MaximumSize = new Size(560, 0)
            };
            root.Controls.Add(_status, 0, 4);

            Control buttons = BuildButtons(out _applyClose);
            _buttonRow = buttons;
            root.Controls.Add(buttons, 0, 5);

            Controls.Add(root);
            root.SizeChanged += OnRootSizeChanged;
            AcceptButton = _applyClose;

            Control[] found = Controls.Find("targetTotal", true);
            _targetTotal = found.Length > 0 ? (TextBox)found[0] : new TextBox();
            _targetTotal.TextChanged += OnTargetTotalTextChanged;
            _targetTotal.Leave += UpdateTargetTotalIfUntyped;

            LoadRows(currentFeet);
            UpdateTargetTotalIfUntyped(this, EventArgs.Empty);
            UpdateStatus();
        }

        protected override void OnLoad(EventArgs e)
        {
            // Size first: Form.OnLoad centers a modal dialog on its parent, so the
            // final size must be known before that happens.
            EnsureContentWidth();
            EnsureContentHeight();
            base.OnLoad(e);
        }

        /// <summary>
        /// Raises the minimum width so the button row fits beside a vertical
        /// scrollbar at the inherited font size. Measured once, at load.
        /// </summary>
        private void EnsureContentWidth()
        {
            int requiredClientWidth = _root.Padding.Horizontal
                + _buttonRow.Margin.Horizontal
                + _buttonRow.GetPreferredSize(Size.Empty).Width
                + SystemInformation.VerticalScrollBarWidth;
            int requiredWidth = requiredClientWidth + (Width - ClientSize.Width);
            if (requiredWidth > MinimumSize.Width)
            {
                MinimumSize = new Size(requiredWidth, MinimumSize.Height);
            }
            if (Width < MinimumSize.Width)
            {
                Width = MinimumSize.Width;
            }
        }

        private void EnsureContentHeight()
        {
            if (_updatingContentMinimum)
            {
                return;
            }

            _updatingContentMinimum = true;
            try
            {
                int requiredClientHeight = GetRequiredClientHeight();
                _root.AutoScrollMinSize = new Size(0, requiredClientHeight);

                if (requiredClientHeight <= ClientSize.Height)
                {
                    return;
                }

                int nonClientHeight = Height - ClientSize.Height;
                Screen screen = Screen.FromControl(this);
                int maximumClientHeight = Math.Max(
                    0, screen.WorkingArea.Height - nonClientHeight);
                int targetClientHeight = Math.Min(requiredClientHeight, maximumClientHeight);
                if (targetClientHeight <= ClientSize.Height)
                {
                    return;
                }

                ClientSize = new Size(ClientSize.Width, targetClientHeight);
                _root.PerformLayout();
            }
            finally
            {
                _updatingContentMinimum = false;
            }
        }

        private int GetRequiredClientHeight()
        {
            _root.PerformLayout();

            int contentWidth = Math.Max(0, _root.ClientSize.Width - _root.Padding.Horizontal);
            int requiredClientHeight = _root.Padding.Vertical;
            for (int row = 0; row < _root.RowCount; row++)
            {
                Control child = _root.GetControlFromPosition(0, row);
                if (child == null)
                {
                    continue;
                }

                int preferredHeight;
                if (ReferenceEquals(child, _grid))
                {
                    preferredHeight = _grid.MinimumSize.Height;
                }
                else
                {
                    if (_root.RowStyles[row].SizeType != SizeType.AutoSize)
                    {
                        continue;
                    }
                    preferredHeight = child.GetPreferredSize(new Size(
                        Math.Max(0, contentWidth - child.Margin.Horizontal), 0)).Height;
                }

                requiredClientHeight += preferredHeight + child.Margin.Vertical;
            }
            return requiredClientHeight;
        }

        private void OnRootSizeChanged(object sender, EventArgs e)
        {
            UpdateContentMinimum();
        }

        private void UpdateContentMinimum()
        {
            if (_updatingContentMinimum)
            {
                return;
            }

            _updatingContentMinimum = true;
            try
            {
                _root.AutoScrollMinSize = new Size(0, GetRequiredClientHeight());
            }
            finally
            {
                _updatingContentMinimum = false;
            }
        }

        // ------------------------------------------------------------ building

        private DataGridView BuildGrid()
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToOrderColumns = false,  // display order must stay put
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2,
                BackgroundColor = SystemColors.Window,
                Margin = new Padding(3, 0, 3, 8),
                // Header and rows must grow with the font, otherwise the first row
                // is clipped at high DPI.
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
                MinimumSize = new Size(0, 120) // never let the list collapse to nothing
            };

            DataGridViewTextBoxColumn label = new DataGridViewTextBoxColumn
            {
                Name = "label",
                HeaderText = UserMessages.LayoutGridColumnHeader,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable, // no sorting at all
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            };
            label.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            DataGridViewTextBoxColumn width = new DataGridViewTextBoxColumn
            {
                Name = WidthColumnName,
                HeaderText = UserMessages.LayoutGridWidthHeader + " (" + LengthUnitHelper.Label(_unit) + ")",
                SortMode = DataGridViewColumnSortMode.NotSortable,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells
            };
            width.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            width.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.Columns.Add(label);
            grid.Columns.Add(width);

            grid.CellEndEdit += OnCellEndEdit;
            return grid;
        }

        private Control BuildQuickGroup()
        {
            // A TableLayoutPanel, not a GroupBox: GroupBox.AutoSize ignores docked
            // children, so its caption band clipped the last button row at high DPI.
            // A bold caption label plus spacing gives the same grouping visually.
            // One full-width column holds the wrapping text rows; the buttons sit
            // in their own two-column panel. A label spanning two percent columns
            // is measured too tall, and the surplus stretched the last button row.
            TableLayoutPanel grid = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 5,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 2, 3, 8)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            // Explicit row styles: without them the panel spreads rows evenly and
            // the buttons stretch to fill the leftover height.
            for (int r = 0; r < 5; r++) grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label caption = new Label
            {
                Text = UserMessages.LayoutQuickGroup,
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3, 0, 3, 2)
            };
            grid.Controls.Add(caption, 0, 0);

            Label note = new Label
            {
                Text = UserMessages.LayoutQuickNote,
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                UseMnemonic = false, // the text contains "&" (Apply & Close), not an access key
                Margin = new Padding(3, 0, 3, 6)
            };
            grid.Controls.Add(note, 0, 1);

            ToolTip tips = new ToolTip();

            // Target total row (spans both columns).
            TableLayoutPanel targetRow = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 4)
            };
            targetRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            targetRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            targetRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            targetRow.Controls.Add(new Label
            {
                Text = UserMessages.LayoutTargetTotalLabel,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 7, 6, 3)
            }, 0, 0);
            TextBox target = new TextBox
            {
                Name = "targetTotal",
                Width = 90,
                TextAlign = HorizontalAlignment.Right,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 6, 3)
            };
            targetRow.Controls.Add(target, 1, 0);
            targetRow.Controls.Add(new Label
            {
                Text = LengthUnitHelper.Label(_unit),
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 7, 3, 3)
            }, 2, 0);
            grid.Controls.Add(targetRow, 0, 2);

            // No fixed pixel width: the full-width column wraps it like the note.
            _comfortableWidth = new Label
            {
                AutoSize = true,
                Visible = false,
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 0, 3, 6)
            };
            grid.Controls.Add(_comfortableWidth, 0, 3);

            Button fit = MakeButton(UserMessages.LayoutFitContent, OnFitContent);
            tips.SetToolTip(fit, UserMessages.LayoutFitContentTip);
            Button distribute = MakeButton(UserMessages.LayoutDistributeEvenly, OnDistributeEvenly);
            tips.SetToolTip(distribute, UserMessages.LayoutDistributeTip);
            Button restore = MakeButton(UserMessages.LayoutRestoreExcel, OnRestoreExcel);
            tips.SetToolTip(restore, UserMessages.RestoreExcelWidthsTooltip);
            Button fitTotal = MakeButton(UserMessages.LayoutFitToTotal, OnFitToTotal);
            tips.SetToolTip(fitTotal, UserMessages.LayoutFitToTotalTip);

            // Two equal columns keep the widest button inside half the width.
            TableLayoutPanel buttons = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            buttons.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            buttons.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            buttons.Controls.Add(fit, 0, 0);
            buttons.Controls.Add(distribute, 1, 0);
            buttons.Controls.Add(restore, 0, 1);
            buttons.Controls.Add(fitTotal, 1, 1);
            grid.Controls.Add(buttons, 0, 4);

            return grid;
        }

        private Control BuildPolicyGroup(
            ColumnWidthMode currentColumnMode, RowHeightMode currentRowMode,
            out RadioButton columnKeep, out RadioButton columnRecalculate,
            out RadioButton rowDefault, out RadioButton rowKeep)
        {
            TableLayoutPanel outer = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 2, 3, 6)
            };
            outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            TableLayoutPanel columnGroup = BuildPolicySubgroup(
                UserMessages.LayoutPolicyGroup,
                UserMessages.LayoutPolicyKeep,
                UserMessages.LayoutPolicyRecalculate,
                currentColumnMode == ColumnWidthMode.KeepManualWidths,
                null,
                out columnKeep, out columnRecalculate);
            TableLayoutPanel rowGroup = BuildPolicySubgroup(
                UserMessages.LayoutRowPolicyGroup,
                UserMessages.RowModeFitToText,
                UserMessages.RowModeKeepManual,
                currentRowMode != RowHeightMode.KeepManualHeights,
                UserMessages.LayoutRowPolicyHint,
                out rowDefault, out rowKeep);

            outer.Controls.Add(columnGroup, 0, 0);
            outer.Controls.Add(rowGroup, 0, 1);
            return outer;
        }

        private TableLayoutPanel BuildPolicySubgroup(
            string title, string firstText, string secondText,
            bool firstChecked, string hint,
            out RadioButton first, out RadioButton second)
        {
            bool hasHint = !string.IsNullOrEmpty(hint);
            int rowCount = hasHint ? 4 : 3;
            TableLayoutPanel group = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = rowCount,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 4)
            };
            group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < rowCount; r++)
            {
                group.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            group.Controls.Add(new Label
            {
                Text = title,
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(3, 0, 3, 2)
            }, 0, 0);

            first = new RadioButton
            {
                Text = firstText,
                AutoSize = true,
                Checked = firstChecked
            };
            second = new RadioButton
            {
                Text = secondText,
                AutoSize = true,
                Checked = !firstChecked
            };
            first.CheckedChanged += OnPolicyChanged;
            second.CheckedChanged += OnPolicyChanged;

            group.Controls.Add(first, 0, 1);
            group.Controls.Add(second, 0, 2);
            if (hasHint)
            {
                group.Controls.Add(new Label
                {
                    Text = hint,
                    AutoSize = true,
                    ForeColor = SystemColors.GrayText,
                    MaximumSize = new Size(560, 0),
                    Margin = new Padding(3, 0, 3, 2)
                }, 0, 3);
            }
            return group;
        }

        private Control BuildButtons(out Button applyClose)
        {
            // Grid instead of a fixed-height flow panel: a percent spacer column
            // right-aligns the buttons and the row height follows the font, so
            // nothing is cut off at large scaling.
            TableLayoutPanel host = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(3, 4, 3, 0)
            };
            host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // spacer
            host.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            host.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            host.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            host.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // "Apply" keeps the dialog open so several width variants can be tried
            // against the real schedule; the command owns the transaction (this
            // dialog runs inside the command's Revit API context, like the Link
            // Manager does).
            Button applyNow = new Button
            {
                Text = UserMessages.LayoutApply,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(6, 3, 0, 3)
            };
            applyNow.Click += OnApplyNow;
            new ToolTip().SetToolTip(applyNow, UserMessages.LayoutApplyTip);

            applyClose = new Button
            {
                Text = UserMessages.LayoutApplyAndClose,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(6, 3, 0, 3)
            };
            applyClose.Click += OnApplyAndClose;

            Button openView = new Button
            {
                Text = UserMessages.LayoutOpenScheduleView,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(6, 3, 0, 3)
            };
            openView.Click += OnOpenScheduleView;

            Button close = new Button
            {
                Text = UserMessages.LayoutClose,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(6, 3, 0, 3)
            };
            close.Click += OnCloseClicked;

            host.Controls.Add(applyNow, 1, 0);
            host.Controls.Add(applyClose, 2, 0);
            host.Controls.Add(openView, 3, 0);
            host.Controls.Add(close, 4, 0);

            FormClosing += OnFormClosing;
            return host;
        }

        private static Button MakeButton(string text, EventHandler handler)
        {
            // Dock=Fill: the button takes its cell's width instead of demanding a
            // fixed one, so long labels never overflow the group at large fonts.
            Button b = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                Margin = new Padding(3, 3, 3, 3)
            };
            b.Click += handler;
            return b;
        }

        // ------------------------------------------------------------- row data

        private void LoadRows(double[] feet)
        {
            _suppressEvents = true;
            _grid.Rows.Clear();
            for (int i = 0; i < _columnCount; i++)
            {
                int index = _grid.Rows.Add(
                    UserMessages.LayoutColumnName(i, _columnHeadings),
                    string.Empty);
                DataGridViewRow row = _grid.Rows[index];
                row.Tag = new RowState { ColumnIndex = i, Feet = feet[i] };
                WriteCell(row);
            }
            _suppressEvents = false;
        }

        private void WriteCell(DataGridViewRow row)
        {
            RowState state = (RowState)row.Tag;
            DataGridViewCell cell = row.Cells[WidthColumnName];
            cell.Value = FormatDisplay(state.Feet);
            cell.ErrorText = state.Invalid
                ? LengthUnitHelper.InvalidNumbersMessage(
                    new[] { state.ColumnIndex }, _unit, _columnHeadings)
                : string.Empty;
            cell.Style.BackColor = state.Invalid
                ? Color.MistyRose
                : SystemColors.Window;
        }

        private void SetAllFeet(double[] feet)
        {
            if (feet == null) return;
            _suppressEvents = true;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                RowState state = (RowState)row.Tag;
                if (state.ColumnIndex >= 0 && state.ColumnIndex < feet.Length)
                {
                    state.Feet = feet[state.ColumnIndex]; // rebuilt by column index, not row order
                    state.Invalid = false;
                    WriteCell(row);
                }
            }
            _suppressEvents = false;
            UpdateTargetTotalIfUntyped(this, EventArgs.Empty);
        }

        private double[] CurrentFeet()
        {
            double[] feet = new double[_columnCount];
            for (int i = 0; i < feet.Length; i++) feet[i] = LayoutMetrics.MinColumnFeet;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                RowState state = (RowState)row.Tag;
                if (state.ColumnIndex >= 0 && state.ColumnIndex < feet.Length)
                {
                    feet[state.ColumnIndex] = state.Feet;
                }
            }
            return feet;
        }

        // ------------------------------------------------------------- handlers

        private void OnCellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressEvents || e.RowIndex < 0) return;
            DataGridViewRow row = _grid.Rows[e.RowIndex];
            RowState state = (RowState)row.Tag;
            object value = row.Cells[WidthColumnName].Value;
            string text = value != null ? value.ToString().Trim() : string.Empty;

            double parsed;
            bool ok = double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed);
            if (!ok)
            {
                // Also accept the invariant separator, so "12.5" works on a comma locale.
                ok = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed);
            }
            if (!ok || double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed <= 0.0)
            {
                ClearFitContentFeedback();
                state.Invalid = true;
                WriteCell(row);
                SetStatus(LengthUnitHelper.InvalidNumbersMessage(
                    new[] { state.ColumnIndex }, _unit, _columnHeadings), true);
                return;
            }

            double displayed;
            string formatted = FormatDisplay(state.Feet);
            bool displayedOk = double.TryParse(
                formatted, NumberStyles.Float, CultureInfo.CurrentCulture, out displayed);
            if (displayedOk && parsed == displayed)
            {
                state.Invalid = false;
                _suppressEvents = true;
                WriteCell(row);
                _suppressEvents = false;
                UpdateFitContentStatus();
                return;
            }

            ClearFitContentFeedback();
            state.Feet = LengthUnitHelper.ToFeet(parsed, _unit);
            state.Invalid = false;
            _sourceSnapshot = null;
            _suppressEvents = true;
            WriteCell(row);
            _suppressEvents = false;
            MarkDirty(true);
            UpdateStatus();
            UpdateTargetTotalIfUntyped(this, EventArgs.Empty);
        }

        private void OnFitContent(object sender, EventArgs e)
        {
            if (_fatalRegenerationFailure) return;
            if (_fitContent == null) return;
            if (_grid.IsCurrentCellInEditMode)
            {
                _grid.EndEdit();
            }
            if (!ValidateBeforeApply()) return;

            FitContentResult result = _fitContent(CurrentFeet());
            if (result != null && result.FatalRegenerationFailure)
            {
                try { SetFatalRegenerationFailure(result.UserMessage); }
                finally { CloseFatalOutcome(); }
                return;
            }
            if (result == null || !result.Success || result.Feet == null)
            {
                string message = result != null
                    && !string.IsNullOrEmpty(result.UserMessage)
                    ? result.UserMessage : UserMessages.LayoutFitContentReadFailed(true);
                SetStatus(message, true);
                MessageBox.Show(this, message, UserMessages.DialogTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _sourceSnapshot = null;
            SetAllFeet(result.Feet);
            MarkDirty(true);
            _fitContentDiagnostics = result.FixedTotal;
            if (_fitContentDiagnostics == null)
            {
                ClearFitContentFeedback();
            }
            else
            {
                SetComfortableWidthText(_fitContentDiagnostics.Stage
                    == FitContentStage.Comfortable
                    ? string.Empty
                    : LengthUnitHelper.FitContentComfort(
                        _fitContentDiagnostics, _unit));
            }
            UpdateFitContentStatus();
        }

        private void OnDistributeEvenly(object sender, EventArgs e)
        {
            ClearFitContentFeedback();
            _sourceSnapshot = null;
            double total = 0.0;
            foreach (double f in CurrentFeet()) total += f;
            SetAllFeet(LayoutOps.DistributeEvenlyFeet(_columnCount, total));
            MarkDirty(true);
            UpdateStatus();
        }

        private void OnRestoreExcel(object sender, EventArgs e)
        {
            if (_fatalRegenerationFailure) return;
            if (_restoreExcel == null) return;
            ExcelWidthResult result = _restoreExcel();
            if (result != null && result.FatalRegenerationFailure)
            {
                try { SetFatalRegenerationFailure(result.UserMessage); }
                finally { CloseFatalOutcome(); }
                return;
            }
            if (result == null || !result.Success)
            {
                // Candidates and dirty state stay exactly as they were.
                MessageBox.Show(this,
                    result != null ? result.UserMessage : UserMessages.LayoutNotLinked,
                    UserMessages.DialogTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ClearFitContentFeedback();
            SetAllFeet(result.Feet);
            _sourceSnapshot = result.SourceSnapshot;
            MarkDirty(false); // widths changed, but the reload policies must not be touched
            UpdateStatus();
        }

        private void OnFitToTotal(object sender, EventArgs e)
        {
            double targetFeet;
            if (!_targetTotalTyped)
            {
                targetFeet = SumFeet();
            }
            else
            {
                string text = _targetTotal.Text != null ? _targetTotal.Text.Trim() : string.Empty;
                double target;
                bool ok = double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out target)
                    || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out target);
                if (!ok || double.IsNaN(target) || double.IsInfinity(target) || target <= 0.0)
                {
                    SetStatus(UserMessages.LayoutInvalidTarget2, true);
                    return;
                }
                targetFeet = LengthUnitHelper.ToFeet(target, _unit);
            }

            FitToTotalResult result = LayoutOps.FitToTotalFeet(CurrentFeet(), targetFeet);
            if (result.Achievable && WidthsUnchanged(result.Feet, CurrentFeet()))
            {
                SetAllFeet(CurrentFeet());
                UpdateFitContentStatus();
                return;
            }

            ClearFitContentFeedback();
            _sourceSnapshot = null;
            SetAllFeet(result.Feet);
            MarkDirty(true);

            if (!result.Achievable)
            {
                double reachable = 0.0;
                foreach (double f in result.Feet) reachable += f;
                SetStatus(UserMessages.LayoutFitToTotalNotReached(
                    LengthUnitHelper.FromFeet(reachable, _unit),
                    LengthUnitHelper.Label(_unit)), true);
            }
            else
            {
                UpdateStatus();
            }
        }

        private void OnTargetTotalTextChanged(object sender, EventArgs e)
        {
            if (_settingTargetTotal) return;
            _targetTotalTyped = !string.IsNullOrWhiteSpace(_targetTotal.Text);
        }

        private void UpdateTargetTotalIfUntyped(object sender, EventArgs e)
        {
            if (_targetTotalTyped) return;
            _settingTargetTotal = true;
            _targetTotal.Text = FormatDisplay(SumFeet());
            _settingTargetTotal = false;
        }

        private void OnPolicyChanged(object sender, EventArgs e)
        {
            if (_suppressEvents) return;
            RadioButton rb = sender as RadioButton;
            if (rb != null && !rb.Checked) return; // only react to the newly checked one
            _dirty = true;
            UpdateFitContentStatus();
        }

        private void OnApplyNow(object sender, EventArgs e)
        {
            string appliedMessage;
            try
            {
                ApplyCurrentCandidates(out appliedMessage);
            }
            finally
            {
                if (_fatalRegenerationFailure) CloseFatalOutcome();
            }
        }

        private void SetFatalRegenerationFailure(string message)
        {
            // Revit's document is no longer legal to read after a regeneration
            // failure. The caller closes this dialog without asking about unsaved
            // candidates; the command must return too.
            _fatalRegenerationFailure = true;
            PrepareOutcome(LayoutDialogAction.Cancelled);
            SetStatus(message, true);
            MessageBox.Show(this, message, UserMessages.DialogTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void CloseFatalOutcome()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private ColumnWidthMode CurrentPolicy()
        {
            return _policyKeep.Checked
                ? ColumnWidthMode.KeepManualWidths
                : ColumnWidthMode.ApplyExcelWidths;
        }

        private RowHeightMode CurrentRowPolicy()
        {
            return _rowPolicyKeep.Checked
                ? RowHeightMode.KeepManualHeights
                : RowHeightMode.UseDefaultHeights;
        }

        private void OnApplyAndClose(object sender, EventArgs e)
        {
            CloseAfterApply(LayoutDialogAction.ApplyAndClose);
        }

        private void OnOpenScheduleView(object sender, EventArgs e)
        {
            if (_applying) return;
            if (_fatalRegenerationFailure)
            {
                Finish(LayoutDialogAction.Cancelled);
                return;
            }
            if (!_dirty)
            {
                Finish(LayoutDialogAction.DiscardAndOpenSchedule);
                return;
            }
            DialogResult answer = AskUnsaved();
            if (answer == DialogResult.Cancel) return;                 // stay in the dialog
            if (answer == DialogResult.No)
            {
                Finish(LayoutDialogAction.DiscardAndOpenSchedule);
                return;
            }
            CloseAfterApply(LayoutDialogAction.ApplyAndOpenSchedule);
        }

        private void OnCloseClicked(object sender, EventArgs e)
        {
            if (_applying) return;
            if (_fatalRegenerationFailure)
            {
                Finish(LayoutDialogAction.Cancelled);
                return;
            }
            if (!_dirty)
            {
                Finish(LayoutDialogAction.Cancelled);
                return;
            }
            DialogResult answer = AskUnsaved();
            if (answer == DialogResult.Cancel) return;
            if (answer == DialogResult.No)
            {
                Finish(LayoutDialogAction.DiscardAndClose);
                return;
            }
            CloseAfterApply(LayoutDialogAction.ApplyAndClose);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_applying)
            {
                e.Cancel = true;
                return;
            }
            if (_fatalRegenerationFailure)
            {
                e.Cancel = false;
                DialogResult = DialogResult.Cancel;
                return;
            }
            _grid.EndEdit();
            // The X button follows the same rules as Close.
            if (Outcome.Action != LayoutDialogAction.Cancelled || !_dirty) return;
            if (e.CloseReason != CloseReason.UserClosing) return;

            DialogResult answer = AskUnsaved();
            if (answer == DialogResult.Cancel) { e.Cancel = true; return; }
            if (answer == DialogResult.No)
            {
                PrepareOutcome(LayoutDialogAction.DiscardAndClose);
                DialogResult = DialogResult.OK;
                return;
            }
            LayoutApplyAttempt attempt;
            string appliedMessage;
            try
            {
                attempt = ApplyCurrentCandidates(out appliedMessage);
            }
            catch (Exception) when (_fatalRegenerationFailure)
            {
                DialogResult = DialogResult.Cancel;
                e.Cancel = false;
                return;
            }
            if (attempt == LayoutApplyAttempt.StillEditing)
            {
                e.Cancel = true;
                return;
            }
            if (attempt == LayoutApplyAttempt.Fatal)
            {
                DialogResult = DialogResult.Cancel;
                return;
            }
            PrepareOutcome(LayoutDialogAction.ApplyAndClose, appliedMessage);
            DialogResult = DialogResult.OK;
        }

        private void CloseAfterApply(LayoutDialogAction action)
        {
            LayoutApplyAttempt attempt;
            string appliedMessage;
            try
            {
                attempt = ApplyCurrentCandidates(out appliedMessage);
            }
            finally
            {
                if (_fatalRegenerationFailure) CloseFatalOutcome();
            }
            if (attempt == LayoutApplyAttempt.StillEditing
                || attempt == LayoutApplyAttempt.Fatal) return;
            Finish(action, appliedMessage);
        }

        /// <summary>
        /// Applied means the callback succeeded; StillEditing covers validation,
        /// declined consent or refusal; Fatal means regeneration failed. This
        /// method never closes the window because OnFormClosing calls it too.
        /// </summary>
        private LayoutApplyAttempt ApplyCurrentCandidates(out string appliedMessage)
        {
            appliedMessage = null;
            if (_applying) return LayoutApplyAttempt.StillEditing;
            if (_fatalRegenerationFailure)
            {
                return LayoutApplyAttempt.Fatal;
            }
            if (_applyNow == null) return LayoutApplyAttempt.StillEditing;
            if (!ValidateBeforeApply()) return LayoutApplyAttempt.StillEditing;

            _applying = true;
            try
            {
                double[] feet = CurrentFeet();
                ColumnWidthMode columnMode = CurrentPolicy();
                RowHeightMode rowMode = CurrentRowPolicy();
                LayoutSourceSnapshot sourceSnapshot = _sourceSnapshot;
                Control focusedControl = FindFocusedControl(_root);
                LayoutApplyResult result;
                _root.Enabled = false;
                try
                {
                    result = _applyNow(feet, columnMode, rowMode, sourceSnapshot);
                }
                finally
                {
                    _root.Enabled = true;
                    if (focusedControl != null && !focusedControl.IsDisposed
                        && focusedControl.CanFocus)
                    {
                        focusedControl.Focus();
                    }
                }

                if (result == null) return LayoutApplyAttempt.StillEditing;
                if (result.FatalRegenerationFailure)
                {
                    SetFatalRegenerationFailure(result.UserMessage);
                    return LayoutApplyAttempt.Fatal;
                }
                if (!result.Success)
                {
                    HighlightInvalidColumns(result.InvalidColumns);
                    SetStatus(result.UserMessage, true);
                    MessageBox.Show(this, result.UserMessage, UserMessages.DialogTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return LayoutApplyAttempt.StillEditing;
                }

                _dirty = false;
                _sourceSnapshot = null;
                string message = result.UserMessage;
                string fitNotes = LengthUnitHelper.FitContentNotes(
                    _fitContentDiagnostics, _unit, _columnHeadings);
                if (!string.IsNullOrEmpty(fitNotes)) message += "\n\n" + fitNotes;
                appliedMessage = message;
                SetStatus(message, false);
                return LayoutApplyAttempt.Applied;
            }
            finally
            {
                _applying = false;
            }
        }

        private static Control FindFocusedControl(Control parent)
        {
            if (parent.Focused) return parent;
            foreach (Control child in parent.Controls)
            {
                if (child.ContainsFocus)
                {
                    return FindFocusedControl(child);
                }
            }
            return null;
        }

        private static bool WidthsUnchanged(double[] left, double[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
            {
                if (Math.Abs(left[i] - right[i]) > LayoutOps.Tolerance) return false;
            }
            return true;
        }

        private DialogResult AskUnsaved()
        {
            return MessageBox.Show(this, UserMessages.LayoutUnsavedMain, UserMessages.DialogTitle,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        }

        private bool ValidateBeforeApply()
        {
            if (_grid.IsCurrentCellInEditMode)
            {
                _grid.EndEdit();
            }

            List<int> invalid = new List<int>();
            foreach (DataGridViewRow row in _grid.Rows)
            {
                RowState state = (RowState)row.Tag;
                if (state.Invalid) invalid.Add(state.ColumnIndex);
            }
            if (invalid.Count == 0) return true;

            SetStatus(LengthUnitHelper.InvalidNumbersMessage(
                invalid.ToArray(), _unit, _columnHeadings), true);
            return false;
        }

        private void PrepareOutcome(LayoutDialogAction action, string appliedMessage = null)
        {
            Outcome = new LayoutDialogOutcome
            {
                Action = action,
                AppliedMessage = action == LayoutDialogAction.ApplyAndClose
                    || action == LayoutDialogAction.ApplyAndOpenSchedule
                    ? appliedMessage : null
            };
        }

        private void Finish(LayoutDialogAction action, string appliedMessage = null)
        {
            PrepareOutcome(action, appliedMessage);
            DialogResult = action == LayoutDialogAction.Cancelled ? DialogResult.Cancel : DialogResult.OK;
            Close();
        }

        private static string[] NormalizeColumnHeadings(
            IReadOnlyList<string> headings, int count)
        {
            string[] result = new string[count < 0 ? 0 : count];
            if (headings == null || headings.Count != result.Length)
            {
                return result;
            }
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = headings[i] ?? string.Empty;
            }
            return result;
        }

        private void HighlightInvalidColumns(int[] columns)
        {
            if (columns == null || columns.Length == 0) return;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                RowState state = (RowState)row.Tag;
                if (Array.IndexOf(columns, state.ColumnIndex) < 0)
                {
                    continue;
                }
                DataGridViewCell cell = row.Cells[WidthColumnName];
                cell.Style.BackColor = Color.MistyRose;
                cell.ErrorText = LengthUnitHelper.InvalidNumbersMessage(
                    new[] { state.ColumnIndex }, _unit, _columnHeadings);
            }
        }

        private void ClearFitContentFeedback()
        {
            _fitContentDiagnostics = null;
            SetComfortableWidthText(string.Empty);
            UpdateContentMinimum();
        }

        // An empty estimate takes no row height: the label is hidden, not blank.
        private void SetComfortableWidthText(string text)
        {
            if (_comfortableWidth == null)
            {
                return;
            }
            _comfortableWidth.Text = text ?? string.Empty;
            _comfortableWidth.Visible = _comfortableWidth.Text.Length > 0;
        }

        private void UpdateFitContentStatus()
        {
            if (_fitContentDiagnostics == null)
            {
                UpdateStatus();
                return;
            }

            string status;
            bool warning = false;
            if (_fitContentDiagnostics.Stage == FitContentStage.Comfortable)
            {
                status = UserMessages.LayoutTotalPrefix
                    + FormatDisplay(_fitContentDiagnostics.ActualTotalFeet)
                    + " " + LengthUnitHelper.Label(_unit);
            }
            else
            {
                status = LengthUnitHelper.FitContentNotes(
                    _fitContentDiagnostics, _unit, _columnHeadings);
                warning = _fitContentDiagnostics.Stage
                    == FitContentStage.OutOfRange;
            }
            SetStatus(UserMessages.AppendLayoutRowPolicyNote(
                status, CurrentRowPolicy()), warning);
        }

        /// <summary>
        /// Marks the candidates as changed. <paramref name="presetKeep"/> switches
        /// the column reload policy to "keep" (Fit Content / Distribute / manual edits);
        /// Restore Excel Widths passes false so the column policy is left alone. The
        /// row policy is always left to the user's separate choice.
        /// </summary>
        private void MarkDirty(bool presetKeep)
        {
            _dirty = true;
            if (presetKeep && !_policyKeep.Checked)
            {
                _suppressEvents = true;
                _policyKeep.Checked = true;
                _suppressEvents = false;
            }
        }

        private double SumFeet()
        {
            double total = 0.0;
            foreach (double f in CurrentFeet()) total += f;
            return total;
        }

        private string FormatDisplay(double feet)
        {
            return LengthUnitHelper.FromFeet(feet, _unit)
                .ToString("F" + LengthUnitHelper.Decimals(_unit), CultureInfo.CurrentCulture);
        }

        private void UpdateStatus()
        {
            SetStatus(UserMessages.LayoutTotalPrefix + FormatDisplay(SumFeet())
                + " " + LengthUnitHelper.Label(_unit), false);
        }

        private void SetStatus(string text, bool warning)
        {
            _status.Text = text;
            _status.ForeColor = warning ? Color.Firebrick : SystemColors.ControlText;
            UpdateContentMinimum();
        }
    }
}
