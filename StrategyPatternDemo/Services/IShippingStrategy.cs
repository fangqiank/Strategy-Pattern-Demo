using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public interface IShippingStrategy
    {
        string ProviderName { get; }
        decimal CalculateShippingCost(Order order);
        Task<DeliveryEstimate> EstimateDeliveryAsync(Order order);
        bool CanHandle(Order order);
    }
}
