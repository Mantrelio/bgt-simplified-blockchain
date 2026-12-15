using System.Text;

public class Transaction
{
    public string Sender { get; }
    public string Receiver { get; }
    public long Amount { get; }
    public long Sequence { get; }
    public string TransactionId { get; }

    public Transaction(string sender, string receiver, long amount, long sequence)
    {
        if (string.IsNullOrWhiteSpace(sender))
        {
            throw new ArgumentException("Sender must not be empty or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(receiver))
        {
            throw new ArgumentException("Receiver must not be empty or whitespace.");
        }

        if (sender.Contains('|') || receiver.Contains('|'))
        {
            throw new ArgumentException("Sender and receiver must not contain the '|' separator.");
        }

        if (sender == receiver)
        {
            throw new ArgumentException($"Receiver '{receiver}' must be different from the sender.");
        }

        if (amount <= 0)
        {
            throw new ArgumentException($"Amount '{amount}' must be positive.");
        }

        Sender = sender;
        Receiver = receiver;
        Amount = amount;
        Sequence = sequence;
        TransactionId = CalculateTransactionId();
    }

    public string CalculateTransactionId()
    {
        string text = $"{Sender}|{Receiver}|{Amount}|{Sequence}";
        return SimpleHash.Execute(Encoding.UTF8.GetBytes(text));
    }
}
