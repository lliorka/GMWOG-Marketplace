# GMWOG || GG.MOW || WONGG — онлайн-маркетплейс

Учебный проект: **база данных (3НФ) + REST API + WPF-приложение**.

| Часть | Технологии |
|---|---|
| БД | MS SQL Server, скрипт `Database/marketplace.sql` |
| API | ASP.NET Core 8 Web API, EF Core 8, JWT, Swagger |
| Клиент | WPF (.NET 8) |
| Общий код | `Marketplace.Shared` — DTO, enum'ы и бизнес-правила, общие для API и WPF |

---

## Быстрый запуск

1. **БД.** Откройте `Database/marketplace.sql` в SSMS и выполните (F5).
   Скрипт **пересоздаёт** базу `MarketplaceDB` и заполняет её тестовыми данными.
2. **Строка подключения.** Проверьте `Marketplace.Api/appsettings.json` → `ConnectionStrings:Marketplace`.
   По умолчанию `Server=localhost` и Windows-аутентификация. Для SQL Express: `Server=localhost\\SQLEXPRESS`.
3. **JWT-ключ.** Перед запуском задайте переменную среды `Jwt__Key` случайным значением длиной не менее 32 символов. Встроенное значение-заглушка намеренно останавливает запуск API, пока ключ не задан.
4. **Запуск.** Откройте `Marketplace.sln` в Visual Studio 2022 →
   ПКМ по решению → *Настроить запускаемые проекты* → *Несколько запускаемых проектов* →
   `Marketplace.Api` и `Marketplace.Wpf` = «Запуск» (API — первым). F5.
4. API поднимется на `http://localhost:5000`, Swagger — `http://localhost:5000/swagger`.
   Адрес API в клиенте — константа `ApiClient.BaseUrl`.

**Тестовые аккаунты:** `admin` / `admin123` (администратор), `user` / `user123` (пользователь).

---

## Структура решения

```
GMWOG/
├── Database/
│   └── marketplace.sql          — таблицы, ограничения, представления, тестовые данные
├── Marketplace.Shared/          — общая библиотека
│   ├── Dtos/                    — объекты запросов/ответов API
│   ├── Enums.cs                 — статусы заказа, способы доставки, роли
│   └── MarketplaceRules.cs      — правило «доставка только от 600 ₽», названия статусов
├── Marketplace.Api/
│   ├── Controllers/             — тонкие контроллеры: только HTTP и права доступа
│   ├── Services/                — вся бизнес-логика (заказы, корзина, хеширование, JWT…)
│   ├── Models/Entities.cs       — сущности EF Core = таблицы БД
│   ├── Data/MarketplaceContext.cs
│   └── Middleware/              — единая обработка ошибок → { "message": "..." }
└── Marketplace.Wpf/
    ├── Services/                — ApiClient (все запросы), Session, Navigator, ImageStorage
    ├── Pages/                   — каталог, товар, корзина, избранное, оформление, заказы, вход
    ├── Views/                   — вкладки админки (UserControl)
    ├── Windows/                 — окно редактирования товара, диалог ввода
    └── Images/                  — фото товаров (в БД — только имя файла)
```

Слои: **WPF → HTTP → Controller → Service → EF Core → SQL Server**.
WPF ничего не знает о БД, контроллеры не содержат логики, сервисы не знают про HTTP.

---

## База данных

```mermaid
erDiagram
    Roles ||--o{ Users : ""
    Users ||--o{ CartItems : ""
    Users ||--o{ Favorites : ""
    Users ||--o{ Reviews : ""
    Users ||--o{ Orders : ""
    Products ||--o{ ProductCategories : ""
    Categories ||--o{ ProductCategories : ""
    Products ||--o{ CartItems : ""
    Products ||--o{ Favorites : ""
    Products ||--o{ Reviews : ""
    Products ||--o{ OrderItems : ""
    Orders ||--|{ OrderItems : ""
    OrderStatuses ||--o{ Orders : ""
    DeliveryMethods ||--o{ Orders : ""
    PickupPoints |o--o{ Orders : ""
```

## API

