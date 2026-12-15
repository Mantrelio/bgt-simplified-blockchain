public class UserGenerator
{
    private readonly Random random;
    private readonly BalanceRepository balanceRepository;
    private int nextUserNumber = 1;

    public UserGenerator(Random random, BalanceRepository balanceRepository)
    {
        this.random = random;
        this.balanceRepository = balanceRepository;
    }

    public List<User> Generate(int count, long minimumBalance = 100, long maximumBalance = 1_000_000)
    {
        if (count < 0) throw new ArgumentException("User count must not be negative.");

        if (minimumBalance < 0) throw new ArgumentException("Minimum balance must not be negative.");

        if (maximumBalance < minimumBalance) throw new ArgumentException("Maximum balance must not be less than minimum balance.");

        List<User> users = new List<User>();

        for (int i = 0; i < count; i++)
        {
            string publicKey = nextUserNumber.ToString("x32");
            long balance = random.NextInt64(minimumBalance - 1, maximumBalance) + 1;
            User user = new(
                name: $"User {nextUserNumber}",
                initialBalance: balance,
                publicKey: publicKey);

            balanceRepository.AddAccount(user.PublicKey, user.InitialBalance);
            users.Add(user);
            nextUserNumber++;
        }

        return users;
    }
}
