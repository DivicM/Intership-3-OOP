using System.Globalization;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

const string DateInputFormat = "d.M.yyyy";
const string DateDisplayFormat = "yyyy-MM-dd";
const int MinIdLength = 4;
const int MaxDaysAhead = 365;
const int MaxNights = 30;
const int MaxRoomNumber = 9999;
const int MaxFloor = 50;
const int MaxCapacity = 10;
const decimal MaxPricePerNight = 10000m;
const int MinEmployeeAge = 16;

var croatianCulture = new CultureInfo("hr-HR");

var guests = new List<Guest>();
var rooms = new List<Room>();
var reservations = new List<Reservation>();
var employees = new List<Employee>();
var shifts = new List<Shift>();

SeedData();
CompletePastReservations();

while (true)
{
    Console.Clear();
    Console.WriteLine("1 - Gosti\n2 - Rezervacije\n3 - Sobe\n4 - Osoblje\n5 - Izlaz iz programa");

    switch (ReadLineOrEmpty())
    {
        case "1":
            ShowGuestsMenu();
            break;
        case "2":
            ShowReservationsMenu();
            break;
        case "3":
            ShowRoomsMenu();
            break;
        case "4":
            ShowStaffMenu();
            break;
        case "5":
            return;
        default:
            ShowInvalidChoice();
            break;
    }
}


void ShowGuestsMenu()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Registracija\n2 - Prijava\n3 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                Registration();
                break;
            case "2":
                Login();
                break;
            case "3":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void Registration()
{
    Console.Clear();
    Console.WriteLine("--- Registracija ---\n");

    string name = ReadName("Ime: ");
    string surname = ReadName("Prezime: ");
    int birthYear = ReadInt("Godina rođenja: ", Person.MinBirthYear, DateTime.Now.Year);
    string email = ReadUniqueEmail();
    string password = ReadPassword();

    if (!ConfirmOrCancel("Potvrdite registraciju"))
        return;

    guests.Add(new Guest(name, surname, birthYear, email, password));
    ShowMessage($"Registracija uspješna. Dobrodošli, {name}!");
}

void Login()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("--- Prijava ---\n");

        string email = ReadText("Email: ");
        string password = ReadText("Lozinka: ");
        Guest? guest = FindGuestByEmail(email);

        if (guest != null && guest.CheckPassword(password))
        {
            ShowGuestAccountMenu(guest);
            return;
        }

        Console.WriteLine("Neispravan email ili lozinka.");
        if (!Confirm("Pokušati ponovo?"))
            return;
    }
}

