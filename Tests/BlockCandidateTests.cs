using Xunit;

public class BlockCandidateTests
{
    [Fact]
    public void Select_TwoPaymentsOf70FromBalance100_SelectsOnlyOneUsingTemporaryBalances()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0, ["carol"] = 0 };
        HashSet<string> confirmedIds = new();
        TransactionValidationService transactionValidator = new(balances, confirmedIds);
        BlockCandidateService candidateService = new(new Random(42), balances, transactionValidator, 1, 0);
        List<Transaction> pool = new()
        {
            new Transaction("alice", "bob", 70, 1),
            new Transaction("alice", "carol", 70, 2)
        };

        BlockCandidateResult result = candidateService.Execute(pool, Block.CreateGenesis().CalculateHash());

        Assert.NotNull(result.Candidate);
        Transaction selected = Assert.Single(result.Candidate.Transactions);
        var deferred = Assert.Single(result.DeferredTransactions);
        Assert.Contains(selected, pool);
        Assert.Contains(deferred.Transaction, pool);
        Assert.NotEqual(selected.TransactionId, deferred.Transaction.TransactionId);
        Assert.Equal("Insufficient balance: needs 70, available 30.", deferred.Reason);
        Assert.Empty(result.RejectedTransactions);

        Assert.Equal(100L, balances["alice"]);
        Assert.Equal(0L, balances["bob"]);
        Assert.Equal(0L, balances["carol"]);
        Assert.Empty(confirmedIds);
        Assert.Equal(2, pool.Count);
    }
}
