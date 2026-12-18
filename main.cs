
using System;
using System.Collections.Generic;
using System.Linq;

class HistoriaOperacji
{
    private List<string> operacje = new List<string>();

    public void Dodaj(string opis)
    {
        operacje.Add($"{DateTime.Now:dd.MM.yyyy HH:mm:ss} - {opis}");
    }

    public void PokazHistorie()
    {
        if (operacje.Count == 0)
        {
            Console.WriteLine("Brak operacji.");
            return;
        }

        foreach (string operacja in operacje)
            Console.WriteLine(operacja);
    }
}

class KontoBankowe
{
    private string numerKonta;
    private decimal saldo;

    public HistoriaOperacji Historia { get; } = new HistoriaOperacji();

    public KontoBankowe(string numerKonta, decimal saldoPoczatkowe)
    {
        if (saldoPoczatkowe < 0)
            throw new ArgumentException("Saldo nie może być ujemne.");

        this.numerKonta = numerKonta;
        saldo = saldoPoczatkowe;

        Historia.Dodaj($"Utworzono konto. Saldo początkowe: {saldo:C}");
    }

    public string PobierzNumerKonta()
    {
        return numerKonta;
    }

    public decimal PobierzSaldo()
    {
        return saldo;
    }

    public virtual string PokazTyp()
    {
        return "Konto bankowe";
    }

    public virtual void PokazDane()
    {
        Console.WriteLine($"Typ: {PokazTyp()}");
        Console.WriteLine($"Numer konta: {PobierzNumerKonta()}");
        Console.WriteLine($"Saldo: {PobierzSaldo():C}");
    }

    public bool Wplac(decimal kwota)
    {
        if (kwota <= 0)
        {
            Console.WriteLine("Nieprawidłowa kwota wpłaty.");
            return false;
        }

        saldo += kwota;
        Historia.Dodaj($"Wpłata: +{kwota:C}");

        return true;
    }

    public bool Wyplac(decimal kwota)
    {
        if (kwota <= 0)
        {
            Console.WriteLine("Nieprawidłowa kwota wypłaty.");
            return false;
        }

        if (kwota > saldo)
        {
            Console.WriteLine("Brak wystarczających środków.");
            return false;
        }

        saldo -= kwota;
        Historia.Dodaj($"Wypłata: -{kwota:C}");

        return true;
    }

    public bool Przelew(KontoBankowe odbiorca, decimal kwota)
    {
        if (odbiorca == null)
        {
            Console.WriteLine("Nie znaleziono odbiorcy.");
            return false;
        }

        if (ReferenceEquals(this, odbiorca))
        {
            Console.WriteLine("Nie można wykonać przelewu na własne konto.");
            return false;
        }

        if (kwota <= 0)
        {
            Console.WriteLine("Kwota przelewu musi być dodatnia.");
            return false;
        }

        if (kwota > saldo)
        {
            Console.WriteLine("Brak środków na przelew.");
            return false;
        }

        // Zmiana salda i zapis historii obu kont.
        saldo -= kwota;
        odbiorca.saldo += kwota;

        Historia.Dodaj(
            $"Przelew wychodzący do {odbiorca.numerKonta}: -{kwota:C}");

        odbiorca.Historia.Dodaj(
            $"Przelew przychodzący od {numerKonta}: +{kwota:C}");

        Console.WriteLine("Przelew wykonany pomyślnie.");
        return true;
    }

    protected void DodajSrodki(decimal kwota)
    {
        saldo += kwota;
    }

    protected void ZapiszOperacje(string opis)
    {
        Historia.Dodaj(opis);
    }
}

class KontoOszczednosciowe : KontoBankowe
{
    private decimal oprocentowanie;

    public decimal Oprocentowanie
    {
        get { return oprocentowanie; }
        set
        {
            if (value < 0)
                throw new ArgumentException(
                    "Oprocentowanie nie może być ujemne.");

            oprocentowanie = value;
        }
    }

    public KontoOszczednosciowe(
        string numer,
        decimal saldo,
        decimal oprocentowanie)
        : base(numer, saldo)
    {
        Oprocentowanie = oprocentowanie;
    }

    public void NaliczOdsetki()
    {
        decimal odsetki =
            PobierzSaldo() * Oprocentowanie / 100;

        if (odsetki <= 0)
        {
            Console.WriteLine("Brak odsetek do naliczenia.");
            return;
        }

        DodajSrodki(odsetki);

        ZapiszOperacje(
            $"Naliczono odsetki: +{odsetki:C}");

        Console.WriteLine($"Naliczono odsetki: {odsetki:C}");
    }

    public override string PokazTyp()
    {
        return "Konto oszczędnościowe";
    }

