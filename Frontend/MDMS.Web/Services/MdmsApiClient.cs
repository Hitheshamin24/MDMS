using System.Net.Http.Json;
namespace MDMS.Web.Services;
public class MdmsApiClient : IMdmsApiClient
{
    private readonly HttpClient httpClient;
    public MdmsApiClient(HttpClient httpClient)
    {
        this.httpClient=httpClient;
    }
    public async Task<T?> GetTAsync<T>(string endpoint)
    {
          var response = await httpClient.GetAsync(endpoint);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>();
    }
}