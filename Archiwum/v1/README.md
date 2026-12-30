# Wyrwa (nazwa robocza)

Szybka strzelanka 2,5D z widokiem z boku i mapą, którą da się rozwalić. Unity 6000.7.1f1, grafika z Blendera 5.3.

## Granie na Windows
Uruchom `Build/Windows/Wyrwa.exe`.

| Akcja | Klawiatura i mysz | Pad | Dotyk |
|---|---|---|---|
| Bieg | A, D | lewa gałka | lewy drążek |
| Skok, podwójny skok, odbicie od ściany | spacja | A | przycisk strzałek |
| Celowanie i strzał | mysz, lewy przycisk | prawa gałka, RT | prawy drążek |
| Wiertło | Shift albo prawy przycisk | X | ikona wiertła |
| Piana | E | B | ikona piany |
| Szybsze spadanie | S | gałka w dół | drążek w dół |

Dotyk można włączyć na komputerze w menu ("Sterowanie").

**Wifi na jednym komputerze:** uruchom grę dwa razy, w pierwszym oknie "Utwórz pokój na wifi", w drugim "Dołącz do pokoju".
**Na dwóch komputerach:** ta sama sieć i pozwolenie w zaporze Windows (sieć prywatna) przy pierwszym uruchomieniu.

## Zmienianie gry
- Liczby (prędkość, obrażenia, czas odnowienia, rzadkości): `Assets/Wyrwa/Core/Basics.cs`
- Mapa: `Assets/Wyrwa/Core/MapData.cs`
- Zasady meczu i skrzynki: `Assets/Wyrwa/Core/World.cs` (tryby to klasy `GameMode`; miejsca na flagi są już w mapie)
- Boty: `Core/Bot.cs`, sieć: `Net/`, obraz i menu: `Game/`
- Modele i tekstury: skrypty i pliki `.blend` w `Art/Blender`

W edytorze: menu **Wyrwa > Zbuduj wersję Windows**.

## Testy
- `Tools/CoreTests`: teren, ruch, mecze botów i sieć, bez Unity
- `Tools/selftest.sh <folder>`: zbudowana gra sama przechodzi ekrany, mecz i lobby, zapisuje obrazki