void ShowGuestAccountMenu(Guest guest)
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine($"Prijavljeni ste kao {guest.FullName}\n");
        Console.WriteLine("1 - Moje rezervacije\n2 - Nova rezervacija\n3 - Pretraživanje soba\n4 - Otkazivanje rezervacije\n5 - Moji favoriti\n6 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                ShowGuestReservations(guest);
                break;
            case "2":
                CreateReservation(guest);
                break;
            case "3":
                ShowRoomSearchMenu();
                break;
            case "4":
                CancelGuestReservation(guest);
                break;
            case "5":
                ShowFavouritesMenu(guest);
                break;
            case "6":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void ShowGuestReservations(Guest guest)
{
    Console.Clear();
    List<Reservation> guestReservations = GetReservationsOf(guest);

    if (guestReservations.Count == 0)
    {
        ShowMessage("Nemate rezervacija.");
        return;
    }

    List<Reservation> sorted = SortReservations(guestReservations);
    Console.Clear();
    PrintReservations(sorted, showGuest: false);
    WaitForKey();
}

void CancelGuestReservation(Guest guest)
{
    Console.Clear();
    List<Reservation> guestReservations = GetReservationsOf(guest);

    if (guestReservations.Count == 0)
    {
        ShowMessage("Nemate rezervacija.");
        return;
    }

    Console.WriteLine($"Otkazati se može samo potvrđena rezervacija s dolaskom za više od {Reservation.MinHoursBeforeArrival}h.\n");
    PrintReservations(guestReservations, showGuest: false);

    Reservation? reservation = SelectById(guestReservations, "\nId rezervacije");
    if (reservation == null)
    {
        ShowCancelled();
        return;
    }

    if (reservation.Status != StateOfReservation.Confirmed)
    {
        ShowMessage("Moguće je otkazati samo potvrđenu rezervaciju.");
        return;
    }

    if (!reservation.IsMoreThan48hBeforeArrival())
    {
        ShowMessage($"Rezervaciju nije moguće otkazati jer je dolazak za manje od {Reservation.MinHoursBeforeArrival}h.");
        return;
    }

    if (!ConfirmOrCancel("Otkazati rezervaciju?"))
        return;

    reservation.Cancel();
    ShowMessage("Rezervacija otkazana.");
}


void ShowFavouritesMenu(Guest guest)
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Prikaz favorita\n2 - Dodavanje sobe u favorite\n3 - Uklanjanje sobe iz favorita\n4 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                ShowFavourites(guest);
                break;
            case "2":
                AddFavourite(guest);
                break;
            case "3":
                RemoveFavourite(guest);
                break;
            case "4":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void ShowFavourites(Guest guest)
{
    Console.Clear();

    if (guest.Favourites.Count == 0)
    {
        ShowMessage("Nemate omiljenih soba.");
        return;
    }

    PrintRooms(guest.Favourites);
    WaitForKey();
}

void AddFavourite(Guest guest)
{
    Console.Clear();
    List<Room> options = rooms.Where(room => !guest.Favourites.Contains(room)).ToList();

    if (options.Count == 0)
    {
        ShowMessage("Sve sobe su već u favoritima.");
        return;
    }

    PrintRooms(options);
    Room? selected = SelectRoomByNumber(options);
    if (selected == null)
    {
        ShowCancelled();
        return;
    }

    if (!ConfirmOrCancel($"Dodati sobu {selected.Number} u favorite?"))
        return;

    guest.AddFavourite(selected);
    ShowMessage("Soba dodana u favorite.");
}

void RemoveFavourite(Guest guest)
{
    Console.Clear();

    if (guest.Favourites.Count == 0)
    {
        ShowMessage("Nemate omiljenih soba.");
        return;
    }

    List<Room> options = guest.Favourites.ToList();
    PrintRooms(options);
    Room? selected = SelectRoomByNumber(options);
    if (selected == null)
    {
        ShowCancelled();
        return;
    }

    if (!ConfirmOrCancel($"Ukloniti sobu {selected.Number} iz favorita?"))
        return;

    guest.RemoveFavourite(selected);
    ShowMessage("Soba uklonjena iz favorita.");
}


void ShowReservationsMenu()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Prikaz svih rezervacija\n2 - Dodavanje rezervacije\n3 - Pretraživanje rezervacija\n4 - Uređivanje rezervacije\n5 - Brisanje rezervacije\n6 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                ShowAllReservations();
                break;
            case "2":
                AddReservationAsAdmin();
                break;
            case "3":
                ShowReservationSearchMenu();
                break;
            case "4":
                EditReservation();
                break;
            case "5":
                DeleteReservation();
                break;
            case "6":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void ShowAllReservations()
{
    Console.Clear();

    if (reservations.Count == 0)
    {
        ShowMessage("Nema rezervacija.");
        return;
    }

    List<Reservation> sorted = SortReservations(reservations);
    Console.Clear();
    PrintReservations(sorted, showGuest: true);
    WaitForKey();
}

void AddReservationAsAdmin()
{
    Console.Clear();

    if (guests.Count == 0)
    {
        ShowMessage("Nema registriranih gostiju.");
        return;
    }

    Console.WriteLine("Gosti:");
    Guest? guest = SelectFromList(guests, item => $"{item.FullName} ({item.Email})", "Odaberi gosta");
    if (guest == null)
    {
        ShowCancelled();
        return;
    }

    CreateReservation(guest);
}

void CreateReservation(Guest guest)
{
    Console.Clear();
    Console.WriteLine($"--- Nova rezervacija: {guest.FullName} ---\n");

    var (arrival, leaving) = ReadStayDates();
    List<Room> freeRooms = GetFreeRooms(arrival, leaving, null);

    if (freeRooms.Count == 0)
    {
        ShowMessage("Nema slobodnih soba u tom razdoblju.");
        return;
    }

    Console.WriteLine("\nSlobodne sobe:");
    PrintRooms(freeRooms);

    Room? selected = SelectRoomByNumber(freeRooms);
    if (selected == null)
    {
        ShowCancelled();
        return;
    }

    var reservation = new Reservation(guest, selected, arrival, leaving);
    Console.WriteLine($"\n{FormatReservation(reservation, showGuest: true)}");

    if (!ConfirmOrCancel("Potvrdite rezervaciju"))
        return;

    reservations.Add(reservation);
    ShowMessage("Rezervacija uspješno kreirana.");
}

void ShowReservationSearchMenu()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Po id-u\n2 - Po prezimenu gosta\n3 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                SearchReservationById();
                break;
            case "2":
                SearchReservationsBySurname();
                break;
            case "3":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void SearchReservationById()
{
    Console.Clear();
    Reservation? reservation = SelectById(reservations, "Id rezervacije");

    if (reservation == null)
    {
        ShowCancelled();
        return;
    }

    PrintReservationDetails(reservation);
    WaitForKey();
}

void SearchReservationsBySurname()
{
    Console.Clear();
    string surname = ReadName("Prezime gosta: ");

    List<Reservation> found = reservations
        .Where(reservation => reservation.Guest.Surname.Contains(surname, StringComparison.CurrentCultureIgnoreCase))
        .ToList();

    if (found.Count == 0)
    {
        ShowMessage("Nema rezervacija za to prezime.");
        return;
    }

    foreach (var reservation in found)
        PrintReservationDetails(reservation);

    WaitForKey();
}

void EditReservation()
{
    Console.Clear();
    List<Reservation> editable = reservations.Where(r => r.Status == StateOfReservation.Confirmed).ToList();

    if (editable.Count == 0)
    {
        ShowMessage("Nema potvrđenih rezervacija za uređivanje.");
        return;
    }

    PrintReservations(editable, showGuest: true);
    Reservation? reservation = SelectById(editable, "\nId rezervacije");
    if (reservation == null)
    {
        ShowCancelled();
        return;
    }

    Console.WriteLine($"\nTrenutno: {FormatReservation(reservation, showGuest: true)}\n");
    var (arrival, leaving) = ReadStayDates();

    if (!IsRoomFree(reservation.Room, arrival, leaving, reservation))
    {
        ShowMessage($"Soba {reservation.Room.Number} nije slobodna u tom razdoblju.");
        return;
    }

    if (!ConfirmOrCancel($"Promijeniti datume na {FormatDate(arrival)} -> {FormatDate(leaving)}?"))
        return;

    reservation.ChangeDate(arrival, leaving);
    ShowMessage($"Rezervacija ažurirana:\n{FormatReservation(reservation, showGuest: true)}");
}

void DeleteReservation()
{
    Console.Clear();

    if (reservations.Count == 0)
    {
        ShowMessage("Nema rezervacija.");
        return;
    }

    PrintReservations(reservations, showGuest: true);
    Reservation? reservation = SelectById(reservations, "\nId rezervacije");
    if (reservation == null)
    {
        ShowCancelled();
        return;
    }

    if (reservation.Status == StateOfReservation.Completed)
    {
        ShowMessage("Završena rezervacija se ne može obrisati.");
        return;
    }

    if (!reservation.IsMoreThan48hBeforeArrival())
    {
        ShowMessage($"Brisanje je dopušteno samo ako je dolazak za više od {Reservation.MinHoursBeforeArrival}h.");
        return;
    }

    if (!ConfirmOrCancel("Obrisati rezervaciju?"))
        return;

    reservations.Remove(reservation);
    ShowMessage("Rezervacija obrisana.");
}

List<Reservation> SortReservations(List<Reservation> items)
{
    Console.WriteLine("Sortiranje:\n1 - Bez sortiranja\n2 - Datum dolaska uzlazno\n3 - Datum dolaska silazno\n4 - Broj noći uzlazno\n5 - Broj noći silazno\n6 - Ukupna cijena uzlazno\n7 - Ukupna cijena silazno\n8 - Prezime gosta abecedno");
    var surnameComparer = StringComparer.Create(croatianCulture, true);

    switch (ReadInt("Odabir: ", 1, 8))
    {
        case 2:
            return items.OrderBy(r => r.DateOfArrival).ToList();
        case 3:
            return items.OrderByDescending(r => r.DateOfArrival).ToList();
        case 4:
            return items.OrderBy(r => r.NightsOfStay).ToList();
        case 5:
            return items.OrderByDescending(r => r.NightsOfStay).ToList();
        case 6:
            return items.OrderBy(r => r.FinalPrice).ToList();
        case 7:
            return items.OrderByDescending(r => r.FinalPrice).ToList();
        case 8:
            return items.OrderBy(r => r.Guest.Surname, surnameComparer).ThenBy(r => r.Guest.Name, surnameComparer).ToList();
        default:
            return items.ToList();
    }
}

(DateTime Arrival, DateTime Leaving) ReadStayDates()
{
    DateTime arrival = ReadDate("Datum dolaska", DateTime.Today, DateTime.Today.AddDays(MaxDaysAhead));
    DateTime leaving = ReadDate("Datum odlaska", arrival.AddDays(1), arrival.AddDays(MaxNights));
    return (arrival, leaving);
}

List<Reservation> GetReservationsOf(Guest guest) =>
    reservations.Where(reservation => reservation.Guest == guest).ToList();

void CompletePastReservations()
{
    var finished = reservations
        .Where(r => r.Status == StateOfReservation.Confirmed && r.DateOfLeaving < DateTime.Today)
        .ToList();

    foreach (var reservation in finished)
        reservation.Complete();
}



void ShowRoomsMenu()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Prikaz svih soba\n2 - Dodavanje nove sobe\n3 - Pretraživanje soba\n4 - Brisanje sobe\n5 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                ShowAllRooms();
                break;
            case "2":
                AddRoom();
                break;
            case "3":
                ShowRoomSearchMenu();
                break;
            case "4":
                DeleteRoom();
                break;
            case "5":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void ShowAllRooms()
{
    Console.Clear();

    if (rooms.Count == 0)
    {
        ShowMessage("Nema soba.");
        return;
    }

    List<Room> sorted = SortRooms(rooms);
    Console.Clear();
    PrintRooms(sorted);
    WaitForKey();
}

void AddRoom()
{
    Console.Clear();
    Console.WriteLine("--- Dodavanje nove sobe ---\n");

    int number = ReadUniqueRoomNumber();
    int floor = ReadInt("Kat: ", 0, MaxFloor);
    RoomCategory category = ReadRoomCategory();
    int capacity = ReadInt("Kapacitet (broj osoba): ", 1, MaxCapacity);
    decimal pricePerNight = ReadDecimal("Cijena noćenja (€): ", 1, MaxPricePerNight);

    if (!ConfirmOrCancel($"Dodati sobu {number}?"))
        return;

    rooms.Add(new Room(number, floor, category, capacity, pricePerNight));
    ShowMessage("Soba uspješno dodana.");
}

void ShowRoomSearchMenu()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Po broju sobe\n2 - Po kategoriji\n3 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                SearchRoomByNumber();
                break;
            case "2":
                SearchRoomsByCategory();
                break;
            case "3":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void SearchRoomByNumber()
{
    Console.Clear();
    int number = ReadInt("Broj sobe: ", 1, MaxRoomNumber);
    Room? room = FindRoomByNumber(number);

    if (room == null)
    {
        ShowMessage("Soba s tim brojem ne postoji.");
        return;
    }

    PrintRoomDetails(room);
    WaitForKey();
}

void SearchRoomsByCategory()
{
    Console.Clear();
    RoomCategory category = ReadRoomCategory();
    List<Room> found = rooms.Where(room => room.Category == category).ToList();

    if (found.Count == 0)
    {
        ShowMessage("Nema soba u toj kategoriji.");
        return;
    }

    foreach (var room in found)
        PrintRoomDetails(room);

    WaitForKey();
}

void DeleteRoom()
{
    Console.Clear();

    if (rooms.Count == 0)
    {
        ShowMessage("Nema soba.");
        return;
    }

    PrintRooms(rooms);
    Room? room = SelectRoomForDeletion();
    if (room == null)
    {
        ShowCancelled();
        return;
    }

    if (HasActiveReservations(room))
    {
        ShowMessage($"Soba {room.Number} ima potvrđenih rezervacija i ne može se obrisati.");
        return;
    }

    if (!ConfirmOrCancel($"Obrisati sobu {room.Number}?"))
        return;

    rooms.Remove(room);
    foreach (var guest in guests)
        guest.RemoveFavourite(room);

    ShowMessage("Soba obrisana.");
}

Room? SelectRoomForDeletion()
{
    Console.WriteLine("\n1 - Po id-u\n2 - Po broju sobe");

    switch (ReadInt("Odabir (0 za odustajanje): ", 0, 2))
    {
        case 1:
            return SelectById(rooms, "Id sobe");
        case 2:
            return SelectRoomByNumber(rooms);
        default:
            return null;
    }
}

List<Room> SortRooms(List<Room> items)
{
    Console.WriteLine("Sortiranje:\n1 - Vrijeme dodavanja\n2 - Cijena noćenja uzlazno\n3 - Cijena noćenja silazno\n4 - Broj rezervacija uzlazno\n5 - Broj rezervacija silazno");

    switch (ReadInt("Odabir: ", 1, 5))
    {
        case 2:
            return items.OrderBy(room => room.PricePerNight).ToList();
        case 3:
            return items.OrderByDescending(room => room.PricePerNight).ToList();
        case 4:
            return items.OrderBy(room => CountReservations(room)).ToList();
        case 5:
            return items.OrderByDescending(room => CountReservations(room)).ToList();
        default:
            return items.OrderBy(room => room.DateOfCreation).ToList();
    }
}

int ReadUniqueRoomNumber()
{
    int number = ReadInt("Broj sobe: ", 1, MaxRoomNumber);
    while (FindRoomByNumber(number) != null)
    {
        Console.Write("Soba s tim brojem već postoji. ");
        number = ReadInt("Unesi drugi broj: ", 1, MaxRoomNumber);
    }
    return number;
}

RoomCategory ReadRoomCategory()
{
    RoomCategory[] categories = Enum.GetValues<RoomCategory>();

    Console.WriteLine("Kategorija:");
    for (int i = 0; i < categories.Length; i++)
        Console.WriteLine($"{i + 1} - {categories[i]}");

    return categories[ReadInt("Odabir: ", 1, categories.Length) - 1];
}

Room? FindRoomByNumber(int number) => rooms.FirstOrDefault(room => room.Number == number);

int CountReservations(Room room) =>
    reservations.Count(r => r.Room == room && r.Status != StateOfReservation.Cancelled);

bool HasActiveReservations(Room room) =>
    reservations.Any(r => r.Room == room && r.Status == StateOfReservation.Confirmed);

bool IsRoomFree(Room room, DateTime arrival, DateTime leaving, Reservation? ignored) =>
    !reservations.Any(r => r.Room == room && r != ignored && r.Overlaps(arrival, leaving));

List<Room> GetFreeRooms(DateTime arrival, DateTime leaving, Reservation? ignored) =>
    rooms.Where(room => IsRoomFree(room, arrival, leaving, ignored)).ToList();


void ShowStaffMenu()
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("1 - Prikaz svih smjena\n2 - Kreiranje nove smjene\n3 - Dodavanje zaposlenika\n4 - Povratak na prethodni izbornik");

        switch (ReadLineOrEmpty())
        {
            case "1":
                ShowAllShifts();
                break;
            case "2":
                CreateShift();
                break;
            case "3":
                AddEmployee();
                break;
            case "4":
                return;
            default:
                ShowInvalidChoice();
                break;
        }
    }
}

