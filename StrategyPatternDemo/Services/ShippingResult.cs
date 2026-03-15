namespace StrategyPatternDemo.Services
{
    public class ShippingResult
    {
        public int OrderId { get; init; }
        public string Provider { get; init; } = string.Empty;
        public decimal ShippingCost { get; init; }
        public DateTime EstimatedDelivery { get; init; }
        public string TrackingUrl { get; init; } = string.Empty;
    }
}