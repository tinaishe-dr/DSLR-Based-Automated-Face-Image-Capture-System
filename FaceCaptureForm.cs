using System;
using System.Drawing;
using System.Windows.Forms;

namespace CameraControl
{
    public sealed class FaceCaptureForm : Form, IObserver
    {
        private readonly CameraController _controller;
        private ActionSource _actionSource = new ActionSource();
        private readonly EvfPictureBox _liveView = new EvfPictureBox();
        private readonly Label _statusLabel = new Label();
        private readonly Label _cameraLabel = new Label();

        public FaceCaptureForm(ref CameraController controller)
        {
            _controller = controller;
            Text = "Face Capture";
            MinimumSize = new Size(900, 620);
            Size = new Size(1120, 760);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

            BuildLayout();
            WireCamera();
            Shown += FaceCaptureForm_Shown;
            FormClosing += FaceCaptureForm_FormClosing;
        }

        private void BuildLayout()
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Color.FromArgb(30, 41, 59), Padding = new Padding(28, 16, 28, 16) };
            Label title = new Label
            {
                AutoSize = true,
                Text = "BIOMETRIC FACE IMAGE CAPTURE",
                Font = new Font("Segoe UI Semibold", 21F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(26, 15)
            };
            Label subtitle = new Label
            {
                AutoSize = true,
                Text = "Camera Live-View Foundation • Canon EOS 70D",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(191, 219, 254),
                Location = new Point(29, 54)
            };
            _cameraLabel.Text = "● CAMERA CONNECTED";
            _cameraLabel.AutoSize = true;
            _cameraLabel.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            _cameraLabel.ForeColor = Color.FromArgb(74, 222, 128);
            _cameraLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _cameraLabel.Location = new Point(1120, 34);
            header.Resize += delegate { _cameraLabel.Left = header.ClientSize.Width - _cameraLabel.Width - 28; };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(_cameraLabel);

            Panel preview = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(2, 6, 23), Padding = new Padding(24) };
            Label previewCaption = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "LIVE CAMERA PREVIEW",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 163, 184)
            };
            Panel previewFrame = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black, Padding = new Padding(2) };
            _liveView.Dock = DockStyle.Fill;
            _liveView.SizeMode = PictureBoxSizeMode.Zoom;
            _liveView.BackColor = Color.Black;
            _liveView.BorderStyle = BorderStyle.FixedSingle;
            previewFrame.Controls.Add(_liveView);
            preview.Controls.Add(previewFrame);
            preview.Controls.Add(previewCaption);

            _statusLabel.Dock = DockStyle.Bottom;
            _statusLabel.Height = 56;
            _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            _statusLabel.Font = new Font("Segoe UI", 10F);
            _statusLabel.ForeColor = Color.FromArgb(203, 213, 225);
            _statusLabel.BackColor = Color.FromArgb(30, 41, 59);
            _statusLabel.Text = "Preparing the camera live preview…";

            Controls.Add(preview);
            Controls.Add(_statusLabel);
            Controls.Add(header);
        }

        private void WireCamera()
        {
            ActionListener listener = _controller;
            _actionSource.AddActionListener(ref listener);

            _liveView.SetActionSource(ref _actionSource);
            IObserver liveViewObserver = _liveView;
            _controller.GetModel().Add(ref liveViewObserver);
        }

        private void FaceCaptureForm_Shown(object sender, EventArgs e)
        {
            _statusLabel.Text = "Camera connected. Starting live view…";
            if (!_controller.GetModel().isTypeDS)
            {
                _actionSource.FireEvent(ActionEvent.Command.REMOTESHOOTING_START, IntPtr.Zero);
            }
            _actionSource.FireEvent(ActionEvent.Command.START_EVF, IntPtr.Zero);
        }

        public void Update(Observable from, CameraEvent e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }
            if (InvokeRequired)
            {
                BeginInvoke(new Action<Observable, CameraEvent>(Update), from, e);
                return;
            }

            switch (e.GetEventType())
            {
                case CameraEvent.Type.DEVICE_BUSY:
                    SetStatus("The camera is busy. Please wait…", Color.FromArgb(251, 191, 36));
                    break;

                case CameraEvent.Type.ERROR:
                    SetStatus("Camera error 0x" + e.GetArg().ToInt64().ToString("X") + ". Check the camera, then try again.", Color.FromArgb(248, 113, 113));
                    break;

                case CameraEvent.Type.SHUT_DOWN:
                    _cameraLabel.Text = "● CAMERA DISCONNECTED";
                    _cameraLabel.ForeColor = Color.FromArgb(248, 113, 113);
                    SetStatus("Camera disconnected. Reconnect it and restart Face Capture.", Color.FromArgb(248, 113, 113));
                    break;
            }
        }

        private void FaceCaptureForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _actionSource.FireEvent(ActionEvent.Command.END_EVF, IntPtr.Zero);
            if (!_controller.GetModel().isTypeDS)
            {
                _actionSource.FireEvent(ActionEvent.Command.REMOTESHOOTING_STOP, IntPtr.Zero);
            }
            _actionSource.FireEvent(ActionEvent.Command.PRESS_OFF, IntPtr.Zero);
            _actionSource.FireEvent(ActionEvent.Command.CLOSING, IntPtr.Zero);

            IObserver observer = _liveView;
            _controller.GetModel().Remove(ref observer);
            ActionListener listener = _controller;
            _actionSource.RemoveActionListener(ref listener);
        }

        private void SetStatus(string text, Color color)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = color;
        }
    }
}
