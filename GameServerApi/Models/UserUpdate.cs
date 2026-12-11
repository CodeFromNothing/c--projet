using System.ComponentModel.DataAnnotations;

namespace GameServerApi.Models;

public record UserUpdate
{
    [Required]
    [RegularExpression(ReglesSaisie.Pseudo,
        ErrorMessage = "Le pseudo doit contenir de 3 à 20 lettres ou chiffres.")]
    public string Username { get; init; } = string.Empty;

    // Facultatif : absent ou vide => l'ancien mot de passe est conservé.
    // Pas de [Required] ni de [MinLength] : la longueur est imposée par le motif.
    [RegularExpression(ReglesSaisie.MotDePasse,
        ErrorMessage = "Le mot de passe doit contenir de 4 à 20 caractères : lettres, chiffres ou &^!@#.")]
    public string? Password { get; init; }

    public UserRole Role { get; init; }
}
