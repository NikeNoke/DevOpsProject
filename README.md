# Self-Hosted DevOps Infrastructuur & Applicatie

Repository voor de projectopdracht DevOps: een self-hosted omgeving met reverse proxy, authenticatie en een eigen full-stack applicatie.

## Wat werkt en wat niet
| Adres (`*.tail6912c7.ts.net`) | Dienst | Login | Status |
|---|---|---|---|
| `info` | Statische infopagina | geen | werkt |
| `auth` | Authelia | Authelia | werkt |
| `subs` | Eigen app (abonnementen, data per gebruiker) | Authelia | werkt |
| `status` | Uptime Kuma | Authelia + Kuma | werkt |
| `books` | Ryot + PostgreSQL | Authelia + Ryot | **deels**: zoeken naar boeken en media geeft niets; items zelf aanmaken werkt en wordt in de database bewaard |
| `bookmarks` | Karakeep + Meilisearch | Authelia + Karakeep | **niet bruikbaar**: pagina laadt, maar inloggen en registreren mislukken (databasefout `no such column: "password"`) |

## Aanmelden
Er is geen volledige single sign-on. Authelia is één gedeelde toegangslaag voor alle beveiligde diensten, maar Uptime Kuma, Ryot en Karakeep vragen daarna nog hun eigen account. Dit is geen 2FA.

Voor de docent zijn er twee accounts: een docentaccount en een TestAccount met voorbeelddata. De gegevens staan in `Logins.md`, dat apart wordt ingediend. Uptime Kuma ondersteunt maar één account.

## Architectuur
* **Publieke toegang:** Tailscale Funnel, één container per hostnaam (`auth`, `info`, `subs`, `status`, `bookmarks`, `books`)
* **Reverse proxy:** Caddy (HTTP binnen Docker; TLS eindigt in de Tailscale-containers)
* **Authenticatie:** Authelia via `forward_auth` (zonder 2FA) als gedeelde toegangslaag; `info` is publiek
* **Eigen applicatie:** abonnementen bijhouden. Vue 3 + Nginx (proxyt `/api`), .NET 10 Minimal API, EF Core, PostgreSQL
* **Netwerken:** `proxy_net`, en intern `backend_net` en `karakeep_net`
* **CI:** GitHub Actions bouwt de eigen images en pusht ze naar GHCR. Deployen gebeurt manueel.

## Opstarten
1. In Tailscale: MagicDNS en HTTPS Certificates aanzetten, `funnel` toestaan voor `tag:container`, herbruikbare auth key maken.
2. `cp .env.example .env` en alles invullen.
3. `cp infrastructure/auth/users.example.yml infrastructure/auth/users.yml` en een hash invullen:
   `docker run --rm -it authelia/authelia:4.38.19 authelia crypto hash generate argon2`
4. `docker compose up -d --build`

## Backup en restore
**Er is nog geen werkende backupstrategie.** Er staan scripts in de repository, maar ze zijn niet getest op de echte omgeving, niet ingepland en er wordt niet automatisch een externe kopie gemaakt.

```bash
bash infrastructure/backups/backup.sh
bash infrastructure/backups/restore.sh backups/<bestand>.tar.gz.enc
```
Bevat beide databases en de data van Uptime Kuma, Karakeep en Authelia. De zoekindex van Meilisearch zit er niet in (opnieuw op te bouwen).

## Hygiëne
* Geen poorten open op de host.
* Secrets staan in `.env` en `users.yml` (beide in `.gitignore`).
* Databases zijn enkel intern bereikbaar.

## Wat niet voldaan of onvolledig is
* **Gescheiden netwerken (niet volledig voldaan):** PostgreSQL en Meilisearch zitten op interne netwerken, maar alle webdiensten delen `proxy_net` en kunnen dus onderling praten. Daardoor kan een andere container op dat netwerk de backend rechtstreeks aanspreken met een zelfgekozen `Remote-User`-header.
* **Backup:** geen werkende strategie (zie hierboven).
* **Automatisering:** `ci-cd.yml` bouwt en publiceert enkel de eigen images. Er is geen automatische deploy, en er is niet gewerkt met aparte branches, pull requests en merges tijdens de ontwikkeling. Tailscale, `.env`, `users.yml`, accounts en monitors worden manueel ingesteld.
* **Versies:** Ryot gebruikt de bewegende tag `v10` en is dus niet vastgepind.
* **Database:** de eigen app en Ryot gebruiken dezelfde databasegebruiker.


### Ik heb voor een groot deel van de code en documentatie gebruikgemaakt van een AI-assistent en agentic engeneering (Claude&Gemini).