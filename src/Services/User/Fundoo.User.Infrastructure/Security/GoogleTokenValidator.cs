using Confluent.Kafka;
using Fundoo.User.Application.Interface;
using Fundoo.User.Application.Models;
using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Fundoo.User.Infrastructure.Authentication;

public class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly HttpClient _httpClient;
    private readonly GoogleOAuthOptions _options;
    private readonly ILogger<GoogleTokenValidator> _logger;  // contains user secrets 

    public GoogleTokenValidator(HttpClient httpClient, IOptions<GoogleOAuthOptions> options, ILogger<GoogleTokenValidator> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<GoogleUserInfo?> ExchangeCodeAndValidateAsync(string authorizationCode,string redirectUri,CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationCode) || string.IsNullOrWhiteSpace(redirectUri))
        {
            return null;
        }

        // The redirect URI must be one of the URIs configured
        bool redirectAllowed = _options.AllowedRedirectUris.Any(uri => string.Equals(uri,redirectUri,StringComparison.Ordinal));

        if (!redirectAllowed)
        {
            return null;
        }
        // create a dictionary format so that
        // backend uses this exact payload to securely trade that code for a real access token.
        var tokenRequest = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["code"] = authorizationCode,
                ["client_id"] = _options.ClientId,
                ["client_secret"] = _options.ClientSecret,
                ["redirect_uri"] = redirectUri,
                ["grant_type"] = "authorization_code"
            });

        using var response = await _httpClient.PostAsync("https://oauth2.googleapis.com/token",tokenRequest,cancellationToken);

        // Google returns a safe error description here; never log the submitted code or credentials.
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("Google token exchange failed with HTTP {StatusCode}: {ErrorBody}", (int)response.StatusCode, errorBody);
            return null;
        }

        var tokenResponse = await response.Content.ReadFromJsonAsync<GoogleTokenResponse>(cancellationToken: cancellationToken);

        if (string.IsNullOrWhiteSpace(tokenResponse?.IdToken))
        {
            return null;
        }

        // Validate audience - that this token is meant for fundoo
        var validationSettings = new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = new[] { _options.ClientId }
        };

        // validating google id token
        var payload = await GoogleJsonWebSignature.ValidateAsync(tokenResponse.IdToken, validationSettings);

        if (string.IsNullOrWhiteSpace(payload.Subject) || string.IsNullOrWhiteSpace(payload.Email) || payload.EmailVerified != true)
        {
            return null;
        }

        return new GoogleUserInfo(
            Subject: payload.Subject,
            Email: payload.Email,
            FirstName: payload.GivenName ?? string.Empty,
            LastName: payload.FamilyName ?? string.Empty,
            EmailVerified: payload.EmailVerified == true
        );
    }

    // Google sends "id_token" in snake_case, while C# properties use PascalCase (IdToken)
    private sealed class GoogleTokenResponse
    {
        [JsonPropertyName("id_token")]
        public string? IdToken { get; set; }
    }
}


// The issue was that the authorization code Postman produced had already been exchanged by Postman—or otherwise wasn’t valid for Fundoo to exchange.
// Google rejected it with invalid_grant.

// Starting sign-in directly in the browser gave you a fresh code for Fundoo to exchange.Authorization codes are short-lived and can only be exchanged once.