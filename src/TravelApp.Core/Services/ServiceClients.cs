using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Toutes les opérations sur les clients de l'agence.
public class ServiceClients
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceJournal _journal;
    private readonly SessionUtilisateur _session;

    public ServiceClients(
        ContexteTravel contexte,
        ServiceJournal journal,
        SessionUtilisateur session)
    {
        _contexte = contexte;
        _journal = journal;
        _session = session;
    }

    public Task<List<Client>> ListerAsync(string? recherche = null, bool inclureInactifs = true)
    {
        // On inclut l'agent qui a vérifié la pièce (pour afficher son nom).
        IQueryable<Client> requete =
            _contexte.Clients.AsNoTracking().Include(c => c.PieceVerifieePar);

        if (!inclureInactifs)
        {
            requete = requete.Where(c => c.Actif);
        }

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var texte = recherche.Trim();
            requete = requete.Where(c =>
                c.Nom.Contains(texte) ||
                c.Prenom.Contains(texte) ||
                c.Telephone.Contains(texte));
        }

        return requete
            .OrderBy(c => c.Nom)
            .ThenBy(c => c.Prenom)
            .ToListAsync();
    }

    public Task<List<Client>> ListerActifsAsync()
    {
        return ListerAsync(null, inclureInactifs: false);
    }

    public Task<Client?> ObtenirAsync(int id)
    {
        return _contexte.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Client> AjouterAsync(
        string nom,
        string prenom,
        string telephone,
        string? email,
        string? adresse,
        string? numeroPiece,
        byte[]? photo = null)
    {
        VerifierChamps(nom, prenom, telephone, email);

        var client = new Client
        {
            Nom = nom.Trim(),
            Prenom = prenom.Trim(),
            Telephone = telephone.Trim(),
            Email = Vider(email),
            Adresse = Vider(adresse),
            NumeroPiece = Vider(numeroPiece),
            Photo = photo,
            Actif = true,
            DateCreation = DateTime.Now,
        };

        _contexte.Clients.Add(client);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync("Création client", "Client", client.Id, client.NomComplet);
        return client;
    }

    public async Task ModifierAsync(
        int id,
        string nom,
        string prenom,
        string telephone,
        string? email,
        string? adresse,
        string? numeroPiece)
    {
        VerifierChamps(nom, prenom, telephone, email);

        _contexte.ChangeTracker.Clear();
        var client = await _contexte.Clients.FindAsync(id)
            ?? throw new InvalidOperationException("Client introuvable.");

        client.Nom = nom.Trim();
        client.Prenom = prenom.Trim();
        client.Telephone = telephone.Trim();
        client.Email = Vider(email);
        client.Adresse = Vider(adresse);
        client.NumeroPiece = Vider(numeroPiece);

        await _contexte.SaveChangesAsync();
        await _journal.EnregistrerAsync("Modification client", "Client", client.Id, client.NomComplet);
    }

    // Supprime définitivement un client qui n'a AUCUNE réservation.
    // Un client avec des réservations ne peut pas être supprimé :
    // il faut le désactiver pour garder son historique (la base le refuse aussi).
    public async Task SupprimerAsync(int id)
    {
        _contexte.ChangeTracker.Clear();

        var client = await _contexte.Clients.FindAsync(id)
            ?? throw new InvalidOperationException("Client introuvable.");

        var aDesReservations = await _contexte.Reservations
            .AnyAsync(r => r.ClientId == id);

        if (aDesReservations)
        {
            throw new InvalidOperationException(
                "Ce client a des réservations : désactivez-le plutôt que le supprimer, " +
                "pour garder l'historique.");
        }

        _contexte.Clients.Remove(client);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync("Suppression client", "Client", id, client.NomComplet);
    }

    public async Task ChangerActifAsync(int id, bool actif)
    {
        _contexte.ChangeTracker.Clear();
        var client = await _contexte.Clients.FindAsync(id)
            ?? throw new InvalidOperationException("Client introuvable.");

        client.Actif = actif;
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            actif ? "Réactivation client" : "Désactivation client",
            "Client",
            client.Id,
            client.NomComplet);
    }

    // Enregistre les photos recto/verso de la pièce filmée à la webcam.
    // La pièce est considérée vérifiée par l'agent connecté (traçabilité).
    // Si les deux images sont vides, la vérification est annulée.
    public async Task EnregistrerPieceAsync(int id, byte[]? recto, byte[]? verso)
    {
        _contexte.ChangeTracker.Clear();
        var client = await _contexte.Clients.FindAsync(id)
            ?? throw new InvalidOperationException("Client introuvable.");

        client.PieceRecto = recto;
        client.PieceVerso = verso;

        if (recto is not null)
        {
            client.PieceVerifieeLe = DateTime.Now;
            client.PieceVerifieeParId = _session.UtilisateurId;
        }
        else
        {
            client.PieceVerifieeLe = null;
            client.PieceVerifieeParId = null;
        }

        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            recto is null ? "Pièce d'identité retirée" : "Pièce d'identité vérifiée",
            "Client",
            client.Id,
            client.NomComplet);
    }

    public async Task EnregistrerPhotoAsync(int id, byte[]? photo)
    {
        _contexte.ChangeTracker.Clear();
        var client = await _contexte.Clients.FindAsync(id)
            ?? throw new InvalidOperationException("Client introuvable.");

        client.Photo = photo;
        await _contexte.SaveChangesAsync();
        await _journal.EnregistrerAsync("Photo client modifiée", "Client", client.Id, client.NomComplet);
    }

    private static void VerifierChamps(string nom, string prenom, string telephone, string? email)
    {
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
        {
            throw new InvalidOperationException("Le nom et le prénom sont obligatoires.");
        }

        if (!string.IsNullOrWhiteSpace(email) && !email.Contains('@'))
        {
            throw new InvalidOperationException("L'adresse e-mail n'est pas valide.");
        }
    }

    private static string? Vider(string? texte)
    {
        return string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();
    }
}
