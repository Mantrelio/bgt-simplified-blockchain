public class TransactionGenerator
{
    private readonly Random random;
    private long nextSequence = 1;

    public TransactionGenerator(Random random)
    {
        this.random = random;
    }

    public List<Transaction> Generate(IReadOnlyList<User> users, int count, long minimumAmount = 1, long maximumAmount = 1_000)
    {
        if (count < 0) throw new ArgumentException("Transaction count must not be negative.");

        if (minimumAmount <= 0) throw new ArgumentException("Minimum amount must be positive.");

        if (maximumAmount < minimumAmount) throw new ArgumentException("Maximum amount must not be less than minimum amount.");

        if (count > 0 && users.Count < 2) throw new ArgumentException("At least two users are required to generate transactions.");

        List<Transaction> transactions = new List<Transaction>();
        HashSet<string> transactionIds = new();

        while (transactions.Count < count)
        {
            int senderIndex = random.Next(users.Count);
            int receiverIndex = random.Next(users.Count - 1);

            if (receiverIndex >= senderIndex) receiverIndex++;

            long amount = random.NextInt64(minimumAmount - 1, maximumAmount) + 1;
            Transaction transaction = new(
                sender: users[senderIndex].PublicKey,
                receiver: users[receiverIndex].PublicKey,
                amount: amount,
                sequence: nextSequence);

            nextSequence++;

            if (transactionIds.Add(transaction.TransactionId))
                transactions.Add(transaction);
            else
                Console.WriteLine($"Skipped duplicate transaction ID: {transaction.TransactionId}.");
        }

        return transactions;
    }
}
