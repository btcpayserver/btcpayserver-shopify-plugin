using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using BTCPayServer.Plugins.ShopifyPlugin.Clients;
using BTCPayServer.Services.Stores;

namespace BTCPayServer.Plugins.ShopifyPlugin.Services;

public class ShopifyTokenService
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);
    private readonly AsyncDuplicateLock _locks = new();
    private readonly StoreRepository _storeRepo;
    private readonly IHttpClientFactory _httpClientFactory;

    public ShopifyTokenService(StoreRepository storeRepo, IHttpClientFactory httpClientFactory)
    {
        _storeRepo = storeRepo;
        _httpClientFactory = httpClientFactory;
    }

    // https://shopify.dev/docs/apps/build/authentication-authorization/access-tokens#offline-access-tokens
    public async Task<string> GetAccessToken(string storeId, bool force = false, CancellationToken ct = default)
    {
        using var _ = await LockStore(storeId, ct);
        var settings = await _storeRepo.GetSettingAsync<ShopifyStoreSettings>(storeId, ShopifyStoreSettings.SettingsName);
        var setup = settings?.Setup ?? throw new ShopifyReconnectRequiredException("Shopify isn't configured");
        if (setup.AccessToken is null || setup.ShopUrl is null)
            throw new ShopifyReconnectRequiredException("The app isn't installed yet");

        var now = DateTimeOffset.UtcNow;
        if (!force && setup.AccessTokenExpiresAt is { } exp && exp - now > RefreshMargin)
            return setup.AccessToken;

        var appClient = CreateAppClient(setup);
        AccessTokenResponse fresh;
        try
        {
            if (setup.RefreshToken is not null)
                fresh = await appClient.RefreshAccessToken(setup.ShopUrl, setup.RefreshToken);
            else if (setup.AccessTokenExpiresAt is null)
                fresh = await appClient.MigrateToExpiring(setup.ShopUrl, setup.AccessToken);
            else
                throw new ShopifyReconnectRequiredException("The Shopify token expired and there is no refresh token");
        }
        catch (ShopifyTokenException e) when (e.RequiresReconnect)
        {
            throw new ShopifyReconnectRequiredException("Shopify refused to refresh the access token. Open the BTCPay app in your Shopify admin to reconnect.");
        }

        setup.ApplyToken(fresh);
        await _storeRepo.UpdateSetting(storeId, ShopifyStoreSettings.SettingsName, settings);
        return setup.AccessToken!;
    }

    public Task<IDisposable> LockStore(string storeId, CancellationToken ct = default) => _locks.LockAsync($"shopify-token:{storeId}", ct);

    private ShopifyAppClient CreateAppClient(ShopifySetupSettings setup)
    {
        if (setup is not { ClientId: { } id, ClientSecret: { } secret })
            throw new ShopifyReconnectRequiredException("The Shopify app credentials are missing");
        return new ShopifyAppClient(_httpClientFactory.CreateClient("SHOPIFY_APP_CLIENT"), new ShopifyAppCredentials(id, secret));
    }
}