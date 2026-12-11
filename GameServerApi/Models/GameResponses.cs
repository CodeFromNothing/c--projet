namespace GameServerApi.Models;

public record ClickResponse(int Count, int Multiplier, int TotalClickValue);

public record ResetCostResponse(int Cost);

public record BestScoreResponse(int UserId, int BestScore);
