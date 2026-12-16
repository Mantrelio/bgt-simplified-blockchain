using System.Text.Json;

const int version = 1;
const int difficulty = 3;
const int maxMiningAttempts = 100_000;

List<Block> blocks = new List<Block>() { Block.CreateGenesis() };
HashSet<string> confirmedTransactionIds = new();

Random random = new Random(42);
UserGenerator userGenerator = new(random);
List<User> users = userGenerator.Generate(1_000);

Dictionary<string, long> balances = new Dictionary<string, long>();
foreach (User user in users)
{
    balances.Add(user.PublicKey, user.InitialBalance);
}

JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
string initialStateJson = JsonSerializer.Serialize(users, jsonOptions);
File.WriteAllText("initial-state.json", initialStateJson);

TransactionGenerator transactionGenerator = new(random);
List<Transaction> transactionPool = transactionGenerator.Generate(users, 10_000);
string transactionsJson = JsonSerializer.Serialize(transactionPool, jsonOptions);
File.WriteAllText("transactions.json", transactionsJson);

Console.WriteLine($"Generated {users.Count} users.");
Console.WriteLine($"Generated {transactionPool.Count} transactions.");

TransactionValidationService transactionValidationService = new(balances, confirmedTransactionIds);
BlockCandidateService blockCandidateService = new(random, balances, transactionValidationService, version, difficulty);
MiningService miningService = new();
BlockValidationService blockValidationService = new(blocks, balances, transactionValidationService, version, difficulty);

Simulation simulation = new(blocks, transactionPool, blockCandidateService, miningService, blockValidationService, maxMiningAttempts);
simulation.Execute();
