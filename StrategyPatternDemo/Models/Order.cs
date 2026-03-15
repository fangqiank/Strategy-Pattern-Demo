namespace StrategyPatternDemo.Models
{
    public class Order
    {
        public int Id { get; init; }
        public string CustomerName { get; init; } = string.Empty;
        public decimal SubTotal { get; init; }
        public decimal Weight { get; init; } // kg
        public string DestinationCountry { get; init; } = string.Empty;
        public string DestinationZipCode { get; init; } = string.Empty;
        public bool IsExpress { get; init; }
    }
}
