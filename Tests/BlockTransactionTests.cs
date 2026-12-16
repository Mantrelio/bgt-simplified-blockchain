using Xunit;

public class BlockTransactionTests
{
    [Fact]
    public void Validate_DuplicateTransactionId_RejectsWithoutChangingBalances()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0 };
        BlockValidationService validator = CreateValidator(balances);
        Transaction transaction = new("alice", "bob", 10, 1);
        Block block = CreateBlock([transaction, transaction]);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => validator.Execute(block));

        Assert.Contains("repeated in the block", exception.Message);
        Assert.Equal(100L, balances["alice"]);
        Assert.Equal(0L, balances["bob"]);
    }

    [Fact]
    public void Validate_TwoPaymentsTogetherExceedBalance_RejectsWithoutChangingBalances()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0, ["carol"] = 0 };
        BlockValidationService validator = CreateValidator(balances);
        Block block = CreateBlock([
            new Transaction("alice", "bob", 70, 1),
            new Transaction("alice", "carol", 60, 2)
        ]);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => validator.Execute(block));

        Assert.Contains("exceeds its sender's available balance", exception.Message);
        Assert.Equal(100L, balances["alice"]);
        Assert.Equal(0L, balances["bob"]);
        Assert.Equal(0L, balances["carol"]);
    }

    [Fact]
    public void Validate_ReceiveBeforeSpending_AcceptsTransactionsInOrder()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0, ["carol"] = 0 };
        BlockValidationService validator = CreateValidator(balances);
        Block block = CreateBlock([
            new Transaction("alice", "bob", 70, 1),
            new Transaction("bob", "carol", 60, 2)
        ]);

        // Bob can spend the funds received from the preceding transaction.
        validator.Execute(block);
    }

    [Fact]
    public void Validate_SpendBeforeReceiving_RejectsTransactionsInThatOrder()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0, ["carol"] = 0 };
        BlockValidationService validator = CreateValidator(balances);
        Block block = CreateBlock([
            new Transaction("bob", "carol", 60, 2),
            new Transaction("alice", "bob", 70, 1)
        ]);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => validator.Execute(block));

        Assert.Contains("exceeds its sender's available balance", exception.Message);
    }

    [Fact]
    public void Validate_ReceiverBalanceWouldOverflow_RejectsWithoutChangingBalances()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = long.MaxValue };
        BlockValidationService validator = CreateValidator(balances);
        Block block = CreateBlock([new Transaction("alice", "bob", 1, 1)]);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => validator.Execute(block));

        Assert.Contains("overflow its receiver's balance", exception.Message);
        Assert.Equal(100L, balances["alice"]);
        Assert.Equal(long.MaxValue, balances["bob"]);
    }

    [Fact]
    public void Simulation_ValidPayment_AcceptsSmallFinalBlockAndPreservesTotalFunds()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0 };
        Transaction transaction = new("alice", "bob", 30, 1);
        List<Transaction> pool = new() { transaction };
        List<Block> chain = new() { Block.CreateGenesis() };
        HashSet<string> confirmedIds = new();
        long initialFunds = balances.Values.Sum();
        TransactionValidationService transactionValidator = new(balances, confirmedIds);
        BlockCandidateService candidateService = new(new Random(42), balances, transactionValidator, 1, 0);
        BlockValidationService blockValidator = new(chain, balances, transactionValidator, 1, 0);
        SimulationConfig config = new() { Difficulty = 0, MaxMiningAttempts = 1 };
        Simulation simulation = new(chain, pool, balances, confirmedIds,
            candidateService, new MiningService(), blockValidator, config);

        simulation.Execute();

        Assert.Equal(70L, balances["alice"]);
        Assert.Equal(30L, balances["bob"]);
        Assert.Equal(initialFunds, balances.Values.Sum());
        Assert.Equal(2, chain.Count);
        Assert.Same(transaction, Assert.Single(chain[1].Transactions));
        Assert.Equal(transaction.TransactionId, Assert.Single(confirmedIds));
        Assert.Empty(pool);
    }

    private static Block CreateBlock(List<Transaction> transactions)
    {
        // Difficulty zero isolates transaction checks from mining.
        return new Block(Block.CreateGenesis().CalculateHash(), 1, 1, 0, 0, transactions);
    }

    private static BlockValidationService CreateValidator(Dictionary<string, long> balances)
    {
        TransactionValidationService transactionValidator = new(balances, new HashSet<string>());
        List<Block> chain = new() { Block.CreateGenesis() };
        return new BlockValidationService(chain, balances, transactionValidator, 1, 0);
    }
}
