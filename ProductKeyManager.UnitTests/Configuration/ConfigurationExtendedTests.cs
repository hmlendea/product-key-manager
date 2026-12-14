using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NuciDAL.Repositories;
using NuciLog;
using NuciLog.Configuration;
using NuciLog.Core;

using NUnit.Framework;

using ProductKeyManager.Configuration;
using ProductKeyManager.DataAccess;
using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Service;

namespace ProductKeyManager.UnitTests.Configuration
{
    [TestFixture]
    public sealed class ConfigurationExtendedTests
    {
        [Test]
        public void GivenFreshSettings_WhenInspected_ThenSectionNamesAndDefaultsMatch()
        {
            SecuritySettings securitySettings = new();
            DataStoreSettings dataStoreSettings = new();

            Assert.That(SecuritySettings.SectionName, Is.EqualTo("securitySettings"));
            Assert.That(DataStoreSettings.SectionName, Is.EqualTo("dataStoreSettings"));
            Assert.That(securitySettings.SharedSecretKey, Is.Empty);
            Assert.That(dataStoreSettings.ProductKeysStorePath, Is.Empty);
        }

        [Test]
        public void GivenSettings_WhenPropertiesAreAssigned_ThenValuesRoundTrip()
        {
            SecuritySettings securitySettings = new() { SharedSecretKey = "nucilandia-test-secret-key" };
            DataStoreSettings dataStoreSettings = new() { ProductKeysStorePath = "Data/keys.xml" };

            Assert.That(securitySettings.SharedSecretKey, Is.EqualTo("nucilandia-test-secret-key"));
            Assert.That(dataStoreSettings.ProductKeysStorePath, Is.EqualTo("Data/keys.xml"));
        }

        [Test]
        public void GivenEmptyConfiguration_WhenAddConfigurationsIsCalled_ThenSettingsAreRegisteredWithDefaults()
        {
            IConfiguration configuration = BuildConfiguration([]);
            ServiceCollection services = [];
            services.AddConfigurations(configuration);
            ServiceProvider serviceProvider = services.BuildServiceProvider();
            SecuritySettings? securitySettings = serviceProvider.GetService<SecuritySettings>();
            DataStoreSettings? dataStoreSettings = serviceProvider.GetService<DataStoreSettings>();

            Assert.That(securitySettings, Is.Not.Null);
            Assert.That(dataStoreSettings, Is.Not.Null);
        }

        [Test]
        public void GivenConfiguration_WhenAddConfigurationsIsCalled_ThenSettingsAreSingletons()
        {
            IConfiguration configuration = BuildConfiguration([]);
            ServiceCollection services = [];
            services.AddConfigurations(configuration);
            ServiceProvider serviceProvider = services.BuildServiceProvider();

            Assert.That(
                ReferenceEquals(
                    serviceProvider.GetService<SecuritySettings>(),
                    serviceProvider.GetService<SecuritySettings>()),
                Is.True);
            Assert.That(
                ReferenceEquals(
                    serviceProvider.GetService<DataStoreSettings>(),
                    serviceProvider.GetService<DataStoreSettings>()),
                Is.True);
        }

        [Test]
        public void GivenConfiguration_WhenAddConfigurationsIsCalled_ThenLoggerSettingsAreRegistered()
        {
            IConfiguration configuration = BuildConfiguration([]);
            ServiceCollection services = [];
            services.AddConfigurations(configuration);
            ServiceProvider serviceProvider = services.BuildServiceProvider();

            Assert.That(serviceProvider.GetService<NuciLoggerSettings>(), Is.Not.Null);
        }

        [Test]
        public void GivenConfigurations_WhenAddCustomServicesIsCalled_ThenCoreServicesAreRegisteredAsSingletons()
        {
            IConfiguration configuration = BuildConfiguration([]);
            ServiceCollection services = [];
            services.AddConfigurations(configuration);
            services.AddCustomServices();
            ServiceProvider serviceProvider = services.BuildServiceProvider();
            IProductKeyService? productKeyService = serviceProvider.GetService<IProductKeyService>();
            IFileRepository<ProductKeyDataObject>? repository =
                serviceProvider.GetService<IFileRepository<ProductKeyDataObject>>();
            ILogger? logger = serviceProvider.GetService<ILogger>();

            Assert.That(productKeyService, Is.TypeOf<ProductKeyService>());
            Assert.That(repository, Is.TypeOf<ProductKeyXmlRepository>());
            Assert.That(logger, Is.TypeOf<NuciLogger>());
            Assert.That(
                ReferenceEquals(productKeyService, serviceProvider.GetService<IProductKeyService>()),
                Is.True);
            Assert.That(
                ReferenceEquals(repository, serviceProvider.GetService<IFileRepository<ProductKeyDataObject>>()),
                Is.True);
        }

        [Test]
        public void GivenServiceCollection_WhenAddCustomServicesIsCalled_ThenReturnsSameCollection()
        {
            ServiceCollection services = [];
            IServiceCollection returnedServices = services.AddCustomServices();

            Assert.That(ReferenceEquals(services, returnedServices), Is.True);
            Assert.That(
                services.Any(descriptor => descriptor.ServiceType == typeof(IProductKeyService)),
                Is.True);
        }

        [Test]
        public void GivenFreshStartup_WhenConfigurationIsRead_ThenReturnsSuppliedConfiguration()
        {
            IConfiguration configuration = BuildConfiguration([]);
            Startup startup = new(configuration);

            Assert.That(ReferenceEquals(startup.Configuration, configuration), Is.True);
            Assert.That(startup, Is.InstanceOf<IStartup>());
        }

        [Test]
        public void GivenStartup_WhenConfigureServicesIsCalled_ThenCoreServicesAreRegistered()
        {
            IConfiguration configuration = BuildConfiguration([]);
            Startup startup = new(configuration);
            ServiceCollection services = [];

            startup.ConfigureServices(services);

            Assert.That(
                services.Any(descriptor => descriptor.ServiceType == typeof(IProductKeyService)),
                Is.True);
            Assert.That(
                services.Any(descriptor => descriptor.ServiceType == typeof(SecuritySettings)),
                Is.True);
            Assert.That(
                services.Any(descriptor => descriptor.ServiceType == typeof(DataStoreSettings)),
                Is.True);
            Assert.That(
                services.Any(descriptor => descriptor.ServiceType == typeof(ILogger)),
                Is.True);
        }

        private static IConfiguration BuildConfiguration(IEnumerable<KeyValuePair<string, string?>> values)
            => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
