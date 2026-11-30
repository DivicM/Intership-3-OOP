public class Room : Entity
{
    public int Number { get; }
    public int Floor { get; }
    public RoomCategory Category { get; }
    public int Capacity { get; }
    public decimal PricePerNight { get; }

    public Room(int number, int floor, RoomCategory category, int capacity, decimal pricePerNight)
    {
        if (number <= 0)
            throw new ArgumentException("Broj sobe mora biti pozitivan.");
        if (floor < 0)
            throw new ArgumentException("Kat ne može biti negativan.");
        if (capacity <= 0)
            throw new ArgumentException("Kapacitet mora biti barem 1.");
        if (pricePerNight <= 0)
            throw new ArgumentException("Cijena noćenja mora biti veća od 0.");

        Number = number;
        Floor = floor;
        Category = category;
        Capacity = capacity;
        PricePerNight = pricePerNight;
    }
}
