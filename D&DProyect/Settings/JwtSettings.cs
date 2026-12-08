namespace D_DProyect.Settings
{
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        // Mínimo 32 caracteres. En producción va por variable de entorno (Jwt__Key) o user-secrets.
        public string Key { get; set; } = string.Empty;
        public int ExpirationMinutes { get; set; } = 60;
    }
}
