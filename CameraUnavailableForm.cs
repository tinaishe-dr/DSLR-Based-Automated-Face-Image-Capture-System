using System;
using System.Drawing;
using System.Windows.Forms;

namespace CameraControl
{
    public sealed class CameraUnavailableForm : Form
    {
        public bool RetryRequested { get; private set; }
        public bool ScanAnotherBarcodeRequested { get; private set; }

        public CameraUnavailableForm(string sessionBarcode, uint error)
        {
            Text = "Camera Not Connected";
            MinimumSize = new Size(720, 430);
            Size = new Size(820, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

            BuildLayout(sessionBarcode, error);
        }

        private void BuildLayout(string sessionBarcode, uint error)
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 96,
                BackColor = Color.FromArgb(30, 41, 59)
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
                Text = "Session: " + sessionBarcode,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(191, 219, 254),
                Location = new Point(31, 56)
            };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(60, 46, 60, 42)
            };
            Label heading = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Text = "CAMERA NOT CONNECTED",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(248, 113, 113)
            };
            Label message = new Label
            {
                Dock = DockStyle.Top,
                Height = 78,
                Text = "The barcode was accepted, but the Canon camera is not ready yet. Turn it on, connect it by USB, and close EOS Utility or any other camera program before trying again.",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(203, 213, 225)
            };
            Label errorLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Text = "Camera connection code: 0x" + error.ToString("X8"),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(148, 163, 184)
            };
            Button retryButton = new Button
            {
                Dock = DockStyle.Top,
                Height = 46,
                Text = "RETRY CAMERA CONNECTION",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            retryButton.FlatAppearance.BorderSize = 0;
            retryButton.Click += RetryButton_Click;

            Button scanAnotherBarcodeButton = new Button
            {
                Dock = DockStyle.Top,
                Height = 42,
                Text = "SCAN ANOTHER BARCODE",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(219, 234, 254),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            scanAnotherBarcodeButton.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            scanAnotherBarcodeButton.Click += ScanAnotherBarcodeButton_Click;

            content.Controls.Add(scanAnotherBarcodeButton);
            content.Controls.Add(retryButton);
            content.Controls.Add(errorLabel);
            content.Controls.Add(message);
            content.Controls.Add(heading);

            Controls.Add(content);
            Controls.Add(header);
        }

        private void RetryButton_Click(object sender, EventArgs e)
        {
            RetryRequested = true;
            Close();
        }

        private void ScanAnotherBarcodeButton_Click(object sender, EventArgs e)
        {
            ScanAnotherBarcodeRequested = true;
            Close();
        }
    }
}
