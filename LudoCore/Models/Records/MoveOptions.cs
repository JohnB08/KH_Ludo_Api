namespace LudoCore.Models.Records;

public record MoveOptions(
    string MoveId,
    TokenId Token,
    int Roll,
    TokenPosition From,
    TokenPosition To,
    bool Captures,
    TokenId? CapturedToken
    );