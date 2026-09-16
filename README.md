# DSLR-Based Automated Face Image Capture System

Capstone project for guided face-image collection with a Canon EOS 70D and Canon EDSDK.

Development follows the project Gantt chart through small, reviewable pull requests. PR #1 establishes camera detection, an EDSDK session, camera properties, and live view.

## Current capture behavior

PR #2 adds a **Take Photo** control. Each photo is transferred to the PC and saved in `%LOCALAPPDATA%\FaceCapture\Downloads`. This application-owned location avoids protected user folders while subject-specific folders and biometric image naming are still pending a later PR.

## Storage folder

Use **Change Storage Folder** in the app to select a writable location for captured photos. Face Capture remembers the selected folder for future sessions and verifies that it can write there before accepting the change.
