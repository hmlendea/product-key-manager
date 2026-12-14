using System;
using System.Collections.Generic;
using System.Linq;

using NuciLog.Core;

using NUnit.Framework;

using ProductKeyManager.Logging;

namespace ProductKeyManager.UnitTests.Logging
{
    [TestFixture]
    public sealed class LoggingExtendedTests
    {
        [TestCase("StoreName", false)]
        [TestCase("ProductName", false)]
        [TestCase("Owner", false)]
        [TestCase("Comment", false)]
        [TestCase("Status", false)]
        [TestCase("Count", false)]
        [TestCase("Key", true)]
        public void GivenLogInfoKey_WhenInspected_ThenNameAndSensitivityMatch(string expectedName, bool expectedSensitive)
        {
            LogInfoKey logInfoKey = GetLogInfoKey(expectedName);

            Assert.That(logInfoKey.Name, Is.EqualTo(expectedName));
            Assert.That(logInfoKey.IsSensitive, Is.EqualTo(expectedSensitive));
        }

        [Test]
        public void GivenTwoStoreNameKeys_WhenCompared_ThenEqualWithSameHash()
        {
            LogInfoKey firstKey = MyLogInfoKey.StoreName;
            LogInfoKey secondKey = MyLogInfoKey.StoreName;

            Assert.That(firstKey.Equals(secondKey), Is.True);
            Assert.That(firstKey.GetHashCode(), Is.EqualTo(secondKey.GetHashCode()));
            Assert.That(ReferenceEquals(firstKey, secondKey), Is.False);
        }

        [Test]
        public void GivenDifferentKeys_WhenCompared_ThenNotEqual()
        {
            Assert.That(MyLogInfoKey.StoreName.Equals(MyLogInfoKey.ProductName), Is.False);
            Assert.That(MyLogInfoKey.Key.Equals(MyLogInfoKey.Owner), Is.False);
            Assert.That(MyLogInfoKey.Count.Equals(MyLogInfoKey.Status), Is.False);
        }

        [Test]
        public void GivenKeyLogInfo_WhenCreated_ThenCarriesKeyAndValue()
        {
            LogInfo logInfo = new(MyLogInfoKey.Owner, "solaire_of_astora");

            Assert.That(logInfo.Key.Name, Is.EqualTo("Owner"));
            Assert.That(logInfo.Value, Is.EqualTo("solaire_of_astora"));
        }

        [Test]
        public void GivenNullValue_WhenLogInfoIsCreated_ThenValueIsNull()
        {
            LogInfo logInfo = new(MyLogInfoKey.Comment, null);

            Assert.That(logInfo.Value, Is.Null);
        }

        [Test]
        public void GivenCountValue_WhenLogInfoIsCreated_ThenValueIsPreserved()
        {
            LogInfo logInfo = new(MyLogInfoKey.Count, 42);

            Assert.That(logInfo.Value, Is.EqualTo("42"));
        }

        [TestCase("GetProductKey")]
        [TestCase("AddProductKey")]
        [TestCase("UpdateProductKey")]
        public void GivenOperation_WhenInspected_ThenNameMatches(string expectedName)
        {
            Operation operation = GetOperation(expectedName);

            Assert.That(operation.Name, Is.EqualTo(expectedName));
        }

        [Test]
        public void GivenTwoGetProductKeyOperations_WhenCompared_ThenReferenceInequalityButSameName()
        {
            Operation firstOperation = MyOperation.GetProductKey;
            Operation secondOperation = MyOperation.GetProductKey;

            Assert.That(ReferenceEquals(firstOperation, secondOperation), Is.False);
            Assert.That(firstOperation.Name, Is.EqualTo(secondOperation.Name));
            Assert.That(firstOperation.Equals(secondOperation), Is.False);
        }

        [Test]
        public void GivenDifferentOperations_WhenCompared_ThenNamesDiffer()
        {
            Assert.That(MyOperation.AddProductKey.Name, Is.Not.EqualTo(MyOperation.GetProductKey.Name));
            Assert.That(MyOperation.UpdateProductKey.Name, Is.Not.EqualTo(MyOperation.AddProductKey.Name));
        }

        [Test]
        public void GivenOperation_WhenLogInfoIsBuiltFromIt_ThenOperationNameIsRetained()
        {
            List<LogInfo> logInfos =
            [
                new(MyLogInfoKey.StoreName, "NucilandiaSteam"),
                new(MyLogInfoKey.Count, 1)
            ];

            Assert.That(logInfos, Has.Count.EqualTo(2));
            Assert.That(logInfos[0].Key.Name, Is.EqualTo("StoreName"));
            Assert.That(logInfos[1].Key.Name, Is.EqualTo("Count"));
        }

        private static LogInfoKey GetLogInfoKey(string name)
        {
            LogInfoKey[] keys =
            [
                MyLogInfoKey.StoreName,
                MyLogInfoKey.ProductName,
                MyLogInfoKey.Owner,
                MyLogInfoKey.Comment,
                MyLogInfoKey.Status,
                MyLogInfoKey.Count,
                MyLogInfoKey.Key
            ];

            return keys.First(key => key.Name == name);
        }

        private static Operation GetOperation(string name)
        {
            Operation[] operations =
            [
                MyOperation.GetProductKey,
                MyOperation.AddProductKey,
                MyOperation.UpdateProductKey
            ];

            return operations.First(operation => operation.Name == name);
        }
    }
}
