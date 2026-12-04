namespace  MDMS.Web.Services;
public interface IMdmsApiClient
{
    Task<T?> GetTAsync<T>(string endpoint);
}