using LudoCore.Interfaces;

namespace LudoCore.Models.RandomDice;

public class RandomDice(int? seed = null): IDice
{
    private readonly Random _random = seed is null ? new Random() : new Random(seed.Value);
    public int Next(int start = 1, int max = 6) => _random.Next(start, max);
}