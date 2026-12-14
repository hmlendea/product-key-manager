using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using ProductKeyManager.Service.Models;

namespace ProductKeyManager.UnitTests.Service.Models
{
    [TestFixture]
    public sealed class ProductKeyStatusExtendedTests
    {
        private static readonly string[] AllStatusNames =
        [
            "Unknown", "Used", "Vacant", "Invalid", "AlreadyOwned", "RequiresBaseProduct", "RegionLocked"
        ];

        [Test]
        public void GivenAllValues_WhenInspectingGetValues_ThenContainsEachStatusExactlyOnce()
        {
            List<string> names = ProductKeyStatus.GetValues()
                .Cast<ProductKeyStatus>()
                .Select(status => status.Name)
                .ToList();

            Assert.That(names, Is.EquivalentTo(AllStatusNames));
            Assert.That(names, Has.Count.EqualTo(7));
            Assert.That(names.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(7));
        }

        [Test]
        public void GivenGetValuesArray_WhenMutatingIt_ThenSubsequentCallIsUnaffected()
        {
            ProductKeyStatus[] firstValues = (ProductKeyStatus[])ProductKeyStatus.GetValues();
            firstValues[0] = ProductKeyStatus.Used;

            ProductKeyStatus[] secondValues = (ProductKeyStatus[])ProductKeyStatus.GetValues();

            Assert.That(secondValues, Has.Length.EqualTo(7));
            Assert.That(secondValues.Cast<ProductKeyStatus>().Select(status => status.Name), Is.EquivalentTo(AllStatusNames));
        }

        [Test]
        public void GivenGetValues_WhenCalledTwice_ThenReturnsDistinctArrayInstances()
        {
            Assert.That(
                ReferenceEquals(ProductKeyStatus.GetValues(), ProductKeyStatus.GetValues()),
                Is.False);
        }

        [TestCase("Unknown", "used")]
        [TestCase("Unknown", "USED")]
        [TestCase("Unknown", "vacant")]
        [TestCase("Unknown", "INVALID")]
        [TestCase("Unknown", " Used")]
        [TestCase("Unknown", "Used ")]
        [TestCase("Unknown", "U s e d")]
        [TestCase("Unknown", "Used\n")]
        [TestCase("Unknown", "\tVacant")]
        [TestCase("Unknown", "0")]
        [TestCase("Unknown", "-1")]
        [TestCase("Unknown", "Nucilandia")]
        public void GivenNonExactName_WhenFromStringIsCalled_ThenReturnsUnknown(string expectedName, string name)
        {
            Assert.That(ProductKeyStatus.FromString(name).Name, Is.EqualTo(expectedName));
        }

