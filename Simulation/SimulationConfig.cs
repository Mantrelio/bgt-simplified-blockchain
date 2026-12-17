public class SimulationConfig
{
    public int UserCount { get; init; } = 1_000;
    public int TransactionCount { get; init; } = 10_000;
    public int RandomSeed { get; init; } = 42;
    public int Version { get; init; } = 1;
    public int Difficulty { get; init; } = 3;
    public int MaxMiningAttempts { get; init; } = 100_000;
    public int MaxTotalMiningAttempts { get; init; } = 1_000_000;
}
