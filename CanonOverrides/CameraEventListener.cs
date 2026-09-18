using System;
using System.Runtime.InteropServices;

namespace CameraControl
{
    // EOS bodies can report a newly captured still as either a transfer request
    // or a newly created directory item. The Canon sample only accepts the
    // former, leaving the UI waiting when a compatible body sends the latter.
    class CameraEventListener
    {
        public static uint HandleObjectEvent(uint inEvent, IntPtr inRef, IntPtr inContext)
        {
            GCHandle handle = GCHandle.FromIntPtr(inContext);
            CameraController controller = (CameraController)handle.Target;

            switch (inEvent)
            {
                case EDSDKLib.EDSDK.ObjectEvent_DirItemRequestTransfer:
                case EDSDKLib.EDSDK.ObjectEvent_DirItemCreated:
                    if (inRef != IntPtr.Zero && CaptureTransferGate.TryBeginTransfer())
                    {
                        FireEvent(ref controller, ActionEvent.Command.DOWNLOAD, inRef);
                        return EDSDKLib.EDSDK.EDS_ERR_OK;
                    }
                    break;
            }

            if (inRef != IntPtr.Zero)
            {
                EDSDKLib.EDSDK.EdsRelease(inRef);
            }

            return EDSDKLib.EDSDK.EDS_ERR_OK;
        }

        public static uint HandlePropertyEvent(uint inEvent, uint inPropertyID, uint inParam, IntPtr inContext)
        {
            GCHandle handle = GCHandle.FromIntPtr(inContext);
            CameraController controller = (CameraController)handle.Target;

            switch (inEvent)
            {
                case EDSDKLib.EDSDK.PropertyEvent_PropertyChanged:
                    FireEvent(ref controller, ActionEvent.Command.GET_PROPERTY, (IntPtr)inPropertyID);
                    break;

                case EDSDKLib.EDSDK.PropertyEvent_PropertyDescChanged:
                    FireEvent(ref controller, ActionEvent.Command.GET_PROPERTYDESC, (IntPtr)inPropertyID);
                    break;
            }

            return EDSDKLib.EDSDK.EDS_ERR_OK;
        }

        public static uint HandleStateEvent(uint inEvent, uint inParameter, IntPtr inContext)
        {
            GCHandle handle = GCHandle.FromIntPtr(inContext);
            CameraController controller = (CameraController)handle.Target;

            if (inEvent == EDSDKLib.EDSDK.StateEvent_Shutdown ||
                inEvent == EDSDKLib.EDSDK.StateEvent_InternalError)
            {
                FireEvent(ref controller, ActionEvent.Command.SHUT_DOWN, IntPtr.Zero);
            }

            return EDSDKLib.EDSDK.EDS_ERR_OK;
        }

        private static void FireEvent(ref CameraController controller, ActionEvent.Command command, IntPtr arg)
        {
            controller.ActionPerformed(new ActionEvent(command, arg));
        }
    }
}
