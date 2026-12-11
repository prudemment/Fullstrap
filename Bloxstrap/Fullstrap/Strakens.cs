namespace Bloxstrap.Fullstrap
{
    public record StrakenTransaction(string Date, string Description, string Amount);

    // balance and history of Strakens (the real data will come from the Fullstrap server)
    public static class Strakens
    {
        public static int Balance { get; set; } = 0;

        public static List<StrakenTransaction> Transactions { get; } = new();
    }
}
