public class BlockCandidateService
{
    private readonly Random random;
    private readonly Dictionary<string, long> balances;
    private readonly TransactionValidationService transactionValidationService;
    private readonly int version;
    private readonly int difficulty;

    public BlockCandidateService(Random random, Dictionary<string, long> balances,
        TransactionValidationService transactionValidationService, int version, int difficulty)
    {
        this.random = random;
        this.balances = balances;
        this.transactionValidationService = transactionValidationService;
        this.version = version;
        this.difficulty = difficulty;
    }

    public BlockCandidateResult Execute(IReadOnlyList<Transaction> pool, string previousHash)
    {
        BlockCandidateResult result = new();
        Dictionary<string, long> temporaryBalances = new(balances);
        Transaction[] shuffledTransactions = pool.ToArray();
        random.Shuffle(shuffledTransactions);

        List<Transaction> selectedTransactions = new List<Transaction>();
        HashSet<string> examinedIds = new HashSet<string>();

        foreach (Transaction transaction in shuffledTransactions)
        {
            if (selectedTransactions.Count == 100) break;
            if (!examinedIds.Add(transaction.TransactionId))
            {
                result.RejectedTransactions.Add((transaction, "Duplicate transaction ID in the pool."));
                continue;
            }

            string? rejectionReason = transactionValidationService.Execute(transaction);
            if (rejectionReason != null)
            {
                result.RejectedTransactions.Add((transaction, rejectionReason));
                continue;
            }

            long senderBalance = temporaryBalances[transaction.Sender];
            if (transaction.Amount > senderBalance)
            {
                result.DeferredTransactions.Add((transaction,
                    $"Insufficient balance: needs {transaction.Amount}, available {senderBalance}."));
                continue;
            }

            long receiverBalance = temporaryBalances[transaction.Receiver];
            if (transaction.Amount > long.MaxValue - receiverBalance)
            {
                result.DeferredTransactions.Add((transaction, "Receiver balance would overflow."));
                continue;
            }

            temporaryBalances[transaction.Sender] = senderBalance - transaction.Amount;
            temporaryBalances[transaction.Receiver] = receiverBalance + transaction.Amount;
            selectedTransactions.Add(transaction);
        }

        if (selectedTransactions.Count == 0) return result;

        result.Candidate = new Block(
            previousHash: previousHash,
            timestamp: DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            version: version,
            nonce: 0,
            difficulty: difficulty,
            transactions: selectedTransactions);

        return result;
    }
}
