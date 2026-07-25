namespace DvdBurner;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        // ── top panel: input file ──────────────────────────────────────────
        lblInput    = new Label();
        txtInput    = new TextBox();
        btnBrowse   = new Button();

        // ── options group ─────────────────────────────────────────────────
        grpOptions  = new GroupBox();
        lblFormat   = new Label();
        rdoNtsc     = new RadioButton();
        rdoPal      = new RadioButton();
        lblAspect   = new Label();
        cboAspect   = new ComboBox();
        chkFitDisc  = new CheckBox();

        // ── target group ─────────────────────────────────────────────────
        grpTarget   = new GroupBox();
        lblTarget   = new Label();
        cboTarget   = new ComboBox();
        btnRefresh  = new Button();

        // ── progress ─────────────────────────────────────────────────────
        lblStatus   = new Label();
        progressBar = new ProgressBar();
        txtLog      = new TextBox();

        // ── bottom buttons ────────────────────────────────────────────────
        btnStart    = new Button();
        btnCancel   = new Button();

        // ── top-level layout ──────────────────────────────────────────────
        tlpMain     = new TableLayoutPanel();

        grpOptions.SuspendLayout();
        grpTarget.SuspendLayout();
        tlpMain.SuspendLayout();
        SuspendLayout();

        // lblInput
        lblInput.Text     = "AVI file:";
        lblInput.AutoSize = true;
        lblInput.Anchor   = AnchorStyles.Left | AnchorStyles.Top;

        // txtInput
        txtInput.ReadOnly = true;
        txtInput.Anchor   = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;

        // btnBrowse
        btnBrowse.Text   = "Browse…";
        btnBrowse.Width  = 90;
        btnBrowse.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        btnBrowse.Click += BtnBrowse_Click;

        // ── options group ─────────────────────────────────────────────────
        grpOptions.Text    = "Encoding options";
        grpOptions.Padding = new Padding(8);

        lblFormat.Text     = "TV format:";
        lblFormat.AutoSize = true;
        lblFormat.Location = new Point(10, 24);

        rdoNtsc.Text      = "NTSC (720×480, 29.97 fps)";
        rdoNtsc.AutoSize  = true;
        rdoNtsc.Checked   = true;
        rdoNtsc.Location  = new Point(90, 22);

        rdoPal.Text     = "PAL (720×576, 25 fps)";
        rdoPal.AutoSize = true;
        rdoPal.Location = new Point(310, 22);

        lblAspect.Text     = "Aspect ratio:";
        lblAspect.AutoSize = true;
        lblAspect.Location = new Point(10, 54);

        cboAspect.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAspect.Items.AddRange(new object[] { "4:3", "16:9" });
        cboAspect.SelectedIndex = 1;
        cboAspect.Width         = 80;
        cboAspect.Location      = new Point(90, 51);

        chkFitDisc.Text      = "Fit to DVD-5 disc (auto bitrate)";
        chkFitDisc.AutoSize  = true;
        chkFitDisc.Checked   = true;
        chkFitDisc.Location  = new Point(190, 52);

        grpOptions.Controls.AddRange(new Control[]
            { lblFormat, rdoNtsc, rdoPal, lblAspect, cboAspect, chkFitDisc });
        grpOptions.Height  = 82;
        grpOptions.Anchor  = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;

        // ── target group ─────────────────────────────────────────────────
        grpTarget.Text    = "Burn target";
        grpTarget.Padding = new Padding(8);

        lblTarget.Text     = "Destination:";
        lblTarget.AutoSize = true;
        lblTarget.Location = new Point(10, 26);

        cboTarget.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTarget.Anchor        = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        cboTarget.Location      = new Point(90, 23);
        cboTarget.Width         = 400;

        btnRefresh.Text      = "Refresh";
        btnRefresh.Width     = 70;
        btnRefresh.Location  = new Point(500, 22);
        btnRefresh.Click    += BtnRefresh_Click;

        grpTarget.Controls.AddRange(new Control[] { lblTarget, cboTarget, btnRefresh });
        grpTarget.Height = 60;
        grpTarget.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;

        // lblStatus
        lblStatus.Text     = "Ready.";
        lblStatus.AutoSize = true;

        // progressBar
        progressBar.Minimum = 0;
        progressBar.Maximum = 100;
        progressBar.Anchor  = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        progressBar.Height  = 20;

        // txtLog
        txtLog.Multiline   = true;
        txtLog.ReadOnly    = true;
        txtLog.ScrollBars  = ScrollBars.Vertical;
        txtLog.Font        = new Font("Consolas", 8.25f);
        txtLog.BackColor   = SystemColors.Window;
        txtLog.Anchor      = AnchorStyles.Left | AnchorStyles.Right |
                             AnchorStyles.Top  | AnchorStyles.Bottom;
        txtLog.Height      = 160;

        // btnStart
        btnStart.Text    = "Start";
        btnStart.Width   = 90;
        btnStart.Height  = 30;
        btnStart.Anchor  = AnchorStyles.Right;
        btnStart.Click  += BtnStart_Click;

        // btnCancel
        btnCancel.Text    = "Cancel";
        btnCancel.Width   = 90;
        btnCancel.Height  = 30;
        btnCancel.Enabled = false;
        btnCancel.Anchor  = AnchorStyles.Right;
        btnCancel.Click  += BtnCancel_Click;

        // ── main TableLayoutPanel ─────────────────────────────────────────
        tlpMain.Dock       = DockStyle.Fill;
        tlpMain.Padding    = new Padding(10);
        tlpMain.ColumnCount = 3;
        tlpMain.RowCount    = 7;
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // row 0: file picker
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // row 1: options
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // row 2: target
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // row 3: status label
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // row 4: progress bar
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // row 5: log
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // row 6: buttons

        // Row 0: file picker
        tlpMain.Controls.Add(lblInput,  0, 0);
        tlpMain.Controls.Add(txtInput,  1, 0);
        tlpMain.Controls.Add(btnBrowse, 2, 0);

        // Row 1: options (spans all columns)
        tlpMain.Controls.Add(grpOptions, 0, 1);
        tlpMain.SetColumnSpan(grpOptions, 3);

        // Row 2: target (spans all columns)
        tlpMain.Controls.Add(grpTarget, 0, 2);
        tlpMain.SetColumnSpan(grpTarget, 3);

        // Row 3: status label (spans all columns)
        tlpMain.Controls.Add(lblStatus, 0, 3);
        tlpMain.SetColumnSpan(lblStatus, 3);

        // Row 4: progress bar (spans all columns)
        tlpMain.Controls.Add(progressBar, 0, 4);
        tlpMain.SetColumnSpan(progressBar, 3);

        // Row 5: log (spans all columns)
        tlpMain.Controls.Add(txtLog, 0, 5);
        tlpMain.SetColumnSpan(txtLog, 3);

        // Row 6: buttons (right-aligned, last two columns)
        var pnlButtons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize      = true,
            Anchor        = AnchorStyles.Right
        };
        pnlButtons.Controls.AddRange(new Control[] { btnCancel, btnStart });
        tlpMain.Controls.Add(pnlButtons, 0, 6);
        tlpMain.SetColumnSpan(pnlButtons, 3);

        // ── MainForm ──────────────────────────────────────────────────────
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode       = AutoScaleMode.Font;
        ClientSize          = new Size(680, 520);
        MinimumSize         = new Size(560, 480);
        Text                = "DVD Burner";
        Controls.Add(tlpMain);

        grpOptions.ResumeLayout(false);
        grpOptions.PerformLayout();
        grpTarget.ResumeLayout(false);
        grpTarget.PerformLayout();
        tlpMain.ResumeLayout(false);
        tlpMain.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    // ── control declarations ──────────────────────────────────────────────
    private Label             lblInput    = null!;
    private TextBox           txtInput    = null!;
    private Button            btnBrowse   = null!;
    private GroupBox          grpOptions  = null!;
    private Label             lblFormat   = null!;
    private RadioButton       rdoNtsc     = null!;
    private RadioButton       rdoPal      = null!;
    private Label             lblAspect   = null!;
    private ComboBox          cboAspect   = null!;
    private CheckBox          chkFitDisc  = null!;
    private GroupBox          grpTarget   = null!;
    private Label             lblTarget   = null!;
    private ComboBox          cboTarget   = null!;
    private Button            btnRefresh  = null!;
    private Label             lblStatus   = null!;
    private ProgressBar       progressBar = null!;
    private TextBox           txtLog      = null!;
    private Button            btnStart    = null!;
    private Button            btnCancel   = null!;
    private TableLayoutPanel  tlpMain     = null!;
}
