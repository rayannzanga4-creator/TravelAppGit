using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Donnees;

// Le "DbContext" est le lien entre le code C# et la base MySQL.
// Chaque DbSet correspond à une table de la base.
public class ContexteTravel : DbContext
{
    public ContexteTravel(DbContextOptions<ContexteTravel> options) : base(options)
    {
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Pays> Pays => Set<Pays>();
    public DbSet<Ville> Villes => Set<Ville>();
    public DbSet<LieuTouristique> LieuxTouristiques => Set<LieuTouristique>();
    public DbSet<TypeTransport> TypesTransport => Set<TypeTransport>();
    public DbSet<Vehicule> Vehicules => Set<Vehicule>();
    public DbSet<Voyage> Voyages => Set<Voyage>();
    public DbSet<EtapeVoyage> EtapesVoyage => Set<EtapeVoyage>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Passager> Passagers => Set<Passager>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Facture> Factures => Set<Facture>();
    public DbSet<Recu> Recus => Set<Recu>();
    public DbSet<Depense> Depenses => Set<Depense>();
    public DbSet<Journal> Journaux => Set<Journal>();
    public DbSet<Parametre> Parametres => Set<Parametre>();

    // Cette méthode décrit les règles précises de la base :
    // clés uniques, relations entre tables, types de colonnes, etc.
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // ---------- Comptes ----------
        // Deux rôles ne peuvent pas avoir le même nom.
        b.Entity<Role>().HasIndex(r => r.Nom).IsUnique();

        // Deux utilisateurs ne peuvent pas avoir le même login.
        b.Entity<Utilisateur>().HasIndex(u => u.Login).IsUnique();

        // La photo est stockée dans une colonne "mediumblob" (jusqu'à 16 Mo).
        b.Entity<Utilisateur>().Property(u => u.Photo).HasColumnType("mediumblob");

        // Un utilisateur possède un rôle ; on interdit la suppression
        // d'un rôle encore utilisé.
        b.Entity<Utilisateur>()
            .HasOne(u => u.Role)
            .WithMany()
            .HasForeignKey(u => u.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------- Clients ----------
        b.Entity<Client>().Property(c => c.Photo).HasColumnType("mediumblob");

        // Les deux faces de la pièce d'identité filmée à la webcam.
        b.Entity<Client>().Property(c => c.PieceRecto).HasColumnType("mediumblob");
        b.Entity<Client>().Property(c => c.PieceVerso).HasColumnType("mediumblob");

        // L'agent qui a vérifié la pièce ; si son compte est supprimé,
        // la vérification garde sa date mais plus son auteur.
        b.Entity<Client>()
            .HasOne(c => c.PieceVerifieePar)
            .WithMany()
            .HasForeignKey(c => c.PieceVerifieeParId)
            .OnDelete(DeleteBehavior.SetNull);

        // ---------- Géographie ----------
        b.Entity<Pays>().HasIndex(p => p.Nom).IsUnique();

        // Une ville est unique dans son pays (Douala ne peut apparaître qu'une fois).
        b.Entity<Ville>().HasIndex(v => new { v.Nom, v.PaysId }).IsUnique();

        b.Entity<Ville>()
            .HasOne(v => v.Pays)
            .WithMany()
            .HasForeignKey(v => v.PaysId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<LieuTouristique>()
            .HasOne(l => l.Ville)
            .WithMany()
            .HasForeignKey(l => l.VilleId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------- Flotte ----------
        b.Entity<Vehicule>()
            .HasOne(v => v.TypeTransport)
            .WithMany()
            .HasForeignKey(v => v.TypeTransportId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------- Voyages ----------
        b.Entity<Voyage>().HasIndex(v => v.Reference).IsUnique();

        // Les montants sont stockés avec 2 décimales (ex. 15000.00 FCFA).
        b.Entity<Voyage>().Property(v => v.Tarif).HasPrecision(14, 2);

        // Le tracé GeoJSON peut être long.
        b.Entity<Voyage>().Property(v => v.Geometrie).HasColumnType("longtext");

        // Les tracés des routes alternatives sont aussi longs.
        b.Entity<Voyage>().Property(v => v.AlternativesJson).HasColumnType("longtext");

        // Un voyage a DEUX liens vers la ville (départ et arrivée) :
        // il faut donc indiquer explicitement lequel est lequel.
        b.Entity<Voyage>()
            .HasOne(v => v.VilleDepart)
            .WithMany()
            .HasForeignKey(v => v.VilleDepartId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Voyage>()
            .HasOne(v => v.VilleArrivee)
            .WithMany()
            .HasForeignKey(v => v.VilleArriveeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Voyage>()
            .HasOne(v => v.Vehicule)
            .WithMany()
            .HasForeignKey(v => v.VehiculeId)
            .OnDelete(DeleteBehavior.SetNull);

        // Deux étapes ne peuvent pas avoir le même numéro d'ordre
        // dans un même voyage.
        b.Entity<EtapeVoyage>().HasIndex(e => new { e.VoyageId, e.Ordre }).IsUnique();

        // Si on supprime un voyage, ses étapes sont supprimées aussi.
        b.Entity<EtapeVoyage>()
            .HasOne(e => e.Voyage)
            .WithMany(v => v.Etapes)
            .HasForeignKey(e => e.VoyageId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<EtapeVoyage>()
            .HasOne(e => e.Ville)
            .WithMany()
            .HasForeignKey(e => e.VilleId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------- Réservations ----------
        b.Entity<Reservation>().HasIndex(r => r.Reference).IsUnique();
        b.Entity<Reservation>().Property(r => r.MontantTotal).HasPrecision(14, 2);

        b.Entity<Reservation>()
            .HasOne(r => r.Client)
            .WithMany()
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Reservation>()
            .HasOne(r => r.Voyage)
            .WithMany()
            .HasForeignKey(r => r.VoyageId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Reservation>()
            .HasOne(r => r.CreePar)
            .WithMany()
            .HasForeignKey(r => r.CreeParId)
            .OnDelete(DeleteBehavior.SetNull);

        // Si on supprime une réservation, ses passagers sont supprimés.
        b.Entity<Passager>()
            .HasOne(p => p.Reservation)
            .WithMany(r => r.Passagers)
            .HasForeignKey(p => p.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        // ---------- Finances ----------
        b.Entity<Paiement>().Property(p => p.Montant).HasPrecision(14, 2);

        b.Entity<Paiement>()
            .HasOne(p => p.Reservation)
            .WithMany(r => r.Paiements)
            .HasForeignKey(p => p.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Paiement>()
            .HasOne(p => p.EnregistrePar)
            .WithMany()
            .HasForeignKey(p => p.EnregistreParId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Entity<Facture>().HasIndex(f => f.Numero).IsUnique();
        b.Entity<Facture>().Property(f => f.Montant).HasPrecision(14, 2);

        b.Entity<Facture>()
            .HasOne(f => f.Reservation)
            .WithMany()
            .HasForeignKey(f => f.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Recu>().HasIndex(r => r.Numero).IsUnique();
        b.Entity<Recu>().Property(r => r.Montant).HasPrecision(14, 2);

        b.Entity<Recu>()
            .HasOne(r => r.Paiement)
            .WithMany()
            .HasForeignKey(r => r.PaiementId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Depense>().Property(d => d.Montant).HasPrecision(14, 2);

        b.Entity<Depense>()
            .HasOne(d => d.EnregistrePar)
            .WithMany()
            .HasForeignKey(d => d.EnregistreParId)
            .OnDelete(DeleteBehavior.SetNull);

        // ---------- Administration ----------
        b.Entity<Parametre>().HasIndex(p => p.Cle).IsUnique();

        b.Entity<Journal>()
            .HasOne(j => j.Utilisateur)
            .WithMany()
            .HasForeignKey(j => j.UtilisateurId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
