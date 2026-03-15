using Microsoft.Extensions.DependencyInjection;
using StrategyPatternDemo.Services;

namespace StrategyPatternDemo.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddShippingStrategies(this IServiceCollection services)
        {
            services.AddHttpClient("UPS", client =>
            {
                client.BaseAddress = new Uri("https://api.ups.com/");
                client.DefaultRequestHeaders.Add("User-Agent", "StrategyPatternDemo");
            });

            services.AddHttpClient("FedEx", client =>
            {
                client.BaseAddress = new Uri("https://api.fedex.com/");
                client.DefaultRequestHeaders.Add("User-Agent", "StrategyPatternDemo");
            });

            // 注册所有策略
            services.AddScoped<IShippingStrategy, UpsShippingStrategy>();
            services.AddScoped<IShippingStrategy, FedExShippingStrategy>();
            services.AddScoped<IShippingStrategy, UspsShippingStrategy>();
            services.AddScoped<IShippingStrategy, DhlShippingStrategy>();

            // 注册处理器
            services.AddScoped<OrderProcessor>();
            services.AddScoped<OrderProcessorRefactored>();

            return services;
        }
    }
}
