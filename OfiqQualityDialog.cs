using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace CameraControl
{
    internal sealed class OfiqQualityDialog : Form
    {
        private readonly PictureBox _imagePreview = new PictureBox();

        internal OfiqQualityDialog(OfiqQualityResult qualityResult, string imagePath)
        {
            Text = "Image Quality Review";
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ClientSize = new Size(870, 490);
            BackColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

            BuildLayout(qualityResult);
            LoadPreview(imagePath);
            FormClosed += delegate
            {
                Image image = _imagePreview.Image;
                _imagePreview.Image = null;
                if (image != null)
                {
                    image.Dispose();
                }
            };
        }

        // A camera disconnect invalidates the temporary review image. Closing
        // this modal window returns the operator to the live capture screen,
        // where the reconnect action is available.
        internal void CloseForCameraDisconnect()
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void BuildLayout(OfiqQualityResult qualityResult)
        {
            Label title = new Label
            {
                AutoSize = true,
                Text = qualityResult.IsAvailable ? "IMAGE QUALITY REVIEW" : "IMAGE QUALITY UNAVAILABLE",
                Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(26, 22)
            };
            Controls.Add(title);

            Label description = new Label
            {
                AutoSize = false,
                Location = new Point(29, 60),
                Size = new Size(800, 44),
                Font = new Font("Segoe UI", 10F),
                ForeColor = qualityResult.IsAvailable ? Color.FromArgb(191, 219, 254) : Color.FromArgb(253, 186, 116),
                Text = qualityResult.IsAvailable
                    ? BuildTimingMessage(qualityResult)
                    : qualityResult.ErrorMessage + " You may retake the photo or save it without OFIQ results."
            };
            Controls.Add(description);

            Panel previewFrame = new Panel
            {
                Location = new Point(28, 121),
                Size = new Size(306, 252),
                BackColor = Color.Black,
                Padding = new Padding(2)
            };
            _imagePreview.Dock = DockStyle.Fill;
            _imagePreview.SizeMode = PictureBoxSizeMode.Zoom;
            _imagePreview.BackColor = Color.Black;
            previewFrame.Controls.Add(_imagePreview);
            Controls.Add(previewFrame);

            if (qualityResult.IsAvailable)
            {
                AddMetricTable(qualityResult);
            }
            else
            {
                Label unavailable = new Label
                {
                    AutoSize = false,
                    Location = new Point(370, 130),
                    Size = new Size(440, 105),
                    Text = "No quality scores were returned for this image.\r\n\r\nThe captured photo is still in a temporary review area and has not been added to the subject folder.",
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.FromArgb(203, 213, 225)
                };
                Controls.Add(unavailable);
            }

            Button retakeButton = new Button
            {
                Text = "RETAKE PHOTO",
                DialogResult = DialogResult.Cancel,
                Location = new Point(493, 407),
                Size = new Size(158, 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold)
            };
            retakeButton.FlatAppearance.BorderColor = Color.FromArgb(251, 191, 36);
            Controls.Add(retakeButton);

            Button saveButton = new Button
            {
                Text = qualityResult.IsAvailable ? "SAVE PHOTO" : "SAVE ANYWAY",
                DialogResult = DialogResult.OK,
                Location = new Point(663, 407),
                Size = new Size(165, 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold)
            };
            saveButton.FlatAppearance.BorderSize = 0;
            Controls.Add(saveButton);

            AcceptButton = saveButton;
            CancelButton = retakeButton;
        }

        private void AddMetricTable(OfiqQualityResult qualityResult)
        {
            Panel table = new Panel
            {
                Location = new Point(366, 121),
                Size = new Size(462, 252),
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(14, 11, 14, 11)
            };

            AddHeader(table, "MEASURE", 12, 8, 174);
            AddHeader(table, "OFIQ VALUE", 196, 8, 108);
            AddHeader(table, "QUALITY SCORE", 315, 8, 130);

            for (int index = 0; index < qualityResult.Metrics.Length; index++)
            {
                AddMetricRow(table, qualityResult.Metrics[index], 42 + (index * 45));
            }

            Controls.Add(table);
        }

        private static void AddHeader(Control parent, string text, int left, int top, int width)
        {
            Label label = new Label
            {
                Text = text,
                Location = new Point(left, top),
                Size = new Size(width, 24),
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 163, 184),
                TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(label);
        }

        private static void AddMetricRow(Control parent, OfiqMetric metric, int top)
        {
            Label measure = new Label
            {
                Text = metric.Name,
                Location = new Point(12, top),
                Size = new Size(174, 31),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(measure);

            Label nativeValue = new Label
            {
                Text = FormatNativeValue(metric),
                Location = new Point(196, top),
                Size = new Size(108, 31),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(203, 213, 225),
                TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(nativeValue);

            Label score = new Label
            {
                Text = FormatQualityScore(metric.QualityScore),
                Location = new Point(315, top),
                Size = new Size(130, 31),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = GetScoreColor(metric.QualityScore),
                TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(score);
        }

        private static string BuildTimingMessage(OfiqQualityResult result)
        {
            string assessment = result.AssessmentMilliseconds >= 0
                ? "OFIQ assessment: " + result.AssessmentMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms"
                : "OFIQ assessment time was not reported";
            return assessment + "  •  Total review check: " + result.TotalMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms\r\nReview the selected quality measures before you save this image to the subject folder.";
        }

        private static string FormatNativeValue(OfiqMetric metric)
        {
            if (!metric.NativeValue.HasValue)
            {
                return "Not assessed";
            }

            string value = metric.NativeValue.Value.ToString("0.000", CultureInfo.InvariantCulture);
            return string.Equals(metric.Name, "HeadPosePitch", StringComparison.Ordinal) ? value + "°" : value;
        }

        private static string FormatQualityScore(double? score)
        {
            return score.HasValue
                ? score.Value.ToString("0", CultureInfo.InvariantCulture) + " / 100"
                : "Not assessed";
        }

        private static Color GetScoreColor(double? score)
        {
            if (!score.HasValue)
            {
                return Color.FromArgb(251, 191, 36);
            }

            if (score.Value >= 80)
            {
                return Color.FromArgb(74, 222, 128);
            }

            if (score.Value >= 60)
            {
                return Color.FromArgb(251, 191, 36);
            }

            return Color.FromArgb(248, 113, 113);
        }

        private void LoadPreview(string imagePath)
        {
            try
            {
                using (Image source = Image.FromFile(imagePath))
                {
                    _imagePreview.Image = new Bitmap(source);
                }
            }
            catch (Exception)
            {
                // OFIQ can still provide a review if Windows cannot render the
                // camera's image in this control.
            }
        }
    }
}
