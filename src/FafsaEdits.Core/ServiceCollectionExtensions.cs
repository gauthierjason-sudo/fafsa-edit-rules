using FafsaEdits.Core.Engine;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FafsaEdits.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the rule engine, its settings, and every <see cref="IEditRule"/> in this assembly.
    /// Adding a rule needs no change here: new rule classes are found automatically.
    /// </summary>
    public static IServiceCollection AddEditRules(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EditRulesOptions>(configuration.GetSection(EditRulesOptions.SectionName));
        services.AddSingleton(TimeProvider.System);

        foreach (var ruleType in DiscoverRuleTypes())
        {
            services.AddSingleton(typeof(IEditRule), ruleType);
        }

        services.AddSingleton<EditRuleEngine>();
        return services;
    }

    public static IEnumerable<Type> DiscoverRuleTypes() =>
        typeof(IEditRule).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEditRule).IsAssignableFrom(t))
            .OrderBy(t => t.Name, StringComparer.Ordinal);
}
