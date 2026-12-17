public class Simulation
{
    private readonly List<Block> blocks;
    private readonly List<Transaction> transactionPool;
    private readonly Dictionary<string, long> balances;
    private readonly HashSet<string> confirmedTransactionIds;
    private readonly BlockCandidateService blockCandidateService;
    private readonly MiningCompetitionService miningCompetitionService;
    private readonly BlockValidationService blockValidationService;

    public Simulation(
        List<Block> blocks,
        List<Transaction> transactionPool,
        Dictionary<string, long> balances,
        HashSet<string> confirmedTransactionIds,
        BlockCandidateService blockCandidateService,
        MiningCompetitionService miningCompetitionService,
        BlockValidationService blockValidationService)
    {
        this.blocks = blocks;
        this.transactionPool = transactionPool;
        this.balances = balances;
        this.confirmedTransactionIds = confirmedTransactionIds;
        this.blockCandidateService = blockCandidateService;
        this.miningCompetitionService = miningCompetitionService;
        this.blockValidationService = blockValidationService;
    }

    public void Execute()
    {
        List<string> transactionMessages = new();

        while (transactionPool.Count > 0)
        {
            string previousHash = blocks[blocks.Count - 1].CalculateHash();
            List<BlockCandidateResult> selections = new();
            for (int candidateIndex = 0; candidateIndex < 5; candidateIndex++)
            {
                selections.Add(blockCandidateService.Execute(transactionPool, previousHash));
            }

            HashSet<Transaction> rejectedTransactions = new();
            for (int candidateIndex = 0; candidateIndex < selections.Count; candidateIndex++)
            {
                BlockCandidateResult selection = selections[candidateIndex];
                foreach (var rejection in selection.RejectedTransactions)
                {
                    if (rejectedTransactions.Add(rejection.Transaction))
                    {
                        transactionPool.Remove(rejection.Transaction);
                        transactionMessages.Add($"Rejected {rejection.Transaction.TransactionId}: {rejection.Reason}");
                    }
                }

                foreach (var deferred in selection.DeferredTransactions)
                {
                    transactionMessages.Add($"Candidate {candidateIndex + 1} deferred {deferred.Transaction.TransactionId}: {deferred.Reason}");
                }

                int count = selection.Candidate?.Transactions.Count ?? 0;
                Console.WriteLine($"Candidate {candidateIndex + 1} at height {blocks.Count}: {count} transactions.");
            }

            if (selections.All(selection => selection.Candidate == null))
            {
                Console.WriteLine($"Selection made no progress. Remaining transactions: {transactionPool.Count}.");
                Console.WriteLine();
                break;
            }

            Block? candidate = miningCompetitionService.Execute(selections);
            if (candidate == null) break;

            blockValidationService.Execute(candidate);

            foreach (Transaction transaction in candidate.Transactions)
            {
                balances[transaction.Sender] -= transaction.Amount;
                balances[transaction.Receiver] += transaction.Amount;
                confirmedTransactionIds.Add(transaction.TransactionId);
                transactionPool.Remove(transaction);
            }

            blocks.Add(candidate);

            Console.WriteLine($"Accepted block at height {blocks.Count - 1}");
            Console.WriteLine($"Transactions: {candidate.Transactions.Count}");
            Console.WriteLine($"Previous hash: {candidate.PreviousHash}");
            Console.WriteLine($"Transaction root: {candidate.TransactionRoot}");
            Console.WriteLine($"Hash: {candidate.CalculateHash()}");
            Console.WriteLine($"Difficulty: {candidate.Difficulty}");
            Console.WriteLine($"Nonce: {candidate.Nonce}");
            Console.WriteLine();
        }

        if (transactionMessages.Count > 0)
        {
            Console.WriteLine("Transaction rejection and deferral history:");
            foreach (string message in transactionMessages)
            {
                Console.WriteLine(message);
            }
            Console.WriteLine();
        }
    }
}
