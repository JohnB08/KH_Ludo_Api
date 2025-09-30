using System.Collections.Concurrent;
using LudoApi.Models;
using LudoCore.Enums;
using LudoCore.Models.Game;
using LudoCore.Models.Records;

namespace LudoApi.Data;

public class LudoData
{
    private readonly ConcurrentDictionary<Guid, Game> _games = [];

    public async Task<Guid> InitializeGameAsync()
    {
        var game = new Game();
        return await Task.Run(() =>
        {
            _games.TryAdd(game.Id, game);
            return game.Id;
        });
       
    }   

    public async Task<PlayerColor?> JoinGameAsync(Guid id, User user)
    {
        return await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(id);
            return game is null ? throw new KeyNotFoundException($"No game with id {id} found") : game.Join(user);
        });
    }
    
    public async Task<IEnumerable<MoveOptions>> GetMoveOptionsAsync(Guid gameId, Guid playerId )
    {
        return await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameId);
            return game is null ? throw new KeyNotFoundException($"No game with id {gameId} found") : game.GetLegalMoves(playerId);
        });
        
    }

    public async Task<DiceRoll> RollAsync(Guid gameId, Guid playerId)
    {
        return await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameId);
            return  game is null ? throw new KeyNotFoundException($"No game with id {gameId} found") : game.Roll(playerId);
        });
    }

    public async Task<bool> RemovePlayerAsync(Guid gameid, Guid playerId)
    {
        return await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameid);
            return game is not null && game.PlayerLeave(playerId);
        });
    }

    public async Task ApplyMoveAsync(Guid gameId, Guid playerId, string moveId)
    {
        await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameId);
            if (game is null) throw new KeyNotFoundException($"No game with id {gameId} found");
            game.ApplyMove(playerId, moveId);
        });
    }

    public async Task<PlayerColor> CurrentPlayerAsync(Guid gameId)
    {
        return await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameId);
            return game is null ? throw new  KeyNotFoundException($"No game with id {gameId} found") : game.CurrentPlayer.Color;
        });
    }

    public async Task EndTurnNoMoveAsync(Guid gameId, Guid playerId)
    {
        await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameId);
            if (game is null) throw new KeyNotFoundException($"No game with id {gameId} found");
            game.EndTurnNoMove(playerId);
        });
    }

    public async Task StartGameAsync(Guid gameId)
    {
        await Task.Run(() =>
        {
            var game = _games.GetValueOrDefault(gameId);
            if (game is null) throw new KeyNotFoundException($"No game with id {gameId} found");
            game.Start();
        });
        
    }

   public async Task<bool> RemoveGameAsync(Guid gameId) => await Task.Run(()=>_games.TryRemove(gameId, out var _));
    
    public async Task<IEnumerable<GameDto>> GetGamesWaitingForPlayersAsync() => await Task.Run(()=> _games.Where(kvp => kvp.Value.State == GameState.WaitingForPlayers).Select(kvp => new GameDto(kvp.Key, kvp.Value.Players.Select(p => p.NickName), kvp.Value.Players.Count)));
    
    public async Task<bool> EndGameAsync(Guid gameId) => await Task.Run(() =>
    {
        var game = _games.GetValueOrDefault(gameId);
        if (game is null) throw new KeyNotFoundException($"No game with id {gameId} found");
        return game.State != GameState.Completed ? throw new InvalidOperationException($"Game is not completed") : _games.TryRemove(gameId, out _);
    });
    
    
    
}