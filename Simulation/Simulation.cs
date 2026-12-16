using System.Diagnostics;

public class Simulation
{
    private readonly List<Block> blocks;
    private readonly List<Transaction> transactionPool;
    private readonly Dictionary<string, long> balances;
    private readonly HashSet<string> confirmedTransactionIds;
    private readonly BlockCandidateService blockCandidateService;
    private readonly MiningService miningService;
    private readonly BlockValidationService blockValidationService;
    private readonly int maxMiningAttempts;

    public Simulation(
        List<Block> blocks,
        List<Transaction> transactionPool,
        Dictionary<string, long> balances,
        HashSet<string> confirmedTransactionIds,
        BlockCandidateService blockCandidateService,
        MiningService miningService,
        BlockValidationService blockValidationService,
        int maxMiningAttempts)
    {
        this.blocks = blocks;
        this.transactionPool = transactionPool;
        this.balances = balances;
        this.confirmedTransactionIds = confirmedTransactionIds;
        this.blockCandidateService = blockCandidateService;
        this.miningService = miningService;
        this.blockValidationService = blockValidationService;
        this.maxMiningAttempts = maxMiningAttempts;
    }

    public void Execute()
    {
        while (transactionPool.Count > 0)
        {
            BlockCandidateResult selection = blockCandidateService.Execute(
                transactionPool,
                blocks[blocks.Count - 1].CalculateHash());

            foreach (var rejection in selection.RejectedTransactions)
            {
                transactionPool.Remove(rejection.Transaction);
                Console.WriteLine($"Rejected {rejection.Transaction.TransactionId}: {rejection.Reason}");
            }

            Block? candidate = selection.Candidate;
            if (candidate == null)
            {
                Console.WriteLine($"Selection made no progress. Remaining transactions: {transactionPool.Count}.");
                foreach (var deferred in selection.DeferredTransactions)
                {
                    Console.WriteLine($"Deferred {deferred.Transaction.TransactionId}: {deferred.Reason}");
                }
                return;
            }

            Console.WriteLine($"Created candidate block with {candidate.Transactions.Count} transactions.");

            long startingNonce = candidate.Nonce;
            Stopwatch miningTimer = Stopwatch.StartNew();
            string? hash = miningService.Execute(candidate, maxMiningAttempts);
            miningTimer.Stop();

            if (hash == null)
            {
                Console.WriteLine($"No valid hash found within {maxMiningAttempts} mining attempts.");
                return;
            }

            blockValidationService.Execute(candidate);

            foreach (Transaction transaction in candidate.Transactions)
            {
                balances[transaction.Sender] -= transaction.Amount;
                balances[transaction.Receiver] += transaction.Amount;
                confirmedTransactionIds.Add(transaction.TransactionId);
                transactionPool.Remove(transaction);
            }

            blocks.Add(candidate);

            // Count the successful hash attempt as well as the failed nonces.
            long miningAttempts = candidate.Nonce - startingNonce + 1;
            Console.WriteLine($"Accepted block at height {blocks.Count - 1}");
            Console.WriteLine($"Transactions: {candidate.Transactions.Count}");
            Console.WriteLine($"Previous hash: {candidate.PreviousHash}");
            Console.WriteLine($"Transaction root: {candidate.TransactionRoot}");
            Console.WriteLine($"Hash: {hash}");
            Console.WriteLine($"Difficulty: {candidate.Difficulty}");
            Console.WriteLine($"Nonce: {candidate.Nonce}");
            Console.WriteLine($"Mining attempts: {miningAttempts}");
            Console.WriteLine($"Mining time: {miningTimer.Elapsed.TotalMilliseconds:F3} ms");
            Console.WriteLine();
        }
    }
}
