/* =====================================================================
   Маркетплейс GMWOG || GG.MOW || WONGG
   Скрипт создания базы данных (MS SQL Server), 3НФ + тестовые данные.

   ВНИМАНИЕ: скрипт пересоздаёт базу MarketplaceDB с нуля.
   ===================================================================== */

USE master;
GO

IF DB_ID(N'MarketplaceDB') IS NOT NULL
BEGIN
    ALTER DATABASE MarketplaceDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE MarketplaceDB;
END
GO

CREATE DATABASE MarketplaceDB;
GO

USE MarketplaceDB;
GO

/* ---------------------------------------------------------------------
   СПРАВОЧНИКИ
   --------------------------------------------------------------------- */

-- Роли пользователей. Гость — это отсутствие входа, в БД не хранится.
CREATE TABLE Roles
(
    RoleId  INT          NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name    NVARCHAR(50) NOT NULL CONSTRAINT UQ_Roles_Name UNIQUE
);

-- Способы получения заказа: 1 — доставка по адресу, 2 — самовывоз из ПВЗ.
CREATE TABLE DeliveryMethods
(
    DeliveryMethodId INT          NOT NULL CONSTRAINT PK_DeliveryMethods PRIMARY KEY,
    Name             NVARCHAR(50) NOT NULL CONSTRAINT UQ_DeliveryMethods_Name UNIQUE
);

-- Статусы заказа.
CREATE TABLE OrderStatuses
(
    OrderStatusId INT          NOT NULL CONSTRAINT PK_OrderStatuses PRIMARY KEY,
    Name          NVARCHAR(50) NOT NULL CONSTRAINT UQ_OrderStatuses_Name UNIQUE
);

CREATE TABLE Categories
(
    CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name       NVARCHAR(100)     NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);

CREATE TABLE PickupPoints
(
    PickupPointId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PickupPoints PRIMARY KEY,
    Name          NVARCHAR(100)     NOT NULL,
    Address       NVARCHAR(300)     NOT NULL,
    WorkingHours  NVARCHAR(100)     NULL,
    IsActive      BIT               NOT NULL CONSTRAINT DF_PickupPoints_IsActive DEFAULT (1)
);

/* ---------------------------------------------------------------------
   ПОЛЬЗОВАТЕЛИ
   --------------------------------------------------------------------- */

-- Пароль хранится только как хеш PBKDF2-SHA256 с солью:
-- формат "PBKDF2$<итерации>$<соль base64>$<хеш base64>".
CREATE TABLE Users
(
    UserId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Login        NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
    PasswordHash NVARCHAR(256)     NOT NULL,
    RoleId       INT               NOT NULL CONSTRAINT FK_Users_Roles REFERENCES Roles (RoleId),
    CreatedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME())
);

/* ---------------------------------------------------------------------
   ТОВАРЫ
   --------------------------------------------------------------------- */

-- Оценка товара не хранится: она вычисляется как среднее по Reviews
-- (хранение производного значения нарушило бы 3НФ).
-- ImagePath — только имя файла из папки Images WPF-проекта.
CREATE TABLE Products
(
    ProductId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Name          NVARCHAR(200)     NOT NULL,
    Description   NVARCHAR(2000)    NULL,
    Price         DECIMAL(10,2)     NOT NULL CONSTRAINT CK_Products_Price CHECK (Price > 0),
    ImagePath     NVARCHAR(260)     NULL,
    StockQuantity INT               NOT NULL CONSTRAINT DF_Products_Stock DEFAULT (0)
                                             CONSTRAINT CK_Products_Stock CHECK (StockQuantity >= 0),
    PackSize      INT               NULL     CONSTRAINT CK_Products_PackSize CHECK (PackSize IS NULL OR PackSize > 0),
    IsAvailable   BIT               NOT NULL CONSTRAINT DF_Products_IsAvailable DEFAULT (1),
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT (SYSDATETIME())
);

