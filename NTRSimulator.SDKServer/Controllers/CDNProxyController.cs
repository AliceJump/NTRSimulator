using Microsoft.AspNetCore.Mvc;
using NTRSimulator.Common.Utils;
using Serilog;
using System.Net;

namespace NTRSimulator.SDKServer.Controllers
{
    // daiyan-patcher rewrites every *.sunborngame.com URL (CDN included) to 127.0.0.1,
    // so resource files the client fetches from ResUrlCdn must be relayed to the real CDN here.
    [ApiController]
    public class CDNProxyController : ControllerBase
    {
        private static readonly HttpClient HttpClient = new(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.None,
            AllowAutoRedirect = false,
        });

        [HttpGet("game_resources/{*path}")]
        public async Task ProxyGameResources(string path, CancellationToken cancellationToken)
        {
            string upstreamUrl = $"{StaticConfig.ResUrlCdn}/{path}{Request.QueryString}";

            try
            {
                using HttpResponseMessage upstream = await HttpClient.GetAsync(
                    upstreamUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                Response.StatusCode = (int)upstream.StatusCode;
                if (upstream.Content.Headers.ContentType is not null)
                {
                    Response.ContentType = upstream.Content.Headers.ContentType.ToString();
                }
                if (upstream.Content.Headers.ContentLength.HasValue)
                {
                    Response.ContentLength = upstream.Content.Headers.ContentLength.Value;
                }

                await using Stream upstreamStream = await upstream.Content.ReadAsStreamAsync(cancellationToken);
                await upstreamStream.CopyToAsync(Response.Body, cancellationToken);

                Log.Information("CDN proxy: {Url} -> {StatusCode} ({Length} bytes)",
                    upstreamUrl, (int)upstream.StatusCode, upstream.Content.Headers.ContentLength);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException)
            {
                Log.Warning(ex, "CDN proxy failed: {Url}", upstreamUrl);
                Response.StatusCode = StatusCodes.Status502BadGateway;
            }
        }
    }
}
