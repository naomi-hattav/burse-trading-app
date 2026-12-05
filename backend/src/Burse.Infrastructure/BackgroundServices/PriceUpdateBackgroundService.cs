using Burse.Application.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Burse.Infrastructure.BackgroundServices;

public sealed class PriceUpdateBackgroundService : BackgroundService
{
    private static readonly string[] MarketEvents =
    [
        "positive earnings report",
        "weak earnings report",
        "interest rate cut",
        "interest rate hike",
        "new product launch",
        "regulatory investigation",
        "strong sector momentum",
        "global market uncertainty",
        "major partnership announcement",
        "supply chain disruption"
    ];

    private readonly IExchangeStore _store;
    private readonly IOptionsMonitor<PriceUpdateOptions> _optionsMonitor;
    private readonly ILogger<PriceUpdateBackgroundService> _logger;
    private readonly Random _random = new();

    public PriceUpdateBackgroundService(
        IExchangeStore store,
        IOptionsMonitor<PriceUpdateOptions> optionsMonitor,
        ILogger<PriceUpdateBackgroundService> logger)
    {
        _store = store;
        _optionsMonitor = optionsMonitor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Price update background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var options = _optionsMonitor.CurrentValue;
            var delay = TimeSpan.FromSeconds(Math.Max(1, options.IntervalSeconds));

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            if (!_optionsMonitor.CurrentValue.Enabled)
            {
                continue;
            }

            try
            {
                ApplyMarketEventUpdate(_optionsMonitor.CurrentValue);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to apply market price update.");
            }
        }

        _logger.LogInformation("Price update background service stopped.");
    }

    private void ApplyMarketEventUpdate(PriceUpdateOptions options)
    {
        // Simulate an external market event and derive a sentiment from it.
        var marketEvent = MarketEvents[_random.Next(MarketEvents.Length)];
        var sentiment = GetSentiment(marketEvent);
        var maxChangePercent = Math.Clamp(options.MaxChangePercent, 0.001m, 0.50m);

        var updated = _store.UpdateSharePrices(share =>
        {
            // Each share reacts to the same event with its own random magnitude.
            var magnitude = (decimal)_random.NextDouble() * maxChangePercent;
            var direction = sentiment switch
            {
                MarketSentiment.Positive => 1m,
                MarketSentiment.Negative => -1m,
                _ => _random.Next(0, 2) == 0 ? -1m : 1m
            };

            // A small per-share noise keeps prices from moving in lockstep.
            var noise = ((decimal)_random.NextDouble() - 0.5m) * (maxChangePercent / 2m);
            var deltaPercent = (direction * magnitude) + noise;
            var nextPrice = share.CurrentPrice * (1m + deltaPercent);

            // Keep prices within a sensible range.
            return Math.Max(0.01m, nextPrice);
        });

        _logger.LogInformation(
            "Market event '{MarketEvent}' ({Sentiment}) applied. Updated {UpdatedCount} share prices.",
            marketEvent,
            sentiment,
            updated);
    }

    private static MarketSentiment GetSentiment(string marketEvent)
    {
        return marketEvent switch
        {
            "positive earnings report" => MarketSentiment.Positive,
            "interest rate cut" => MarketSentiment.Positive,
            "new product launch" => MarketSentiment.Positive,
            "strong sector momentum" => MarketSentiment.Positive,
            "major partnership announcement" => MarketSentiment.Positive,
            "weak earnings report" => MarketSentiment.Negative,
            "interest rate hike" => MarketSentiment.Negative,
            "regulatory investigation" => MarketSentiment.Negative,
            "supply chain disruption" => MarketSentiment.Negative,
            _ => MarketSentiment.Mixed
        };
    }

    private enum MarketSentiment
    {
        Positive,
        Negative,
        Mixed
    }
}
