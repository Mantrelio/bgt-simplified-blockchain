using Xunit;

public class BlockValidationTests
{
    private readonly List<Block> chain = new() { Block.CreateGenesis() };
    private readonly Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0 };
    private readonly HashSet<string> confirmedIds = new();

    [Fact]
    public void Validate_WrongPreviousHash_RejectsBlock()
    {
        Block block = new(new string('0', 64), 1, 1, 0, 0, CreateTransactions(1));

        AssertRejectedWithoutChangingState(block, "does not reference the latest block");
    }

    [Fact]
    public void Validate_InvalidProofOfWork_RejectsBlock()
    {
        Block block = new(chain[0].CalculateHash(), 1, 1, 0, 1, CreateTransactions(1));

        for (int attempt = 0; attempt < 100 && block.CalculateHash().StartsWith("0"); attempt++)
            block.Nonce++;

        Assert.False(block.CalculateHash().StartsWith("0"));
        AssertRejectedWithoutChangingState(block, "does not satisfy proof of work", requiredDifficulty: 1);
    }

    [Fact]
    public void Validate_LaterTransactionIsAlreadyConfirmed_DoesNotApplyEarlierPayment()
    {
        Transaction confirmedTransaction = new("alice", "bob", 10, 2);
        confirmedIds.Add(confirmedTransaction.TransactionId);
        List<Transaction> transactions = new()
        {
            new Transaction("alice", "bob", 10, 1),
            confirmedTransaction
        };
        Block block = new(chain[0].CalculateHash(), 1, 1, 0, 0, transactions);

        AssertRejectedWithoutChangingState(block, "already confirmed");
    }

    private void AssertRejectedWithoutChangingState(Block block, string reason, int requiredDifficulty = 0)
    {
        Block originalTip = chain[0];
        HashSet<string> originalConfirmedIds = new(confirmedIds);
        TransactionValidationService transactionValidator = new(balances, confirmedIds);
        BlockValidationService validator = new(chain, balances, transactionValidator, 1, requiredDifficulty);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => validator.Execute(block));

        Assert.Contains(reason, exception.Message);
        Assert.Same(originalTip, Assert.Single(chain));
        Assert.Equal(2, balances.Count);
        Assert.Equal(100L, balances["alice"]);
        Assert.Equal(0L, balances["bob"]);
        Assert.True(originalConfirmedIds.SetEquals(confirmedIds));
    }

    private static List<Transaction> CreateTransactions(int count)
    {
        List<Transaction> transactions = new();
        for (int sequence = 1; sequence <= count; sequence++)
            transactions.Add(new Transaction("alice", "bob", 1, sequence));

        return transactions;
    }
}
