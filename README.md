# CrossApp
Проєкт з крос-платформного програмування.

Предметна область: (a) Склад. Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення). Призначення: облік залишків товарів по партіях.

## Структура рішення (Solution)
* `CrossApp.sln` — головний файл рішення.
* `src/Core/` — бібліотека класів (`Core`), що містить бізнес-логику, моделі та збір інформації про середовище
  * `Core/Dto/` — record-типи формату даних 
  * `Core/Domain/` — доменні сутності з поведінкою та інваріантами 
  * `Core/Storage/` — реалізації сховищ даних 
* `src/Cli/` — консольний клієнт (`Cli`), що відповідає виключно за взаємодію з користувачем і форматування виводу

## Команди для збірки та запуску
* **Збірка всього рішення:**
 
  dotnet build

* **Запуск консольного застосунку:**
  
  dotnet run --project src/Cli

* **Запуск у форматі JSON:**

  dotnet run --project src/Cli --json
 

## Публікація (Publish)
* **Self-contained збірка (.NET Runtime):**

  dotnet publish src/Cli -c Release -r win-x64 --self-contained true
  
* **Framework-dependent збірка ( .NET 10 Runtime):**

  dotnet publish src/Cli -c Release -r win-x64 --self-contained false
 

## Порівняння режимів публікації та RID
| RID       | Режим (--self-contained) | Приблизний розмір | Потрібен встановлений runtime |
| :---      | :---                     | :---              | :---                          |
| `win-x64` | `self-contained`         | ~70-80 МБ         | ні                            |
| `win-x64` | `framework-dependent`    | ~3-5 МБ           | так (.NET 10)                 |


# 4: Доменна модель (Склад творчих товарів)

## Інваріанти доменної сутності Product:
1. **Обов'язковий ідентифікатор та SKU:** `Id` та `Sku` не можуть бути порожніми або складатися з пробілів.
2. **Невід'ємна кількість при створенні:** Початковий залишок (`Quantity`) не може бути меншим за 0.
3. **Заборона перевитрати (контроль стану):** Операція видачі (`Issue`) неможлива, якщо кількість для видачі перевищує поточний залишок на складі.
4. **Коректність операцій приходу/видачі:** Кількість товару для приходу чи видачі має бути строго більшою за нуль.

# Лабораторна робота 5

## Архітектура та компоненти системи

* **Абстракція (Контракт):** 
  * `ICatalogStore` — інтерфейс, який визначає контракт взаємодії зі сховищем товарів (CRUD операції та пошук).
* **Реалізації сховища:**
  * `InMemoryCatalogStore` — реалізація на базі словника `Dictionary`. Зберігає дані виключно в оперативній пам'яті під час виконання програми.
  * `FileCatalogStore` — персистентна реалізація, яка зберігає стан системи у файл `catalog.json`, використовуючи мапінг доменних сутностей у DTO.
  * `CachingCatalogStore` — кешуючий декоратор, що обгортає базове сховище для оптимізації зчитування (додаткове завдання).
* **Сервісний шар:** 
  * `CatalogService` — містить високорівневу бізнес-логіку складу. Залежить виключно від інтерфейсу `ICatalogStore`, отримуючи його через конструктор (Dependency Injection).

## Режими запуску (Composition Root)
Вибір конкретної реалізації сховища здійснюється у точці входу за допомогою аргументів CLI:
* `dotnet run --project src/Cli` — запуск зі сховищем у пам'яті.
* `dotnet run --project src/Cli -- --file` — запуск із файловим сховищем.
* `dotnet run --project src/Cli -- --file --cache` — запуск із файловим сховищем та декоратором кешування.

# Лабораторна робота 6. Доменні події, делегати Action/Func, лямбди

