using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json;

using NuciAPI.Requests;
using NuciAPI.Responses;

using NUnit.Framework;

using ProductKeyManager.Api.Models;

namespace ProductKeyManager.UnitTests.Api.Models
{
    [TestFixture]
    public sealed class ApiModelsExtendedTests
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = null };

        [Test]
        public void GivenDefaults_WhenAddProductKeyRequestIsCreated_ThenAllFieldsAreNull()
        {
            AddProductKeyRequest request = new();

            Assert.That(request.StoreName, Is.Null);
            Assert.That(request.ProductName, Is.Null);
            Assert.That(request.Key, Is.Null);
            Assert.That(request.Owner, Is.Null);
            Assert.That(request.Comment, Is.Null);
            Assert.That(request.Status, Is.Null);
            Assert.That(request.HmacToken, Is.Null);
        }

        [Test]
        public void GivenDefaults_WhenUpdateProductKeyRequestIsCreated_ThenAllFieldsAreNull()
        {
            UpdateProductKeyRequest request = new();

            Assert.That(request.StoreName, Is.Null);
            Assert.That(request.ProductName, Is.Null);
            Assert.That(request.Key, Is.Null);
            Assert.That(request.Owner, Is.Null);
            Assert.That(request.Comment, Is.Null);
            Assert.That(request.Status, Is.Null);
        }

        [Test]
        public void GivenDefaults_WhenGetProductKeyRequestIsCreated_ThenFieldsAreNullAndCountIsOne()
        {
            GetProductKeyRequest request = new();

            Assert.That(request.StoreName, Is.Null);
            Assert.That(request.ProductName, Is.Null);
            Assert.That(request.Key, Is.Null);
            Assert.That(request.Owner, Is.Null);
            Assert.That(request.Status, Is.Null);
            Assert.That(request.Count, Is.EqualTo(1));
        }

        [Test]
        public void GivenDefaults_WhenProductKeyObjectIsCreated_ThenAllFieldsAreNull()
        {
            ProductKeyObject productKeyObject = new();

            Assert.That(productKeyObject.Store, Is.Null);
            Assert.That(productKeyObject.Product, Is.Null);
            Assert.That(productKeyObject.Key, Is.Null);
            Assert.That(productKeyObject.Owner, Is.Null);
            Assert.That(productKeyObject.Comment, Is.Null);
            Assert.That(productKeyObject.Status, Is.Null);
        }

        [Test]
        public void GivenDefaults_WhenGetProductKeyResponseIsCreated_ThenSuccessDefaultsApply()
        {
            GetProductKeyResponse response = new(new ProductKeyObject());

            Assert.That(response.IsSuccessful, Is.True);
            Assert.That(response.Message, Is.EqualTo("Operation completed successfully."));
            Assert.That(response.Code, Is.EqualTo("SUCCESS"));
            Assert.That(response.Content, Is.Null);
            Assert.That(response.HmacToken, Is.Null);
        }

        [Test]
        public void GivenEmptyCollection_WhenResponseIsSerialised_ThenJsonHasExactShape()
        {
            GetProductKeyResponse response = new(new List<ProductKeyObject>());

            string json = JsonSerializer.Serialize(response, JsonOptions);

            Assert.That(
                json,
                Is.EqualTo("{\"products\":[],\"count\":0,\"success\":true,\"content\":null,\"message\":\"Operation completed successfully.\",\"code\":\"SUCCESS\",\"hmac\":null}"));
        }

        [Test]
        public void GivenFullyPopulatedObject_WhenResponseIsSerialised_ThenJsonUsesShortPropertyNames()
        {
            ProductKeyObject productKeyObject = new()
            {
                Store = "NucilandiaSteam",
                Product = "DarkSoulsIII",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                Comment = "A gift from Astora.",
                Status = "Vacant"
            };
            GetProductKeyResponse response = new(productKeyObject);

            string json = JsonSerializer.Serialize(response, JsonOptions);

            Assert.That(json, Does.Contain("\"store\":\"NucilandiaSteam\""));
            Assert.That(json, Does.Contain("\"product\":\"DarkSoulsIII\""));
            Assert.That(json, Does.Contain("\"key\":\"DARK-SOUL-S613-MNOP\""));
            Assert.That(json, Does.Contain("\"owner\":\"solaire_of_astora\""));
            Assert.That(json, Does.Contain("\"comment\":\"A gift from Astora.\""));
            Assert.That(json, Does.Contain("\"status\":\"Vacant\""));
            Assert.That(json, Does.Contain("\"products\":["));
            Assert.That(json, Does.Contain("\"count\":1"));
        }

        [Test]
        public void GivenFullyPopulatedRequest_WhenSerialised_ThenAddRequestJsonIsExact()
        {
            AddProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                Comment = "A gift from Astora.",
                Status = "Vacant"
            };

            string json = JsonSerializer.Serialize(request, JsonOptions);

            Assert.That(
                json,
                Is.EqualTo("{\"store\":\"NucilandiaSteam\",\"product\":\"DarkSouls\",\"key\":\"DARK-SOUL-S613-MNOP\",\"owner\":\"solaire_of_astora\",\"comment\":\"A gift from Astora.\",\"status\":\"Vacant\"}"));
        }

        [Test]
        public void GivenDefaults_WhenGetRequestIsSerialised_ThenJsonIsExact()
        {
            GetProductKeyRequest request = new();

            string json = JsonSerializer.Serialize(request, JsonOptions);

            Assert.That(
                json,
                Is.EqualTo("{\"store\":null,\"product\":null,\"key\":null,\"owner\":null,\"status\":null,\"count\":1}"));
        }

        [Test]
        public void GivenDefaults_WhenUpdateRequestIsSerialised_ThenJsonIsExact()
        {
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };

            string json = JsonSerializer.Serialize(request, JsonOptions);

            Assert.That(
                json,
                Is.EqualTo("{\"store\":null,\"product\":null,\"key\":\"DARK-SOUL-S613-MNOP\",\"owner\":null,\"comment\":null,\"status\":null}"));
        }

        [Test]
        public void GivenShortNamedJson_WhenDeserialisedToGetRequest_ThenPropertiesArePopulated()
        {
            string json = "{\"store\":\"NucilandiaSteam\",\"product\":\"DarkSouls\",\"key\":\"DARK-SOUL-S613-MNOP\",\"owner\":\"solaire_of_astora\",\"status\":\"Vacant\",\"count\":42,\"hmac\":\"token-42\"}";

            GetProductKeyRequest? request = JsonSerializer.Deserialize<GetProductKeyRequest>(json, JsonOptions);

            ArgumentNullException.ThrowIfNull(request);
            Assert.That(request.StoreName, Is.EqualTo("NucilandiaSteam"));
            Assert.That(request.ProductName, Is.EqualTo("DarkSouls"));
            Assert.That(request.Key, Is.EqualTo("DARK-SOUL-S613-MNOP"));
            Assert.That(request.Owner, Is.EqualTo("solaire_of_astora"));
            Assert.That(request.Status, Is.EqualTo("Vacant"));
            Assert.That(request.Count, Is.EqualTo(42));
            Assert.That(request.HmacToken, Is.Null);
        }

        [Test]
        public void GivenShortNamedJson_WhenDeserialisedToAddRequest_ThenPropertiesArePopulated()
        {
            string json = "{\"store\":\"NucilandiaGog\",\"product\":\"Sekiro\",\"key\":\"SEKIRO-S613-CCC3\",\"owner\":null,\"comment\":null,\"status\":\"Used\"}";

            AddProductKeyRequest? request = JsonSerializer.Deserialize<AddProductKeyRequest>(json, JsonOptions);

            ArgumentNullException.ThrowIfNull(request);
            Assert.That(request.StoreName, Is.EqualTo("NucilandiaGog"));
            Assert.That(request.ProductName, Is.EqualTo("Sekiro"));
            Assert.That(request.Key, Is.EqualTo("SEKIRO-S613-CCC3"));
            Assert.That(request.Status, Is.EqualTo("Used"));
        }

        [Test]
        public void GivenMissingCount_WhenDeserialisedToGetRequest_ThenCountStaysAtDefault()
        {
            string json = "{\"store\":\"NucilandiaSteam\"}";

            GetProductKeyRequest? request = JsonSerializer.Deserialize<GetProductKeyRequest>(json, JsonOptions);

            ArgumentNullException.ThrowIfNull(request);
            Assert.That(request.Count, Is.EqualTo(1));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(42)]
        [TestCase(1000)]
        public void GivenCountInRange_WhenValidated_ThenCountIsValid(int count)
        {
            GetProductKeyRequest request = new() { Count = count };
            List<ValidationResult> results = Validate(request);

            Assert.That(results, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-42)]
        [TestCase(1001)]
        [TestCase(8192)]
        public void GivenCountOutOfRange_WhenValidated_ThenCountIsInvalid(int count)
        {
            GetProductKeyRequest request = new() { Count = count };
            List<ValidationResult> results = Validate(request);

            Assert.That(results, Has.Count.EqualTo(1));
            Assert.That(results[0].MemberNames.First(), Is.EqualTo("Count"));
            Assert.That(results[0].ErrorMessage, Is.EqualTo("Count must be between 1 and 1000."));
        }

        [Test]
        public void GivenSignedRequest_WhenHasValidHMACIsCalled_ThenReturnsTrue()
        {
            GetProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                Status = "Vacant",
                Count = 3
            };
            request.SignHMAC("nucilandia-test-secret-key");

            Assert.That(request.HmacToken, Is.Not.Null.And.Not.Empty);
            Assert.That(request.HasValidHMAC("nucilandia-test-secret-key"), Is.True);
        }

        [Test]
        public void GivenSignedAddRequest_WhenFieldIsMutated_ThenHasValidHMACReturnsFalse()
        {
            AddProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Status = "Vacant"
            };
            request.SignHMAC("nucilandia-test-secret-key");
            request.Status = "Used";

            Assert.That(request.HasValidHMAC("nucilandia-test-secret-key"), Is.False);
        }

        [Test]
        public void GivenSignedResponse_WhenHasValidHMACIsCalled_ThenReturnsTrue()
        {
            GetProductKeyResponse response = new(new ProductKeyObject
            {
                Store = "NucilandiaSteam",
                Product = "DarkSouls",
                Key = "DARK-SOUL-S613-MNOP",
                Status = "Vacant"
            });
            response.SignHMAC("nucilandia-test-secret-key");

            Assert.That(response.HasValidHMAC("nucilandia-test-secret-key"), Is.True);
            Assert.That(response.HasValidHMAC("wrong-secret-key"), Is.False);
        }

        [Test]
        public void GivenUnsignedResponse_WhenSerialisedAfterSigning_ThenCountIsExcludedFromHmac()
        {
            GetProductKeyResponse response = new(new List<ProductKeyObject>
            {
                new() { Key = "DARK-SOUL-S613-AAA1" },
                new() { Key = "DARK-SOUL-S613-BBB2" }
            });
            response.SignHMAC("nucilandia-test-secret-key");

            Assert.That(response.Count, Is.EqualTo(2));
            Assert.That(response.HasValidHMAC("nucilandia-test-secret-key"), Is.True);
        }

        [Test]
        public void GivenNullSingleObject_WhenResponseIsCreated_ThenCollectionContainsNull()
        {
            GetProductKeyResponse response = new((ProductKeyObject?)null!);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
            Assert.That(response.ProductKeys.First(), Is.Null);
            Assert.That(response.Count, Is.EqualTo(1));
        }

        [Test]
        public void GivenNullCollection_WhenCountIsRead_ThenThrowsArgumentNullException()
        {
            GetProductKeyResponse response = new((IEnumerable<ProductKeyObject>)null!);

            Assert.That(
                () => response.Count,
                Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void GivenMutableCollection_WhenItemsAreAddedAfterConstruction_ThenCountReflectsChange()
        {
            List<ProductKeyObject> productKeys = [new() { Key = "DARK-SOUL-S613-AAA1" }];
            GetProductKeyResponse response = new(productKeys);
            productKeys.Add(new ProductKeyObject { Key = "DARK-SOUL-S613-BBB2" });

            Assert.That(response.Count, Is.EqualTo(2));
        }

        [Test]
        public void GivenResponse_WhenBaseTypeIsInspected_ThenSuccessResponseDefaultsAreInherited()
        {
            Assert.That(typeof(GetProductKeyResponse).BaseType, Is.EqualTo(typeof(NuciApiSuccessResponse)));
            Assert.That(typeof(AddProductKeyRequest).BaseType, Is.EqualTo(typeof(NuciApiRequest)));
            Assert.That(typeof(GetProductKeyRequest).BaseType, Is.EqualTo(typeof(NuciApiRequest)));
            Assert.That(typeof(UpdateProductKeyRequest).BaseType, Is.EqualTo(typeof(NuciApiRequest)));
        }

        private static List<ValidationResult> Validate(object instance)
        {
            ValidationContext context = new(instance);
            List<ValidationResult> results = [];

            Validator.TryValidateObject(instance, context, results, validateAllProperties: true);

            return results;
        }
    }
}
