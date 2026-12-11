namespace GameServerApi.Models;

public class Progression
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int Count { get; set; } = 0;
    public int TotalClickValue { get; set; } = 0;
    public int Multiplier { get; set; } = 1;
    public int BestScore { get; set; } = 0;
}