## 1. Події у домені
У моєму домені (каталог товарів для творчості та писанкарства) подіями вважаються такі зміни стану: додавання нового товару (`Added`), надходження товару на склад (`Received`), видача товару (`Issued`) та видалення з каталогу (`Removed`). Саме ці зміни є подіями, оскільки вони фіксують фактичну зміну кількості запасів, про яку потрібно сповіщати інші компоненти системи (наприклад, для оновлення залишків на вітрині чи запису в журнал аудиту), не порушуючи при цьому ізоляцію доменного шару.

## 2. Оголошення події та підняття (Core)

// Оголошення події
"public event EventHandler<CatalogChangedEventArgs>? Changed;

// Метод для безпечного підняття події
private void OnChanged(Product p, CatalogChangeKind kind, int delta) =>
    Changed?.Invoke(this, new CatalogChangedEventArgs(p.Id, kind, delta, p.Quantity));"


    # Лабораторна робота №7: Звіти через LINQ

## Відкладене виконання LINQ (Deferred Execution)
У  демонстрації відкладеного виконання два виклики `query.Count()` дають різні числа (3 і 4). Це відбувається тому, що метод `Where` не виконує пошук одразу в момент оголошення, а лише створює "дерево виразів" (правило). 
Виконання запиту відбувається в момент виклику агрегатної функції `Count()`. Оскільки між першим і другим викликом `Count()`  додали новий товар ("Скоба") у вихідний список `sourceList`, повторний виклик `Count()` заново пройшовся по зміненій колекції і врахував новий товар. Натомість метод `.ToList()` матеріалізує запит у пам'яті: він створює знімок `snapshot`, тому подальше очищення `sourceList.Clear()` на нього вже не впливає.

## Додаткове завдання 3: Порівняння синтаксисів
(`ByUnitQuerySyntax`) був реалізований за допомогою синтаксису запитів (`from ... group ... into ...`).
* **Методний синтаксис** (`source.GroupBy(...).Select(...)`) читається зліва направо і є більш звичним та компактним для ланцюжків простих фільтрацій (`Where`).
* **Синтаксис запитів**, навпаки, значно краще підходить для операцій групування. Конструкція `group ... into g` робить код набагато читабельнішим, бо вона візуально нагадує SQL. Змінна групи `g` явно виділена, що робить подальшу проєкцію `.Select(new GroupSummary(g.Key, g.Count()...))` інтуїтивно зрозумілою порівняно з "лямбдою в лямбді" у методному синтаксисі.*/

# Лабораторна робота №8: async/await, скасування, доменні винятки, unit-тести Core

## Запуск юніт-тестів

# Запуск усіх 8 тестів проєкту Core.Tests
dotnet test

# Запуск конкретного тесту
dotnet test --filter "Name~ImportAsync_WhenAlreadyCancelled_Throws"

## Лабораторна робота 9: Конфігурація та Секрети

### Профілі
- **Development** (`appsettings.Development.json`): Детальне логування (`MinimumLevel: Debug`).
- **Production** (`appsettings.json`): Базове логування (`MinimumLevel: Information`).

### Таблиця ключів конфігурації
| Ключ конфігурації | Змінна середовища (Bash) | Змінна середовища (PowerShell) |
| :--- | :--- | :--- |
| `Storage:DataPath` | `CROSSAPP_Storage__DataPath` | `$env:CROSSAPP_Storage__DataPath` |
| `Storage:FileName` | `CROSSAPP_Storage__FileName` | `$env:CROSSAPP_Storage__FileName` |
| `Logging:MinimumLevel`| `CROSSAPP_Logging__MinimumLevel` | `$env:CROSSAPP_Logging__MinimumLevel`|
| `Integration:ApiKey` | `CROSSAPP_Integration__ApiKey` | `$env:CROSSAPP_Integration__ApiKey` |
| *(спадкова змінна)* | `CROSSAPP_DATA_PATH` | `$env:CROSSAPP_DATA_PATH` |


**PowerShell (Windows):**
`$env:CROSSAPP_DATA_PATH="C:\Users\st\data"
dotnet run --project src/Cli -- export`

**cmd **
set CROSSAPP_DATA_PATH=C:\custom_data
dotnet run --project src/Cli -- export

