using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CameraControl
{
    public sealed class FaceCaptureForm : Form, IObserver
    {
        private static readonly string[] CaptureSteps =
        {
            "FRONTAL VIEW",
            "LEFT PROFILE",
            "RIGHT PROFILE",
            "FRONTAL VIEW",
            "LEFT PROFILE",
            "RIGHT PROFILE"
        };

        private static readonly string[] CaptureInstructions =
        {
            "Face the camera directly and keep your head level.",
            "Turn your head to the right so the camera sees the left side of your face.",
            "Turn your head to the left so the camera sees the right side of your face.",
            "Face the camera directly and keep your head level.",
            "Turn your head to the right so the camera sees the left side of your face.",
            "Turn your head to the left so the camera sees the right side of your face."
        };

        private static readonly string[] CaptureViewCounts =
        {
            "1 OF 2",
            "1 OF 2",
            "1 OF 2",
            "2 OF 2",
            "2 OF 2",
            "2 OF 2"
        };

        private static readonly string[] CaptureFileViews =
        {
            "Front",
            "Left",
            "Right",
            "Front",
            "Left",
            "Right"
        };

        private static readonly int[] CaptureFileOccurrences =
        {
            1,
            1,
            1,
            2,
            2,
            2
        };

        private readonly CameraController _controller;
        private readonly string _sessionBarcode;
        private readonly string _cameraName;
        private ActionSource _actionSource = new ActionSource();
        private readonly SafeEvfPictureBox _liveView = new SafeEvfPictureBox();
        private readonly Label _statusLabel = new Label();
        private readonly Label _cameraLabel = new Label();
        private readonly Label _guideLabel = new Label();
        private readonly Label _guideInstructionLabel = new Label();
        private readonly Label _downloadFolderLabel = new Label();
        private readonly Button _captureButton = new Button();
        private readonly Button _cancelSessionButton = new Button();
        private readonly Button _changeStorageButton = new Button();
        private readonly Button _retakePhotoButton = new Button();
        private readonly Button _reconnectCameraButton = new Button();
        private readonly Timer _captureTimeoutTimer = new Timer { Interval = 10000 };
        private readonly Timer _connectionCheckTimer = new Timer { Interval = 2000 };
        private readonly CaptureVoicePrompts _voicePrompts = new CaptureVoicePrompts();
        private OfiqQualityDialog _qualityReviewDialog;
        private bool _captureInProgress;
        private bool _cameraDisconnected;
        private bool _controllerStoppedForDisconnect;
        private int _captureStepIndex;
        private int _retakeStepIndex = -1;

        public bool ScanAnotherBarcodeRequested { get; private set; }
        public bool ReconnectCameraRequested { get; private set; }
        public int CompletedCaptureCount { get { return _captureStepIndex; } }

        public FaceCaptureForm(ref CameraController controller, string sessionBarcode, int completedCaptureCount, string cameraName)
        {
            _controller = controller;
            _sessionBarcode = sessionBarcode;
            _cameraName = string.IsNullOrWhiteSpace(cameraName) ? "Canon camera" : cameraName;
            _captureStepIndex = Math.Max(0, Math.Min(completedCaptureCount, CaptureSteps.Length));
            Text = "Face Capture";
            MinimumSize = new Size(900, 620);
            Size = new Size(1120, 760);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

            BuildLayout();
            WireCamera();
            _captureTimeoutTimer.Tick += CaptureTimeoutTimer_Tick;
            _connectionCheckTimer.Tick += ConnectionCheckTimer_Tick;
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
                Text = "Session: " + _sessionBarcode + " • " + _cameraName,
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

            Panel guidePanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(28, 4, 28, 4)
            };
            _guideLabel.Dock = DockStyle.Top;
            _guideLabel.Height = 31;
            _guideLabel.TextAlign = ContentAlignment.MiddleCenter;
            _guideLabel.Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold);
            _guideLabel.ForeColor = Color.FromArgb(191, 219, 254);
            _guideInstructionLabel.Dock = DockStyle.Fill;
            _guideInstructionLabel.TextAlign = ContentAlignment.MiddleCenter;
            _guideInstructionLabel.Font = new Font("Segoe UI", 9.5F);
            _guideInstructionLabel.ForeColor = Color.FromArgb(203, 213, 225);
            guidePanel.Controls.Add(_guideInstructionLabel);
            guidePanel.Controls.Add(_guideLabel);
            UpdateCaptureGuide();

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

            Panel capturePanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 92,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(28, 12, 28, 12)
            };
            _captureButton.Text = "TAKE PHOTO";
            _captureButton.Enabled = false;
            _captureButton.Width = 180;
            _captureButton.Height = 46;
            _captureButton.Left = 28;
            _captureButton.Top = 18;
            _captureButton.FlatStyle = FlatStyle.Flat;
            _captureButton.FlatAppearance.BorderSize = 0;
            _captureButton.BackColor = Color.FromArgb(37, 99, 235);
            _captureButton.ForeColor = Color.White;
            _captureButton.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            _captureButton.Cursor = Cursors.Hand;
            _captureButton.Click += CaptureButton_Click;

            _cancelSessionButton.Text = "END SESSION";
            _cancelSessionButton.Width = 180;
            _cancelSessionButton.Height = 46;
            _cancelSessionButton.Left = 232;
            _cancelSessionButton.Top = 18;
            _cancelSessionButton.FlatStyle = FlatStyle.Flat;
            _cancelSessionButton.FlatAppearance.BorderColor = Color.FromArgb(248, 113, 113);
            _cancelSessionButton.BackColor = Color.FromArgb(30, 41, 59);
            _cancelSessionButton.ForeColor = Color.FromArgb(254, 202, 202);
            _cancelSessionButton.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            _cancelSessionButton.Cursor = Cursors.Hand;
            _cancelSessionButton.Click += CancelSessionButton_Click;

            _downloadFolderLabel.AutoEllipsis = true;
            _downloadFolderLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _downloadFolderLabel.Left = 436;
            _downloadFolderLabel.Top = 7;
            _downloadFolderLabel.Height = 24;
            _downloadFolderLabel.TextAlign = ContentAlignment.MiddleLeft;
            _downloadFolderLabel.ForeColor = Color.FromArgb(203, 213, 225);
            _downloadFolderLabel.Font = new Font("Segoe UI", 8.75F);
            UpdateDownloadFolderLabel();

            _changeStorageButton.Text = "CHANGE FOLDER";
            _changeStorageButton.Width = 210;
            _changeStorageButton.Height = 32;
            _changeStorageButton.Left = 436;
            _changeStorageButton.Top = 42;
            _changeStorageButton.FlatStyle = FlatStyle.Flat;
            _changeStorageButton.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            _changeStorageButton.BackColor = Color.FromArgb(30, 41, 59);
            _changeStorageButton.ForeColor = Color.FromArgb(219, 234, 254);
            _changeStorageButton.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            _changeStorageButton.Cursor = Cursors.Default;
            _changeStorageButton.Enabled = false;

            _retakePhotoButton.Text = "RETAKE A PHOTO";
            _retakePhotoButton.Width = 180;
            _retakePhotoButton.Height = 32;
            _retakePhotoButton.Left = 660;
            _retakePhotoButton.Top = 42;
            _retakePhotoButton.FlatStyle = FlatStyle.Flat;
            _retakePhotoButton.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            _retakePhotoButton.BackColor = Color.FromArgb(30, 41, 59);
            _retakePhotoButton.ForeColor = Color.FromArgb(219, 234, 254);
            _retakePhotoButton.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            _retakePhotoButton.Cursor = Cursors.Hand;
            _retakePhotoButton.Enabled = false;
            _retakePhotoButton.Click += RetakePhotoButton_Click;

            _reconnectCameraButton.Text = "RECONNECT CAMERA";
            _reconnectCameraButton.Width = 210;
            _reconnectCameraButton.Height = 32;
            _reconnectCameraButton.Left = 436;
            _reconnectCameraButton.Top = 42;
            _reconnectCameraButton.FlatStyle = FlatStyle.Flat;
            _reconnectCameraButton.FlatAppearance.BorderSize = 0;
            _reconnectCameraButton.BackColor = Color.FromArgb(37, 99, 235);
            _reconnectCameraButton.ForeColor = Color.White;
            _reconnectCameraButton.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            _reconnectCameraButton.Cursor = Cursors.Hand;
            _reconnectCameraButton.Visible = false;
            _reconnectCameraButton.Click += ReconnectCameraButton_Click;

            capturePanel.Resize += delegate { _downloadFolderLabel.Width = capturePanel.ClientSize.Width - _downloadFolderLabel.Left - 28; };
            capturePanel.Controls.Add(_captureButton);
            capturePanel.Controls.Add(_cancelSessionButton);
            capturePanel.Controls.Add(_downloadFolderLabel);
            capturePanel.Controls.Add(_changeStorageButton);
            capturePanel.Controls.Add(_retakePhotoButton);
            capturePanel.Controls.Add(_reconnectCameraButton);

            _statusLabel.Dock = DockStyle.Bottom;
            _statusLabel.Height = 56;
            _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            _statusLabel.Font = new Font("Segoe UI", 10F);
            _statusLabel.ForeColor = Color.FromArgb(203, 213, 225);
            _statusLabel.BackColor = Color.FromArgb(30, 41, 59);
            _statusLabel.Text = "Preparing the camera live preview…";

            Controls.Add(preview);
            Controls.Add(capturePanel);
            Controls.Add(_statusLabel);
            Controls.Add(guidePanel);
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
            string subjectFolder;
            string errorMessage;
            bool subjectFolderReady = CaptureStorage.TryEnsureSubjectFolder(_sessionBarcode, out subjectFolder, out errorMessage);
            UpdateDownloadFolderLabel();

            if (!_controller.GetModel().isTypeDS)
            {
                _actionSource.FireEvent(ActionEvent.Command.REMOTESHOOTING_START, IntPtr.Zero);
            }
            _actionSource.FireEvent(ActionEvent.Command.START_EVF, IntPtr.Zero);
            _connectionCheckTimer.Start();

            if (!subjectFolderReady)
            {
                _captureButton.Enabled = false;
                _retakePhotoButton.Enabled = false;
                SetStatus(errorMessage, Color.FromArgb(248, 113, 113));
                return;
            }

            _captureButton.Enabled = CanCaptureCurrentStep;
            _retakePhotoButton.Enabled = CanRetakePhoto;
            if (IsCaptureGuideComplete)
            {
                SetStatus("All six required captures are complete. Select Retake Photo to replace an image.", Color.FromArgb(74, 222, 128));
                return;
            }

            SetStatus("Session " + _sessionBarcode + " is ready. Follow the on-screen guide for capture " + (_captureStepIndex + 1) + " of 6.", Color.FromArgb(203, 213, 225));
            SpeakCurrentCaptureGuide();
        }

        private void CaptureButton_Click(object sender, EventArgs e)
        {
            if (_captureInProgress || !CanCaptureCurrentStep)
            {
                return;
            }

            int captureStep = CurrentCaptureStepIndex;
            string fileName;
            try
            {
                fileName = CaptureStorage.PrepareDestinationFileName(
                    _sessionBarcode,
                    CaptureFileViews[captureStep],
                    CaptureFileOccurrences[captureStep],
                    HasRetakeSelection);
            }
            catch (Exception)
            {
                CaptureStorage.ClearPendingDestinationFileName();
                SetStatus("Face Capture cannot create a folder for this subject. Choose another writable storage location and try again.", Color.FromArgb(248, 113, 113));
                return;
            }

            _captureInProgress = true;
            _captureButton.Enabled = false;
            _changeStorageButton.Enabled = false;
            _retakePhotoButton.Enabled = false;
            _captureTimeoutTimer.Start();
            SetStatus("Capturing " + fileName + "…", Color.FromArgb(191, 219, 254));
            _actionSource.FireEvent(ActionEvent.Command.TAKE_PICTURE, IntPtr.Zero);
        }

        private void CancelSessionButton_Click(object sender, EventArgs e)
        {
            _captureTimeoutTimer.Stop();
            _voicePrompts.Stop();
            CaptureTransferGate.CancelPendingCapture();
            CaptureStorage.ClearPendingDestinationFileName();
            _captureButton.Enabled = false;
            _changeStorageButton.Enabled = false;
            _retakePhotoButton.Enabled = false;
            _cancelSessionButton.Enabled = false;
            ScanAnotherBarcodeRequested = true;
            SetStatus("Cancelling session and returning to barcode scan…", Color.FromArgb(191, 219, 254));
            Close();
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
                    if (_captureInProgress && _qualityReviewDialog == null)
                    {
                        FinishCapture("The camera is busy. Please try the capture again.", Color.FromArgb(251, 191, 36));
                    }
                    break;

                case CameraEvent.Type.ERROR:
                    uint error = unchecked((uint)e.GetArg().ToInt64());
                    if (IsCameraConnectionError(error))
                    {
                        MarkCameraDisconnected(false);
                    }
                    else if (_captureInProgress && _qualityReviewDialog == null)
                    {
                        CaptureTransferGate.CancelPendingCapture();
                        FinishCapture("The photo could not be downloaded to this PC. Check the camera connection and storage folder, then retry.", Color.FromArgb(248, 113, 113));
                    }
                    break;

                case CameraEvent.Type.DOWNLOAD_START:
                    _captureTimeoutTimer.Stop();
                    SetStatus("Downloading photo to this PC…", Color.FromArgb(191, 219, 254));
                    break;

                case CameraEvent.Type.PROGRESS:
                    _captureTimeoutTimer.Stop();
                    SetStatus("Downloading photo: " + e.GetArg().ToInt64() + "%", Color.FromArgb(191, 219, 254));
                    break;

                case CameraEvent.Type.DOWNLOAD_COMPLETE:
                    BeginQualityReview();
                    break;

                case CameraEvent.Type.SHUT_DOWN:
                    MarkCameraDisconnected(true);
                    break;
            }
        }

        private void FaceCaptureForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _captureTimeoutTimer.Stop();
            _connectionCheckTimer.Stop();
            _voicePrompts.Dispose();
            CaptureTransferGate.CancelPendingCapture();
            CaptureStorage.ClearPendingDestinationFileName();
            if (!_controllerStoppedForDisconnect)
            {
                _actionSource.FireEvent(ActionEvent.Command.END_EVF, IntPtr.Zero);
                if (!_controller.GetModel().isTypeDS)
                {
                    _actionSource.FireEvent(ActionEvent.Command.REMOTESHOOTING_STOP, IntPtr.Zero);
                }
                _actionSource.FireEvent(ActionEvent.Command.PRESS_OFF, IntPtr.Zero);

                // A cancellation returns to barcode scanning while keeping the
                // established camera session available for the next subject. The
                // Canon sample's CLOSING command waits for its worker thread and
                // can block the user interface during active live view.
                if (!ScanAnotherBarcodeRequested)
                {
                    _actionSource.FireEvent(ActionEvent.Command.CLOSING, IntPtr.Zero);
                }
            }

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

        private void FinishCapture(string text, Color color)
        {
            _captureTimeoutTimer.Stop();
            _captureInProgress = false;
            CaptureStorage.ClearPendingDestinationFileName();
            _captureButton.Enabled = CanCaptureCurrentStep;
            _changeStorageButton.Enabled = false;
            _retakePhotoButton.Enabled = CanRetakePhoto;
            SetStatus(text, color);
        }

        private void BeginQualityReview()
        {
            if (!_captureInProgress)
            {
                return;
            }

            _captureTimeoutTimer.Stop();
            string downloadedImagePath = CaptureStorage.LastDownloadedPath;
            if (string.IsNullOrWhiteSpace(downloadedImagePath))
            {
                FinishCapture("The photo was downloaded, but its temporary review file could not be found. Please retake it.", Color.FromArgb(248, 113, 113));
                return;
            }

            SetStatus("Checking image quality before saving…", Color.FromArgb(191, 219, 254));

            int captureStep = CurrentCaptureStepIndex;
            bool includeEyeOpenness = string.Equals(
                CaptureFileViews[captureStep],
                "Front",
                StringComparison.OrdinalIgnoreCase);

            Task.Run(() => OfiqQualityService.Assess(downloadedImagePath, includeEyeOpenness)).ContinueWith(qualityTask =>
            {
                OfiqQualityResult qualityResult;
                if (qualityTask.IsFaulted || qualityTask.IsCanceled)
                {
                    qualityResult = new OfiqQualityResult(
                        false,
                        "OFIQ could not finish checking this image.",
                        -1,
                        -1,
                        null);
                }
                else
                {
                    qualityResult = qualityTask.Result;
                }

                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }

                try
                {
                    BeginInvoke(new Action(() => ShowQualityReview(qualityResult, downloadedImagePath)));
                }
                catch (InvalidOperationException)
                {
                    // The operator closed the session while OFIQ was checking.
                }
            });
        }

        private void ShowQualityReview(OfiqQualityResult qualityResult, string downloadedImagePath)
        {
            if (IsDisposed || _cameraDisconnected || !_captureInProgress)
            {
                return;
            }

            DialogResult selection;
            using (OfiqQualityDialog dialog = new OfiqQualityDialog(qualityResult, downloadedImagePath))
            {
                _qualityReviewDialog = dialog;
                try
                {
                    selection = dialog.ShowDialog(this);
                }
                finally
                {
                    if (ReferenceEquals(_qualityReviewDialog, dialog))
                    {
                        _qualityReviewDialog = null;
                    }
                }
            }

            if (IsDisposed || _cameraDisconnected || !_captureInProgress)
            {
                return;
            }

            if (selection == DialogResult.OK)
            {
                try
                {
                    CaptureStorage.FinalizePendingCapture();
                    CompleteCurrentCapture();
                }
                catch (Exception)
                {
                    CaptureStorage.DiscardPendingCapture();
                    FinishCapture("The reviewed photo could not be saved to the subject folder. Check the storage location and retake it.", Color.FromArgb(248, 113, 113));
                }

                return;
            }

            CaptureStorage.DiscardPendingCapture();
            FinishCapture("Photo was not saved. Reposition the subject and take the photo again.", Color.FromArgb(251, 191, 36));
        }

        private void CaptureTimeoutTimer_Tick(object sender, EventArgs e)
        {
            if (!CaptureTransferGate.CancelPendingCapture())
            {
                return;
            }

            _captureTimeoutTimer.Stop();
            _captureInProgress = false;
            CaptureStorage.ClearPendingDestinationFileName();
            _captureButton.Enabled = CanCaptureCurrentStep;
            _changeStorageButton.Enabled = false;
            _retakePhotoButton.Enabled = CanRetakePhoto;
            SetStatus(
                "The camera captured an image but did not send a file to this PC. The photo may be on the SD card; try again after checking the connection.",
                Color.FromArgb(248, 113, 113));
        }

        private void ConnectionCheckTimer_Tick(object sender, EventArgs e)
        {
            // The camera transfer itself must not be interrupted. Once the
            // quality-review window is open, keep polling so a powered-off or
            // unplugged camera immediately returns the operator to reconnect.
            if (_cameraDisconnected || (_captureInProgress && _qualityReviewDialog == null))
            {
                return;
            }

            // Live preview may pause after a capture. A small property read
            // keeps checking the actual USB camera connection in that state.
            _actionSource.FireEvent(
                ActionEvent.Command.GET_PROPERTY,
                (IntPtr)EDSDKLib.EDSDK.PropID_BatteryLevel);
        }

        private void RetakePhotoButton_Click(object sender, EventArgs e)
        {
            if (!CanRetakePhoto)
            {
                return;
            }

            using (RetakeCaptureDialog dialog = new RetakeCaptureDialog(GetCompletedCaptureLabels()))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                _retakeStepIndex = dialog.CaptureStepIndex;
            }

            if (_retakeStepIndex < 0)
            {
                return;
            }

            _captureButton.Text = "RETAKE PHOTO";
            _captureButton.Enabled = true;
            _changeStorageButton.Enabled = false;
            _retakePhotoButton.Enabled = false;
            UpdateCaptureGuide();
            SetStatus("Retake selected. Position the subject, then select Retake Photo.", Color.FromArgb(251, 191, 36));
            SpeakCurrentCaptureGuide();
        }

        private void ReconnectCameraButton_Click(object sender, EventArgs e)
        {
            if (!_cameraDisconnected)
            {
                return;
            }

            ReconnectCameraRequested = true;
            _reconnectCameraButton.Enabled = false;
            SetStatus("Reconnecting to the camera…", Color.FromArgb(191, 219, 254));
            Close();
        }

        private void UpdateDownloadFolderLabel()
        {
            _downloadFolderLabel.Text = "Session folder: " + CaptureStorage.GetSubjectFolder(_sessionBarcode);
        }

        private void MarkCameraDisconnected(bool controllerStopped)
        {
            if (_cameraDisconnected)
            {
                _controllerStoppedForDisconnect = _controllerStoppedForDisconnect || controllerStopped;
                CloseQualityReviewForCameraDisconnect();
                return;
            }

            _cameraDisconnected = true;
            _controllerStoppedForDisconnect = controllerStopped;
            _captureTimeoutTimer.Stop();
            _connectionCheckTimer.Stop();
            _voicePrompts.Stop();
            CaptureTransferGate.CancelPendingCapture();
            CaptureStorage.ClearPendingDestinationFileName();
            _captureInProgress = false;
            _cameraLabel.Text = "● CAMERA DISCONNECTED";
            _cameraLabel.ForeColor = Color.FromArgb(248, 113, 113);
            _captureButton.Enabled = false;
            _changeStorageButton.Visible = false;
            _retakePhotoButton.Enabled = false;
            _reconnectCameraButton.Visible = true;
            _reconnectCameraButton.Enabled = true;
            SetStatus("Camera disconnected. Turn it on or reconnect USB, then select Reconnect Camera.", Color.FromArgb(248, 113, 113));
            CloseQualityReviewForCameraDisconnect();
        }

        private void CloseQualityReviewForCameraDisconnect()
        {
            if (_qualityReviewDialog == null || _qualityReviewDialog.IsDisposed)
            {
                return;
            }

            _qualityReviewDialog.CloseForCameraDisconnect();
        }

        private static bool IsCameraConnectionError(uint error)
        {
            uint errorId = error & EDSDKLib.EDSDK.EDS_ERRORID_MASK;
            return errorId == EDSDKLib.EDSDK.EDS_ERR_DEVICE_NOT_FOUND ||
                   errorId == EDSDKLib.EDSDK.EDS_ERR_DEVICE_INVALID ||
                   errorId == EDSDKLib.EDSDK.EDS_ERR_INVALID_HANDLE ||
                   errorId == EDSDKLib.EDSDK.EDS_ERR_COMM_DISCONNECTED ||
                   errorId == EDSDKLib.EDSDK.EDS_ERR_COMM_USB_BUS_ERR;
        }

        private bool IsCaptureGuideComplete
        {
            get
            {
                return _captureStepIndex >= CaptureSteps.Length;
            }
        }

        private bool HasRetakeSelection
        {
            get
            {
                return _retakeStepIndex >= 0;
            }
        }

        private int CurrentCaptureStepIndex
        {
            get
            {
                return HasRetakeSelection ? _retakeStepIndex : _captureStepIndex;
            }
        }

        private bool CanCaptureCurrentStep
        {
            get
            {
                return !_cameraDisconnected && (HasRetakeSelection || !IsCaptureGuideComplete);
            }
        }

        private bool CanRetakePhoto
        {
            get
            {
                return !_cameraDisconnected && !_captureInProgress && !HasRetakeSelection && _captureStepIndex > 0;
            }
        }

        private void CompleteCurrentCapture()
        {
            _captureTimeoutTimer.Stop();
            _captureInProgress = false;

            if (HasRetakeSelection)
            {
                _retakeStepIndex = -1;
                _captureButton.Text = "TAKE PHOTO";
                _changeStorageButton.Enabled = false;
                _retakePhotoButton.Enabled = CanRetakePhoto;
                UpdateCaptureGuide();

                if (IsCaptureGuideComplete)
                {
                    _captureButton.Enabled = false;
                    SetStatus("Photo replaced. All six required captures are complete.", Color.FromArgb(74, 222, 128));
                    _voicePrompts.Speak("Photo replaced. All six required captures are complete.");
                    return;
                }

                _captureButton.Enabled = true;
                SetStatus("Photo replaced. Continue with capture " + (_captureStepIndex + 1) + " of 6.", Color.FromArgb(74, 222, 128));
                SpeakCurrentCaptureGuide();
                return;
            }

            _captureStepIndex++;
            _changeStorageButton.Enabled = false;
            _retakePhotoButton.Enabled = CanRetakePhoto;
            UpdateCaptureGuide();

            if (IsCaptureGuideComplete)
            {
                _captureButton.Enabled = false;
                SetStatus("All six required captures are complete. End Session to begin the next subject.", Color.FromArgb(74, 222, 128));
                _voicePrompts.Speak("All six required captures are complete. You may end the session.");
                return;
            }

            _captureButton.Enabled = true;
            SetStatus("Photo saved. Next required capture: " + CaptureSteps[_captureStepIndex] + ".", Color.FromArgb(74, 222, 128));
            SpeakCurrentCaptureGuide();
        }

        private void SpeakCurrentCaptureGuide()
        {
            if (IsCaptureGuideComplete && !HasRetakeSelection)
            {
                return;
            }

            int captureStep = CurrentCaptureStepIndex;
            string promptType = HasRetakeSelection ? "Retake capture " : "Capture ";

            _voicePrompts.Speak(
                //promptType + (captureStep + 1) + " of " + CaptureSteps.Length + ". " +
                //CaptureSteps[captureStep] + ". " +
                CaptureInstructions[captureStep]);
        }

        private void UpdateCaptureGuide()
        {
            if (IsCaptureGuideComplete && !HasRetakeSelection)
            {
                _guideLabel.Text = "ALL REQUIRED CAPTURES COMPLETE";
                _guideLabel.ForeColor = Color.FromArgb(74, 222, 128);
                _guideInstructionLabel.Text = "Cancel the session to return to barcode scanning for the next subject.";
                return;
            }

            int captureStep = CurrentCaptureStepIndex;
            string prefix = HasRetakeSelection ? "RETAKE " : string.Empty;
            _guideLabel.Text = prefix + "CAPTURE " + (captureStep + 1) + " OF " + CaptureSteps.Length + " - " + CaptureSteps[captureStep] + " (" + CaptureViewCounts[captureStep] + ")";
            _guideLabel.ForeColor = HasRetakeSelection ? Color.FromArgb(251, 191, 36) : Color.FromArgb(191, 219, 254);
            _guideInstructionLabel.Text = CaptureInstructions[captureStep];
        }

        private string[] GetCompletedCaptureLabels()
        {
            string[] labels = new string[_captureStepIndex];
            for (int index = 0; index < _captureStepIndex; index++)
            {
                labels[index] = "Capture " + (index + 1) + " of " + CaptureSteps.Length + " - " + CaptureSteps[index] + " (" + CaptureViewCounts[index] + ")";
            }

            return labels;
        }
    }
}
