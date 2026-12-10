using MyKids.Api.Features.Auth;
using MyKids.Api.Features.Orders;
using MyKids.Api.Features.Payments;
using MyKids.Api.Features.Products;

namespace MyKids.Api.Infrastructure.Extensions;

public static class FeatureExtensions
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<ProductService>();
        services.AddScoped<OrderService>();
        services.AddScoped<PaymentService>();

        return services;
    }
}
