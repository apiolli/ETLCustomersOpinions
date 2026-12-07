using System.Data;
using System.Globalization;
using CustomersOpinions.Analytical.Application.Loading;
using CustomersOpinions.Analytical.Infrastructure.Configuration;
using CustomersOpinions.Analytical.Infrastructure.Loading.Base;
using CustomersOpinions.Analytical.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CustomersOpinions.Analytical.Infrastructure.Loading;

public sealed class OpinionFactLoader : FactLoaderBase
{
    private const int SourceIdLength = 20;
    private const int CommentLength = 500;

    public OpinionFactLoader(IDbConnectionFactory connections, IOptions<FactLoadOptions> options,
        ILogger<OpinionFactLoader> logger) : base(connections, options, logger)
    {
    }

    public override string FactName => "Opinion";

    public override string TableName => "dbo.FactOpinion";

    public override int Order => 10;

    protected override async Task<FactCounts> LoadCoreAsync(SqlConnection connection, SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var staged = await QueryAsync(connection, transaction, FactQueries.StagingOpinions,
            r => new StagedOpinion(r.GetString(0), Text(r, 1), Text(r, 2), Text(r, 3), Text(r, 4), Text(r, 5),
                Text(r, 6), Text(r, 7), Text(r, 8)), cancellationToken);

        var loaded = (await QueryAsync(connection, transaction, FactQueries.LoadedOpinions,
            r => ChannelCatalog.Key(r.GetString(0), r.GetString(1), r.GetString(2)), cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var products = (await QueryAsync(connection, transaction, FactQueries.KnownProducts,
            r => r.GetInt32(0), cancellationToken)).ToHashSet();
        var customers = (await QueryAsync(connection, transaction, FactQueries.KnownCustomers,
            r => r.GetInt32(0), cancellationToken)).ToHashSet();
        var dates = (await QueryAsync(connection, transaction, FactQueries.KnownDates,
            r => DateOnly.FromDateTime(r.GetDateTime(0)), cancellationToken)).ToHashSet();
        var channels = (await QueryAsync(connection, transaction, FactQueries.KnownChannels,
            r => $"{r.GetString(0)}|{r.GetString(1)}", cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pending = NewOpinionTable();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int alreadyLoaded = 0, rejected = 0, inserted = 0;

        foreach (var row in staged)
        {
            var sourceId = Clip(row.SourceId, SourceIdLength, string.Empty);
            var channel = ChannelCatalog.For(row.Kind, row.Platform);
            var key = ChannelCatalog.Key(channel.Channel, channel.Platform, sourceId);

            if (sourceId.Length > 0 && loaded.Contains(key))
            {
                alreadyLoaded++;
                continue;
            }

            var reason = Validate(row, sourceId, key, seen, channels, dates, products, customers,
                out var date, out var productId, out var customerId, out var score);
            if (reason is not null)
            {
                rejected++;
                LogRejection(sourceId.Length > 0 ? key : "(no id)", reason);
                continue;
            }

            pending.Rows.Add(sourceId, date.ToDateTime(TimeOnly.MinValue), productId,
                (object?)customerId ?? DBNull.Value, channel.Channel, channel.Platform,
                OpinionClassifier.Classify(row.Classification, score, row.Comment),
                Clip(row.Comment, CommentLength, string.Empty), (object?)score ?? DBNull.Value);

            if (pending.Rows.Count >= Options.BatchSize)
                (inserted, rejected) = Accumulate(await SendAsync(connection, transaction, pending, cancellationToken), inserted, rejected);
        }

        if (pending.Rows.Count > 0)
            (inserted, rejected) = Accumulate(await SendAsync(connection, transaction, pending, cancellationToken), inserted, rejected);

        return new FactCounts(staged.Count, inserted, alreadyLoaded, rejected);
    }

    private static string? Validate(StagedOpinion row, string sourceId, string key, HashSet<string> seen,
        HashSet<string> channels, HashSet<DateOnly> dates, HashSet<int> products, HashSet<int> customers,
        out DateOnly date, out int productId, out int? customerId, out byte? score)
    {
        date = default;
        productId = 0;
        customerId = null;
        score = null;

        if (sourceId.Length == 0)
            return "missing source id";
        if (!seen.Add(key))
            return "duplicated in staging";
        if (!channels.Contains(key[..key.LastIndexOf('|')]))
            return "unknown channel";
        if (!DateOnly.TryParseExact(row.Date?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            return $"invalid date '{row.Date}'";
        if (!dates.Contains(date))
            return $"date {date:yyyy-MM-dd} not in DimTiempo";
        if (!int.TryParse(row.ProductId, out productId) || !products.Contains(productId))
            return $"product '{row.ProductId}' not in DimProducto";
        if (!string.IsNullOrWhiteSpace(row.CustomerId))
        {
            if (!int.TryParse(row.CustomerId, out var parsedCustomer) || !customers.Contains(parsedCustomer))
                return $"customer '{row.CustomerId}' not in DimCliente";
            customerId = parsedCustomer;
        }
        if (string.IsNullOrWhiteSpace(row.Comment))
            return "empty comment";
        if (!string.IsNullOrWhiteSpace(row.Score))
        {
            if (!byte.TryParse(row.Score, out var parsedScore) || parsedScore is < 1 or > 5)
                return $"score '{row.Score}' out of range 1-5";
            score = parsedScore;
        }
        return null;
    }

    private async Task<(int Inserted, int Omitted)> SendAsync(SqlConnection connection, SqlTransaction transaction,
        DataTable batch, CancellationToken cancellationToken)
    {
        await using var command = Procedure(connection, transaction, FactQueries.LoadOpinion);
        var opinions = command.Parameters.Add("@Opiniones", SqlDbType.Structured);
        opinions.TypeName = FactQueries.OpinionTableType;
        opinions.Value = batch;
        var inserted = command.Parameters.Add("@Insertados", SqlDbType.Int);
        inserted.Direction = ParameterDirection.Output;
        var omitted = command.Parameters.Add("@Omitidos", SqlDbType.Int);
        omitted.Direction = ParameterDirection.Output;

        await command.ExecuteNonQueryAsync(cancellationToken);
        batch.Clear();

        var result = ((int)inserted.Value, (int)omitted.Value);
        if (result.Item2 > 0)
            Logger.LogWarning("{Table}: {Count} opinions omitted by {Procedure}", TableName, result.Item2, FactQueries.LoadOpinion);
        return result;
    }

    private static (int Inserted, int Rejected) Accumulate((int Inserted, int Omitted) batch, int inserted, int rejected) =>
        (inserted + batch.Inserted, rejected + batch.Omitted);

    private static DataTable NewOpinionTable()
    {
        var table = new DataTable();
        table.Columns.Add("IdOpinionOrigen", typeof(string));
        table.Columns.Add("Fecha", typeof(DateTime));
        table.Columns.Add("IdProductoOrigen", typeof(int));
        table.Columns.Add("IdClienteOrigen", typeof(int));
        table.Columns.Add("Canal", typeof(string));
        table.Columns.Add("Plataforma", typeof(string));
        table.Columns.Add("Clasificacion", typeof(string));
        table.Columns.Add("Comentario", typeof(string));
        table.Columns.Add("Puntaje", typeof(byte));
        return table;
    }

    private sealed record StagedOpinion(string Kind, string? SourceId, string? CustomerId, string? ProductId,
        string? Date, string? Comment, string? Classification, string? Score, string? Platform);
}
