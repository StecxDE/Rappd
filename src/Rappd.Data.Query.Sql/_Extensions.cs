namespace Rappd.Data.Query;

public static class _Extensions
{
    extension<TQueryable, TFilters, TType>(IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression expression)
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        internal (string sql, object?[] parameters)? ToSql(string columnName, char parameterChar = ':')
        {
            switch(expression)
            {
                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.EqualsExpression eq:
                    return ($"{columnName} = {parameterChar}value", [eq.Value]);

                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.NotEqualsExpression ne:
                    return ($"{columnName} != {parameterChar}value", [ne.Value]);

                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.InExpression @in:
                    return ($"{columnName} IN ({string.Join(", ", @in.Values.Select(v => $"{parameterChar}value"))})", [@in.Values]);

                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.OrExpression or:
                    var orSqls = new List<(string sql, object?[] parameters)>();
                    foreach (var orExpression in or.Expressions)
                        if(orExpression.ToSql(columnName, parameterChar) is (string, object?[]) result)
                        orSqls.Add(result);
                    return (
                        $"({string.Join(" OR ", orSqls.Select(s => s.sql))})",
                        [..orSqls.SelectMany(s => s.parameters)]
                    );

                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.AndExpression and:
                    var andSqls = new List<(string sql, object?[] parameters)>();
                    foreach (var orExpression in and.Expressions)
                        if (orExpression.ToSql(columnName, parameterChar) is (string, object?[]) result)
                            andSqls.Add(result);
                    return (
                        $"({string.Join(" AND ", andSqls.Select(s => s.sql))})",
                        [.. andSqls.SelectMany(s => s.parameters)]
                    );

                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.NullExpression @null:
                    return ($"{columnName} IS NULL", []);

                case IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType>.FilterExpression.NotNullExpression nnull:
                    return ($"{columnName} IS NOT NULL", []);
            }

            return null;
        }
    }

    extension<TQueryable, TFilters, TType>(IQueryable<TQueryable, TFilters>.PropertyFilters.Filter<TType> filter)
        where TQueryable : IQueryable<TQueryable, TFilters>
        where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
    {
        public (string sql, object?[] parameters)? ToSql(string columnName, char parameterChar = ':')
            => filter.Expression?.ToSql(columnName, parameterChar);
    }
}
