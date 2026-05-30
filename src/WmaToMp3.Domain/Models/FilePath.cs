using ErrorOr;

namespace WmaToMp3.Domain.Models;

public readonly record struct FilePath
{
    public string Value { get; }

    private FilePath(string value) => Value = value;

    public static ErrorOr<FilePath> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Error.Validation(
                code: "FilePath.Empty",
                description: "File path must not be null, empty, or whitespace.");

        return new FilePath(value);
    }

    public override string ToString() => Value;
}
