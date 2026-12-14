using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using NuciDAL.Repositories;

using NuciExtensions;

using NuciLog.Core;

using ProductKeyManager.Api.Models;
using ProductKeyManager.Configuration;
using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Logging;
using ProductKeyManager.Service.Mapping;
using ProductKeyManager.Service.Models;

namespace ProductKeyManager.Service
{
    public sealed class ProductKeyService(
        IFileRepository<ProductKeyDataObject> productKeyRepository,
        SecuritySettings securitySettings,
        ILogger logger) : IProductKeyService
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

        public GetProductKeyResponse GetProductKey(GetProductKeyRequest request)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.StoreName, request.StoreName),
                new(MyLogInfoKey.ProductName, request.ProductName),
                new(MyLogInfoKey.Key, request.Key),
                new(MyLogInfoKey.Owner, request.Owner),
                new(MyLogInfoKey.Status, request.Status),
                new(MyLogInfoKey.Count, request.Count)
            ];

            logger.Info(MyOperation.GetProductKey, OperationStatus.Started, logInfos);

            IEnumerable<ProductKey> productKeys = FindProductKeys(request, request.Count)
                .OrderBy(productKey => productKey.ProductName)
                .ThenBy(productKey => productKey.Key);

            if (EnumerableExt.IsNullOrEmpty(productKeys))
            {
                InvalidOperationException exception =
                    new("No key found for the given filters.");

                logger.Info(
                    MyOperation.GetProductKey,
                    OperationStatus.Failure,
                    exception,
                    logInfos);

                throw exception;
            }

            GetProductKeyResponse response = new(productKeys.ToApiObjects());
            response.SignHMAC(securitySettings.SharedSecretKey);

            logger.Info(MyOperation.GetProductKey, OperationStatus.Success, logInfos);

            return response;
        }

        public void AddProductKey(AddProductKeyRequest request)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.StoreName, request.StoreName),
                new(MyLogInfoKey.ProductName, request.ProductName),
                new(MyLogInfoKey.Key, request.Key),
                new(MyLogInfoKey.Owner, request.Owner),
                new(MyLogInfoKey.Status, request.Status),
                new(MyLogInfoKey.Comment, request.Comment)
            ];

            logger.Info(MyOperation.AddProductKey, OperationStatus.Started, logInfos);

            ProductKey productKey = CreateProductKeyFromRequest(request);
            AddProductKey(productKey);

            logger.Debug(MyOperation.AddProductKey, OperationStatus.Success, logInfos);
        }

        public void UpdateProductKey(UpdateProductKeyRequest request)
        {
            IEnumerable<LogInfo> logInfos =
            [
                new(MyLogInfoKey.StoreName, request.StoreName),
                new(MyLogInfoKey.ProductName, request.ProductName),
                new(MyLogInfoKey.Key, request.Key),
                new(MyLogInfoKey.Owner, request.Owner),
                new(MyLogInfoKey.Status, request.Status),
                new(MyLogInfoKey.Comment, request.Comment)
            ];

            logger.Info(MyOperation.UpdateProductKey, OperationStatus.Started, logInfos);

            ProductKey productKey = CreateProductKeyFromRequest(request);
            UpdateProductKeyDetails(productKey);

            logger.Debug(MyOperation.UpdateProductKey, OperationStatus.Success, logInfos);
        }

        private IEnumerable<ProductKey> FindProductKeys(GetProductKeyRequest request, int count)
        {
            bool MatchesRequest(ProductKeyDataObject dataObject)
                => Matches(dataObject, request);

            IEnumerable<ProductKeyDataObject> shuffledCandidates = productKeyRepository
                .GetAll()
                .Where(MatchesRequest)
                .Distinct()
                .ToList()
                .Shuffle();

            return shuffledCandidates
                .ToServiceModels()
                .Take(Math.Min(count, shuffledCandidates.Count()));
        }

        private static bool Matches(
            ProductKeyDataObject dataObject,
            GetProductKeyRequest request)
            => MatchesAll(dataObject, request);

        private static bool MatchesAll(
            ProductKeyDataObject dataObject,
            GetProductKeyRequest request)
        {
            bool isStoreMatched = DoesPropertyMatchFilter(
                dataObject.StoreName,
                request.StoreName);
            bool isProductMatched = DoesPropertyMatchFilter(
                dataObject.ProductName,
                request.ProductName);
            bool isKeyMatched = DoesPropertyMatchFilter(dataObject.Key, request.Key);
            bool isOwnerMatched = DoesPropertyMatchFilter(dataObject.Owner, request.Owner);
            bool isStatusMatched = DoesPropertyMatchFilter(dataObject.Status, request.Status);

            bool areCoreFieldsMatched =
                isStoreMatched && isProductMatched && isKeyMatched;

            return areCoreFieldsMatched && isOwnerMatched && isStatusMatched;
        }

        private static bool DoesPropertyMatchFilter(string? value, string? filterValue)
        {
            if (string.IsNullOrWhiteSpace(filterValue))
            {
                return true;
            }

            if (value is null)
            {
                return false;
            }

            string pattern = filterValue;

            bool isAnchoredAtStart = pattern.StartsWith('^');
            bool isAnchoredAtEnd = pattern.EndsWith('$');
            string regexPattern = pattern;

            if (!isAnchoredAtStart && !isAnchoredAtEnd)
            {
                regexPattern = $"^{Regex.Escape(pattern)}$";
            }

            return Regex.IsMatch(value, regexPattern, RegexOptions.None, RegexTimeout);
        }

        private void AddProductKey(ProductKey productKey)
        {
            productKeyRepository.Add(productKey.ToDataObject());
            productKeyRepository.SaveChanges();
        }

        private void UpdateProductKeyDetails(ProductKey productKey)
        {
            ProductKey productKeyToUpdate = productKeyRepository
                .Get(productKey.Id)
                .ToServiceModel();

            if (!string.IsNullOrWhiteSpace(productKey.StoreName))
            {
                productKeyToUpdate.StoreName = productKey.StoreName;
            }

            if (!string.IsNullOrWhiteSpace(productKey.ProductName))
            {
                productKeyToUpdate.ProductName = productKey.ProductName;
            }

            if (!string.IsNullOrWhiteSpace(productKey.Owner))
            {
                productKeyToUpdate.Owner = productKey.Owner;
            }

            if (!string.IsNullOrWhiteSpace(productKey.Comment))
            {
                productKeyToUpdate.Comment = productKey.Comment;
            }

            if (productKey.Status != ProductKeyStatus.Unknown)
            {
                productKeyToUpdate.Status = productKey.Status;
            }

            productKeyToUpdate.UpdatedDateTime = GetCurrentTimestamp();

            productKeyRepository.Update(productKeyToUpdate.ToDataObject());
            productKeyRepository.SaveChanges();
        }

        private static string GenerateKeyId(string? key)
        {
            string? keyValue = key;

            if (keyValue is null)
            {
                keyValue = string.Empty;
            }

            byte[] keyBytes = Encoding.Default.GetBytes(keyValue);

            return new Guid(MD5.HashData(keyBytes)).ToString();
        }

        private static ProductKey CreateProductKeyFromRequest(AddProductKeyRequest request)
        {
            DateTime addedDateTime = GetCurrentTimestamp();

            return new()
            {
                Id = GenerateKeyId(request.Key),
                StoreName = request.StoreName,
                ProductName = request.ProductName,
                Key = request.Key,
                Owner = request.Owner,
                Comment = request.Comment,
                Status = ProductKeyStatus.FromString(request.Status),
                AddedDateTime = addedDateTime,
                UpdatedDateTime = addedDateTime
            };
        }

        private static DateTime GetCurrentTimestamp() => DateTime.Now;

        private static ProductKey CreateProductKeyFromRequest(UpdateProductKeyRequest request)
            => new()
        {
            Id = GenerateKeyId(request.Key),
            StoreName = request.StoreName,
            ProductName = request.ProductName,
            Key = request.Key,
            Owner = request.Owner,
            Comment = request.Comment,
            Status = ProductKeyStatus.FromString(request.Status)
        };
    }
}
