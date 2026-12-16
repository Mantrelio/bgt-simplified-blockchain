using System.Diagnostics;
using System.Text.Json;

const int version = 1;
const int difficulty = 3;
const int maxMiningAttempts = 100_000;

Stopwatch totalTimer = Stopwatch.StartNew();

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
long initialFunds = balances.Values.Sum();

JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
string initialStateJson = JsonSerializer.Serialize(users, jsonOptions);
File.WriteAllText("initial-state.json", initialStateJson);

TransactionGenerator transactionGenerator = new(random);
List<Transaction> transactionPool = transactionGenerator.Generate(users, 10_000);
int transactionCount = transactionPool.Count;
string transactionsJson = JsonSerializer.Serialize(transactionPool, jsonOptions);
File.WriteAllText("transactions.json", transactionsJson);

TransactionValidationService transactionValidationService = new(balances, confirmedTransactionIds);
BlockCandidateService blockCandidateService = new(random, balances, transactionValidationService, version, difficulty);
MiningService miningService = new();
BlockValidationService blockValidationService = new(blocks, balances, transactionValidationService, version, difficulty);

Simulation simulation = new(blocks, transactionPool, balances, confirmedTransactionIds,
    blockCandidateService, miningService, blockValidationService, maxMiningAttempts);
simulation.Execute();

totalTimer.Stop();
int includedCount = confirmedTransactionIds.Count;
int remainingCount = transactionPool.Count;
int rejectedCount = transactionCount - includedCount - remainingCount;

Console.WriteLine("Simulation summary");
Console.WriteLine($"Users: {users.Count}");
Console.WriteLine($"Transactions: {transactionCount}");
Console.WriteLine($"Accepted blocks (excluding genesis): {blocks.Count - 1}");
Console.WriteLine($"Included payments: {includedCount}");
Console.WriteLine($"Rejected payments: {rejectedCount}");
Console.WriteLine($"Remaining payments: {remainingCount}");
Console.WriteLine($"Initial funds: {initialFunds}");
Console.WriteLine($"Final funds: {balances.Values.Sum()}");
Console.WriteLine($"Total runtime: {totalTimer.Elapsed.TotalSeconds:F3} s");
