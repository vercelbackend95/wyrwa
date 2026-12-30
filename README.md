# Wyrwa (nazwa robocza)

Szybka strzelanka 2,5D z widokiem z boku i mapą, którą da się rozwalić. Unity 6000.7.1f1, grafika z Blendera 5.3.

## Pobierz grę
[**Pobierz launcher (Windows 10 i 11)**](https://github.com/vercelbackend95/wyrwa/releases/latest/download/WyrwaLauncher.exe) i go włącz. Launcher sam ściągnie grę, włączy ją, a później pobierze nowe wersje.

Launcher nie ma płatnego podpisu, więc Windows może pokazać ostrzeżenie: kliknij "Więcej informacji", potem "Uruchom mimo to". Gra trafia do `%LOCALAPPDATA%\Wyrwa`, a usuwa się ją przyciskiem w launcherze.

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

**Dwie osoby na jednym komputerze:** podłącz dwa pady i wybierz "Graj na 2 pady". Każdy wciska A, żeby dołączyć, i jeszcze raz A, gdy jest gotowy. Można grać razem przeciw botom albo przeciwko sobie. Boty zawsze dopełniają obie drużyny do czterech.
Obaj gracze mają jeden wspólny obraz, który sam się oddala i przybliża. Kto ucieknie za daleko (48 jednostek w bok albo 24 w pionie), ma 2 sekundy na powrót, potem wraca obok drugiego gracza. Menu (Start) to pauza. Liczby i zasada: `Core/Duo.cs`, pady: `Game/Couch.cs`, ekran: `Game/Ui.Duo.cs`.

**4 na 4:** w każdym meczu gra osiem osób, wolne miejsca zajmują boty. Wielkość drużyny i to, kim grają boty: `Core/Teams.cs`.

**Dwie mapy:** "Kopalnia Zmierzch" to drużynowy deathmatch do 40 eliminacji, "Dwa Zamki" to zdobywanie flagi. Mapę wybierasz po "Graj z botami" i "Utwórz pokój na wifi", a przy dwóch padach przyciskiem X.

**Kowal, pan skarbca:** na samym dole Kopalni Zmierzch jest skarbiec, a pilnuje go kowal. Pierwszy raz przychodzi po 20 sekundach, a 45 sekund po pokonaniu wraca. Bije młotem i rzuca rozżarzonymi sztabkami, poza skarbiec nie wychodzi. Z pokonanego wyskakuje złoto, na razie tylko na pokaz. Czas do jego powrotu i to, kto go pokonał, widzą wszyscy. Liczby: `SmithTune` w `Core/Hero.Smith.cs`.

**Zdobądź flagę:** zabierz flagę z zamku wroga (wystarczy jej dotknąć) i zanieś do swojego zamku, na osobne pole tuż obok własnej flagi. Punkt liczy się tylko wtedy, gdy własna flaga stoi na miejscu. Kto padnie, upuszcza flagę: kolega z drużyny niosącego może ją podnieść, a drużyna, do której należy, odsyła ją do domu dotknięciem. Leżąca flaga wraca sama po 15 sekundach, a niesiona po minucie. Mecz trwa 7 minut albo do trzech flag. Przy remisie są 2 minuty dogrywki, w której wygrywa następna flaga. Na dwóch padach w tym trybie gra się razem przeciw botom.

**Boty:** poziom łatwy, średni albo trudny wybierasz po "Graj z botami" i "Utwórz pokój na wifi". Goście widzą wybrany poziom w pokoju.

**Kolory:** na każdym ekranie własna drużyna jest niebieska, a przeciwnicy czerwoni. Niebieska strzałka prowadzi do sojusznika, czerwona do przeciwnika, którego sojusznik właśnie widzi.

**Wifi na jednym komputerze:** uruchom grę dwa razy, w pierwszym oknie "Utwórz pokój na wifi", w drugim "Dołącz do pokoju".
**Na dwóch komputerach:** ta sama sieć i pozwolenie w zaporze Windows (sieć prywatna) przy pierwszym uruchomieniu.

## Zmienianie gry
- Liczby (prędkość, obrażenia, czas odnowienia, rzadkości): `Assets/Wyrwa/Core/Basics.cs`
- Mapy: `Core/MapData.cs` (Kopalnia Zmierzch), `Core/MapData.Castles.cs` (Dwa Zamki). Lista map z ich trybami: `Core/Arena.cs`
- Wygląd mapy (kolor murów, niebo, słońce): `Game/MapLook.cs`, wystrój zamków: `Game/MatchView.Castles.cs`, flagi: `Game/FlagView.cs`
- Kowal: zasady `Core/Hero.Smith.cs`, układ skarbca `Core/MapData.Hoard.cs`, wystrój `Game/MatchView.Hoard.cs`, ruchy `Game/KowalView.cs`, efekty i dźwięki `Game/SmithStage.cs`, komunikaty `Game/Ui.Smith.cs`, modele `Art/Blender/m_smith.py` i `m_vault.py`
- Zasady meczu i skrzynki: `Assets/Wyrwa/Core/World.cs` (tryby to klasy `GameMode`), zdobywanie flagi: `Core/Flags.cs`, boty przy fladze: `Core/Bot.Flag.cs`
- Boty: `Core/Bot.cs`, poziomy trudności: `Core/BotLevels.cs`, wzrok botów i sojuszników: `Core/Sight.cs`, sieć: `Net/`, obraz i menu: `Game/`
- Modele i tekstury: skrypty i pliki `.blend` w `Art/Blender`
- Kierunek wyglądu: `ART_DIRECTION.md`
- Poprzednia wersja (jasna) do porównania: `Archiwum/v1`

W edytorze: menu **Wyrwa > Zbuduj wersję Windows**.

## Wydawanie nowej wersji
1. Zbuduj grę (`Build/Windows`) i launcher: `dotnet build Launcher -c Release -o Build/Launcher`.
2. `py -3 Tools/wydanie.py 0.2.0` robi w `Build/Wydanie/0.2.0` trzy pliki: ZIP z grą, `wersja.json` i `WyrwaLauncher.exe`.
3. Wystaw je razem jako wydanie na GitHubie z tagiem `v0.2.0`. Launchery graczy same zobaczą nową wersję.

## Testy
- `Tools/coretests.sh`: ruch, umiejętności, wzrok, mecze botów, poziomy trudności, sieć i dołączanie do pokoju, bez Unity (kod w `Tools/CoreTests`)
- `Tools/look.sh <folder>`: buduje grę i robi zdjęcia mapy z ustalonych miejsc
- `PLAN=castles EXTRA="-arena 1" Tools/look.sh <folder>`: przechodzi drugą mapę i cały tryb z flagami, sprawdza, mierzy szybkość i robi zdjęcia
- `Tools/selftest.sh <folder>`: zbudowana gra sama przechodzi ekrany, mecz i lobby, zapisuje obrazki
- `Wyrwa.exe -batchmode -duotest <folder>`: dwa udawane pady przechodzą dołączanie i mecz dla dwóch osób, sprawdza i robi zdjęcia
- `Wyrwa.exe -batchmode -arrowtest <folder> -plan local`: sprawdza strzałki i robi zdjęcia (plany: `local`, `touch`, `host`, `guest`)
