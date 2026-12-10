using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Gère les comptes de connexion (utilisateurs) et leurs rôles.
public class ServiceUtilisateurs
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceJournal _journal;
    private readonly SessionUtilisateur _session;

    public ServiceUtilisateurs(
        ContexteTravel contexte,
        ServiceJournal journal,
        SessionUtilisateur session)
    {
        _contexte = contexte;
        _journal = journal;
        _session = session;
    }

    public Task<List<Utilisateur>> ListerAsync()
    {
        return _contexte.Utilisateurs
            .AsNoTracking()
            .Include(u => u.Role)
            .OrderBy(u => u.Nom)
            .ThenBy(u => u.Prenom)
            .ToListAsync();
    }

    public Task<List<Role>> ListerRolesAsync()
    {
        return _contexte.Roles
            .AsNoTracking()
            .OrderBy(r => r.Nom)
            .ToListAsync();
    }

    public async Task<Utilisateur> AjouterAsync(
        string nom,
        string prenom,
        string login,
        string motDePasse,
        int roleId,
        byte[]? photo = null)
    {
        nom = nom.Trim();
        prenom = prenom.Trim();
        login = login.Trim();

        if (nom.Length == 0 || prenom.Length == 0 || login.Length == 0)
        {
            throw new InvalidOperationException(
                "Le nom, le prénom et le login sont obligatoires.");
        }

        if (motDePasse.Length < 6)
        {
            throw new InvalidOperationException(
                "Le mot de passe doit contenir au moins 6 caractères.");
        }

        if (await _contexte.Utilisateurs.AnyAsync(u =>
                u.Login.ToLower() == login.ToLower()))
        {
            throw new InvalidOperationException($"Le login « {login} » existe déjà.");
        }

        if (!await _contexte.Roles.AnyAsync(r => r.Id == roleId))
        {
            throw new InvalidOperationException("Choisissez un rôle.");
        }

        var utilisateur = new Utilisateur
        {
            Nom = nom,
            Prenom = prenom,
            Login = login,
            MotDePasseHache = BCrypt.Net.BCrypt.HashPassword(motDePasse),
            RoleId = roleId,
            Actif = true,
            Photo = photo,
            DateCreation = DateTime.Now,
        };

        _contexte.Utilisateurs.Add(utilisateur);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Création utilisateur", "Utilisateur", utilisateur.Id,
            $"{utilisateur.NomComplet} ({login})");

        return utilisateur;
    }

    public async Task ModifierAsync(
        int id,
        string nom,
        string prenom,
        int roleId,
        bool actif,
        string? nouveauMotDePasse = null)
    {
        nom = nom.Trim();
        prenom = prenom.Trim();

        if (nom.Length == 0 || prenom.Length == 0)
        {
            throw new InvalidOperationException("Le nom et le prénom sont obligatoires.");
        }

        _contexte.ChangeTracker.Clear();
        var utilisateur = await _contexte.Utilisateurs
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new InvalidOperationException("Utilisateur introuvable.");

        if (!actif && id == _session.UtilisateurId)
        {
            throw new InvalidOperationException(
                "Vous ne pouvez pas désactiver votre propre compte.");
        }

        // On doit toujours garder au moins un administrateur actif.
        var etaitAdminActif = utilisateur.Role.Nom == Constantes.RoleAdministrateur &&
                              utilisateur.Actif;

        var nouveauRole = await _contexte.Roles.FindAsync(roleId)
            ?? throw new InvalidOperationException("Rôle introuvable.");

        var seraAdminActif = nouveauRole.Nom == Constantes.RoleAdministrateur && actif;

        if (etaitAdminActif && !seraAdminActif)
        {
            var autresAdmins = await _contexte.Utilisateurs
                .AsNoTracking()
                .Include(u => u.Role)
                .CountAsync(u => u.Id != id && u.Actif &&
                                 u.Role.Nom == Constantes.RoleAdministrateur);

            if (autresAdmins == 0)
            {
                throw new InvalidOperationException(
                    "Impossible : il doit rester au moins un administrateur actif.");
            }
        }

        utilisateur.Nom = nom;
        utilisateur.Prenom = prenom;
        utilisateur.RoleId = roleId;
        utilisateur.Actif = actif;

        if (!string.IsNullOrWhiteSpace(nouveauMotDePasse))
        {
            if (nouveauMotDePasse.Length < 6)
            {
                throw new InvalidOperationException(
                    "Le mot de passe doit contenir au moins 6 caractères.");
            }

            utilisateur.MotDePasseHache = BCrypt.Net.BCrypt.HashPassword(nouveauMotDePasse);
        }

        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            actif ? "Modification utilisateur" : "Désactivation utilisateur",
            "Utilisateur",
            id,
            utilisateur.NomComplet);
    }

    // Supprime définitivement un compte.
    // Les réservations, paiements et journaux liés sont conservés :
    // la base met simplement leur référence utilisateur à vide (ON DELETE SET NULL).
    public async Task SupprimerAsync(int id)
    {
        _contexte.ChangeTracker.Clear();
        var utilisateur = await _contexte.Utilisateurs
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new InvalidOperationException("Utilisateur introuvable.");

        if (id == _session.UtilisateurId)
        {
            throw new InvalidOperationException(
                "Vous ne pouvez pas supprimer votre propre compte.");
        }

        // On doit toujours garder au moins un administrateur actif.
        if (utilisateur.Actif && utilisateur.Role.Nom == Constantes.RoleAdministrateur)
        {
            var autresAdmins = await _contexte.Utilisateurs
                .AsNoTracking()
                .Include(u => u.Role)
                .CountAsync(u => u.Id != id && u.Actif &&
                                 u.Role.Nom == Constantes.RoleAdministrateur);

            if (autresAdmins == 0)
            {
                throw new InvalidOperationException(
                    "Impossible : il doit rester au moins un administrateur actif.");
            }
        }

        _contexte.Utilisateurs.Remove(utilisateur);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Suppression utilisateur", "Utilisateur", id,
            $"{utilisateur.NomComplet} ({utilisateur.Login})");
    }

    public async Task EnregistrerPhotoAsync(int id, byte[]? photo)
    {
        _contexte.ChangeTracker.Clear();
        var utilisateur = await _contexte.Utilisateurs.FindAsync(id)
            ?? throw new InvalidOperationException("Utilisateur introuvable.");

        utilisateur.Photo = photo;
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Photo utilisateur modifiée", "Utilisateur", id, utilisateur.NomComplet);
    }
}
