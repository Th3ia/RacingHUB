using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace RacingHUB.Desktop.Services;

/// <summary>
/// Plays a tiny, pleasant two-tone notification chime in memory using Win32 winmm.dll (PlaySoundW)
/// without blocking the UI or loading heavy audio frameworks.
/// </summary>
public static class LaunchSoundPlayer
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    private static readonly Lazy<IntPtr> ChimeBufferPtr = new(AllocateChimeWavBuffer);

    public static void PlaySuccessChime()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            PlayWindowsChime();
        }
        catch
        {
            // Audio device or driver unavailable; never interrupt the simulator workflow.
        }
    }

    [SupportedOSPlatform("windows")]
    private static void PlayWindowsChime()
    {
        IntPtr buffer = ChimeBufferPtr.Value;
        if (buffer == IntPtr.Zero)
        {
            return;
        }

        _ = NativeMethods.PlaySoundW(buffer, IntPtr.Zero, SndMemory | SndAsync | SndNoDefault);
    }

    private static IntPtr AllocateChimeWavBuffer()
    {
        byte[] wav = BuildTwoToneChimeWav();
        IntPtr ptr = Marshal.AllocHGlobal(wav.Length);
        Marshal.Copy(wav, 0, ptr, wav.Length);
        return ptr;
    }

    /// <summary>
    /// Generates a soft ~190 ms two-note chime (D5 -> A5) as a 22.05 kHz 16-bit mono PCM WAV (~8.5 KB).
    /// </summary>
    private static byte[] BuildTwoToneChimeWav()
    {
        const int sampleRate = 22050;
        const int note1Samples = (int)(sampleRate * 0.085); // 85 ms
        const int note2Samples = (int)(sampleRate * 0.115); // 115 ms
        const int totalSamples = note1Samples + note2Samples;
        const int dataSize = totalSamples * 2;
        const double amplitude = 3200.0; // Gentle volume (~10% of 16-bit max)

        var wav = new byte[44 + dataSize];
        using var ms = new MemoryStream(wav);
        using var writer = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);

        // RIFF header
        writer.Write("RIFF"u8);
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8);

        // fmt chunk
        writer.Write("fmt "u8);
        writer.Write(16);          // PCM chunk size
        writer.Write((short)1);    // PCM format
        writer.Write((short)1);    // Mono
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2); // Byte rate
        writer.Write((short)2);    // Block align
        writer.Write((short)16);   // Bits per sample

        // data chunk
        writer.Write("data"u8);
        writer.Write(dataSize);

        WriteTone(writer, 587.33, note1Samples, sampleRate, amplitude); // D5
        WriteTone(writer, 880.00, note2Samples, sampleRate, amplitude); // A5

        return wav;
    }

    private static void WriteTone(BinaryWriter writer, double frequencyHz, int sampleCount, int sampleRate, double amplitude)
    {
        int fadeInSamples = Math.Min(120, sampleCount / 6);
        for (int i = 0; i < sampleCount; i++)
        {
            double t = (double)i / sampleRate;
            double progress = (double)i / sampleCount;

            double attack = i < fadeInSamples ? (double)i / fadeInSamples : 1.0;
            double decay = Math.Pow(1.0 - progress, 1.8);
            double sampleValue = Math.Sin(2.0 * Math.PI * frequencyHz * t) * amplitude * attack * decay;

            writer.Write((short)Math.Clamp(sampleValue, short.MinValue, short.MaxValue));
        }
    }

    private static class NativeMethods
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PlaySoundW(IntPtr pszSound, IntPtr hmod, uint fdwSound);
    }
}
