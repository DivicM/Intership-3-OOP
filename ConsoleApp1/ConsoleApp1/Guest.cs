public class Guest : Person
{

    public const int MinPasswordLength = 6;

    public string Email { get; }
    private readonly string password;
    private readonly List<Room> favourites = new();

    public IReadOnlyList<Room> Favourites => favourites;

    public Guest(string name, string surname, int birthYear,string email, string password)
        :base (name, surname, birthYear)
    {

<<<<<<< Updated upstream
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Neispravan mail!");
        if (password.Length < 6 || password == null)
            throw new ArgumentException("Lozinka mora imati barem 6 znakova");
=======
        if (!IsValidEmail(email))
            throw new ArgumentException("Neispravan email.");
        if (password == null || password.Length < MinPasswordLength)
            throw new ArgumentException($"Lozinka mora imati barem {MinPasswordLength} znakova.");

        Email = NormalizeEmail(email);
        this.password = password;
>>>>>>> Stashed changes

        Email = email.Trim().ToLower();
        this.password = password;

    }
<<<<<<< Updated upstream

    public IReadOnlyList<Room> Favourites => favourites;

=======
    
>>>>>>> Stashed changes
    public bool CheckPassword(string input) => input == password;
    public bool AddFavourite(Room room)
    {
        if (favourites.Contains(room))
        {
            return false;

        }
        favourites.Add(room);

        MakeChange();
        return true;
    }
    public bool RemoveFavourite(Room room)
    {
        if (!favourites.Remove(room))
            return false;

        MakeChange();
        return true;
    }

<<<<<<< Updated upstream
=======
    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var at = email.IndexOf('@');
        return at > 0                                  
            && at == email.LastIndexOf('@')            
            && email.LastIndexOf('.') > at + 1         
            && !email.EndsWith('.');
    }
    public static string NormalizeEmail(string email) => email.Trim().ToLower();
>>>>>>> Stashed changes
}