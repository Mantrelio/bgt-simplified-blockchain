using System.Reflection;
using Xunit;

public class TransactionValidationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ZeroOrNegativeAmount_RejectsWithReason(long amount)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Transaction("alice", "bob", amount, 1));

        Assert.Contains("must be positive", exception.Message);
    }

    [Fact]
    public void Validate_UnknownReceiver_RejectsWithReason()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100 };
        TransactionValidationService validator = new(balances, new HashSet<string>());
        Transaction transaction = new("alice", "unknown", 10, 1);

        string? reason = validator.Execute(transaction);

        Assert.Equal("Unknown sender or receiver.", reason);
    }

    [Fact]
    public void Validate_ChangedId_RejectsWithReason()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 100, ["bob"] = 0 };
        TransactionValidationService validator = new(balances, new HashSet<string>());
        Transaction transaction = new("alice", "bob", 10, 1);

        FieldInfo idField = typeof(Transaction).GetField(
            "<TransactionId>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
        idField.SetValue(transaction, new string('0', 64));

        string? reason = validator.Execute(transaction);

        Assert.Equal("Transaction ID does not match its contents.", reason);
    }

    [Fact]
    public void Validate_ConfirmedTransaction_RejectsReplayWithReason()
    {
        Dictionary<string, long> balances = new() { ["alice"] = 90, ["bob"] = 10 };
        Transaction transaction = new("alice", "bob", 10, 1);
        HashSet<string> confirmedIds = new() { transaction.TransactionId };
        TransactionValidationService validator = new(balances, confirmedIds);

        string? reason = validator.Execute(transaction);

        Assert.Equal("Transaction is already confirmed.", reason);
        Assert.Equal(90L, balances["alice"]);
        Assert.Equal(10L, balances["bob"]);
        Assert.Single(confirmedIds);
    }
}