    public override void PokazDane()
    {
        base.PokazDane();
        Console.WriteLine($"Oprocentowanie: {Oprocentowanie}%");
    }
}

class KontoFirmowe : KontoBankowe
{
    public string NazwaFirmy { get; set; }
    public string NIP { get; set; }

    public KontoFirmowe(
        string numer,
        decimal saldo,
        string nazwaFirmy,
        string nip)
        : base(numer, saldo)
    {
        NazwaFirmy = nazwaFirmy;
        NIP = nip;
    }

    public void PokazDaneFirmy()
    {
        Console.WriteLine($"Nazwa firmy: {NazwaFirmy}");
        Console.WriteLine($"NIP: {NIP}");
    }

    public bool PobierzOplate(decimal kwota)
    {
        if (kwota <= 0)
        {
            Console.WriteLine("Opłata musi być dodatnia.");
            return false;
        }

        if (kwota > PobierzSaldo())
        {
            Console.WriteLine("Brak środków na pobranie opłaty.");
            return false;
        }

        bool wynik = Wyplac(kwota);

        if (wynik)
        {
            // Dodatkowy zapis identyfikujący rodzaj wypłaty.
            ZapiszOperacje($"Pobrano opłatę bankową: {kwota:C}");
            Console.WriteLine($"Pobrano opłatę: {kwota:C}");
        }

        return wynik;
    }

    public override string PokazTyp()
    {
        return "Konto firmowe";
    }

    public override void PokazDane()
    {
        base.PokazDane();
        PokazDaneFirmy();
    }
}

class Bank
{
    private List<KontoBankowe> konta =
        new List<KontoBankowe>();

    public void DodajKonto(KontoBankowe konto)
    {
        if (konto == null)
            throw new ArgumentNullException(nameof(konto));

        if (ZnajdzKonto(konto.PobierzNumerKonta()) != null)
            throw new ArgumentException("Numer konta już istnieje.");

        konta.Add(konto);
    }

    public KontoBankowe ZnajdzKonto(string numer)
    {
        return konta.FirstOrDefault(
            k => k.PobierzNumerKonta() == numer);
    }

    public decimal SumaSrodkow()
    {
        return konta.Sum(k => k.PobierzSaldo());
    }

    public KontoBankowe KontoZNajwyzszymSaldem()
    {
        return konta.OrderByDescending(
            k => k.PobierzSaldo()).FirstOrDefault();
    }

    public void PokazWszystkieKonta()
    {
        foreach (KontoBankowe konto in konta)
        {
            Console.WriteLine("----------------------");
            konto.PokazDane();
        }
    }

    public void PokazHistorie(string numer)
    {
        KontoBankowe konto = ZnajdzKonto(numer);

        if (konto == null)
        {
            Console.WriteLine("Nie znaleziono konta.");
            return;
        }

        konto.Historia.PokazHistorie();
    }
}

class Program
{
    static void Main()
    {
        // Tworzenie pięciu kont różnych typów.

        KontoBankowe konto1 =
            new KontoBankowe("1001", 1000);

        KontoBankowe konto2 =
            new KontoBankowe("1002", 2000);

        KontoBankowe konto3 =
            new KontoBankowe("1003", 1500);

        KontoOszczednosciowe konto4 =
            new KontoOszczednosciowe("1004", 5000, 5);

        KontoFirmowe konto5 =
            new KontoFirmowe(
                "1005", 10000, "ABC Sp. z o.o.", "1234567890");

        // Tablica KontoBankowe[].

        KontoBankowe[] konta =
        {
            konto1, konto2, konto3, konto4, konto5
        };

        // Wyświetlanie danych za pomocą foreach.

        Console.WriteLine("===== WSZYSTKIE KONTA =====");

        foreach (KontoBankowe konto in konta)
        {
            Console.WriteLine("----------------------");
            konto.PokazDane();
        }

        // Testowanie wpłat.

        Console.WriteLine("\n===== WPŁATY =====");

        konto1.Wplac(500);
        konto2.Wplac(300);
        konto3.Wplac(200);

        // Testowanie wypłat.

        Console.WriteLine("\n===== WYPŁATY =====");

        konto1.Wyplac(100);
        konto2.Wyplac(250);

        // Testowanie przelewów.

        Console.WriteLine("\n===== PRZELEWY =====");

        konto1.Przelew(konto2, 200);
        konto3.Przelew(konto4, 400);

        // Testowanie odsetek.

        Console.WriteLine("\n===== ODSETKI =====");

        konto4.NaliczOdsetki();

        // Testowanie opłaty firmowej.

        Console.WriteLine("\n===== OPŁATA =====");

        konto5.PobierzOplate(100);

        // Testowanie historii.

        Console.WriteLine("\n===== HISTORIA KONTA 1 =====");
        konto1.Historia.PokazHistorie();

        Console.WriteLine("\n===== HISTORIA KONTA 4 =====");
        konto4.Historia.PokazHistorie();

        // Zadanie na ocenę celującą.

        Bank bank = new Bank();

        foreach (KontoBankowe konto in konta)
        {
            bank.DodajKonto(konto);
        }

        Menu(bank);
    }

