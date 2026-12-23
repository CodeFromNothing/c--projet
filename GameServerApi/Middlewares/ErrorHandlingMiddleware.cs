using GameServerApi.Exceptions;
using GameServerApi.Models;

namespace GameServerApi.Middlewares;

// Transforme les exceptions levées par la suite du pipeline (contrôleurs, services) en réponses HTTP
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ErrorHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (GameException e)
        {
            // Erreur métier prévue : son code HTTP, son message et son code d'erreur
            await WriteErrorAsync(context, e.StatusCode, new ErrorResponse(e.Message, e.Code));
        }
        catch (Exception e)
        {
            // Erreur imprévue : on garde la trace dans la console,
            // mais on ne renvoie jamais le message de l'exception au frontend
            Console.WriteLine(e);
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                new ErrorResponse("An unexpected error occurred", "INTERNAL_SERVER_ERROR"));
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, ErrorResponse error)
    {
        context.Response.StatusCode = statusCode;
        // WriteAsJsonAsync écrit en camelCase (message, code) et fixe le ContentType
        await context.Response.WriteAsJsonAsync(error);
    }
}
