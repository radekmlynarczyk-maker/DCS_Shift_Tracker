# DCS Shift Tracker

Aplikacja internetowa (mobile-first) dla operatorów systemu DCS Honeywell Experion PKS.
Pozwala zapisywać zmiany nastaw i parametrów w trakcie zmiany roboczej (tag, parametr,
wartość przed i po, oznaczenie „do przywrócenia”), prowadzić na bieżąco listę takich zmian
i przygotować zestawienie do zdania zmiany. Operator nie musi pamiętać, co zmienił.

Projekt na przedmiot **Programowanie aplikacji internetowych**
(Społeczna Wyższa Szkoła im. Pawła Włodkowica w Płocku).

> Aplikacja nie przechowuje krytycznych danych procesowych — tylko ogólne oznaczenia
> tagów i wartości.

## Technologie

- ASP.NET Core MVC (.NET 8), Razor
- Entity Framework Core 8 (Code First) + SQL Server LocalDB
- ASP.NET Core Identity (role: Admin, Operator, Technolog), blokada konta po 5 błędnych logowaniach
- Chart.js (lokalna kopia) - wykresy trendów
- Bootstrap 5 i Bootstrap Icons (lokalne kopie), interfejs mobile-first
- PWA: manifest i service worker (w pamięci podręcznej tylko pliki statyczne)

## Funkcje

- lista zmian bieżącej zmiany roboczej oraz wpisów „z poprzedniej zmiany” (nieprzywrócone)
- dodawanie, edycja, przywracanie wartości (z potwierdzeniem) i usuwanie wpisów
- tag punktu pomiarowego tylko z liter i cyfr (np. FIC102); MODE wybierany z listy
  (AUTO, MAN, PROGRAM, REMOTE, IDLE); SP, OP, PV, HI_LIM, LO_LIM tylko jako liczby
- kontynuacja wpisu: kolejna zmiana tego samego parametru jednym kliknięciem; przywrócenie
  zawsze wraca do wartości sprzed pierwszej zmiany w łańcuchu
- dwa tryby widoku: każdy wpis osobno albo rozwijane grupy zmian jednego parametru
- szybki wybór jednostki (%, °C, m³, m³/h, t/h, nm³, kPa) i klawiatura numeryczna na telefonie
- zdanie zmiany (zestawienie do przekazania następnej zmianie) wysyłane do zatwierdzenia;
  administrator zatwierdza raport albo odsyła go do poprawy z komentarzem, a po zatwierdzeniu
  wpisy tej zmiany są zablokowane do edycji
- archiwum raportów (kopia z chwili wysłania) z filtrami - podgląd pracy innych zmian
- zmiany robocze 12-godzinne: dzienna 06:00–18:00, nocna 18:00–06:00
- panel administratora: historia wszystkich wpisów z filtrami (tag, parametr, operator, status,
  okres, zmiana, obszar, brygada) i stronicowaniem, użytkownicy, obszary procesowe
- brygady A–D: przypisanie przy zakładaniu konta i na liście użytkowników, filtr w historii i archiwum
- konta: hasło tymczasowe losowane przy zakładaniu konta (pokazywane administratorowi jeden raz),
  obowiązkowa zmiana przy pierwszym logowaniu, „Zmień hasło” dla każdego, reset hasła przez administratora
- technolog: historia wszystkich wpisów oraz trend graficzny punktu pomiarowego (wybór okresu,
  koloru linii i widełek - dolnej i górnej granicy; punkty poza widełkami wyróżnione)

## Uruchomienie (Visual Studio 2022)

1. Sklonuj repozytorium i otwórz `DcsShiftTracker.sln`.
2. Uruchom projekt (F5). Przy starcie aplikacja stosuje migracje z folderu `Migrations`
   i tworzy bazę `DcsShiftTrackerDb` w `(localdb)\mssqllocaldb`, a seeder dodaje
   dane początkowe (role, konta testowe, obszary). Bazę można też utworzyć ręcznie
   w Konsoli menedżera pakietów poleceniem `Update-Database`.

Konta testowe (tylko do prac nad aplikacją): `admin / Admin123!`,
`operator1 / Operator123!`, `operator2 / Operator123!`, `technolog1 / Technolog123!`.

## Struktura

```
DcsShiftTracker/   projekt ASP.NET Core MVC (Models, Data, Controllers, Views, wwwroot)
docs/              dokumentacja projektu i diagram ERD
offline/           samodzielna wersja offline w jednym pliku HTML (IndexedDB)
```

## Zabezpieczenia

Globalna ochrona antiforgery, modele formularzy chroniące przed over-postingiem,
kontrola dostępu do cudzych wpisów, ochrona przed open redirect, kodowanie wyjścia
w Razorze, parametryzowane zapytania EF Core.
