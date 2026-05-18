# Proyecto: Voting App Microservices - Version Reducida con Docker Compose

## 1. Resumen ejecutivo

Este proyecto implementa una version reducida, funcional y demostrable de una aplicacion tipo Voting App basada en microservicios. La solucion final se ejecuta con Docker Compose y utiliza exactamente tres contenedores independientes: `result`, `worker` y `db`.

La entrega demuestra el uso practico de Dockerfile, Docker Compose, Docker Hub, redes Docker, persistencia de datos y comunicacion interna entre contenedores. El usuario accede desde el navegador a `http://localhost:8081`, donde puede ver los resultados de votos en tiempo real y una vista simple tipo PostgreSQL con evidencia de los registros almacenados.

## 2. Objetivo del proyecto

El objetivo fue entregar una solucion minima funcional en contenedores, reduciendo la arquitectura original de la Voting App a tres componentes obligatorios:

- `result`: interfaz web para visualizar resultados.
- `worker`: proceso que genera votos de demostracion.
- `db`: base de datos PostgreSQL donde se almacenan los votos.

La prioridad fue lograr una demo clara, rapida de ejecutar y facil de explicar, sin incorporar servicios adicionales innecesarios.

## 3. Alcance de la implementacion

### Que se implemento

- Despliegue con Docker Compose.
- Tres contenedores independientes: `result`, `worker` y `db`.
- Imagen web para `result` publicada en Docker Hub.
- Imagen .NET Worker para `worker` publicada en Docker Hub.
- Imagen PostgreSQL personalizada para `db` publicada en Docker Hub.
- Base de datos `voting` con tabla `votes`.
- Worker que inserta votos automaticamente.
- Interfaz web que muestra resultados Cats vs Dogs.
- Vista simple tipo PostgreSQL dentro de la web para evidenciar los datos.
- Redes Docker separadas con subredes explicitas.
- Volumen persistente para PostgreSQL.

### Que se dejo fuera

- `vote`
- `redis`
- `seed`
- Kubernetes
- Swarm
- Manifests
- Nginx
- Autenticacion
- CI/CD

### Por que se dejo fuera `vote` y `redis`

En la arquitectura original, `vote` recibia votos desde una interfaz separada y `redis` funcionaba como cola intermedia. Para esta version reducida, el objetivo era demostrar microservicios con la menor cantidad de componentes posible. Por eso, el `worker` genera votos de ejemplo directamente y los escribe en PostgreSQL, eliminando la necesidad de `vote` y `redis`.

### Componentes finales

| Componente | Estado | Funcion |
|-----------|--------|---------|
| result | Activo | Muestra resultados y evidencia de datos |
| worker | Activo | Genera votos demo y escribe en PostgreSQL |
| db | Activo | Almacena votos en PostgreSQL |

## 4. Arquitectura implementada

```text
Usuario / navegador
        |
        | http://localhost:8081
        v
+-----------------------------+
| result                      |
| Contenedor web .NET         |
| Expone puerto 8081          |
| Consulta datos en PostgreSQL|
+-----------------------------+
        |
        | consulta resultados
        v
+-----------------------------+
| db                          |
| PostgreSQL                  |
| Contenedor de base de datos |
| Puerto interno 5432         |
+-----------------------------+
        ^
        |
        | inserta votos demo
        |
+-----------------------------+
| worker                      |
| Contenedor .NET Worker      |
| Genera votos automaticamente|
| Escribe en PostgreSQL       |
+-----------------------------+
```

Flujo de funcionamiento:

1. El usuario ingresa a `http://localhost:8081`.
2. El servicio `result` consulta la base de datos PostgreSQL.
3. El servicio `worker` genera votos de ejemplo automaticamente.
4. El servicio `worker` escribe registros en la tabla `votes`.
5. El servicio `result` muestra resultados actualizados y evidencia de los datos almacenados.

## 5. Componentes de la solucion

### result

| Aspecto | Detalle |
|--------|---------|
| Responsabilidad | Mostrar resultados Cats vs Dogs y una vista simple tipo PostgreSQL |
| Imagen | `yenner2025/voting-result:latest` |
| Puerto | `localhost:8081 -> 80` |
| Redes | `front-tier`, `back-tier` |
| Rol | Servicio web visible para el usuario |

El contenedor `result` consulta directamente PostgreSQL. La pantalla principal se divide en dos partes: una muestra los resultados y otra muestra registros recientes de la tabla `votes`, ademas de permitir consultas `SELECT` simples desde la interfaz.

### worker

| Aspecto | Detalle |
|--------|---------|
| Responsabilidad | Generar votos demo automaticamente |
| Imagen | `yenner2025/voting-worker:latest` |
| Puerto | No expone puertos al host |
| Red | `back-tier` |
| Rol | Proceso interno que escribe datos en PostgreSQL |

El contenedor `worker` se conecta internamente al servicio `db` y registra votos para Cats y Dogs cada pocos segundos.

### db

| Aspecto | Detalle |
|--------|---------|
| Responsabilidad | Almacenar los votos |
| Imagen | `yenner2025/voting-db:latest` |
| Base | `postgres:15-alpine` |
| Puerto | Solo interno, `5432/tcp` |
| Red | `back-tier` |
| Volumen | `db-data:/var/lib/postgresql/data` |

El contenedor `db` ejecuta PostgreSQL y crea la tabla `votes` mediante el script inicial `db/init/01-init.sql`.

### redes Docker

| Red | Subred | Uso | Servicios |
|-----|--------|-----|-----------|
| front-tier | `172.20.0.0/24` | Acceso frontal al servicio web | `result` |
| back-tier | `172.20.1.0/24` | Comunicacion interna entre servicios | `result`, `worker`, `db` |