void ShowAllShifts()
{
    Console.Clear();

    if (shifts.Count == 0)
    {
        ShowMessage("Nema smjena.");
        return;
    }

    foreach (var shift in shifts)
        Console.WriteLine($"{shift.Describe()}\n");

    WaitForKey();
}

void CreateShift()
{
    Console.Clear();
    Console.WriteLine("--- Kreiranje nove smjene ---\n");

    List<Receptionist> receptionists = GetAvailableEmployees<Receptionist>();
    List<Maid> maids = GetAvailableEmployees<Maid>();
    List<Cook> cooks = GetAvailableEmployees<Cook>();

    if (receptionists.Count < 1 || maids.Count < 2 || cooks.Count < 1)
    {
        ShowMessage("Nema dovoljno slobodnih zaposlenika (potrebno: 1 recepcionar, 2 sobarice/sobara, 1 kuhar).");
        return;
    }

    string name = ReadText("Naziv smjene: ");
    DateTime date = ReadDate("Datum smjene", DateTime.Today, DateTime.Today.AddDays(MaxDaysAhead));

    Console.WriteLine("\nDostupni recepcionari:");
    Receptionist? receptionist = SelectFromList(receptionists, item => item.Describe(), "Odaberi recepcionara");
    if (receptionist == null)
    {
        ShowCancelled();
        return;
    }

    Console.WriteLine("\nDostupne sobarice/sobari:");
    Maid? firstMaid = SelectFromList(maids, item => item.Describe(), "Odaberi prvu sobaricu/sobara");
    if (firstMaid == null)
    {
        ShowCancelled();
        return;
    }

    maids.Remove(firstMaid);
    Console.WriteLine("\nPreostale sobarice/sobari:");
    Maid? secondMaid = SelectFromList(maids, item => item.Describe(), "Odaberi drugu sobaricu/sobara");
    if (secondMaid == null)
    {
        ShowCancelled();
        return;
    }

    Console.WriteLine("\nDostupni kuhari:");
    Cook? cook = SelectFromList(cooks, item => item.Describe(), "Odaberi kuhara");
    if (cook == null)
    {
        ShowCancelled();
        return;
    }

    var shift = new Shift(name, date, receptionist, firstMaid, secondMaid, cook);
    Console.WriteLine($"\n{shift.Describe()}");

    if (!ConfirmOrCancel("Kreirati smjenu?"))
        return;

    shifts.Add(shift);
    ShowMessage("Smjena uspješno kreirana.");
}

