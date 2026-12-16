using System.Text.Json;

BlockchainRepository blockchainRepository = new();
Block genesisBlock = blockchainRepository.GetLatestBlock();
Console.WriteLine($"Genesis previous hash: {genesisBlock.PreviousHash}");
Console.WriteLine($"Genesis block hash: {genesisBlock.CalculateHash()}");

Random random = new Random(42);
BalanceRepository balanceRepository = new();
UserGenerator userGenerator = new(random, balanceRepository);

List<User> users = userGenerator.Generate(1_000);
JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
string initialStateJson = JsonSerializer.Serialize(users, jsonOptions);
File.WriteAllText("initial-state.json", initialStateJson);

TransactionGenerator transactionGenerator = new(random);
List<Transaction> transactions = transactionGenerator.Generate(users, 10_000);
string transactionsJson = JsonSerializer.Serialize(transactions, jsonOptions);
File.WriteAllText("transactions.json", transactionsJson);

TransactionRepository transactionRepository = new();
foreach (Transaction transaction in transactions)
{
    transactionRepository.AddTransaction(transaction);
}

Console.WriteLine($"Generated {users.Count} users.");
Console.WriteLine($"Generated {transactions.Count} transactions.");
