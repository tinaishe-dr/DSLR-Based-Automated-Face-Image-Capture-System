using System;

namespace CameraControl
{
    // Preserve the first camera error instead of allowing the shutter-release
    // command to hide it when the button is returned to its off state.
    class TakePictureCommand : Command
    {
        public TakePictureCommand(ref CameraModel model) : base(ref model) { }

        public override bool Execute()
        {
            uint err = EDSDKLib.EDSDK.EdsSendCommand(
                _model.Camera,
                EDSDKLib.EDSDK.CameraCommand_PressShutterButton,
                (int)EDSDKLib.EDSDK.EdsShutterButton.CameraCommand_ShutterButton_Completely);

            if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                err = EDSDKLib.EDSDK.EdsSendCommand(
                    _model.Camera,
                    EDSDKLib.EDSDK.CameraCommand_PressShutterButton,
                    (int)EDSDKLib.EDSDK.EdsShutterButton.CameraCommand_ShutterButton_OFF);
            }

            if (err == EDSDKLib.EDSDK.EDS_ERR_DEVICE_BUSY)
            {
                _model.NotifyObservers(new CameraEvent(CameraEvent.Type.DEVICE_BUSY, IntPtr.Zero));
                return true;
            }

            if (err != EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                _model.NotifyObservers(new CameraEvent(CameraEvent.Type.ERROR, (IntPtr)err));
                return true;
            }

            _model.canDownloadImage = true;
            return true;
        }
    }
}
