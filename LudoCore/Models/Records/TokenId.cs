using LudoCore.Enums;

namespace LudoCore.Models.Records;

public record TokenId(PlayerColor Color, int Index)
{
    public override string ToString() => $"{Color}: {Index}";
};