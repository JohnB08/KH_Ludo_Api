namespace LudoCore.Models.Records;

public record DiceRoll(int Value, bool GrantsExtraTurn)
{
    public static DiceRoll Of(int v) => new(v, v == Constants.Constants.MaxDiceSides);
};