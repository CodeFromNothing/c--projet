namespace GameServerApi.Exceptions;

// Erreur métier : porte le message, le code d'erreur et le code HTTP de la réponse
public class GameException : Exception
{
    public string Code { get; }
    public int StatusCode { get; }

    public GameException(string message, string code, int statusCode) : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }
}
