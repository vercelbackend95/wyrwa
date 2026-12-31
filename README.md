# Wyrwa (nazwa robocza)

Szybka strzelanka 2,5D z widokiem z boku i mapą, którą da się rozwalić. Unity 6000.7.1f1, grafika z Blendera 5.3.

## Granie na Windows
Uruchom `Build/Windows/Wyrwa.exe`. Gra zawsze otwiera się na pełnym ekranie. Alt+Enter przełącza na okno, a wychodzi się przyciskiem "Wyjdź" w menu albo Alt+F4.

W meczu zamiast kursora jest celownik: rozchyla się przy strzale, czerwienieje nad przeciwnikiem, a trafienie pokazuje ukośnymi kreskami. W menu i pauzie wraca zwykły kursor. Kod i kształt: `Game/Crosshair.cs`.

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

**Kowal, pan skarbca:** na samym dole Kopalni Zmierzch jest skarbiec, a pilnuje go kowal. Pierwszy raz przychodzi po 20 sekundach, a 45 sekund po pokonaniu wraca. Bije młotem i rzuca rozżarzonymi sztabkami, poza skarbiec nie wychodzi. Czas do jego powrotu i to, kto go pokonał, widzą wszyscy. Liczby: `SmithTune` w `Core/Hero.Smith.cs`.

**Skarbiec za kowalem:** gdy kowal pada, okrągłe drzwi za nim się odtaczają i można wejść do środka: stań przed drzwiami i wciśnij S (na padzie lewa gałka w dół). Tak samo się wychodzi. W środku jest mały ring pełen złota. Drużyna, która przez 10 sekund jest tam bez żadnego przeciwnika, łupi skarbiec. Gdy wejdzie przeciwnik, czas staje, a gdy nikogo nie ma, ucieka. Nagroda: ten z drużyny, kto był w środku najdłużej, ma złotą broń (najmocniejsza wersja jego ataku, strzały się nie kończą) do pierwszej śmierci, a cała żywa drużyna ma pełne zdrowie i wszystkie umiejętności gotowe. Potem skarbiec się zamyka do następnej wygranej z kowalem. Niezłupiony zamyka się, gdy kowal wraca. Liczby: `HoardTune` w `Core/Hoard.cs`.

**Skrzynki:** odkopujesz je, niszcząc teren, a znak nad skrzynką mówi, co jest w środku. Krzyż to apteczka (+50 zdrowia). Tarcza to pancerz: zatrzymuje w całości jeden mocny cios (od 15 obrażeń), a słabsze przechodzą. Płomień to szał: przez 10 sekund szybszy bieg i szybsze ataki. Pancerz i szał przepadają, gdy odpadasz.

**Zdobądź flagę:** zabierz flagę z zamku wroga (wystarczy jej dotknąć) i zanieś do swojego zamku, na osobne pole tuż obok własnej flagi. Punkt liczy się tylko wtedy, gdy własna flaga stoi na miejscu. Kto padnie, upuszcza flagę: kolega z drużyny niosącego może ją podnieść, a drużyna, do której należy, odsyła ją do domu dotknięciem. Leżąca flaga wraca sama po 15 sekundach, a niesiona po minucie. Mecz trwa 7 minut albo do trzech flag. Przy remisie są 2 minuty dogrywki, w której wygrywa następna flaga. Na dwóch padach w tym trybie gra się razem przeciw botom.

**Boty:** poziom łatwy, średni albo trudny wybierasz po "Graj z botami" i "Utwórz pokój na wifi". Goście widzą wybrany poziom w pokoju.

**Kolory:** na każdym ekranie własna drużyna jest niebieska, a przeciwnicy czerwoni. Niebieska strzałka prowadzi do sojusznika, czerwona do przeciwnika, którego sojusznik właśnie widzi.

**Gra przez internet:** "Utwórz pokój online" daje kod z pięciu znaków. Znajomy wpisuje go w "Dołącz kodem", na Windows albo w Safari. Wszyscy potrzebują tej samej wersji gry. Gospodarz liczy cały mecz, więc jeśli wyjdzie, pokój znika. Jeśli wyjdzie gość, zastępuje go bot, a gość może wrócić tym samym kodem. Sieć: `Net/Online.cs` i `Net/WebLink.cs`, ekrany `Game/Ui.Online.cs`, serwer i jego limity `Tools/relay`.

**Wifi na jednym komputerze:** uruchom grę dwa razy, w obu wciśnij Alt+Enter, żeby były w oknach. W pierwszym oknie "Utwórz pokój na wifi", w drugim "Dołącz do pokoju".
**Na dwóch komputerach:** ta sama sieć i pozwolenie w zaporze Windows (sieć prywatna) przy pierwszym uruchomieniu.

