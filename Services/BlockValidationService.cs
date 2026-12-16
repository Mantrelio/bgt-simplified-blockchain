using System.Text;

public class BlockValidationService
{
    private readonly BlockchainRepository blockchainRepository;
    private readonly BalanceRepository balanceRepository;
    private readonly int version;
    private readonly int difficulty;

    public BlockValidationService(BlockchainRepository blockchainRepository, BalanceRepository balanceRepository, int version, int difficulty)
    {
        this.blockchainRepository = blockchainRepository;
        this.balanceRepository = balanceRepository;
        this.version = version;
        this.difficulty = difficulty;
    }

    public void Execute(Block block)
    {
        if (block.PreviousHash != blockchainRepository.GetLatestBlock().CalculateHash())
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

        HashSet<string> seenIds = new();
        foreach (Block confirmedBlock in blockchainRepository.Blocks)
        {
            foreach (Transaction transaction in confirmedBlock.Transactions)
            {
                seenIds.Add(transaction.TransactionId);
            }
        }

        BalanceRepository temporaryBalances = balanceRepository.Copy();
        foreach (Transaction transaction in block.Transactions)
        {
            if (!temporaryBalances.HasAccount(transaction.Sender) || !temporaryBalances.HasAccount(transaction.Receiver))
                throw new ArgumentException("A transaction references an unknown account.", nameof(block));

            if (transaction.Amount <= 0 || transaction.Sender == transaction.Receiver)
                throw new ArgumentException("A transaction has an invalid amount or identical participants.", nameof(block));

            if (transaction.TransactionId != transaction.CalculateTransactionId())
                throw new ArgumentException("A transaction ID does not match its contents.", nameof(block));

            if (!seenIds.Add(transaction.TransactionId))
                throw new ArgumentException("A transaction is already confirmed or repeated in the block.", nameof(block));

            long senderBalance = temporaryBalances.GetBalance(transaction.Sender);
            long receiverBalance = temporaryBalances.GetBalance(transaction.Receiver);
            if (transaction.Amount > senderBalance)
                throw new ArgumentException("A transaction exceeds its sender's available balance.", nameof(block));

            if (transaction.Amount > long.MaxValue - receiverBalance)
                throw new ArgumentException("A transaction would overflow its receiver's balance.", nameof(block));

            temporaryBalances.SetBalance(transaction.Sender, senderBalance - transaction.Amount);
            temporaryBalances.SetBalance(transaction.Receiver, receiverBalance + transaction.Amount);
        }
    }
}
