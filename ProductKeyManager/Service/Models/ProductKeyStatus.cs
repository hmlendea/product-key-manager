using System;
using System.Collections.Generic;
using System.Linq;

using NuciExtensions;

namespace ProductKeyManager.Service.Models
{
    public sealed class ProductKeyStatus : IEquatable<ProductKeyStatus>
    {
        private static readonly Dictionary<string, ProductKeyStatus> values = new()
        {
            { nameof(Unknown), new(nameof(Unknown)) },
            { nameof(Used), new(nameof(Used)) },
            { nameof(Vacant), new(nameof(Vacant)) },
            { nameof(Invalid), new(nameof(Invalid)) },
            { nameof(AlreadyOwned), new(nameof(AlreadyOwned)) },
            { nameof(RequiresBaseProduct), new(nameof(RequiresBaseProduct)) },
            { nameof(RegionLocked), new(nameof(RegionLocked)) }
        };

        public string Name { get; }

        public static ProductKeyStatus Unknown => values[nameof(Unknown)];
        public static ProductKeyStatus Used => values[nameof(Used)];
        public static ProductKeyStatus Vacant => values[nameof(Vacant)];
        public static ProductKeyStatus Invalid => values[nameof(Invalid)];
        public static ProductKeyStatus AlreadyOwned => values[nameof(AlreadyOwned)];
        public static ProductKeyStatus RequiresBaseProduct
            => values[nameof(RequiresBaseProduct)];
        public static ProductKeyStatus RegionLocked => values[nameof(RegionLocked)];

        public static Array GetValues() => values.Values.ToArray();

        public static ProductKeyStatus FromString(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return Unknown;
            }

            if (values.TryGetValue(name, out ProductKeyStatus? status))
            {
                if (status is not null)
                {
                    return status;
                }
            }

            return Unknown;
        }

        public bool Equals(ProductKeyStatus? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return string.Equals(Name, other.Name);
        }

        public override bool Equals(object? obj)
        {
            if (obj is ProductKeyStatus otherStatus)
            {
                return Equals(otherStatus);
            }

            return false;
        }

        public override int GetHashCode() => $"{nameof(ProductKeyStatus)}:{Name}".GetHashCode();

        public override string ToString() => Name;

        public static bool operator ==(ProductKeyStatus? current, ProductKeyStatus? other)
        {
            if (current is null)
            {
                return other is null;
            }

            return Equals(current, other);
        }

        public static bool operator !=(ProductKeyStatus? current, ProductKeyStatus? other)
            => !(current == other);

        public static implicit operator string(ProductKeyStatus? status)
        {
            if (status is null)
            {
                return string.Empty;
            }

            return status.Name;
        }

        private ProductKeyStatus(string name) => Name = name;
    }
}
