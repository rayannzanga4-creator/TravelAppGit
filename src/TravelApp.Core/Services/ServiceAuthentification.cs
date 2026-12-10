using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Vérifie le login et le mot de passe saisis dans l'écran de connexion.
public class ServiceAuthentification
{
    private readonly ContexteTravel _contexte;

    public ServiceAuthentification(ContexteTravel contexte)
    {
        _contexte = contexte;
    }

    // Retourne l'utilisateur si les informations sont correctes,
    // ou null si le login est inconnu, le compte désactivé ou le mot de passe faux.
    public async Task<Utilisateur?> ConnecterAsync(string login, string motDePasse)
    {
        // Le contexte garde l'utilisateur précédent en mémoire : on le vide
        // pour relire le mot de passe et l'état du compte depuis la base.
        _contexte.ChangeTracker.Clear();

        var utilisateur = await _contexte.Utilisateurs
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == login);

        if (utilisateur is null || !utilisateur.Actif)
        {
            return null;
        }

        // BCrypt.Verify compare le mot de passe saisi avec l'empreinte stockée.
        if (!BCrypt.Net.BCrypt.Verify(motDePasse, utilisateur.MotDePasseHache))
        {
            return null;
        }

        // On garde la trace de la dernière connexion.
        utilisateur.DerniereConnexion = DateTime.Now;
        await _contexte.SaveChangesAsync();

        return utilisateur;
    }
}
