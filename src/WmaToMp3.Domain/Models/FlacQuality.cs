using ErrorOr;

namespace WmaToMp3.Domain.Models;

public readonly record struct FlacQuality
{
    private static readonly int[] AllowedSampleRates = [44100, 48000, 96000];
    private static readonly int[] AllowedBitDepths = [16, 24];

    public int? SampleRateHz { get; }
    public int? BitDepth { get; }

    private FlacQuality(int? sampleRateHz, int? bitDepth)
    {
        SampleRateHz = sampleRateHz;
        BitDepth = bitDepth;
    }

    public static ErrorOr<FlacQuality> Create(int? sampleRateHz, int? bitDepth)
    {
        if (sampleRateHz.HasValue && !AllowedSampleRates.Contains(sampleRateHz.Value))
            return Error.Validation(
                code: "FlacQuality.InvalidSampleRate",
                description: $"Sample rate must be one of: {string.Join(", ", AllowedSampleRates)}. Got: {sampleRateHz}.");

        if (bitDepth.HasValue && !AllowedBitDepths.Contains(bitDepth.Value))
            return Error.Validation(
                code: "FlacQuality.InvalidBitDepth",
                description: $"Bit depth must be one of: {string.Join(", ", AllowedBitDepths)}. Got: {bitDepth}.");

        return new FlacQuality(sampleRateHz, bitDepth);
    }

    public static FlacQuality PreserveSource => new(null, null);
}
