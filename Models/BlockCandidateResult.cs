public class BlockCandidateResult
{
    public Block? Candidate { get; set; }
    public List<(Transaction Transaction, string Reason)> RejectedTransactions { get; } = new();
    public List<(Transaction Transaction, string Reason)> DeferredTransactions { get; } = new();
}
