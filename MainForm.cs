using System.Drawing.Drawing2D;

namespace RadarTimeSync.GUI
{
    public class MainForm : Form
    {
        // ── Controls ────────────────────────────────────────────────────────
        private TextBox  _txtRadarIp    = null!;
        private TextBox  _txtPort       = null!;
        private TextBox  _txtPassword   = null!;
        private TextBox  _txtGateway    = null!;
        private TextBox  _txtNtp        = null!;
        private TextBox  _txtMask       = null!;

        private Button   _btnGetTime    = null!;
        private Button   _btnSync       = null!;
        private Button   _btnGetMode    = null!;
        private Button   _btnReboot     = null!;
        private RichTextBox _log        = null!;
        private Label    _lblRadarTime  = null!;
        private Label    _lblLocalTime  = null!;
        private System.Windows.Forms.Timer _clockTimer = null!;
        private Panel    _statusBar     = null!;
        private Label    _lblStatus     = null!;

        // ── Colors ───────────────────────────────────────────────────────────
        private static readonly Color BgDark      = Color.FromArgb(15, 20, 25);
        private static readonly Color BgPanel     = Color.FromArgb(22, 30, 38);
        private static readonly Color BgInput     = Color.FromArgb(30, 40, 50);
        private static readonly Color Accent      = Color.FromArgb(0, 210, 180);
        private static readonly Color AccentDim   = Color.FromArgb(0, 140, 120);
        private static readonly Color DangerColor = Color.FromArgb(220, 60, 60);
        private static readonly Color DangerDim   = Color.FromArgb(160, 40, 40);
        private static readonly Color TextMain    = Color.FromArgb(210, 225, 235);
        private static readonly Color TextDim     = Color.FromArgb(100, 130, 150);
        private static readonly Color BorderColor = Color.FromArgb(40, 60, 75);

        public MainForm()
        {
            BuildUI();
            StartClock();
        }

        // ── UI Construction ──────────────────────────────────────────────────

