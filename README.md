# Self-Hosted DevOps Infrastructuur & Applicatie

Repository voor de projectopdracht DevOps: een volledig geautomatiseerde, self-hosted omgeving met reverse proxy, authenticatie, geautomatiseerde backups en een eigen full-stack applicatie.

## Architectuur
* **Publieke toegang:** Tailscale Funnel, één container per hostnaam (`auth`, `info`, `subs`, `status`, `bookmarks`, `books`)
* **Reverse proxy:** Caddy (HTTP binnen Docker; TLS eindigt in de Tailscale-containers)
* **Authenticatie:** Authelia, single sign-on via `forward_auth` (zonder 2FA); `info` is publiek
* **Eigen applicatie:** abonnementen bijhouden. Vue 3 + Nginx (proxyt `/api`), .NET 10 Minimal API, EF Core, PostgreSQL
* **Diensten:** Uptime Kuma, Karakeep (+ Meilisearch), Ryot
* **Netwerken:** `proxy_net`, en intern `backend_net` en `karakeep_net`
* **CI:** GitHub Actions bouwt de eigen images en pusht ze naar GHCR. Deployen gebeurt manueel.

## Opstarten
1. In Tailscale: MagicDNS en HTTPS Certificates aanzetten, `funnel` toestaan voor `tag:container`, herbruikbare auth key maken.
2. `cp .env.example .env` en alles invullen.
3. `cp infrastructure/auth/users.example.yml infrastructure/auth/users.yml` en een hash invullen:
   `docker run --rm -it authelia/authelia:4.38.19 authelia crypto hash generate argon2`
4. `docker compose up -d --build`

## Backup en restore
```bash
bash infrastructure/backups/backup.sh
bash infrastructure/backups/restore.sh backups/<bestand>.tar.gz.enc
```
Bevat beide databases en de data van Uptime Kuma, Karakeep en Authelia. De zoekindex van Meilisearch zit er niet in (opnieuw op te bouwen).

## Hygiëne
* Geen poorten open op de host.
* Secrets staan in `.env` en `users.yml` (beide in `.gitignore`).
* Databases zijn enkel intern bereikbaar.
