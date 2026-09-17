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

                scanAnotherBarcode = StartCameraSession(sessionBarcode);
            }
            while (scanAnotherBarcode);
        }

        private static bool StartCameraSession(string sessionBarcode)
        {
            bool retryRequested;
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
                                using (FaceCaptureForm form = new FaceCaptureForm(ref controller, activeBarcode))
                                {
                                    IObserver observer = form;
                                    session.Model.Add(ref observer);
                                    try
                                    {
                                        Application.Run(form);
                                        scanAnotherBarcodeRequested = form.ScanAnotherBarcodeRequested;
                                    }
                                    finally
                                    {
                                        session.Model.Remove(ref observer);
                                    }
                                }

                                if (!scanAnotherBarcodeRequested)
                                {
                                    return false;
                                }

                                using (BarcodeSessionForm barcodeForm = new BarcodeSessionForm())
                                {
                                    Application.Run(barcodeForm);
                                    activeBarcode = barcodeForm.SessionBarcode;
                                }

                                if (string.IsNullOrWhiteSpace(activeBarcode))
                                {
                                    return false;
                                }
                            }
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
    }
}
