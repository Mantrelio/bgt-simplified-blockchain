using System.Text;

public class Block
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
            if (value < 0) throw new ArgumentException($"Nonce '{value}' must not be negative.");
            
            nonce = value;
        }
    }
    public int Difficulty { get; }
    public List<Transaction> Transactions { get; }

    public Block(string previousHash, long timestamp, int version, long nonce, int difficulty, List<Transaction> transactions)
    {
        if (difficulty < 0 || difficulty > 64)
            throw new ArgumentException($"Difficulty '{difficulty}' must be between 0 and 64.", nameof(difficulty));

        PreviousHash = previousHash;
        Timestamp = timestamp;
        Version = version;
        Nonce = nonce;
        Difficulty = difficulty;
        Transactions = transactions;

        string concatenatedTransactionIds = string.Concat(transactions.Select(transaction => transaction.TransactionId));
        TransactionRoot = SimpleHash.Execute(Encoding.UTF8.GetBytes(concatenatedTransactionIds));
    }

    public static Block CreateGenesis()
    {
        return new Block(
            previousHash: new string('0', 64),
            timestamp: 0,
            version: 1,
            nonce: 0,
            difficulty: 0,
            transactions: []);
    }

    public string CalculateHash()
    {
        string text = $"{PreviousHash}|{Timestamp}|{Version}|{TransactionRoot}|{Nonce}|{Difficulty}";
        return SimpleHash.Execute(Encoding.UTF8.GetBytes(text));
    }
}
