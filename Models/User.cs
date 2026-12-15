public class User
{
    public string Name { get; }
    public string PublicKey { get; }

    public User(string name, string? publicKey = null)
    {
        Name = name;
        PublicKey = publicKey ?? Guid.NewGuid().ToString("N");
    }
}
