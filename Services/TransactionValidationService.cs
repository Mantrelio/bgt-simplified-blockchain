public class TransactionValidationService
{
    private readonly Dictionary<string, long> balances;
    private readonly HashSet<string> confirmedTransactionIds;

    public TransactionValidationService(Dictionary<string, long> balances, HashSet<string> confirmedTransactionIds)
    {
        this.balances = balances;
        this.confirmedTransactionIds = confirmedTransactionIds;
    }

    public string? Execute(Transaction transaction)
    {
        if (!balances.ContainsKey(transaction.Sender) || !balances.ContainsKey(transaction.Receiver))
            return "Unknown sender or receiver.";

        if (transaction.Amount <= 0)
            return "Amount must be positive.";

        if (transaction.Sender == transaction.Receiver)
            return "Sender and receiver must be different.";

        if (transaction.TransactionId != transaction.CalculateTransactionId())
            return "Transaction ID does not match its contents.";

        if (confirmedTransactionIds.Contains(transaction.TransactionId))
            return "Transaction is already confirmed.";

        return null;
    }
}
