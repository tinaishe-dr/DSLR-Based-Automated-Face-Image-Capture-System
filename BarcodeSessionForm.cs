using System;
using System.Drawing;
using System.Windows.Forms;

namespace CameraControl
{
    // Most USB barcode readers act like a keyboard. This screen keeps the
    // scanner workflow independent of the camera connection.
    public sealed class BarcodeSessionForm : Form
    {
        private readonly TextBox _barcodeTextBox = new TextBox();
        private readonly Label _statusLabel = new Label();
        private readonly Label _storageLocationLabel = new Label();
        private readonly Label _sessionFolderLabel = new Label();
        private readonly Button _startButton = new Button();
        private readonly Button _changeStorageButton = new Button();

        public string SessionBarcode { get; private set; }

        public BarcodeSessionForm()
        {
            Text = "Start Face Capture Session";
            MinimumSize = new Size(720, 440);
            Size = new Size(820, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

            BuildLayout();
            Shown += BarcodeSessionForm_Shown;
            Activated += BarcodeSessionForm_Activated;
        }

        private void BuildLayout()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 96,
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(30, 18, 30, 18)
            };
            Label title = new Label
            {
                AutoSize = true,
                Text = "BIOMETRIC FACE IMAGE CAPTURE",
                Font = new Font("Segoe UI Semibold", 21F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(28, 14)
            };
            Label subtitle = new Label
            {
                AutoSize = true,
                Text = "Session start",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(191, 219, 254),
                Location = new Point(31, 56)
            };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(54, 50, 54, 44)
            };
            Label heading = new Label
            {
                Dock = DockStyle.Top,
                Height = 44,
                Text = "SCAN BARCODE TO START SESSION",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
                ForeColor = Color.White
            };
            //Label instruction = new Label
            //{
            //    Dock = DockStyle.Top,
            //    Height = 38,
            //    Text = "Aim the connected barcode scanner at the subject barcode.",
            //    TextAlign = ContentAlignment.MiddleCenter,
            //    Font = new Font("Segoe UI", 10.5F),
            //    ForeColor = Color.FromArgb(203, 213, 225)
            //};
            _barcodeTextBox.Dock = DockStyle.Top;
            _barcodeTextBox.Height = 48;
            _barcodeTextBox.MaxLength = 128;
            _barcodeTextBox.Font = new Font("Segoe UI", 16F, FontStyle.Regular);
            _barcodeTextBox.TextAlign = HorizontalAlignment.Center;
            _barcodeTextBox.BackColor = Color.FromArgb(248, 250, 252);
            _barcodeTextBox.ForeColor = Color.FromArgb(15, 23, 42);
            _barcodeTextBox.BorderStyle = BorderStyle.FixedSingle;
            _barcodeTextBox.KeyDown += BarcodeTextBox_KeyDown;
            _barcodeTextBox.TextChanged += BarcodeTextBox_TextChanged;

            _startButton.Dock = DockStyle.Top;
            _startButton.Height = 46;
            _startButton.Margin = new Padding(0, 18, 0, 0);
            _startButton.Text = "START SESSION";
            _startButton.FlatStyle = FlatStyle.Flat;
            _startButton.FlatAppearance.BorderSize = 0;
            _startButton.BackColor = Color.FromArgb(37, 99, 235);
            _startButton.ForeColor = Color.White;
            _startButton.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            _startButton.Cursor = Cursors.Hand;
            _startButton.Click += StartButton_Click;

            _statusLabel.Dock = DockStyle.Top;
            _statusLabel.Height = 38;
            _statusLabel.Text = "Waiting for a barcode scan…";
            _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            _statusLabel.Font = new Font("Segoe UI", 10F);
            _statusLabel.ForeColor = Color.FromArgb(148, 163, 184);

            Panel storagePanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 86,
                BackColor = Color.FromArgb(30, 41, 59)
            };
            _storageLocationLabel.Left = 12;
            _storageLocationLabel.Top = 5;
            _storageLocationLabel.Height = 20;
            _storageLocationLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _storageLocationLabel.AutoEllipsis = true;
            _storageLocationLabel.TextAlign = ContentAlignment.MiddleCenter;
            _storageLocationLabel.Font = new Font("Segoe UI", 8.5F);
            _storageLocationLabel.ForeColor = Color.FromArgb(203, 213, 225);

            _sessionFolderLabel.Left = 12;
            _sessionFolderLabel.Top = 26;
            _sessionFolderLabel.Height = 20;
            _sessionFolderLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _sessionFolderLabel.AutoEllipsis = true;
            _sessionFolderLabel.TextAlign = ContentAlignment.MiddleCenter;
            _sessionFolderLabel.Font = new Font("Segoe UI", 8.5F);
            _sessionFolderLabel.ForeColor = Color.FromArgb(191, 219, 254);

