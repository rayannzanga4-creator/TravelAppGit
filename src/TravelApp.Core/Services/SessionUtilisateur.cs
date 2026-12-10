using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Retient l'utilisateur connecté pendant toute la session.
// Les services s'en servent pour savoir "qui a fait l'action".
public class SessionUtilisateur
{
    public Utilisateur? Utilisateur { get; set; }

    public int? UtilisateurId => Utilisateur?.Id;
}
