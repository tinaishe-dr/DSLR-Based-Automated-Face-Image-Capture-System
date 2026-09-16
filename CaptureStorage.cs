using System;
using System.IO;

namespace CameraControl
{
    // PR #2 keeps a simple, application-owned download location. Subject folders
    // and biometric file naming are deliberately introduced in a later PR.
    internal static class CaptureStorage
    {
        private static readonly object SyncRoot = new object();
        private const string ApplicationFolderName = "FaceCapture";
        private const string StorageLocationFileName = "storage-location.txt";
        private static string _lastDownloadedPath = string.Empty;
        private static string _downloadFolder = LoadDownloadFolder();

        internal static string DownloadFolder
        {
            get
            {
                lock (SyncRoot)
                {
                    return _downloadFolder;
                }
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

        internal static bool TrySetDownloadFolder(string folder, out string configuredFolder, out string errorMessage)
        {
            configuredFolder = string.Empty;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(folder))
            {
                errorMessage = "Choose a folder for the captured photos.";
                return false;
            }

            try
            {
                string fullPath = Path.GetFullPath(folder.Trim());
                Directory.CreateDirectory(fullPath);
                VerifyWriteAccess(fullPath);

                Directory.CreateDirectory(ApplicationDataFolder);
                File.WriteAllText(StorageLocationFilePath, fullPath);

                lock (SyncRoot)
                {
                    _downloadFolder = fullPath;
                }

                configuredFolder = fullPath;
                return true;
            }
            catch (Exception)
            {
                errorMessage = "Face Capture cannot save photos in that folder. Choose another location that you can write to.";
                return false;
            }
        }

        internal static void SetLastDownloadedPath(string path)
        {
            lock (SyncRoot)
            {
                _lastDownloadedPath = path ?? string.Empty;
            }
        }

        private static string DefaultDownloadFolder
        {
            get
            {
                return Path.Combine(ApplicationDataFolder, "Downloads");
            }
        }

        private static string ApplicationDataFolder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    ApplicationFolderName);
            }
        }

        private static string StorageLocationFilePath
        {
            get
            {
                return Path.Combine(ApplicationDataFolder, StorageLocationFileName);
            }
        }

        private static string LoadDownloadFolder()
        {
            try
            {
                if (File.Exists(StorageLocationFilePath))
                {
                    string savedPath = File.ReadAllText(StorageLocationFilePath).Trim();
                    if (!string.IsNullOrWhiteSpace(savedPath))
                    {
                        return Path.GetFullPath(savedPath);
                    }
                }
            }
            catch (Exception)
            {
                // Fall back to the application-owned storage location below.
            }

            return DefaultDownloadFolder;
        }

        private static void VerifyWriteAccess(string folder)
        {
            string probePath = Path.Combine(folder, ".face-capture-write-test-" + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                using (new FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                }
            }
            finally
            {
                if (File.Exists(probePath))
                {
                    File.Delete(probePath);
                }
            }
        }
    }
}
