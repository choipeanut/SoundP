using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Enums;
using SoundFlow.Providers;
using SoundFlow.Structs;

namespace Pulseboard.waveform;

public sealed class WaveformService
{
    private static readonly AudioFormat PreviewFormat = new()
    {
        Format = SampleFormat.F32,
        Channels = 2,
        Layout = ChannelLayout.Stereo,
        SampleRate = 48000
    };

    public float[] BuildPeaks(string filePath, int points = 512)
    {
        if (!File.Exists(filePath) || points <= 0)
        {
            return [];
        }

        try
        {
            using var engine = new MiniAudioEngine();
            engine.RegisterCodecFactory(new FFmpegCodecFactory());
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var provider = new AssetDataProvider(engine, PreviewFormat, stream);
            var samples = ReadAllSamples(provider);
            if (samples.Length == 0)
            {
                return [];
            }

            var samplesPerPoint = Math.Max(1, samples.Length / points);
            var peaks = new float[points];
            for (var i = 0; i < points; i++)
            {
                var start = i * samplesPerPoint;
                if (start >= samples.Length)
                {
                    break;
                }

                var end = Math.Min(samples.Length, start + samplesPerPoint);
                float peak = 0;
                for (var sampleIndex = start; sampleIndex < end; sampleIndex++)
                {
                    peak = Math.Max(peak, Math.Abs(samples[sampleIndex]));
                }

                peaks[i] = peak;
            }

            return peaks;
        }
        catch
        {
            return [];
        }
    }

    private static float[] ReadAllSamples(AssetDataProvider provider)
    {
        var buffer = new float[PreviewFormat.SampleRate * PreviewFormat.Channels / 2];
        var data = new List<float>(provider.Length > 0 ? provider.Length : buffer.Length * 4);
        int read;
        while ((read = provider.ReadBytes(buffer)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                data.Add(buffer[i]);
            }
        }

        return data.ToArray();
    }
}
