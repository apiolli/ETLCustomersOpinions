namespace CustomersOpinions.Analytical.Infrastructure.Loading;

internal static class FactQueries
{
    public const string LoadOpinion = "dbo.usp_LoadFactOpinion";
    public const string LoadOpinionKeyword = "dbo.usp_LoadFactOpinionPalabra";
    public const string OpinionTableType = "dbo.FactOpinionTableType";
    public const string KeywordStagingTable = "Staging.OpinionKeywords";

    public const string StagingOpinions = """
        select 'Survey', SurveyId, CustomerId, ProductId, SurveyDate, Comment, Classification, SatisfactionScore, null
        from Staging.Surveys
        union all
        select 'WebReview', ReviewId, CustomerId, ProductId, ReviewDate, Comment, null, Rating, null
        from Staging.WebReviews
        union all
        select 'Social', CommentId, CustomerId, ProductId, CommentDate, Comment, null, null, Platform
        from Staging.SocialComments;
        """;

    public const string LoadedOpinions = """
        select c.Canal, c.Plataforma, f.IdOpinionOrigen
        from dbo.FactOpinion f
        join dbo.DimCanal c on c.CanalKey = f.CanalKey;
        """;

    public const string KnownProducts = "select IdProductoOrigen from dbo.DimProducto;";

    public const string KnownCustomers = "select IdClienteOrigen from dbo.DimCliente where IdClienteOrigen is not null;";

    public const string KnownDates = "select Fecha from dbo.DimTiempo;";

    public const string KnownChannels = "select Canal, Plataforma from dbo.DimCanal;";

    public const string OpinionsWithoutKeywords = """
        select c.Canal, c.Plataforma, f.IdOpinionOrigen, f.Comentario
        from dbo.FactOpinion f
        join dbo.DimCanal c on c.CanalKey = f.CanalKey
        where not exists (select 1 from dbo.FactOpinionPalabra p where p.OpinionKey = f.OpinionKey);
        """;

    public const string OpinionsWithKeywords = "select count(distinct OpinionKey) from dbo.FactOpinionPalabra;";

    public const string KnownKeywords = "select Palabra from dbo.DimPalabraClave;";

    public const string ClearKeywordStaging = "truncate table Staging.OpinionKeywords;";
}