void AddEmployee()
{
    Console.Clear();
    Console.WriteLine("--- Dodavanje zaposlenika ---\n");

    string name = ReadName("Ime: ");
    string surname = ReadName("Prezime: ");
    int birthYear = ReadInt("Godina rođenja: ", Person.MinBirthYear, DateTime.Now.Year - MinEmployeeAge);
    Gender gender = ReadGender();
    Employee employee = ReadPositionAndCreate(name, surname, birthYear, gender);

    Console.WriteLine($"\n{employee.Describe()}");

    if (!ConfirmOrCancel("Dodati zaposlenika?"))
        return;

    employees.Add(employee);
    ShowMessage("Zaposlenik uspješno dodan.");
}

Gender ReadGender()
{
    Console.WriteLine("Spol:\n1 - Muško\n2 - Žensko");
    return ReadInt("Odabir: ", 1, 2) == 1 ? Gender.Male : Gender.Female;
}

Employee ReadPositionAndCreate(string name, string surname, int birthYear, Gender gender)
{
    Console.WriteLine("Pozicija:\n1 - Recepcionar\n2 - Sobarica/Sobar\n3 - Kuhar");

    switch (ReadInt("Odabir: ", 1, 3))
    {
        case 1:
            return new Receptionist(name, surname, birthYear, gender);
        case 2:
            return new Maid(name, surname, birthYear, gender);
        default:
            return new Cook(name, surname, birthYear, gender);
    }
}

