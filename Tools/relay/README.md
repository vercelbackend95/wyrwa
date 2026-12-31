# Serwer pokoi

Łączy graczy z różnych sieci. Tylko przekazuje wiadomości między gospodarzem a gośćmi, nic nie wie o grze i niczego nie zapisuje. Działa jako Cloudflare Worker z jednym obiektem (Durable Object) na pokój.

- `npm install`, potem `npm run dev`: serwer na tym komputerze, `ws://127.0.0.1:8787`
- `npm test`: sprawdza go. Inny adres: `node test.mjs wss://adres`
- `npx wrangler login` (raz, zgoda w przeglądarce) i `npm run deploy`: wysyła go do internetu

## Strona z grą

Pod tym samym adresem leży też gra w przeglądarce, `https://wyrwa.wyrwa-relay.workers.dev`. Link z kodem prowadzi prosto do pokoju: `/?pokoj=KOD`.

1. Zbuduj wersję na Safari (`Build/Safari`).
2. `python page.py ../../Build/Safari`: robi z niej folder `page`, z plikami mniejszymi niż dozwolone 25 MB.
3. `npm run deploy`: wysyła stronę razem z serwerem. Bez folderu `page` się nie uda. Trwające pokoje się wtedy rozłączają.

Pobieranie strony jest bezpłatne i nie liczy się do limitu zapytań.

## Adres i limit

Adres serwera jest w `Assets/Wyrwa/Resources/online.txt`. Pusty plik wyłącza grę przez internet. Do prób: `Wyrwa.exe -relay ws://127.0.0.1:8787`.

**Limit darmowego planu:** 100 000 zapytań dziennie, a 20 wiadomości od graczy liczy się jako jedno. Dwie osoby zużywają około 3 na sekundę, czyli limit starcza na mniej więcej 9 godzin gry. Po przekroczeniu serwer odmawia do północy UTC i nic nie kosztuje, dopóki konto jest na darmowym planie.
