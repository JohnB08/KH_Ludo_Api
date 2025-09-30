namespace LudoCore.Models.Lobby;

public class Lobby
{
    private readonly Dictionary<Guid, Game.Game> _games = [];

    public Game.Game CreateGame()
    {
        Game.Game game = new();
        _games[game.Id] = game;
        return game;
    }

    public Game.Game Get(Guid id) => _games[id];
}