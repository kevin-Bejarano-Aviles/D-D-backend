# Guía: Swagger + hechizos

Tiene dos partes:
- **Parte A: Swagger.** Es corta. Conviene hacerla primero, porque después te sirve para probar los hechizos.
- **Parte B: Hechizos.** Cargarlos en la base de datos y exponerlos en la API.

En cada paso se explica **qué** hacer y **por qué**. Los fragmentos de código son ejemplos: adaptalos a tu estilo.

---

# Parte A: Swagger

## Por qué hoy no hay Swagger

El proyecto ya tiene `AddOpenApi()` y `MapOpenApi()`. Esto genera un **documento** OpenAPI en `/openapi/v1.json`: un JSON que describe todos los endpoints. Lo que **no** tiene es la **interfaz visual** (la página de Swagger).

Desde .NET 9, Microsoft sacó Swagger de la plantilla. Ahora el documento lo genera .NET y la interfaz la elegís vos.

## A1: instalar la interfaz

```bash
dotnet add package Swashbuckle.AspNetCore.SwaggerUI
```

**Por qué solo `SwaggerUI` y no `Swashbuckle.AspNetCore` completo:** el paquete completo también genera su propio documento, y ya tenés uno. Solo necesitás la parte visual.

## A2: avisarle a OpenAPI que la API usa JWT

Arriba de `Program.cs`:

```csharp
using Microsoft.OpenApi;
```

Y reemplazá `builder.Services.AddOpenApi();` por:

```csharp
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Pegá solo el token, sin 'Bearer '."
        };
        document.Security = [new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        }];
        return Task.CompletedTask;
    });
});
```

**Por qué:** un *document transformer* es una función que modifica el documento OpenAPI antes de servirlo. Acá le agrega el esquema de seguridad "Bearer". Gracias a eso, Swagger muestra el botón **Authorize** y manda el header `Authorization: Bearer <token>` en cada request.

> Si `IOpenApiSecurityScheme` u `OpenApiSecuritySchemeReference` no te compilan, revisá que estés en `Microsoft.AspNetCore.OpenApi` 10.x. En .NET 10 la librería `Microsoft.OpenApi` pasó a la versión 2, y esos nombres cambiaron respecto de los tutoriales viejos (`OpenApiReference`).

## A3: mostrar la interfaz, solo en desarrollo

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "D&D API"));
}
```

**Por qué solo en desarrollo:** en producción no conviene publicar el mapa completo de tu API.

## A4: probar

1. Corré la app y abrí `http://localhost:5219/swagger`.
2. Tienen que aparecer los endpoints de `Auth` y de `Principal`.
3. Ejecutá `POST /Auth/login` y copiá el `token`.
4. Tocá **Authorize**, pegá **solo el token** y confirmá.
5. Ejecutá `GET /Auth/me`: tiene que devolver 200. Sin el token devuelve 401.

> Esto ya está probado en una copia del proyecto: compila y muestra los 5 endpoints con el botón Authorize.

Cuando termines la Parte B, el `SpellsController` va a aparecer solo en Swagger: no hay que configurar nada más.

---

# Parte B: Hechizos

Esta guía es para que lo hagas vos, paso a paso. Cada paso explica **qué** hacer y **por qué**. Los fragmentos de código son ejemplos orientativos: adaptalos a tu estilo.

---

## Paso 0: crear una branch

```bash
git checkout main
git pull
git checkout -b feature/spells
```

**Por qué:** así `main` queda siempre estable, y la feature entra por un PR que podés revisar.

---

## Paso 1: meter el JSON en el proyecto

1. Copiá `All-spells-ES.json` a `D&DProyect/Data/Seed/All-spells-ES.json`.
2. En el `.csproj`, indicá que el archivo se copie a la carpeta de salida:

