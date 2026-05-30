using Microsoft.Extensions.DependencyInjection;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Infrastructure.Audio;
using WmaToMp3.Infrastructure.FileSystem;

namespace WmaToMp3.Infrastructure.DependencyInjection;

public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IEncoderAvailabilityChecker, FfmpegEncoderAvailabilityChecker>();
        services.AddSingleton<IAudioFileScanner, LocalAudioFileScanner>();
        services.AddSingleton<ITagReader, TagLibTagReader>();
        services.AddSingleton<ITagWriter, TagLibTagWriter>();
        services.AddSingleton<IAudioConverter, FfmpegAudioConverter>();
        services.AddSingleton<IFileExistenceChecker, LocalFileExistenceChecker>();
        return services;
    }
}
