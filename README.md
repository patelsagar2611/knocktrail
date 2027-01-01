# KnockTrail

KnockTrail will be a dashboard for manufacturers who sell through dealers.

It will connect production, orders, returns and payments, so that an owner can see how one problem leads to another. For example, a faulty batch can lead to returns, and then to dealers who order less or pay late.

## Status

This project is at an early stage. It starts, and shows one page that reads from the database. There are no dashboards yet.

## Run it

You need [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js](https://nodejs.org) 22.12 or newer, [Docker](https://www.docker.com/products/docker-desktop/) and [PowerShell](https://github.com/PowerShell/PowerShell) 7.4 or newer.

```powershell
./dev.ps1 setup
./dev.ps1 run
```

Then open http://localhost:5173.

| Command | What it does |
|---|---|
| `./dev.ps1 setup` | Installs packages, starts PostgreSQL and updates its tables |
| `./dev.ps1 run` | Starts the API and the web app, with reload |
| `./dev.ps1 test` | Runs all tests and checks the web app |
| `./dev.ps1 migrate` | Updates the tables, and never changes data |

## Data

All data in this project is simulated. It does not describe any real company, dealer or customer.

## Licence

[GNU Affero General Public License v3.0](LICENSE)
