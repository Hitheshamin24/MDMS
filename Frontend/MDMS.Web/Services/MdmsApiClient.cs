using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using MDMS.Web.Models.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Net.Http.Headers;

namespace MDMS.Web.Services;

public class MdmsApiClient : IMdmsApiClient
{
    private const string RefreshCookieName = "mdms_refresh_token";
    private const string AccessTokenKey = "access_token";
    private const string RefreshTokenKey = "refresh_token";
    private const string ExpiresAtKey = "expires_at";
    private const string RequestAccessTokenItemKey = "MDMS_ActiveAccessToken";
    private const string RequestRefreshTokenItemKey = "MDMS_ActiveRefreshToken";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public MdmsApiClient(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<T?> GetAsync<T>(string endpoint)
    {
        using var response = await SendAuthenticatedAsync(HttpMethod.Get, endpoint, null);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
    }

    public async Task<ApiFileResult> GetFileAsync(string endpoint, string defaultFileName = "download")
    {
        using var response = await SendAuthenticatedAsync(HttpMethod.Get, endpoint, null);

        if (!response.IsSuccessStatusCode)
        {
            return new ApiFileResult
            {
                Succeeded = false,
                StatusCode = response.StatusCode,
                ErrorMessage = await ExtractErrorMessageAsync(response, "File download failed.")
            };
        }

        var bytes = await response.Content.ReadAsByteArrayAsync();
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                       ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                       ?? defaultFileName;

        return new ApiFileResult
        {
            Succeeded = true,
            StatusCode = response.StatusCode,
            Bytes = bytes,
            ContentType = contentType,
            FileName = fileName
        };
    }

    public Task<ApiCallResult<T>> PostAsync<T>(string endpoint, object? payload = null)
        => SendForResultAsync<T>(HttpMethod.Post, endpoint, payload);

    public Task<ApiCallResult<T>> PutAsync<T>(string endpoint, object? payload = null)
        => SendForResultAsync<T>(HttpMethod.Put, endpoint, payload);

    public Task<ApiCallResult<T>> PatchAsync<T>(string endpoint, object? payload = null)
        => SendForResultAsync<T>(HttpMethod.Patch, endpoint, payload);

    public async Task<ApiAuthCallResult> LoginAsync(string email, string password)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/login",
            new { Email = email, Password = password });

        if (!response.IsSuccessStatusCode)
        {
            return new ApiAuthCallResult
            {
                Succeeded = false,
                ErrorMessage = await ExtractErrorMessageAsync(response, "Invalid email or password.")
            };
        }

        var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        var refreshToken = ExtractRefreshTokenCookie(response);

        if (loginResponse is null || string.IsNullOrWhiteSpace(refreshToken))
        {
            return new ApiAuthCallResult
            {
                Succeeded = false,
                ErrorMessage = "Authentication server returned an incomplete session response."
            };
        }

