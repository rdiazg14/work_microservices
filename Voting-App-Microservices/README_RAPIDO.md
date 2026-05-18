# Demo rapida: Voting App minima

Esta version reducida levanta solo tres contenedores:

- `result`: interfaz web en `http://localhost:8081`
- `worker`: proceso .NET que genera votos demo y escribe en PostgreSQL
- `db`: PostgreSQL 15 interno, sin puerto publicado al host

## Ejecutar

Desde `D:\ROLANDO\DEV_APPS\VOTING\Voting-App-Microservices`:

```powershell
docker compose down -v
docker compose up -d --build
```

## Validar contenedores

```powershell
docker compose ps
```

Deben aparecer solo:

- `result`
- `worker`
- `db`

## Ver logs

```powershell
docker compose logs -f worker
docker compose logs -f result
```

## Abrir la demo

Abrir en el navegador:

```text
http://localhost:8081
```

Los porcentajes de Cats y Dogs se leen desde PostgreSQL y cambian mientras el worker inserta votos simulados cada pocos segundos.

## Arquitectura

La solucion usa dos redes Docker con subredes explicitas:

- `front-tier`: `172.20.0.0/24`
- `back-tier`: `172.20.1.0/24`

Distribucion:

- `result`: `front-tier` y `back-tier`
- `worker`: `back-tier`
- `db`: `back-tier`

PostgreSQL usa el volumen persistente `db-data:/var/lib/postgresql/data`.
