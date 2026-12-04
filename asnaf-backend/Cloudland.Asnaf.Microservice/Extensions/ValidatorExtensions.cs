using System.Reflection;
using FluentValidation;

namespace Cloudland.Asnaf.Microservice.Extensions;

public static class ValidatorExtensions
{
    public static IServiceCollection AddAssemblyValidators(this IServiceCollection services, Assembly assembly)
    {
        var validatorOpenGenericType = typeof(IValidator<>);

        var validatorTypes = assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var type in validatorTypes)
        {
            var interfaces = type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == validatorOpenGenericType);

            foreach (var validatorInterface in interfaces)
            {
                services.AddTransient(validatorInterface, type);
            }
        }

        return services;
    }
}

