using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Extensions;
using StrategyPatternDemo.Models;
using StrategyPatternDemo.Services;

class Program
{
    static async Task Main(string[] args)
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider();

        await DemonstrateBadDesignAsync(serviceProvider);
        Console.WriteLine("\n" + new string('-', 50) + "\n");
        await DemonstrateRefactoredDesignAsync(serviceProvider);

        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }

    static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(configure =>
        {
            configure.AddConsole();
            configure.SetMinimumLevel(LogLevel.Information);
        });

        services.AddShippingStrategies();
    }

    static async Task DemonstrateBadDesignAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogInformation("=== 演示糟糕的设计（巨大switch语句）===");

        var processor = services.GetRequiredService<OrderProcessor>();

        var orders = new[]
        {
            new Order
            {
                Id = 1,
                Weight = 5,
                DestinationCountry = "US",
                DestinationZipCode = "90210",
                IsExpress = false,
                CustomerName = "John Doe"
            },
            new Order
            {
                Id = 2,
                Weight = 15,
                DestinationCountry = "CA",
                DestinationZipCode = "M5V2T6",
                IsExpress = true,
                CustomerName = "Jane Smith"
            }
        };

        var providers = new[] { "UPS", "FEDEX", "USPS", "DHL" };

        logger.LogInformation("\n--- 处理所有订单和提供商组合 ---");

        foreach (var order in orders)
        {
            logger.LogInformation("\n处理订单 {OrderId} (发往: {Country})", order.Id, order.DestinationCountry);

            foreach (var provider in providers)
            {
                try
                {
                    var cost = await processor.ProcessShippingAsync(order, provider);
                    logger.LogInformation("  ✓ {Provider}: ${Cost:F2}", provider, cost);
                }
                catch (InvalidOperationException ex)
                {
                    // 这是预期的业务逻辑异常，用警告级别记录
                    logger.LogWarning("  ⚠ {Provider}: {Message}", provider, ex.Message);
                }
                catch (NotSupportedException ex)
                {
                    // 不支持的提供商
                    logger.LogWarning("  ⚠ {Provider}: {Message}", provider, ex.Message);
                }
                catch (Exception ex)
                {
                    // 其他意外异常
                    logger.LogError(ex, "  ✗ {Provider}: 意外错误", provider);
                }
            }
        }

        // 展示问题：为什么糟糕的设计难以维护
        logger.LogInformation("\n--- 糟糕设计的问题总结 ---");
        logger.LogInformation("1. OrderProcessor类太大，包含所有提供商的逻辑");
        logger.LogInformation("2. 添加新提供商需要修改OrderProcessor类");
        logger.LogInformation("3. 测试困难：不能单独测试每个提供商的逻辑");
        logger.LogInformation("4. 所有依赖都注入到主类中，即使某些提供商用不到");
    }

    static async Task DemonstrateRefactoredDesignAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogInformation("=== 演示重构后的设计（策略模式）===");

        var processor = services.GetRequiredService<OrderProcessorRefactored>();

        var orders = new[]
        {
            new Order
            {
                Id = 3,
                Weight = 5,
                DestinationCountry = "US",
                DestinationZipCode = "90210",
                IsExpress = false,
                CustomerName = "Alice Johnson"
            },
            new Order
            {
                Id = 4,
                Weight = 25,
                DestinationCountry = "DE",
                DestinationZipCode = "10115",
                IsExpress = true,
                CustomerName = "Bob Wilson"
            },
            new Order
            {
                Id = 5,
                Weight = 30,
                DestinationCountry = "UK",
                DestinationZipCode = "SW1A 1AA",
                IsExpress = false,
                CustomerName = "Charlie Brown"
            }
        };

        // 显示所有可用的提供商
        logger.LogInformation("\n所有可用的配送提供商: {Providers}", string.Join(", ", processor.GetAllProviders()));

        // 演示1：指定提供商（带错误处理）
        logger.LogInformation("\n--- 演示1：指定提供商 ---");
        foreach (var order in orders)
        {
            try
            {
                var result = await processor.ProcessShippingAsync(order, "DHL");
                logger.LogInformation("订单 {OrderId} 使用 DHL: ${Cost:F2}, 预计送达: {Date}",
                    result.OrderId, result.ShippingCost, result.EstimatedDelivery.ToString("yyyy-MM-dd"));
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning("订单 {OrderId} 不能使用 DHL: {Message}", order.Id, ex.Message);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "处理订单 {OrderId} 时出错", order.Id);
            }
        }

        // 演示2：自动选择最佳策略
        logger.LogInformation("\n--- 演示2：自动选择最佳策略 ---");
        foreach (var order in orders)
        {
            try
            {
                var result = await processor.ProcessWithBestStrategyAsync(order);
                logger.LogInformation("订单 {OrderId} 最佳选择: {Provider} (${Cost:F2})",
                    result.OrderId, result.Provider, result.ShippingCost);
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning("订单 {OrderId} 没有可用的配送方式: {Message}", order.Id, ex.Message);
            }
        }

        logger.LogInformation("\n--- 演示3：获取所有可用报价比较 ---");

        // 订单3的报价比较
        var order3 = orders[0];
        logger.LogInformation("\n订单 {OrderId} 发往 {Country} 的报价:", order3.Id, order3.DestinationCountry);

        var availableForOrder3 = processor.GetAvailableProviders(order3);
        logger.LogInformation("可用提供商: {Providers}", string.Join(", ", availableForOrder3));

        var quotesForOrder3 = await processor.GetQuotesAsync(order3);
        foreach (var quote in quotesForOrder3)
        {
            logger.LogInformation("  {Provider}: ${Cost:F2} ({Days} 天)",
                quote.Provider, quote.Cost, quote.EstimatedDays);
        }

        // 订单4的报价比较
        var order4 = orders[1];
        logger.LogInformation("\n订单 {OrderId} 发往 {Country} 的报价:", order4.Id, order4.DestinationCountry);

        var availableForOrder4 = processor.GetAvailableProviders(order4);
        logger.LogInformation("可用提供商: {Providers}", string.Join(", ", availableForOrder4));

        var quotesForOrder4 = await processor.GetQuotesAsync(order4);
        foreach (var quote in quotesForOrder4)
        {
            logger.LogInformation("  {Provider}: ${Cost:F2} ({Days} 天)",
                quote.Provider, quote.Cost, quote.EstimatedDays);
        }

        // 演示4：策略模式的优势
        logger.LogInformation("\n--- 策略模式的优势 ---");
        logger.LogInformation("1. 每个策略在自己的类中，遵循单一职责原则");
        logger.LogInformation("2. 添加新提供商只需创建新类，无需修改现有代码（开闭原则）");
        logger.LogInformation("3. 可以独立测试每个策略");
        logger.LogInformation("4. 依赖注入使得策略可以拥有自己的依赖，不会污染主处理器");
        logger.LogInformation("5. 自动选择最佳策略等新功能可以轻松添加");

        // 演示5：模拟添加新策略的简易性
        logger.LogInformation("\n--- 演示5：添加新策略的简易性 ---");
        logger.LogInformation("假设要添加新的'AmazonShipping'提供商：");
        logger.LogInformation("");
        logger.LogInformation("public class AmazonShippingStrategy : IShippingStrategy");
        logger.LogInformation("{{");
        logger.LogInformation("    public string ProviderName => \"Amazon\";");
        logger.LogInformation("    ");
        logger.LogInformation("    public decimal CalculateShippingCost(Order order)");
        logger.LogInformation("    {{");
        logger.LogInformation("        // Amazon特有的计算逻辑");
        logger.LogInformation("        return order.Weight * 1.2m;");
        logger.LogInformation("    }}");
        logger.LogInformation("}}");
        logger.LogInformation("");
        logger.LogInformation("// 只需在DI容器中注册：");
        logger.LogInformation("services.AddScoped<IShippingStrategy, AmazonShippingStrategy>();");
        logger.LogInformation("");
        logger.LogInformation("// OrderProcessorRefactored无需任何修改就能自动支持新提供商！");
    }
}