```xml
<ItemGroup>
  <None Update="Data\Seed\All-spells-ES.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

**Por qué:** cuando la app corre, lee los archivos desde `bin/...`, no desde la carpeta del código. Sin esto, el seeder no encuentra el JSON.

---

## Paso 2: entender el JSON antes de modelar

Estos son los campos que importan:

| Campo JSON | Ejemplo | Qué es |
|---|---|---|
| `name` | `"Air Bubble"` | Nombre (queda en inglés) |
| `source`, `page` | `"PHB"`, `22` | Libro y página |
| `level` | `0`–`9` | Nivel (0 = truco) |
| `school` | `"V"` | Código de escuela |
| `time` | `[{ "number": 1, "unit": "action", "condition": "..." }]` | Tiempo de lanzamiento (lista) |
| `range` | `{ "type": "point", "distance": { "type": "feet", "amount": 60 } }` | Alcance |
| `components` | `{ "v": true, "s": true, "m": "..." }` | Componentes. Ojo: **`m` puede ser un texto o un objeto** `{ text, cost, consume }` |
| `duration` | `[{ "type": "timed", "duration": { "type": "hour", "amount": 24 }, "concentration": true }]` | Duración (lista) |
| `entries` | lista de textos, o de objetos `{type:"list"...}` y `{type:"table"...}` | Descripción en español |
| `entriesHigherLevel` | igual que `entries` | "A niveles superiores" |
| `damageInflict` | `["fire"]` | Tipos de daño |
| `savingThrow` | `["dexterity"]` | Tiradas de salvación |
| `conditionInflict` | `["blinded"]` | Condiciones que causa |
| `meta.ritual` | `true` | Si es ritual |
| `srd` | `true`, o un texto | **A veces es bool y a veces string** |

**Por qué importa:** los campos que pueden tener dos tipos (`components.m` y `srd`) son la trampa principal. Si los declarás como `string`, la deserialización falla.

---

## Paso 3: crear las entidades (carpeta `Domain/`)

Te recomiendo empezar con esto:

```csharp
public class School
{
    public int Id { get; set; }
    public string Code { get; set; } = "";   // "V"
    public string Name { get; set; } = "";   // "Evocación"
}

public class Spell
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Source { get; set; } = "";
    public int Page { get; set; }
    public int Level { get; set; }

    public int SchoolId { get; set; }
    public School School { get; set; } = null!;

    // Tiempo de lanzamiento (se toma el primero de la lista: en la práctica hay uno solo)
    public int CastingTimeNumber { get; set; }
    public string CastingTimeUnit { get; set; } = "";      // action, bonus, reaction, minute, hour
    public string? CastingTimeCondition { get; set; }      // solo para reacciones

    // Alcance
    public string RangeType { get; set; } = "";            // point, cone, line, radius, special...
    public string? RangeUnit { get; set; }                 // feet, miles, self, touch, sight, unlimited
    public int? RangeAmount { get; set; }

    // Componentes
    public bool Verbal { get; set; }
    public bool Somatic { get; set; }
    public bool Material { get; set; }
    public string? MaterialText { get; set; }
    public int? MaterialCost { get; set; }                 // en piezas de cobre, como viene en el JSON
    public bool MaterialConsumed { get; set; }

    public bool IsRitual { get; set; }
    public bool IsSrd { get; set; }

    // Descripción: se guarda el JSON tal cual
    public string DescriptionJson { get; set; } = "[]";
    public string? HigherLevelsJson { get; set; }

    public ICollection<SpellDuration> Durations { get; set; } = new List<SpellDuration>();
    public ICollection<DamageType> DamageTypes { get; set; } = new List<DamageType>();
    // Más adelante: Conditions, SavingThrows, Classes
}

public class SpellDuration
{
    public int Id { get; set; }
    public int SpellId { get; set; }
    public string Type { get; set; } = "";       // timed, instant, permanent, special
    public string? Unit { get; set; }            // round, minute, hour, day
    public int? Amount { get; set; }
    public bool Concentration { get; set; }
}

public class DamageType
{
    public int Id { get; set; }
    public string Code { get; set; } = "";       // fire
    public string Name { get; set; } = "";       // Fuego
    public ICollection<Spell> Spells { get; set; } = new List<Spell>();
}
```

**Por qué esta forma:**
- **`School` va en una tabla aparte** y no como texto en `Spell`: así el nombre en español está en un solo lugar y podés filtrar por escuela con una FK.
- **`SpellDuration` es una tabla 1‑N**, porque `duration` es una lista en el JSON. Un hechizo puede tener más de una duración.
- **`DamageType` es N‑M:** un hechizo puede hacer varios tipos de daño, y un tipo de daño aparece en muchos hechizos. Como pusiste `ICollection` en los dos lados, **EF crea solo la tabla intermedia** (`DamageTypeSpell`), sin que tengas que escribir esa clase.
- **La descripción se guarda como JSON** y no en tablas, porque tiene listas y tablas anidadas. Normalizar eso da mucho trabajo y no te sirve para nada: nadie filtra por "la tercera fila de la tabla de la descripción". El front ya sabe mostrar ese formato.

Cuando esto funcione, `Conditions` y `SavingThrows` se agregan igual que `DamageType`.

---

## Paso 4: configurar el `ApplicationDbContext`

1. Agregá los `DbSet`:

```csharp
public DbSet<Spell> Spells { get; set; }
public DbSet<School> Schools { get; set; }
public DbSet<DamageType> DamageTypes { get; set; }
```

2. En `OnModelCreating`, agregá:

```csharp
modelBuilder.Entity<Spell>(spell =>
{
    spell.Property(s => s.Name).HasMaxLength(100);
    spell.Property(s => s.Source).HasMaxLength(20);
    spell.HasIndex(s => new { s.Name, s.Source }).IsUnique();
    spell.HasIndex(s => s.Level);
});

