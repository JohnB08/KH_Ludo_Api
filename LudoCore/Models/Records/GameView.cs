using LudoCore.Enums;

namespace LudoCore.Models.Records;

public record GameView(
    Guid Id,
    GameState State,
    List<Player> Players,
    int CurrentPlayerIndex,
    TurnPhase Phase,
    int PendingRollValue,
    List<TokenPosition> TokenPositions
    );