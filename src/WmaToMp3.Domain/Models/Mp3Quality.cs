using ErrorOr;

namespace WmaToMp3.Domain.Models;

public readonly record struct Mp3Quality
{
    private static readonly int[] AllowedBitrates = [128, 192, 256, 320];

    public int BitrateKbps { get; }

    private Mp3Quality(int bitrateKbps) => BitrateKbps = bitrateKbps;

    public static ErrorOr<Mp3Quality> Create(int bitrateKbps)
    {
        if (!AllowedBitrates.Contains(bitrateKbps))
            return Error.Validation(
                code: "Mp3Quality.InvalidBitrate",
                description: $"Bitrate must be one of: {string.Join(", ", AllowedBitrates)}. Got: {bitrateKbps}.");

        return new Mp3Quality(bitrateKbps);
    }

    public static Mp3Quality Default => new(192);
}
