using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using NSubstitute;

using NuciDAL.Repositories;

using NuciLog.Core;

using NUnit.Framework;

using ProductKeyManager.Api.Models;
using ProductKeyManager.Configuration;
using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Service;

namespace ProductKeyManager.UnitTests.Service
{
    [TestFixture]
    public sealed class ProductKeyServiceFilteringAndMappingTests
    {
        private static readonly string DateTimeFormat = "yyyy.MM.ddTHH:mm:ss.ffffzzz";
        private static readonly string TestAddedDateTime = new DateTime(2012, 9, 5, 0, 0, 0, DateTimeKind.Utc).ToString(DateTimeFormat);
        private static readonly string TestSharedSecretKey = "nucilandia-test-secret-key";

        private IFileRepository<ProductKeyDataObject>? repositoryField;
        private ProductKeyService? serviceField;

        private IFileRepository<ProductKeyDataObject> Repository
        {
            get
            {
                ArgumentNullException.ThrowIfNull(repositoryField);

                return repositoryField;
            }
        }

        private ProductKeyService Service
        {
            get
            {
                ArgumentNullException.ThrowIfNull(serviceField);

                return serviceField;
            }
        }

        [SetUp]
        public void SetUp()
        {
            repositoryField = Substitute.For<IFileRepository<ProductKeyDataObject>>();
            SecuritySettings securitySettings = new() { SharedSecretKey = TestSharedSecretKey };
            ILogger logger = Substitute.For<ILogger>();
            serviceField = new ProductKeyService(repositoryField, securitySettings, logger);
        }

