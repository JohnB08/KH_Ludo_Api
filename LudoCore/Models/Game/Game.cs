using System.Reflection.Metadata;
using LudoCore.Enums;
using LudoCore.Interfaces;
using LudoCore.Models.Records;
namespace LudoCore.Models.Game;

public class Game
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public GameState State { get; private set; } = GameState.WaitingForPlayers;
    private readonly List<Player> _players = [];
    public IReadOnlyList<Player> Players => _players;
    /* Token Progress Map*/
    private readonly Dictionary<TokenId, int> _progress = [];
    
    /* Quick Lookup for Token on Space. */
    private readonly Dictionary<int, TokenId> _occupiedSpaces = [];

    public int CurrentPlayerIndex { get; private set; } = 0;

    public TurnPhase Phase { get; private set; } = TurnPhase.AwaitingRoll;

    public DiceRoll? PendingRoll { get; private set; }

    private readonly IDice _dice;

    public Game(int? seed = null)
    {
        _dice = new RandomDice.RandomDice(seed);
    }

    public Game(IDice dice)
    {
        _dice = dice;
    }

    public bool PlayerLeave(Guid id)
    {
        var player =  _players.FirstOrDefault(p => p.Id == id);
        return player is not null && _players.Remove(player);
    }
    public PlayerColor? Join(User user)
    {
        if (State !=  GameState.WaitingForPlayers) throw new InvalidOperationException("Cannot join a game that is not waiting for players.");
        if (_players.Count >= 4) throw new InvalidOperationException("Game has reached the maximum number of players.");
        if (_players.Any(p => p.Id == user.Id)) return _players.First(p => p.Id == user.Id).Color;
        var allColors = Enum.GetValues<PlayerColor>();
        var color = allColors.First(c => !_players.Select(p => p.Color).Contains(c));
        _players.Add(new Player(user.Id, user.NickName, color));
        for (var i = 0; i < Constants.Constants.TokensPerPlayer; i++)
        {
            var tid = new TokenId(color, i);
            _progress[tid] = -1;
        }

        return color;
    }

    public void Start()
    {
        if (State != GameState.WaitingForPlayers)  throw new InvalidOperationException("Cannot start a game that is not waiting for players.");
        if (_players.Count < 2) throw new InvalidOperationException("Game has less than 2 players, and cannot start.");

        State = GameState.InProgress;
        CurrentPlayerIndex = 0;
        Phase = TurnPhase.AwaitingRoll;
    }

    public Player CurrentPlayer =>  _players[CurrentPlayerIndex];

    public DiceRoll Roll(Guid userId)
    {
        EnsureInProgress();
        EnsureCurrentUser(userId);
        if (Phase == TurnPhase.AwaitingMove) throw new InvalidOperationException("Allready Rolled. Performe Move Next.");
        var val = _dice.Next(1, Constants.Constants.MaxDiceSides);
        var roll = DiceRoll.Of(val);
        PendingRoll = roll;
        Phase = TurnPhase.AwaitingMove;
        return roll;
    }

    public IEnumerable<MoveOptions> GetLegalMoves(Guid? userId = null)
    {
        if (userId.HasValue) EnsureCurrentUser(userId.Value);
        if (PendingRoll is null) return [];
        var roll = PendingRoll.Value;
        var player = CurrentPlayer;
        List<MoveOptions> options = [];
        foreach (var tokenId in TokensOf(player.Color))
        {
            var fromProg = _progress[tokenId];
            var toProgress = NextProgress(player.Color, fromProg, roll);
            if (toProgress is null) continue;
            var fromPos = ToPosition(tokenId, fromProg);
            var toPos = ToPosition(tokenId, toProgress.Value);
            TokenId? captured = null;
            var captures = false;
            if (toPos.RingIndex is { } rInd)
            {
                if (!Constants.Constants.SafeSquares.Contains(rInd) && _occupiedSpaces.TryGetValue(rInd, out var other))
                {
                    if (other.Color != tokenId.Color)
                    {
                        captured = other;
                        captures = true;
                    }
                }
            }

            var moveId = $"{tokenId}: {fromProg} -> {toProgress}: {roll}";
            options.Add(new MoveOptions(moveId, tokenId, roll, fromPos, toPos, captures, captured));
        }

        return options;
    }

    public void ApplyMove(Guid userId, string moveId)
    {
        EnsureInProgress();
        EnsureCurrentUser(userId);
        if (Phase !=  TurnPhase.AwaitingMove || PendingRoll is null) throw new InvalidOperationException("Cannot apply a move. ");
        var legal = GetLegalMoves().ToDictionary(m => m.MoveId);
        if (!legal.TryGetValue(moveId, out var move)) throw new InvalidOperationException("Illegal State.");

        var fromProg = _progress[move.Token];
        var fromPos = ToPosition(move.Token, fromProg);

        if (fromPos.RingIndex is { } rInd)
        {
            _occupiedSpaces.Remove(rInd);
        }

        if (move is { Captures: true, CapturedToken: { } ct })
        {
          var capPos = ToPosition(ct, _progress[ct]);
          if (capPos.RingIndex is { } cInd)
          {
              _occupiedSpaces.Remove(cInd);
          }
          _progress[ct] = -1;
        }

        _progress[move.Token] = move.To.Progress;

        if (move.To.RingIndex is { } movInd)
        {
            _occupiedSpaces[movInd] = move.Token;
        }

        if (TokensOf(CurrentPlayer.Color).All(c => _progress[c] == Constants.Constants.TotalPath))
        {
            State = GameState.Completed;
            Phase = TurnPhase.AwaitingRoll;
            PendingRoll = null;
            return;
        }

        var extra = PendingRoll.GrantsExtraTurn;
        PendingRoll = null;
        if (extra)
        {
            Phase = TurnPhase.AwaitingRoll;
            return;
        }

        AdvanceTurn();
    }

    public void EndTurnNoMove(Guid id)
    {
        EnsureInProgress();
        EnsureCurrentUser(id);
        if (Phase !=  TurnPhase.AwaitingMove) throw new InvalidOperationException("Not Awaiting Move.");

        var hadMoves = GetLegalMoves().Any();
        if (hadMoves) throw new InvalidOperationException("You Can Still Move.");
        PendingRoll = null;
        AdvanceTurn();
    }

    private void AdvanceTurn()
    {
        Phase = TurnPhase.AwaitingRoll;
        CurrentPlayerIndex = (CurrentPlayerIndex + 1) % _players.Count;
    }
    
    

    private void EnsureInProgress()
    {
        if (State !=  GameState.InProgress) throw new InvalidOperationException("The game isn't in progress.");
    }

    private static TokenPosition ToPosition(TokenId tokenId, int progress)
    {
        switch (progress)
        {
            case < 0:
                return new TokenPosition(tokenId, progress, null, null, false);
            case <= Constants.Constants.RingLength - 1:
            {
                var ringIndex = (Constants.Constants.StartIndex[tokenId.Color] + progress) % Constants.Constants.RingLength;
                return new TokenPosition(tokenId, progress, ringIndex, null, false);
            }
            case <= Constants.Constants.TotalPath - 1:
            {
                var homeIndex = progress - Constants.Constants.RingLength;
                return new TokenPosition(tokenId, progress, null, homeIndex, false);
            }
            default:
                return new  TokenPosition(tokenId, progress, null, null, true);
        }
    }

    public GameView ToView()
    {
        var tokens = _progress.Keys.OrderBy(k => k.Color).ThenBy(k => k.Index).Select(t => ToPosition(t, _progress[t])).ToList();
        return new GameView(
            Id,
            State,
            _players,
            CurrentPlayerIndex,
            Phase,
            PendingRoll?.Value ?? 0,
            tokens
            );
    }

    private static int? NextProgress(PlayerColor color, int fromProgress, int roll)
    {
        if (fromProgress < 0)
        {
            return roll == 6 ? 0 : null;
        }
        
        var to = fromProgress + roll;
        if (to > Constants.Constants.TotalPath) return null;
        return to;
    }
    
    private static IEnumerable<TokenId> TokensOf(PlayerColor color) => Enumerable.Range(0, Constants.Constants.TokensPerPlayer).Select(i => new TokenId(color, i));

    private void EnsureCurrentUser(Guid userId)
    {
        if (CurrentPlayer.Id != userId) throw new InvalidOperationException("You are not the current user."); 
    }
}