<picture>
	<source media="(prefers-color-scheme: dark)" srcset="docs/logo-dark.svg">
	<img src="docs/logo-light.svg" alt="wattwurm logo" width="128">
</picture>

# wattwurm

> [!WARNING]
> This project is currently under development and NOT READY for production use.

Unofficial self-hosted, web-based management tool for Shelly Gen2 and newer devices.

Not affiliated with or endorsed by Shelly Group.

## Reverse proxy

The proxy has to pass the original `Host` header, otherwise signing in over HTTP is rejected with 403. With HTTPS it also has to set `X-Forwarded-Proto`, so that the session cookie is only sent encrypted. For nginx:

```nginx
proxy_set_header Host $http_host;
proxy_set_header X-Forwarded-Proto $scheme;
```

## Development

Needs the .NET SDK from `global.json`, Node.js, pnpm and Docker. The tests start their own Postgres in a container.

```bash
pnpm install
```

Start a Postgres for the app:

```bash
docker run \
	--detach \
	--name wattwurm-postgres \
	--publish 127.0.0.1:5432:5432 \
	--env POSTGRES_USER=wattwurm \
	--env POSTGRES_PASSWORD=wattwurm \
	postgres:17-alpine
```

Copy the example config and replace the placeholders. The app reads `config.yml` from the working directory, `--config <path>` selects another file.

```bash
cp config.example.yml config.yml
```

Create the first admin. There is no setup page, further admins can be created the same way.

```bash
dotnet run --project Wattwurm.Server -- create-admin
```

```bash
dotnet run --project Wattwurm.Server
```
