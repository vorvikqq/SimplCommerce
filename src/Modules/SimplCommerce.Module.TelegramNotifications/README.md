# Звіт з розробки модуля SimplCommerce.Module.TelegramNotifications

## Зміст

1. [Мета та призначення модуля](#1-мета-та-призначення-модуля)
2. [Архітектура модуля](#2-архітектура-модуля)
3. [Структура бази даних](#3-структура-бази-даних)
4. [Структура файлів проекту](#4-структура-файлів-проекту)
5. [Опис компонентів](#5-опис-компонентів)
   - [5.1 Модель даних](#51-модель-даних)
   - [5.2 Сервіс відправки повідомлень](#52-сервіс-відправки-повідомлень)
   - [5.3 Обробники подій замовлень](#53-обробники-подій-замовлень)
   - [5.4 Polling сервіс](#54-polling-сервіс)
   - [5.5 REST API](#55-rest-api)
   - [5.6 Адміністративний UI](#56-адміністративний-ui)
6. [Діаграми](#6-діаграми)
   - [6.1 ER-діаграма](#61-er-діаграма)
   - [6.2 Діаграма послідовності — відправка сповіщення](#62-діаграма-послідовності--відправка-сповіщення)
   - [6.3 Діаграма послідовності — прив'язка Telegram](#63-діаграма-послідовності--привязка-telegram)

---

## 1. Мета та призначення модуля

Модуль `TelegramNotifications` розширює функціональність платформи SimplCommerce підтримкою автоматичних Telegram-сповіщень для покупців. Клієнт, який прив'язав свій Telegram-акаунт до облікового запису на сайті, отримує миттєві повідомлення про стан своїх замовлень без необхідності заходити на сайт.

**Три основні функції модуля:**

- **Сповіщення про нове замовлення** — клієнт отримує підтвердження одразу після успішного оформлення
- **Сповіщення про зміну статусу** — клієнт дізнається коли замовлення переходить у новий стан (наприклад, `New → Shipping`)
- **Самостійна прив'язка Telegram-акаунту** — клієнт прив'язує свій Telegram через бота без участі адміністратора

---

## 2. Архітектура модуля

Модуль побудований як **повністю ізольований компонент** — він не вносить жодних змін до існуючих модулів системи. Це ключовий архітектурний принцип: модуль можна підключити або видалити без будь-яких змін в `Core`, `Orders` чи будь-якому іншому модулі.

Вся взаємодія з рештою системи відбувається через три стандартні механізми:

- **MediatR події** — модуль підписується на `AfterOrderCreated` та `OrderChanged`, які публікує модуль замовлень
- **AppSetting** — Bot Token зберігається в глобальній таблиці налаштувань `Core_AppSetting`
- **IRepository** — читання даних користувачів через стандартний інтерфейс доступу до даних

```
┌─────────────────────────────────────────────────────────────┐
│                SimplCommerce.Module.Orders                  │
│                                                             │
│  Замовлення створено → публікує AfterOrderCreated           │
│  Статус змінено    → публікує OrderChanged                  │
└────────────────────┬────────────────────────────────────────┘
                     │ MediatR
                     ▼
┌─────────────────────────────────────────────────────────────┐
│          SimplCommerce.Module.TelegramNotifications         │
│                                                             │
│  OrderCreatedTelegramHandler ──┐                            │
│  OrderChangedTelegramHandler ──┼──► TelegramNotificationService ──► Telegram API
│                                │                            │
│  TelegramPollingService ───────┘ (фоновий сервіс)           │
│                                                             │
│  База даних: TelegramNotifications_UserLink                 │
│  (UserId ↔ TelegramChatId)                                  │
└─────────────────────────────────────────────────────────────┘
```

---

## 3. Структура бази даних

Модуль працює з трьома таблицями. Дві з них (`Core_User`, `Core_AppSetting`) є існуючими таблицями системи — модуль лише читає або додає до них один рядок. Одна таблиця (`TelegramNotifications_UserLink`) створена модулем.

### Таблиці

**`TelegramNotifications_UserLink`** — центральна таблиця модуля:

| Колонка          | Тип      | Обмеження    | Опис                        |
| ---------------- | -------- | ------------ | --------------------------- |
| `Id`             | BIGINT   | PK, IDENTITY | Автоінкремент               |
| `UserId`         | BIGINT   | FK, UNIQUE   | Посилання на `Core_User.Id` |
| `TelegramChatId` | NVARCHAR | NOT NULL     | ID чату в Telegram          |

Унікальний індекс на `UserId` гарантує: один користувач — один Telegram Chat ID.

**`Core_AppSetting`** — модуль додає один рядок:

| Id                 | Value              | Module                  |
| ------------------ | ------------------ | ----------------------- |
| `TelegramBotToken` | _(заповнює адмін)_ | `TelegramNotifications` |

**`Core_User`** — існуюча таблиця, модуль не змінює її структуру. Читає `Id`, `Email`, `FullName`.

---

## 4. Структура файлів проекту

```
SimplCommerce.Module.TelegramNotifications/
│
├── module.json                          # Реєстрація модуля в системі
├── SimplCommerce.Module.TelegramNotifications.csproj
├── ModuleInitializer.cs                 # Точка входу — реєстрація сервісів у DI
│
├── Models/
│   └── TelegramUserLink.cs             # Entity: зв'язок UserId ↔ TelegramChatId
│
├── Data/
│   └── TelegramNotificationsCustomModelBuilder.cs  # EF Core: маппінг таблиці, seed AppSetting
│
├── Services/
│   ├── ITelegramNotificationService.cs  # Інтерфейс сервісу відправки
│   ├── TelegramNotificationService.cs   # Реалізація: читає токен, відправляє через Telegram.Bot
│   └── TelegramPollingService.cs        # BackgroundService: polling Telegram кожні 3 сек
│
├── Events/
│   ├── OrderCreatedTelegramHandler.cs   # Обробник AfterOrderCreated
│   └── OrderChangedTelegramHandler.cs   # Обробник OrderChanged
│
├── Areas/TelegramNotifications/
│   ├── Controllers/
│   │   ├── TelegramSettingsApiController.cs    # GET/PUT api/telegram/settings
│   │   └── TelegramUserLinkApiController.cs    # CRUD api/telegram/user-links
│   └── ViewModels/
│       ├── TelegramSettingsForm.cs
│       └── TelegramUserLinkForm.cs
│
└── wwwroot/admin/
    ├── telegramNotifications.module.js         # Angular модуль + маршрути
    ├── telegram-settings/
    │   ├── telegram-settings-service.js        # HTTP-клієнт для API налаштувань
    │   ├── telegram-settings-form.js           # Angular контролер форми
    │   └── telegram-settings-form.html         # Форма введення Bot Token
    └── telegram-user-links/
        ├── telegram-user-link-service.js       # HTTP-клієнт для API зв'язків
        ├── telegram-user-link-list.js          # Angular контролер таблиці
        └── telegram-user-link-list.html        # Таблиця з UserId, ім'ям, email, ChatId
```

---

## 5. Опис компонентів

### 5.1 Модель даних

**`TelegramUserLink`** — єдина сутність, яку вводить модуль:

```csharp
public class TelegramUserLink : EntityBase
{
    public long UserId { get; set; }
    public string TelegramChatId { get; set; }
}
```

Маппінг таблиці та seed-запис для `AppSetting` налаштовані в `TelegramNotificationsCustomModelBuilder.cs` через EF Core Fluent API.

---

### 5.2 Сервіс відправки повідомлень

**`TelegramNotificationService`** — єдина точка відправки повідомлень у Telegram. Всі інші компоненти використовують тільки його.

Важлива особливість: токен читається з бази **при кожному виклику**. Якщо адмін змінить токен в адмінпанелі — зміна набуде чинності негайно, без перезапуску додатку.

---

### 5.3 Обробники подій замовлень

Обидва обробники реалізують `INotificationHandler<T>` з MediatR і реєструються автоматично через DI. Модуль `Orders` не знає про їх існування — зв'язок виключно через події.

**`OrderCreatedTelegramHandler`** — підписується на `AfterOrderCreated`:

> Використовується саме `AfterOrderCreated`, а не `OrderCreated` — щоб гарантувати що транзакція вже збережена в БД на момент відправки.

**`OrderChangedTelegramHandler`** — підписується на `OrderChanged`:

Обидва обробники реалізують патерн **"best effort notification"**: якщо щось пішло не так (ChatId не знайдено, токен порожній) — це не впливає на основний бізнес-процес, замовлення вже створено або змінено успішно.

---

### 5.4 Polling сервіс

**`TelegramPollingService`** — фоновий сервіс (`BackgroundService`), який дозволяє клієнтам самостійно прив'язати свій Telegram до акаунту на сайті.

#### Механізм offset

Telegram зберігає всі повідомлення, які надходили боту. `offset` — це механізм щоб не отримувати одні й ті самі повідомлення повторно. Після обробки повідомлення з `update_id = 42` встановлюємо `offset = 43`, і наступний запит поверне тільки нові повідомлення.

### 5.5 REST API

Два контролери, обидва доступні виключно для ролі `admin`.

**`TelegramSettingsApiController`** — `api/telegram/settings`

| Метод | Дія                                                            |
| ----- | -------------------------------------------------------------- |
| `GET` | Повертає поточний BotToken з таблиці `AppSetting`              |
| `PUT` | Зберігає новий BotToken (upsert — створює запис якщо не існує) |

**`TelegramUserLinkApiController`** — `api/telegram/user-links`

| Метод              | Дія                                                                    |
| ------------------ | ---------------------------------------------------------------------- |
| `GET`              | Повертає всі зв'язки з ім'ям та email користувача (JOIN з `Core_User`) |
| `POST`             | Додає або оновлює зв'язок (upsert по UserId)                           |
| `DELETE /{userId}` | Видаляє зв'язок за UserId                                              |

---

### 5.6 Адміністративний UI

Angular 1.6 SPA, інтегрована в існуючу адмінпанель SimplCommerce.

**Маршрути:**

- `/admin#/telegram/settings` — форма для введення та збереження Bot Token
- `/admin#/telegram/user-links` — таблиця всіх прив'язок з можливістю додавання та видалення

Обидві сторінки доступні через меню **System → Telegram Settings** та **System → Telegram User Links**.

**Таблиця user-links** відображає: User ID, Full Name, Email, Telegram Chat ID, кнопку видалення.

---

## 6. Діаграми

### 6.1 ER-діаграма

Діаграма показує структуру бази даних модуля та зв'язки між таблицями. `TelegramNotifications_UserLink` пов'язана з `Core_User` відношенням 1:1 (один користувач — максимум один Telegram Chat ID). `Core_AppSetting` є незалежною глобальною таблицею без FK-зв'язків.

![alt text](ER-diagram.png)

---

### 6.2 Діаграма послідовності — відправка сповіщення

Діаграма описує основний сценарій: клієнт оформляє замовлення на сайті і отримує Telegram-повідомлення. Показано асинхронну природу виклику — `OrderService` повертає `200 OK` клієнту одразу після `Publish()`, не чекаючи завершення роботи обробника. Також показано два альтернативні флоу: коли ChatId не знайдено та коли BotToken не налаштований.

## ![alt text](sequence-1.png)

### 6.3 Діаграма послідовності — прив'язка Telegram

Діаграма описує процес самостійної прив'язки клієнтом свого Telegram-акаунту через бота. `TelegramPollingService` працює у фоновому циклі (loop) кожні 3 секунди, отримує нові повідомлення через `getUpdates` і обробляє команду `/start`.

![alt text](sequence-2.png)
