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

            StartCameraSession(sessionBarcode);
        }

        private static void StartCameraSession(string sessionBarcode)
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
                            using (FaceCaptureForm form = new FaceCaptureForm(ref controller, sessionBarcode))
                            {
                                IObserver observer = form;
                                session.Model.Add(ref observer);
                                try
                                {
                                    controller.Run();
                                    Application.Run(form);
                                }
                                finally
                                {
                                    session.Model.Remove(ref observer);
                                }
                            }
                        }
                        return;
                    }

                    using (CameraUnavailableForm unavailableForm = new CameraUnavailableForm(sessionBarcode, error))
                    {
                        Application.Run(unavailableForm);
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
        }
    }
}
