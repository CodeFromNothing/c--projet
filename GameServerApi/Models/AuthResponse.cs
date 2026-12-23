namespace GameServerApi.Models;

public record AuthResponse(string Token, UserPublic User);