            _changeStorageButton.Text = "CHANGE STORAGE FOLDER";
            _changeStorageButton.Width = 210;
            _changeStorageButton.Height = 30;
            _changeStorageButton.Top = 51;
            _changeStorageButton.FlatStyle = FlatStyle.Flat;
            _changeStorageButton.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            _changeStorageButton.BackColor = Color.FromArgb(15, 23, 42);
            _changeStorageButton.ForeColor = Color.FromArgb(219, 234, 254);
            _changeStorageButton.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            _changeStorageButton.Cursor = Cursors.Hand;
            _changeStorageButton.Click += ChangeStorageButton_Click;

            storagePanel.Resize += delegate
            {
                _storageLocationLabel.Width = storagePanel.ClientSize.Width - 24;
                _sessionFolderLabel.Width = storagePanel.ClientSize.Width - 24;
                _changeStorageButton.Left = (storagePanel.ClientSize.Width - _changeStorageButton.Width) / 2;
            };
            storagePanel.Controls.Add(_storageLocationLabel);
            storagePanel.Controls.Add(_sessionFolderLabel);
            storagePanel.Controls.Add(_changeStorageButton);
            UpdateStorageLabels();

            content.Controls.Add(storagePanel);
            content.Controls.Add(_statusLabel);
            content.Controls.Add(_startButton);
            content.Controls.Add(_barcodeTextBox);
            //content.Controls.Add(instruction);
            content.Controls.Add(heading);

            Controls.Add(content);
            Controls.Add(header);
            AcceptButton = _startButton;
        }

        private void BarcodeSessionForm_Shown(object sender, EventArgs e)
        {
            FocusBarcodeInput();
        }

        private void BarcodeSessionForm_Activated(object sender, EventArgs e)
        {
            FocusBarcodeInput();
        }

        private void BarcodeTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)
            {
                e.SuppressKeyPress = true;
                StartSession();
            }
        }

        private void BarcodeTextBox_TextChanged(object sender, EventArgs e)
        {
            UpdateStorageLabels();
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            StartSession();
        }

        private void ChangeStorageButton_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose where Face Capture should save session folders";
                dialog.SelectedPath = CaptureStorage.DownloadFolder;
                dialog.ShowNewFolderButton = true;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string configuredFolder;
                string errorMessage;
                if (!CaptureStorage.TrySetDownloadFolder(dialog.SelectedPath, out configuredFolder, out errorMessage))
                {
                    _statusLabel.Text = errorMessage;
                    _statusLabel.ForeColor = Color.FromArgb(248, 113, 113);
                    FocusBarcodeInput();
                    return;
                }

                UpdateStorageLabels();
                _statusLabel.Text = "Storage folder updated. Scan a barcode to start a session.";
                _statusLabel.ForeColor = Color.FromArgb(74, 222, 128);
                FocusBarcodeInput();
            }
        }

        private void StartSession()
        {
            string barcode = _barcodeTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(barcode))
            {
                _statusLabel.Text = "Scan barcode to start a capture session.";
                _statusLabel.ForeColor = Color.FromArgb(251, 191, 36);
                FocusBarcodeInput();
                return;
            }

            if (!ConfirmSubjectFolderOverride(barcode))
            {
                return;
            }

            SessionBarcode = barcode;
            _startButton.Enabled = false;
            _barcodeTextBox.Enabled = false;
            _statusLabel.Text = "Barcode scanned. Opening the camera session…";
            _statusLabel.ForeColor = Color.FromArgb(74, 222, 128);
            BeginInvoke(new MethodInvoker(Close));
        }

        private bool ConfirmSubjectFolderOverride(string barcode)
        {
            if (!CaptureStorage.SubjectFolderExists(barcode))
            {
                return true;
            }

            DialogResult choice = MessageBox.Show(
                this,
                "A folder already exists for subject ID \"" + barcode + "\".\n\n" +
                "Choose Yes to replace its existing JPG images, or No to continue scanning without changing that folder.",
                "Existing Subject Folder",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (choice != DialogResult.Yes)
            {
                _barcodeTextBox.Clear();
                _statusLabel.Text = "Existing folder was not changed. Scan another barcode to start a session.";
                _statusLabel.ForeColor = Color.FromArgb(251, 191, 36);
                FocusBarcodeInput();
                return false;
            }

            string subjectFolder;
            string errorMessage;
            if (CaptureStorage.TryOverrideSubjectFolder(barcode, out subjectFolder, out errorMessage))
            {
                return true;
            }

            _statusLabel.Text = errorMessage;
            _statusLabel.ForeColor = Color.FromArgb(248, 113, 113);
            FocusBarcodeInput();
            return false;
        }

        private void UpdateStorageLabels()
        {
            _storageLocationLabel.Text = "Storage location: " + CaptureStorage.DownloadFolder;

            string barcode = _barcodeTextBox.Text.Trim();
            _sessionFolderLabel.Text = string.IsNullOrWhiteSpace(barcode)
                ? "Session folder: scan a barcode to preview the subject folder"
                : "Session folder: " + CaptureStorage.GetSubjectFolder(barcode);
        }

        private void FocusBarcodeInput()
        {
            if (!_barcodeTextBox.Enabled)
            {
                return;
            }

            _barcodeTextBox.Focus();
            _barcodeTextBox.SelectAll();
        }
    }
}
