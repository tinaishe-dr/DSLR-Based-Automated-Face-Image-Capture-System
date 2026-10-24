using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace CameraControl
{
    internal sealed class OfiqMetric
    {
        internal OfiqMetric(string name, double? nativeValue, double? qualityScore)
        {
            Name = name;
            NativeValue = nativeValue;
            QualityScore = qualityScore;
        }

        internal string Name { get; private set; }
        internal double? NativeValue { get; private set; }
        internal double? QualityScore { get; private set; }
    }

    internal sealed class OfiqQualityResult
    {
        internal OfiqQualityResult(
            bool isAvailable,
            string errorMessage,
            int assessmentMilliseconds,
            int totalMilliseconds,
            OfiqMetric[] metrics)
        {
            IsAvailable = isAvailable;
            ErrorMessage = errorMessage ?? string.Empty;
            AssessmentMilliseconds = assessmentMilliseconds;
            TotalMilliseconds = totalMilliseconds;
            Metrics = metrics ?? new OfiqMetric[0];
        }

        internal bool IsAvailable { get; private set; }
        internal string ErrorMessage { get; private set; }
        internal int AssessmentMilliseconds { get; private set; }
        internal int TotalMilliseconds { get; private set; }
        internal OfiqMetric[] Metrics { get; private set; }
    }

    // OFIQ's official Windows package ships a command-line sample application.
    // Keeping it out of the UI process makes an unavailable or failed quality
    // check recoverable and lets the desktop app remain a standard .NET build.
    internal static class OfiqQualityService
    {
        private const int ProcessTimeoutMilliseconds = 120000;

        internal static OfiqQualityResult Assess(string imagePath, bool includeEyeOpenness)
        {
            Stopwatch timer = Stopwatch.StartNew();

            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                return Unavailable("The downloaded image could not be found.", timer);
            }

            string applicationDirectory = Path.GetDirectoryName(typeof(OfiqQualityService).Assembly.Location);
            string runtimeDirectory = Path.Combine(applicationDirectory, "OFIQ");
            string executablePath = Path.Combine(runtimeDirectory, "OFIQSampleApp.exe");
            string configurationFileName = includeEyeOpenness
                ? "ofiq_four_measures.jaxn"
                : "ofiq_profile_measures.jaxn";
            string configurationPath = Path.Combine(runtimeDirectory, "data", configurationFileName);

            if (!File.Exists(executablePath) || !File.Exists(configurationPath))
            {
                return Unavailable(
                    "OFIQ quality support is not installed with this copy of Face Capture.",
                    timer);
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    Arguments = "-c " + Quote(configurationPath) + " -i " + Quote(imagePath),
                    WorkingDirectory = runtimeDirectory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return Unavailable("OFIQ could not be started.", timer);
                    }

                    if (!process.WaitForExit(ProcessTimeoutMilliseconds))
                    {
                        process.Kill();
                        return Unavailable("OFIQ did not finish checking this image within two minutes.", timer);
                    }

                    string standardOutput = process.StandardOutput.ReadToEnd();
                    string standardError = process.StandardError.ReadToEnd();

                    if (process.ExitCode != 0)
                    {
                        return Unavailable(
                            "OFIQ could not assess this image. " + GetShortError(standardError),
                            timer);
                    }

                    OfiqQualityResult parsedResult;
                    if (!TryParseOutput(standardOutput, timer.ElapsedMilliseconds, includeEyeOpenness, out parsedResult))
                    {
                        return Unavailable("OFIQ did not return the expected quality values for this image.", timer);
                    }

                    return parsedResult;
                }
            }
            catch (Exception)
            {
                return Unavailable("OFIQ could not run. Check that its runtime files and models are installed.", timer);
            }
        }

        private static bool TryParseOutput(string output, long totalMilliseconds, bool includeEyeOpenness, out OfiqQualityResult result)
        {
            result = null;

            if (string.IsNullOrWhiteSpace(output))
            {
                return false;
            }

            string[] lines = output.Replace("\r", string.Empty).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int headerIndex = -1;

            for (int index = 0; index < lines.Length; index++)
            {
                if (lines[index].StartsWith("Filename;", StringComparison.Ordinal))
                {
                    headerIndex = index;
                    break;
                }
            }

            if (headerIndex < 0 || headerIndex + 1 >= lines.Length)
            {
                return false;
            }

            string[] headers = lines[headerIndex].Split(';');
            string[] values = lines[headerIndex + 1].Split(';');
            Dictionary<string, string> resultValues = new Dictionary<string, string>(StringComparer.Ordinal);

            int count = Math.Min(headers.Length, values.Length);
            for (int index = 0; index < count; index++)
            {
                resultValues[headers[index]] = values[index];
            }

            OfiqMetric[] metrics;
            if (includeEyeOpenness)
            {
                metrics = new[]
                {
                    CreateMetric("HeadPosePitch", "HeadPosePitch", resultValues),
                    CreateMetric("EyeOpenness", "EyesOpen", resultValues),
                    CreateMetric("LuminanceMean", "LuminanceMean", resultValues),
                    CreateMetric("DynamicRange", "DynamicRange", resultValues)
                };
            }
            else
            {
                metrics = new[]
                {
                    CreateMetric("HeadPosePitch", "HeadPosePitch", resultValues),
                    CreateMetric("LuminanceMean", "LuminanceMean", resultValues),
                    CreateMetric("DynamicRange", "DynamicRange", resultValues)
                };
            }

            int assessmentMilliseconds;
            if (!TryReadWholeNumber(resultValues, "assessment_time_in_ms", out assessmentMilliseconds))
            {
                assessmentMilliseconds = -1;
            }

            result = new OfiqQualityResult(
                true,
                string.Empty,
                assessmentMilliseconds,
                SafeMilliseconds(totalMilliseconds),
                metrics);
            return true;
        }

        private static OfiqMetric CreateMetric(string displayName, string ofiqName, IDictionary<string, string> values)
        {
            double? nativeValue = ReadNumber(values, ofiqName);
            double? qualityScore = ReadNumber(values, ofiqName + ".scalar");
            return new OfiqMetric(displayName, nativeValue, qualityScore);
        }

        private static double? ReadNumber(IDictionary<string, string> values, string key)
        {
            string text;
            double value;

            if (!values.TryGetValue(key, out text) ||
                !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                double.IsNaN(value) ||
                double.IsInfinity(value))
            {
                return null;
            }

            return value;
        }

        private static bool TryReadWholeNumber(IDictionary<string, string> values, string key, out int value)
        {
            value = -1;
            double? number = ReadNumber(values, key);
            if (!number.HasValue)
            {
                return false;
            }

            value = SafeMilliseconds(number.Value);
            return true;
        }

        private static OfiqQualityResult Unavailable(string message, Stopwatch timer)
        {
            return new OfiqQualityResult(false, message, -1, SafeMilliseconds(timer.ElapsedMilliseconds), null);
        }

        private static int SafeMilliseconds(double value)
        {
            if (value < 0)
            {
                return -1;
            }

            return value > int.MaxValue ? int.MaxValue : (int)Math.Round(value);
        }

        private static string GetShortError(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
            {
                return "Check the installed OFIQ runtime files.";
            }

            string firstLine = error.Replace("\r", string.Empty).Split('\n')[0].Trim();
            return string.IsNullOrWhiteSpace(firstLine) ? "Check the installed OFIQ runtime files." : firstLine;
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }
}
