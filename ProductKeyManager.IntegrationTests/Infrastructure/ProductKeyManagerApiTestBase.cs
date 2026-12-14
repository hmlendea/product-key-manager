using System;
using System.IO;
using System.Net.Http;

using NUnit.Framework;

namespace ProductKeyManager.IntegrationTests.Infrastructure
{
    public abstract class ProductKeyManagerApiTestBase
    {
        private HttpClient? client;

        private ProductKeyManagerApiFactory? factory;

        protected HttpClient Client
        {
            get
            {
                ArgumentNullException.ThrowIfNull(client);

                return client;
            }
        }

        protected ProductKeyManagerApiFactory Factory
        {
            get
            {
                ArgumentNullException.ThrowIfNull(factory);

                return factory;
            }
        }

        [SetUp]
        public void SetUp()
        {
            string storePath = Path.Combine(
                Path.GetTempPath(),
                $"product-key-manager-{Guid.NewGuid():N}.xml");
            factory = new ProductKeyManagerApiFactory(storePath);
            client = factory.CreateHttpsClient();
        }

        [TearDown]
        public void TearDown()
        {
            client?.Dispose();
            factory?.Dispose();

            if (factory is not null && File.Exists(factory.StorePath))
            {
                File.Delete(factory.StorePath);
            }
        }
    }
}