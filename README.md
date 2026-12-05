# DCS Shift Tracker

Aplikacja internetowa (mobile-first) dla operatorów systemu DCS Honeywell Experion PKS.
Pozwala zapisywać zmiany nastaw i parametrów w trakcie zmiany roboczej (tag, parametr,
wartość przed i po, oznaczenie „do przywrócenia”), prowadzić na bieżąco listę takich zmian
oraz przygotować zestawienie do zdania zmiany.

Projekt na przedmiot **Programowanie aplikacji internetowych**
(Społeczna Wyższa Szkoła im. Pawła Włodkowica w Płocku).

> Aplikacja nie przechowuje żadnych krytycznych danych procesowych — tylko ogólne
> oznaczenia tagów i wartości.

## Plan technologiczny

- ASP.NET Core MVC (.NET 8), Razor
- Entity Framework Core 8 (Code First) + SQL Server LocalDB
- ASP.NET Core Identity (role: Admin, Operator)
- Bootstrap 5, interfejs mobile-first, PWA (manifest + service worker)

## Stan prac

Repozytorium jest rozwijane etapami — historia commitów pokazuje kolejne kroki
(modele, baza danych, uwierzytelnianie, widoki, panel administratora, dokumentacja).

## Zmiany

Zmiany zmianowe: dzienna 06:00–18:00, nocna 18:00–06:00.