## Лабораторна робота 10: Minimal API

Запуск API:
`dotnet run --project src/Api`
API працює на порту 5080. Документація OpenAPI (Scalar UI) доступна за адресою http://localhost:5080/scalar/v1 (тільки в середовищі Development).

### Таблиця маршрутів
| Метод  | Шлях                  | Тіло запиту (JSON) | Коди відповідей         |
| ------ | --------------------- | ------------------ | ----------------------- |
| GET    | `/api/products`       | -                  | 200 OK                  |
| GET    | `/api/products/{id}`  | -                  | 200 OK, 404 Not Found   |
| POST   | `/api/products`       | SaveProductRequest | 201 Created, 400 Bad Req|
| PUT    | `/api/products/{id}`  | SaveProductRequest | 200 OK, 404, 400        |
| DELETE | `/api/products/{id}`  | -                  | 204 No Content, 404     |

### Приклади використання (cURL)

**POST (Створення валідного запису):**
```bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
-d "{\"sku\":\"PYS-001\",\"name\":\"Писачок мідний (тонкий)\",\"unit\":\"шт\",\"quantity\":15}"
```
**POST (Помилка валідації 400 Bad Request):**
```bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
-d "{\"sku\":\"\",\"name\":\"X\",\"unit\":\"\",\"quantity\":-1}" 
```

**POST (Помилка парсингу JSON 400 Bad Request):**
```bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
-d "{\"sku\":\"DYE-005\",\"name\":\"Барвник (чорний)\",\"unit\":\"упаковка\",\"quantity\":\"abc\"}"
```

**POST (Бізнес-помилка домену 409 Conflict):**
```Bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
-d "{\"sku\":\"PYS-002\",\"name\":\"Писачок латунний\",\"unit\":\"шт\",\"quantity\":-5}"
```

**GET (Отримання списку з пагінацією та пошуком 200 OK):**
```Bash
curl -i -X GET "http://localhost:5080/api/products?page=1&pageSize=10&search=PYS"
```

**GET (Отримання запису за ID 200 OK):**
```Bash
curl -i -X GET http://localhost:5080/api/products/{id}
```

**PUT (Оновлення запису 200 OK):**
```Bash
curl -i -X PUT http://localhost:5080/api/products/{id} -H "Content-Type: application/json" \
-d "{\"sku\":\"PYS-001\",\"name\":\"Писачок мідний (професійний, точена латунь)\",\"unit\":\"шт\",\"quantity\":20}"
```

**DELETE (Видалення запису 204 No Content):**
```Bash
curl -i -X DELETE http://localhost:5080/api/products/{id}
```
**Тестування та збірка**
Запуск тестів:

```Bash
dotnet test
dotnet build
```

---

# Lab 11: EF Core + SQLite (Міграції та постійне сховище)

## Конфігурація БД
Рядок підключення задається у `src/Api/appsettings.json` через ключ `ConnectionStrings:AppDb` (за замовчуванням `Data Source=data/app.db`). 
Відносний шлях автоматично прив'язується до `ContentRootPath`.

## Команди міграцій EF Core

**Створення нової міграції:**
```bash
dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api
```

**Застосування міграцій (створення/оновлення таблиць БД):**
```bash
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
**Скидання бази даних (видалення БД та повторне накатування міграцій)**
```bash
dotnet ef database drop --force --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```



## Лабораторна робота 12: Blazor-клієнт (`src/Web`)

### Архітектура та режим виконання
- **Режим відтворення:** `Blazor Web App` у режимі **Interactive Server** (`@rendermode InteractiveServer`).
- **Де виконується код:** Увесь C#-код компонентів і виклики `ProductsApiClient` виконуються на сервері `src/Web`, а оновлення DOM передаються у браузер через з'єднання **SignalR**.
- **Ізоляція шарів:** Проєкт `src/Web` не посилається на `src/Infrastructure` і не має прямого доступу до SQLite — уся робота з даними відбувається виключно через HTTP-контракт `src/Api`.
- **CORS:** У `src/Api` налаштовано політику CORS (`Cors:WebOrigin`), яка необхідна для браузерних клієнтів (зокрема Blazor WebAssembly) при зверненні з іншого origin, хоча для server-to-server запитів режиму `InteractiveServer` браузерні обмеження CORS не застосовуються.

### Ключі конфігурації
- **`src/Web/appsettings.json`:**
  ```json
  "Api": {
    "BaseUrl": "http://localhost:5080"
  } 
  ```
  **`src/Api/appsettings.json`:**

```json
"Cors": {
  "WebOrigin": "http://localhost:5090"
}
```

### Бекенд API (порт 5080):

```Bash
dotnet run --project src/Api --urls http://localhost:5080
```
### Термінал 2 — Фронтенд Blazor Web (порт 5090):

``` Bash
dotnet run --project src/Web --urls http://localhost:5090

