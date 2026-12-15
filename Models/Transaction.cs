public class Transaction
{
    public string Sender { get; }
    public string Receiver { get; }
    public long Amount { get; }
    public long Sequence { get; }
    public string TransactionId { get; }

    public Transaction(string sender, string receiver, long amount, long sequence, string transactionId)
    {
        if (sender == receiver)
        {
            throw new ArgumentException($"Receiver '{receiver}' must be different from the sender.");
        }

        Sender = sender;
        Receiver = receiver;
        Amount = amount;
        Sequence = sequence;
        TransactionId = transactionId;
    }
}
