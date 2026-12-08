using System.Linq.Expressions;

namespace RequestsManagement.Core.Common.Extensions;

/// <summary>
/// Extension methods for IQueryable to simplify query building
/// </summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Conditionally applies a Where clause
    /// </summary>
    public static IQueryable<T> WhereIf<T>(
        this IQueryable<T> query,
        bool condition,
        Expression<Func<T, bool>> predicate)
    {
        return condition ? query.Where(predicate) : query;
    }

    /// <summary>
    /// Applies OrderBy or OrderByDescending based on direction
    /// </summary>
    public static IOrderedQueryable<T> OrderByCustom<T, TKey>(
        this IQueryable<T> query,
        Expression<Func<T, TKey>> keySelector,
        bool descending)
    {
        return descending 
            ? query.OrderByDescending(keySelector) 
            : query.OrderBy(keySelector);
    }
}

/// <summary>
/// Extension methods for nullable int to validate enum values
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Returns null if the value is not a valid enum, otherwise returns the value
    /// </summary>
    public static int? ValidateEnum<TEnum>(this int? value) where TEnum : struct, Enum
    {
        return value.HasValue && Enum.IsDefined(typeof(TEnum), value.Value) ? value : null;
    }
}