CREATE INDEX IX_Products_Name  ON Products (Name);
CREATE INDEX IX_Products_Price ON Products (Price);

-- Товар может относиться к нескольким категориям (связь многие-ко-многим).
CREATE TABLE ProductCategories
(
    ProductId  INT NOT NULL CONSTRAINT FK_ProductCategories_Products   REFERENCES Products (ProductId) ON DELETE CASCADE,
    CategoryId INT NOT NULL CONSTRAINT FK_ProductCategories_Categories REFERENCES Categories (CategoryId),
    CONSTRAINT PK_ProductCategories PRIMARY KEY (ProductId, CategoryId)
);

-- Один пользователь — один отзыв на товар (повторная отправка обновляет его).
CREATE TABLE Reviews
(
    ReviewId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reviews PRIMARY KEY,
    ProductId INT               NOT NULL CONSTRAINT FK_Reviews_Products REFERENCES Products (ProductId),
    UserId    INT               NOT NULL CONSTRAINT FK_Reviews_Users    REFERENCES Users (UserId),
    Rating    INT               NOT NULL CONSTRAINT CK_Reviews_Rating CHECK (Rating BETWEEN 1 AND 5),
    Comment   NVARCHAR(2000)    NULL,
    CreatedAt DATETIME2(0)      NOT NULL CONSTRAINT DF_Reviews_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT UQ_Reviews_ProductUser UNIQUE (ProductId, UserId)
);

/* ---------------------------------------------------------------------
   КОРЗИНА И ИЗБРАННОЕ
   --------------------------------------------------------------------- */

CREATE TABLE CartItems
(
    UserId    INT NOT NULL CONSTRAINT FK_CartItems_Users    REFERENCES Users (UserId) ON DELETE CASCADE,
    ProductId INT NOT NULL CONSTRAINT FK_CartItems_Products REFERENCES Products (ProductId) ON DELETE CASCADE,
    Quantity  INT NOT NULL CONSTRAINT CK_CartItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT PK_CartItems PRIMARY KEY (UserId, ProductId)
);

CREATE TABLE Favorites
(
    UserId    INT          NOT NULL CONSTRAINT FK_Favorites_Users    REFERENCES Users (UserId) ON DELETE CASCADE,
    ProductId INT          NOT NULL CONSTRAINT FK_Favorites_Products REFERENCES Products (ProductId) ON DELETE CASCADE,
    AddedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Favorites_AddedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Favorites PRIMARY KEY (UserId, ProductId)
);

/* ---------------------------------------------------------------------
   ЗАКАЗЫ
   --------------------------------------------------------------------- */

-- Для доставки обязателен адрес (и нет ПВЗ), для самовывоза — ПВЗ (и нет адреса).
-- Итоговая сумма не хранится, а считается из OrderItems (см. представление vOrderTotals).
CREATE TABLE Orders
(
    OrderId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    UserId           INT               NOT NULL CONSTRAINT FK_Orders_Users           REFERENCES Users (UserId),
    CreatedAt        DATETIME2(0)      NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSDATETIME()),
    DeliveryMethodId INT               NOT NULL CONSTRAINT FK_Orders_DeliveryMethods REFERENCES DeliveryMethods (DeliveryMethodId),
    DeliveryAddress  NVARCHAR(300)     NULL,
    PickupPointId    INT               NULL     CONSTRAINT FK_Orders_PickupPoints    REFERENCES PickupPoints (PickupPointId),
    OrderStatusId    INT               NOT NULL CONSTRAINT FK_Orders_OrderStatuses   REFERENCES OrderStatuses (OrderStatusId),
    CONSTRAINT CK_Orders_Delivery CHECK (
        (DeliveryMethodId = 1 AND DeliveryAddress IS NOT NULL AND PickupPointId IS NULL) OR
        (DeliveryMethodId = 2 AND PickupPointId IS NOT NULL AND DeliveryAddress IS NULL)
    )
);

