using System.Text;

public static class SeperatedStringHash
{
    public static string GenerateHash(List<string> values)
    {
        string text = string.Join("|", values);
        return SimpleHash.Execute(Encoding.UTF8.GetBytes(text));
    }
}
