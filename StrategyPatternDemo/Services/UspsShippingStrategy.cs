using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public class UspsShippingStrategy : ShippingStrategyBase
    {
        public UspsShippingStrategy(ILogger<UspsShippingStrategy> logger): base(logger) { }
        
        public override string ProviderName => "USPS";

        public override decimal CalculateShippingCost(Order order)
        {
            var zoneMultiplier = GetZoneMultiplier(order.DestinationZipCode);
            var baseCost = order.Weight * 0.8m * zoneMultiplier;

            if(order.IsExpress)
                baseCost += 12.5m;

            _logger.LogInformation("USPS calculated cost {Cost} for order {OrderId}", baseCost, order.Id);
            return Math.Round(baseCost, 2);
        }

        private decimal GetZoneMultiplier(string destinationZipCode)
        {
            return destinationZipCode[0] switch
            {
                '0' or '1' or '2' or '3' => 1.0m,  // 东海岸
                '4' or '5' or '6' => 1.2m,        // 中部
                '7' or '8' or '9' => 1.5m,        // 西海岸
                _ => 1.3m
            };
        }

        public override bool CanHandle(Order order)
        {
            // USPS只服务美国本土
            return order.DestinationCountry == "US";
        }

        protected override string GetTrackingUrlTemplate()
        {
            return "https://tools.usps.com/go/TrackConfirmAction?tLabels={0}";
        }
    }
}
