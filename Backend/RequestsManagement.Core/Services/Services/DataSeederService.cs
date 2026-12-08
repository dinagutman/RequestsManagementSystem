using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RequestsManagement.Core.Common.DbEntities;
using RequestsManagement.Core.DB;

namespace RequestsManagement.Core.Services.Services;

/// <summary>
/// Creates the test data.
/// - Reproducible: a fixed random seed generates the same titles/organizations/statuses every run.
/// - Re-creatable: <see cref="ReseedAsync"/> deletes all data and generates it again
///   (run the API with "--reseed").
/// - Fast: rows are written with SqlBulkCopy (100K rows in a few seconds) instead of EF change tracking.
/// </summary>
public class DataSeederService
{
    private const int RandomSeed = 20260101;

    private static readonly string[] Organizations =
    {
        "חברת הייטק בע\"מ", "בנק ישראל", "עיריית תל אביב", "משרד הבריאות",
        "חברת ביטוח ישיר", "סלקום", "פרטנר", "הוט", "אל על", "בזק",
        "טבע תעשיות", "כלל ביטוח", "מגדל", "הראל", "דואר ישראל",
        "רכבת ישראל", "אגד", "דן", "שופרסל", "רמי לוי"
    };

    private static readonly string[] TitlePrefixes =
    {
        "בקשה לאישור", "פנייה בנושא", "תלונה על", "בירור לגבי",
        "עדכון פרטי", "שינוי בנושא", "ביטול", "הרשמה ל", "חידוש"
    };

    private static readonly string[] TitleSuffixes =
    {
        "חשבון", "שירות", "תשלום", "רישום", "מנוי", "חוזה",
        "ביטוח", "הלוואה", "פיקדון", "משכורת", "חופשה"
    };

    private static readonly string[] Handlers =
    {
        "דנה כהן", "יוסי לוי", "מיכל אברהם", "אבי מזרחי", "נועה פרץ", "רון ביטון",
        "שירה דהן", "עומר אזולאי", "תמר גבאי", "איתי שלום", "ליאת חדד", "גיל עמר"
    };

    private readonly AppDbContext _context;
    private readonly ILogger<DataSeederService> _logger;

    public DataSeederService(AppDbContext context, ILogger<DataSeederService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Seeds the database with the specified number of requests if it is empty.
    /// </summary>
    public async Task SeedAsync(int count, CancellationToken cancellationToken = default)
    {
        if (count <= 0 || await _context.Requests.AnyAsync(cancellationToken))
            return;

        await BulkInsertAsync(count, cancellationToken);
    }

    /// <summary>
    /// Deletes all requests and their history and generates the test data again.
    /// </summary>
    public async Task ReseedAsync(int count, CancellationToken cancellationToken = default)
    {
        await _context.RequestStatusHistory.ExecuteDeleteAsync(cancellationToken);
        await _context.Requests.ExecuteDeleteAsync(cancellationToken);
        await _context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('Requests', RESEED, 0)", cancellationToken);

        await BulkInsertAsync(count, cancellationToken);
    }

    private async Task BulkInsertAsync(int count, CancellationToken cancellationToken)
    {
        var started = DateTime.UtcNow;
        DataTable table = BuildRows(count);

        var connection = (SqlConnection)_context.Database.GetDbConnection();
        bool openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
            await connection.OpenAsync(cancellationToken);

        try
        {
            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "Requests",
                BatchSize = 10_000,
                BulkCopyTimeout = 300
            };

            foreach (DataColumn column in table.Columns)
                bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);

            await bulkCopy.WriteToServerAsync(table, cancellationToken);
        }
        finally
        {
            if (openedHere)
                await connection.CloseAsync();
        }

        _logger.LogInformation("Seeded {Count} requests in {Elapsed:N1}s", count, (DateTime.UtcNow - started).TotalSeconds);
    }

    private static DataTable BuildRows(int count)
    {
        var random = new Random(RandomSeed);
        DateTime today = DateTime.UtcNow.Date;

        var table = new DataTable();
        table.Columns.Add(nameof(Request.Title), typeof(string));
        table.Columns.Add(nameof(Request.OrganizationName), typeof(string));
        table.Columns.Add(nameof(Request.Status), typeof(int));
        table.Columns.Add(nameof(Request.Priority), typeof(int));
        table.Columns.Add(nameof(Request.AssignedTo), typeof(string));
        table.Columns.Add(nameof(Request.CreatedAt), typeof(DateTime));
        table.Columns.Add(nameof(Request.UpdatedAt), typeof(DateTime));

        for (int i = 0; i < count; i++)
        {
            string title = $"{TitlePrefixes[random.Next(TitlePrefixes.Length)]} {TitleSuffixes[random.Next(TitleSuffixes.Length)]} #{i + 1}";
            string organization = Organizations[random.Next(Organizations.Length)];
            var status = (RequestStatus)random.Next(0, 4);
            var priority = (RequestPriority)random.Next(0, 3);

            // New requests are usually not assigned yet; ~10% of the others are unassigned as well.
            object assignedTo = status == RequestStatus.New && random.Next(100) < 60 || random.Next(100) < 10
                ? DBNull.Value
                : Handlers[random.Next(Handlers.Length)];

            DateTime createdAt = today.AddDays(-random.Next(1, 731)).AddMinutes(random.Next(0, 24 * 60));
            DateTime updatedAt = status == RequestStatus.New ? createdAt : createdAt.AddHours(random.Next(1, 24 * 14));
            if (updatedAt > DateTime.UtcNow)
                updatedAt = DateTime.UtcNow;

            table.Rows.Add(title, organization, (int)status, (int)priority, assignedTo, createdAt, updatedAt);
        }

        return table;
    }
}
