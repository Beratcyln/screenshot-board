using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace ScreenshotBoard.Installer
{
    internal sealed class SetupForm : Form
    {
        private readonly InstallPaths _paths;
        private readonly bool _uninstallMode;
        private readonly CheckBox _chkStartup;
        private readonly CheckBox _chkLaunchAfter;
        private readonly ProgressBar _progressBar;
        private readonly Label _statusLabel;
        private readonly Button _actionButton;
        private readonly Button _closeButton;
        private bool _busy;
        private bool _finished;

        public int ExitCode { get; private set; }

        public SetupForm(InstallPaths paths, bool uninstallMode)
        {
            _paths = paths;
            _uninstallMode = uninstallMode;
            ExitCode = 0;

            Text = uninstallMode ? Strings.UninstallTitle : Strings.SetupTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(248, 249, 251);

            const int clientWidth = 460;
            const int margin = 20;
            const int contentWidth = clientWidth - 2 * margin;
            const int closeButtonWidth = 82;
            const int actionButtonWidth = 104;
            const int closeButtonLeft = clientWidth - margin - closeButtonWidth;

            Icon appIcon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            if (appIcon != null)
            {
                Icon = appIcon;
            }

            var headerPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(clientWidth, 66),
                BackColor = Color.White
            };

            var iconBox = new PictureBox
            {
                Location = new Point(margin, 13),
                Size = new Size(40, 40),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = LoadLogo()
            };
            Disposed += delegate { iconBox.Image.Dispose(); };
            headerPanel.Controls.Add(iconBox);

            var titleLabel = new Label
            {
                Text = Strings.ProductName,
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(24, 24, 27),
                Location = new Point(72, 11),
                AutoSize = true
            };
            headerPanel.Controls.Add(titleLabel);

            var versionLabel = new Label
            {
                Text = "v" + InstallEngine.GetEmbeddedVersion(),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 113, 122),
                Location = new Point(74, 37),
                AutoSize = true
            };
            headerPanel.Controls.Add(versionLabel);

            var divider = new Panel
            {
                Location = new Point(0, 66),
                Size = new Size(clientWidth, 1),
                BackColor = Color.FromArgb(228, 228, 231)
            };

            var subtitleLabel = new Label
            {
                Text = uninstallMode ? Strings.UninstallSubtitle : Strings.SetupSubtitle,
                ForeColor = Color.FromArgb(63, 63, 70),
                Location = new Point(margin, 77),
                Size = new Size(contentWidth, 36)
            };

            var pathHeaderLabel = new Label
            {
                Text = Strings.InstallFolderLabel,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(82, 82, 91),
                Location = new Point(margin, 116),
                AutoSize = true
            };

            var pathBox = new TextBox
            {
                Text = _paths.InstallDir,
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(39, 39, 42),
                Location = new Point(margin, 135),
                Size = new Size(contentWidth, 24)
            };

            int yOffset = 166;

            if (!uninstallMode)
            {
                _chkStartup = new CheckBox
                {
                    Text = Strings.CheckStartup,
                    Checked = true,
                    Location = new Point(margin, yOffset),
                    Size = new Size(contentWidth, 22)
                };
                Controls.Add(_chkStartup);
                yOffset += 24;

                _chkLaunchAfter = new CheckBox
                {
                    Text = Strings.CheckLaunchAfter,
                    Checked = true,
                    Location = new Point(margin, yOffset),
                    Size = new Size(contentWidth, 22)
                };
                Controls.Add(_chkLaunchAfter);
                yOffset += 26;
            }
            else
            {
                yOffset += 4;
            }

            _progressBar = new ProgressBar
            {
                Location = new Point(margin, yOffset),
                Size = new Size(contentWidth, 10),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            bool alreadyInstalled = File.Exists(_paths.InstalledExePath);
            string initialStatus = uninstallMode
                ? Strings.StatusReadyUninstall
                : (alreadyInstalled ? Strings.StatusReadyUpdate : Strings.StatusReadyInstall);

            _statusLabel = new Label
            {
                Text = initialStatus,
                ForeColor = Color.FromArgb(82, 82, 91),
                Location = new Point(margin, yOffset + 15),
                Size = new Size(contentWidth, 22),
                AutoEllipsis = true
            };

            _actionButton = new Button
            {
                Text = uninstallMode
                    ? Strings.UninstallButton
                    : (alreadyInstalled ? Strings.ReinstallButton : Strings.InstallButton),
                Location = new Point(closeButtonLeft - 10 - actionButtonWidth, yOffset + 41),
                Size = new Size(actionButtonWidth, 30),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _actionButton.FlatAppearance.BorderSize = 0;
            _actionButton.Click += OnActionClick;

            _closeButton = new Button
            {
                Text = Strings.CancelButton,
                Location = new Point(closeButtonLeft, yOffset + 41),
                Size = new Size(closeButtonWidth, 30),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(39, 39, 42),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _closeButton.FlatAppearance.BorderColor = Color.FromArgb(212, 212, 216);
            _closeButton.Click += delegate { Close(); };

            Controls.Add(headerPanel);
            Controls.Add(divider);
            Controls.Add(subtitleLabel);
            Controls.Add(pathHeaderLabel);
            Controls.Add(pathBox);
            Controls.Add(_progressBar);
            Controls.Add(_statusLabel);
            Controls.Add(_actionButton);
            Controls.Add(_closeButton);
            ClientSize = new Size(clientWidth, yOffset + 86);

            AcceptButton = _actionButton;
            CancelButton = _closeButton;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        private void OnActionClick(object sender, EventArgs e)
        {
            if (_busy || _finished)
            {
                Close();
                return;
            }

            if (_uninstallMode)
            {
                DialogResult confirm = MessageBox.Show(
                    this,
                    Strings.ConfirmUninstallBody,
                    Strings.UninstallTitle,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes)
                {
                    return;
                }
            }

            _busy = true;
            _actionButton.Enabled = false;
            _closeButton.Enabled = false;
            if (_chkStartup != null) _chkStartup.Enabled = false;
            if (_chkLaunchAfter != null) _chkLaunchAfter.Enabled = false;

            bool enableStartup = _chkStartup == null || _chkStartup.Checked;
            bool launchAfter = _chkLaunchAfter != null && _chkLaunchAfter.Checked;

            ThreadPool.QueueUserWorkItem(delegate
            {
                OperationResult result;
                if (_uninstallMode)
                {
                    result = InstallEngine.Uninstall(
                        _paths,
                        false,
                        UpdateProgressSafe,
                        AskUserToExitTraySafe);
                }
                else
                {
                    result = InstallEngine.Install(
                        _paths,
                        enableStartup,
                        false,
                        UpdateProgressSafe,
                        AskUserToExitTraySafe);
                }

                BeginInvoke((MethodInvoker)delegate
                {
                    _busy = false;
                    _closeButton.Enabled = true;

                    if (result.Status == OperationStatus.Success)
                    {
                        _finished = true;
                        ExitCode = 0;
                        _progressBar.Value = 100;
                        _statusLabel.Text = result.Message;
                        _closeButton.Text = Strings.CloseButton;
                        _actionButton.Visible = false;
                        AcceptButton = _closeButton;

                        if (!_uninstallMode && launchAfter && File.Exists(_paths.InstalledExePath))
                        {
                            try
                            {
                                var psi = new ProcessStartInfo(_paths.InstalledExePath)
                                {
                                    Arguments = "--tray",
                                    WorkingDirectory = _paths.InstallDir,
                                    UseShellExecute = true
                                };
                                Process.Start(psi);
                            }
                            catch
                            {
                            }
                        }

                        if (!_uninstallMode)
                            CloseAfterInstall();
                    }
                    else
                    {
                        ExitCode = (int)result.Status;
                        _actionButton.Enabled = true;
                        if (_chkStartup != null) _chkStartup.Enabled = true;
                        if (_chkLaunchAfter != null) _chkLaunchAfter.Enabled = true;
                        _statusLabel.Text = result.Message;

                        if (result.Status == OperationStatus.Error)
                        {
                            MessageBox.Show(this, result.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                });
            });
        }

        private void UpdateProgressSafe(int pct, string text)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { UpdateProgressSafe(pct, text); });
                return;
            }
            _progressBar.Value = Math.Max(0, Math.Min(100, pct));
            _statusLabel.Text = text ?? string.Empty;
        }

        private bool AskUserToExitTraySafe()
        {
            if (IsDisposed) return false;
            bool retry = false;
            Invoke((MethodInvoker)delegate
            {
                DialogResult dr = MessageBox.Show(
                    this,
                    Strings.PromptAppRunningBody,
                    Strings.PromptAppRunningTitle,
                    MessageBoxButtons.RetryCancel,
                    MessageBoxIcon.Warning);
                retry = (dr == DialogResult.Retry);
            });
            return retry;
        }

        private void CloseAfterInstall()
        {
            var timer = new System.Windows.Forms.Timer { Interval = 650 };
            FormClosed += delegate { timer.Dispose(); };
            timer.Tick += delegate
            {
                timer.Stop();
                Close();
            };
            timer.Start();
        }

        private static Image LoadLogo()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("ScreenshotBoard.Logo"))
                {
                    if (s != null)
                    {
                        using (Image loaded = Image.FromStream(s))
                            return new Bitmap(loaded);
                    }
                }
            }
            catch
            {
            }

            return SystemIcons.Application.ToBitmap();
        }
    }
}