        private void BuildUI()
        {
            Text            = "Radar Time Sync";
            Size            = new Size(780, 660);
            MinimumSize     = new Size(780, 660);
            BackColor       = BgDark;
            ForeColor       = TextMain;
            Font            = new Font("Consolas", 9f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            StartPosition   = FormStartPosition.CenterScreen;

            // ── Title bar area ──
            var titlePanel = MakePanel(0, 0, ClientSize.Width, 54, Color.FromArgb(18, 26, 34));
            var lblTitle = new Label
            {
                Text      = "◈  RADAR TIME SYNC",
                Font      = new Font("Consolas", 14f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize  = false,
                Size      = new Size(400, 54),
                Location  = new Point(18, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var lblVersion = new Label
            {
                Text      = "v1.0",
                Font      = new Font("Consolas", 8f),
                ForeColor = TextDim,
                AutoSize  = false,
                Size      = new Size(60, 54),
                Location  = new Point(titlePanel.Width - 75, 0),
                TextAlign = ContentAlignment.MiddleRight
            };
            titlePanel.Controls.AddRange(new Control[] { lblTitle, lblVersion });
            Controls.Add(titlePanel);

            // ── Settings panel ──
            int settingsTop = 62;
            var settingsPanel = MakePanel(10, settingsTop, 370, 250, BgPanel);
            AddSectionLabel(settingsPanel, "CONNECTION SETTINGS", 12, 10);

            _txtRadarIp  = AddLabeledInput(settingsPanel, "Radar IP",   "", 10, 36,  160);
            _txtPort     = AddLabeledInput(settingsPanel, "Port",       "9090",          200, 36, 140);
            _txtPassword = AddLabeledInput(settingsPanel, "Password",   "",         10, 86,  340, password: true);
            _txtGateway  = AddLabeledInput(settingsPanel, "Gateway",    "",   10, 136, 160);
            _txtNtp      = AddLabeledInput(settingsPanel, "NTP Server", "",   200, 136, 140);
            _txtMask     = AddLabeledInput(settingsPanel, "Subnet Mask","", 10, 186, 340);
            Controls.Add(settingsPanel);

            // ── Time display panel ──
            var timePanel = MakePanel(390, settingsTop, 370, 250, BgPanel);
            AddSectionLabel(timePanel, "TIME STATUS", 12, 10);

            var lblLocalStatic = MakeDimLabel("LOCAL TIME", 12, 40, timePanel);
            _lblLocalTime = new Label
            {
                Font      = new Font("Consolas", 18f, FontStyle.Bold),
                ForeColor = Accent,
                AutoSize  = false,
                Size      = new Size(346, 36),
                Location  = new Point(12, 60),
                TextAlign = ContentAlignment.MiddleLeft,
                Text      = "–"
            };
            timePanel.Controls.Add(_lblLocalTime);

            var lblRadarStatic = MakeDimLabel("RADAR TIME", 12, 110, timePanel);
            _lblRadarTime = new Label
            {
                Font      = new Font("Consolas", 18f, FontStyle.Bold),
                ForeColor = TextDim,
                AutoSize  = false,
                Size      = new Size(346, 36),
                Location  = new Point(12, 130),
                TextAlign = ContentAlignment.MiddleLeft,
                Text      = "–"
            };
            timePanel.Controls.Add(_lblRadarTime);

            // Divider line
            var div = new Panel { BackColor = BorderColor, Size = new Size(346, 1), Location = new Point(12, 100) };
            timePanel.Controls.Add(div);

            Controls.Add(timePanel);

            // ── Action buttons ──
            int btnTop = settingsTop + 260;
            _btnGetTime = MakeActionButton("⟳  GET RADAR TIME",   10,  btnTop, 185, 50, Accent,    AccentDim);
            _btnSync    = MakeActionButton("⇄  SYNC NTP",        200,  btnTop, 185, 50, Accent,    AccentDim);
            _btnGetMode = MakeActionButton("◉  GET MODE",        390,  btnTop, 185, 50, Accent,    AccentDim);
            _btnReboot  = MakeActionButton("⚠  REBOOT RADAR",    580,  btnTop, 180, 50, DangerColor, DangerDim);

            _btnGetTime.Click += async (s, e) => await RunOperationAsync(GetTimeAsync,  "Getting radar time…");
            _btnSync.Click    += async (s, e) => await RunOperationAsync(SyncTimeAsync, "Syncing NTP…");
            _btnGetMode.Click += async (s, e) => await RunOperationAsync(GetModeAsync,  "Getting system mode…");
            _btnReboot.Click  += OnRebootClick;

            Controls.Add(_btnGetTime);
            Controls.Add(_btnSync);
            Controls.Add(_btnGetMode);
            Controls.Add(_btnReboot);

            // ── Log panel ──
            int logTop = btnTop + 60;
            var logPanel = MakePanel(10, logTop, 750, ClientSize.Height - logTop - 42, BgPanel);
            AddSectionLabel(logPanel, "OPERATION LOG", 12, 8);

            _log = new RichTextBox
            {
                BackColor    = BgDark,
                ForeColor    = TextMain,
                Font         = new Font("Consolas", 8.5f),
                ReadOnly     = true,
                BorderStyle  = BorderStyle.None,
                ScrollBars   = RichTextBoxScrollBars.Vertical,
                Size         = new Size(726, logPanel.Height - 42),
                Location     = new Point(12, 30),
                WordWrap     = false
            };
            logPanel.Controls.Add(_log);
            Controls.Add(logPanel);

            // ── Status bar ──
            _statusBar = new Panel
            {
                BackColor = Color.FromArgb(18, 26, 34),
                Size      = new Size(ClientSize.Width, 30),
                Location  = new Point(0, ClientSize.Height - 30)
            };
            _lblStatus = new Label
            {
                Text      = "Ready",
                ForeColor = TextDim,
                Font      = new Font("Consolas", 8f),
                AutoSize  = false,
                Size      = new Size(ClientSize.Width - 10, 30),
                Location  = new Point(10, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _statusBar.Controls.Add(_lblStatus);
            Controls.Add(_statusBar);

            _log.AppendText("[INFO] Application started. Configure settings and use buttons above.\r\n");
        }

        // ── Operations ───────────────────────────────────────────────────────

        private async Task RunOperationAsync(Func<RadarClient, Task> op, string statusMsg)
        {
            SetButtonsEnabled(false);
            SetStatus(statusMsg, TextDim);
            try
            {
                using var client = CreateClient();
                LogInfo("Opening session…");
                await client.OpenSessionAsync();
                LogOk("Session opened.");
                await op(client);
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
                SetStatus("Error — see log.", DangerColor);
            }
            finally
            {
                SetButtonsEnabled(true);
            }
        }

        private async Task GetTimeAsync(RadarClient client)
        {
            LogInfo("Requesting radar system time and network config…");
            var radarTime  = await client.GetRadarTimeAsync();
            var config     = await client.GetNetworkConfigAsync();
            
            UpdateNetworkFields(config.Netmask, config.Gateway, config.Ntp);
            
            var localTime  = DateTime.Now;
            var diff       = (localTime - radarTime).Duration();

            UpdateRadarTimeLabel(radarTime);
            LogOk($"Radar time : {radarTime:yyyy-MM-dd HH:mm:ss}");
            LogInfo($"Local time : {localTime:yyyy-MM-dd HH:mm:ss}");
            LogInfo($"Difference : {diff:hh\\:mm\\:ss}");

            if (diff <= TimeSpan.FromMinutes(5))
            {
                LogOk("Times are within 5 minutes — no sync needed.");
                SetStatus("Times in sync ✓", Accent);
            }
            else
            {
                LogWarn($"Times differ by {diff:hh\\:mm\\:ss} — consider running SYNC NTP.");
                SetStatus("Time drift detected!", DangerColor);
            }
        }

        private async Task GetModeAsync(RadarClient client)
        {
            LogInfo("Requesting radar system mode…");
            string mode = await client.GetSystemModeAsync();
            LogOk($"Radar mode: {mode}");
            SetStatus($"Mode: {mode}", Accent);
        }

        private async Task SyncTimeAsync(RadarClient client)
        {
            // ── Step 0: Set mode to Idle ──
            LogInfo("Setting radar mode → modeIdle…");
            await client.SetSystemModeAsync("modeIdle");
            LogOk("Radar mode set to modeIdle.");

            // ── Step 1: NTP Toggle ──
            LogInfo("Setting time source → NONE (manual)…");
            await client.SetTimeSourceNoneAsync();
            LogOk("Time source set to NONE.");

            LogInfo("Waiting 2 s…");
            await Task.Delay(2000);

            LogInfo("Setting time source → NTP…");
            await client.SetTimeSourceNtpAsync();
            LogOk("Time source set to NTP.");

            LogInfo("Waiting 10 s for NTP to synchronize…");
            await Task.Delay(10000);

            LogInfo("Requesting updated radar time…");
            var radarTime = await client.GetRadarTimeAsync();
            var localTime = DateTime.Now;
            var diff      = (localTime - radarTime).Duration();

            UpdateRadarTimeLabel(radarTime);
            LogOk($"Radar time after sync: {radarTime:yyyy-MM-dd HH:mm:ss}");
            LogInfo($"Difference           : {diff:hh\\:mm\\:ss}");

            if (diff <= TimeSpan.FromMinutes(5))
            {
                LogOk("Sync successful — times within 5 minutes.");
                SetStatus("Sync complete ✓", Accent);
            }
            else
            {
                LogWarn("Times still differ > 5 minutes after NTP toggle.");
                SetStatus("Sync may have failed — consider rebooting.", DangerColor);
            }

            // ── Step 2: Autotest ──
            LogInfo("Running self-test on radar…");
            await client.RequestSelfTestAsync();
            LogOk("Self-test completed successfully.");

            // ── Step 3: Set mode to Active ──
            LogInfo("Setting radar mode → modeActive…");
            await client.SetSystemModeAsync("modeActive");
            LogOk("Radar mode set to modeActive.");
        }

        private async void OnRebootClick(object? sender, EventArgs e)
        {
            var confirm = MessageBox.Show(
                "This will send a reboot command to the radar.\r\nAre you sure?",
                "Confirm Reboot",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (confirm != DialogResult.Yes) return;

            await RunOperationAsync(async client =>
            {
                LogWarn("Sending reboot command…");
                await client.RebootAsync();
                LogOk("Reboot command sent. Radar will restart.");
                UpdateRadarTimeLabel(null);
                SetStatus("Reboot command sent.", DangerColor);
            }, "Rebooting radar…");
        }

        // ── Logging helpers ──────────────────────────────────────────────────

        private void LogInfo(string msg)  => AppendLog($"[INFO]  {msg}", TextMain);
        private void LogOk(string msg)    => AppendLog($"[OK]    {msg}", Accent);
        private void LogWarn(string msg)  => AppendLog($"[WARN]  {msg}", Color.FromArgb(240, 190, 60));
        private void LogError(string msg) => AppendLog($"[ERROR] {msg}", DangerColor);

        private void AppendLog(string line, Color color)
        {
            if (_log.InvokeRequired) { _log.Invoke(() => AppendLog(line, color)); return; }
            _log.SelectionStart  = _log.TextLength;
            _log.SelectionLength = 0;
            _log.SelectionColor  = Color.FromArgb(80, 110, 130);
            _log.AppendText($"{DateTime.Now:HH:mm:ss}  ");
            _log.SelectionColor = color;
            _log.AppendText(line + "\r\n");
            _log.ScrollToCaret();
        }

        private void SetStatus(string text, Color color)
        {
            if (_lblStatus.InvokeRequired) { _lblStatus.Invoke(() => SetStatus(text, color)); return; }
            _lblStatus.Text      = text;
            _lblStatus.ForeColor = color;
        }

        private void UpdateRadarTimeLabel(DateTime? dt)
        {
            if (_lblRadarTime.InvokeRequired) { _lblRadarTime.Invoke(() => UpdateRadarTimeLabel(dt)); return; }
            _lblRadarTime.Text      = dt.HasValue ? dt.Value.ToString("yyyy-MM-dd  HH:mm:ss") : "–";
            _lblRadarTime.ForeColor = dt.HasValue ? Accent : TextDim;
        }

        private void UpdateNetworkFields(string mask, string gateway, string ntp)
        {
            if (_txtGateway.InvokeRequired) { _txtGateway.Invoke(() => UpdateNetworkFields(mask, gateway, ntp)); return; }
            _txtMask.Text    = mask;
            _txtGateway.Text = gateway;
            _txtNtp.Text     = ntp;
        }

        private void SetButtonsEnabled(bool enabled)
        {
            if (_btnGetTime.InvokeRequired)
            {
                _btnGetTime.Invoke(() => SetButtonsEnabled(enabled));
                return;
            }
            _btnGetTime.Enabled = enabled;
            _btnSync.Enabled    = enabled;
            _btnGetMode.Enabled = enabled;
            _btnReboot.Enabled  = enabled;
        }

        // ── Clock ────────────────────────────────────────────────────────────

        private void StartClock()
        {
            _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _clockTimer.Tick += (s, e) =>
            {
                _lblLocalTime.Text = DateTime.Now.ToString("yyyy-MM-dd  HH:mm:ss");
            };
            _clockTimer.Start();
            _lblLocalTime.Text = DateTime.Now.ToString("yyyy-MM-dd  HH:mm:ss");
        }

        // ── Factory ──────────────────────────────────────────────────────────

        private RadarClient CreateClient()
        {
            if (!int.TryParse(_txtPort.Text.Trim(), out int port))
                throw new ArgumentException("Port must be a number.");

            return new RadarClient(new RadarSettings(
                RadarAddress:   _txtRadarIp.Text.Trim(),
                Port:           port,
                Password:       _txtPassword.Text,
                GatewayAddress: _txtGateway.Text.Trim(),
                NtpAddress:     _txtNtp.Text.Trim()
            ));
        }

        // ── UI Helpers ───────────────────────────────────────────────────────

        private Panel MakePanel(int x, int y, int w, int h, Color bg)
        {
            var p = new Panel
            {
                BackColor = bg,
                Size      = new Size(w, h),
                Location  = new Point(x, y)
            };
            p.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderColor);
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            return p;
        }

        private static void AddSectionLabel(Panel parent, string text, int x, int y)
        {
            var lbl = new Label
            {
                Text      = text,
                Font      = new Font("Consolas", 7.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 160, 140),
                AutoSize  = true,
                Location  = new Point(x, y)
            };
            parent.Controls.Add(lbl);
        }

        private static Label MakeDimLabel(string text, int x, int y, Control parent)
        {
            var lbl = new Label
            {
                Text      = text,
                Font      = new Font("Consolas", 7.5f),
                ForeColor = Color.FromArgb(80, 110, 130),
                AutoSize  = true,
                Location  = new Point(x, y)
            };
            parent.Controls.Add(lbl);
            return lbl;
        }

        private TextBox AddLabeledInput(Panel parent, string label, string placeholder,
                                        int x, int y, int width, bool password = false)
        {
            var lbl = new Label
            {
                Text      = label.ToUpper(),
                Font      = new Font("Consolas", 7.5f),
                ForeColor = TextDim,
                AutoSize  = true,
                Location  = new Point(x, y)
            };
            var txt = new TextBox
            {
                Text            = placeholder,
                Font            = new Font("Consolas", 9.5f),
                BackColor       = BgInput,
                ForeColor       = TextMain,
                BorderStyle     = BorderStyle.FixedSingle,
                Size            = new Size(width, 24),
                Location        = new Point(x, y + 16),
                UseSystemPasswordChar = password
            };
            parent.Controls.AddRange(new Control[] { lbl, txt });
            return txt;
        }

        private Button MakeActionButton(string text, int x, int y, int w, int h,
                                         Color accent, Color accentDim)
        {
            bool hover = false;
            bool down  = false;

            var btn = new Button
            {
                Text      = text,
                Size      = new Size(w, h),
                Location  = new Point(x, y),
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Consolas", 9.5f, FontStyle.Bold),
                ForeColor = accent,
                BackColor = Color.FromArgb(18, 30, 40),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = accent;
            btn.FlatAppearance.BorderSize  = 1;
            btn.FlatAppearance.MouseOverBackColor  = Color.FromArgb(0, 30, 28);
            btn.FlatAppearance.MouseDownBackColor  = Color.FromArgb(0, 20, 18);

            return btn;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _clockTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}