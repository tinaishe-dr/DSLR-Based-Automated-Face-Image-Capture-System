using System;

namespace CameraControl
{
    // Canon's live-view worker can publish one final update after the form
    // closes. Ignore that late notification instead of invoking a disposed UI
    // control on the Windows Forms thread.
    internal sealed class SafeEvfPictureBox : EvfPictureBox, IObserver
    {
        void IObserver.Update(Observable from, CameraEvent e)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
            {
                return;
            }

            try
            {
                base.Update(from, e);
            }
            catch (ObjectDisposedException)
            {
                // The capture form was closed while this update was queued.
            }
        }
    }
}
