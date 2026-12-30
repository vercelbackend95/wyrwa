# Wyrwa (nazwa robocza)

Szybka strzelanka 2,5D z widokiem z boku i mapą, którą da się rozwalić. Unity 6000.7.1f1, grafika z Blendera 5.3.

## Granie na Windows
Uruchom `Build/Windows/Wyrwa.exe`.

| Akcja | Klawiatura i mysz | Pad | Dotyk |
|---|---|---|---|
| Bieg | A, D | lewa gałka | lewy drążek |
| Skok, podwójny skok, odbicie od ściany | spacja | A | przycisk strzałek |
| Celowanie i strzał | mysz, lewy przycisk | prawa gałka, RT albo RB | prawy drążek |
| Zianie ogniem | Shift albo prawy przycisk | X, LT | ikona ognia |
| Doom (trafiony wróg przez 5 s nie użyje umiejętności) | E | B, LB | ikona Doom |
| Uderzenie z góry | Q | Y | ikona uderzenia |
| Szybsze spadanie | S | gałka w dół | drążek w dół |

Dotyk można włączyć na komputerze w menu: przycisk z padem obok nazwy gracza ("Klawiatura" / "Dotyk").

**Dwie osoby na jednym komputerze:** podłącz dwa pady i wybierz "Graj na 2 pady". Każdy wciska A, żeby dołączyć, i jeszcze raz A, gdy jest gotowy. Można grać razem przeciw botom albo przeciwko sobie.
Obaj gracze mają jeden wspólny obraz, który sam się oddala i przybliża. Kto ucieknie za daleko (48 jednostek w bok albo 24 w pionie), ma 2 sekundy na powrót, potem wraca obok drugiego gracza. Menu (Start) to pauza. Liczby i zasada: `Core/Duo.cs`, pady: `Game/Couch.cs`, ekran: `Game/Ui.Duo.cs`.

**Boty:** poziom łatwy, średni albo trudny wybierasz po "Graj z botami" i "Utwórz pokój na wifi". Goście widzą wybrany poziom w pokoju.

**Kolory:** na każdym ekranie własna drużyna jest niebieska, a przeciwnicy czerwoni. Niebieska strzałka prowadzi do sojusznika, czerwona do przeciwnika, którego sojusznik właśnie widzi.

**Wifi na jednym komputerze:** uruchom grę dwa razy, w pierwszym oknie "Utwórz pokój na wifi", w drugim "Dołącz do pokoju".
**Na dwóch komputerach:** ta sama sieć i pozwolenie w zaporze Windows (sieć prywatna) przy pierwszym uruchomieniu.

## Zmienianie gry
- Liczby (prędkość, obrażenia, czas odnowienia, rzadkości): `Assets/Wyrwa/Core/Basics.cs`
- Mapa: `Assets/Wyrwa/Core/MapData.cs`
- Zasady meczu i skrzynki: `Assets/Wyrwa/Core/World.cs` (tryby to klasy `GameMode`; miejsca na flagi są już w mapie)
- Boty: `Core/Bot.cs`, poziomy trudności: `Core/BotLevels.cs`, wzrok botów i sojuszników: `Core/Sight.cs`, sieć: `Net/`, obraz i menu: `Game/`
- Modele i tekstury: skrypty i pliki `.blend` w `Art/Blender`
- Kierunek wyglądu: `ART_DIRECTION.md`
- Poprzednia wersja (jasna) do porównania: `Archiwum/v1`

W edytorze: menu **Wyrwa > Zbuduj wersję Windows**.

## Testy
- `Tools/coretests.sh`: ruch, umiejętności, wzrok, mecze botów, poziomy trudności, sieć i dołączanie do pokoju, bez Unity (kod w `Tools/CoreTests`)
- `Tools/look.sh <folder>`: buduje grę i robi zdjęcia mapy z ustalonych miejsc
- `Tools/selftest.sh <folder>`: zbudowana gra sama przechodzi ekrany, mecz i lobby, zapisuje obrazki
- `Wyrwa.exe -batchmode -duotest <folder>`: dwa udawane pady przechodzą dołączanie i mecz dla dwóch osób, sprawdza i robi zdjęcia
- `Wyrwa.exe -batchmode -arrowtest <folder> -plan local`: sprawdza strzałki i robi zdjęcia (plany: `local`, `touch`, `host`, `guest`)
