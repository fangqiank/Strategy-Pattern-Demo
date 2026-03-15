using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public class OrderProcessorRefactored
    {
        private readonly ILogger<OrderProcessorRefactored> _logger;
        private readonly Dictionary<string, IShippingStrategy> _strategies;

        public OrderProcessorRefactored(
            ILogger<OrderProcessorRefactored> logger,
            IEnumerable<IShippingStrategy> strategies
            )
        {
            _logger = logger;

            _strategies = strategies.ToDictionary(
                s => s.ProviderName,
                s => s,
                StringComparer.OrdinalIgnoreCase);

            _logger.LogInformation("Loaded {Count} shipping strategies", _strategies.Count);
        }

        public async Task<ShippingResult> ProcessShippingAsync(Order order, string provider)
        {
            _logger.LogInformation("Processing shipping for order {OrderId} with {Provider}", order.Id, provider);

            if(!_strategies.TryGetValue(provider, out var strategy))
            {
                _logger.LogWarning("No shipping strategy found for provider {Provider}", provider);
                throw new NotSupportedException($"Provider {provider} is not supported. Available: {string.Join(", ", _strategies.Keys)}");
            }

            if (!strategy.CanHandle(order))
                throw new InvalidOperationException($"{provider} cannot handle this order");

            var cost = strategy.CalculateShippingCost(order);

            var estimatedDelivery = await strategy.EstimateDeliveryAsync(order);

            _logger.LogInformation("Order {OrderId} processed with {Provider}, cost: {Cost}", order.Id, provider, cost);

            return new ShippingResult
            {
                OrderId = order.Id,
                Provider = provider,
                ShippingCost = cost,
                EstimatedDelivery = estimatedDelivery.EstimatedDate,
                TrackingUrl = string.Format(estimatedDelivery.TrackingUrlTemplate, "TRACK" + order.Id)
            };
        }

        public async Task<ShippingResult> ProcessWithBestStrategyAsync(Order order)
        {
            var bestStrategy = _strategies.Values
                .Where(s => s.CanHandle(order))
                .OrderBy(s => s.CalculateShippingCost(order))
                .FirstOrDefault();

            if (bestStrategy == null)
            {
                throw new InvalidOperationException("No shipping strategy can handle this order");
            }

            return await ProcessShippingAsync(order, bestStrategy.ProviderName);
        }

        public IEnumerable<ShippingQuote> GetQuotes(Order order)
        {
            return _strategies.Values
                .Where(s => s.CanHandle(order))
                .Select(s => new ShippingQuote
                {
                    Provider = s.ProviderName,
                    Cost = s.CalculateShippingCost(order),
                    EstimatedDays = s.EstimateDeliveryAsync(order).Result.BusinessDays
                })
                .OrderBy(q => q.Cost);
        }

        public async Task<IEnumerable<ShippingQuote>> GetQuotesAsync(Order order)
        {
            var quotes = new List<ShippingQuote>();

            foreach (var strategy in _strategies.Values.Where(s => s.CanHandle(order)))
            {
                var estimate = await strategy.EstimateDeliveryAsync(order);

                quotes.Add(new ShippingQuote
                {
                    Provider = strategy.ProviderName,
                    Cost = strategy.CalculateShippingCost(order),
                    EstimatedDays = estimate.BusinessDays
                });
            }

            return quotes.OrderBy(q => q.Cost);
        }

        // 获取可用提供商列表
        public IEnumerable<string> GetAvailableProviders(Order order)
        {
            return _strategies.Values
                .Where(s => s.CanHandle(order))
                .Select(s => s.ProviderName)
                .OrderBy(name => name);
        }

        // 获取所有提供商（无论是否可用）
        public IEnumerable<string> GetAllProviders()
        {
            return _strategies.Keys.OrderBy(k => k);
        }
    }
}
