using System.Reflection;
using Cigas.AutoSync.Application.Behaviors;
using Cigas.AutoSync.Application.Features.ConfigManager.Commands;
using Cigas.AutoSync.Application.Features.Dashboard.Actions;
using Cigas.AutoSync.Application.Features.Dashboard.Statistics;
using Cigas.AutoSync.Application.Features.Gateway.Replies;
using Cigas.AutoSync.Application.Features.SyncApi.Batches;
using Cigas.AutoSync.Application.Services;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cigas.AutoSync.Application;

/// <summary>Registers the Application layer: handlers (with validation and logging decorators), validators and services.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SyncApiConfigurations>()
            .Bind(configuration.GetSection(SyncApiConfigurations.SectionName))
            .ValidateOnStart();

        Assembly assembly = typeof(DependencyInjection).Assembly;
        services.AddValidatorsFromAssembly(assembly, ServiceLifetime.Scoped, includeInternalTypes: true);
        services.AddHandlers(assembly);

        services.AddScoped<IAgentConfigurationService, AgentConfigurationService>();
        services.AddScoped<ISyncScheduleCalculator, SyncScheduleCalculator>();
        services.AddScoped<ICommandQueue, CommandQueue>();
        services.AddScoped<ICommandIssuer, CommandIssuer>();
        services.AddScoped<ICommandPayloadFactory, CommandPayloadFactory>();
        services.AddScoped<IAgentStatusTracker, AgentStatusTracker>();
        services.AddScoped<IAgentReplyRecorder, AgentReplyRecorder>();
        services.AddScoped<IAgentPinger, AgentPinger>();
        services.AddScoped<IOfficeScope, OfficeScope>();
        services.AddScoped<IDashboardActionRunner, DashboardActionRunner>();
        services.AddScoped<IStatisticsReader, StatisticsReader>();
        services.AddSingleton<IWorkingHours, WorkingHours>();
        services.AddSingleton<IContentHashCalculator, ContentHashCalculator>();

        return services;
    }

    /// <summary>
    /// Registers every command and query handler, wrapped as Logging(Validation(handler)).
    /// This replaces a mediator library: endpoints inject the handler interface directly.
    /// </summary>
    private static void AddHandlers(this IServiceCollection services, Assembly assembly)
    {
        var decorators = new Dictionary<Type, (Type Validation, Type Logging)>
        {
            [typeof(ICommandHandler<,>)] = (typeof(ValidationDecorators.CommandHandler<,>), typeof(LoggingDecorators.CommandHandler<,>)),
            [typeof(ICommandHandler<>)] = (typeof(ValidationDecorators.CommandBaseHandler<>), typeof(LoggingDecorators.CommandBaseHandler<>)),
            [typeof(IQueryHandler<,>)] = (typeof(ValidationDecorators.QueryHandler<,>), typeof(LoggingDecorators.QueryHandler<,>))
        };

        IEnumerable<Type> handlerTypes = assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false })
            .Where(t => !t.IsNested || t.DeclaringType != typeof(ValidationDecorators) && t.DeclaringType != typeof(LoggingDecorators));

        foreach (Type implementation in handlerTypes)
        {
            foreach (Type contract in implementation.GetInterfaces().Where(i => i.IsGenericType && decorators.ContainsKey(i.GetGenericTypeDefinition())))
            {
                (Type validation, Type logging) = decorators[contract.GetGenericTypeDefinition()];
                Type[] arguments = contract.GetGenericArguments();
                Type validationType = validation.MakeGenericType(arguments);
                Type loggingType = logging.MakeGenericType(arguments);

                services.AddScoped(implementation);
                services.AddScoped(contract, provider =>
                {
                    object inner = provider.GetRequiredService(implementation);
                    object validated = ActivatorUtilities.CreateInstance(provider, validationType, inner);
                    return ActivatorUtilities.CreateInstance(provider, loggingType, validated);
                });
            }
        }
    }
}
