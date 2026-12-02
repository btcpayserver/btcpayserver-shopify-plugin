using System.Net;

namespace BTCPayServer.Plugins.ShopifyPlugin;


public class ShopifyTokenException : ShopifyApiException
{
    public ShopifyTokenException(HttpStatusCode statusCode, string responseBody) 
        : base($"Shopify token request failed (HTTP {(int)statusCode}): {responseBody}")
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public HttpStatusCode StatusCode { get; }
    public string ResponseBody { get; }
    public bool RequiresReconnect =>
        StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
}
