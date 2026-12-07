namespace MDMS.Web.Services;

public interface IMdmsApiClient
{
    Task<T?> GetAsync<T>(string endpoint);

    Task<ApiFileResult> GetFileAsync(string endpoint, string defaultFileName = "download");

    Task<ApiCallResult<T>> PostAsync<T>(string endpoint, object? payload = null);

    Task<ApiCallResult<T>> PutAsync<T>(string endpoint, object? payload = null);

    Task<ApiCallResult<T>> PatchAsync<T>(string endpoint, object? payload = null);

    Task<ApiAuthCallResult> LoginAsync(string email, string password);

    Task LogoutAsync();
}