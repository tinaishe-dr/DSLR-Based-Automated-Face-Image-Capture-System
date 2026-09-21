using System;
using System.Runtime.InteropServices;

namespace CameraControl
{
    // Holds the EDSDK references for one capture session so a barcode can be
    // scanned before the application tries to find the camera.
    internal sealed class CameraSession : IDisposable
    {
        private IntPtr _camera;
        private GCHandle _controllerHandle;
        private readonly EDSDKLib.EDSDK.EdsPropertyEventHandler _propertyHandler;
        private readonly EDSDKLib.EDSDK.EdsObjectEventHandler _objectHandler;
        private readonly EDSDKLib.EDSDK.EdsStateEventHandler _stateHandler;

        internal CameraModel Model { get; private set; }
        internal CameraController Controller { get; private set; }
        internal string CameraName { get; private set; }

        private CameraSession(IntPtr camera, string cameraName)
        {
            _camera = camera;
            CameraName = cameraName;
            CameraModel model = new CameraModel(camera);
            Model = model;
            Controller = new CameraController(ref model);
            _controllerHandle = GCHandle.Alloc(Controller);
            _propertyHandler = CameraEventListener.HandlePropertyEvent;
            _objectHandler = CameraEventListener.HandleObjectEvent;
            _stateHandler = CameraEventListener.HandleStateEvent;
        }

        internal static bool TryOpen(out CameraSession session, out uint error)
        {
            session = null;
            error = EDSDKLib.EDSDK.EDS_ERR_OK;
            IntPtr cameraList = IntPtr.Zero;
            IntPtr camera = IntPtr.Zero;
            CameraSession openedSession = null;
            string cameraName = "Canon camera";

            try
            {
                error = EDSDKLib.EDSDK.EdsGetCameraList(out cameraList);
                if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    int count;
                    error = EDSDKLib.EDSDK.EdsGetChildCount(cameraList, out count);
                    if (error == EDSDKLib.EDSDK.EDS_ERR_OK && count == 0)
                    {
                        error = EDSDKLib.EDSDK.EDS_ERR_DEVICE_NOT_FOUND;
                    }
                }

                if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    error = EDSDKLib.EDSDK.EdsGetChildAtIndex(cameraList, 0, out camera);
                }

                if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    EDSDKLib.EDSDK.EdsDeviceInfo deviceInfo;
                    error = EDSDKLib.EDSDK.EdsGetDeviceInfo(camera, out deviceInfo);
                    if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
                    {
                        cameraName = GetCameraName(deviceInfo.szDeviceDescription);
                    }
                    if (camera == IntPtr.Zero)
                    {
                        error = EDSDKLib.EDSDK.EDS_ERR_DEVICE_NOT_FOUND;
                    }
                }

                // A camera can remain in the SDK's device list briefly after
                // USB is removed or the camera powers off. Verify that Canon
                // can establish a real session before showing live view.
                if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    error = VerifyCameraConnection(camera);
                }

                if (error != EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    return false;
                }

                openedSession = new CameraSession(camera, cameraName);
                camera = IntPtr.Zero;
                error = openedSession.SubscribeToCameraEvents();
                if (error != EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    return false;
                }

                session = openedSession;
                openedSession = null;
                return true;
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
                if (openedSession != null)
                {
                    openedSession.Dispose();
                }
            }
        }

        private static uint VerifyCameraConnection(IntPtr camera)
        {
            uint error = EDSDKLib.EDSDK.EdsOpenSession(camera);
            if (error != EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                return error;
            }

            return EDSDKLib.EDSDK.EdsCloseSession(camera);
        }

        private static string GetCameraName(string deviceDescription)
        {
            return string.IsNullOrWhiteSpace(deviceDescription)
                ? "Canon camera"
                : deviceDescription.Trim();
        }

        public void Dispose()
        {
            if (_controllerHandle.IsAllocated)
            {
                _controllerHandle.Free();
            }

            if (_camera != IntPtr.Zero)
            {
                EDSDKLib.EDSDK.EdsRelease(_camera);
                _camera = IntPtr.Zero;
            }
        }

        private uint SubscribeToCameraEvents()
        {
            IntPtr context = GCHandle.ToIntPtr(_controllerHandle);
            uint error = EDSDKLib.EDSDK.EdsSetPropertyEventHandler(
                _camera,
                EDSDKLib.EDSDK.PropertyEvent_All,
                _propertyHandler,
                context);
            if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                error = EDSDKLib.EDSDK.EdsSetObjectEventHandler(
                    _camera,
                    EDSDKLib.EDSDK.ObjectEvent_All,
                    _objectHandler,
                    context);
            }
            if (error == EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                error = EDSDKLib.EDSDK.EdsSetCameraStateEventHandler(
                    _camera,
                    EDSDKLib.EDSDK.StateEvent_All,
                    _stateHandler,
                    context);
            }

            return error;
        }
    }
}
