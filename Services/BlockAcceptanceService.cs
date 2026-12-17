public class BlockAcceptanceService
{
    private readonly List<Block> blocks;
    private readonly List<Transaction> transactionPool;
    private readonly Dictionary<string, long> balances;
    private readonly HashSet<string> confirmedTransactionIds;
    private readonly BlockValidationService blockValidationService;

    public BlockAcceptanceService(List<Block> blocks, List<Transaction> transactionPool,
        Dictionary<string, long> balances, HashSet<string> confirmedTransactionIds,
        BlockValidationService blockValidationService)
    {
        this.blocks = blocks;
        this.transactionPool = transactionPool;
        this.balances = balances;
        this.confirmedTransactionIds = confirmedTransactionIds;
        this.blockValidationService = blockValidationService;
    }

    public void Execute(Block block)
    {
        // Validate the entire block before changing any confirmed state.
        blockValidationService.Execute(block);
        foreach (Transaction transaction in block.Transactions)
        {
            balances[transaction.Sender] -= transaction.Amount;
            balances[transaction.Receiver] += transaction.Amount;
            confirmedTransactionIds.Add(transaction.TransactionId);
            transactionPool.Remove(transaction);
        }
        blocks.Add(block);
    }
}
