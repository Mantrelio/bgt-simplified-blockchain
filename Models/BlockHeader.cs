public class BlockHeader
{
    private long nonce;

    public string PreviousHash { get; }
    public long Timestamp { get; }
    public int Version { get; }
    public string TransactionRoot { get; }
    public long Nonce
    {
        get { return nonce; }
        set
        {
            if (value < 0)
            {
                throw new ArgumentException($"Nonce '{value}' must not be negative.");
            }

            nonce = value;
        }
    }
    public int Difficulty { get; }
    public BlockHeader(string previousHash, long timestamp, int version, string transactionRoot, long nonce, int difficulty)
    {
        if (difficulty < 0)
        {
            throw new ArgumentException($"Difficulty '{difficulty}' must not be negative.");
        }

        PreviousHash = previousHash;
        Timestamp = timestamp;
        Version = version;
        TransactionRoot = transactionRoot;
        Nonce = nonce;
        Difficulty = difficulty;
    }
}