modelBuilder.Entity<School>().HasData(
    new School { Id = 1, Code = "A", Name = "Abjuración" },
    new School { Id = 2, Code = "C", Name = "Conjuración" },
    new School { Id = 3, Code = "D", Name = "Adivinación" },
    new School { Id = 4, Code = "E", Name = "Encantamiento" },
    new School { Id = 5, Code = "V", Name = "Evocación" },
    new School { Id = 6, Code = "I", Name = "Ilusión" },
    new School { Id = 7, Code = "N", Name = "Nigromancia" },
    new School { Id = 8, Code = "T", Name = "Transmutación" }
);
```

**Por qué:**
- **Índice único en `(Name, Source)`:** evita cargar el mismo hechizo dos veces si el seeder corre de más.
- **Índice en `Level`:** "dame los hechizos de nivel 3" va a ser un filtro muy común.
- **`HasData` para las escuelas:** son fijas y van en la migración, así existen antes de que corra el seeder. Los tipos de daño podés hacerlos igual: son 13 (fire, cold, acid...).

---

## Paso 5: la migración

```bash
dotnet ef migrations add AddSpells
```

**Antes de aplicarla**, abrí el archivo que generó y revisalo. Fijate que cree `Spells`, `Schools`, `SpellDurations`, `DamageTypes` y `DamageTypeSpell`, y que inserte las 8 escuelas. Después:

```bash
dotnet ef database update
```

**Por qué revisarla:** EF a veces interpreta algo distinto de lo que querías, como una FK mal puesta o un `nvarchar(max)` donde esperabas un largo fijo. Es más fácil corregirlo antes de aplicarla.

---

## Paso 6: clases para leer el JSON (carpeta `Data/Seed/`)

Necesitás clases que tengan **la forma del JSON**, que no es la misma que tienen tus entidades:

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

public class SpellJson
{
    public string Name { get; set; } = "";
    public string Source { get; set; } = "";
    public int Page { get; set; }
    public int Level { get; set; }
    public string School { get; set; } = "";
    public List<TimeJson> Time { get; set; } = new();
    public RangeJson Range { get; set; } = new();
    public ComponentsJson Components { get; set; } = new();
    public List<DurationJson> Duration { get; set; } = new();
    public JsonElement Entries { get; set; }
    public JsonElement? EntriesHigherLevel { get; set; }
    public List<string>? DamageInflict { get; set; }
    public MetaJson? Meta { get; set; }
    public JsonElement? Srd { get; set; }          // bool o string
}

public class TimeJson { public int Number { get; set; } public string Unit { get; set; } = ""; public string? Condition { get; set; } }
public class RangeJson { public string Type { get; set; } = ""; public DistanceJson? Distance { get; set; } }
public class DistanceJson { public string Type { get; set; } = ""; public int? Amount { get; set; } }
public class ComponentsJson { public bool V { get; set; } public bool S { get; set; } public JsonElement? M { get; set; } }  // string u objeto
public class DurationJson
{
    public string Type { get; set; } = "";
    public DistanceJson? Duration { get; set; }    // misma forma: { type, amount }
    public bool Concentration { get; set; }
}
public class MetaJson { public bool Ritual { get; set; } }
```

Para leer el archivo:

```csharp
var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var spells = JsonSerializer.Deserialize<List<SpellJson>>(File.ReadAllText(path), options)!;
```

**Por qué `JsonElement`:** sirve para los campos que pueden tener más de un tipo. Después preguntás de qué tipo es cada uno:

```csharp
if (json.Components.M is { } m)
{
    if (m.ValueKind == JsonValueKind.String) materialText = m.GetString();
    else if (m.ValueKind == JsonValueKind.Object)
    {
        materialText = m.GetProperty("text").GetString();
        if (m.TryGetProperty("cost", out var cost)) materialCost = cost.GetInt32();
        if (m.TryGetProperty("consume", out var consume)) materialConsumed = consume.ValueKind == JsonValueKind.True;
    }
}
```

