using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using UserManagement.Application.Common.Interfaces;
using UserManagement.Application.Services;

namespace UserManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        
        // Remove MediatR: services.AddMediatR(...)
        
        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<IUserService, UserService>();

        return services;
    }
}
