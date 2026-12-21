using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using System;
using System.Text;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.TrustedForm.Certificates.ClientUtil.Abstract;
using Soenneker.TrustedForm.Certificates.OpenApiClient;
using Soenneker.TrustedForm.Client.Abstract;
using Soenneker.Utils.AsyncSingleton;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Extensions.ValueTask;
using Soenneker.Kiota.GenericAuthenticationProvider;

namespace Soenneker.TrustedForm.Certificates.ClientUtil;

/// <inheritdoc cref="ITrustedFormCertificatesClientUtil" />
public sealed class TrustedFormCertificatesClientUtil : ITrustedFormCertificatesClientUtil
{
    private readonly AsyncSingleton<TrustedFormCertificatesOpenApiClient> _client;

    private (ITrustedFormClient HttpClient, IConfiguration Configuration) _settings;

    public TrustedFormCertificatesClientUtil(ITrustedFormClient httpClientUtil, IConfiguration configuration)
    {
        _settings = (httpClientUtil, configuration);
        _client = new AsyncSingleton<TrustedFormCertificatesOpenApiClient>(this,
            static (state, token) => ((TrustedFormCertificatesClientUtil)state).CreateClient(token));
    }

    private async ValueTask<TrustedFormCertificatesOpenApiClient> CreateClient(CancellationToken token)
    {
        HttpClient httpClient = await _settings.HttpClient.Get(token).NoSync();

        var apiKey = _settings.Configuration.GetStringStrict("ActiveProspect:TrustedForm:ApiKey");

        var provider = new GenericAuthenticationProvider(headerValue: CreateBasicHeader(apiKey), additionalHeaders: new Dictionary<string, string> { { "Api-Version", "4.0" } });

        var requestAdapter = new HttpClientRequestAdapter(provider, httpClient: httpClient);

        var client = new TrustedFormCertificatesOpenApiClient(requestAdapter);
        _settings = default;
        return client;
    }

    private static string CreateBasicHeader(string apiKey)
    {
        const string prefix = "Basic ";
        int byteCount = checked(Encoding.UTF8.GetByteCount(apiKey) + 4);
        int length = checked(prefix.Length + (byteCount + 2) / 3 * 4);
        return string.Create(length, (apiKey, byteCount), static (destination, state) =>
        {
            prefix.AsSpan().CopyTo(destination);
            Span<byte> bytes = state.byteCount <= 256 ? stackalloc byte[state.byteCount] : new byte[state.byteCount];
            try
            {
                "API:"u8.CopyTo(bytes);
                Encoding.UTF8.GetBytes(state.apiKey, bytes[4..]);
                Convert.TryToBase64Chars(bytes, destination[prefix.Length..], out _);
            }
            finally
            {
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(bytes);
            }
        });
    }

    public ValueTask<TrustedFormCertificatesOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    /// <summary>
    /// Releases resources used by the current instance.
    /// </summary>
    public void Dispose()
    {
        _client.Dispose();
    }

    /// <summary>
    /// Asynchronously releases resources used by the current instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
