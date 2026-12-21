using System.Runtime.InteropServices;

namespace WinAutoClicker;

public sealed class MainForm : Form
{
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_TOGGLE = 1;
    private const int HOTKEY_STOP = 2;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const byte KEYEVENTF_KEYUP = 0x0002;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, nuint dwExtraInfo);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, nuint dwExtraInfo);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    private enum Lang { ZhTw, English, Japanese, Korean }

    private readonly ComboBox languageInput = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 145 };
    private readonly ComboBox actionInput = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 145 };
    private readonly NumericUpDown intervalInput = new() { Minimum = 1, Maximum = 60000, Value = 100, Increment = 10, Width = 88, ThousandsSeparator = true };
    private readonly TrackBar intervalSlider = new() { Minimum = 0, Maximum = 1000, Value = 370, TickStyle = TickStyle.None, Width = 210, Height = 32, SmallChange = 1, LargeChange = 25 };
    private readonly NumericUpDown countInput = new() { Minimum = 0, Maximum = 1000000, Value = 0, Width = 105, ThousandsSeparator = true };
    private readonly CheckBox cycleEnabledInput = new() { AutoSize = true };
    private readonly ComboBox durationInput = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 125 };
    private readonly NumericUpDown customDurationInput = new() { Minimum = 1, Maximum = 86400, Value = 30, Width = 75 };
    private readonly NumericUpDown cyclesInput = new() { Minimum = 1, Maximum = 100000, Value = 10, Width = 105, ThousandsSeparator = true };
    private readonly ComboBox buttonInput = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 145 };
    private readonly ComboBox positionInput = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205 };
    private readonly Label positionLabel = new() { AutoSize = true };
    private readonly Label statusLabel = new() { AutoSize = true };
    private readonly Label totalLabel = new() { AutoSize = true };
    private readonly Label durationLabel = new() { AutoSize = true };
    private readonly Label cyclesLabel = new() { AutoSize = true };
    private readonly Label countdownLabel = new() { AutoSize = true, ForeColor = Color.DarkSlateBlue };
    private readonly Label heading = new() { AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold) };
    private readonly Label hint = new() { AutoSize = true, ForeColor = Color.DimGray };
    private readonly Label languageLabel = new() { AutoSize = true };
    private readonly Label actionLabel = new() { AutoSize = true };
    private readonly Label intervalLabel = new() { AutoSize = true };
    private readonly Label buttonLabel = new() { AutoSize = true };
    private readonly Label positionTitleLabel = new() { AutoSize = true };
    private readonly Label fixedPositionLabel = new() { AutoSize = true };
    private readonly Label countLabel = new() { AutoSize = true };
    private readonly Label operationLabel = new() { AutoSize = true };
    private readonly Label countHintLabel = new() { AutoSize = true, ForeColor = Color.DimGray, Padding = new Padding(5, 5, 0, 0) };
    private readonly Label keyLabel = new() { AutoSize = true, Padding = new Padding(5, 7, 0, 0) };
    private readonly Button keyCaptureButton = new() { AutoSize = true };
    private readonly Button startButton = new() { Width = 135, Height = 34 };
    private readonly Button stopButton = new() { Width = 110, Height = 34 };
    private readonly Button captureButton = new() { AutoSize = true };
    private readonly System.Windows.Forms.Timer clickTimer = new();
    private readonly System.Windows.Forms.Timer sessionTimer = new();

    private int fixedX, fixedY;
    private bool hasFixedPosition;
    private bool syncingInterval;
    private bool waitingForKey;
    private long clickCount;
    private long targetCount;
    private bool isRunning;
    private Keys selectedKey = Keys.A;
    private Lang currentLang = Lang.ZhTw;
    private DateTime sessionEndsAt;
    private DateTime sessionStartedAt;
    private int cycleDurationSeconds = 30;
    private int activeCycleIndex = 1;
    private long cycleActionCount;

    private sealed record Strings(
        string WindowTitle, string Heading, string Hint, string Language, string ActionMode,
        string MouseMode, string KeyboardMode, string Interval, string MouseButton,
        string ClickPosition, string FixedPosition, string ClickCount, string Operation,
        string LeftButton, string RightButton, string FollowCursor, string FixedCoordinates,
        string CapturePosition, string Start, string Stop, string Running, string Stopped,
        string Clicked, string InfiniteHint, string NeedPositionTitle, string NeedPositionMessage,
        string Fast, string Slow, string KeyboardKey, string SetKey, string PressKeyPrompt,
        string KeySaved, string ReservedKey);

    private static readonly Dictionary<Lang, Strings> Texts = new()
    {
        [Lang.ZhTw] = new(
            "Windows 滑鼠連點器", "連點設定", "快捷鍵：F6 開始／停止　F7 強制停止",
            "介面語言", "連按類型", "滑鼠連點", "鍵盤連按", "連點間隔（毫秒）", "滑鼠按鍵",
            "點擊位置", "固定位置設定", "連點次數", "操作",
            "滑鼠左鍵", "滑鼠右鍵", "目前滑鼠位置（跟隨游標）", "固定座標",
            "記錄目前滑鼠位置", "開始 (F6)", "停止 (F7)", "狀態：連按中", "狀態：停止",
            "已執行：{0} 次", "0 = 持續連按", "尚未設定座標", "請先按「記錄目前滑鼠位置」設定固定座標。",
            "快", "慢", "鍵盤按鍵", "設定按鍵", "請按下要連按的按鍵（Esc 取消）",
            "已設定按鍵：", "F6、F7 為程式控制快捷鍵，不能設定為連按按鍵。"),
        [Lang.English] = new(
            "Windows Auto Clicker", "Auto Clicker Settings", "Hotkeys: F6 Start/Stop   F7 Stop",
            "Language", "Action type", "Mouse clicking", "Keyboard pressing", "Interval (ms)", "Mouse button",
            "Click position", "Fixed position", "Repeat count", "Controls",
            "Left button", "Right button", "Follow current cursor", "Fixed coordinates",
            "Capture mouse position", "Start (F6)", "Stop (F7)", "Status: Running", "Status: Stopped",
            "Actions: {0}", "0 = Continuous", "Position not set", "Capture the current mouse position first.",
            "Fast", "Slow", "Keyboard key", "Set key", "Press the key to repeat (Esc to cancel)",
            "Selected key: ", "F6 and F7 are reserved for app controls."),
        [Lang.Japanese] = new(
            "Windows マウス連打ツール", "連打設定", "ショートカット：F6 開始／停止　F7 停止",
            "表示言語", "連打タイプ", "マウスクリック", "キーボード連打", "間隔（ミリ秒）", "マウスボタン",
            "クリック位置", "固定位置", "回数", "操作",
            "左クリック", "右クリック", "カーソルに追従", "固定座標",
            "現在位置を記録", "開始 (F6)", "停止 (F7)", "状態：実行中", "状態：停止",
            "実行回数：{0}", "0 = 無制限", "座標未設定", "先に現在のマウス位置を記録してください。",
            "速い", "遅い", "キー", "キーを設定", "連打するキーを押してください（Esc でキャンセル）",
            "設定キー：", "F6 と F7 はアプリ操作用のため設定できません。"),
        [Lang.Korean] = new(
            "Windows 마우스 오토 클릭커", "오토 클릭 설정", "단축키: F6 시작／중지　F7 중지",
            "언어", "반복 유형", "마우스 클릭", "키보드 반복", "간격（밀리초）", "마우스 버튼",
            "클릭 위치", "고정 위치", "반복 횟수", "작업",
            "왼쪽 버튼", "오른쪽 버튼", "현재 커서 따라가기", "고정 좌표",
            "현재 위치 저장", "시작 (F6)", "중지 (F7)", "상태: 실행 중", "상태: 중지",
            "실행 횟수: {0}", "0 = 무제한", "위치 미설정", "먼저 현재 마우스 위치를 저장하세요.",
            "빠름", "느림", "키보드 키", "키 설정", "반복할 키를 누르세요（Esc 취소）",
            "설정된 키: ", "F6 및 F7은 앱 제어용으로 예약되어 있습니다。")
    };

    public MainForm()
    {
        Text = "Windows 滑鼠連點器";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        KeyPreview = true;
        ClientSize = new Size(490, 600);
        MinimumSize = MaximumSize = Size;
        Font = new Font("Segoe UI", 9f);
        BackColor = Color.FromArgb(246, 248, 251);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(17, 13, 17, 7), ColumnCount = 2, RowCount = 12
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        for (int i = 2; i < 14; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));

        layout.Controls.Add(heading, 0, 0); layout.SetColumnSpan(heading, 2);
        layout.Controls.Add(hint, 0, 1); layout.SetColumnSpan(hint, 2);

        languageInput.Items.AddRange(new object[] { "繁體中文", "English", "日本語", "한국어" });
        languageInput.SelectedIndex = 0;
        AddRow(layout, 2, languageLabel, languageInput);
        actionInput.SelectedIndexChanged += (_, _) => UpdateModeVisibility();
        AddRow(layout, 3, actionLabel, actionInput);

        var intervalPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
        intervalPanel.Controls.Add(intervalInput);
        intervalPanel.Controls.Add(intervalSlider);
        AddRow(layout, 4, intervalLabel, intervalPanel);

        AddRow(layout, 5, new Label { AutoSize = true, Text = " " }, cycleEnabledInput);

        var durationPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
        durationPanel.Controls.Add(durationInput);
        durationPanel.Controls.Add(customDurationInput);
        AddRow(layout, 6, durationLabel, durationPanel);
        AddRow(layout, 7, cyclesLabel, cyclesInput);

        AddRow(layout, 8, buttonLabel, buttonInput);
        AddRow(layout, 9, positionTitleLabel, positionInput);

        var fixedPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
        fixedPanel.Controls.Add(captureButton);
        fixedPanel.Controls.Add(positionLabel);
        AddRow(layout, 10, fixedPositionLabel, fixedPanel);

        var keyPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
        keyPanel.Controls.Add(keyCaptureButton);
        keyPanel.Controls.Add(keyLabel);
        AddRow(layout, 11, new Label { AutoSize = true, Text = " " }, keyPanel);

        var countPanel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
        countPanel.Controls.Add(countInput);
        countPanel.Controls.Add(countHintLabel);
        AddRow(layout, 12, countLabel, countPanel);

        var actions = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
        actions.Controls.Add(startButton); actions.Controls.Add(stopButton);
        layout.RowCount = 14;
        AddRow(layout, 13, operationLabel, actions);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Padding = new Padding(17, 2, 8, 2),
            ColumnCount = 2,
            RowCount = 2,
            BackColor = BackColor
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        statusLabel.AutoSize = true;
        totalLabel.AutoSize = true;
        countdownLabel.AutoSize = true;
        countdownLabel.ForeColor = Color.DarkSlateBlue;
        footer.Controls.Add(statusLabel, 0, 0);
        footer.Controls.Add(totalLabel, 1, 0);
        footer.Controls.Add(countdownLabel, 0, 1);
        footer.SetColumnSpan(countdownLabel, 2);
        Controls.Add(layout);
        Controls.Add(footer);

        languageInput.SelectedIndexChanged += (_, _) =>
        {
            currentLang = (Lang)languageInput.SelectedIndex;
            ApplyLanguage();
        };
        durationInput.SelectedIndexChanged += (_, _) => UpdateCycleControls();
        cycleEnabledInput.CheckedChanged += (_, _) => UpdateCycleControls();
        intervalInput.ValueChanged += (_, _) =>
        {
            if (syncingInterval) return;
            syncingInterval = true;
            intervalSlider.Value = IntervalToSlider((int)intervalInput.Value);
            syncingInterval = false;
        };
        intervalSlider.ValueChanged += (_, _) =>
        {
            if (syncingInterval) return;
            syncingInterval = true;
            intervalInput.Value = Math.Clamp(SliderToInterval(intervalSlider.Value), (int)intervalInput.Minimum, (int)intervalInput.Maximum);
            syncingInterval = false;
        };

        keyCaptureButton.Click += (_, _) =>
        {
            waitingForKey = true;
            keyCaptureButton.Text = T.PressKeyPrompt;
            keyCaptureButton.Enabled = false;
            Focus();
        };
        KeyDown += HandleKeyCapture;
        captureButton.Click += (_, _) => CapturePosition();
        startButton.Click += (_, _) => StartClicking();
        stopButton.Click += (_, _) => StopClicking(false);
        clickTimer.Tick += (_, _) => PerformAction();
        sessionTimer.Interval = 200;
        sessionTimer.Tick += (_, _) => UpdateSessionCountdown();

        FormClosed += (_, _) =>
        {
            clickTimer.Stop();
            sessionTimer.Stop();
            UnregisterHotKey(Handle, HOTKEY_TOGGLE);
            UnregisterHotKey(Handle, HOTKEY_STOP);
        };
        Shown += (_, _) =>
        {
            RegisterHotKey(Handle, HOTKEY_TOGGLE, 0, (uint)Keys.F6);
            RegisterHotKey(Handle, HOTKEY_STOP, 0, (uint)Keys.F7);
        };

        ApplyLanguage();
        intervalSlider.Value = IntervalToSlider((int)intervalInput.Value);
        UpdateModeVisibility();
    }

    private void HandleKeyCapture(object? sender, KeyEventArgs e)
    {
        if (!waitingForKey) return;
        e.SuppressKeyPress = true;
        e.Handled = true;
        if (e.KeyCode == Keys.Escape)
        {
            waitingForKey = false;
            keyCaptureButton.Enabled = true;
            ApplyLanguage();
            return;
        }
        if (e.KeyCode == Keys.F6 || e.KeyCode == Keys.F7)
        {
            MessageBox.Show(T.ReservedKey, T.KeyboardKey, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        selectedKey = e.KeyCode;
        waitingForKey = false;
        keyCaptureButton.Enabled = true;
        ApplyLanguage();
    }

    private void UpdateModeVisibility()
    {
        bool keyboardMode = actionInput.SelectedIndex == 1;
        buttonLabel.Visible = !keyboardMode;
        buttonInput.Visible = !keyboardMode;
        positionTitleLabel.Visible = !keyboardMode;
        positionInput.Visible = !keyboardMode;
        fixedPositionLabel.Visible = !keyboardMode;
        captureButton.Visible = !keyboardMode;
        positionLabel.Visible = !keyboardMode;
        keyCaptureButton.Visible = keyboardMode;
        keyLabel.Visible = keyboardMode;
        // Keep row layout stable while hiding controls not used by selected mode.
    }

    private static int IntervalToSlider(int ms)
    {
        double ratio = Math.Log(Math.Max(1, ms)) / Math.Log(60000);
        return Math.Clamp((int)Math.Round(ratio * 1000), 0, 1000);
    }

    private static int SliderToInterval(int value)
    {
        double ms = Math.Pow(60000, value / 1000.0);
        return Math.Clamp((int)Math.Round(ms), 1, 60000);
    }

    private static void AddRow(TableLayoutPanel panel, int row, Control label, Control control)
    {
        label.Anchor = AnchorStyles.Left;
        control.Anchor = AnchorStyles.Left;
        panel.Controls.Add(label, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private Strings T => Texts[currentLang];

    private void ApplyLanguage()
    {
        var t = T;
        Text = t.WindowTitle;
        heading.Text = t.Heading;
        hint.Text = t.Hint;
        languageLabel.Text = t.Language;
        actionLabel.Text = t.ActionMode;
        intervalLabel.Text = t.Interval;
        durationLabel.Text = DurationLabelText();
        cyclesLabel.Text = CyclesLabelText();
        cycleEnabledInput.Text = CycleEnabledText();
        int oldDuration = Math.Max(0, durationInput.SelectedIndex);
        durationInput.Items.Clear();
        durationInput.Items.AddRange(DurationOptions());
        durationInput.SelectedIndex = Math.Min(oldDuration, durationInput.Items.Count - 1);
        UpdateCycleControls();
        buttonLabel.Text = t.MouseButton;
        positionTitleLabel.Text = t.ClickPosition;
        fixedPositionLabel.Text = t.FixedPosition;
        countLabel.Text = t.ClickCount;
        operationLabel.Text = t.Operation;

        int selectedAction = Math.Max(0, actionInput.SelectedIndex);
        int selectedButton = Math.Max(0, buttonInput.SelectedIndex);
        int selectedPosition = Math.Max(0, positionInput.SelectedIndex);
        actionInput.Items.Clear();
        actionInput.Items.AddRange(new object[] { t.MouseMode, t.KeyboardMode });
        actionInput.SelectedIndex = selectedAction;
        buttonInput.Items.Clear();
        buttonInput.Items.AddRange(new object[] { t.LeftButton, t.RightButton });
        buttonInput.SelectedIndex = selectedButton;
        positionInput.Items.Clear();
        positionInput.Items.AddRange(new object[] { t.FollowCursor, t.FixedCoordinates });
        positionInput.SelectedIndex = selectedPosition;

        captureButton.Text = t.CapturePosition;
        if (!waitingForKey) keyCaptureButton.Text = t.SetKey;
        keyLabel.Text = $"{t.KeyboardKey}: {selectedKey}";
        startButton.Text = t.Start;
        stopButton.Text = t.Stop;
        positionLabel.Text = hasFixedPosition ? $"X={fixedX}, Y={fixedY}" : t.NeedPositionTitle;
        statusLabel.Text = isRunning ? t.Running : t.Stopped;
        statusLabel.ForeColor = isRunning ? Color.ForestGreen : Color.Firebrick;
        totalLabel.Text = string.Format(t.Clicked, clickCount.ToString("N0"));
        countHintLabel.Text = t.InfiniteHint;
        startButton.Enabled = !isRunning;
        stopButton.Enabled = isRunning;
        UpdateModeVisibility();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            if (m.WParam.ToInt32() == HOTKEY_TOGGLE)
            {
                if (isRunning) StopClicking(false); else StartClicking();
            }
            else if (m.WParam.ToInt32() == HOTKEY_STOP) StopClicking(false);
        }
        base.WndProc(ref m);
    }

    private void CapturePosition()
    {
        if (GetCursorPos(out POINT p))
        {
            fixedX = p.X;
            fixedY = p.Y;
            hasFixedPosition = true;
            positionLabel.Text = $"X={fixedX}, Y={fixedY}";
            positionInput.SelectedIndex = 1;
        }
    }

    private void StartClicking()
    {
        if (waitingForKey || isRunning) return;
        if (actionInput.SelectedIndex == 0 && positionInput.SelectedIndex == 1 && !hasFixedPosition)
        {
            MessageBox.Show(T.NeedPositionMessage, T.NeedPositionTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        clickCount = 0;
        targetCount = (long)countInput.Value;
        if (cycleEnabledInput.Checked)
        {
            cycleDurationSeconds = durationInput.SelectedIndex switch
            {
                0 => 30,
                1 => 60,
                2 => 300,
                3 => 600,
                _ => (int)customDurationInput.Value
            };
            int cycleCount = (int)cyclesInput.Value;
            long totalSeconds = (long)cycleDurationSeconds * cycleCount;
            sessionStartedAt = DateTime.Now;
            sessionEndsAt = sessionStartedAt.AddSeconds(totalSeconds);
            activeCycleIndex = 1;
            cycleActionCount = 0;
        }

        clickTimer.Interval = (int)intervalInput.Value;
        isRunning = true;
        clickTimer.Start();
        if (cycleEnabledInput.Checked)
        {
            sessionTimer.Start();
            UpdateSessionCountdown();
        }
        else
        {
            sessionTimer.Stop();
            countdownLabel.Text = "";
        }
        ApplyLanguage();
    }

    private void StopClicking(bool completed)
    {
        clickTimer.Stop();
        sessionTimer.Stop();
        isRunning = false;
        countdownLabel.Text = completed ? AutoStoppedText() : "";
        ApplyLanguage();
        if (completed)
            MessageBox.Show(AutoStoppedText(), T.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void UpdateSessionCountdown()
    {
        if (!isRunning) return;
        DateTime now = DateTime.Now;
        TimeSpan remaining = sessionEndsAt - now;
        if (remaining <= TimeSpan.Zero)
        {
            StopClicking(true);
            return;
        }

        double elapsed = Math.Max(0, (now - sessionStartedAt).TotalSeconds);
        int totalCycles = (int)cyclesInput.Value;
        int currentCycle = Math.Min(totalCycles, (int)(elapsed / cycleDurationSeconds) + 1);

        // At the start of each new cycle, reset the per-cycle action counter
        // and resume clicking if a per-cycle action limit is configured.
        if (currentCycle != activeCycleIndex)
        {
            activeCycleIndex = currentCycle;
            cycleActionCount = 0;
            if (!clickTimer.Enabled)
                clickTimer.Start();
        }

        TimeSpan cycleRemaining = TimeSpan.FromSeconds(cycleDurationSeconds - (elapsed % cycleDurationSeconds));
        if (currentCycle == totalCycles)
            cycleRemaining = remaining;

        countdownLabel.Text = $"{CycleText(currentCycle, totalCycles)}  {RemainingText(remaining)}  {NextCycleText(cycleRemaining)}";
    }

    private string[] DurationOptions()
    {
        return currentLang switch
        {
            Lang.English => new[] { "30 seconds", "1 minute", "5 minutes", "10 minutes", "Custom" },
            Lang.Japanese => new[] { "30秒", "1分", "5分", "10分", "カスタム" },
            Lang.Korean => new[] { "30초", "1분", "5분", "10분", "사용자 지정" },
            _ => new[] { "30 秒", "1 分鐘", "5 分鐘", "10 分鐘", "自訂" }
        };
    }

    private string CycleEnabledText() => currentLang switch
    {
        Lang.English => "Enable cyclic execution", Lang.Japanese => "循環実行を有効にする", Lang.Korean => "반복 실행 사용", _ => "啟用循環執行"
    };

    private void UpdateCycleControls()
    {
        bool enabled = cycleEnabledInput.Checked && !isRunning;
        cycleEnabledInput.Enabled = !isRunning;
        durationInput.Enabled = enabled;
        customDurationInput.Enabled = enabled && durationInput.SelectedIndex == 4;
        cyclesInput.Enabled = enabled;
        if (!enabled && !isRunning) countdownLabel.Text = "";
    }

    private string DurationLabelText() => currentLang switch
    {
        Lang.English => "Cycle duration", Lang.Japanese => "1回の実行時間", Lang.Korean => "회차 실행 시간", _ => "每次循環時間"
    };

    private string CyclesLabelText() => currentLang switch
    {
        Lang.English => "Cycle count", Lang.Japanese => "繰り返し回数", Lang.Korean => "반복 횟수", _ => "循環次數"
    };

    private string RemainingText(TimeSpan remaining) => currentLang switch
    {
        Lang.English => "Remaining: " + remaining.ToString(@"hh\:mm\:ss"),
        Lang.Japanese => "残り時間：" + remaining.ToString(@"hh\:mm\:ss"),
        Lang.Korean => "남은 시간: " + remaining.ToString(@"hh\:mm\:ss"),
        _ => "剩餘時間：" + remaining.ToString(@"hh\:mm\:ss")
    };

    private string NextCycleText(TimeSpan remaining) => currentLang switch
    {
        Lang.English => "Next cycle in: " + remaining.ToString(@"hh\:mm\:ss"),
        Lang.Japanese => "次のサイクルまで：" + remaining.ToString(@"hh\:mm\:ss"),
        Lang.Korean => "다음 회차까지: " + remaining.ToString(@"hh\:mm\:ss"),
        _ => "下一個循環倒數：" + remaining.ToString(@"hh\:mm\:ss")
    };

    private string CycleText(int current, int total) => currentLang switch
    {
        Lang.English => $"Cycle {current}/{total}",
        Lang.Japanese => $"サイクル {current}/{total}",
        Lang.Korean => $"회차 {current}/{total}",
        _ => $"循環 {current}/{total}"
    };

    private string AutoStoppedText() => currentLang switch
    {
        Lang.English => "Scheduled cycles completed. Auto-stopped.",
        Lang.Japanese => "設定した回数が完了したため自動停止しました。",
        Lang.Korean => "설정한 반복 횟수가 완료되어 자동 중지되었습니다。",
        _ => "已完成設定循環次數，自動停止。"
    };

    private void PerformAction()
    {
        if (actionInput.SelectedIndex == 1)
        {
            keybd_event((byte)selectedKey, 0, 0, 0);
            keybd_event((byte)selectedKey, 0, KEYEVENTF_KEYUP, 0);
        }
        else
        {
            if (positionInput.SelectedIndex == 1)
                Cursor.Position = new Point(fixedX, fixedY);

            uint down = buttonInput.SelectedIndex == 0 ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_RIGHTDOWN;
            uint up = buttonInput.SelectedIndex == 0 ? MOUSEEVENTF_LEFTUP : MOUSEEVENTF_RIGHTUP;
            mouse_event(down, 0, 0, 0, 0);
            mouse_event(up, 0, 0, 0, 0);
        }

        clickCount++;
        totalLabel.Text = string.Format(T.Clicked, clickCount.ToString("N0"));

        if (cycleEnabledInput.Checked)
        {
            cycleActionCount++;
            // A non-zero action count is a per-cycle limit. Once reached,
            // pause until the next scheduled cycle begins.
            if (targetCount > 0 && cycleActionCount >= targetCount)
                clickTimer.Stop();
        }
        else if (targetCount > 0 && clickCount >= targetCount)
        {
            StopClicking(false);
        }
    }
}
