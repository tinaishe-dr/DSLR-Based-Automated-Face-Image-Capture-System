using System;
using System.IO;

namespace CameraControl
{
    // PR #2 keeps a simple, application-owned download location. Subject folders
    // and biometric file naming are deliberately introduced in a later PR.
    internal static class CaptureStorage
    {
        private static readonly object SyncRoot = new object();
        private static string _lastDownloadedPath = string.Empty;

        internal static string DownloadFolder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FaceCapture",
                    "Downloads");
            }
        }

        internal static string LastDownloadedPath
        {
            get
            {
                lock (SyncRoot)
                {
                    return _lastDownloadedPath;
                }
            }
        }

        internal static string ReserveDestinationPath(string cameraFileName)
        {
            Directory.CreateDirectory(DownloadFolder);

            string safeFileName = Path.GetFileName(cameraFileName);
            if (string.IsNullOrWhiteSpace(safeFileName))
            {
                safeFileName = "camera-image.jpg";
            }

            string name = Path.GetFileNameWithoutExtension(safeFileName);
            string extension = Path.GetExtension(safeFileName);
            string candidate = Path.Combine(DownloadFolder, safeFileName);
            int suffix = 1;

            while (File.Exists(candidate))
            {
                candidate = Path.Combine(DownloadFolder, name + "-" + suffix + extension);
                suffix++;
            }

            return candidate;
        }

        internal static void SetLastDownloadedPath(string path)
        {
            lock (SyncRoot)
            {
                _lastDownloadedPath = path ?? string.Empty;
            }
        }
    }
}
