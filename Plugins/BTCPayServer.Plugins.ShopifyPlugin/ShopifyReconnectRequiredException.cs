using System;
using System.Collections.Generic;
using System.Text;

namespace BTCPayServer.Plugins.ShopifyPlugin;

public class ShopifyReconnectRequiredException : ShopifyApiException
{
    public ShopifyReconnectRequiredException(string message) : base(message)
    {
    }
}
