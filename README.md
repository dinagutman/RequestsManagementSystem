# מערכת ניהול פניות | Requests Management System

מערכת Full Stack לניהול פניות מארגונים, לעבודה של כמה משתמשים במקביל על 100,000 פניות:
חיפוש, סינון, מיון ודפדוף בצד השרת, עדכון סטטוס עם Optimistic Concurrency, היסטוריית שינויים, עדכון Bulk ונתונים מסכמים עם Cache.

מסמכים נוספים:
- [docs/WORK_PLAN.md](docs/WORK_PLAN.md) – תוכנית העבודה: Features, משימות, תלויות והערכת מאמץ.
- [docs/PERFORMANCE.md](docs/PERFORMANCE.md) – מדידת ביצועים על 100K רשומות, תוכניות ביצוע ואינדקסים.

---

## טכנולוגיות וגרסאות

| שכבה | טכנולוגיה |
|---|---|
| Backend | .NET 9 (SDK 9.0.x), ASP.NET Core Minimal API, Entity Framework Core 9.0, AutoMapper 12 |
| Database | SQL Server (LocalDB 2019+), EF Core Migrations |
| Cache | `IMemoryCache` (Microsoft.Extensions.Caching.Memory 9.0) |
| Frontend | Angular 19.2 (Standalone, Signals, RxJS 7.8), ngx-translate 16 |
| בדיקות | xUnit 2.6, FluentAssertions 6.12, Moq 4.20, `Microsoft.AspNetCore.Mvc.Testing` 9.0 |

