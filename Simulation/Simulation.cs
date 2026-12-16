public class Simulation
{
    private readonly List<Block> blocks;
    private readonly List<Transaction> transactionPool;
    private readonly BlockCandidateService blockCandidateService;
    private readonly MiningService miningService;
    private readonly BlockValidationService blockValidationService;
    private readonly int maxMiningAttempts;

    public Simulation(
        List<Block> blocks,
        List<Transaction> transactionPool,
        BlockCandidateService blockCandidateService,
        MiningService miningService,
        BlockValidationService blockValidationService,
        int maxMiningAttempts)
    {
        this.blocks = blocks;
        this.transactionPool = transactionPool;
        this.blockCandidateService = blockCandidateService;
        this.miningService = miningService;
        this.blockValidationService = blockValidationService;
        this.maxMiningAttempts = maxMiningAttempts;
    }

    public void Execute()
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

        string? hash = miningService.Execute(candidate, maxMiningAttempts);

        if (hash == null)
        {
            Console.WriteLine($"No valid hash found within {maxMiningAttempts} mining attempts.");
            return;
        }

        Console.WriteLine($"Mined candidate hash: {hash}");
        Console.WriteLine($"Nonce: {candidate.Nonce}");

        blockValidationService.Execute(candidate);
        Console.WriteLine("Mined block passed validation.");
    }
}
