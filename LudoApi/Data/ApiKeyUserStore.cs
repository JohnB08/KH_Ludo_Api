using System.Collections.Concurrent;
using LudoApi.Interfaces;
using LudoCore.Models.Records;

namespace LudoApi.Data;

public class ApiKeyUserStore : IApiKeyStore<User>
{
    private readonly ConcurrentDictionary<Guid, User> _users = [];

    public User Set(string nickname)
    {
        var user = new User(Guid.NewGuid(), nickname);
        while (!_users.TryAdd(user.Id, user))
        {
            user = user with { Id = Guid.NewGuid() };
        }

        return user;
    }

    public async Task<User> SetAsync(string nickName)
    {
        return await Task.Run(() =>
        {
            var user = new User(Guid.NewGuid(), nickName);
            while (!_users.TryAdd(user.Id, user))
            {
                user = user with { Id = Guid.NewGuid() };
            }

            return user;
        });
    }
    

    public bool Contains(Guid key) => _users.ContainsKey(key);

    public User Get(Guid key) => _users.TryGetValue(key, out var user) ? user : throw new KeyNotFoundException($"No user with id {key}");
    
    public async Task<IEnumerable<string>> GetNamesAsyncFromGuid(params Guid[] guids) => await Task.Run(()=>_users.Where(kvp => guids.Contains(kvp.Key)).Select(kvp => kvp.Value.NickName));

    public async Task<User> RemoveAsync(Guid id) => await Task.Run(() =>
        _users.TryRemove(id, out var user) ? user : throw new KeyNotFoundException($"No user with id {id}."));
    
    public async Task<User> GetAsync(Guid id) => await Task.Run(()=>_users.TryGetValue(id, out var user) ? user : throw new KeyNotFoundException($"No user with id {id}."));

    public User Remove(Guid id) => _users.TryRemove(id, out var user)
        ? user
        : throw new KeyNotFoundException($"No user with id {id}.");
}