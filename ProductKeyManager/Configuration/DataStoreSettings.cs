namespace ProductKeyManager.Configuration
{
    public sealed class DataStoreSettings
    {
        public static string SectionName => "dataStoreSettings";

        public string ProductKeysStorePath { get; set; } = string.Empty;
    }
}
