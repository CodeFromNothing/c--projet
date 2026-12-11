using System.ComponentModel.DataAnnotations;

namespace GameServerApi.Models;

public record UserPass
{
    [Required]
    [RegularExpression(ReglesSaisie.Pseudo,
        ErrorMessage = "Le pseudo doit contenir de 3 à 20 lettres ou chiffres.")]
    public string Username { get; init; } = string.Empty;

    [Required]
    [RegularExpression(ReglesSaisie.MotDePasse,
        ErrorMessage = "Le mot de passe doit contenir de 4 à 20 caractères : lettres, chiffres ou &^!@#.")]
    public string Password { get; init; } = string.Empty;
}
