using System.Text;

public class BlockValidationService
{
    private readonly IReadOnlyList<Block> blocks;
    private readonly Dictionary<string, long> balances;
    private readonly TransactionValidationService transactionValidationService;
    private readonly int version;
    private readonly int difficulty;

    public BlockValidationService(IReadOnlyList<Block> blocks, Dictionary<string, long> balances, TransactionValidationService transactionValidationService, int version, int difficulty)
    {
        this.blocks = blocks;
        this.balances = balances;
        this.transactionValidationService = transactionValidationService;
        this.version = version;
        this.difficulty = difficulty;
    }

    public void Execute(Block block)
    {
        if (block.PreviousHash != blocks[blocks.Count - 1].CalculateHash())
            throw new ArgumentException("The block does not reference the latest block.", nameof(block));

        if (block.Version != version)
            throw new ArgumentException($"The block version must be {version}.", nameof(block));

        if (block.Transactions.Count < 1 || block.Transactions.Count > 100)
            throw new ArgumentException("The block must contain between 1 and 100 transactions.", nameof(block));

        if (block.Difficulty != difficulty)
            throw new ArgumentException($"The block difficulty must be {difficulty}.", nameof(block));

        string requiredPrefix = new string('0', difficulty);
        if (!block.CalculateHash().StartsWith(requiredPrefix, StringComparison.Ordinal))
            throw new ArgumentException("The block does not satisfy proof of work.", nameof(block));

        string transactionIds = string.Concat(block.Transactions.Select(transaction => transaction.TransactionId));
        string transactionRoot = SimpleHash.Execute(Encoding.UTF8.GetBytes(transactionIds));
        if (block.TransactionRoot != transactionRoot)
            throw new ArgumentException("The block's transaction root does not match its transactions.", nameof(block));

        HashSet<string> seenIds = new HashSet<string>();

        Dictionary<string, long> temporaryBalances = new(balances);
        foreach (Transaction transaction in block.Transactions)
        {
            string? rejectionReason = transactionValidationService.Execute(transaction);
            if (rejectionReason != null)
                throw new ArgumentException(rejectionReason, nameof(block));

            if (!seenIds.Add(transaction.TransactionId))
                throw new ArgumentException("A transaction is repeated in the block.", nameof(block));

            long senderBalance = temporaryBalances[transaction.Sender];
            long receiverBalance = temporaryBalances[transaction.Receiver];
            if (transaction.Amount > senderBalance)
                throw new ArgumentException("A transaction exceeds its sender's available balance.", nameof(block));

            if (transaction.Amount > long.MaxValue - receiverBalance)
                throw new ArgumentException("A transaction would overflow its receiver's balance.", nameof(block));

            temporaryBalances[transaction.Sender] = senderBalance - transaction.Amount;
            temporaryBalances[transaction.Receiver] = receiverBalance + transaction.Amount;
        }
    }
}