        return new ApiAuthCallResult
        {
            Succeeded = true,
            LoginResponse = loginResponse,
            RefreshToken = refreshToken
        };
    }

    public async Task LogoutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return;

        var (_, refreshToken, _) = await GetActiveTokensAsync(httpContext);

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
            request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshToken}");

            try
            {
                await _httpClient.SendAsync(request);
            }
            catch (HttpRequestException)
            {
                // Still sign out locally even if API is temporarily unreachable.
            }
        }

        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private async Task<ApiCallResult<T>> SendForResultAsync<T>(
        HttpMethod method,
        string endpoint,
        object? payload)
    {
        using var response = await SendAuthenticatedAsync(method, endpoint, payload);

        if (response.IsSuccessStatusCode)
        {
            T? data = default;
            if (response.Content.Headers.ContentLength is not 0)
            {
                var raw = await response.Content.ReadAsStringAsync();
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    data = JsonSerializer.Deserialize<T>(raw, JsonOptions);
                }
            }

            return new ApiCallResult<T>
            {
                Succeeded = true,
                StatusCode = response.StatusCode,
                Data = data
            };
        }

        return new ApiCallResult<T>
        {
            Succeeded = false,
            StatusCode = response.StatusCode,
            ErrorMessage = await ExtractErrorMessageAsync(response, "Request failed.")
        };
    }

    private async Task<HttpResponseMessage> SendAuthenticatedAsync(
        HttpMethod method,
        string endpoint,
        object? payload)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        string? accessToken = null;

        if (httpContext is not null)
        {
            var (token, refreshToken, expiresAt) = await GetActiveTokensAsync(httpContext);
            accessToken = token;

            if (string.IsNullOrWhiteSpace(accessToken) ||
                (expiresAt.HasValue && expiresAt.Value <= DateTimeOffset.UtcNow.AddSeconds(30)))
            {
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    accessToken = await TryRefreshSessionAsync(httpContext, refreshToken);
                }
            }
        }

        var response = await SendOnceAsync(method, endpoint, payload, accessToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && httpContext is not null)
        {
            var (_, currentRefreshToken, _) = await GetActiveTokensAsync(httpContext);
            if (!string.IsNullOrWhiteSpace(currentRefreshToken))
            {
                var newAccessToken = await TryRefreshSessionAsync(httpContext, currentRefreshToken);
                if (!string.IsNullOrWhiteSpace(newAccessToken))
                {
                    response.Dispose();
                    response = await SendOnceAsync(method, endpoint, payload, newAccessToken);
                }
            }
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && httpContext is not null)
        {
            response.Dispose();
            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            throw new ApiUnauthorizedException();
        }

        return response;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method,
        string endpoint,
        object? payload,
        string? accessToken)
    {
        using var request = new HttpRequestMessage(method, endpoint);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        return await _httpClient.SendAsync(request);
    }

    private async Task<(string? AccessToken, string? RefreshToken, DateTimeOffset? ExpiresAt)> GetActiveTokensAsync(
        HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(RequestAccessTokenItemKey, out var cachedAccess) &&
            httpContext.Items.TryGetValue(RequestRefreshTokenItemKey, out var cachedRefresh))
        {
            return (cachedAccess as string, cachedRefresh as string, null);
        }

        var authResult = await httpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var props = authResult.Properties;

        var accessToken = props?.GetTokenValue(AccessTokenKey);
        var refreshToken = props?.GetTokenValue(RefreshTokenKey);
        var expiresAtRaw = props?.GetTokenValue(ExpiresAtKey);

        DateTimeOffset? expiresAt = DateTimeOffset.TryParse(
            expiresAtRaw,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var parsed)
            ? parsed
            : null;

        return (accessToken, refreshToken, expiresAt);
    }

    private async Task<string?> TryRefreshSessionAsync(HttpContext httpContext, string refreshToken)
    {
        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "api/auth/refresh");
        refreshRequest.Headers.Add("Cookie", $"{RefreshCookieName}={refreshToken}");

        using var refreshResponse = await _httpClient.SendAsync(refreshRequest);
        if (!refreshResponse.IsSuccessStatusCode)
            return null;

        var loginResponse = await refreshResponse.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOptions);
        var newRefreshToken = ExtractRefreshTokenCookie(refreshResponse);

        if (loginResponse is null || string.IsNullOrWhiteSpace(newRefreshToken))
            return null;

        await SignInSessionAsync(httpContext, loginResponse, newRefreshToken);

        httpContext.Items[RequestAccessTokenItemKey] = loginResponse.AccessToken;
        httpContext.Items[RequestRefreshTokenItemKey] = newRefreshToken;

        return loginResponse.AccessToken;
    }

    public static async Task SignInSessionAsync(
        HttpContext httpContext,
        LoginResponseDto session,
        string refreshToken)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.UserId.ToString()),
            new(ClaimTypes.Email, session.Email),
            new(ClaimTypes.Name, session.FullName),
            new(ClaimTypes.Role, session.Role),
            new("zoneId", session.ZoneId?.ToString() ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
        };

        authProperties.StoreTokens(
        [
            new AuthenticationToken { Name = AccessTokenKey, Value = session.AccessToken },
            new AuthenticationToken { Name = RefreshTokenKey, Value = refreshToken },
            new AuthenticationToken
            {
                Name = ExpiresAtKey,
                Value = DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc)
                    .ToString("O", CultureInfo.InvariantCulture)
            }
        ]);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            authProperties);
    }

    private static string? ExtractRefreshTokenCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var setCookies))
            return null;

        foreach (var header in SetCookieHeaderValue.ParseList(setCookies.ToList()))
        {
            if (string.Equals(header.Name.Value, RefreshCookieName, StringComparison.Ordinal))
                return header.Value.Value;
        }

        return null;
    }

    private static async Task<string> ExtractErrorMessageAsync(HttpResponseMessage response, string fallback)
    {
        var fallbackWithStatus = $"{fallback} (HTTP {(int)response.StatusCode})";

        try
        {
            var raw = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(raw))
                return fallbackWithStatus;

            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("message", out var messageElement) &&
                messageElement.ValueKind == JsonValueKind.String)
            {
                return messageElement.GetString() ?? fallbackWithStatus;
            }

            if (doc.RootElement.TryGetProperty("title", out var titleElement) &&
                titleElement.ValueKind == JsonValueKind.String)
            {
                return titleElement.GetString() ?? fallbackWithStatus;
            }
        }
        catch (JsonException)
        {
            // Ignore malformed JSON error payload and return fallback.
        }

        return fallbackWithStatus;
    }
}