List<T> GetAvailableEmployees<T>() where T : Employee =>
    employees.OfType<T>().Where(employee => !shifts.Any(shift => shift.Contains(employee))).ToList();


void PrintRooms(IEnumerable<Room> items)
{
    foreach (var room in items)
        Console.WriteLine(FormatRoom(room));
}

void PrintReservations(IEnumerable<Reservation> items, bool showGuest)
{
    foreach (var reservation in items)
        Console.WriteLine(FormatReservation(reservation, showGuest));
}

void PrintRoomDetails(Room room)
{
    Console.WriteLine($"\nId: {room.Id}");
    Console.WriteLine($"Soba: {room.Number}");
    Console.WriteLine($"Kat: {room.Floor}");
    Console.WriteLine($"Kategorija: {room.Category}");
    Console.WriteLine($"Kapacitet: {room.Capacity} {PersonsWord(room.Capacity)}");
    Console.WriteLine($"Cijena noćenja: {FormatMoney(room.PricePerNight)}");
    Console.WriteLine($"Broj rezervacija: {CountReservations(room)}");
    Console.WriteLine($"Kreirano: {FormatDateTime(room.DateOfCreation)} | Zadnja promjena: {FormatDateTime(room.DateOfLastChange)}");
}

void PrintReservationDetails(Reservation reservation)
{
    Console.WriteLine($"\nId: {reservation.Id}");
    Console.WriteLine($"Gost: {reservation.Guest.FullName} ({reservation.Guest.Email})");
    Console.WriteLine($"Soba: {reservation.Room.Number} ({reservation.Room.Category})");
    Console.WriteLine($"Dolazak: {FormatDate(reservation.DateOfArrival)} | Odlazak: {FormatDate(reservation.DateOfLeaving)}");
    Console.WriteLine($"Broj noći: {reservation.NightsOfStay}");
    Console.WriteLine($"Ukupna cijena: {FormatMoney(reservation.FinalPrice)}");
    Console.WriteLine($"Status: {reservation.StatusName}");
    Console.WriteLine($"Kreirano: {FormatDateTime(reservation.DateOfCreation)} | Zadnja promjena: {FormatDateTime(reservation.DateOfLastChange)}");
}

