# DSLR-Based Automated Face Image Capture System

Capstone project for guided face-image collection with compatible Canon cameras and Canon EDSDK.

Development follows the project Gantt chart through small, reviewable pull requests. PR #1 establishes camera detection, an EDSDK session, camera properties, and live view.

## Current capture behavior

PR #2 adds a **Take Photo** control. Each photo is transferred to the PC and saved in `%LOCALAPPDATA%\FaceCapture\Downloads` by default. This application-owned location avoids protected user folders.

## Starting a session with a barcode

The application now opens at **Scan Barcode to Start Session**, even when the Canon camera is not connected. Most USB barcode scanners work as a keyboard: scan the subject barcode and the scanner's Enter or Tab suffix starts the session. The accepted barcode is shown on the live-view screen for that session.

After a successful scan, Face Capture checks for the Canon camera. If it is not ready, the app keeps the accepted session barcode and shows a **Retry Camera Connection** button rather than closing the application. Barcode values are used only for the active session at this stage; photo naming and subject-folder organization will be added in a later phase.

## Guided captures

Each active session guides the operator and subject through six required captures in order: **Frontal View**, **Left Profile**, **Right Profile**, then the same sequence a second time. The on-screen text and a spoken Windows voice prompt advance only after a photo has downloaded successfully and identify whether it is image 1 or 2 for that view. After the sixth image, the capture control is disabled until the operator cancels the completed session and scans the next barcode.

Each session creates a subject folder directly inside the selected storage folder: `<storage folder>\<subjectID>\`. Captured images use the active barcode and guide step in their filenames: `subjectID_Front[1].jpg`, `subjectID_Left[1].jpg`, `subjectID_Right[1].jpg`, followed by the corresponding `[2]` files. For example, a session with barcode `ABC123` saves its first frontal image as `<storage folder>\ABC123\ABC123_Front[1].jpg`. If a file with that exact name already exists in that subject's folder, Face Capture adds a suffix to preserve the existing image.

## Storage folder

Use **Change Storage Folder** in the app to select a writable location for captured photos. Face Capture remembers the selected folder for future sessions, creates the active subject's folder there, and verifies that it can write there before accepting the change.

## Camera connection recovery

If the camera is unplugged, turned off, or turns off automatically during live view, the status changes to **CAMERA DISCONNECTED** and image capture is disabled. Reconnect or turn on the camera, then select **Reconnect Camera**. Face Capture reopens the camera session for the same barcode without restarting the application and preserves the completed capture count for that subject.
