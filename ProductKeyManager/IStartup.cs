using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ProductKeyManager
{
    /// <summary>The ASP.NET Core startup contract.</summary>
    public interface IStartup
    {
        /// <summary>The application configuration.</summary>
        IConfiguration Configuration { get; }

        /// <summary>Registers services.</summary>
        /// <param name="services">The service collection.</param>
        void ConfigureServices(IServiceCollection services);

        /// <summary>Configures the request pipeline.</summary>
        /// <param name="app">The application builder.</param>
        /// <param name="env">The hosting environment.</param>
        void Configure(IApplicationBuilder app, IWebHostEnvironment env);
    }
}
