using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NuciDAL.Repositories;

using NuciLog;
using NuciLog.Core;

using ProductKeyManager.Configuration;
using ProductKeyManager.DataAccess;
using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Service;

namespace ProductKeyManager
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddConfigurations(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            DataStoreSettings dataStoreSettings = new();
            SecuritySettings securitySettings = new();

            configuration.GetSection(DataStoreSettings.SectionName).Bind(dataStoreSettings);
            configuration.GetSection(SecuritySettings.SectionName).Bind(securitySettings);

            return services
                .AddSingleton(dataStoreSettings)
                .AddSingleton(securitySettings)
                .AddNuciLoggerSettings(configuration);
        }

        public static IServiceCollection AddCustomServices(
            this IServiceCollection services) => services
            .AddSingleton<IFileRepository<ProductKeyDataObject>>(
                serviceProvider => new ProductKeyXmlRepository(
                    serviceProvider
                        .GetRequiredService<DataStoreSettings>()
                        .ProductKeysStorePath))
            .AddSingleton<IProductKeyService, ProductKeyService>()
            .AddSingleton<ILogger, NuciLogger>();
    }
}