string FormatRoom(Room room) =>
    $"[{ShortId(room)}] Soba {room.Number} | {room.Floor}. kat | {room.Category} | {room.Capacity} {PersonsWord(room.Capacity)} | {FormatMoney(room.PricePerNight)}/noć | broj rezervacija: {CountReservations(room)}";

string FormatReservation(Reservation reservation, bool showGuest)
{
    string guestPart = showGuest ? $"{reservation.Guest.FullName} | " : "";

    return $"[{ShortId(reservation)}] {guestPart}Soba {reservation.Room.Number} ({reservation.Room.Category}) | "
        + $"{FormatDate(reservation.DateOfArrival)} -> {FormatDate(reservation.DateOfLeaving)} | "
        + $"{reservation.NightsOfStay} {NightsWord(reservation.NightsOfStay)} | {FormatMoney(reservation.FinalPrice)} | {reservation.StatusName}";
}

string ShortId(Entity entity) => entity.Id.ToString()[..8];

string FormatDate(DateTime date) => date.ToString(DateDisplayFormat);

string FormatDateTime(DateTime date) => date.ToString($"{DateDisplayFormat} HH:mm");

string FormatMoney(decimal amount) => $"{amount.ToString("N2", croatianCulture)} €";

string PersonsWord(int count)
{
    int lastDigit = count % 10;
    int lastTwoDigits = count % 100;
    bool isFew = lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 12 || lastTwoDigits > 14);
    return isFew ? "osobe" : "osoba";
}

