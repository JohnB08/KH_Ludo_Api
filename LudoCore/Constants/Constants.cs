using System.Collections.Concurrent;
using LudoCore.Enums;

namespace LudoCore.Constants;

public static class Constants
{
    public const int MaxDiceSides = 6;
    public const int TokensPerPlayer = 4;
    public const int PlayersPerGame = 4;
    public const int RingLength = 52;
    public const int HomeLength = 6;
    public const int TotalPath = RingLength + HomeLength;

    public static readonly Dictionary<PlayerColor, int> StartIndex = new()
    {
        [PlayerColor.Red] = 0,
        [PlayerColor.Green] = 13,
        [PlayerColor.Yellow] = 26,
        [PlayerColor.Blue] = 39
    };
    public static int HomeEntranceIndex(PlayerColor color) =>  (StartIndex[color] + RingLength - 1) % RingLength;
    public static readonly HashSet<int> SafeSquares = StartIndex.Values.ToHashSet();
}