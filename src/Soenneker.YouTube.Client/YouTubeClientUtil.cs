using Soenneker.Utils.AsyncSingleton;
using Soenneker.YouTube.Client.Abstract;
using System.Net.Http;
using System.Threading.Tasks;
using YoutubeExplode;
using Microsoft.Extensions.Logging;
using Soenneker.Utils.HttpClientCache.Abstract;
using System.Threading;
using Soenneker.Extensions.ValueTask;
using System;

namespace Soenneker.YouTube.Client;

/// <inheritdoc cref="IYouTubeClientUtil" />
public sealed class YouTubeClientUtil : IYouTubeClientUtil
{
    private readonly AsyncSingleton<YoutubeClient> _client;
    private readonly IHttpClientCache _httpClientCache;
    private readonly ILogger<YouTubeClientUtil> _logger;
    private string? _clientId;

    public YouTubeClientUtil(ILogger<YouTubeClientUtil> logger, IHttpClientCache httpClientCache)
    {
        _logger = logger;
        _httpClientCache = httpClientCache;

        _client = new AsyncSingleton<YoutubeClient>(this,
            static (state, token) => ((YouTubeClientUtil)state).CreateClient(token));
    }

    private async ValueTask<YoutubeClient> CreateClient(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Connecting to YouTube...");

        _clientId ??= $"{nameof(YouTubeClientUtil)}:{Guid.NewGuid():N}";
        HttpClient httpClient = await _httpClientCache.Get(_clientId, cancellationToken: cancellationToken)
                                                      .NoSync();

        return new YoutubeClient(httpClient);
    }

    public ValueTask<YoutubeClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();

        if (_clientId is not null)
            _httpClientCache.RemoveSync(_clientId);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync()
                     .NoSync();

        if (_clientId is not null)
            await _httpClientCache.Remove(_clientId).NoSync();
    }
}