string NightsWord(int count) => count % 10 == 1 && count % 100 != 11 ? "noć" : "noći";



T? SelectFromList<T>(List<T> items, Func<T, string> describe, string prompt) where T : class
{
    for (int i = 0; i < items.Count; i++)
        Console.WriteLine($"{i + 1} - {describe(items[i])}");

    int choice = ReadInt($"{prompt} (0 za odustajanje): ", 0, items.Count);
    return choice == 0 ? null : items[choice - 1];
}

T? SelectById<T>(List<T> items, string prompt) where T : Entity
{
    Console.Write($"{prompt} (0 za odustajanje): ");
    while (true)
    {
        string input = ReadLineOrEmpty();
        if (input == "0")
            return null;

        List<T> matches = items
            .Where(item => item.Id.ToString().StartsWith(input, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (input.Length >= MinIdLength && matches.Count == 1)
            return matches[0];

        Console.Write("Neispravan id, unesi ponovo: ");
    }
}

Room? SelectRoomByNumber(List<Room> options)
{
    Console.Write("\nBroj sobe (0 za odustajanje): ");
    while (true)
    {
        bool isNumber = int.TryParse(ReadLineOrEmpty(), out int number);
        if (isNumber && number == 0)
            return null;

        Room? room = isNumber ? options.FirstOrDefault(option => option.Number == number) : null;
        if (room != null)
            return room;

        Console.Write("Soba nije na popisu, unesi ponovo: ");
    }
}

Guest? FindGuestByEmail(string email)
{
    string normalized = Guest.NormalizeEmail(email);
    return guests.FirstOrDefault(guest => guest.Email == normalized);
}

bool IsEmailTaken(string email) => FindGuestByEmail(email) != null;


string ReadLineOrEmpty() => Console.ReadLine()?.Trim() ?? "";

string ReadText(string prompt)
{
    Console.Write(prompt);
    string input = ReadLineOrEmpty();
    while (input == "")
    {
        Console.Write("Unos ne smije biti prazan, unesi ponovo: ");
        input = ReadLineOrEmpty();
    }
    return input;
}

string ReadName(string prompt)
{
    string name = ReadText(prompt);
    while (!Person.IsValidName(name))
    {
        Console.Write("Smije sadržavati samo slova, razmak i crticu. ");
        name = ReadText("Unesi ponovo: ");
    }
    return name;
}

string ReadUniqueEmail()
{
    string email = ReadText("Email: ");
    while (true)
    {
        if (!Guest.IsValidEmail(email))
            Console.Write("Neispravan format emaila (npr. ime@mail.com). ");
        else if (IsEmailTaken(email))
            Console.Write("Taj email je već registriran. ");
        else
            return email;

        email = ReadText("Unesi ponovo: ");
    }
}

string ReadPassword()
{
    string password = ReadText($"Lozinka (min. {Guest.MinPasswordLength} znakova): ");
    while (password.Length < Guest.MinPasswordLength)
    {
        Console.Write($"Lozinka mora imati barem {Guest.MinPasswordLength} znakova. ");
        password = ReadText("Unesi ponovo: ");
    }
    return password;
}

int ReadInt(string prompt, int min, int max)
{
    Console.Write(prompt);
    while (true)
    {
        if (int.TryParse(ReadLineOrEmpty(), out int value) && value >= min && value <= max)
            return value;

        Console.Write($"Unesi broj između {min} i {max}: ");
    }
}

decimal ReadDecimal(string prompt, decimal min, decimal max)
{
    Console.Write(prompt);
    while (true)
    {
        string input = ReadLineOrEmpty().Replace('.', ',');
        bool isParsed = decimal.TryParse(input, NumberStyles.AllowDecimalPoint, croatianCulture, out decimal value);

        if (isParsed && value >= min && value <= max)
            return value;

        Console.Write($"Unesi iznos između {min} i {max}: ");
    }
}

DateTime ReadDate(string prompt, DateTime earliest, DateTime latest)
{
    Console.Write($"{prompt} (D.M.YYYY): ");
    while (true)
    {
        bool isParsed = DateTime.TryParseExact(ReadLineOrEmpty(), DateInputFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date);

        if (!isParsed)
            Console.Write("Neispravan format datuma, unesi ponovo (D.M.YYYY): ");
        else if (date < earliest.Date || date > latest.Date)
            Console.Write($"Datum mora biti između {earliest.ToString(DateInputFormat)} i {latest.ToString(DateInputFormat)}, unesi ponovo: ");
        else
            return date;
    }
}

bool Confirm(string question)
{
    Console.Write($"{question} (y/n): ");
    while (true)
    {
        string answer = ReadLineOrEmpty().ToLower();
        if (answer == "y")
            return true;
        if (answer == "n")
            return false;

        Console.Write("Upiši y ili n: ");
    }
}

bool ConfirmOrCancel(string question)
{
    if (Confirm(question))
        return true;

    ShowCancelled();
    return false;
}


void WaitForKey()
{
    Console.WriteLine("\nPritisnite bilo koju tipku za nastavak...");
    Console.ReadKey(true);
}

void ShowMessage(string message)
{
    Console.WriteLine($"\n{message}");
    WaitForKey();
}

void ShowCancelled() => ShowMessage("Akcija prekinuta.");

void ShowInvalidChoice() => ShowMessage("Neispravan unos.");



void SeedData()
{
    var ana = new Guest("Ana", "Anić", 1990, "ana@mail.com", "ana123");
    var ivo = new Guest("Ivo", "Ivić", 1985, "ivo@mail.com", "ivo123");
    var mara = new Guest("Mara", "Marić", 2000, "mara@mail.com", "mara123");
    guests.AddRange(new[] { ana, ivo, mara });

    var room101 = new Room(101, 1, RoomCategory.Standard, 2, 80m);
    var room102 = new Room(102, 1, RoomCategory.Standard, 1, 60m);
    var room204 = new Room(204, 2, RoomCategory.Deluxe, 2, 120m);
    var room205 = new Room(205, 2, RoomCategory.Deluxe, 3, 150m);
    var room301 = new Room(301, 3, RoomCategory.Suite, 4, 250m);
    rooms.AddRange(new[] { room101, room102, room204, room205, room301 });

    DateTime today = DateTime.Today;
    reservations.Add(new Reservation(ana, room204, today.AddDays(10), today.AddDays(13)));
    reservations.Add(new Reservation(ana, room101, today.AddDays(-7), today.AddDays(-4)));
    reservations.Add(new Reservation(ivo, room301, today.AddDays(1), today.AddDays(3)));
    reservations.Add(new Reservation(mara, room205, today.AddDays(20), today.AddDays(25)));

    var cancelledReservation = new Reservation(ivo, room102, today.AddDays(5), today.AddDays(7));
    cancelledReservation.Cancel();
    reservations.Add(cancelledReservation);

    ana.AddFavourite(room301);

    var marko = new Receptionist("Marko", "Marić", 1990, Gender.Male);
    var iva = new Maid("Iva", "Ivić", 1995, Gender.Female);
    var petra = new Maid("Petra", "Perić", 1988, Gender.Female);
    var luka = new Cook("Luka", "Lukić", 1985, Gender.Male);
    employees.AddRange(new Employee[] { marko, iva, petra, luka });

    employees.Add(new Receptionist("Ivan", "Horvat", 1992, Gender.Male));
    employees.Add(new Maid("Ema", "Babić", 1998, Gender.Female));
    employees.Add(new Maid("Josip", "Novak", 1993, Gender.Male));
    employees.Add(new Cook("Nina", "Kovač", 1987, Gender.Female));

    shifts.Add(new Shift("Jutarnja", today, marko, iva, petra, luka));
}
