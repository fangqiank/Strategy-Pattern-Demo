namespace StrategyPatternDemo.Services
{
    public record DeliveryEstimate
    {
        public string Provider { get; init; } = string.Empty;
        public DateTime EstimatedDate { get; init; }
        public int BusinessDays { get; init; }
        public decimal Cost { get; init; }
        public string TrackingUrlTemplate { get; init; } = string.Empty;
    }
}
