public class TransactionRepository
{
    private readonly List<Transaction> transactions = new List<Transaction>();

    public IReadOnlyList<Transaction> Transactions { get; }

    public TransactionRepository()
    {
        Transactions = transactions.AsReadOnly();
    }

    public void AddTransaction(Transaction transaction)
    {
        transactions.Add(transaction);
    }

    public bool RemoveTransaction(Transaction transaction)
    {
        return transactions.Remove(transaction);
    }
}
