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

**Почему это 3НФ (пригодится на защите):**

- *1НФ* — все поля атомарны; категории товара вынесены в таблицу связи `ProductCategories`, а не хранятся строкой через запятую.
- *2НФ* — в таблицах с составным ключом (`CartItems`, `Favorites`, `OrderItems`, `ProductCategories`) каждый неключевой атрибут зависит от всего ключа. Например, `OrderItems.UnitPrice` зависит и от заказа, и от товара.
- *3НФ* — нет транзитивных зависимостей:
  - статусы, роли, способы доставки вынесены в справочники;
  - **средняя оценка товара не хранится** — считается из `Reviews` (иначе она зависела бы от других строк);
  - **итог заказа не хранится** — считается как `SUM(Quantity * UnitPrice)` (представление `vOrderTotals`).

**Цена на момент покупки.** В `OrderItems.UnitPrice` копируется текущая цена товара в момент оформления. Админ меняет `Products.Price` — старые заказы не меняются.

**Ограничения в БД:** остаток `>= 0`, цена `> 0`, оценка 1–5, один отзыв на товар от пользователя, для доставки обязателен адрес, для самовывоза — ПВЗ (`CK_Orders_Delivery`). Товары и ПВЗ не удаляются, а скрываются (`IsAvailable`, `IsActive`) — история заказов остаётся целостной.

---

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

## Распределение работы на троих

| Участник | Зона ответственности | Ветки |
|---|---|---|
| **Студент 1 — БД и ядро API** | `Database/marketplace.sql`, `MarketplaceContext`, сущности, авторизация (хеширование, JWT), корзина, **логика заказов**, обработка ошибок | `feature/database`, `feature/api-auth`, `feature/api-orders` |
| **Студент 2 — WPF для покупателя** | `MainWindow`, `ApiClient`, `Session`, каталог с поиском и фильтрами, карточка товара и отзывы, корзина, избранное, оформление, история заказов | `feature/wpf-core`, `feature/wpf-catalog`, `feature/wpf-cart-orders` |
| **Студент 3 — каталог/админка API + WPF-админка** | `Marketplace.Shared`, API товаров, категорий, ПВЗ, отзывов, избранного, админских заказов; вкладки админки и окно товара в WPF; картинки | `feature/shared-dtos`, `feature/api-catalog`, `feature/wpf-admin` |

Если вас двое — Студент 3 делится пополам: API-часть забирает первый, WPF-админку — второй.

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

## Сценарий для показа инвесторам (и преподавателю)

1. Гостем открыть каталог → поиск «кабель» → фильтр по категории и цене → открыть товар, почитать отзывы.
2. Попробовать «В корзину» гостем → предложение войти.
3. Зарегистрироваться (несовпадающие пароли → ошибка; потом правильно).
4. Добавить товары в избранное → из избранного перенести в корзину.
5. В корзине поменять количество, удалить лишнее. Сумма < 600 ₽ → доставка недоступна, только ПВЗ.
6. Добавить ещё товаров → > 600 ₽ → оформить с доставкой по адресу.
7. «Купить сейчас» на карточке товара — заказ без корзины.
8. «Мои заказы» → сортировка → открыть заказ (цена на момент покупки).
9. Оставить отзыв → средняя оценка пересчиталась.
10. Войти админом → поднять цену товара → старый заказ не изменился. Снять товар с продажи → купить нельзя. Сменить статус заказа, добавить ПВЗ и категорию, удалить «отзыв-манифест».
