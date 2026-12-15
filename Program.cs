Random random = new Random(42);
BalanceRepository balanceRepository = new();
UserGenerator userGenerator = new(random, balanceRepository);

List<User> users = userGenerator.Generate(1_000);

Console.WriteLine($"Generated {users.Count} users.");
