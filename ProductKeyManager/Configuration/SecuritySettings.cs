namespace ProductKeyManager.Configuration
{
    public sealed class SecuritySettings
    {
        public static string SectionName => "securitySettings";

        public string SharedSecretKey { get; set; } = string.Empty;
    }
}
