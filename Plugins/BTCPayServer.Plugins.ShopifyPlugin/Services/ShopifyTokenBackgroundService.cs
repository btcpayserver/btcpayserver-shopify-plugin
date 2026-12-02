using System;
using System.Threading;
using System.Threading.Tasks;
using BTCPayServer.HostedServices;
using BTCPayServer.Services.Stores;
using Microsoft.Extensions.Logging;

namespace BTCPayServer.Plugins.ShopifyPlugin.Services;

public class ShopifyTokenBackgroundService : IPeriodicTask
{
    private readonly StoreRepository _storeRepo;
    private readonly ShopifyTokenService _tokens;
    private readonly ILogger<ShopifyTokenBackgroundService> _logger;

    public ShopifyTokenBackgroundService(StoreRepository storeRepo, ShopifyTokenService tokens, ILogger<ShopifyTokenBackgroundService> logger)
    {
        _storeRepo = storeRepo;
        _tokens = tokens;
        _logger = logger;
    }

    public async Task Do(CancellationToken cancellationToken)
    {
        var all = await _storeRepo.GetSettingsAsync<ShopifyStoreSettings>(ShopifyStoreSettings.SettingsName);
        foreach (var (storeId, settings) in all)
        {
            if (settings?.Setup is not { AccessToken: not null, ShopUrl: not null })
                continue;
            try
            {
                await _tokens.GetAccessToken(storeId, ct: cancellationToken);
            }
            catch (ShopifyReconnectRequiredException e)
            {
                _logger.LogWarning("Shopify store {StoreId} needs to reconnect: {Message}", storeId, e.Message);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning(e, "Shopify token keep-alive failed for store {StoreId}", storeId);
            }
        }
    }
}