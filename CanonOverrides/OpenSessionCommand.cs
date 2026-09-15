using System;

namespace CameraControl
{
    // EOS 70D does not expose Canon's newer FixedMovie property, so this
    // replacement keeps the session setup compatible with that camera.
    class OpenSessionCommand : Command
    {
        public OpenSessionCommand(ref CameraModel model) : base(ref model) { }

        public override bool Execute()
        {
            uint err = EDSDKLib.EDSDK.EdsOpenSession(_model.Camera);
            if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                err = ConfigureSaveDestination();
            }

            if (err != EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                CameraEvent e = new CameraEvent(CameraEvent.Type.ERROR, (IntPtr)err);
                _model.NotifyObservers(e);
            }

            return true;
        }

        private uint ConfigureSaveDestination()
        {
            uint fixedMovie = 0;
            uint fixedMovieResult = EDSDKLib.EDSDK.EdsGetPropertyData(
                _model.Camera,
                EDSDKLib.EDSDK.PropID_FixedMovie,
                0,
                out fixedMovie);

            if (fixedMovieResult == EDSDKLib.EDSDK.EDS_ERR_OK && fixedMovie != 0)
            {
                return EDSDKLib.EDSDK.EdsSetPropertyData(
                    _model.Camera,
                    EDSDKLib.EDSDK.PropID_SaveTo,
                    0,
                    sizeof(uint),
                    (uint)EDSDKLib.EDSDK.EdsSaveTo.Camera);
            }

            if (fixedMovieResult != EDSDKLib.EDSDK.EDS_ERR_OK &&
                fixedMovieResult != EDSDKLib.EDSDK.EDS_ERR_NOT_SUPPORTED &&
                fixedMovieResult != EDSDKLib.EDSDK.EDS_ERR_PROPERTIES_UNAVAILABLE)
            {
                return fixedMovieResult;
            }

            uint err = EDSDKLib.EDSDK.EdsSetPropertyData(
                _model.Camera,
                EDSDKLib.EDSDK.PropID_SaveTo,
                0,
                sizeof(uint),
                (uint)EDSDKLib.EDSDK.EdsSaveTo.Host);
            if (err != EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                return err;
            }

            EDSDKLib.EDSDK.EdsCapacity capacity;
            capacity.NumberOfFreeClusters = 0x7FFFFFFF;
            capacity.BytesPerSector = 0x1000;
            capacity.Reset = 1;
            return EDSDKLib.EDSDK.EdsSetCapacity(_model.Camera, capacity);
        }
    }
}
