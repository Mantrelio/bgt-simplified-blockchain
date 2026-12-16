using Xunit;

public class BlockMerkleTests
{
    [Fact]
    public void Validate_TransactionsChangedAfterConstruction_RejectsMerkleRoot()
    {
        Block block = CreateBlock();
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0 };
        HashSet<string> confirmedIds = new();
        Block genesis = Block.CreateGenesis();
        List<Block> chain = new() { genesis };
        TransactionValidationService transactionValidator = new(balances, confirmedIds);
        BlockValidationService validator = new(chain, balances, transactionValidator, 1, 0);
        block.Transactions[0] = new Transaction("alice", "bob", 11, 1);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => validator.Execute(block));

        Assert.Contains("transaction root", exception.Message);
        Assert.Same(genesis, Assert.Single(chain));
        Assert.Equal(100L, balances["alice"]);
        Assert.Equal(0L, balances["bob"]);
        Assert.Empty(confirmedIds);
    }

    private static Block CreateBlock()
    {
        List<Transaction> transactions = new();
        for (int sequence = 1; sequence <= 5; sequence++)
            transactions.Add(new Transaction("alice", "bob", 10, sequence));
            
        return new Block(Block.CreateGenesis().CalculateHash(), 1, 1, 0, 0, transactions);
    }

}
