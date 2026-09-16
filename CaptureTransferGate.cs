using System.Threading;

namespace CameraControl
{
    // A single shutter release can cause more than one object event. This gate
    // accepts the first event for the active capture and releases duplicates.
    internal static class CaptureTransferGate
    {
        private const int Idle = 0;
        private const int AwaitingTransfer = 1;
        private const int Transferring = 2;
        private static int _state;

        internal static void BeginCapture()
        {
            Interlocked.Exchange(ref _state, AwaitingTransfer);
        }

        internal static bool TryBeginTransfer()
        {
            return Interlocked.CompareExchange(ref _state, Transferring, AwaitingTransfer) == AwaitingTransfer;
        }

        internal static void CompleteTransfer()
        {
            Interlocked.Exchange(ref _state, Idle);
        }

        internal static bool CancelPendingCapture()
        {
            return Interlocked.CompareExchange(ref _state, Idle, AwaitingTransfer) == AwaitingTransfer;
        }
    }
}
