namespace  MDMS.Web.Services;
public interface IMdmsApiClient
{
    Task<T?> GetAsync<T>(string endpoint);
}