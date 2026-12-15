public class BlockHeader
{
    public string PreviousHash { get; }
    public long Timestamp { get; }
    public int Version { get; }
    public string TransactionRoot { get; }
    public long Nonce { get; set; }
    public int Difficulty { get; }
    public BlockHeader(string previousHash, long timestamp, int version, string transactionRoot, long nonce, int difficulty)
    {
        PreviousHash = previousHash;
        Timestamp = timestamp;
        Version = version;
        TransactionRoot = transactionRoot;
        Nonce = nonce;
        Difficulty = difficulty;
    }
}
