using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Service.Models;

namespace ProductKeyManager.UnitTests.Service.Models
{
    [TestFixture]
    public sealed class ProductKeyModelTests
    {
        [Test]
        public void GivenFreshProductKey_WhenInspected_ThenDefaultsAreEmptyAndUnknown()
        {
            ProductKey productKey = new();

            Assert.That(productKey.Id, Is.Null);
            Assert.That(productKey.StoreName, Is.Null);
            Assert.That(productKey.ProductName, Is.Null);
            Assert.That(productKey.Key, Is.Null);
            Assert.That(productKey.Owner, Is.Null);
            Assert.That(productKey.ConfirmationCode, Is.Null);
            Assert.That(productKey.Comment, Is.Null);
            Assert.That(productKey.Status, Is.EqualTo(ProductKeyStatus.Unknown));
            Assert.That(productKey.AddedDateTime, Is.EqualTo(default(DateTime)));
            Assert.That(productKey.UpdatedDateTime, Is.EqualTo(default(DateTime)));
        }

        [Test]
        public void GivenPopulatedProductKey_WhenInspected_ThenEveryPropertyRoundTrips()
        {
            DateTime addedDateTime = new(2012, 9, 5, 12, 30, 0, DateTimeKind.Utc);
            DateTime updatedDateTime = new(2023, 2, 14, 8, 15, 30, DateTimeKind.Utc);
            ProductKey productKey = new()
            {
                Id = "D613",
                StoreName = "NucilandiaSteam",
                ProductName = "DarkSoulsIII",
                Key = "DARK-SOUL-S613-MNOP",
                Owner = "solaire_of_astora",
                ConfirmationCode = "CONF-CODE-42",
                Comment = "A gift from Astora.",
                Status = ProductKeyStatus.Vacant,
                AddedDateTime = addedDateTime,
                UpdatedDateTime = updatedDateTime
            };

            Assert.That(productKey.Id, Is.EqualTo("D613"));
            Assert.That(productKey.StoreName, Is.EqualTo("NucilandiaSteam"));
            Assert.That(productKey.ProductName, Is.EqualTo("DarkSoulsIII"));
            Assert.That(productKey.Key, Is.EqualTo("DARK-SOUL-S613-MNOP"));
            Assert.That(productKey.Owner, Is.EqualTo("solaire_of_astora"));
            Assert.That(productKey.ConfirmationCode, Is.EqualTo("CONF-CODE-42"));
            Assert.That(productKey.Comment, Is.EqualTo("A gift from Astora."));
            Assert.That(productKey.Status, Is.EqualTo(ProductKeyStatus.Vacant));
            Assert.That(productKey.AddedDateTime, Is.EqualTo(addedDateTime));
            Assert.That(productKey.UpdatedDateTime, Is.EqualTo(updatedDateTime));
        }

        [Test]
        public void GivenFreshProductKey_WhenStatusIsReassigned_ThenNewStatusIsRetained()
        {
            ProductKey productKey = new() { Status = ProductKeyStatus.RegionLocked };

            Assert.That(productKey.Status, Is.EqualTo(ProductKeyStatus.RegionLocked));
            Assert.That(productKey.Status.Name, Is.EqualTo("RegionLocked"));
        }

        [Test]
        public void GivenFreshDataObject_WhenInspected_ThenDefaultsAreNull()
        {
            ProductKeyDataObject dataObject = new();

            Assert.That(dataObject.Id, Is.Null);
            Assert.That(dataObject.StoreName, Is.Null);
            Assert.That(dataObject.ProductName, Is.Null);
            Assert.That(dataObject.Key, Is.Null);
            Assert.That(dataObject.Owner, Is.Null);
            Assert.That(dataObject.ConfirmationCode, Is.Null);
            Assert.That(dataObject.Comment, Is.Null);
            Assert.That(dataObject.Status, Is.Null);
            Assert.That(dataObject.AddedDateTime, Is.Null);
            Assert.That(dataObject.UpdatedDateTime, Is.Null);
        }

        [Test]
        public void GivenPopulatedDataObject_WhenInspected_ThenEveryPropertyRoundTrips()
        {
            ProductKeyDataObject dataObject = new()
            {
                Id = "D613",
                StoreName = "NucilandiaGog",
                ProductName = "Sekiro",
                Key = "SEKIRO-S613-CCC3",
                Owner = "IlarionPintilie",
                ConfirmationCode = "CONF-CODE-42",
                Comment = "Updated by Solaire.",
                Status = "Used",
                AddedDateTime = "2012.09.05T00:00:00.0000+00:00",
                UpdatedDateTime = "2023.02.14T00:00:00.0000+00:00"
            };

            Assert.That(dataObject.Id, Is.EqualTo("D613"));
            Assert.That(dataObject.StoreName, Is.EqualTo("NucilandiaGog"));
            Assert.That(dataObject.ProductName, Is.EqualTo("Sekiro"));
            Assert.That(dataObject.Key, Is.EqualTo("SEKIRO-S613-CCC3"));
            Assert.That(dataObject.Owner, Is.EqualTo("IlarionPintilie"));
            Assert.That(dataObject.ConfirmationCode, Is.EqualTo("CONF-CODE-42"));
            Assert.That(dataObject.Comment, Is.EqualTo("Updated by Solaire."));
            Assert.That(dataObject.Status, Is.EqualTo("Used"));
            Assert.That(dataObject.AddedDateTime, Is.EqualTo("2012.09.05T00:00:00.0000+00:00"));
            Assert.That(dataObject.UpdatedDateTime, Is.EqualTo("2023.02.14T00:00:00.0000+00:00"));
        }

        [Test]
        public void GivenTwoDataObjectsWithSameId_WhenDistinctIsApplied_ThenOnlyOneRemains()
        {
            ProductKeyDataObject firstDataObject = new() { Id = "D613", Key = "DARK-SOUL-S613-MNOP" };
            ProductKeyDataObject secondDataObject = new() { Id = "D613", Key = "DARK-SOUL-S613-MNOP" };
            ProductKeyDataObject thirdDataObject = new() { Id = "D873", Key = "DARK-SOUL-S873-BBB2" };
            List<ProductKeyDataObject> dataObjects = [firstDataObject, secondDataObject, thirdDataObject];

            Assert.That(dataObjects.Distinct().Count(), Is.EqualTo(2));
        }

        [Test]
        public void GivenTwoDataObjectsWithDifferentIds_WhenEqualsIsCalled_ThenReturnsFalse()
        {
            ProductKeyDataObject firstDataObject = new() { Id = "D613" };
            ProductKeyDataObject secondDataObject = new() { Id = "D873" };

            Assert.That(firstDataObject.Equals(secondDataObject), Is.False);
            Assert.That(firstDataObject.GetHashCode() == secondDataObject.GetHashCode(), Is.False);
        }

        [Test]
        public void GivenDataObject_WhenComparedToItself_ThenEqualsReturnsTrue()
        {
            ProductKeyDataObject dataObject = new() { Id = "D613" };

            Assert.That(dataObject.Equals(dataObject), Is.True);
        }
    }
}
