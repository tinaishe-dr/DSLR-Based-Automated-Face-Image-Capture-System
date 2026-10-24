# DSLR-Based Automated Face Image Capture System

A capstone project for collecting biometric face images using a compatible Canon DSLR camera. The Windows desktop application guides an operator through a six-image session, reviews image quality with OFIQ, and organizes accepted photographs by subject ID.

## Features

- Canon camera detection, live preview, and remote photo capture through Canon EDSDK.
- Barcode-based subject identification using a USB scanner with keyboard input.
- Six guided captures: front, left profile, and right profile, repeated twice.
- On-screen instructions and spoken Windows voice prompts.
- OFIQ image-quality review before saving, with individual photo retakes.
- Subject-specific JPEG folders and filenames, with a remembered storage location.
- Camera reconnection that preserves the active subject and capture progress.

## Requirements

- 64-bit Windows with .NET Framework 4.8.
- A Canon camera compatible with the installed EDSDK, connected by USB.
- Canon native libraries: `EDSDK.dll` and `EdsImage.dll`.
- OFIQ runtime, DLLs, and model files for quality assessment.
- A writable folder for captured images; a USB barcode scanner is optional.
- For development: Visual Studio with .NET desktop development tools, the .NET Framework 4.8 targeting pack, and the Canon EDSDK C# sample source.

The application is written in C# using Windows Forms and builds for x64.

## Setup

1. Open `FaceCapture.sln` in Visual Studio.
2. In `FaceCapture.csproj`, configure `SampleProjectRoot` to point to the Canon C# CameraControl sample folder and `CanonSdkRoot` to the EDSDK folder containing `EDSDK_64`. The existing fallback paths are specific to the original development computer.
3. Place the OFIQ runtime in an `OFIQRuntime` folder inside the project, including `OFIQSampleApp.exe`, its DLLs, and required model files.
4. Build using **Release | x64**. The build copies the Canon libraries and OFIQ runtime into the output directory, along with the project's OFIQ configuration files.
5. Run `bin\Release\FaceCapture.exe`.

When distributing the application, include the Canon native libraries and the complete generated `OFIQ` folder alongside `FaceCapture.exe`. OFIQ runtime and model files are not included in Git.

## Usage

1. Launch the application. Use **Change Storage Folder** if needed; the default is `%LOCALAPPDATA%\FaceCapture\Downloads`.
2. Scan or enter a subject barcode. A scanner's Enter or Tab suffix starts the session.
3. Connect and power on the camera. If it is unavailable, select **Retry Camera Connection** after reconnecting it.
4. Follow the prompts for front, left profile, and right profile, then repeat the sequence. Select **Take Photo** for each view.
5. Review the image and OFIQ results. Select **Save Photo** to accept it or **Retake Photo** to repeat the view. The guide advances after acceptance.
6. After six accepted images, cancel the completed session and scan the next subject's barcode. Use **Retake Photo** to replace an individual completed capture when needed.

Images are saved as `<storage folder>\<subjectID>\<subjectID>_Front[1].jpg`, with corresponding `Left`, `Right`, and `[2]` filenames. Retakes replace the selected image. If a subject folder already exists, the application asks before clearing its existing JPG images for a replacement session.

Frontal quality review includes head pitch, eye openness, mean luminance, and dynamic range. Profile review omits eye openness. The application displays metric values, 0–100 quality scores, and processing times; the operator makes the acceptance decision, with no automatic quality threshold currently applied.

If the camera disconnects during capture, reconnect or power it on and select **Reconnect Camera** to continue the same session.
