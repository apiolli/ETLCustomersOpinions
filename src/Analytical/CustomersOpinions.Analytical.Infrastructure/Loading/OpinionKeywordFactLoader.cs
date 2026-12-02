using System.Data;
using CustomersOpinions.Analytical.Application.Loading;
using CustomersOpinions.Analytical.Infrastructure.Configuration;
using CustomersOpinions.Analytical.Infrastructure.Loading.Base;
using CustomersOpinions.Analytical.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CustomersOpinions.Analytical.Infrastructure.Loading;

public sealed class OpinionKeywordFactLoader : FactLoaderBase
{
    private readonly int _keywordMinLength;

    public OpinionKeywordFactLoader(IDbConnectionFactory connections, IOptions<FactLoadOptions> options,
        IOptions<DimensionLoadOptions> dimensionOptions, ILogger<OpinionKeywordFactLoader> logger)
        : base(connections, options, logger) => _keywordMinLength = dimensionOptions.Value.KeywordMinLength;

    public override string FactName => "OpinionKeyword";

    public override string TableName => "dbo.FactOpinionPalabra";

    public override int Order => 20;

    protected override async Task<FactCounts> LoadCoreAsync(SqlConnection connection, SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var opinions = await QueryAsync(connection, transaction, FactQueries.OpinionsWithoutKeywords,
            r => (Channel: r.GetString(0), Platform: r.GetString(1), SourceId: r.GetString(2), Comment: r.GetString(3)),
            cancellationToken);
        var alreadyLinked = (await QueryAsync(connection, transaction, FactQueries.OpinionsWithKeywords,
            r => r.GetInt32(0), cancellationToken)).Single();
        var keywords = (await QueryAsync(connection, transaction, FactQueries.KnownKeywords,
            r => r.GetString(0), cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var links = NewKeywordTable();
        foreach (var opinion in opinions)
        {
            var words = KeywordExtractor.Extract(opinion.Comment, _keywordMinLength)
                .Where(keywords.Contains)
                .GroupBy(w => w, StringComparer.OrdinalIgnoreCase);
            foreach (var word in words)
                links.Rows.Add(opinion.Channel, opinion.Platform, opinion.SourceId, word.Key, (byte)Math.Min(word.Count(), 255));
        }

        if (links.Rows.Count == 0)
            return new FactCounts(opinions.Count, 0, alreadyLinked, 0, "No new keyword links");

        await ExecuteAsync(connection, transaction, FactQueries.ClearKeywordStaging, cancellationToken);
        using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction)
        {
            DestinationTableName = FactQueries.KeywordStagingTable,
            BulkCopyTimeout = CommandTimeoutSeconds
        })
        {
            foreach (DataColumn column in links.Columns)
                bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
            await bulkCopy.WriteToServerAsync(links, cancellationToken);
        }

        await using var command = Procedure(connection, transaction, FactQueries.LoadOpinionKeyword);
        var newWords = command.Parameters.Add("@PalabrasNuevas", SqlDbType.Int);
        newWords.Direction = ParameterDirection.Output;
        var inserted = command.Parameters.Add("@Insertados", SqlDbType.Int);
        inserted.Direction = ParameterDirection.Output;
        await command.ExecuteNonQueryAsync(cancellationToken);

        var linkedNow = links.AsEnumerable()
            .Select(r => ChannelCatalog.Key((string)r[0], (string)r[1], (string)r[2]))
            .Distinct()
            .Count();
        var withoutKeywords = opinions.Count - linkedNow;
        return new FactCounts(opinions.Count, (int)inserted.Value, alreadyLinked, 0,
            $"{withoutKeywords} opinions without keywords");
    }

    private static DataTable NewKeywordTable()
    {
        var table = new DataTable();
        table.Columns.Add("Canal", typeof(string));
        table.Columns.Add("Plataforma", typeof(string));
        table.Columns.Add("IdOpinionOrigen", typeof(string));
        table.Columns.Add("Palabra", typeof(string));
        table.Columns.Add("Frecuencia", typeof(byte));
        return table;
    }
}
