using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FrMacro
{
    public class MainForm : Form
    {
        public const string APP_VERSION = "v1.0.0";
        public const string APP_AUTHOR = "Russofranco86";

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_CONTROL = 0x0002;
        private const uint VK_F10 = 0x79;
        private const uint VK_F11 = 0x7A;
        private const uint VK_F12 = 0x7B;

        private const int HOTKEY_ID_RECORD = 1;
        private const int HOTKEY_ID_PLAY = 2;
        private const int HOTKEY_ID_SPEED = 3;

        private readonly MacroManager _manager;
        private NotifyIcon _trayIcon;
        private bool _isExiting = false;

        // Controles de UI
        private Label _lblStatusBadge;
        private Label _lblEventCount;
        private Label _lblDuration;
        private Label _lblProgress;

        private Button _btnAbout;
        private Button _btnRecord;
        private Button _btnPlay;
        private Button _btnPause;
        private Button _btnStop;

        private ComboBox _cboSpeed;
        private CheckBox _chkLoop;
        private CheckBox _chkMinimizeOnRun;
        private CheckBox _chkStartWithWindows;
        private CheckBox _chkMinimizeToTrayOnClose;

        private Button _btnOpen;
        private Button _btnSave;
        private Button _btnClear;

        private readonly double[] _speeds = new double[] { 1.0, 1.5, 2.0, 4.0 };
        private readonly string[] _speedLabels = new string[] { "1x (Normal)", "1.5x (Rápido)", "2x (Muy Rápido)", "4x (Ultra Rápido)" };

        private const string REG_RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string APP_NAME = "FrMacro";

        public MainForm()
        {
            _manager = new MacroManager();
            InitializeComponent();
            SetupEvents();
            RegisterGlobalHotkeys();
            CheckStartupState();
            UpdateUI();
        }

        private void InitializeComponent()
        {
            this.Text = "FrMacro " + APP_VERSION + " - Grabador y Reproductor";
            this.Size = new Size(520, 585);
            this.MinimumSize = new Size(520, 585);
            this.MaximumSize = new Size(520, 585);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(24, 24, 37);
            this.ForeColor = Color.FromArgb(205, 214, 244);
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                this.Icon = SystemIcons.Application;
            }

            // Icono de bandeja
            _trayIcon = new NotifyIcon
            {
                Icon = this.Icon,
                Text = "FrMacro " + APP_VERSION,
                Visible = true
            };
            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Mostrar FrMacro", null, delegate { RestoreFromTray(); });
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("Grabar / Detener (CTRL+F10)", null, delegate { ToggleRecord(); });
            trayMenu.Items.Add("Reproducir / Pausar (CTRL+F11)", null, delegate { TogglePlayPause(); });
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("Acerca de...", null, delegate { ShowAboutDialog(); });
            trayMenu.Items.Add("Salir", null, delegate { ExitApplication(); });
            _trayIcon.ContextMenuStrip = trayMenu;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };

            // 1. HEADER
            Panel pnlHeader = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(520, 60),
                BackColor = Color.FromArgb(30, 30, 46)
            };

            Label lblTitle = new Label
            {
                Text = "⚡ FrMacro",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(137, 180, 250),
                Location = new Point(18, 10),
                AutoSize = true
            };

            Label lblSubtitle = new Label
            {
                Text = "Automatización Portable • " + APP_VERSION,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(166, 173, 200),
                Location = new Point(20, 36),
                AutoSize = true
            };

            _lblStatusBadge = new Label
            {
                Text = "LISTO",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(205, 214, 244),
                BackColor = Color.FromArgb(49, 50, 68),
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(130, 28),
                Location = new Point(245, 16)
            };

            _btnAbout = CreateActionButton("ℹ Acerca de", Color.FromArgb(49, 50, 68), Color.FromArgb(180, 190, 254), 385, 16, 105, 28);
            _btnAbout.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnAbout.Click += delegate { ShowAboutDialog(); };

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubtitle);
            pnlHeader.Controls.Add(_lblStatusBadge);
            pnlHeader.Controls.Add(_btnAbout);
            this.Controls.Add(pnlHeader);

            // 2. PANEL DE ESTADÍSTICAS
            Panel pnlStats = CreateCardPanel(20, 72, 465, 52);
            
            _lblEventCount = new Label
            {
                Text = "Acciones: 0",
                ForeColor = Color.FromArgb(180, 190, 254),
                Location = new Point(15, 16),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                AutoSize = true
            };

            _lblDuration = new Label
            {
                Text = "Duración: 00:00",
                ForeColor = Color.FromArgb(205, 214, 244),
                Location = new Point(165, 16),
                AutoSize = true
            };

            _lblProgress = new Label
            {
                Text = "Progreso: Inactivo",
                ForeColor = Color.FromArgb(166, 173, 200),
                Location = new Point(300, 16),
                AutoSize = true
            };

            pnlStats.Controls.Add(_lblEventCount);
            pnlStats.Controls.Add(_lblDuration);
            pnlStats.Controls.Add(_lblProgress);
            this.Controls.Add(pnlStats);

            // 3. PANEL DE BOTONES PRINCIPALES
            Panel pnlControls = CreateCardPanel(20, 134, 465, 66);

            _btnRecord = CreateActionButton("⏺ Grabar", Color.FromArgb(243, 139, 168), Color.Black, 15, 13, 100, 38);
            _btnRecord.Click += delegate { ToggleRecord(); };

            _btnPlay = CreateActionButton("▶ Reproducir", Color.FromArgb(166, 227, 161), Color.Black, 125, 13, 100, 38);
            _btnPlay.Click += delegate { StartPlayback(); };

            _btnPause = CreateActionButton("⏸ Pausar", Color.FromArgb(249, 226, 175), Color.Black, 235, 13, 100, 38);
            _btnPause.Click += delegate { TogglePause(); };

            _btnStop = CreateActionButton("⏹ Detener", Color.FromArgb(108, 112, 134), Color.White, 345, 13, 100, 38);
            _btnStop.Click += delegate { StopAll(); };

            pnlControls.Controls.Add(_btnRecord);
            pnlControls.Controls.Add(_btnPlay);
            pnlControls.Controls.Add(_btnPause);
            pnlControls.Controls.Add(_btnStop);
            this.Controls.Add(pnlControls);

            // 4. PANEL DE CONFIGURACIÓN Y VELOCIDAD
            Panel pnlSettings = CreateCardPanel(20, 210, 465, 96);

            Label lblSpeedTitle = new Label
            {
                Text = "Velocidad:",
                Location = new Point(15, 12),
                AutoSize = true,
                ForeColor = Color.FromArgb(166, 173, 200)
            };

            _cboSpeed = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(88, 9),
                Width = 145,
                BackColor = Color.FromArgb(49, 50, 68),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _cboSpeed.Items.AddRange(_speedLabels);
            _cboSpeed.SelectedIndex = 0;
            _cboSpeed.SelectedIndexChanged += delegate
            {
                if (_cboSpeed.SelectedIndex >= 0)
                {
                    _manager.SpeedMultiplier = _speeds[_cboSpeed.SelectedIndex];
                }
            };

            _chkLoop = new CheckBox
            {
                Text = "Repetir en Bucle (Loop)",
                Location = new Point(255, 11),
                AutoSize = true,
                ForeColor = Color.FromArgb(249, 226, 175)
            };
            _chkLoop.CheckedChanged += delegate { _manager.Loop = _chkLoop.Checked; };

            _chkMinimizeOnRun = new CheckBox
            {
                Text = "Minimizar al Grabar / Reproducir",
                Location = new Point(15, 40),
                AutoSize = true,
                ForeColor = Color.FromArgb(205, 214, 244),
                Checked = false
            };

            _chkStartWithWindows = new CheckBox
            {
                Text = "Iniciar con Windows",
                Location = new Point(255, 40),
                AutoSize = true,
                ForeColor = Color.FromArgb(205, 214, 244)
            };
            _chkStartWithWindows.CheckedChanged += OnStartupCheckedChanged;

            _chkMinimizeToTrayOnClose = new CheckBox
            {
                Text = "Minimizar en la bandeja del sistema al cerrar (X)",
                Location = new Point(15, 68),
                AutoSize = true,
                ForeColor = Color.FromArgb(180, 190, 254),
                Checked = true
            };

            pnlSettings.Controls.Add(lblSpeedTitle);
            pnlSettings.Controls.Add(_cboSpeed);
            pnlSettings.Controls.Add(_chkLoop);
            pnlSettings.Controls.Add(_chkMinimizeOnRun);
            pnlSettings.Controls.Add(_chkStartWithWindows);
            pnlSettings.Controls.Add(_chkMinimizeToTrayOnClose);
            this.Controls.Add(pnlSettings);

            // 5. PANEL DE ATAJOS GLOBALES (SIEMPRE VISIBLE)
            Panel pnlHotkeys = CreateCardPanel(20, 316, 465, 110);
            pnlHotkeys.BackColor = Color.FromArgb(30, 30, 46);

            Label lblHotkeysTitle = new Label
            {
                Text = "⌨ ATAJOS RÁPIDOS GLOBALES",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(203, 166, 247),
                Location = new Point(15, 9),
                AutoSize = true
            };

            Label hk1 = CreateHotkeyLabel("CTRL + F10", "Iniciar / Detener Grabación (o Detener Todo)", 15, 32);
            Label hk2 = CreateHotkeyLabel("CTRL + F11", "Reproducir / Pausar / Reanudar", 15, 57);
            Label hk3 = CreateHotkeyLabel("CTRL + F12", "Cambiar Velocidad (1x ➔ 1.5x ➔ 2x ➔ 4x)", 15, 82);

            pnlHotkeys.Controls.Add(lblHotkeysTitle);
            pnlHotkeys.Controls.Add(hk1);
            pnlHotkeys.Controls.Add(hk2);
            pnlHotkeys.Controls.Add(hk3);
            this.Controls.Add(pnlHotkeys);

            // 6. PANEL INFERIOR DE ARCHIVOS
            Panel pnlFiles = CreateCardPanel(20, 436, 465, 54);

            _btnOpen = CreateActionButton("📂 Abrir Macro", Color.FromArgb(69, 71, 90), Color.White, 15, 10, 130, 34);
            _btnOpen.Click += delegate { OpenMacroFile(); };

            _btnSave = CreateActionButton("💾 Guardar Macro", Color.FromArgb(69, 71, 90), Color.White, 160, 10, 130, 34);
            _btnSave.Click += delegate { SaveMacroFile(); };

            _btnClear = CreateActionButton("🗑 Limpiar", Color.FromArgb(69, 71, 90), Color.FromArgb(243, 139, 168), 305, 10, 140, 34);
            _btnClear.Click += delegate { ClearMacro(); };

            pnlFiles.Controls.Add(_btnOpen);
            pnlFiles.Controls.Add(_btnSave);
            pnlFiles.Controls.Add(_btnClear);
            this.Controls.Add(pnlFiles);
        }

        private void ShowAboutDialog()
        {
            string message = string.Format(
                "⚡ FrMacro {0}\n\n" +
                "Desarrollado por: {1}\n\n" +
                "Aplicación portable y ligera para grabación y reproducción\n" +
                "de macros de teclado y ratón en Windows.\n\n" +
                "Atajos Globales:\n" +
                "  • CTRL + F10 : Grabar / Detener\n" +
                "  • CTRL + F11 : Reproducir / Pausar / Reanudar\n" +
                "  • CTRL + F12 : Alternar Velocidades (1x, 1.5x, 2x, 4x)\n\n" +
                "Repositorio: https://github.com/russofranco86hot/FrMacro",
                APP_VERSION, APP_AUTHOR);

            MessageBox.Show(message, "Acerca de FrMacro", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private Panel CreateCardPanel(int x, int y, int w, int h)
        {
            return new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(30, 30, 46),
                BorderStyle = BorderStyle.None
            };
        }

        private Button CreateActionButton(string text, Color backColor, Color foreColor, int x, int y, int w, int h)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Label CreateHotkeyLabel(string key, string desc, int x, int y)
        {
            return new Label
            {
                Text = string.Format("{0,-12}  :  {1}", key, desc),
                Font = new Font("Consolas", 9.2f, FontStyle.Regular),
                ForeColor = Color.FromArgb(205, 214, 244),
                Location = new Point(x, y),
                AutoSize = true
            };
        }

        private void SetupEvents()
        {
            _manager.StateChanged += delegate
            {
                this.BeginInvoke(new Action(UpdateUI));
            };

            _manager.EventRecorded += delegate(int count, long ms)
            {
                this.BeginInvoke(new Action(delegate
                {
                    _lblEventCount.Text = "Acciones: " + count;
                    TimeSpan ts = TimeSpan.FromMilliseconds(ms);
                    _lblDuration.Text = string.Format("Duración: {0:D2}:{1:D2}", (int)ts.TotalMinutes, ts.Seconds);
                }));
            };

            _manager.PlaybackProgress += delegate(int current, int total, int loop)
            {
                this.BeginInvoke(new Action(delegate
                {
                    string loopInfo = _manager.Loop ? string.Format(" [Ciclo {0}]", loop) : "";
                    _lblProgress.Text = string.Format("Progreso: {0} / {1}{2}", current, total, loopInfo);
                }));
            };

            _manager.PlaybackFinished += delegate
            {
                this.BeginInvoke(new Action(delegate
                {
                    _lblProgress.Text = "Progreso: Inactivo";
                    if (_chkMinimizeOnRun.Checked && this.WindowState == FormWindowState.Minimized)
                    {
                        RestoreFromTray();
                    }
                    UpdateUI();
                }));
            };
        }

        private void RegisterGlobalHotkeys()
        {
            RegisterHotKey(this.Handle, HOTKEY_ID_RECORD, MOD_CONTROL, VK_F10);
            RegisterHotKey(this.Handle, HOTKEY_ID_PLAY, MOD_CONTROL, VK_F11);
            RegisterHotKey(this.Handle, HOTKEY_ID_SPEED, MOD_CONTROL, VK_F12);
        }

        private void UnregisterGlobalHotkeys()
        {
            UnregisterHotKey(this.Handle, HOTKEY_ID_RECORD);
            UnregisterHotKey(this.Handle, HOTKEY_ID_PLAY);
            UnregisterHotKey(this.Handle, HOTKEY_ID_SPEED);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_ID_RECORD)
                {
                    if (_manager.State == MacroState.Playing || _manager.State == MacroState.Paused)
                    {
                        StopAll();
                    }
                    else
                    {
                        ToggleRecord();
                    }
                }
                else if (id == HOTKEY_ID_PLAY)
                {
                    TogglePlayPause();
                }
                else if (id == HOTKEY_ID_SPEED)
                {
                    CycleSpeed();
                }
            }
        }

        private void ToggleRecord()
        {
            if (_manager.State == MacroState.Recording)
            {
                _manager.StopRecording();
                if (_chkMinimizeOnRun.Checked && this.WindowState == FormWindowState.Minimized)
                {
                    RestoreFromTray();
                }
            }
            else if (_manager.State == MacroState.Idle)
            {
                _lblProgress.Text = "Progreso: Grabando...";
                _manager.StartRecording();
                if (_chkMinimizeOnRun.Checked)
                {
                    this.WindowState = FormWindowState.Minimized;
                }
            }
        }

        private void StartPlayback()
        {
            if (_manager.CurrentMacro.Events.Count == 0)
            {
                MessageBox.Show("No hay ninguna macro grabada o cargada.", "FrMacro", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_manager.State == MacroState.Paused)
            {
                _manager.ResumePlayback();
            }
            else if (_manager.State == MacroState.Idle)
            {
                if (_chkMinimizeOnRun.Checked)
                {
                    this.WindowState = FormWindowState.Minimized;
                }
                _manager.StartPlayback();
            }
        }

        private void TogglePause()
        {
            if (_manager.State == MacroState.Playing)
            {
                _manager.PausePlayback();
            }
            else if (_manager.State == MacroState.Paused)
            {
                _manager.ResumePlayback();
            }
        }

        private void TogglePlayPause()
        {
            if (_manager.State == MacroState.Playing)
            {
                _manager.PausePlayback();
            }
            else if (_manager.State == MacroState.Paused)
            {
                _manager.ResumePlayback();
            }
            else if (_manager.State == MacroState.Idle)
            {
                StartPlayback();
            }
        }

        private void StopAll()
        {
            if (_manager.State == MacroState.Recording)
            {
                _manager.StopRecording();
                if (_chkMinimizeOnRun.Checked && this.WindowState == FormWindowState.Minimized)
                {
                    RestoreFromTray();
                }
            }
            else if (_manager.State == MacroState.Playing || _manager.State == MacroState.Paused)
            {
                _manager.StopPlayback();
                if (_chkMinimizeOnRun.Checked && this.WindowState == FormWindowState.Minimized)
                {
                    RestoreFromTray();
                }
            }
        }

        private void CycleSpeed()
        {
            int next = (_cboSpeed.SelectedIndex + 1) % _speeds.Length;
            _cboSpeed.SelectedIndex = next;
            _manager.SpeedMultiplier = _speeds[next];
            _lblStatusBadge.Text = "VELOCIDAD: " + _speeds[next] + "x";
        }

        private void OpenMacroFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Macro FrMacro (*.frmacro;*.json)|*.frmacro;*.json|Todos los archivos (*.*)|*.*";
                ofd.Title = "Abrir Macro";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _manager.LoadFromFile(ofd.FileName);
                    
                    _chkLoop.Checked = _manager.Loop;
                    for (int i = 0; i < _speeds.Length; i++)
                    {
                        if (Math.Abs(_speeds[i] - _manager.SpeedMultiplier) < 0.01)
                        {
                            _cboSpeed.SelectedIndex = i;
                            break;
                        }
                    }

                    _lblEventCount.Text = "Acciones: " + _manager.CurrentMacro.Events.Count;
                    TimeSpan ts = TimeSpan.FromMilliseconds(_manager.CurrentMacro.TotalDurationMs);
                    _lblDuration.Text = string.Format("Duración: {0:D2}:{1:D2}", (int)ts.TotalMinutes, ts.Seconds);
                    _lblProgress.Text = "Archivo cargado: " + Path.GetFileName(ofd.FileName);
                    UpdateUI();
                }
            }
        }

        private void SaveMacroFile()
        {
            if (_manager.CurrentMacro.Events.Count == 0)
            {
                MessageBox.Show("No hay eventos grabados para guardar.", "FrMacro", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Macro FrMacro (*.frmacro)|*.frmacro|Archivo JSON (*.json)|*.json";
                sfd.Title = "Guardar Macro";
                sfd.DefaultExt = "frmacro";
                sfd.FileName = "Macro_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    _manager.SaveToFile(sfd.FileName);
                    MessageBox.Show("Macro guardada exitosamente.", "FrMacro", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void ClearMacro()
        {
            if (_manager.State != MacroState.Idle) return;

            if (MessageBox.Show("¿Deseas limpiar la macro actual?", "FrMacro", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _manager.Clear();
                _lblEventCount.Text = "Acciones: 0";
                _lblDuration.Text = "Duración: 00:00";
                _lblProgress.Text = "Progreso: Limpio";
                UpdateUI();
            }
        }

        private void UpdateUI()
        {
            switch (_manager.State)
            {
                case MacroState.Idle:
                    _lblStatusBadge.Text = "LISTO";
                    _lblStatusBadge.BackColor = Color.FromArgb(49, 50, 68);
                    _lblStatusBadge.ForeColor = Color.FromArgb(205, 214, 244);

                    _btnRecord.Text = "⏺ Grabar";
                    _btnRecord.BackColor = Color.FromArgb(243, 139, 168);
                    _btnRecord.Enabled = true;

                    _btnPlay.Text = "▶ Reproducir";
                    _btnPlay.Enabled = _manager.CurrentMacro.Events.Count > 0;
                    _btnPlay.BackColor = _btnPlay.Enabled ? Color.FromArgb(166, 227, 161) : Color.FromArgb(69, 71, 90);

                    _btnPause.Text = "⏸ Pausar";
                    _btnPause.Enabled = false;
                    _btnPause.BackColor = Color.FromArgb(69, 71, 90);

                    _btnStop.Enabled = false;
                    _btnStop.BackColor = Color.FromArgb(69, 71, 90);

                    _btnOpen.Enabled = true;
                    _btnSave.Enabled = _manager.CurrentMacro.Events.Count > 0;
                    _btnClear.Enabled = _manager.CurrentMacro.Events.Count > 0;
                    break;

                case MacroState.Recording:
                    _lblStatusBadge.Text = "🔴 GRABANDO...";
                    _lblStatusBadge.BackColor = Color.FromArgb(235, 64, 52);
                    _lblStatusBadge.ForeColor = Color.White;

                    _btnRecord.Text = "⏹ Detener";
                    _btnRecord.BackColor = Color.FromArgb(235, 64, 52);
                    _btnRecord.Enabled = true;

                    _btnPlay.Enabled = false;
                    _btnPlay.BackColor = Color.FromArgb(69, 71, 90);

                    _btnPause.Enabled = false;
                    _btnPause.BackColor = Color.FromArgb(69, 71, 90);

                    _btnStop.Enabled = true;
                    _btnStop.BackColor = Color.FromArgb(243, 139, 168);

                    _btnOpen.Enabled = false;
                    _btnSave.Enabled = false;
                    _btnClear.Enabled = false;
                    break;

                case MacroState.Playing:
                    _lblStatusBadge.Text = "🟢 REPRODUCIENDO...";
                    _lblStatusBadge.BackColor = Color.FromArgb(166, 227, 161);
                    _lblStatusBadge.ForeColor = Color.Black;

                    _btnRecord.Enabled = false;
                    _btnRecord.BackColor = Color.FromArgb(69, 71, 90);

                    _btnPlay.Enabled = false;
                    _btnPlay.BackColor = Color.FromArgb(69, 71, 90);

                    _btnPause.Text = "⏸ Pausar";
                    _btnPause.Enabled = true;
                    _btnPause.BackColor = Color.FromArgb(249, 226, 175);

                    _btnStop.Enabled = true;
                    _btnStop.BackColor = Color.FromArgb(243, 139, 168);

                    _btnOpen.Enabled = false;
                    _btnSave.Enabled = false;
                    _btnClear.Enabled = false;
                    break;

                case MacroState.Paused:
                    _lblStatusBadge.Text = "⏸ PAUSADO";
                    _lblStatusBadge.BackColor = Color.FromArgb(249, 226, 175);
                    _lblStatusBadge.ForeColor = Color.Black;

                    _btnRecord.Enabled = false;
                    _btnRecord.BackColor = Color.FromArgb(69, 71, 90);

                    _btnPlay.Text = "▶ Reanudar";
                    _btnPlay.Enabled = true;
                    _btnPlay.BackColor = Color.FromArgb(166, 227, 161);

                    _btnPause.Text = "▶ Reanudar";
                    _btnPause.Enabled = true;
                    _btnPause.BackColor = Color.FromArgb(166, 227, 161);

                    _btnStop.Enabled = true;
                    _btnStop.BackColor = Color.FromArgb(243, 139, 168);

                    _btnOpen.Enabled = false;
                    _btnSave.Enabled = false;
                    _btnClear.Enabled = false;
                    break;
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
            this.Activate();
        }

        private void ExitApplication()
        {
            _isExiting = true;
            _trayIcon.Visible = false;
            UnregisterGlobalHotkeys();
            _manager.Dispose();
            Application.Exit();
        }

        private void CheckStartupState()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(REG_RUN_KEY, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(APP_NAME);
                        _chkStartWithWindows.Checked = (val != null);
                    }
                }
            }
            catch
            {
                _chkStartWithWindows.Enabled = false;
            }
        }

        private void OnStartupCheckedChanged(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(REG_RUN_KEY, true))
                {
                    if (key == null) return;

                    if (_chkStartWithWindows.Checked)
                    {
                        key.SetValue(APP_NAME, "\"" + Application.ExecutablePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(APP_NAME, false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo configurar el inicio con Windows: " + ex.Message, "FrMacro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_isExiting && _chkMinimizeToTrayOnClose.Checked && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                if (_trayIcon != null)
                {
                    _trayIcon.ShowBalloonTip(1200, "FrMacro", "FrMacro sigue activo en la bandeja del sistema.", ToolTipIcon.Info);
                }
                return;
            }

            UnregisterGlobalHotkeys();
            _manager.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
            }
            base.OnFormClosing(e);
        }
    }
}
