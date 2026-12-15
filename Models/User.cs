public class User
{
    public string Name { get; }
    public string PublicKey { get; }

    public User(string name, string? publicKey = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name must not be empty or whitespace.");
        }

        if (publicKey != null && string.IsNullOrWhiteSpace(publicKey))
        {
            throw new ArgumentException("Public key must not be empty or whitespace.");
        }

        Name = name;
        PublicKey = publicKey ?? Guid.NewGuid().ToString("N");
    }
}
