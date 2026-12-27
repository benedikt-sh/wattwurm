using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Wattwurm.Server;

namespace Wattwurm.Tests;

public class AppFactory
	: WebApplicationFactory<Program>
{
	private readonly TestConfig _config = new();

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseSetting("config", _config.Path);
	}

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);
		if (disposing)
		{
			_config.Dispose();
		}
	}
}
