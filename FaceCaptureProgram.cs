using System;
using System.Windows.Forms;

namespace CameraControl
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool scanAnotherBarcode;
            do
            {
                string sessionBarcode;
                using (BarcodeSessionForm barcodeForm = new BarcodeSessionForm())
                {
                    Application.Run(barcodeForm);
                    sessionBarcode = barcodeForm.SessionBarcode;
                }

                if (string.IsNullOrWhiteSpace(sessionBarcode))
                {
                    return;
                }

                if (!TryPrepareSubjectFolder(sessionBarcode))
                {
                    scanAnotherBarcode = true;
                    continue;
                }

                scanAnotherBarcode = StartCameraSession(sessionBarcode);
            }
            while (scanAnotherBarcode);
        }

        private static bool StartCameraSession(string sessionBarcode)
        {
            bool retryRequested;
            int completedCaptureCount = 0;
            do
            {
                retryRequested = false;
                uint error = EDSDKLib.EDSDK.EdsInitializeSDK();
                bool sdkLoaded = error == EDSDKLib.EDSDK.EDS_ERR_OK;

                try
                {
                    CameraSession session;
                    if (sdkLoaded && CameraSession.TryOpen(out session, out error))
                    {
                        using (session)
                        {
                            CameraController controller = session.Controller;
                            controller.Run();
                            string activeBarcode = sessionBarcode;

                            while (true)
                            {
                                bool scanAnotherBarcodeRequested = false;
                                bool reconnectCameraRequested = false;
                                using (FaceCaptureForm form = new FaceCaptureForm(
                                    ref controller,
                                    activeBarcode,
                                    completedCaptureCount,
                                    session.CameraName))
                                {
                                    IObserver observer = form;
                                    session.Model.Add(ref observer);
                                    try
                                    {
                                        Application.Run(form);
                                        scanAnotherBarcodeRequested = form.ScanAnotherBarcodeRequested;
                                        reconnectCameraRequested = form.ReconnectCameraRequested;
                                        completedCaptureCount = form.CompletedCaptureCount;
                                    }
                                    finally
                                    {
                                        session.Model.Remove(ref observer);
                                    }
                                }

                                if (reconnectCameraRequested)
                                {
                                    retryRequested = true;
                                    break;
                                }

                                if (!scanAnotherBarcodeRequested)
                                {
                                    return false;
                                }

                                while (true)
                                {
                                    using (BarcodeSessionForm barcodeForm = new BarcodeSessionForm())
                                    {
                                        Application.Run(barcodeForm);
                                        activeBarcode = barcodeForm.SessionBarcode;
                                    }

                                    if (string.IsNullOrWhiteSpace(activeBarcode))
                                    {
                                        return false;
                                    }

                                    if (TryPrepareSubjectFolder(activeBarcode))
                                    {
                                        break;
                                    }
                                }

                                completedCaptureCount = 0;
                            }
                        }

                        if (retryRequested)
                        {
                            continue;
                        }
                    }

                    using (CameraUnavailableForm unavailableForm = new CameraUnavailableForm(sessionBarcode, error))
                    {
                        Application.Run(unavailableForm);
                        if (unavailableForm.ScanAnotherBarcodeRequested)
                        {
                            return true;
                        }
                        retryRequested = unavailableForm.RetryRequested;
                    }
                }
                finally
                {
                    if (sdkLoaded)
                    {
                        EDSDKLib.EDSDK.EdsTerminateSDK();
                    }
                }
            }
            while (retryRequested);

            return false;
        }

        private static bool TryPrepareSubjectFolder(string subjectId)
        {
            if (!CaptureStorage.SubjectFolderExists(subjectId))
            {
                return true;
            }

            DialogResult choice = MessageBox.Show(
                "A folder already exists for subject ID \"" + subjectId + "\".\n\n" +
                "Choose Yes to replace its existing JPG images, or No to return to barcode scanning without changing that folder.",
                "Existing Subject Folder",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (choice != DialogResult.Yes)
            {
                return false;
            }

            string subjectFolder;
            string errorMessage;
            if (CaptureStorage.TryOverrideSubjectFolder(subjectId, out subjectFolder, out errorMessage))
            {
                return true;
            }

            MessageBox.Show(errorMessage, "Unable to Override Subject Folder", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }
}
