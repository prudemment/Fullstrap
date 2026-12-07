namespace Bloxstrap.Fullstrap
{
    public record RecommendedGame(long UniverseId, long PlaceId);

    // games shown in "Recommended by Fullstrap" on the home page
    // to change the list, edit the (UniverseId, PlaceId) pairs below
    public static class RecommendedGames
    {
        public static readonly IReadOnlyList<RecommendedGame> List = new RecommendedGame[]
        {
            new(994732206, 2753915549),   // Blox Fruits
            new(4777817887, 13772394625), // Blade Ball
            new(383310974, 920587237),    // Adopt Me!
            new(1685831367, 4924922222),  // Brookhaven RP
            new(66654135, 142823291),     // Murder Mystery 2
            new(3317771874, 8737899170),  // Pet Simulator 99
        };
    }
}
