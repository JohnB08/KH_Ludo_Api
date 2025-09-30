namespace LudoApi.Interfaces;

public interface IApiKeyStore<T>
{
    bool Contains(Guid key);
    T Get(Guid key);
    Task<T> GetAsync(Guid key);
    T Set(string name);
    Task<T> SetAsync(string name);
    Task<IEnumerable<string>> GetNamesAsyncFromGuid(params Guid[] guids);

    Task<T> RemoveAsync(Guid id);
    
    T Remove(Guid id);
}