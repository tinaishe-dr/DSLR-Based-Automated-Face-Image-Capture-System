using System;
using System.IO;
using System.Text;

namespace CameraControl
{
    // Stores each active capture destination until Canon EDSDK delivers the image.
    internal static class CaptureStorage
    {
        private static readonly object SyncRoot = new object();
        private const string ApplicationFolderName = "FaceCapture";
        private const string StorageLocationFileName = "storage-location.txt";
        private static string _lastDownloadedPath = string.Empty;
        private static string _downloadFolder = LoadDownloadFolder();
        private static string _pendingCaptureFileName = string.Empty;
        private static string _pendingCaptureFolder = string.Empty;
        private static bool _pendingReplaceExistingFile;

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

        internal static string PrepareDestinationFileName(string subjectId, string view, int occurrence, bool replaceExistingFile)
        {
            string safeSubjectId = MakeSafeFileNamePart(subjectId, "subject");
            string safeView = MakeSafeFileNamePart(view, "View");
            int safeOccurrence = occurrence < 1 ? 1 : occurrence;
            string fileName = safeSubjectId + "_" + safeView + "[" + safeOccurrence + "].jpg";
            string subjectFolder = GetSubjectFolder(subjectId);

            Directory.CreateDirectory(subjectFolder);

            lock (SyncRoot)
            {
                _pendingCaptureFileName = fileName;
                _pendingCaptureFolder = subjectFolder;
                _pendingReplaceExistingFile = replaceExistingFile;
            }

            return fileName;
        }

        internal static bool TryEnsureSubjectFolder(string subjectId, out string subjectFolder, out string errorMessage)
        {
            subjectFolder = string.Empty;
            errorMessage = string.Empty;

            try
            {
                subjectFolder = GetSubjectFolder(subjectId);
                Directory.CreateDirectory(subjectFolder);
                VerifyWriteAccess(subjectFolder);
                return true;
            }
            catch (Exception)
            {
                errorMessage = "Face Capture cannot create a folder for this subject. Choose another writable storage location and try again.";
                return false;
            }
        }

        internal static string GetSubjectFolder(string subjectId)
        {
            string safeSubjectId = MakeSafeFileNamePart(subjectId, "subject");
            return Path.Combine(DownloadFolder, safeSubjectId);
        }

        internal static bool SubjectFolderExists(string subjectId)
        {
            return Directory.Exists(GetSubjectFolder(subjectId));
        }

        internal static bool TryOverrideSubjectFolder(string subjectId, out string subjectFolder, out string errorMessage)
        {
            subjectFolder = string.Empty;
            errorMessage = string.Empty;

            try
            {
                subjectFolder = GetSubjectFolder(subjectId);
                Directory.CreateDirectory(subjectFolder);

                foreach (string filePath in Directory.GetFiles(subjectFolder))
                {
                    string extension = Path.GetExtension(filePath);
                    if (string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(filePath);
                    }
                }

                VerifyWriteAccess(subjectFolder);
                return true;
            }
            catch (Exception)
            {
                errorMessage = "Face Capture cannot replace the existing images for this subject. Close any open image files or choose another storage location.";
                return false;
            }
        }

        internal static void ClearPendingDestinationFileName()
        {
            lock (SyncRoot)
            {
                _pendingCaptureFileName = string.Empty;
                _pendingCaptureFolder = string.Empty;
                _pendingReplaceExistingFile = false;
            }
        }

        internal static string ReserveDestinationPath(string cameraFileName)
        {
            string fileName;
            string destinationFolder;
            bool replaceExistingFile;
            lock (SyncRoot)
            {
                fileName = _pendingCaptureFileName;
                destinationFolder = _pendingCaptureFolder;
                replaceExistingFile = _pendingReplaceExistingFile;
                _pendingCaptureFileName = string.Empty;
                _pendingCaptureFolder = string.Empty;
                _pendingReplaceExistingFile = false;
            }

            if (string.IsNullOrWhiteSpace(destinationFolder))
            {
                destinationFolder = DownloadFolder;
            }

            Directory.CreateDirectory(destinationFolder);

            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = Path.GetFileName(cameraFileName);
            }
            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = "camera-image.jpg";
            }

            string name = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = ".jpg";
            }

            string candidate = Path.Combine(destinationFolder, name + extension);
            int suffix = 1;

            while (!replaceExistingFile && File.Exists(candidate))
            {
                candidate = Path.Combine(destinationFolder, name + "-" + suffix + extension);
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

        private static string MakeSafeFileNamePart(string value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            char[] invalidCharacters = Path.GetInvalidFileNameChars();
            StringBuilder safeValue = new StringBuilder();
            string trimmedValue = value.Trim();

            for (int index = 0; index < trimmedValue.Length; index++)
            {
                char character = trimmedValue[index];
                safeValue.Append(Array.IndexOf(invalidCharacters, character) >= 0 || char.IsControl(character) ? '_' : character);
            }

            string result = safeValue.ToString().Trim().Trim('.');
            return string.IsNullOrWhiteSpace(result) ? fallback : result;
        }
    }
}