    static void Menu(Bank bank)
    {
        while (true)
        {
            Console.WriteLine("1. Wyświetl wszystkie konta");
            Console.WriteLine("2. Wyszukaj konto");
            Console.WriteLine("3. Wpłata");
            Console.WriteLine("4. Wypłata");
            Console.WriteLine("5. Przelew");
            Console.WriteLine("6. Nalicz odsetki");
            Console.WriteLine("7. Pobierz opłatę firmową");
            Console.WriteLine("8. Wyświetl historię konta");
            Console.WriteLine("9. Suma środków w banku");
            Console.WriteLine("10. Konto z najwyższym saldem");
            Console.WriteLine("0. Zakończ");
            Console.Write("Wybierz opcję: ");

            string wybor = Console.ReadLine();

            if (wybor == "0")
                break;

            if (wybor == "1")
            {
                bank.PokazWszystkieKonta();
            }
            else if (wybor == "2")
            {
                Console.Write("Numer konta: ");
                string numer = Console.ReadLine();

                KontoBankowe konto = bank.ZnajdzKonto(numer);

                if (konto != null)
                    konto.PokazDane();
                else
                    Console.WriteLine("Nie znaleziono konta.");
            }
            else if (wybor == "3")
            {
                KontoBankowe konto = PobierzKonto(bank);

                if (konto != null)
                {
                    decimal kwota = PobierzKwote("Kwota wpłaty: ");
                    konto.Wplac(kwota);
                }
            }
            else if (wybor == "4")
            {
                KontoBankowe konto = PobierzKonto(bank);

                if (konto != null)
                {
                    decimal kwota = PobierzKwote("Kwota wypłaty: ");
                    konto.Wyplac(kwota);
                }
            }
            else if (wybor == "5")
            {
                Console.WriteLine("KONTO NADAWCY");
                KontoBankowe nadawca = PobierzKonto(bank);

                Console.WriteLine("KONTO ODBIORCY");
                KontoBankowe odbiorca = PobierzKonto(bank);

                if (nadawca != null && odbiorca != null)
                {
                    decimal kwota = PobierzKwote("Kwota przelewu: ");
                    nadawca.Przelew(odbiorca, kwota);
                }
            }
            else if (wybor == "6")
            {
                KontoBankowe konto = PobierzKonto(bank);

                if (konto is KontoOszczednosciowe oszczednosciowe)
                    oszczednosciowe.NaliczOdsetki();
                else if (konto != null)
                    Console.WriteLine("To nie jest konto oszczędnościowe.");
            }
            else if (wybor == "7")
            {
                KontoBankowe konto = PobierzKonto(bank);

                if (konto is KontoFirmowe firmowe)
                {
                    decimal kwota = PobierzKwote("Kwota opłaty: ");
                    firmowe.PobierzOplate(kwota);
                }
                else if (konto != null)
                    Console.WriteLine("To nie jest konto firmowe.");
            }
            else if (wybor == "8")
            {
                Console.Write("Numer konta: ");
                string numer = Console.ReadLine();
                bank.PokazHistorie(numer);
            }
            else if (wybor == "9")
            {
                Console.WriteLine(
                    $"Suma środków: {bank.SumaSrodkow():C}");
            }
            else if (wybor == "10")
            {
                KontoBankowe najlepsze =
                    bank.KontoZNajwyzszymSaldem();

                if (najlepsze != null)
                    najlepsze.PokazDane();
            }
            else
            {
                Console.WriteLine("Nieprawidłowa opcja.");
            }
        }

        Console.WriteLine("Koniec programu.");
    }

    static KontoBankowe PobierzKonto(Bank bank)
    {
        Console.Write("Podaj numer konta: ");
        string numer = Console.ReadLine();

        KontoBankowe konto = bank.ZnajdzKonto(numer);

        if (konto == null)
            Console.WriteLine("Nie znaleziono konta.");

        return konto;
    }

    static decimal PobierzKwote(string komunikat)
    {
        decimal kwota;

        while (true)
        {
            Console.Write(komunikat);

            if (decimal.TryParse(Console.ReadLine(), out kwota))
                return kwota;

            Console.WriteLine("Podaj poprawną kwotę.");
        }
    }
}
