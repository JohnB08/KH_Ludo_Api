using LudoApi.Interfaces;
using LudoCore.Models.Records;
using Microsoft.AspNetCore.Mvc;

namespace LudoApi.Controllers;

[Controller]
[Route("api/[controller]")]
public class UsersController(IApiKeyStore<User> apiKeyStore) : ControllerBase
{
    /// <summary>
    /// Post a new user with a nickname, and retrieve a guid that can be used as an api key identifier.
    /// </summary>
    /// <param name="nickname">your chosen nickname</param>
    /// <returns>a guid to be used as an API key for the ludo endpoints</returns>
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] string nickname) => Ok(await apiKeyStore.SetAsync(nickname));
}