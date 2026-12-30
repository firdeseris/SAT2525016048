using System.ComponentModel;
 
using System.Globalization;
 
using System.Linq.Expressions;
 
using Entities;
namespace EFClasses;
public static class EFQuery
 
{
 
    public static IQueryable<T> Filter<T>(IQueryable<T> query, EFColumn<T> column, string? value)
 
    {
 
        if (!column.Filterable || string.IsNullOrWhiteSpace(value)) return query;
 
        var parameter = Expression.Parameter(typeof(T), "item");
 
        var member = Member(parameter, column.Property);
 
        Expression condition;
 
        if (member.Type == typeof(string))
 
        {
 
            condition = Expression.AndAlso(
 
                Expression.NotEqual(member, Expression.Constant(null, typeof(string))),
 
                Expression.Call(member, nameof(string.Contains), Type.EmptyTypes, Expression.Constant(value.Trim())));
 
        }
 
        else
 
        {
 
            var type = Nullable.GetUnderlyingType(member.Type) ?? member.Type;
 
            object? parsed;
 
            try
 
            {
 
                parsed = TypeDescriptor.GetConverter(type).ConvertFromString(null, CultureInfo.CurrentCulture, value.Trim());
 
            }
 
            catch (Exception ex) when (ex is FormatException or ArgumentException or NotSupportedException)
 
            {
 
                throw new InvalidOperationException("Filtre değeri alanın türüne uygun değil.", ex);
 
            }
 
            Expression constant = Expression.Constant(parsed, type);
 
            if (type != member.Type) constant = Expression.Convert(constant, member.Type);
 
            condition = Expression.Equal(member, constant);
 
        }
 
        return query.Where(Expression.Lambda<Func<T, bool>>(condition, parameter));
 
    }
    public static IOrderedQueryable<T> Sort<T>(IQueryable<T> query, EFColumn<T> column, bool descending)
 
        where T : IBaseEntity
 
    {
 
        var parameter = Expression.Parameter(typeof(T), "item");
 
        var member = Member(parameter, column.Property);
 
        var expression = Expression.Call(typeof(Queryable), descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy),
 
            [typeof(T), member.Type], query.Expression, Expression.Quote(Expression.Lambda(member, parameter)));
 
        var ordered = (IOrderedQueryable<T>)query.Provider.CreateQuery<T>(expression);
 
        // Aynı sıralama değerindeki kayıtlar sayfalar arasında yer değiştirmez.
 
        return column.Property == nameof(IBaseEntity.Id) ? ordered : ordered.ThenBy(item => item.Id);
 
    }
    public static void CopyEditableValues<T>(T target, T source, IReadOnlyList<EFColumn<T>> columns)
 
    {
 
        foreach (var column in columns)
 
            column.CopyValue(target, source);
 
    }
    private static MemberExpression Member(Expression expression, string property)
 
    {
 
        MemberExpression? member = null;
 
        foreach (var part in property.Split('.'))
 
            expression = member = Expression.Property(expression, part);
 
        return member ?? throw new InvalidOperationException("Alan adı boş olamaz.");
 
    }
 
}
 
