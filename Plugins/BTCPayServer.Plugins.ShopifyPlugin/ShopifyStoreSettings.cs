#nullable enable

using System;
using BTCPayServer.Plugins.ShopifyPlugin.Clients;

namespace BTCPayServer.Plugins.ShopifyPlugin
{
    public class ShopifyStoreSettings
    {
	    public ShopifySetupSettings? Setup { get; set; }
	    public string? PreferredAppName {
		    get;
		    set;
	    }
		public const string SettingsName = "ShopifyPluginSettings";
		public const string DefaultAppName = "BTCPay Server";
	}

    public class ShopifySetupSettings
    {
	    public string? ClientId { get; set; }
	    public string? ClientSecret { get; set; }
	    public string? ShopUrl { get; set; }
	    public string? AccessToken { get; set; }
        public DateTimeOffset? AccessTokenExpiresAt { get; set; }
        public string? RefreshToken { get; set; }
        public DateTimeOffset? RefreshTokenExpiresAt { get; set; }
        /// <summary>
        /// Useful to notify users if they need to deploy again the app in a future plugin update
        /// </summary>
        public string? Version { get; set; }
	    public string? DeployedCommit { get; set; }
        public string? WebhookSecret { get; set; }
        public string? SelectedRefundOption { get; set; }
        public decimal SpreadPercentage { get; set; }
        public void ApplyToken(AccessTokenResponse t)
        {
            var now = DateTimeOffset.UtcNow;
            AccessToken = t.AccessToken;
            AccessTokenExpiresAt = t.ExpiresIn is int e ? now.AddSeconds(e) : null;
            RefreshToken = t.RefreshToken;
            RefreshTokenExpiresAt = t.RefreshTokenExpiresIn is int r ? now.AddSeconds(r) : null;
        }
    }
}
