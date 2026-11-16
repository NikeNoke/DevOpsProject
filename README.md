# Self-Hosted DevOps Infrastructuur & Applicatie

Repository voor de projectopdracht DevOps: een volledig geautomatiseerde, self-hosted omgeving met reverse proxy, authenticatie, geautomatiseerde backups en een eigen full-stack applicatie.

## Architectuur & Tech Stack
* **Reverse Proxy:** Caddy (automatische TLS/HTTPS via Let's Encrypt)
* **Authenticatie:** Single Sign-On (bijv. Authelia of Authentik) als middleware
* **Eigen Applicatie:**
  * **Backend:** .NET 10 Web API
  * **Frontend:** Vue.js (Vite) geserveerd via Nginx
  * **Database:** PostgreSQL (afgeschermd op een intern Docker-netwerk)
* **Statische Infopagina:** HTML + Tailwind CSS geserveerd via Nginx
* **CI/CD:** GitHub Actions (bouwt Docker images, pusht naar GHCR en deployt automatisch naar de server)

## Mappenstructuur
```text
├── .github/workflows/       # CI/CD pipelines (build, test & deploy)
├── infrastructure/          # Configuratie voor reverse proxy, auth & backup-scripts
├── services/
│   ├── info-page/           # Statische documentatiepagina (HTML + Tailwind + Nginx)
│   └── custom-app/          # Eigen applicatie (.NET Web API + Vue.js)
├── docker-compose.yml       # Centrale orchestratie van alle diensten & netwerken
├── .env.example             # Template voor omgevingsvariabelen (kopieer naar .env)
└── .dockerignore            # Uitsluitingen voor snellere en veiligere Docker builds
```

## Lokaal opstarten
1. Kopieer `.env.example` naar `.env` en vul de waarden in:
   ```bash
   cp .env.example .env
   ```
2. Start de omgeving op met Docker Compose:
   ```bash
   docker compose up -d --build
   ```

## Security & Hygiëne
* Alle image-versies zijn vastgepind (geen `:latest` tags in productie).
* Gevoelige data en wachtwoorden staan uitsluitend in `.env` (uitgesloten via `.gitignore`).
* De PostgreSQL-database zit in een `internal: true` Docker-netwerk en is niet bereikbaar vanaf het publieke internet.
