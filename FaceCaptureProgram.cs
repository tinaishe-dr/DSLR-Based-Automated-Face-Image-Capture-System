using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CameraControl
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            uint err = EDSDKLib.EDSDK.EdsInitializeSDK();
            bool sdkLoaded = err == EDSDKLib.EDSDK.EDS_ERR_OK;
            IntPtr cameraList = IntPtr.Zero;
            IntPtr camera = IntPtr.Zero;

            try
            {
                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    err = EDSDKLib.EDSDK.EdsGetCameraList(out cameraList);
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    int count;
                    err = EDSDKLib.EDSDK.EdsGetChildCount(cameraList, out count);
                    if (count == 0)
                    {
                        err = EDSDKLib.EDSDK.EDS_ERR_DEVICE_NOT_FOUND;
                    }
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    err = EDSDKLib.EDSDK.EdsGetChildAtIndex(cameraList, 0, out camera);
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    EDSDKLib.EDSDK.EdsDeviceInfo deviceInfo;
                    err = EDSDKLib.EDSDK.EdsGetDeviceInfo(camera, out deviceInfo);
                    if (camera == IntPtr.Zero)
                    {
                        err = EDSDKLib.EDSDK.EDS_ERR_DEVICE_NOT_FOUND;
                    }
                }

                if (cameraList != IntPtr.Zero)
                {
                    EDSDKLib.EDSDK.EdsRelease(cameraList);
                    cameraList = IntPtr.Zero;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                if (err != EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    MessageBox.Show(
                        "The Canon camera was not detected. Check that it is powered on, connected by USB, and not in use by EOS Utility or another camera program.\n\nEDSDK error: 0x" + err.ToString("X8"),
                        "Face Capture",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                CameraModel model = new CameraModel(camera);
                CameraController controller = new CameraController(ref model);
                GCHandle controllerHandle = GCHandle.Alloc(controller);

                try
                {
                    IntPtr context = GCHandle.ToIntPtr(controllerHandle);
                    EDSDKLib.EDSDK.EdsPropertyEventHandler propertyHandler = CameraEventListener.HandlePropertyEvent;
                    EDSDKLib.EDSDK.EdsObjectEventHandler objectHandler = CameraEventListener.HandleObjectEvent;
                    EDSDKLib.EDSDK.EdsStateEventHandler stateHandler = CameraEventListener.HandleStateEvent;

                    err = EDSDKLib.EDSDK.EdsSetPropertyEventHandler(camera, EDSDKLib.EDSDK.PropertyEvent_All, propertyHandler, context);
                    if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                    {
                        err = EDSDKLib.EDSDK.EdsSetObjectEventHandler(camera, EDSDKLib.EDSDK.ObjectEvent_All, objectHandler, context);
                    }
                    if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                    {
                        err = EDSDKLib.EDSDK.EdsSetCameraStateEventHandler(camera, EDSDKLib.EDSDK.StateEvent_All, stateHandler, context);
                    }

                    if (err != EDSDKLib.EDSDK.EDS_ERR_OK)
                    {
                        MessageBox.Show("Face Capture could not subscribe to camera events. EDSDK error: 0x" + err.ToString("X8"), "Face Capture", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    controller.Run();
                    FaceCaptureForm form = new FaceCaptureForm(ref controller);
                    IObserver observer = form;
                    model.Add(ref observer);
                    Application.Run(form);
                    model.Remove(ref observer);

                    GC.KeepAlive(propertyHandler);
                    GC.KeepAlive(objectHandler);
                    GC.KeepAlive(stateHandler);
                }
                finally
                {
                    controllerHandle.Free();
                }
            }
            finally
            {
                if (cameraList != IntPtr.Zero)
                {
                    EDSDKLib.EDSDK.EdsRelease(cameraList);
                }
                if (camera != IntPtr.Zero)
                {
                    EDSDKLib.EDSDK.EdsRelease(camera);
                }
                if (sdkLoaded)
                {
                    EDSDKLib.EDSDK.EdsTerminateSDK();
                }
            }
        }
    }
}
