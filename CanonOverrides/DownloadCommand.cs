using System;
using System.IO;

namespace CameraControl
{
    // The Canon sample saves transfers in the process working directory. This
    // replacement gives the capstone a predictable local download location.
    class DownloadCommand : Command
    {
        private IntPtr _directoryItem = IntPtr.Zero;
        private CameraEvent _event;

        public DownloadCommand(ref CameraModel model, ref IntPtr inRef) : base(ref model)
        {
            _directoryItem = inRef;
        }

        ~DownloadCommand()
        {
            ReleaseDirectoryItem();
        }

        public override bool Execute()
        {
            if (!_model.canDownloadImage)
            {
                ReleaseDirectoryItem();
                return true;
            }

            uint err = EDSDKLib.EDSDK.EDS_ERR_OK;
            IntPtr stream = IntPtr.Zero;
            string destinationPath = string.Empty;

            try
            {
                EDSDKLib.EDSDK.EdsDirectoryItemInfo directoryItemInfo;
                err = EDSDKLib.EDSDK.EdsGetDirectoryItemInfo(_directoryItem, out directoryItemInfo);

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    try
                    {
                        destinationPath = CaptureStorage.ReserveDestinationPath(directoryItemInfo.szFileName);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        err = EDSDKLib.EDSDK.EDS_ERR_FILE_PERMISSION_ERROR;
                    }
                    catch (IOException)
                    {
                        err = EDSDKLib.EDSDK.EDS_ERR_FILE_IO_ERROR;
                    }
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    _model.NotifyObservers(new CameraEvent(CameraEvent.Type.DOWNLOAD_START, IntPtr.Zero));
                    err = EDSDKLib.EDSDK.EdsCreateFileStream(
                        destinationPath,
                        EDSDKLib.EDSDK.EdsFileCreateDisposition.CreateAlways,
                        EDSDKLib.EDSDK.EdsAccess.ReadWrite,
                        out stream);
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    err = EDSDKLib.EDSDK.EdsSetProgressCallback(
                        stream,
                        ProgressFunc,
                        EDSDKLib.EDSDK.EdsProgressOption.Periodically,
                        stream);
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    err = EDSDKLib.EDSDK.EdsDownload(_directoryItem, directoryItemInfo.Size, stream);
                }

                if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
                {
                    err = EDSDKLib.EDSDK.EdsDownloadComplete(_directoryItem);
                }
            }
            finally
            {
                ReleaseDirectoryItem();

                if (stream != IntPtr.Zero)
                {
                    EDSDKLib.EDSDK.EdsRelease(stream);
                }
            }

            if (err == EDSDKLib.EDSDK.EDS_ERR_OK)
            {
                CaptureStorage.SetLastDownloadedPath(destinationPath);
                _model.NotifyObservers(new CameraEvent(CameraEvent.Type.DOWNLOAD_COMPLETE, IntPtr.Zero));
            }
            else
            {
                _model.NotifyObservers(new CameraEvent(CameraEvent.Type.ERROR, (IntPtr)err));
            }

            return true;
        }

        private void ReleaseDirectoryItem()
        {
            if (_directoryItem != IntPtr.Zero)
            {
                EDSDKLib.EDSDK.EdsRelease(_directoryItem);
                _directoryItem = IntPtr.Zero;
            }
        }

        private uint ProgressFunc(uint inPercent, IntPtr inContext, ref bool outCancel)
        {
            _event = new CameraEvent(CameraEvent.Type.PROGRESS, (IntPtr)inPercent);
            _model.NotifyObservers(_event);
            return EDSDKLib.EDSDK.EDS_ERR_OK;
        }
    }
}
