using System;

namespace ClaudeLab
{
    /// <summary>
    /// Guesses whether a Hold to talk recording was cut off: whether the student was still talking when they let go.
    /// It compares how loud the last 60 ms are with the quiet and loud parts of the whole recording.
    /// Plain C# with no Unity types, so it can be tested outside Unity.
    /// </summary>
    public static class SpeechEnd
    {
        const float FrameSeconds = 0.03f;
        const float TailSeconds = 0.06f;
        const float MinSpeechLevel = 0.01f;   // quieter than this overall: no clear speech to judge
        // A tail frame counts as speech above noise + 10% of the way to speech level, and every tail frame must
        // count, so a word that has nearly faded out when they let go doesn't. Tuned on espeak-ng clips; see the commit that added this file.
        const float TailShare = 0.1f;

        /// <summary>True if the recording seems to end while the student was still speaking.</summary>
        /// <param name="samples">Interleaved samples from -1 to 1, as AudioClip.GetData returns them.</param>
        public static bool EndsMidSpeech(float[] samples, int channels, int rate)
        {
            if (samples == null || channels < 1 || rate < 1) return false;
            int frameLength = Math.Max(1, (int)(rate * FrameSeconds));
            int frames = samples.Length / channels / frameLength;
            int tailFrames = Math.Max(1, (int)Math.Round(TailSeconds / FrameSeconds));
            if (frames < 10) return false; // under 0.3 s: too short to tell speech from silence

            var rms = new float[frames];
            for (int f = 0; f < frames; f++)
            {
                double sum = 0;
                int start = f * frameLength * channels;
                int count = frameLength * channels;
                for (int i = 0; i < count; i++)
                {
                    float s = samples[start + i];
                    sum += s * s;
                }
                rms[f] = (float)Math.Sqrt(sum / count);
            }

            var sorted = (float[])rms.Clone();
            Array.Sort(sorted);
            float noise = sorted[(int)(frames * 0.2f)];
            float speech = sorted[Math.Min(frames - 1, (int)(frames * 0.9f))];
            if (speech < MinSpeechLevel || speech < noise * 3f) return false;

            float threshold = noise + TailShare * (speech - noise);
            int loud = 0;
            for (int f = frames - tailFrames; f < frames; f++)
                if (rms[f] > threshold) loud++;
            return loud == tailFrames;
        }
    }
}
