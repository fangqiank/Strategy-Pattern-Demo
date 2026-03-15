using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public class OrderProcessor
    {
        private readonly ILogger<OrderProcessor> _logger;
        private readonly HttpClient _upsClient;
        private readonly HttpClient _fedExClient;

        public OrderProcessor(
            ILogger<OrderProcessor> logger,
            IHttpClientFactory httpClientFactory
            )
        {
            _logger = logger;
            _upsClient = httpClientFactory.CreateClient("UPS");
            _fedExClient = httpClientFactory.CreateClient("FedEx");
        }

        public async Task<decimal> ProcessShippingAsync(Order order, string provider)
        {
            _logger.LogInformation("Processing shipping for order {OrderId} with {Provider}", order.Id, provider);

            decimal shippingCost;

            switch (provider.ToUpperInvariant())
            {
                case "UPS":
                    if (order.DestinationCountry != "US" &&
                    new[] { "CU", "IR", "KP", "SY" }.Contains(order.DestinationCountry))
                    {
                        throw new InvalidOperationException("UPS cannot ship to this country");
                    }

                    var upsBaseCost = order.Weight * 1.5m;
                    if (order.DestinationCountry != "US")
                        upsBaseCost += 25;

                    if (order.DestinationZipCode.StartsWith("9") && order.DestinationZipCode.Length == 5)
                        upsBaseCost += 15;

                    if (order.IsExpress)
                        upsBaseCost *= 1.8m;

                    shippingCost = Math.Round(upsBaseCost, 2);

                    await CallUpsApiAsync(order);
                    break;

                case "FEDEX":
                    if (order.Weight > 68)
                    {
                        throw new InvalidOperationException("FedEx cannot handle packages over 68kg");
                    }

                    decimal fedExRatePerKg;
                    if (order.Weight <= 5)
                        fedExRatePerKg = 2.0m;
                    else if (order.Weight <= 20)
                        fedExRatePerKg = 1.6m;
                    else
                        fedExRatePerKg = 1.3m;

                    var fedExCost = order.Weight * fedExRatePerKg;
                    if (order.IsExpress)
                        fedExCost += 30;

                    shippingCost = Math.Round(fedExCost, 2);

                    // 调用FedEx API（这里只是模拟）
                    await CallFedExApiAsync(order);
                    break;

                case "USPS":
                    // USPS特有的逻辑
                    if (order.DestinationCountry != "US")
                    {
                        throw new InvalidOperationException("USPS only serves domestic US");
                    }

                    decimal uspsMultiplier = order.DestinationZipCode[0] switch
                    {
                        '0' or '1' or '2' or '3' => 1.0m,
                        '4' or '5' or '6' => 1.2m,
                        '7' or '8' or '9' => 1.5m,
                        _ => 1.3m
                    };

                    var uspsCost = order.Weight * 0.8m * uspsMultiplier;
                    if (order.IsExpress)
                        uspsCost += 12.5m;

                    shippingCost = Math.Round(uspsCost, 2);
                    break;

                case "DHL":
                    if (order.DestinationCountry == "US")
                    {
                        shippingCost = Math.Round(order.Weight * 3.5m, 2);
                    }
                    else
                    {
                        shippingCost = Math.Round(order.Weight * 2.0m + 35, 2);
                    }
                    break;

                default:
                    throw new NotSupportedException($"Provider {provider} is not supported");
            }

            await UpdateOrderStatusAsync(order.Id, shippingCost);
            await SendNotificationAsync(order.CustomerName, shippingCost);

            return shippingCost;
        }

        private async Task SendNotificationAsync(string customer, decimal cost)
        {
            await Task.Delay(50);
            _logger.LogInformation("Notification sent to {Customer} about cost {Cost}", customer, cost);
        }

        private async Task UpdateOrderStatusAsync(int orderId, decimal cost)
        {
            await Task.Delay(50);
            _logger.LogInformation("Order {OrderId} status updated with cost {Cost}", orderId, cost);
        }

        private async Task CallFedExApiAsync(Order order)
        {
            await Task.Delay(100);
            _logger.LogInformation("Called FedEx API for order {OrderId}", order.Id);
        }

        private async Task CallUpsApiAsync(Order order)
        {
            await Task.Delay(100);
            _logger.LogInformation("Called UPS API for order {OrderId}", order.Id);
        }
    }
}
