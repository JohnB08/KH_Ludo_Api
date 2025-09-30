using LudoApi.Data;
using LudoApi.Extentions;
using LudoApi.Interfaces;
using LudoApi.Models;
using LudoCore.Models.Records;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LudoApi.Controllers;

[Controller]
[Route("api/[controller]")]
public class LudoController(IApiKeyStore<User> apiKeyStore, LudoData ludoData):ControllerBase
{
    /// <summary>
    /// Gets all games waiting for players.
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    public async Task<IActionResult> GetGames() => Ok(await ludoData.GetGamesWaitingForPlayersAsync());

    
    /// <summary>
    /// Joins a game with a spesified ID
    /// </summary>
    /// <param name="gameId">the ID of the game the user wants to join</param>
    /// <returns>The playercolor of the player</returns>
    [HttpPost("{gameId:guid}/join")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> JoinGame(Guid gameId)
    {
        var userId = User.GetApiKeyFromClaim();
        var user = await apiKeyStore.GetAsync(userId);
        try
        {
            return Ok(await ludoData.JoinGameAsync(gameId, user));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
    
    /// <summary>
    /// Rolls dice for the current player, if the player making the call is the current player.
    /// </summary>
    /// <param name="gameId"> the game id of the game that should roll a move.</param>
    /// <returns>The DiceRoll completed for the game</returns>
    [HttpGet("{gameId:guid}/roll")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> RollGame(Guid gameId)
    {
        var userId = User.GetApiKeyFromClaim();
        try
        {
            return Ok(await ludoData.RollAsync(gameId, userId));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
    
    /// <summary>
    /// Player leaves game if able
    /// </summary>
    /// <param name="gameId">id of the game the player should leave</param>
    /// <returns>success state</returns>
    [HttpPost("{gameId:guid}/leave")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> LeaveGame(Guid gameId)
    {
        var userId = User.GetApiKeyFromClaim();
        try
        {
            return Ok(await ludoData.RemovePlayerAsync(gameId, userId));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }

    
    /// <summary>
    /// Starts the game with provided Id
    /// </summary>
    /// <param name="gameId">Id of game user tries to start</param>
    /// <returns>Ok status</returns>
    [HttpPost("{gameId:guid}/start")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> StartGame(Guid gameId)
    {
        try
        {
            await ludoData.StartGameAsync(gameId);
            return Ok();
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
    
    /// <summary>
    /// Ends the game with the provided Id. 
    /// </summary>
    /// <param name="gameId">The Id of the game request wants to end.</param>
    /// <returns>success status</returns>
    [HttpPost("{gameId:guid}/endgame")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> EndGame(Guid gameId)
    {
        try
        {
            return Ok(await ludoData.EndGameAsync(gameId));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
    
    /// <summary>
    /// Tries to apply the provided move to the provided game
    /// </summary>
    /// <param name="gameId">the game id of the game the user wants to interact with</param>
    /// <param name="moveId">the moveId that the user wants to apply.</param>
    /// <returns></returns>
    [HttpPost("{gameId:guid}/applymove")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> ApplyMove(Guid gameId, string moveId)
    {
        try
        {
            var userId = User.GetApiKeyFromClaim();
            await ludoData.ApplyMoveAsync(gameId, userId, moveId);
            return Ok(moveId);
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
    
    /// <summary>
    /// Ends the turn without applying a move.
    /// Ends the turn for the requesting user if no moves are available to the user.
    /// </summary>
    /// <param name="gameId">the Id of the game the user wants to interact with.</param>
    /// <returns></returns>
    [HttpPost("{gameId:guid}/endturn")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> EndTurn(Guid gameId)
    {
        try
        {
            var userId = User.GetApiKeyFromClaim();
            await ludoData.EndTurnNoMoveAsync(gameId, userId);
            return Ok();
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }

    /// <summary>
    /// Creates and initializes a new game for users to interact with.
    /// </summary>
    /// <returns></returns>
    [HttpGet("/newgame")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> Create()
    {
        try
        {
            var game = await ludoData.InitializeGameAsync();
            return Ok(game);
        }
        catch (Exception e)
        {
            return BadRequest(e);
        }
    }

    /// <summary>
    /// Gets all legal moves for a user in a running game if the user is the current player of said game.
    /// </summary>
    /// <param name="gameId">the id of the game the user wants to interact with</param>
    /// <returns></returns>
    [HttpGet("{gameId:guid}/getlegalmoves")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> GetLegalMoves(Guid gameId)
    {
        try
        {
            var userId = User.GetApiKeyFromClaim();
            return Ok(await ludoData.GetMoveOptionsAsync(gameId, userId));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }

    /// <summary>
    /// Gets the active player color of the game.
    /// </summary>
    /// <param name="gameId">the id of the game the user wants to interact with.</param>
    /// <returns></returns>
    [HttpGet("{gameId:guid}/currentplayer")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> GetCurrentPlayer(Guid gameId)
    {
        try
        {
            return Ok(await ludoData.CurrentPlayerAsync(gameId));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
    
    /// <summary>
    /// Removes the game from the game repository.
    /// </summary>
    /// <param name="gameId">the id of the game the user wants to remove.</param>
    /// <returns>success state</returns>
    [HttpPost("{gameId:guid}/removegame")]
    [Authorize(AuthenticationSchemes = UserKeyAuthenticationOptions.DefaultScheme)]
    public async Task<IActionResult> RemoveGame(Guid gameId)
    {
        try
        {
            return Ok(await ludoData.RemoveGameAsync(gameId));
        }
        catch (KeyNotFoundException keyException)
        {
            return NotFound(keyException);
        }
        catch (InvalidOperationException invalidException)
        {
            return BadRequest(invalidException);
        }
    }
}