`Entries` también es un `JsonElement`. Para guardarlo usás `entries.GetRawText()`, que te devuelve el JSON crudo como string.

> Nota: acá usás `System.Text.Json` (viene con .NET) solo para leer el archivo. Que los controllers usen Newtonsoft no es un problema: son independientes.

---

## Paso 7: el seeder

Creá una clase `SpellSeeder` en `Data/Seed/` con un método `SeedAsync(ApplicationDbContext db, string path)` que haga esto:

1. **Si ya hay hechizos, sale:** `if (await db.Spells.AnyAsync()) return;`
2. Lee y deserializa el JSON (paso 6).
3. Carga en diccionarios las escuelas y los tipos de daño de la DB: `Code → entidad`.
4. Por cada `SpellJson` arma un `Spell`, con sus `Durations` y sus `DamageTypes`, y lo agrega a una lista.
5. Llama a `db.Spells.AddRange(lista)` y a `await db.SaveChangesAsync()` **una sola vez** al final.

Y lo llamás desde `Program.cs`, después de `builder.Build()`:

```csharp
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "All-spells-ES.json");
    await SpellSeeder.SeedAsync(db, path);
}
```

**Por qué así:**
- **El chequeo `AnyAsync`** hace que el seeder se pueda correr siempre (es *idempotente*): la primera vez carga y las demás no hace nada.
- **Un solo `SaveChanges`:** si lo llamás por cada hechizo son 525 viajes a la base y tarda mucho. Con uno solo, además, si algo falla no queda nada cargado a medias.
- **`CreateScope`:** el `DbContext` está registrado como *scoped*, o sea que vive lo que dura un request. Al arrancar la app no hay ningún request, así que tenés que crear un scope a mano.
- **Diccionarios de escuelas y tipos de daño:** así no hacés una consulta a la base por cada hechizo.

---

## Lo que muestra el front hoy (según la captura)

- **Lista (izquierda):** el nombre y debajo "Nivel X - Escuela". El nivel 0 se muestra como **"Truco"**. Esto coincide con `SpellListItemDTO`.
- **Filtros:**
  - Búsqueda por nombre.
  - Nivel: "Truco (Nivel 0)" y del 1 al 9.
  - Escuela: las 8, en español.
  - Orden: "Nombre" o "Nivel".
  - Todo esto lo cubre `GET /spells?name=&level=&school=&sort=name|level`.
  - Para la escuela, recibí el **código** (`V`) o el Id. No conviene recibir el nombre, porque los acentos complican la comparación.
  - Si querés que el front no tenga la lista de escuelas escrita a mano, sumá un `GET /schools`.
- **El contador "525 / 525":** el front lo calcula con lo que recibe de la API. No hace falta un endpoint para eso.
- **Detalle:** Nivel, Escuela, Tiempo de casteo, Rango, Componentes, Duración, la descripción y "En niveles superiores". Coincide con `SpellDetailDTO`.
- **Lo que hoy se ve mal en el front y la API puede resolver:**
  - Muestra valores en inglés y sin formato: `1 reaction`, `self`, `timed`. El `SpellFormatter` debería devolver `1 reacción`, `Personal` y `1 minuto`.
  - Las descripciones traen etiquetas de 5etools como `{@damage 1d6}` y `{@scaledamage 1d6|1-9|1d6}`. El front ya convierte `{@damage}` en el chip del dado, pero `{@scaledamage}` se muestra crudo.
  - **Recomendación:** guardá las etiquetas tal cual en la base y no las limpies en la API. Así el front decide cómo dibujarlas. Lo que sí conviene es avisarle a la persona del front que le falta soportar `{@scaledamage}`.
- **Botón "+ Crear hechizo":** a futuro va a hacer falta un `POST /spells`. Probablemente con `[Authorize(Roles = "Admin")]`, o con un campo `CreatedByUserId` si cada usuario puede crear hechizos propios ("homebrew"). Por ahora no hace falta.

## Paso 8: DTOs de respuesta

```csharp
public class SpellListItemDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Level { get; set; }
    public string School { get; set; } = "";
}
// Para que el front muestre "Truco": puede hacerlo él con level == 0,
// o podés agregar un campo LevelText ("Truco", "Nivel 1"...).

public class SpellDetailDTO : SpellListItemDTO
{
    public string CastingTime { get; set; } = "";   // "1 acción"
    public string Range { get; set; } = "";         // "60 pies"
    public string Components { get; set; } = "";    // "V, S, M (una pluma)"
    public string Duration { get; set; } = "";      // "Concentración, hasta 1 minuto"
    public bool Concentration { get; set; }
    public bool Ritual { get; set; }
    public JToken Description { get; set; } = null!;     // JToken.Parse(spell.DescriptionJson)
    public JToken? HigherLevels { get; set; }
}
```

