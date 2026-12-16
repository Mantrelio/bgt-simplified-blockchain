public class BalanceRepository
{
    private readonly Dictionary<string, long> balances = new();

    public void AddAccount(string publicKey, long initialBalance)
    {
        if (string.IsNullOrWhiteSpace(publicKey)) throw new ArgumentException("Public key must not be empty or whitespace.");

        if (initialBalance < 0) throw new ArgumentException("Initial balance must not be negative.");

        balances.Add(publicKey, initialBalance);
    }

    public long GetBalance(string publicKey)
    {
        return balances[publicKey];
    }

    public bool HasAccount(string publicKey)
    {
        return balances.ContainsKey(publicKey);
    }

    public BalanceRepository Copy()
    {
        BalanceRepository copy = new();
        foreach (KeyValuePair<string, long> account in balances)
        {
            copy.AddAccount(account.Key, account.Value);
        }

        return copy;
    }

    public void SetBalance(string publicKey, long balance)
    {
        if (balance < 0) throw new ArgumentException("Balance must not be negative.");

        if (!balances.ContainsKey(publicKey)) throw new KeyNotFoundException($"Account '{publicKey}' does not exist.");

        balances[publicKey] = balance;
    }
}
