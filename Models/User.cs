public class User
{
    public string Name { get; }
    public string PublicKey { get; }
    public long InitialBalance { get; }

    public User(string name, long initialBalance, string? publicKey = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name must not be empty or whitespace.");

        if (publicKey != null && string.IsNullOrWhiteSpace(publicKey)) throw new ArgumentException("Public key must not be empty or whitespace.");

        if (initialBalance < 0) throw new ArgumentException("Initial balance must not be negative.");

        Name = name;
        PublicKey = publicKey ?? Guid.NewGuid().ToString("N");
        InitialBalance = initialBalance;
    }
}
