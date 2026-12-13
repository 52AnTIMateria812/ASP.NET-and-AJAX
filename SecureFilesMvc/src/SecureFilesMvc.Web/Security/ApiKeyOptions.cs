namespace SecureFilesMvc.Web.Security;

public sealed class ApiKeyOptions
{
    public const string SectionName = "SecureFiles";

    public string ApiKey { get; set; } = string.Empty;
}
