public class BlockCandidateService
{
    private readonly Random random;
    private readonly BalanceRepository balanceRepository;

    public BlockCandidateService(Random random, BalanceRepository balanceRepository)
    {
        this.random = random;
        this.balanceRepository = balanceRepository;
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
            version: 1,
            nonce: 0,
            difficulty: 3,
            transactions: selectedTransactions);
    }
}