        [TestCase("Unknown")]
        [TestCase("Used")]
        [TestCase("Vacant")]
        [TestCase("Invalid")]
        [TestCase("AlreadyOwned")]
        [TestCase("RequiresBaseProduct")]
        [TestCase("RegionLocked")]
        public void GivenExactName_WhenFromStringIsCalled_ThenReturnsSingletonInstance(string name)
        {
            ProductKeyStatus status = ProductKeyStatus.FromString(name);
            ProductKeyStatus? singleton = AllStatusNames
                .Select(statusName => ProductKeyStatus.FromString(statusName))
                .First(candidate => candidate.Name == name);

            Assert.That(ReferenceEquals(status, singleton), Is.True);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("   ")]
        [TestCase("\t")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        public void GivenBlankName_WhenFromStringIsCalled_ThenReturnsUnknownSingleton(string? name)
        {
            Assert.That(
                ReferenceEquals(ProductKeyStatus.FromString(name), ProductKeyStatus.Unknown),
                Is.True);
        }

        [Test]
        public void GivenEachStatus_WhenImplicitlyConvertedToString_ThenReturnsName()
        {
            List<string> convertedNames = ProductKeyStatus.GetValues()
                .Cast<ProductKeyStatus>()
                .Select(status => (string)status)
                .ToList();

            Assert.That(convertedNames, Is.EquivalentTo(AllStatusNames));
        }

        [Test]
        public void GivenNullStatus_WhenImplicitlyConvertedToString_ThenReturnsEmpty()
            => Assert.That((string)(ProductKeyStatus?)null, Is.Empty);

        [TestCase("Used")]
        [TestCase("Vacant")]
        [TestCase("RegionLocked")]
        public void GivenStatus_WhenImplicitlyConvertedToString_ThenEqualsName(string name)
        {
            string converted = ProductKeyStatus.FromString(name);

            Assert.That(converted, Is.EqualTo(name));
        }

        [TestCase("Unknown")]
        [TestCase("Used")]
        [TestCase("Vacant")]
        [TestCase("Invalid")]
        [TestCase("AlreadyOwned")]
        [TestCase("RequiresBaseProduct")]
        [TestCase("RegionLocked")]
        public void GivenStatus_WhenToStringIsCalled_ThenReturnsName(string name)
            => Assert.That(ProductKeyStatus.FromString(name).ToString(), Is.EqualTo(name));

        [TestCase("Unknown", "Used")]
        [TestCase("Used", "Vacant")]
        [TestCase("Vacant", "Invalid")]
        [TestCase("Invalid", "AlreadyOwned")]
        [TestCase("AlreadyOwned", "RequiresBaseProduct")]
        [TestCase("RequiresBaseProduct", "RegionLocked")]
        public void GivenDifferentStatuses_WhenGetHashCodeIsCalled_ThenHashesDifferOrNamesDiffer(string firstName, string secondName)
        {
            ProductKeyStatus firstStatus = ProductKeyStatus.FromString(firstName);
            ProductKeyStatus secondStatus = ProductKeyStatus.FromString(secondName);

            Assert.That(firstStatus.Name, Is.Not.EqualTo(secondStatus.Name));
            Assert.That(firstStatus.GetHashCode() == secondStatus.GetHashCode(), Is.False);
        }

        [TestCase("Unknown")]
        [TestCase("Used")]
        [TestCase("Vacant")]
        [TestCase("Invalid")]
        [TestCase("AlreadyOwned")]
        [TestCase("RequiresBaseProduct")]
        [TestCase("RegionLocked")]
        public void GivenStatus_WhenComparedToItself_ThenEqualityOperatorsAgree(string name)
        {
            ProductKeyStatus status = ProductKeyStatus.FromString(name);
            ProductKeyStatus sameStatus = ProductKeyStatus.FromString(name);

            Assert.That(status == sameStatus, Is.True);
            Assert.That(status != sameStatus, Is.False);
            Assert.That(status.Equals(sameStatus), Is.True);
        }

        [Test]
        public void GivenNullAndStatus_WhenUsingNotEquals_ThenReturnsTrueForBothOrders()
        {
            ProductKeyStatus? nullStatus = null;

            Assert.That(nullStatus != ProductKeyStatus.Used, Is.True);
            Assert.That(ProductKeyStatus.Used != nullStatus, Is.True);
        }

        [Test]
        public void GivenStatus_WhenEqualsIsCalledWithBoxedStatusOfSameName_ThenReturnsTrue()
            => Assert.That(
                ProductKeyStatus.Used.Equals((object)ProductKeyStatus.FromString("Used")),
                Is.True);

        [Test]
        public void GivenStatus_WhenEqualsIsCalledWithBoxedNameString_ThenReturnsFalse()
            => Assert.That(
                ProductKeyStatus.Used.Equals((object)"Used"),
                Is.False);

        [Test]
        public void GivenStaticProperties_WhenComparedToFromStringResults_ThenAreSameInstance()
        {
            Assert.That(ReferenceEquals(ProductKeyStatus.Unknown, ProductKeyStatus.FromString("Unknown")), Is.True);
            Assert.That(ReferenceEquals(ProductKeyStatus.Used, ProductKeyStatus.FromString("Used")), Is.True);
            Assert.That(ReferenceEquals(ProductKeyStatus.Vacant, ProductKeyStatus.FromString("Vacant")), Is.True);
            Assert.That(ReferenceEquals(ProductKeyStatus.Invalid, ProductKeyStatus.FromString("Invalid")), Is.True);
            Assert.That(ReferenceEquals(ProductKeyStatus.AlreadyOwned, ProductKeyStatus.FromString("AlreadyOwned")), Is.True);
            Assert.That(ReferenceEquals(ProductKeyStatus.RequiresBaseProduct, ProductKeyStatus.FromString("RequiresBaseProduct")), Is.True);
            Assert.That(ReferenceEquals(ProductKeyStatus.RegionLocked, ProductKeyStatus.FromString("RegionLocked")), Is.True);
        }
    }
}
