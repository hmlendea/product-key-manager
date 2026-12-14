using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using ProductKeyManager.Api.Models;
using ProductKeyManager.DataAccess.DataObjects;
using ProductKeyManager.Service.Models;

namespace ProductKeyManager.Service.Mapping
{
    internal static class ProductKeyMappingExtensions
    {
        private static string DateTimeFormat => "yyyy.MM.ddTHH:mm:ss.ffffzzz";

        internal static ProductKey ToServiceModel(this ProductKeyDataObject dataObject) => new()
        {
            Id = dataObject.Id,
            StoreName = dataObject.StoreName,
            ProductName = dataObject.ProductName,
            Key = dataObject.Key,
            Owner = dataObject.Owner,
            ConfirmationCode = dataObject.ConfirmationCode,
            Comment = dataObject.Comment,
            Status = ProductKeyStatus.FromString(dataObject.Status),
            AddedDateTime = ParseTimestamp(dataObject.AddedDateTime),
            UpdatedDateTime = ParseTimestamp(dataObject.UpdatedDateTime)
        };

        internal static ProductKeyDataObject ToDataObject(this ProductKey domainModel) => new()
        {
            Id = domainModel.Id,
            StoreName = domainModel.StoreName,
            ProductName = domainModel.ProductName,
            Key = domainModel.Key,
            Owner = domainModel.Owner,
            ConfirmationCode = domainModel.ConfirmationCode,
            Comment = domainModel.Comment,
            Status = domainModel.Status.Name,
            AddedDateTime = domainModel.AddedDateTime.ToString(
                DateTimeFormat,
                CultureInfo.InvariantCulture),
            UpdatedDateTime = domainModel.UpdatedDateTime.ToString(
                DateTimeFormat,
                CultureInfo.InvariantCulture)
        };

        internal static ProductKeyObject ToApiObject(this ProductKey domainModel) => new()
        {
            Store = domainModel.StoreName,
            Product = domainModel.ProductName,
            Key = domainModel.Key,
            Owner = domainModel.Owner,
            Comment = domainModel.Comment,
            Status = domainModel.Status.Name
        };

        internal static IEnumerable<ProductKey> ToServiceModels(
            this IEnumerable<ProductKeyDataObject> dataObjects)
            => dataObjects.Select(dataObject => dataObject.ToServiceModel());

        internal static IEnumerable<ProductKeyObject> ToApiObjects(
            this IEnumerable<ProductKey> domainModels)
            => domainModels.Select(domainModel => domainModel.ToApiObject());

        private static DateTime ParseTimestamp(string? value)
        {
            string? timestamp = value;

            if (timestamp is null)
            {
                timestamp = string.Empty;
            }

            return DateTime.ParseExact(timestamp, DateTimeFormat, CultureInfo.InvariantCulture);
        }
    }
}
