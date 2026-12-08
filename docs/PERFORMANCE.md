# ביצועים – מדידה על 100,000 רשומות

כל המדידות בוצעו על SQL Server LocalDB עם 100,000 פניות שנוצרו ע"י ה-Seeder.
הסקריפט שמריץ את כל השאילתות (תוכניות ביצוע + `STATISTICS IO/TIME`) נמצא ב-`Database/performance-check.sql`:

```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -d RequestsManagement -i Database\performance-check.sql
```

השאילתות בסקריפט הן באותה צורה ש-EF Core מייצר (פרמטרים, `OFFSET … FETCH`).
זמני ה-API נמדדו מקצה לקצה (HTTP → DB → JSON), חציון של 10 קריאות, מכונת פיתוח מקומית.

## איך נמנעת טעינה של כל הנתונים לזיכרון

- כל הסינון, החיפוש, המיון והדפדוף נבנים כ-`IQueryable` ב-`RequestRepository.GetAllAsync` ומתורגמים ל-SQL אחד. מהשרת חוזרים רק 20 (עד 100) השורות של העמוד.
- `COUNT(*)` לסה"כ התוצאות מחושב ב-DB עם אותו `WHERE`, בלי לטעון שורות.
- ה-Aggregations מחושבים ב-DB עם `GROUP BY` / `COUNT` – לא נטענות שורות ל-.NET.
- Bulk Update טוען רק את הפניות שנשלחו, בשאילתה אחת (`WHERE Id IN (...)`).
- `AsNoTracking()` בכל שאילתות הקריאה.
- הלקוח (Angular) לא מסנן, לא ממיין ולא מדפדף – הוא רק שולח פרמטרים.

## אינדקסים

| אינדקס | שאילתה שהוא משרת |
|---|---|
| `PK_Requests (Id)` – Clustered | שליפה/עדכון לפי מזהה, שובר שוויון במיון |
| `IX_Requests_CreatedAt` | תצוגת ברירת המחדל: `ORDER BY CreatedAt DESC` + דפדוף, סינון טווח תאריכים |
| `IX_Requests_Status_CreatedAt` | סינון לפי סטטוס + מיון ברירת מחדל, `GROUP BY Status` |
| `IX_Requests_Priority_CreatedAt` | סינון לפי עדיפות + מיון ברירת מחדל, `GROUP BY Priority` |
| `IX_Requests_OrganizationName_CreatedAt` | סינון לפי ארגון (+ טווח תאריכים) + מיון ברירת מחדל |
| `IX_Requests_AssignedTo_CreatedAt` | סינון לפי מטפל, ספירת "פתוחות ללא מטפל" |
| `IX_RequestStatusHistory_RequestId_ChangedAt` | היסטוריית פנייה: `WHERE RequestId = @id ORDER BY ChangedAt DESC` |

הסיבה לאינדקסים מורכבים `(עמודת סינון, CreatedAt)`: בסינון + מיון ברירת מחדל SQL Server מבצע **Seek** לערך המסונן וקורא את השורות **כבר ממוינות** – בלי Sort ובלי לקרוא את כל התוצאות. לכן `TOP 20` עוצר אחרי 20 שורות.

האינדקסים המורכבים מתחילים בעמודות הסינון ומכסים את המקרים הנפוצים ללא צורך באינדקסים נפרדים.

## פעולה 1: שליפת פניות – `GET /api/requests`

| תרחיש | תוכנית ביצוע | Logical reads | זמן SQL | זמן API (חציון) |
|---|---|---|---|---|
| עמוד 1, ללא סינון | `Index Scan IX_Requests_CreatedAt (BACKWARD)` → `Top 20` → Key Lookup | 176 | ~5 ms | 23 ms |
| סינון לפי סטטוס | `Index Seek IX_Requests_Status_CreatedAt` → `Top 20` → Key Lookup | 71 (+190 ל-COUNT) | ~3 ms | 14 ms |
| ארגון + טווח תאריכים | `Index Seek IX_Requests_OrganizationName_CreatedAt` (שני התנאים ב-Seek) | 71 | ~4 ms | 11 ms |
| חיפוש טקסט `LIKE '%ביטוח%'` | `Clustered Index Scan` – כל הטבלה | 1,740 | ~270 ms | 277 ms |
| עמוד 2,500 (OFFSET 49,980) | `Index Scan` + Key Lookup ל-50,000 שורות | **159,226** | ~290 ms | 136 ms |

אין שלב `Sort` באף אחת מהתוכניות – המיון מגיע מהאינדקס.

## פעולה 2: נתונים מסכמים – `GET /api/requests/aggregations`

| | תוכנית ביצוע | Logical reads | זמן |
|---|---|---|---|
| `GROUP BY Status` | `Index Scan IX_Requests_Status_CreatedAt` + Stream Aggregate | 747 | ~33 ms |
| `GROUP BY Priority` | `Index Scan IX_Requests_Priority_CreatedAt` + Stream Aggregate | 731 | ~22 ms |
| פתוחות ללא מטפל | `Index Seek` על שני אינדקסים + Hash Match | 729 | ~34 ms |
| **API – בלי Cache** (מיד אחרי עדכון) | | | **160 ms** |
| **API – מה-Cache** | | | **7 ms** |

Stream Aggregate עובד על האינדקס הצר (שכבר ממוין לפי עמודת הקיבוץ) במקום על הטבלה המלאה – לכן אין Sort/Hash.
השאילתות האלה עדיין סורקות את כל הטבלה, ולכן הן ה-Cache candidate הטבעי (ראו README – Cache).

## Bottlenecks שזוהו והצעות לשיפור

1. **חיפוש טקסט חופשי (`LIKE '%x%'`)** – wildcard בתחילת הביטוי לא יכול להשתמש באינדקס, ולכן נסרקת כל הטבלה (~270 ms ב-100K, וזה גדל ליניארית).
   **שיפור:** SQL Server Full-Text Search (`CONTAINS`) על Title ו-OrganizationName, או חיפוש לפי תחילית (`LIKE 'x%'`) שכן משתמש באינדקס. לא מומש כדי לא להוסיף תלות ב-Full-Text (לא מותקן ב-LocalDB כברירת מחדל).
2. **דפדוף עמוק (`OFFSET` גבוה)** – SQL Server קורא ומדלג על כל השורות שלפני העמוד: 159K logical reads בעמוד 2,500 לעומת 176 בעמוד 1.
   **שיפור:** Keyset pagination – "העמוד הבא אחרי (CreatedAt, Id) האחרונים" (`WHERE (CreatedAt, Id) < (@lastCreatedAt, @lastId)`) – עלות קבועה בכל עמוד. החיסרון: אין קפיצה ישירה לעמוד N, ולכן לא שיניתי את ה-UI הקיים.
3. **`COUNT(*)` בכל בקשת עמוד** – שאילתה שנייה על כל התוצאות המסוננות. ב-100K זה זניח (≤190 reads), בטבלה גדולה בהרבה אפשר להחזיר ספירה משוערת או לשמור אותה ב-Cache לכל צירוף סינון.
