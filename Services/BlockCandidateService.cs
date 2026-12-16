public class BlockCandidateService
{
    private readonly Random random;
    private readonly BalanceRepository balanceRepository;
    private readonly int version;
    private readonly int difficulty;

    public BlockCandidateService(Random random, BalanceRepository balanceRepository, int version, int difficulty)
    {
        this.random = random;
        this.balanceRepository = balanceRepository;
        this.version = version;
        this.difficulty = difficulty;
    }

    public Block? Execute(IReadOnlyList<Transaction> pool, string previousHash)
    {
        BalanceRepository temporaryBalances = balanceRepository.Copy();
        Transaction[] shuffledTransactions = pool.ToArray();
        random.Shuffle(shuffledTransactions);

        List<Transaction> selectedTransactions = new List<Transaction>();
        HashSet<string> selectedIds = new HashSet<string>();

        foreach (Transaction transaction in shuffledTransactions)
        {
            if (selectedTransactions.Count == 100) break;
            if (selectedIds.Contains(transaction.TransactionId)) continue;

            long senderBalance = temporaryBalances.GetBalance(transaction.Sender);
            if (transaction.Amount > senderBalance) continue;

            long receiverBalance = temporaryBalances.GetBalance(transaction.Receiver);
            temporaryBalances.SetBalance(transaction.Sender, senderBalance - transaction.Amount);
            temporaryBalances.SetBalance(transaction.Receiver, receiverBalance + transaction.Amount);
            selectedTransactions.Add(transaction);
            selectedIds.Add(transaction.TransactionId);
        }

        if (selectedTransactions.Count == 0) return null;

        return new Block(
            previousHash: previousHash,
            timestamp: DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            version: version,
            nonce: 0,
            difficulty: difficulty,
            transactions: selectedTransactions);
    }
}
