# Cloudflare prototípus és átvitel másik gépre

Az aktuális AI-szolgáltató Cloudflare Workers AI; modell: `@cf/qwen/qwen3.8-27b`, a CRM-mel azonos OpenAI-kompatibilis REST végponton. Ez független helpdesk alkalmazás, nincs CRM-adatbázis vagy CRM-kód függősége. A meglévő validálás, maszkolás, emberi felülvizsgálat, TOPdesk-szimulátor és értesítés megmaradt. A helyi Mock mód és OpenRouter adapter továbbra is választható. A Cloudflare elérhetősége, jogosultságai és kvótája nem garantált.

## Indítás új gépen

Telepítendő: .NET 10 SDK, Node.js 24 és npm. Klónozás után `npm.cmd ci` a frontend mappában, `dotnet restore` az API mappájában.

Az API mappájában másolja a `cloudflare.Local.example.json` fájlt `cloudflare.Local.json` néven. A másolatban adja meg saját Cloudflare Account ID-ját és a csak Workers AI használatra jogosult tokenjét. A fájl Gitből kizárt. Alternatíva: `Cloudflare__AccountId`, `Cloudflare__ApiKey`, `Cloudflare__Model` környezeti változók; ezek felülírják a helyi JSON-t.

A tokent titkosított jelszókezelővel vigye át, vagy hozzon létre külön, szűk jogosultságú tokent az új géphez. Ne küldje el Gitben, e-mailben vagy képernyőképen. A korábban chatben megosztott OpenRouter-kulcsot vonja vissza, ha még érvényes. A CRM tokenjét ne másolja a nyilvános mintafájlba. GitHub-fiókváltáshoz a Git Credential Managerben a célrepóhoz jogosult fiókkal jelentkezzen be; GitHub PAT és SSH privát kulcs sem kerülhet a projektbe.

API: `dotnet run --no-launch-profile --urls http://127.0.0.1:5099` az API mappából. Frontend: `npm.cmd start -- --host 127.0.0.1 --port 4200` a frontend mappából. Offline: `PlanningAI__Provider=Mock`. A `/api/health` konfigurációs jelenlétet jelez, nem élő AI-elérhetőséget.

Mailpit külön telepítendő; a régi gép TEMP mappája nem része a repónak. Indítás: `mailpit --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025`. A levelek helyben maradnak; nincs valódi kézbesítés. SMTP nélkül a jegy megmarad, az értesítés hibás állapotot kaphat.

## Mi nem kerül Gitbe?

Cloudflare és OpenRouter tokenek, helyi konfigurációk és `.env` fájlok, jelszavak, SMTP-hitelesítő adatok, GitHub-tokenek, privát kulcsok/tanúsítványok, helyi SQLite-adatbázisok (eredeti bejelentési és személyes adatokkal), Mailpit-adatbázis, naplók, mentések és buildtermékek. Az account ID nem hitelesítési titok, de a helyi fájlban marad. A publikus modellazonosító és üres konfigurációs minta feltölthető.

## Szerkezet és feladatmegfelelés

A frontend már használ NgRx actions/effects/reducer állapotkezelést a funkció `+state/` mappájában, típusos API-szolgáltatással. Nem szükséges újabb állapotkezelő réteg. A backend külön AI-, biztonsági, jegykezelési és értesítési szolgáltatásmappákat használ; a JSON-séma külön felelősségként kiemelt. A `.agents` és az `AGENTS.md` ezen módosítás során változatlan.

A feladat AI-elemzés, REST-jegylétrehozás/szimuláció, azonosító/státusz, értesítés, hibakezelés, duplikáció és bemutathatóság követelményeit ez a szolgáltatócsere megőrzi. Az eredeti kötelező emberi jóváhagyást a későbbi felhasználói döntés normál esetben automatikus létrehozásra módosította; ha a kiírás minden jegynél jóváhagyást követel, ezt vissza kell kapcsolni. Hozzáférésvédelem továbbra is részleges: nincs bejelentkezés/jogosultságkezelés, ezért csak helyi, fiktív adatos demo. A régebbi specifikáció OpenRouter-hivatkozásait az aktuális Cloudflare-beállítás váltja fel.
