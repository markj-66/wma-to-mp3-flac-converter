using System.CommandLine.Builder;
using System.CommandLine.Parsing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Application.UseCases;
using WmaToMp3.Infrastructure.DependencyInjection;
using WmaToMp3.Presentation.Commands;
using WmaToMp3.Presentation.Output;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services =>
    {
        services.AddInfrastructure();
        services.AddSingleton<IProgressReporter, ConsoleProgressReporter>();
        services.AddSingleton<IBatchConvertUseCase, BatchConvertUseCase>();
    })
    .Build();

var command = ConvertCommand.Build(host.Services);
var parser = new CommandLineBuilder(command).UseDefaults().Build();
return await parser.InvokeAsync(args);
