namespace Fundoo.User.Infrastructure.Authentication;

// design pattern to manage application configuration
// instead of accessing configuration from user secrets/ appsettings.json  using string keys
// create a c# class
// registred in program.cs
// inject in file -> google token validator
// singleton style access

// advantange- Injecting IConfiguration gives a class access to every secret and connection string in your entire app.
// options pattern follow principle of least prievlage 
public sealed class GoogleOAuthOptions
{
    public const string SectionName = "GoogleOAuth";
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string[] AllowedRedirectUris { get; set; } = [];
}