```

## Архітектура та напрямок залежностей

Рішення побудоване за принципом чистої шаруватої архітектури, де всі залежності спрямовані всередину — до доменного ядра `Core`:

```text
Core            -> не залежить від інших проєктів рішення та NuGet-пакетів
Infrastructure  -> Core (EF Core, AppDbContext, міграції SQLite, EfCatalogStore)
Api             -> Core, Infrastructure (Minimal API, DTO, мапінг, ProblemDetails, DI)
Cli             -> Core
Web             -> лише HTTP-контракт Api (без посилання на Api як проєкт)
Core.Tests      -> Core
Api.Tests       -> Api, Core, Infrastructure
```

## Міграції бази даних (EF Core)
Оскільки AppDbContext та міграції винесені у проєкт src/Infrastructure, усі команди міграцій виконуються із зазначенням обох проєктів:

```bash
dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

### Версіонування API (`/api/v1/...`)
Усі ендпоінти каталогу розміщені під префіксом `/api/v1/products`. У разі внесення несумісних змін до контракту DTO або правил валідації (breaking changes) нова версія розгортається паралельно за маршрутом `/api/v2/...`, тоді як `v1` продовжує підтримуватися без змін протягом перехідного періоду (зі сповіщенням клієнтів через заголовок `Deprecation` / `Sunset`) до повної міграції клієнтських застосунків (`Web`).

## Запуск у Docker

<!-- 6!!! (лаб. 14)  -->

З кореня репозиторію зберіть образи та запустіть API і Web:

```bash
docker compose up --build -d
```

Compose автоматично читає значення з `.env`. У репозиторії є шаблон `.env.example`; за потреби створіть локальний `.env` на його основі (він ігнорується Git):

```powershell
Copy-Item .env.example .env
```

За замовчуванням API буде доступне за адресою <http://localhost:8080>, а Web — <http://localhost:5090>. Файл `.env` дає змогу змінити `API_PORT`, `WEB_PORT` і `DB_NAME` без редагування коду чи Compose-файла.

Переглянути логи та стан сервісів:

```bash
docker compose logs -f api web
docker compose ps
```

Зупинити сервіси можна командою `docker compose down`. База SQLite зберігається в іменованому томі `apidata` після зупинки. Щоб видалити також дані БД, виконайте `docker compose down -v`.

API з хоста доступне за адресами:

- Health check: `http://localhost:${API_PORT}/health` (за замовчуванням <http://localhost:8080/health>)
- Товари: `http://localhost:${API_PORT}/api/v1/products` (за замовчуванням <http://localhost:8080/api/v1/products>)

Scalar/OpenAPI доступні лише в середовищі `Development`; контейнер запускається в `Production`, тому документація там не публікується.

Якщо порт зайнятий, змініть `API_PORT` або `WEB_PORT` у `.env`. Усередині Compose Web звертається до API за адресою `http://api:8080`; API отримує адресу UI через `Cors__WebOrigin`.

Під час старту API викликає `Database.Migrate()` у `Program.cs`, тому EF Core автоматично застосовує міграції в усіх середовищах, зокрема в контейнерному `Production`.

