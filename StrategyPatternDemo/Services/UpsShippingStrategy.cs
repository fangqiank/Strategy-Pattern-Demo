using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public class UpsShippingStrategy : ShippingStrategyBase
    {
        private readonly HttpClient _upsApiClient;

        public UpsShippingStrategy(
            ILogger<UpsShippingStrategy> logger, 
            IHttpClientFactory httpClientFactory
            ):base(logger)
        {
            _upsApiClient = httpClientFactory.CreateClient("UPS");
            _upsApiClient.BaseAddress = new Uri("https://api.ups.com/");
        }
        public override string ProviderName => "UPS";

        public override decimal CalculateShippingCost(Order order)
        {
            var baseCost = order.Weight * 1.5m; 
            
            if (order.DestinationCountry != "US")
                baseCost += 25;

            if (IsRemoteArea(order.DestinationZipCode))
                baseCost += 15;

            if (order.IsExpress)
                baseCost *= 1.8m;

            _logger.LogInformation("UPS calculated cost {Cost} for order {OrderId}", baseCost, order.Id);

            return Math.Round(baseCost, 2);
        }

        private bool IsRemoteArea(string destinationZipCode)
        {
            return destinationZipCode.StartsWith("9") && destinationZipCode.Length == 5;
        }

        public override bool CanHandle(Order order)
        {
            // UPS不能运送到某些国家
            var restrictedCountries = new[] { "CU", "IR", "KP", "SY" };
            return !restrictedCountries.Contains(order.DestinationCountry);
        }

        protected override string GetTrackingUrlTemplate()
        {
            return "https://www.ups.com/track?tracknum={0}";
        }
    }
}