### volumen Docker

| Volumen | Ruta interna | Uso |
|---------|--------------|-----|
| db-data | `/var/lib/postgresql/data` | Persistencia de datos PostgreSQL |

## 6. Estructura de archivos

Estructura principal esperada del proyecto:

```text
Voting-App-Microservices/
|-- docker-compose.yml
|-- docker-compose.hub.yml
|-- README_RAPIDO.md
|-- PROYECTO.md
|-- result/
|-- worker/
|-- db/
|   |-- Dockerfile
|   |-- init/
|       |-- 01-init.sql
```

Descripcion:

| Archivo o carpeta | Funcion |
|------------------|---------|
| `docker-compose.yml` | Construye las imagenes localmente desde los Dockerfile |
| `docker-compose.hub.yml` | Ejecuta la solucion usando imagenes publicadas en Docker Hub |
| `README_RAPIDO.md` | Guia corta de ejecucion |
| `PROYECTO.md` | Documento tecnico del proyecto |
| `result/` | Codigo e imagen del servicio web |
| `worker/` | Codigo e imagen del worker |
| `db/` | Imagen personalizada de PostgreSQL y script inicial |
| `db/Dockerfile` | Imagen basada en `postgres:15-alpine` |
| `db/init/01-init.sql` | Script de creacion de tabla y datos iniciales |

## 7. Docker Compose

El proyecto utiliza dos archivos principales de Docker Compose:

### docker-compose.yml

Permite construir localmente los contenedores `result`, `worker` y `db` a partir de sus Dockerfile. Es util durante desarrollo o cuando se desea reconstruir las imagenes desde el codigo fuente.

### docker-compose.hub.yml

Permite ejecutar la solucion usando imagenes ya publicadas en Docker Hub. Es el archivo recomendado para demostrar el despliegue sin compilar localmente.

## 8. Imagenes publicadas en Docker Hub

| Componente | Imagen | Descripcion |
|-----------|--------|-------------|
| result | `yenner2025/voting-result:latest` | Interfaz web |
| worker | `yenner2025/voting-worker:latest` | Generador/procesador de votos |
| db | `yenner2025/voting-db:latest` | PostgreSQL con script inicial |

## 9. Comandos de ejecucion

Desde PowerShell:

```powershell
cd D:\ROLANDO\DEV_APPS\VOTING\Voting-App-Microservices

docker compose -f docker-compose.hub.yml down -v
docker compose -f docker-compose.hub.yml up -d
docker compose -f docker-compose.hub.yml ps
```

## 10. URL de acceso

La aplicacion web se abre en:

```text
http://localhost:8081
```

No existe `http://localhost:8080` en esta version porque el servicio `vote` no forma parte de la arquitectura reducida.

## 11. Comandos de validacion

Validar contenedores activos:

```powershell
docker compose -f docker-compose.hub.yml ps
```

Validar logs del worker:

```powershell
docker compose -f docker-compose.hub.yml logs --tail=50 worker
```

Validar logs del result:

```powershell
docker compose -f docker-compose.hub.yml logs --tail=50 result
```

Validar tablas en PostgreSQL:

```powershell
docker compose -f docker-compose.hub.yml exec -T db psql -U postgres -d voting -c "\dt"
```

Validar conteo de votos:

```powershell
docker compose -f docker-compose.hub.yml exec -T db psql -U postgres -d voting -c "SELECT vote, COUNT(*) FROM votes GROUP BY vote ORDER BY vote;"
```

Validar redes Docker:

```powershell
docker network inspect voting-app-microservices_front-tier
docker network inspect voting-app-microservices_back-tier
```

## 12. Criterios de validacion

La solucion se considera correcta si:

- Levantan exactamente 3 contenedores: `result`, `worker` y `db`.
- `result` esta publicado en `http://localhost:8081`.
- `worker` escribe votos periodicamente.
- `db` almacena los votos en PostgreSQL.
- PostgreSQL no expone puerto al host.
- Existen dos redes con subredes explicitas.
- La web muestra resultados actualizados.
- La vista tipo PostgreSQL evidencia que los registros aumentan.
- La interfaz permite ejecutar consultas `SELECT` simples.

## 13. Evidencias esperadas

Capturas recomendadas para sustentar la entrega:

- Salida de `docker compose -f docker-compose.hub.yml ps`.
- Navegador abierto en `http://localhost:8081`.
- Logs del servicio `worker` mostrando votos generados.
- Consulta SQL a PostgreSQL mostrando conteos.
- Inspeccion de redes Docker `front-tier` y `back-tier`.
- Repositorio Docker Hub con las imagenes publicadas.
- Repositorio GitHub del proyecto: `https://github.com/rdiazg14/work_microservices`.

## 14. Explicacion tecnica corta para exposicion

Se implemento una version reducida de la Voting App basada en microservicios, desplegada con Docker Compose. La solucion contiene tres contenedores: `result`, `worker` y `db`. El servicio `result` expone la interfaz web, `worker` genera votos de prueba y `db` almacena los resultados en PostgreSQL. La comunicacion interna se realiza por la red `back-tier`, mientras que el acceso web se realiza por `front-tier`. Las imagenes fueron publicadas en Docker Hub para permitir el despliegue sin compilar localmente.

## 15. Conclusion

El proyecto demuestra de forma practica:

- Contenerizacion con Docker.
- Orquestacion con Docker Compose.
- Uso de Dockerfile.
- Publicacion y consumo de imagenes desde Docker Hub.
- Comunicacion entre contenedores.
- Separacion de redes.
- Persistencia de base de datos.
- Despliegue reproducible.

La solucion final cumple el objetivo de presentar una demo minima, clara y funcional de microservicios usando tres contenedores independientes.
