using LudoCore.Constants;
using LudoCore.Enums;
using LudoCore.Interfaces;
using LudoCore.Models.Game;
using LudoCore.Models.Lobby;
using LudoCore.Models.Records;

namespace LudoTest.GameTest;

public class GameTest
{
    private static (Game game, Player red, Player green) NewTwoPlayer(FixedDice dice)
    {
        var lobby = new Lobby();
        var game = new Game(dice);
        var u1 = new User(Guid.NewGuid(), "Red");
        var u2 = new User(Guid.NewGuid(), "Green");
        var c1 = game.Join(u1);
        var c2 = game.Join(u2);
        Assert.Equal(PlayerColor.Red, c1);
        Assert.Equal(PlayerColor.Green, c2);
        game.Start();
        return (game, game.Players[0], game.Players[1]);
    }

    private static MoveOptions? FirstMoveFor(Game game, PlayerColor color, int tokenIndex)
    {
        return game.GetLegalMoves().FirstOrDefault(m => m.Token.Color == color && m.Token.Index == tokenIndex);
    }

    private static void RollAndApply(Game g, Guid userId, PlayerColor color, int tokenIndex, bool assertNull = true)
    {
        g.Roll(userId);
        var move = FirstMoveFor(g, color, tokenIndex);
        if (!assertNull)
        {
            g.EndTurnNoMove(userId);
            return;
        };
        Assert.NotNull(move);
        g.ApplyMove(userId, move.MoveId);
    }

    [Fact]
    public void Join_AssignsDistinctColors_UpToFour()
    {
        var game = new Game(new FixedDice());
        var u1 = new User(Guid.NewGuid(), "A");
        var u2 = new User(Guid.NewGuid(), "B");
        var u3 = new User(Guid.NewGuid(), "C");
        var u4 = new User(Guid.NewGuid(), "D");
        
        Assert.Equal(PlayerColor.Red, game.Join(u1));
        Assert.Equal(PlayerColor.Green, game.Join(u2));
        Assert.Equal(PlayerColor.Yellow, game.Join(u3));
        Assert.Equal(PlayerColor.Blue, game.Join(u4));
        Assert.Throws<InvalidOperationException>(()=>game.Join(new User(Guid.NewGuid(), "E")));
    }

    [Fact]
    public void Start_RequiresAtleastTwoPlayers()
    {
        var game = new Game(new FixedDice());
        game.Join(new User(Guid.NewGuid(), "A"));
        Assert.Throws<InvalidOperationException>(()=>game.Start());
    }

    [Fact]
    public void Roll_ThenGetLegalMoves_YardExitRequiresSix()
    {
        var dice = new FixedDice(3,6);
        var (game, red, green) = NewTwoPlayer(dice);

        var r1 = game.Roll(red.Id);
        Assert.Equal(3, r1.Value);
        Assert.Empty(game.GetLegalMoves());
        game.EndTurnNoMove(red.Id);

        var r2 = game.Roll(green.Id);
        Assert.Equal(6, r2.Value);
        var moves = game.GetLegalMoves().ToList();
        Assert.NotEmpty(moves);
        Assert.All(moves, m => Assert.Equal(-1, m.From.Progress));
    }

    [Fact]
    public void RollingSix_GrantsExtraTurn_And_TokenExits()
    {
        var dice = new FixedDice(6,2);
        var (game, red, _) = NewTwoPlayer(dice);
        
        game.Roll(red.Id);
        var move = FirstMoveFor(game, PlayerColor.Red, 0)!;
        game.ApplyMove(red.Id, move.MoveId);
        
        Assert.Equal(TurnPhase.AwaitingRoll, game.Phase);
        
        Assert.Equal(0, game.CurrentPlayerIndex);
        
        game.Roll(red.Id);
        var move2 = FirstMoveFor(game, PlayerColor.Red, 0)!;
        Assert.Equal(2, move2.Roll);
        game.ApplyMove(red.Id, move2.MoveId);
        Assert.Equal(1, game.CurrentPlayerIndex);
    }

