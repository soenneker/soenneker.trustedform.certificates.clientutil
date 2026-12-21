using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.TrustedForm.Client.Abstract;

namespace Soenneker.TrustedForm.Certificates.ClientUtil.Tests;

internal sealed class PendingTransport : ITrustedFormClient
{
    internal TaskCompletionSource<HttpClient> Pending { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal int Requests { get; private set; }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        Requests++;
        return new ValueTask<HttpClient>(Pending.Task.WaitAsync(cancellationToken));
    }

    public void Dispose() { }
    public ValueTask DisposeAsync() => default;
}