CREATE INDEX IX_Orders_User ON Orders (UserId, CreatedAt);

-- UnitPrice — цена на момент покупки. Изменение цены товара на старые заказы не влияет.
-- Товары не удаляются каскадно: история заказов должна оставаться целостной.
CREATE TABLE OrderItems
(
    OrderId   INT           NOT NULL CONSTRAINT FK_OrderItems_Orders   REFERENCES Orders (OrderId) ON DELETE CASCADE,
    ProductId INT           NOT NULL CONSTRAINT FK_OrderItems_Products REFERENCES Products (ProductId),
    Quantity  INT           NOT NULL CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    UnitPrice DECIMAL(10,2) NOT NULL CONSTRAINT CK_OrderItems_Price CHECK (UnitPrice > 0),
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId)
);
GO

/* ---------------------------------------------------------------------
   ПРЕДСТАВЛЕНИЯ (для отчётов и демонстрации на защите)
   --------------------------------------------------------------------- */

CREATE VIEW vOrderTotals
AS
SELECT o.OrderId,
       o.UserId,
       o.CreatedAt,
       SUM(oi.Quantity * oi.UnitPrice) AS Total,
       SUM(oi.Quantity)                AS ItemsCount
FROM Orders o
JOIN OrderItems oi ON oi.OrderId = o.OrderId
GROUP BY o.OrderId, o.UserId, o.CreatedAt;
GO

CREATE VIEW vProductRatings
AS
SELECT p.ProductId,
       p.Name,
       CAST(AVG(CAST(r.Rating AS DECIMAL(4,2))) AS DECIMAL(3,2)) AS AverageRating,
       COUNT(r.ReviewId)                                         AS ReviewsCount
FROM Products p
LEFT JOIN Reviews r ON r.ProductId = p.ProductId
GROUP BY p.ProductId, p.Name;
GO

/* ---------------------------------------------------------------------
   ТЕСТОВЫЕ ДАННЫЕ
   --------------------------------------------------------------------- */

INSERT INTO Roles (RoleId, Name) VALUES (1, N'User'), (2, N'Admin');

INSERT INTO DeliveryMethods (DeliveryMethodId, Name) VALUES
(1, N'Доставка по адресу'),
(2, N'Самовывоз из ПВЗ');

INSERT INTO OrderStatuses (OrderStatusId, Name) VALUES
(1, N'Оформлен'),
(2, N'В обработке'),
(3, N'Передан в доставку'),
(4, N'Готов к выдаче'),
(5, N'Получен'),
(6, N'Отменён');

-- admin / admin123   и   user / user123
INSERT INTO Users (Login, PasswordHash, RoleId) VALUES
(N'admin', N'PBKDF2$100000$9F4jExBwMLmeXWnEgst+FA==$062snnGkLQCdH95RRQzHjv/lj1mwJfvDxURu9tqsLS0=', 2),
(N'user',  N'PBKDF2$100000$+rNnVu8qbcEKZEe3XquPug==$juTMMyxrSOo1RSSTD2XCQkInfRbPxiUhrKfR5mRwybE=', 1);

INSERT INTO Categories (Name) VALUES
(N'Электроника'),      -- 1
(N'Канцелярия'),       -- 2
(N'Дом и кухня'),      -- 3
(N'Продукты'),         -- 4
(N'Хобби и игры'),     -- 5
(N'Аксессуары');       -- 6

