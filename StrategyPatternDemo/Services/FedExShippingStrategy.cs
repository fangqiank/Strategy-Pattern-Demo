using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public class FedExShippingStrategy : ShippingStrategyBase
    {
        private readonly HttpClient _fedExApiClient;

        public FedExShippingStrategy(
            ILogger<FedExShippingStrategy> logger, 
            IHttpClientFactory httpClientFactory
            ): base( logger )
        {
            _fedExApiClient = httpClientFactory.CreateClient("FedEx");
            _fedExApiClient.BaseAddress = new Uri("https://api.fedex.com/");
        }
        public override string ProviderName => "FedEx";

        public override decimal CalculateShippingCost(Order order)
        {
            decimal ratePerKg;

            if (order.Weight <= 5)
                ratePerKg = 2.0m;
            else if (order.Weight <= 20)
                ratePerKg = 1.6m;
            else
                ratePerKg = 1.3m;

            var cost = order.Weight * ratePerKg;

            if (order.IsExpress)
                cost += 30;

            _logger.LogInformation("FedEx calculated cost {Cost} for order {OrderId}", cost, order.Id);
            return Math.Round(cost, 2);
        }

        public override bool CanHandle(Order order)
        {
            // FedEx处理更重的包裹
            return order.Weight <= 68; // 150磅
        }

        protected override string GetTrackingUrlTemplate()
        {
            return "https://www.fedex.com/fedextrack/?trknbr={0}";
        }
    }
}