        [Test]
        public void GivenWhitespaceFilters_WhenGetProductKeyIsCalled_ThenReturnsAllEntities()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new()
            {
                StoreName = "   ",
                ProductName = "\t",
                Key = " ",
                Owner = string.Empty,
                Status = "\n",
                Count = 10
            };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(3));
        }

        [Test]
        public void GivenFullyAnchoredRegexFilter_WhenGetProductKeyIsCalled_ThenMatchesWholeValue()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "^NucilandiaSteam$", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(2));
        }

        [Test]
        public void GivenAlternationRegexFilter_WhenGetProductKeyIsCalled_ThenMatchesAnyAlternative()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { ProductName = "^DarkSouls$|^Sekiro$", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(3));
        }

        [Test]
        public void GivenWildcardAnchoredRegexFilter_WhenGetProductKeyIsCalled_ThenMatchesPattern()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { ProductName = "^Dark.*$", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(2));
        }

        [Test]
        public void GivenUnanchoredWildcardFilter_WhenGetProductKeyIsCalled_ThenTreatedAsLiteralAndThrows()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { ProductName = "Dark.*", Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenSingleCaretFilter_WhenGetProductKeyIsCalled_ThenMatchesEveryValue()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "^", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(3));
        }

        [Test]
        public void GivenSingleDollarFilter_WhenGetProductKeyIsCalled_ThenMatchesEveryValue()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "$", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(3));
        }

        [Test]
        public void GivenInvalidAnchoredRegexFilter_WhenGetProductKeyIsCalled_ThenThrowsRegexParseException()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "^[invalid", Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<RegexParseException>());
        }

        [Test]
        public void GivenSubstringFilterWithoutAnchors_WhenGetProductKeyIsCalled_ThenThrows()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "Steam", Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenFilterWithDifferentCase_WhenGetProductKeyIsCalled_ThenThrows()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "nucilandiasteam", Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenFilterWithRegexSpecialCharacters_WhenGetProductKeyIsCalled_ThenMatchesLiterally()
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "Dark.Souls+III", "Vacant");
            Repository.GetAll().Returns([entity]);
            GetProductKeyRequest request = new() { ProductName = "Dark.Souls+III", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.First().Product, Is.EqualTo("Dark.Souls+III"));
        }

        [Test]
        public void GivenStoreMatchesButStatusDoesNot_WhenGetProductKeyIsCalled_ThenThrows()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "NucilandiaSteam", Status = "Used", Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAllFiltersMatchOneEntity_WhenGetProductKeyIsCalled_ThenReturnsOnlyThatEntity()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new()
            {
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSouls",
                Key = "DARK-SOUL-S613-AAA1",
                Owner = "solaire_of_astora",
                Status = "Vacant",
                Count = 10
            };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
            Assert.That(response.ProductKeys.First().Key, Is.EqualTo("DARK-SOUL-S613-AAA1"));
        }

        [Test]
        public void GivenEntityWithNullProductName_WhenFilteringByProductName_ThenEntityIsExcluded()
        {
            IEnumerable<ProductKeyDataObject> entities =
            [
                CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", null, "Vacant"),
                CreateTestEntity("DARK-SOUL-S613-BBB2", "NucilandiaSteam", "DarkSouls", "Vacant")
            ];
            Repository.GetAll().Returns(entities);
            GetProductKeyRequest request = new() { ProductName = "DarkSouls", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
            Assert.That(response.ProductKeys.First().Key, Is.EqualTo("DARK-SOUL-S613-BBB2"));
        }

        [Test]
        public void GivenEntityWithNullKey_WhenFilteringByKey_ThenEntityIsExcluded()
        {
            IEnumerable<ProductKeyDataObject> entities =
            [
                CreateTestEntity(null, "NucilandiaSteam", "DarkSouls", "Vacant"),
                CreateTestEntity("DARK-SOUL-S613-BBB2", "NucilandiaSteam", "DarkSouls", "Vacant")
            ];
            Repository.GetAll().Returns(entities);
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-BBB2", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
        }

        [Test]
        public void GivenEntityWithNullStatus_WhenFilteringByStatus_ThenEntityIsExcluded()
        {
            IEnumerable<ProductKeyDataObject> entities =
            [
                CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", null),
                CreateTestEntity("DARK-SOUL-S613-BBB2", "NucilandiaSteam", "DarkSouls", "Vacant")
            ];
            Repository.GetAll().Returns(entities);
            GetProductKeyRequest request = new() { Status = "Vacant", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.First().Key, Is.EqualTo("DARK-SOUL-S613-BBB2"));
        }

        [Test]
        public void GivenEntityWithEmptyStoreName_WhenFilteringByStoreName_ThenEntityIsExcluded()
        {
            IEnumerable<ProductKeyDataObject> entities =
            [
                CreateTestEntity("DARK-SOUL-S613-AAA1", string.Empty, "DarkSouls", "Vacant"),
                CreateTestEntity("DARK-SOUL-S613-BBB2", "NucilandiaSteam", "DarkSouls", "Vacant")
            ];
            Repository.GetAll().Returns(entities);
            GetProductKeyRequest request = new() { StoreName = "NucilandiaSteam", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
        }

        [Test]
        public void GivenDuplicateEntitiesWithSameId_WhenGetProductKeyIsCalled_ThenReturnsOneKey()
        {
            ProductKeyDataObject first = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant");
            ProductKeyDataObject duplicate = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.GetAll().Returns([first, duplicate]);
            GetProductKeyRequest request = new() { Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
        }

        [Test]
        public void GivenSameKeyInstanceTwice_WhenGetProductKeyIsCalled_ThenReturnsOneKey()
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.GetAll().Returns([entity, entity]);
            GetProductKeyRequest request = new() { Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.Count(), Is.EqualTo(1));
        }

        [Test]
        public void GivenEntitiesWithDifferentProducts_WhenGetProductKeyIsCalled_ThenOrdersByProductNameThenKey()
        {
            IEnumerable<ProductKeyDataObject> entities =
            [
                CreateTestEntity("DARK-SOUL-S613-ZZZ9", "NucilandiaSteam", "DarkSouls", "Vacant"),
                CreateTestEntity("BLOOD-BORN-S613-AAA1", "NucilandiaSteam", "BloodBorne", "Vacant"),
                CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant")
            ];
            Repository.GetAll().Returns(entities);
            GetProductKeyRequest request = new() { Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);
            List<string?> keys = response.ProductKeys.Select(productKey => productKey.Key).ToList();

            Assert.That(
                keys,
                Is.EqualTo(new List<string?> { "BLOOD-BORN-S613-AAA1", "DARK-SOUL-S613-AAA1", "DARK-SOUL-S613-ZZZ9" }));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-42)]
        public void GivenNonPositiveCount_WhenGetProductKeyIsCalled_ThenThrowsInvalidOperationException(int count)
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { Count = count };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenNoMatchingKey_WhenGetProductKeyIsCalled_ThenExceptionMessageIsExact()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { StoreName = "Astora", Count = 1 };

            InvalidOperationException? exception = Assert.Throws<InvalidOperationException>(() => Service.GetProductKey(request));

            ArgumentNullException.ThrowIfNull(exception);
            Assert.That(exception.Message, Is.EqualTo("No key found for the given filters."));
        }

        [Test]
        public void GivenMatchingEntity_WhenGetProductKeyIsCalled_ThenResponseIsSignedWithSharedSecret()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { Count = 1 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.HmacToken, Is.Not.Null.And.Not.Empty);
            Assert.That(response.HasValidHMAC(TestSharedSecretKey), Is.True);
        }

        [Test]
        public void GivenMatchingEntity_WhenGetProductKeyIsCalled_ThenResponseFailsValidationWithWrongSecret()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { Count = 1 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.HasValidHMAC("wrong-secret-key"), Is.False);
        }

        [Test]
        public void GivenMatchingEntity_WhenGetProductKeyIsCalled_ThenMapsEveryApiField()
        {
            Repository.GetAll().Returns(CreateEntities());
            GetProductKeyRequest request = new() { Key = "DARK-SOUL-S613-AAA1", Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);
            ProductKeyObject productKey = response.ProductKeys.First();

            Assert.That(productKey.Store, Is.EqualTo("NucilandiaSteam"));
            Assert.That(productKey.Product, Is.EqualTo("DarkSouls"));
            Assert.That(productKey.Key, Is.EqualTo("DARK-SOUL-S613-AAA1"));
            Assert.That(productKey.Owner, Is.EqualTo("solaire_of_astora"));
            Assert.That(productKey.Comment, Is.EqualTo("A gift from Astora."));
            Assert.That(productKey.Status, Is.EqualTo("Vacant"));
        }

        [TestCase("Used")]
        [TestCase("Invalid")]
        [TestCase("AlreadyOwned")]
        [TestCase("RequiresBaseProduct")]
        [TestCase("RegionLocked")]
        [TestCase("Unknown")]
        public void GivenEntityWithKnownStatus_WhenGetProductKeyIsCalled_ThenStatusIsPreserved(string status)
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", status);
            Repository.GetAll().Returns([entity]);
            GetProductKeyRequest request = new() { Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.First().Status, Is.EqualTo(status));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("nonsense")]
        [TestCase("used")]
        public void GivenEntityWithUnrecognisedStatus_WhenGetProductKeyIsCalled_ThenStatusBecomesUnknown(string? status)
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", status);
            Repository.GetAll().Returns([entity]);
            GetProductKeyRequest request = new() { Count = 10 };

            GetProductKeyResponse response = Service.GetProductKey(request);

            Assert.That(response.ProductKeys.First().Status, Is.EqualTo("Unknown"));
        }

        [Test]
        public void GivenEntityWithMalformedAddedDateTime_WhenGetProductKeyIsCalled_ThenThrowsFormatException()
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant");
            entity.AddedDateTime = "not-a-date";
            Repository.GetAll().Returns([entity]);
            GetProductKeyRequest request = new() { Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<FormatException>());
        }

        [Test]
        public void GivenEntityWithNullAddedDateTime_WhenGetProductKeyIsCalled_ThenThrowsFormatException()
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant");
            entity.AddedDateTime = null;
            Repository.GetAll().Returns([entity]);
            GetProductKeyRequest request = new() { Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<FormatException>());
        }

        [Test]
        public void GivenEntityWithMalformedUpdatedDateTime_WhenGetProductKeyIsCalled_ThenThrowsFormatException()
        {
            ProductKeyDataObject entity = CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant");
            entity.UpdatedDateTime = "2012-09-05";
            Repository.GetAll().Returns([entity]);
            GetProductKeyRequest request = new() { Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<FormatException>());
        }

        [Test]
        public void GivenNullKey_WhenAddProductKeyIsCalled_ThenUsesEmptyKeyIdentifier()
        {
            AddProductKeyRequest request = CreateAddRequest(null, "NucilandiaSteam", "DarkSouls");
            string expectedId = ComputeKeyId(string.Empty);

            Service.AddProductKey(request);

            Repository.Received(1).Add(Arg.Is<ProductKeyDataObject>(entity => entity.Id == expectedId));
        }

        [Test]
        public void GivenEmptyKey_WhenAddProductKeyIsCalled_ThenUsesEmptyKeyIdentifier()
        {
            AddProductKeyRequest request = CreateAddRequest(string.Empty, "NucilandiaSteam", "DarkSouls");
            string expectedId = ComputeKeyId(string.Empty);

            Service.AddProductKey(request);

            Repository.Received(1).Add(Arg.Is<ProductKeyDataObject>(entity => entity.Id == expectedId));
        }

        [Test]
        public void GivenNullAndEmptyKeys_WhenAddProductKeyIsCalled_ThenIdentifiersCoincide()
        {
            Service.AddProductKey(CreateAddRequest(null, "NucilandiaSteam", "DarkSouls"));
            Service.AddProductKey(CreateAddRequest(string.Empty, "NucilandiaSteam", "DarkSouls"));
            List<ProductKeyDataObject> capturedEntities = CaptureAddedEntities(2);

            Assert.That(capturedEntities[0].Id, Is.EqualTo(ComputeKeyId(string.Empty)));
            Assert.That(capturedEntities[1].Id, Is.EqualTo(ComputeKeyId(string.Empty)));
        }

        [Test]
        public void GivenValidKey_WhenAddProductKeyIsCalled_ThenIdentifierIsParseableGuid()
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls"));
            ProductKeyDataObject capturedEntity = CaptureAddedEntity();

            Assert.That(Guid.TryParse(capturedEntity.Id, out Guid parsedId), Is.True);
            Assert.That(parsedId, Is.Not.EqualTo(Guid.Empty));
        }

        [Test]
        public void GivenDifferentKeys_WhenAddProductKeyIsCalled_ThenIdentifiersDiffer()
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls"));
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-BBB2", "NucilandiaSteam", "DarkSouls"));
            List<ProductKeyDataObject> capturedEntities = CaptureAddedEntities(2);

            Assert.That(capturedEntities[0].Id, Is.Not.EqualTo(capturedEntities[1].Id));
        }

        [Test]
        public void GivenSameKeyTwice_WhenAddProductKeyIsCalled_ThenIdentifiersCoincide()
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls"));
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls"));
            List<ProductKeyDataObject> capturedEntities = CaptureAddedEntities(2);

            Assert.That(capturedEntities[0].Id, Is.EqualTo(capturedEntities[1].Id));
        }

        [Test]
        public void GivenNullOwnerAndComment_WhenAddProductKeyIsCalled_ThenPreservesNulls()
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls"));

            Repository.Received(1).Add(Arg.Is<ProductKeyDataObject>(entity => entity.Owner == null && entity.Comment == null));
        }

        [Test]
        public void GivenValidRequest_WhenAddProductKeyIsCalled_ThenConfirmationCodeIsNull()
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls"));

            Repository.Received(1).Add(Arg.Is<ProductKeyDataObject>(entity => entity.ConfirmationCode == null));
        }

        [TestCase("Used")]
        [TestCase("Vacant")]
        [TestCase("Invalid")]
        [TestCase("AlreadyOwned")]
        [TestCase("RequiresBaseProduct")]
        [TestCase("RegionLocked")]
        [TestCase("Unknown")]
        public void GivenKnownStatus_WhenAddProductKeyIsCalled_ThenStoresStatus(string status)
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", status: status));

            Repository.Received(1).Add(Arg.Is<ProductKeyDataObject>(entity => entity.Status == status));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("nonsense")]
        [TestCase("vacant")]
        public void GivenUnrecognisedStatus_WhenAddProductKeyIsCalled_ThenStoresUnknown(string? status)
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", status: status));

            Repository.Received(1).Add(Arg.Is<ProductKeyDataObject>(entity => entity.Status == "Unknown"));
        }

        [Test]
        public void GivenValidRequest_WhenAddProductKeyIsCalled_ThenTimestampsUseExactFormat()
        {
            Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls"));
            ProductKeyDataObject capturedEntity = CaptureAddedEntity();
            ArgumentNullException.ThrowIfNull(capturedEntity.AddedDateTime);
            ArgumentNullException.ThrowIfNull(capturedEntity.UpdatedDateTime);
            DateTime parsedAdded = DateTime.ParseExact(
                capturedEntity.AddedDateTime,
                DateTimeFormat,
                CultureInfo.InvariantCulture);
            DateTime parsedUpdated = DateTime.ParseExact(
                capturedEntity.UpdatedDateTime,
                DateTimeFormat,
                CultureInfo.InvariantCulture);

            Assert.That(parsedAdded, Is.EqualTo(parsedUpdated));
        }

        [Test]
        public void GivenRepositoryAddThrows_WhenAddProductKeyIsCalled_ThenPropagatesAndSkipsSaveChanges()
        {
            Repository.When(repository => repository.Add(Arg.Any<ProductKeyDataObject>()))
                .Throw(new InvalidOperationException("store unavailable"));

            Assert.That(
                () => Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls")),
                Throws.TypeOf<InvalidOperationException>());
            Repository.DidNotReceive().SaveChanges();
        }

        [Test]
        public void GivenRepositorySaveChangesThrows_WhenAddProductKeyIsCalled_ThenPropagates()
        {
            Repository.When(repository => repository.SaveChanges())
                .Throw(new InvalidOperationException("disk full"));

            Assert.That(
                () => Service.AddProductKey(CreateAddRequest("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls")),
                Throws.TypeOf<InvalidOperationException>());
            Repository.Received(1).Add(Arg.Any<ProductKeyDataObject>());
        }

        [Test]
        public void GivenAllFieldsSupplied_WhenUpdateProductKeyIsCalled_ThenUpdatesEveryField()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity(
                "DARK-SOUL-S613-MNOP", "OldStore", "OldProduct", "Vacant",
                owner: "OldOwner", comment: "Old comment.");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new()
            {
                Key = "DARK-SOUL-S613-MNOP",
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSoulsIII",
                Owner = "solaire_of_astora",
                Comment = "New comment.",
                Status = "Used"
            };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity =>
                entity.StoreName == "NucilandiaSteam" &&
                entity.ProductName == "DarkSoulsIII" &&
                entity.Owner == "solaire_of_astora" &&
                entity.Comment == "New comment." &&
                entity.Status == "Used"));
        }

        [Test]
        public void GivenWhitespaceStoreName_WhenUpdateProductKeyIsCalled_ThenPreservesExistingStoreName()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", StoreName = "   " };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity => entity.StoreName == "NucilandiaSteam"));
        }

        [Test]
        public void GivenWhitespaceProductName_WhenUpdateProductKeyIsCalled_ThenPreservesExistingProductName()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", ProductName = "\t" };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity => entity.ProductName == "DarkSouls"));
        }

        [Test]
        public void GivenEmptyOwner_WhenUpdateProductKeyIsCalled_ThenPreservesExistingOwner()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity(
                "DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant", owner: "IlarionPintilie");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Owner = string.Empty };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity => entity.Owner == "IlarionPintilie"));
        }

        [Test]
        public void GivenNullComment_WhenUpdateProductKeyIsCalled_ThenPreservesExistingComment()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity(
                "DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant", comment: "Original comment.");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Comment = null };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity => entity.Comment == "Original comment."));
        }

        [TestCase("Used")]
        [TestCase("Invalid")]
        [TestCase("AlreadyOwned")]
        [TestCase("RequiresBaseProduct")]
        [TestCase("RegionLocked")]
        public void GivenKnownStatus_WhenUpdateProductKeyIsCalled_ThenStoresStatus(string status)
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = status };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity => entity.Status == status));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("nonsense")]
        [TestCase("used")]
        public void GivenUnrecognisedStatus_WhenUpdateProductKeyIsCalled_ThenPreservesExistingStatus(string status)
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = status };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Is<ProductKeyDataObject>(entity => entity.Status == "Vacant"));
        }

        [Test]
        public void GivenUpdate_WhenUpdateProductKeyIsCalled_ThenPreservesIdentityKeyAddedAndConfirmationCode()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            existingEntity.ConfirmationCode = "CONF-CODE-42";
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = "Used" };

            Service.UpdateProductKey(request);
            ProductKeyDataObject capturedEntity = CaptureUpdatedEntity(Repository);

            Assert.That(capturedEntity.Id, Is.EqualTo(existingEntity.Id));
            Assert.That(capturedEntity.Key, Is.EqualTo("DARK-SOUL-S613-MNOP"));
            ArgumentNullException.ThrowIfNull(capturedEntity.AddedDateTime);
            DateTime parsedAdded = DateTime.ParseExact(
                capturedEntity.AddedDateTime,
                DateTimeFormat,
                CultureInfo.InvariantCulture);
            DateTime expectedAdded = DateTime.ParseExact(
                TestAddedDateTime,
                DateTimeFormat,
                CultureInfo.InvariantCulture);

            Assert.That(parsedAdded, Is.EqualTo(expectedAdded));
            Assert.That(capturedEntity.ConfirmationCode, Is.EqualTo("CONF-CODE-42"));
        }

        [Test]
        public void GivenUpdateWithOnlyStatus_WhenUpdateProductKeyIsCalled_ThenRefreshesUpdatedDateTime()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = "Used" };
            DateTime beforeUpdate = DateTime.Now.AddSeconds(-1);

            Service.UpdateProductKey(request);
            ProductKeyDataObject capturedEntity = CaptureUpdatedEntity(Repository);
            ArgumentNullException.ThrowIfNull(capturedEntity.UpdatedDateTime);
            DateTime parsedUpdated = DateTime.ParseExact(
                capturedEntity.UpdatedDateTime,
                DateTimeFormat,
                CultureInfo.InvariantCulture);

            Assert.That(parsedUpdated >= beforeUpdate, Is.True);
            Assert.That(capturedEntity.UpdatedDateTime, Is.Not.EqualTo(TestAddedDateTime));
        }

        [Test]
        public void GivenNoFieldsToChange_WhenUpdateProductKeyIsCalled_ThenStillUpdatesAndSaves()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP" };

            Service.UpdateProductKey(request);

            Repository.Received(1).Update(Arg.Any<ProductKeyDataObject>());
            Repository.Received(1).SaveChanges();
        }

        [Test]
        public void GivenRepositoryGetReturnsNull_WhenUpdateProductKeyIsCalled_ThenThrows()
        {
            Repository.Get(Arg.Any<string>()).Returns((ProductKeyDataObject?)null);
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = "Used" };

            Assert.That(
                () => Service.UpdateProductKey(request),
                Throws.TypeOf<NullReferenceException>());
            Repository.DidNotReceive().Update(Arg.Any<ProductKeyDataObject>());
            Repository.DidNotReceive().SaveChanges();
        }

        [Test]
        public void GivenRepositoryUpdateThrows_WhenUpdateProductKeyIsCalled_ThenPropagatesAndSkipsSaveChanges()
        {
            ProductKeyDataObject existingEntity = CreateTestEntity("DARK-SOUL-S613-MNOP", "NucilandiaSteam", "DarkSouls", "Vacant");
            Repository.Get(Arg.Any<string>()).Returns(existingEntity);
            Repository.When(repository => repository.Update(Arg.Any<ProductKeyDataObject>()))
                .Throw(new InvalidOperationException("update rejected"));
            UpdateProductKeyRequest request = new() { Key = "DARK-SOUL-S613-MNOP", Status = "Used" };

            Assert.That(
                () => Service.UpdateProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
            Repository.DidNotReceive().SaveChanges();
        }

        [Test]
        public void GivenRepositoryGetAllReturnsEmpty_WhenFilteringWithAnchoredRegex_ThenThrowsInvalidOperation()
        {
            Repository.GetAll().Returns([]);
            GetProductKeyRequest request = new() { StoreName = "^Nucilandia", Count = 10 };

            Assert.That(
                () => Service.GetProductKey(request),
                Throws.TypeOf<InvalidOperationException>());
        }

        private ProductKeyDataObject CaptureAddedEntity()
        {
            List<ProductKeyDataObject> capturedEntities = CaptureAddedEntities(1);

            return capturedEntities[0];
        }

        private List<ProductKeyDataObject> CaptureAddedEntities(int expectedCount)
        {
            List<ProductKeyDataObject> capturedEntities = [];

            foreach (NSubstitute.Core.Call call in Repository.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name == "Add")
                {
                    ProductKeyDataObject? capturedEntityCandidate = call.GetArguments()[0] as ProductKeyDataObject;
                    ArgumentNullException.ThrowIfNull(capturedEntityCandidate);
                    capturedEntities.Add(capturedEntityCandidate);
                }
            }

            Assert.That(capturedEntities.Count, Is.EqualTo(expectedCount));

            return capturedEntities;
        }

        private static ProductKeyDataObject CaptureUpdatedEntity(IFileRepository<ProductKeyDataObject> repository)
        {
            ProductKeyDataObject? capturedEntity = null;

            foreach (NSubstitute.Core.Call call in repository.ReceivedCalls())
            {
                if (call.GetMethodInfo().Name == "Update")
                {
                    capturedEntity = call.GetArguments()[0] as ProductKeyDataObject;
                }
            }

            ArgumentNullException.ThrowIfNull(capturedEntity);

            return capturedEntity;
        }

        private static string ComputeKeyId(string key)
            => new Guid(MD5.HashData(Encoding.Default.GetBytes(key))).ToString();

        private static IEnumerable<ProductKeyDataObject> CreateEntities()
        {
            List<ProductKeyDataObject> entities =
            [
                CreateTestEntity("DARK-SOUL-S613-AAA1", "NucilandiaSteam", "DarkSouls", "Vacant", owner: "solaire_of_astora", comment: "A gift from Astora."),
                CreateTestEntity("DARK-SOUL-S873-BBB2", "NucilandiaSteam", "DarkSouls", "Vacant"),
                CreateTestEntity("SEKIRO-S613-CCC3", "NucilandiaGog", "Sekiro", "Used")
            ];

            return entities;
        }

        private static ProductKeyDataObject CreateTestEntity(
            string? key,
            string? storeName,
            string? productName,
            string? status,
            string? owner = null,
            string? comment = null) => new()
        {
            Id = ComputeKeyId(key ?? string.Empty),
            StoreName = storeName,
            ProductName = productName,
            Key = key,
            Owner = owner,
            ConfirmationCode = null,
            Comment = comment,
            Status = status,
            AddedDateTime = TestAddedDateTime,
            UpdatedDateTime = TestAddedDateTime
        };

        private static AddProductKeyRequest CreateAddRequest(
            string? key,
            string storeName,
            string productName,
            string? owner = null,
            string? comment = null,
            string? status = "Vacant") => new()
        {
            Key = key,
            StoreName = storeName,
            ProductName = productName,
            Owner = owner,
            Comment = comment,
            Status = status
        };
    }
}
