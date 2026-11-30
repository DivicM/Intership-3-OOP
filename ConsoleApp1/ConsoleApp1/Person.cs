public abstract class Person : Entity
{

    public const int MinBirthYear = 1900;

    public string Name { get; }
    public string Surname { get; }
    public int YearOfBirth {  get; }
    public string FullName => $"{Name} {Surname}";

    protected Person(string name, string surname, int birthYear)
    {

        if (!IsValidName(name))
            throw new ArgumentException("Neispravno ime.");
        if (!IsValidName(surname))
            throw new ArgumentException("Neispravno prezime.");
        if (birthYear < MinBirthYear || birthYear > DateTime.Now.Year)
            throw new ArgumentException("Neispravna godina rođenja.");


        Name = name.Trim();
        Surname = surname.Trim();
        YearOfBirth = birthYear;
    }

    public static bool IsValidName(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        foreach (char character in text)
        {
            if (!char.IsLetter(character) && character != ' ' && character != '-')
                return false;
        }
        return true;
    }


}