    [Fact]
    public void Capture_On_NonSafe_SendsVictimsToYard()
    {
        var dice = new FixedDice();
        var (game, red, green) = NewTwoPlayer(dice);
        dice.Enqueue(6);
        game.Roll(red.Id);
        game.ApplyMove(red.Id, FirstMoveFor(game, PlayerColor.Red, 0)!.MoveId);
        
        dice.Enqueue(6);
        game.Roll(red.Id);
        game.ApplyMove(red.Id, FirstMoveFor(game, PlayerColor.Red, 0)!.MoveId);
        
        dice.Enqueue(6);
        game.Roll(red.Id);
        game.ApplyMove(red.Id, FirstMoveFor(game, PlayerColor.Red, 0)!.MoveId);
        
        dice.Enqueue(5);
        game.Roll(red.Id);
        game.ApplyMove(red.Id, FirstMoveFor(game, PlayerColor.Red, 0)!.MoveId);
        
        dice.Enqueue(6);
        game.Roll(green.Id);
        game.ApplyMove(green.Id, FirstMoveFor(game, PlayerColor.Green, 0)!.MoveId);

        var target = (Constants.StartIndex[PlayerColor.Red] + 17) % Constants.RingLength;
        var greenPos = game.ToView().TokenPositions.Single(t => t.Token.Color == PlayerColor.Green && t.Token.Index == 0);
        var greenRingIndex = greenPos.RingIndex!.Value;
        var steps = (target - greenRingIndex + Constants.RingLength) % Constants.RingLength;
        Assert.True(steps is > 0 and <= 6);
        
        dice.Enqueue(steps);
        game.Roll(green.Id);
        var move = FirstMoveFor(game, PlayerColor.Green, 0)!;
        Assert.True(move.Captures);
        game.ApplyMove(green.Id, move.MoveId);
        
        var redTokenBackToYard = game.ToView().TokenPositions.Single(t=>t.Token is { Color: PlayerColor.Red, Index: 0 });
        Assert.Equal(-1, redTokenBackToYard.Progress);
    }

    [Fact]
    public void NoCapture_On_SafeSquares()
    {
        var dice = new FixedDice();
        var (game, red, green) = NewTwoPlayer(dice);
        
        dice.Enqueue(6);
        RollAndApply(game, red.Id, PlayerColor.Red, 0);
        
        dice.Enqueue(6);
        RollAndApply(game, red.Id, PlayerColor.Red, 0);
        
        dice.Enqueue(6);
        RollAndApply(game, red.Id, PlayerColor.Red, 0);
        
        dice.Enqueue(1);
        RollAndApply(game, red.Id, PlayerColor.Red, 0);
        
        dice.Enqueue(6);
        RollAndApply(game, green.Id, PlayerColor.Green, 0);
        
        var redTokenZero = game.ToView().TokenPositions.Single(t => t.Token is { Color: PlayerColor.Red, Index: 0 });
        Assert.True(redTokenZero.RingIndex.HasValue);
        Assert.Contains(redTokenZero.RingIndex!.Value, Constants.SafeSquares);
        Assert.NotEqual(-1, redTokenZero.Progress);
    }

    [Fact]
    public void ExactRoll_Required_For_Goal()
    {
        var dice = new FixedDice();
        var (game, red, green) = NewTwoPlayer(dice);
        
        dice.Enqueue(6);
        RollAndApply(game, red.Id, PlayerColor.Red, 0);

        void MoveRed(int steps)
        {
            dice.Enqueue(steps);
            RollAndApply(game, red.Id, PlayerColor.Red, 0);
        }

        for (var i = 0; i < 8; i++)
        {
            MoveRed(6);
        }
        MoveRed(3);
        
        dice.Enqueue(2);
        RollAndApply(game, green.Id, PlayerColor.Green, 0, false);

        MoveRed(5);
        
        dice.Enqueue(2);
        RollAndApply(game, green.Id, PlayerColor.Green, 0, false);
        
        MoveRed(2);

        var redTokenZero = game.ToView().TokenPositions.Single(t => t.Token is { Color: PlayerColor.Red, Index: 0 });
        Assert.True(redTokenZero.IsGoal);
    }
}
internal sealed class FixedDice: IDice
{
    private readonly Queue<int> _q = [];
    private int _last = 1;

    public FixedDice(params int[] values)
    {
        foreach (var value in values) _q.Enqueue(value);
    }

    public void Enqueue(params int[] values)
    {
        foreach (var val in values) _q.Enqueue(val);
    }

    public int Next(int min, int max)
    {
        if (_q.Count > 0) _last = _q.Dequeue();
        return _last;
    }
}