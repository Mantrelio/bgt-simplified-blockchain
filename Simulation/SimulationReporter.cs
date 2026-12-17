public class SimulationReporter
{
    public List<string> ReportSelections(List<BlockCandidateResult> selections, int height)
    {
        List<string> messages = new();
        HashSet<Transaction> reportedRejections = new();
        for (int candidateIndex = 0; candidateIndex < selections.Count; candidateIndex++)
        {
            BlockCandidateResult selection = selections[candidateIndex];
            foreach (var rejection in selection.RejectedTransactions)
            {
                if (reportedRejections.Add(rejection.Transaction))
                    messages.Add($"Rejected {rejection.Transaction.TransactionId}: {rejection.Reason}");
            }
            foreach (var deferred in selection.DeferredTransactions)
            {
                messages.Add($"Candidate {candidateIndex + 1} deferred {deferred.Transaction.TransactionId}: {deferred.Reason}");
            }
            int count = selection.Candidate?.Transactions.Count ?? 0;
            Console.WriteLine($"Candidate {candidateIndex + 1} at height {height}: {count} transactions.");
        }
        return messages;
    }

    public void ReportNoProgress(int remainingCount)
    {
        Console.WriteLine($"Selection made no progress. Remaining transactions: {remainingCount}.");
        Console.WriteLine();
    }

    public void ReportAcceptedBlock(Block block, int height)
    {
        Console.WriteLine($"Accepted block at height {height}");
        Console.WriteLine($"Transactions: {block.Transactions.Count}");
        Console.WriteLine($"Previous hash: {block.PreviousHash}");
        Console.WriteLine($"Transaction root: {block.TransactionRoot}");
        Console.WriteLine($"Hash: {block.CalculateHash()}");
        Console.WriteLine($"Difficulty: {block.Difficulty}");
        Console.WriteLine($"Nonce: {block.Nonce}");
        Console.WriteLine();
    }

    public void ReportHistory(List<string> messages)
    {
        if (messages.Count == 0) return;

        Console.WriteLine("Transaction rejection and deferral history:");
        foreach (string message in messages)
        {
            Console.WriteLine(message);
        }
        Console.WriteLine();
    }
}
