using System;
using System.Drawing;
using System.Windows.Forms;

namespace CameraControl
{
    internal sealed class RetakeCaptureDialog : Form
    {
        private readonly ListBox _captureList = new ListBox();

        internal int CaptureStepIndex { get; private set; }

        internal RetakeCaptureDialog(string[] completedCaptureLabels)
        {
            CaptureStepIndex = -1;
            Text = "Retake a Photo";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 320);
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 10F);

            Label instruction = new Label
            {
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(24, 10, 24, 6),
                Text = "Select a completed capture to replace. The new photo will use the same filename.",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(226, 232, 240)
            };

            _captureList.Dock = DockStyle.Fill;
            _captureList.BorderStyle = BorderStyle.FixedSingle;
            _captureList.BackColor = Color.FromArgb(30, 41, 59);
            _captureList.ForeColor = Color.White;
            _captureList.Font = new Font("Segoe UI", 10F);
            _captureList.IntegralHeight = false;
            _captureList.Margin = new Padding(24, 0, 24, 0);
            foreach (string label in completedCaptureLabels)
            {
                _captureList.Items.Add(label);
            }
            if (_captureList.Items.Count > 0)
            {
                _captureList.SelectedIndex = _captureList.Items.Count - 1;
            }
            _captureList.DoubleClick += RetakeSelectedCapture;

            Panel buttons = new Panel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(24, 12, 24, 12) };
            Button cancelButton = new Button
            {
                Text = "CANCEL",
                Dock = DockStyle.Right,
                Width = 120,
                DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(226, 232, 240)
            };
            Button retakeButton = new Button
            {
                Text = "RETAKE SELECTED",
                Dock = DockStyle.Right,
                Width = 170,
                Margin = new Padding(0, 0, 12, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White
            };
            retakeButton.FlatAppearance.BorderSize = 0;
            retakeButton.Click += RetakeSelectedCapture;
            buttons.Controls.Add(cancelButton);
            buttons.Controls.Add(retakeButton);

            Controls.Add(_captureList);
            Controls.Add(buttons);
            Controls.Add(instruction);
            AcceptButton = retakeButton;
            CancelButton = cancelButton;
        }

        private void RetakeSelectedCapture(object sender, EventArgs e)
        {
            if (_captureList.SelectedIndex < 0)
            {
                return;
            }

            CaptureStepIndex = _captureList.SelectedIndex;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
