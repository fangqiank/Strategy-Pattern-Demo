namespace StrategyPatternDemo.Services
{
    public class ShippingQuote
    {
        public string Provider { get; init; } = string.Empty;
        public decimal Cost { get; init; }
        public int EstimatedDays { get; init; }
    }
}