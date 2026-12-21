using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.TrustedForm.Certificates.ClientUtil.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.TrustedForm.Certificates.ClientUtil.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class TrustedFormCertificatesClientUtilTests : HostedUnitTest
{
    private readonly ITrustedFormCertificatesClientUtil _kiotaclient;

    public TrustedFormCertificatesClientUtilTests(Host host) : base(host)
    {
        _kiotaclient = Resolve<ITrustedFormCertificatesClientUtil>(true);
    }

    [Test]
    public async Task ConcurrentFirstCallsShareOneTransport()
    {
        using var configuration = new ConfigurationManager();
        configuration["ActiveProspect:TrustedForm:ApiKey"] = "example";
        using var http = new HttpClient();
        using var transport = new PendingTransport();
        await using var util = new TrustedFormCertificatesClientUtil(transport, configuration);
        var first = util.Get().AsTask();
        var second = util.Get().AsTask();
        transport.Pending.SetResult(http);

        var client = await first;
        await Assert.That(ReferenceEquals(client, await second)).IsTrue();
        await Assert.That(ReferenceEquals(client, await util.Get())).IsTrue();
        await Assert.That(transport.Requests).IsEqualTo(1);
    }
}
