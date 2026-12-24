using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Wattwurm.Server;
using Xunit;

namespace Wattwurm.Tests;

public class HealthTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
	[Fact]
	public async Task GetHealth_ReturnsOk()
	{
		using HttpClient client = factory.CreateClient();

		using HttpResponseMessage response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}
}
