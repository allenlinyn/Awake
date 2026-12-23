namespace Awake;

internal sealed class TimeDialog : Form
{
    private readonly NumericUpDown minutes = new() { Minimum = 1, Maximum = 10080, Value = 60, Dock = DockStyle.Fill };
    private readonly DateTimePicker date = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Dock = DockStyle.Fill };

    public int Minutes => (int)minutes.Value;
    public DateTimeOffset Deadline => new(date.Value);

    public TimeDialog(bool until)
    {
        Text = until ? "保活至指定时间" : "自定义时长";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(330, 115);
        date.Value = DateTime.Now.AddHours(1);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = until ? "结束时间" : "时长（分钟）", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(until ? date : minutes, 1, 0);
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (until && (TimeZoneInfo.Local.IsInvalidTime(date.Value) || Deadline <= DateTimeOffset.Now))
            {
                DialogResult = DialogResult.None;
                MessageBox.Show(this, "请选择有效的未来时间。", "Awake", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 1);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
    }
}
