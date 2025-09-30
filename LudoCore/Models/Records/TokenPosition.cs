namespace LudoCore.Models.Records;

public record TokenPosition(
    TokenId Token,
    int Progress,
    int? RingIndex,
    int? HomeIndex,
    bool IsGoal
    );