| Метод | Адрес | Доступ | Что делает |
|---|---|---|---|
| POST | `/api/auth/register` | все | регистрация (логин, пароль, повтор пароля) |
| POST | `/api/auth/login` | все | вход, возвращает JWT |
| GET | `/api/products?search=&categoryId=&minPrice=&maxPrice=&onlyAvailable=&sort=` | все | каталог с поиском, фильтрами, сортировкой |
| GET | `/api/products/{id}` | все | карточка товара |
| POST / PUT | `/api/products`, `/api/products/{id}` | админ | добавить / изменить товар |
| PATCH | `/api/products/{id}/stock` | админ | изменить остаток |
| PATCH | `/api/products/{id}/availability` | админ | доступен / недоступен |
| GET | `/api/products/{id}/reviews` | все | отзывы о товаре |
| POST | `/api/products/{id}/reviews` | пользователь | оставить / обновить свой отзыв |
| GET | `/api/reviews` | админ | последние отзывы (модерация) |
| DELETE | `/api/reviews/{id}` | админ | удалить отзыв |
| GET / POST / PUT | `/api/categories` | GET — все, остальное — админ | категории |
| GET / POST / PUT | `/api/pickup-points` | GET — все, остальное — админ | ПВЗ |
| GET / POST | `/api/cart` | пользователь | корзина / добавить товар |
| PUT / DELETE | `/api/cart/{productId}` | пользователь | изменить количество / удалить |
| GET | `/api/favorites` | пользователь | избранное |
| POST / DELETE | `/api/favorites/{productId}` | пользователь | добавить / удалить |
| POST | `/api/favorites/{productId}/to-cart` | пользователь | перенести в корзину |
| POST | `/api/orders/checkout` | пользователь | оформить всю корзину |
| POST | `/api/orders/buy-now` | пользователь | купить один товар сразу |
| GET | `/api/orders?sort=desc\|asc` | пользователь | история заказов |
| GET | `/api/orders/{id}` | владелец или админ | состав заказа |
| GET | `/api/admin/orders?status=&sort=` | админ | все заказы |
| PATCH | `/api/admin/orders/{id}/status` | админ | сменить статус |

**Ключевые решения:**

- **Пароли** — PBKDF2-SHA256, 100 000 итераций, случайная соль (`Services/PasswordHasher.cs`). В БД строка `PBKDF2$итерации$соль$хеш`.
- **Роли** — в JWT-токене; `[Authorize(Roles = "Admin")]` на админских методах. Гость = запрос без токена.
- **Оформление заказа** (`Services/OrderService.cs`) — одна транзакция: проверка доступности и остатков → списание со склада → фиксация цены → проверка способа доставки → очистка корзины. Если хоть что-то не так, не сохраняется ничего.
- **Гонка за последней пачкой** — `StockQuantity` помечен как concurrency token: если два покупателя одновременно берут последний товар, второй получит ошибку 409, а не уведёт остаток в минус.
- **Доставка** — по адресу только при сумме **больше 600 ₽** (`MarketplaceRules`), правило проверяет сервер; клиент просто заранее блокирует радиокнопку.
- **Отмена заказа** админом возвращает товары на склад. Статусы «Получен» и «Отменён» — финальные.

---

### Как работать с Git

```bash
# один раз
git clone <url>
git checkout -b develop && git push -u origin develop

# на каждую задачу
git checkout develop && git pull
git checkout -b feature/api-orders
# ... работа, маленькие коммиты ...
git add . && git commit -m "Оформление заказа: проверка остатков и списание"
git push -u origin feature/api-orders
# → Pull Request в develop, второй участник смотрит и мёржит
```

В конце `develop` → `main`. **Не заливайте весь проект одним коммитом** — оценивается реальный вклад каждого, его видно по истории. Удобный порядок:

1. `feature/database` — скрипт БД (Студент 1)
2. `feature/shared-dtos` — DTO и enum'ы (Студент 3) — после этого все работают параллельно
3. `feature/api-auth`, `feature/api-catalog`, `feature/wpf-core` — параллельно
4. `feature/api-orders`, `feature/wpf-catalog`, `feature/wpf-admin`
5. `feature/wpf-cart-orders` — финальная сборка пользовательского сценария

---
