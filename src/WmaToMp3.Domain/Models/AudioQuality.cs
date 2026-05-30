namespace WmaToMp3.Domain.Models;

/// <summary>
/// Sealed discriminated union base type for format-specific quality settings.
/// </summary>
public abstract record AudioQuality;

/// <summary>MP3 quality wrapper — used when Format == AudioFormat.Mp3.</summary>
public sealed record Mp3AudioQuality(Mp3Quality Value) : AudioQuality;

/// <summary>FLAC quality wrapper — used when Format == AudioFormat.Flac.</summary>
public sealed record FlacAudioQuality(FlacQuality Value) : AudioQuality;
