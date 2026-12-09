# Contexto del proyecto D&D Backend

> Archivo de contexto para consultar a futuro. Se actualiza a medida que avanza el proyecto.

## Objetivo
Una API de D&D que va a consumir un front aparte, que está haciendo otra persona. Tiene que permitir:
1. Registrar usuarios con email y contraseña, y hacer login.
2. Cargar los hechizos del JSON en la base de datos, separados en tablas.
3. Más adelante, crear personajes.

## Reglas de trabajo
- Todo en español.
- Antes de cambiar código o documentación, mostrar qué se va a cambiar y cómo, y esperar el visto bueno.
- Si Kevin dice que un punto lo quiere hacer él, no se toca ese código: se le explica qué hacer y por qué.
- **Colección de Postman:** cada endpoint nuevo o modificado se agrega o se actualiza en `docs/postman/DnD-API.postman_collection.json`, con descripción, body de ejemplo, códigos de respuesta y ejemplos de respuesta.
  - Si Kevin abre un PR que agrega o cambia endpoints y no actualizó la colección, Claude la actualiza en ese mismo PR. No abre otro PR.
  - Los endpoints que todavía no existen van en la carpeta "(pendiente)", marcados con ⚠️. Cuando se implementan, se pasan a su carpeta normal y se les saca la marca.

## Stack
- ASP.NET Core (.NET 10), con controladores y Newtonsoft.Json.
- EF Core 10 con SQL Server. En desarrollo usa LocalDB, base `DandDProject`.
- Proyecto: `D&DProyect/`, con namespace `D_DProyect`.
- Organización: Controllers, Services (con su interfaz), Data (DbContext y repositorios), Domain (entidades), Dtos y Migrations.

## Estado actual (8 de diciembre de 2026)
- Tabla `Users`: Id, Name, Email, Password (hash), IsAdmin, UsePassport, CreatedDate, UpdatedDate, DeletedDate.
- Autenticación con JWT (PR 2):
  - `POST /auth/register`: crea un usuario. Devuelve 201, o 409 si el email ya existe, o 400 si los datos no son válidos.
  - `POST /auth/login`: devuelve `{ token, expiresAt, user }`, o 401 si los datos son incorrectos.
  - `GET /auth/me`: devuelve tu propio usuario (requiere token).
  - `GET /principal/user/{id}`: requiere token. Devuelve 404 si el usuario no existe.
  - `GET /principal/user`: solo para admin.
- El front manda el token en el header `Authorization: Bearer <token>`.
- Configuración:
  - `Jwt:Key`: en desarrollo está en `appsettings.Development.json`. En producción va por variable de entorno `Jwt__Key`, con un mínimo de 32 caracteres.
  - `Cors:AllowedOrigins`: la URL del front todavía no está definida. En desarrollo se permite localhost.
- `Email` es único (`nvarchar(256)`) y `Name` es `nvarchar(100)`. Los emails se guardan en minúsculas.
- `UsePassport` queda reservado para el login con Google a futuro.
- `PasswordHasher`: PBKDF2 con SHA512, 210k iteraciones y salt. Está bien hecho, se mantiene.

### Pendientes
- Definir la URL del front para CORS en producción.
- Login con Google (a futuro). Para eso conviene agregar `ExternalProvider` y `ExternalId`, y que `Password` pueda ser null.

## Documentación
- `docs/guia-swagger-y-hechizos.md`: guía paso a paso para que Kevin agregue Swagger UI y los hechizos.
- `docs/postman/DnD-API.postman_collection.json`: colección de Postman. El login guarda el token solo. Variables: `baseUrl`, `token`, `userId` y `spellId`.
- Swagger: hoy solo existe el documento `/openapi/v1.json`, sin la interfaz visual. La interfaz la agrega Kevin siguiendo la Parte A de la guía.

## Hechizos: el JSON
- Archivo: `All-spells-ES.json`, en los archivos del proyecto. Todavía no está en el repo.
- Tiene 525 hechizos con formato tipo 5etools. El nombre está en inglés y la descripción en español.
- Campos principales:
  - `name`, `source`, `page`
  - `level`: de 0 a 9
  - `school`: código de una letra
  - `time`: lista de objetos `{number, unit, condition?}`
  - `range`: `{type, distance:{type, amount}}`
  - `components`: `{v, s, m}`, donde `m` puede ser un texto o un objeto `{text, cost, consume}`
  - `duration`: lista de objetos `{type, duration, concentration}`
  - `entries` y `entriesHigherLevel`: texto mezclado con listas y tablas anidadas
  - `damageInflict`, `savingThrow`, `conditionInflict`, `miscTags`
  - `meta.ritual`, `srd`
- No trae las clases que pueden usar cada hechizo.
- Códigos de escuela: A = Abjuración, C = Conjuración, D = Adivinación, E = Encantamiento, V = Evocación, I = Ilusión, N = Nigromancia, T = Transmutación.

## Decisiones de Kevin
- Los nombres de los hechizos quedan en inglés. Solo la descripción tiene que estar en español.
- Hoy el front lee el JSON directamente (https://dndappnandroid.freedev.app/spells/Spells.html?i=2). La meta es que la API devuelva lo mismo o algo más acotado, pero siempre con el nombre y la descripción.

## DTO de respuesta propuesto (pendiente de confirmar con el front)
- `GET /spells`: lista liviana con `id`, `name`, `level` y `school`.
- `GET /spells/{id}`: detalle completo.

```json
{
  "id": 1, "name": "Air Bubble", "level": 2, "school": "Conjuración",
  "castingTime": "1 acción", "range": "60 pies", "components": "S",
  "duration": "24 horas", "concentration": false, "ritual": false,
  "description": ["Creas un globo espectral..."],
  "higherLevels": ["Cuando lanzas este conjuro..."]
}
```

- La API entrega los textos ya formateados para mostrar. En la base de datos se guardan en columnas separadas para poder filtrar.

## Esquema propuesto para los hechizos (pendiente de aprobación)
- `Schools`: Id, Code, Name.
- `Spells`:
  - Id, Name, Source, Page, Level, SchoolId
  - CastingTimeNumber, CastingTimeUnit, CastingTimeCondition
  - RangeType, RangeUnit, RangeAmount
  - Verbal, Somatic, Material, MaterialText, MaterialCost, MaterialConsumed
  - IsRitual, IsSrd
  - Description (JSON), HigherLevels (JSON)
- `SpellDurations` (1-N): SpellId, Type, Unit, Amount, Concentration.
- Catálogos con tablas intermedias N-M:
  - `DamageTypes` / `SpellDamageTypes`
  - `Conditions` / `SpellConditions`
  - `Abilities` / `SpellSavingThrows`
- Más adelante: `Classes` / `SpellClasses`.
- Carga de datos: un seeder que lea el JSON y solo inserte si la tabla está vacía.

## Orden de trabajo propuesto
1. ~~Limpieza: `.gitignore` y borrar los artefactos de compilación del repo.~~ Hecho.
2. ~~Autenticación: login con JWT, email único, validaciones, CORS y corrección de errores.~~ Hecho en el PR 2.
3. Swagger UI y hechizos: entidades, migración, seeder y endpoints de lectura con filtros. **Los hace Kevin**, siguiendo la guía.
4. Personajes.
