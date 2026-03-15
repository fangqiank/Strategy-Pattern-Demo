using Microsoft.Extensions.Logging;
using StrategyPatternDemo.Models;

namespace StrategyPatternDemo.Services
{
    public abstract class ShippingStrategyBase : IShippingStrategy
    {
        protected readonly ILogger _logger;
        protected ShippingStrategyBase(ILogger logger)
        {
            _logger = logger;
        }
        public abstract string ProviderName { get;}

        public abstract decimal CalculateShippingCost(Order order);
        
        public virtual bool CanHandle(Order order)
        {
            return true;
        }

        public Task<DeliveryEstimate> EstimateDeliveryAsync(Order order)
        {
            var cost = CalculateShippingCost(order);
            var businessDays = CalculateBusinessDays(order);
            var estimatedDate = DateTime.UtcNow.AddDays(businessDays); 

            return Task.FromResult(new DeliveryEstimate
            {
                Provider = ProviderName,
                EstimatedDate = estimatedDate,
                BusinessDays = businessDays,
                Cost = cost,
                TrackingUrlTemplate = GetTrackingUrlTemplate()
            });
        }

        protected abstract string GetTrackingUrlTemplate();

        protected virtual int CalculateBusinessDays(Order order)
        {
            var baseDays = order.IsExpress ? 1 : 3;

            if (order.DestinationCountry != "US")
                baseDays += 5;

            if (order.Weight > 20)
                baseDays += 2;

            return baseDays;
        }
    }
}
