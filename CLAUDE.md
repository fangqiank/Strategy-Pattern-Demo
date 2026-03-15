# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is a .NET 10.0 console application demonstrating the Strategy Pattern for shipping cost calculations. The project compares two implementations:

1. **OrderProcessor** - Anti-pattern with giant switch statements showing why this design is hard to maintain
2. **OrderProcessorRefactored** - Proper Strategy Pattern implementation with pluggable strategies

## Build and Run

```bash
# Build
dotnet build

# Run
dotnet run --project StrategyPatternDemo/StrategyPatternDemo.csproj
```

## Architecture

### Core Pattern: Strategy Pattern for Shipping

The refactored implementation uses the Strategy Pattern to enable pluggable shipping providers:

```
IShippingStrategy (interface)
    |
    +-- ShippingStrategyBase (abstract base)
           |
           +-- UpsShippingStrategy
           +-- FedExShippingStrategy
           +-- UspsShippingStrategy
           +-- DhlShippingStrategy
```

### Key Components

| Component | Purpose |
|-----------|---------|
| `IShippingStrategy` | Contract defining `ProviderName`, `CalculateShippingCost()`, `EstimateDeliveryAsync()`, `CanHandle()` |
| `ShippingStrategyBase` | Abstract base providing common delivery estimation and business day calculation |
| `OrderProcessorRefactored` | Main processor that holds `Dictionary<string, IShippingStrategy>` and delegates to strategies |
| `ServiceCollectionExtensions` | DI registration via `AddShippingStrategies()` extension method |

### Strategy Discovery

`OrderProcessorRefactored` constructor takes `IEnumerable<IShippingStrategy>` and builds a dictionary keyed by `ProviderName` (case-insensitive). This is the key mechanism enabling open/closed principle - new strategies are auto-discovered via DI.

### Adding a New Shipping Provider

1. Create new class inheriting `ShippingStrategyBase`
2. Implement `ProviderName` and `CalculateShippingCost()`
3. Optionally override `CanHandle()` for provider-specific restrictions
4. Register in `AddShippingStrategies()`: `services.AddScoped<IShippingStrategy, NewProviderStrategy>();`

No changes needed to `OrderProcessorRefactored`.

### Dependencies

- `Microsoft.Extensions.DependencyInjection` - DI container
- `Microsoft.Extensions.Logging` + `Console` logger
- `Microsoft.Extensions.Http` - `IHttpClientFactory` for named HttpClient instances per provider
