using System;
using System.Speech.Synthesis;

namespace CameraControl
{
    // Keeps speech optional: a missing Windows voice or audio device must not
    // prevent an operator from completing a capture session.
    internal sealed class CaptureVoicePrompts : IDisposable
    {
        private SpeechSynthesizer _speaker;

        internal CaptureVoicePrompts()
        {
            try
            {
                _speaker = new SpeechSynthesizer();
                _speaker.Rate = -1;
                _speaker.Volume = 100;
            }
            catch (Exception)
            {
                _speaker = null;
            }
        }

        internal void Speak(string text)
        {
            if (_speaker == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            try
            {
                _speaker.SpeakAsyncCancelAll();
                _speaker.SpeakAsync(text);
            }
            catch (Exception)
            {
                // Text guidance remains available if speech cannot start.
            }
        }

        internal void Stop()
        {
            if (_speaker == null)
            {
                return;
            }

            try
            {
                _speaker.SpeakAsyncCancelAll();
            }
            catch (Exception)
            {
                // The session can close even if the audio device was removed.
            }
        }

        public void Dispose()
        {
            if (_speaker == null)
            {
                return;
            }

            SpeechSynthesizer speaker = _speaker;
            _speaker = null;

            try
            {
                speaker.SpeakAsyncCancelAll();
                speaker.Dispose();
            }
            catch (Exception)
            {
                // Closing the session must not depend on the audio device.
            }
        }
    }
}