**Por qué hay dos DTOs:** la lista se pide entera y tiene 525 hechizos. Si mandás las descripciones en cada uno, la respuesta pesa más o menos 1 MB, que es lo que pesa el JSON hoy. Con la versión liviana, el front muestra la lista rápido y pide el detalle solo del hechizo que abre el usuario.

**Por qué `JToken`:** si devolvés `DescriptionJson` como string, el front recibe un texto con el JSON adentro y tiene que parsearlo de nuevo. Con `JToken.Parse(...)`, Newtonsoft lo manda como JSON real, igual que en el archivo que usa el front ahora.

**Formatear los textos:** armá una clase estática `SpellFormatter` con diccionarios de traducción, por ejemplo:

```csharp
static readonly Dictionary<string, string> Units = new()
{
    ["action"] = "acción", ["bonus"] = "acción adicional", ["reaction"] = "reacción",
    ["minute"] = "minuto", ["hour"] = "hora", ["feet"] = "pies", ["miles"] = "millas",
    ["self"] = "Personal", ["touch"] = "Toque", ["sight"] = "A la vista", ["unlimited"] = "Ilimitado",
};
```

---

## Paso 9: repositorio, servicio y controller

Seguí el mismo patrón que ya tenés con `User`:

- **`SpellRepository`**:
  - `GetAll(int? level, string? school, string? name)` usa `AsNoTracking()` e `Include(s => s.School)`.
  - `GetById(int id)` incluye además `Durations` y `DamageTypes`.
- **`ISpellService` / `SpellService`**: convierte las entidades en DTOs usando el formatter.
- **`SpellsController`**, con `[Route("spells")]`:
  - `GET /spells?level=3&school=V&name=fire&sort=level` devuelve `List<SpellListItemDTO>`. Por defecto se ordena por nombre.
  - `GET /spells/{id}` devuelve `SpellDetailDTO`, o 404 si no existe.
- Registrá los servicios en `Program.cs` con `AddScoped`, igual que `UserServices`.

**Por qué `AsNoTracking`:** son lecturas, no vas a modificar nada. EF deja de "vigilar" las entidades y la consulta es más rápida y usa menos memoria.

**¿Hace falta login para ver los hechizos?** Es decisión tuya. Si los hechizos son públicos (como hoy en el front), poné `[AllowAnonymous]` en el controller. Si querés que solo usuarios logueados los vean, poné `[Authorize]`.

---

## Paso 10: probar

1. Corré la app y fijate en la base: `SELECT COUNT(*) FROM Spells` tiene que dar **525**.
2. Pará la app y volvé a correrla. Tiene que seguir en 525: si da más, el chequeo del seeder no está funcionando.
3. Probá los endpoints en `D&DProyect.http`:

```http
### Lista
GET {{host}}/spells?level=2

### Detalle
GET {{host}}/spells/1
```

4. Compará el detalle de "Air Bubble" con lo que muestra hoy la página del front.

---

## Errores típicos

| Error | Causa | Solución |
|---|---|---|
| `The JSON value could not be converted to System.String` | `components.m` o `srd` declarados como `string` | Usá `JsonElement?` |
| `FileNotFoundException` en el seeder | Falta `CopyToOutputDirectory` | Revisá el paso 1 |
| `Cannot insert duplicate key ... IX_Spells_Name_Source` | El seeder corrió dos veces sin el chequeo | Agregá `AnyAsync()` al principio |
| `FOREIGN KEY constraint ... SchoolId` | El código de escuela no está en la base | ¿Aplicaste la migración con `HasData`? |
| La descripción le llega al front como `"[\"Creas...\"]"` | Devolviste el string en lugar de `JToken` | Usá `JToken.Parse(...)` |

## Para más adelante (visto en el menú del front)

"Estadísticas → Tirar estadísticas / Compra de puntos" va a servir para crear personajes. La compra de puntos (point buy) conviene validarla también en el backend: que el total no pase de 27 puntos y que cada característica esté entre 8 y 15. Así no se puede hacer trampa mandando el JSON a mano. Lo vemos cuando lleguemos a personajes.

Cuando lo tengas, abrí el PR y te lo reviso.