## Zmienianie gry
- Liczby (prędkość, obrażenia, czas odnowienia, rzadkości): `Assets/Wyrwa/Core/Basics.cs`
- Mapy: `Core/MapData.cs` (Kopalnia Zmierzch), `Core/MapData.Castles.cs` (Dwa Zamki). Lista map z ich trybami: `Core/Arena.cs`
- Wygląd mapy (kolor murów, niebo, słońce): `Game/MapLook.cs`, wystrój zamków: `Game/MatchView.Castles.cs`, flagi: `Game/FlagView.cs`
- Kowal: zasady `Core/Hero.Smith.cs`, układ skarbca `Core/MapData.Hoard.cs`, wystrój `Game/MatchView.Hoard.cs`, ruchy `Game/KowalView.cs`, efekty i dźwięki `Game/SmithStage.cs`, komunikaty `Game/Ui.Smith.cs`, modele `Art/Blender/m_smith.py` i `m_vault.py`
- Skarbiec za kowalem: zasady `Core/Hoard.cs`, boty `Core/Bot.Hoard.cs`, sieć `Net/HoardThings.cs`, ring i drzwi `Game/MatchView.Ring.cs`, efekty i dźwięki `Game/HoardStage.cs` i `Game/Effects.Hoard.cs`, komunikaty `Game/Ui.Hoard.cs`, modele `Art/Blender/m_hoard.py`. Ring leży wysoko nad niebem tej samej mapy (`Terrain.Loft`)
- Zasady meczu i skrzynki: `Assets/Wyrwa/Core/World.cs` (tryby to klasy `GameMode`), zdobywanie flagi: `Core/Flags.cs`, boty przy fladze: `Core/Bot.Flag.cs`
- Skrzynki: co z nich wypada `World.Drop`, siła pancerza i szału `Core/Basics.cs` (`Tune`), wygląd skrzynek `Game/CrateView.cs`, pancerz i ogień na bohaterze oraz dźwięki `Game/CrateStage.cs`, efekty `Game/Effects.Crates.cs`, znaki nad skrzynkami `Art/Blender/m_crates.py`, ikony `icons_crates.py` i `icons_items.py`
- Boty: `Core/Bot.cs`, poziomy trudności: `Core/BotLevels.cs`, wzrok botów i sojuszników: `Core/Sight.cs`, sieć: `Net/`, obraz i menu: `Game/`
- Ekrany: menu, wybór bohatera i koniec meczu `Game/Ui.cs`, wybór mapy i flagi `Game/Ui.Flag.cs`, pokoje `Game/Ui.Room.cs`, dwa pady `Game/Ui.Duo.cs`, wynik u góry `Game/Ui.Score.cs`, rozmiary i kolory `Resources/UI/Wyrwa.uss`. Płyty, przyciski i ramy robi `Art/Blender/icons_lobby.py`, tła ze zdjęć mapy `Tools/backdrops.sh`, drużynę w menu `Tools/squad.sh`
- Modele i tekstury: skrypty i pliki `.blend` w `Art/Blender`
- Dźwięki: nagrania w `Assets/Wyrwa/Resources/Sound` odtwarza `Game/Sfx.cs`, z czego powstał każdy z nich mówi `Tools/sounds/recipes.py`, robi je `mix.py`, a źródła i licencja są w `Tools/sounds/SOURCES.md`. Samych nagrań nie wolno wrzucać na publicznego GitHuba, dlatego git je pomija: trzymaj ich kopię
- Kierunek wyglądu: `ART_DIRECTION.md`
- Poprzednia wersja (jasna) do porównania: `Archiwum/v1`

W edytorze: menu **Wyrwa > Zbuduj wersję Windows**.

## Testy
- `Tools/coretests.sh`: ruch, umiejętności, wzrok, mecze botów, poziomy trudności, sieć i dołączanie do pokoju, bez Unity (kod w `Tools/CoreTests`)
- `python Tools/sounds/check.py`: czy każdy dźwięk użyty w kodzie ma swoje nagranie
- `Tools/look.sh <folder>`: buduje grę i robi zdjęcia mapy z ustalonych miejsc
- `PLAN=castles EXTRA="-arena 1" Tools/look.sh <folder>`: przechodzi drugą mapę i cały tryb z flagami, sprawdza, mierzy szybkość i robi zdjęcia
- `Tools/selftest.sh <folder>`: zbudowana gra sama przechodzi ekrany, mecz i lobby, zapisuje obrazki
- `Wyrwa.exe -batchmode -selftest <folder> -plan views -views "nazwa,x,y,odległość;..."`: zdjęcia pustej mapy z podanych miejsc
- `PLAN=cross Tools/look.sh <folder>`: sprawdza celownik i robi zdjęcia na niebie, w jaskini i nad przeciwnikiem
- `PLAN=hoard Tools/look.sh <folder>`: przechodzi skarbiec za kowalem od otwarcia do utraty złotej broni, sprawdza i robi zdjęcia
- `Wyrwa.exe -batchmode -duotest <folder>`: dwa udawane pady przechodzą dołączanie i mecz dla dwóch osób, sprawdza i robi zdjęcia
- `Tools/onlinetest.sh <folder> [adres serwera]`: dwie gry spotykają się w pokoju przez serwer, grają i wychodzą, sprawdza i robi zdjęcia
- `Wyrwa.exe -batchmode -arrowtest <folder> -plan local`: sprawdza strzałki i robi zdjęcia (plany: `local`, `touch`, `host`, `guest`)
