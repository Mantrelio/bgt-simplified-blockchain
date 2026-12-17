public class MiningCandidate
{
    public Block Block { get; }
    public int Number { get; }
    public int TotalAttempts { get; set; }
    public double TotalMilliseconds { get; set; }

    public MiningCandidate(Block block, int number)
    {
        Block = block;
        Number = number;
    }
}
