using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public class DhlShippingStrategy : ShippingStrategyBase
    {
        public DhlShippingStrategy(ILogger<DhlShippingStrategy> logger): base(logger) { }
        
        public override string ProviderName => "DHL";

        public override decimal CalculateShippingCost(Order order)
        {
            if (order.DestinationCountry == "US")
            {
                var domesticCost = order.Weight * 3.5m;
                _logger.LogInformation("DHL domestic cost {Cost} for order {OrderId}", domesticCost, order.Id);
                return Math.Round(domesticCost, 2);
            }
            else
            {
                var internationalCost = order.Weight * 2.0m + 35;
                _logger.LogInformation("DHL international cost {Cost} for order {OrderId}", internationalCost, order.Id);
                return Math.Round(internationalCost, 2);
            }
        }

        public override bool CanHandle(Order order)
        {
            return true;
        }

        protected override string GetTrackingUrlTemplate()
        {
            return "https://www.dhl.com/en/express/tracking.html?AWB={0}";
        }
    }
}