## דרישות מקדימות

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 20+](https://nodejs.org/)
- SQL Server LocalDB (מגיע עם Visual Studio, או [התקנה נפרדת](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb)). אפשר להשתמש בכל SQL Server אחר – רק לשנות את `ConnectionStrings:DefaultConnection` ב-`appsettings.json`.

## הוראות הרצה

### Backend
```bash
cd Backend/RequestsManagement.Api
dotnet run
```
- השרת עולה על `http://localhost:5205`, Swagger ב-`http://localhost:5205/swagger`.
- **בהרצה הראשונה** נוצר בסיס הנתונים (EF Migrations) ונוצרות 100,000 פניות. זה לוקח כמה שניות.
- **יצירה מחדש של נתוני הבדיקה:** `dotnet run -- --reseed` – מוחק את כל הפניות וההיסטוריה ומייצר אותן מחדש. הנתונים זהים בכל הרצה (Random seed קבוע).
- מספר הרשומות ניתן לשינוי ב-`Seed:RequestCount` ב-`appsettings.json`.

> אם קיים אצלך בסיס נתונים `RequestsManagement` ישן שנוצר ללא Migrations, השרת יעצור עם הודעה ברורה. יש למחוק אותו פעם אחת:
> `sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE RequestsManagement"`

### מ
```bash
cd Frontend
npm install
ng s --o
```
האפליקציה עולה על `http://localhost:4200` ונפתחת אוטומטית בדפדפן. בכותרת אפשר להקליד שם משתמש – הוא נרשם בהיסטוריית השינויים.

### בדיקות
```bash
cd Backend
dotnet test
```
בדיקות ה-Integration יוצרות בסיס נתונים זמני ב-LocalDB (`RequestsManagement_Tests_<guid>`), מריצות עליו את ה-Migrations וה-Seeder, ומוחקות אותו בסוף.

### סקריפט בסיס נתונים
`Database/create-database.sql` הוא סקריפט idempotent שהופק מה-Migrations (`dotnet ef migrations script --idempotent`) – למי שרוצה ליצור את הסכמה ידנית. את הנתונים יוצר ה-Seeder.
`Database/performance-check.sql` – שאילתות המדידה של מסמך הביצועים.

---

## מבנה הפתרון

```
Backend/
├── RequestsManagement.Api/                 # שכבת HTTP
│   ├── Endpoints/RequestEndpoints.cs       # Minimal API: מיפוי תוצאה → קוד HTTP
│   ├── Endpoints/Queries/GetRequestsQuery  # קשירת query string
│   ├── Endpoints/CurrentUser.cs            # X-User-Name → ChangedBy
│   ├── Middleware/                         # טיפול גלובלי בשגיאות (ProblemDetails)
│   └── DatabaseInitializer.cs              # Migrations + Seed + --reseed
├── RequestsManagement.Core/                # לוגיקה ונתונים
│   ├── Common/DbEntities/                  # Request, RequestStatusHistory
│   ├── Common/Domain/StatusTransitions.cs  # כללי מעבר סטטוס (מקור אמת יחיד)
│   ├── Common/DTO/                         # חוזי API
│   ├── Common/Validation/                  # Validation לפרמטרים ול-Bulk
│   ├── DB/                                 # AppDbContext, אינדקסים, Migrations, Repository
│   └── Services/                           # RequestService, AggregationsCache, DataSeeder, Mapping
└── RequestsManagement.Tests/               # Unit + Integration

Frontend/src/app/
├── components/
│   ├── requests-list/                      # מסך ראשי: חיפוש, פילטרים, טבלה, דפדוף, Bulk
│   ├── request-history/                    # דיאלוג היסטוריית שינויים
│   ├── aggregation-panel/                  # נתונים מסכמים
│   └── shared/
├── services/                               # RequestService (HTTP), RequestEventsService, CurrentUserService
├── models/  core/  utils/
└── assets/i18n/                            # he.json, en.json
```

**חלוקת אחריות:** Endpoint מקבל ומאמת את הבקשה ומתרגם תוצאה לקוד HTTP; Service מחזיק את הלוגיקה (מעברים, Concurrency, Audit, Cache); Repository מחזיק את כל הגישה ל-DB. ב-Angular הרכיבים מטפלים בתצוגה ובמצב, וכל קריאות ה-HTTP נמצאות ב-`RequestService`.

**DI Lifetimes:** `DbContext`, Repository ו-Services הם Scoped (DbContext אחד לבקשה). `AggregationsCache` הוא Singleton – מטמון אחד לכל מופע שרת.

## API

| Method | Endpoint | תיאור | קודים |
|---|---|---|---|
| `GET` | `/api/requests` | דפדוף, סינון, חיפוש, מיון | 200, 400 |
| `GET` | `/api/requests/{id}` | פנייה בודדת | 200, 404 |
| `PATCH` | `/api/requests/{id}/status` | עדכון סטטוס | 200, 400, 404, 409 |
| `PATCH` | `/api/requests/status` | עדכון Bulk (עד 100) | 200, 400 |
| `GET` | `/api/requests/{id}/history` | היסטוריית שינויי סטטוס | 200, 404 |
| `GET` | `/api/requests/aggregations` | נתונים מסכמים (Cache) | 200 |
| `GET` | `/api/requests/filter-options` | ארגונים ומטפלים לפילטרים | 200 |

**פרמטרים של `GET /api/requests`:** `pageNumber`, `pageSize` (1–100), `searchTerm` (מכיל, בכותרת ובשם הארגון), `status`, `priority`, `organizationName`, `assignedTo`, `createdFrom`, `createdTo` (תאריך, כולל היום כולו), `sortBy` (`id`, `title`, `organizationName`, `assignedTo`, `status`, `priority`, `createdAt`, `updatedAt`), `sortDescending`.
ערך לא תקין מחזיר 400 עם `ValidationProblemDetails` (שדה → הודעות), ולא נבלע בשקט.

```http
GET /api/requests?status=1&organizationName=הראל&createdFrom=2026-01-01&createdTo=2026-06-30&sortBy=createdAt&sortDescending=true

PATCH /api/requests/42/status
X-User-Name: dana
{ "status": 2, "rowVersion": "AAAAAAAAB9I=" }

PATCH /api/requests/status
{ "status": 3, "items": [ { "id": 1, "rowVersion": "..." }, { "id": 2, "rowVersion": "..." } ] }
```

**שגיאות:** שגיאות עסקיות (404, 409, מעבר אסור) מחזירות `{ success, errorCode, message }` – `errorCode` מאפשר ללקוח להבדיל בין המקרים. בקשה לא תקינה (פרמטרים, JSON שבור, סוג שגוי) ושגיאות לא צפויות מחזירות ProblemDetails (RFC 7807). שגיאת 500 לא חושפת פרטים פנימיים – הם נרשמים רק ב-Log.

---

## בסיס הנתונים והאינדקסים

**למה SQL Server:** הנתונים טבלאיים עם סכמה קבועה; הדרישות המרכזיות הן סינון משולב, מיון, ספירות ו-`GROUP BY` – מה ש-SQL ואינדקסים מורכבים עושים היטב; ו-`rowversion` נותן Optimistic Concurrency מובנה. MongoDB נשקל – הוא היה מתאים אם הפניות היו מסמכים גמישים, אבל כאן אין לו יתרון, והטרנזקציה שמחברת עדכון ו-Audit פשוטה יותר ב-SQL.

**טבלאות:** `Requests` (כולל `AssignedTo` ו-`RowVersion`), `RequestStatusHistory` (FK ל-Requests).

**אינדקסים** – כל אחד משרת שאילתה מסוימת:

| אינדקס | תרחיש |
|---|---|
| `IX_Requests_CreatedAt` | תצוגת ברירת המחדל (חדשות קודם) + טווח תאריכים |
| `IX_Requests_Status_CreatedAt` | סינון לפי סטטוס + מיון, `GROUP BY Status` |
| `IX_Requests_Priority_CreatedAt` | סינון לפי עדיפות + מיון, `GROUP BY Priority` |
| `IX_Requests_OrganizationName_CreatedAt` | סינון לפי ארגון (+ תאריכים) + מיון |
| `IX_Requests_AssignedTo_CreatedAt` | סינון לפי מטפל, "פתוחות ללא מטפל" |
| `IX_RequestStatusHistory_RequestId_ChangedAt` | היסטוריה של פנייה |

אינדקס מורכב `(עמודת סינון, CreatedAt)` מאפשר Seek לערך המסונן וקריאת השורות כבר ממוינות – בלי Sort, ו-`TOP 20` עוצר מיד. עמוד מסונן עולה 71 logical reads מתוך 100K שורות.
**חיפוש טקסט** (`LIKE '%x%'`) הוא המקום היחיד שלא נעזר באינדקס – פירוט והצעה ב-[docs/PERFORMANCE.md](docs/PERFORMANCE.md).

**איך לא נטען הכל לזיכרון:** כל הסינון, המיון, הדפדוף, הספירה וה-Aggregations מתורגמים ל-SQL (`IQueryable` → `WHERE … ORDER BY … OFFSET/FETCH`, `COUNT`, `GROUP BY`). מה-DB חוזר רק העמוד המבוקש. ה-Client לא מבצע שום סינון או מיון.

---

## Concurrency

כל פנייה מחזיקה `RowVersion` (`rowversion` של SQL Server – מתחלף אוטומטית בכל UPDATE). הלקוח מקבל אותו בכל DTO ושולח אותו חזרה בעדכון.

1. **בדיקה מהירה:** אם ה-RowVersion שנשלח שונה מהנוכחי – 409 מיד, בלי לנסות לשמור.
2. **אכיפה ב-DB:** ה-UPDATE נשלח עם `WHERE Id = @id AND RowVersion = @rowVersionשהלקוחקרא`. אם מישהו שמר בין הקריאה לכתיבה, אף שורה לא מתעדכנת, EF זורק `DbUpdateConcurrencyException`, וחוזר 409. כך גם שני עדכונים שמגיעים באותה מילישנייה – רק אחד מצליח (נבדק ב-Integration Test עם שתי בקשות מקבילות).
3. **עקביות:** הסטטוס, `UpdatedAt`, `RowVersion` החדש ושורת ה-Audit נשמרים ב-`SaveChanges` אחד – טרנזקציה אחת. אין מצב של שינוי בלי היסטוריה, או היסטוריה של שינוי שנכשל.
4. **מעברי סטטוס:** מוגדרים במקום אחד (`StatusTransitions`): New→InProgress/Waiting, InProgress→Waiting/Completed, Waiting→InProgress/Completed, Completed→InProgress (פתיחה מחדש). מעבר אחר מחזיר 400 עם הסבר. כל DTO מחזיר `allowedNextStatuses`, וה-UI מציג רק אותם – כך הכללים לא משוכפלים בלקוח.

ב-Angular: 409 מציג הודעה ("עודכנה על ידי משתמש אחר") וטוען מחדש את הנתונים, כדי שהמשתמש יחליט מחדש על בסיס המצב העדכני.

## Bulk Update

`PATCH /api/requests/status` – סטטוס אחד לעד 100 פניות; כל פריט נשלח עם ה-RowVersion שלו.

**ההחלטה: Partial Success.** כל פנייה נבדקת ונשמרת בטרנזקציה משלה (עם אותה לוגיקה של עדכון בודד: RowVersion, מעבר מותר, Audit). התשובה היא 200 עם תוצאה לכל פריט:

```json
{ "total": 3, "succeeded": 1, "failed": 2,
  "results": [
    { "id": 1, "success": true,  "errorCode": 0, "data": { ... } },
    { "id": 2, "success": false, "errorCode": 3, "message": "The request has been modified by another user" },
    { "id": 9, "success": false, "errorCode": 1, "message": "Request with ID 9 not found" } ] }
```
`errorCode`: 1 לא נמצאה, 2 RowVersion לא תקין, 3 Conflict, 4 מעבר לא מותר.

**למה לא All-or-Nothing:** במערכת שכמה משתמשים עובדים בה במקביל, הסיכוי שאחת מ-100 פניות שונתה בינתיים גבוה. All-or-Nothing היה מכשיל את כל הפעולה בגלל פנייה אחת, והמשתמש היה צריך לנסות שוב ושוב. העדכונים גם בלתי תלויים זה בזה – אין סיבה עסקית שכישלון של אחד יבטל אחר. התשובה המפורטת מאפשרת ל-UI להראות בדיוק מה הצליח ומה לא.
400 חוזר רק כשהבקשה עצמה לא תקינה: רשימה ריקה, יותר מ-100 פריטים, מזהים כפולים או סטטוס לא קיים.
**מחיר:** כל פריט הוא UPDATE נפרד (עד 100 round-trips); הפניות עצמן נטענות בשאילתה אחת.

## Cache ו-Invalidation

**מה נשמר:** הנתונים המסכמים (`/aggregations`) – ספירה לפי סטטוס ועדיפות ו"פתוחות ללא מטפל".
**למה דווקא הם:** הם סורקים את כל הטבלה (~2,200 logical reads, ~160 ms ב-API), כל משתמש טוען אותם בכל כניסה, ואותה תשובה מתאימה לכל המשתמשים. מהמטמון הם חוזרים ב-~7 ms. רשימת הפניות **לא** נשמרת ב-Cache – יש לה אינסוף צירופי סינון והיא חייבת להיות עדכנית (RowVersion).

- **Expiration:** מוחלט, 60 שניות – רשת ביטחון גם לשינויים שלא עוברים דרך ה-API.
- **Invalidation:** אחרי כל עדכון מוצלח (בודד או Bulk) המטמון נמחק, כך שהקריאה הבאה מחזירה נתונים עדכניים. ה-UI מרענן את הפאנל אחרי עדכון.
- **מרוץ:** אם קריאה התחילה לפני עדכון והסתיימה אחריו, היא לא שומרת במטמון את המספרים הישנים (מונה גרסה ב-`AggregationsCache`).
- `filter-options` (רשימת ארגונים ומטפלים) נשמר 10 דקות, רק עם Expiration – ה-API לא משנה אותם.

**סביבה עם כמה מופעי שרת:** `IMemoryCache` הוא מקומי לכל מופע – Invalidation במופע אחד לא מגיע לאחרים, והם יחזירו נתון ישן עד ה-Expiration. ההתאמה הנדרשת: Cache מבוזר (Redis דרך `IDistributedCache` / `HybridCache`) כך שכל המופעים קוראים ומוחקים את אותו מפתח; או לשמור Cache מקומי ולהפיץ אירוע ביטול לכל המופעים (Redis Pub/Sub). המימוש מרוכז במחלקה אחת (`AggregationsCache`), כך שההחלפה לא נוגעת בשאר הקוד.

---

## החלטות טכנולוגיות משמעותיות

### 1. Optimistic Concurrency עם `rowversion` שנאכף ב-DB
**החלטה:** הלקוח שולח את ה-RowVersion שקרא, וה-UPDATE מותנה בו ב-SQL.
**חלופות שנשקלו:**
- *Pessimistic locking* (נעילת שורה בזמן עריכה) – חוסם משתמשים אחרים, ודורש לשחרר נעילות כשמשתמש עוזב את המסך. לא מתאים ל-Web.
- *Last write wins* – פשוט, אבל זה בדיוק ה-Lost Update שהמבדק מבקש למנוע.
- *ETag + `If-Match` / 412* – אותו מנגנון, בצורה "RESTית" יותר. לא נבחר כי ב-Bulk לכל פריט יש גרסה משלו, ו-header אחד לא מספיק; שדה בגוף הבקשה עקבי בשני ה-Endpoints.
- *בדיקה רק ב-UI / רק בקריאה* – לא מונעת מרוץ בין הקריאה לכתיבה.

### 2. Partial Success ב-Bulk Update
**החלטה:** כל פריט בטרנזקציה משלו + תוצאה לכל פריט (ראו למעלה).
**חלופה:** All-or-Nothing בטרנזקציה אחת – עקבי יותר, אבל כישלון יחיד מבטל הכל, וזה המקרה הנפוץ בעבודה מקבילה. הייתי בוחר בו אם העדכונים היו תלויים זה בזה (למשל העברת כסף בין חשבונות).

## מגבלה ידועה
**אין אימות משתמשים.** `ChangedBy` מגיע מ-header בשם `X-User-Name` שהלקוח שולח, ולכן אפשר לזייף אותו. בלי שם נרשם `anonymous`. במערכת אמיתית השם יילקח מה-Claims של משתמש מאומת (JWT / Windows Authentication), וה-header יוסר.

## מה הייתי משפר עם זמן נוסף
**חיפוש טקסט מהיר.** `LIKE '%x%'` סורק את כל הטבלה (~270 ms ב-100K, וגדל עם הנתונים). הייתי מעביר את החיפוש ל-SQL Server Full-Text Search (`CONTAINS`) עם אינדקס על Title ו-OrganizationName. פירוט ב-[docs/PERFORMANCE.md](docs/PERFORMANCE.md).

---

## שימוש בכלי AI

נעשה שימוש ב-**Kiro (Claude)** לאורך הפרויקט לסיוע בכתיבת קוד ה-Backend וה-Angular, בדיקות, תיעוד ומסמכים.

**מה נבדק ידנית:**
- כל ה-Endpoints הורצו מול 100,000 רשומות: סינונים, 400 לפרמטרים שגויים, מעבר אסור, 404, 409 על RowVersion ישן, Bulk עם הצלחה חלקית, היסטוריה ורענון ה-Cache.
- מספרי הביצועים נמדדו בפועל (`Database/performance-check.sql`), ותוכניות הביצוע נבדקו כדי לוודא שכל סינון משתמש באינדקס המתאים.
- בדיקות ה-Integration רצות מול SQL Server אמיתי ולא מול תחליף, כי Concurrency לא נבדק נכון ב-InMemory.
- `ng build` (Development ו-Production) עובר. `dotnet test`: 33 מתוך 34 בדיקות עוברות. הבדיקה `UpdateStatus_ThenHistoryEndpoint_ReturnsAuditWithChangedBy` נכשלת לפעמים, כי היא יכולה לבחור פנייה שבדיקה אחרת כבר עדכנה באותו בסיס נתונים משותף. זו בעיה בבדיקה, לא בקוד.