INSERT INTO Products (Name, Description, Price, ImagePath, StockQuantity, PackSize, IsAvailable) VALUES
(N'Беспроводные наушники',  N'Bluetooth 5.3, до 30 часов работы, кейс с зарядкой.',            2490.00, N'headphones.png', 25, NULL, 1), -- 1
(N'Кабель USB-C 1 м',       N'Плетёный кабель, поддержка быстрой зарядки 60 Вт.',               349.00,  N'cable.png',      120, NULL, 1), -- 2
(N'Power bank 10000 мАч',   N'Компактный внешний аккумулятор с двумя портами.',                 1590.00, N'powerbank.png',  0,  NULL, 1), -- 3 (нет на складе)
(N'Ручки гелевые',          N'Набор синих гелевых ручек, 0,5 мм.',                               189.00,  N'pens.png',       200, 10,  1), -- 4
(N'Тетрадь в клетку',       N'48 листов, плотная обложка.',                                      59.00,   N'notebook.png',   300, NULL, 1), -- 5
(N'Стикеры для заметок',    N'Пять цветов по 100 листов.',                                       149.00,  N'stickers.png',   80,  5,   1), -- 6
(N'Кружка «Инвестор»',      N'Керамика, 350 мл. Для тех, кто уже едет.',                         450.00,  N'mug.png',        40,  NULL, 1), -- 7
(N'Набор кухонных губок',   N'Поролоновые губки с абразивным слоем.',                            99.00,   N'sponges.png',    150, 6,   1), -- 8
(N'Кофе в зёрнах 1 кг',     N'Арабика 100%, средняя обжарка.',                                   1290.00, N'coffee.png',     30,  NULL, 1), -- 9
(N'Шоколад горький',        N'72% какао, 90 г.',                                                 129.00,  N'chocolate.png',  90,  NULL, 1), -- 10
(N'Чай зелёный',            N'Листовой чай, 100 пакетиков.',                                     279.00,  N'tea.png',        60,  100, 1), -- 11
(N'Кубик-головоломка 3x3',  N'Скоростной кубик с магнитами.',                                    690.00,  N'cube.png',       35,  NULL, 1), -- 12
(N'Колода карт',            N'Пластиковые игральные карты, 54 шт.',                              249.00,  N'cards.png',      70,  NULL, 0), -- 13 (снят с продажи)
(N'Брелок-фонарик',         N'Мини-фонарик на карабине.',                                        199.00,  N'keychain.png',   55,  NULL, 1), -- 14
(N'Чехол для телефона',     N'Силиконовый чехол, универсальный размер.',                         399.00,  N'case.png',       65,  NULL, 1); -- 15

INSERT INTO ProductCategories (ProductId, CategoryId) VALUES
(1, 1), (2, 1), (2, 6), (3, 1), (4, 2), (5, 2), (6, 2), (7, 3), (8, 3),
(9, 4), (10, 4), (11, 4), (12, 5), (13, 5), (14, 6), (15, 1), (15, 6);

INSERT INTO PickupPoints (Name, Address, WorkingHours, IsActive) VALUES
(N'ПВЗ «Центральный»', N'ул. Ленина, 1',          N'09:00–21:00', 1),
(N'ПВЗ «Северный»',    N'пр. Мира, 45',            N'10:00–20:00', 1),
(N'ПВЗ «Южный»',       N'ул. Садовая, 12, корп. 2', N'08:00–22:00', 1),
(N'ПВЗ «Старый»',      N'ул. Заводская, 7',        N'10:00–18:00', 0);

INSERT INTO Reviews (ProductId, UserId, Rating, Comment) VALUES
(1, 2, 5, N'Звук отличный, держат заряд долго.'),
(2, 2, 4, N'Нормальный кабель, но коротковат.'),
(7, 2, 5, N'Пью из неё и жду инвесторов.'),
(9, 1, 4, N'Хороший кофе за свои деньги.'),
(12, 1, 3, N'Крутится туговато.');

-- Пример выполненного заказа пользователя user.
INSERT INTO Orders (UserId, CreatedAt, DeliveryMethodId, DeliveryAddress, PickupPointId, OrderStatusId)
VALUES (2, DATEADD(DAY, -10, SYSDATETIME()), 2, NULL, 1, 5);

INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice) VALUES
(1, 2, 2, 329.00),   -- цена на момент покупки отличалась от текущей
(1, 10, 1, 129.00);
GO
