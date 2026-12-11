namespace GameServerApi.Models;

// Expressions régulières utilisées pour valider les données saisies
public static class ReglesSaisie
{
    // De 3 à 20 lettres ou chiffres
    public const string Pseudo = @"^[a-zA-Z0-9]{3,20}$";

    // De 4 à 20 caractères : lettres, chiffres et &^!@#
    public const string MotDePasse = @"^[a-zA-Z0-9&^!@#]{4,20}$";
}
