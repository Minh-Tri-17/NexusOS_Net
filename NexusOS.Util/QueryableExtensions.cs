using Microsoft.EntityFrameworkCore;
using NexusOS.MB;
using System.Globalization;
using System.Linq.Expressions;

namespace NexusOS.Util
{
    public static class QueryableExtensions
    {
        /// <summary>
        /// Áp dụng bộ lọc động dựa trên tham số truyền lên từ Client (FilterModel)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <param name="filter"></param>
        /// <returns></returns>
        public static IQueryable<T> ApplyCommonFilters<T>(this IQueryable<T> query, FilterModel filter)
        {
            foreach (var item in filter.Filters)
            {
                var propName = item.FilterName;
                var propType = item.FilterType;
                var propOperator = item.FilterOperator;
                var filterValue = item.FilterValue;

                if (string.IsNullOrEmpty(propName))
                    continue;

                switch (propType, propOperator)
                {
                    case (nameof(FilterType.String), nameof(FilterOperator.Like)):
                        {
                            var propValue = DataHelpers.GetString(filterValue);
                            if (!string.IsNullOrWhiteSpace(propValue))
                            {
                                var targetValue = $"%{propValue.Trim().ToLower()}%";
                                var propNames = propName.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                                query = query.Where(CombineOr<T>(propNames, targetValue));
                            }

                            break;
                        }
                    case (nameof(FilterType.String), nameof(FilterOperator.Equal)):
                        {
                            var propValue = DataHelpers.GetString(filterValue);
                            if (!string.IsNullOrWhiteSpace(propValue))
                            {
                                var targetValue = propValue.Trim().ToLower();
                                query = query.Where(s => EF.Property<string>(s!, propName) != null
                                    && EF.Property<string>(s!, propName).ToLower() == targetValue);
                            }

                            break;
                        }
                    case (nameof(FilterType.String), nameof(FilterOperator.Contains)):
                        {
                            var propValue = DataHelpers.GetString(filterValue);
                            if (!string.IsNullOrWhiteSpace(propValue))
                                query = query.Where(s => EF.Property<string>(s!, propName).Contains(propValue));

                            break;
                        }
                    case (nameof(FilterType.Guid), nameof(FilterOperator.Contains)):
                        {
                            var guids = DataHelpers.GetString(filterValue)
                                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .Select(id => DataHelpers.GetGuid(id.Trim()))
                                .Where(guid => guid != Guid.Empty)
                                .ToList();

                            if (guids.Any())
                                query = query.Where(s => guids.Contains(EF.Property<Guid>(s!, propName)));

                            break;
                        }
                    case (nameof(FilterType.Date), nameof(FilterOperator.Equal)):
                        {
                            var propValue = DataHelpers.GetDateTime(filterValue);
                            if (propValue != DateTime.MinValue)
                            {
                                var startDate = propValue.Date;
                                var endDate = startDate.AddDays(1);
                                query = query.Where(s => EF.Property<DateTime?>(s!, propName) >= startDate
                                    && EF.Property<DateTime?>(s!, propName) < endDate);
                            }

                            break;
                        }
                    case (nameof(FilterType.Date), nameof(FilterOperator.Between)):
                        {
                            var parts = DataHelpers.GetString(filterValue).Split(',', StringSplitOptions.TrimEntries);
                            var fromDate = parts.Length > 0 ? DataHelpers.GetDateTime(parts[0]) : DateTime.MinValue;
                            var toDate = parts.Length > 1 ? DataHelpers.GetDateTime(parts[1]) : DateTime.MinValue;

                            if (fromDate != DateTime.MinValue)
                            {
                                var startDate = fromDate.Date;
                                query = query.Where(s => EF.Property<DateTime?>(s!, propName) >= startDate);
                            }

                            if (toDate != DateTime.MinValue)
                            {
                                var endDate = toDate.Date.AddDays(1);
                                query = query.Where(s => EF.Property<DateTime?>(s!, propName) < endDate);
                            }

                            break;
                        }
                    case (nameof(FilterType.Number), _):
                        {
                            query = ApplyNumberFilter(query, propName, propOperator, filterValue);

                            break;
                        }
                    case (nameof(FilterType.Boolean), nameof(FilterOperator.Equal)):
                        {
                            query = query.Where(s => EF.Property<bool?>(s!, propName) == true);

                            break;
                        }
                    case (nameof(FilterType.Boolean), nameof(FilterOperator.NotEqual)):
                        {
                            query = query.Where(s => EF.Property<bool?>(s!, propName) != true);

                            break;
                        }
                }
            }

            return query;
        }

        /// <summary>
        /// Tạo biểu thức so sánh số động (hỗ trợ int, long, decimal, double, float và cả kiểu nullable)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <param name="propName"></param>
        /// <param name="propOperator"></param>
        /// <param name="filterValue"></param>
        /// <returns></returns>
        private static IQueryable<T> ApplyNumberFilter<T>(IQueryable<T> query, string propName, string? propOperator, object? filterValue)
        {
            var raw = DataHelpers.GetString(filterValue).Trim();
            if (string.IsNullOrWhiteSpace(raw))
                return query;

            var propInfo = typeof(T).GetProperty(propName);
            if (propInfo == null)
                return query;

            // Lấy kiểu gốc nếu thuộc tính là Nullable (vd: int? -> int, decimal? -> decimal)
            var targetType = Nullable.GetUnderlyingType(propInfo.PropertyType) ?? propInfo.PropertyType;
            var parameter = Expression.Parameter(typeof(T), "s");
            var member = Expression.Property(parameter, propInfo);

            // Tạo biểu thức so sánh giữa cột và giá trị hằng đã ép về đúng kiểu cột
            Expression? BuildComparison(string? op, object value)
            {
                var constant = Expression.Constant(value, propInfo.PropertyType);
                return op switch
                {
                    nameof(FilterOperator.Equal) => Expression.Equal(member, constant),
                    nameof(FilterOperator.NotEqual) => Expression.NotEqual(member, constant),
                    nameof(FilterOperator.GreaterThan) => Expression.GreaterThan(member, constant),
                    nameof(FilterOperator.GreaterOrEqual) => Expression.GreaterThanOrEqual(member, constant),
                    nameof(FilterOperator.LessThan) => Expression.LessThan(member, constant),
                    nameof(FilterOperator.LessOrEqual) => Expression.LessThanOrEqual(member, constant),
                    _ => null
                };
            }

            if (propOperator == FilterOperator.Between.ToString())
            {
                var parts = raw.Split(',', StringSplitOptions.TrimEntries);

                if (parts.Length > 0 && TryParseNumber(parts[0], targetType, out var minVal))
                    query = query.Where(Expression.Lambda<Func<T, bool>>(BuildComparison(FilterOperator.GreaterOrEqual.ToString(), minVal!)!, parameter));

                if (parts.Length > 1 && TryParseNumber(parts[1], targetType, out var maxVal))
                    query = query.Where(Expression.Lambda<Func<T, bool>>(BuildComparison(FilterOperator.LessOrEqual.ToString(), maxVal!)!, parameter));

                return query;
            }

            if (!TryParseNumber(raw, targetType, out var parsedValue))
                return query;

            var body = BuildComparison(propOperator, parsedValue!);
            return body != null ? query.Where(Expression.Lambda<Func<T, bool>>(body, parameter)) : query;
        }

        private static bool TryParseNumber(string raw, Type targetType, out object? value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            if (targetType == typeof(int)
                && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            {
                value = i;
                return true;
            }

            if (targetType == typeof(long)
                && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
            {
                value = l;
                return true;
            }

            if (targetType == typeof(decimal)
                && decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var m))
            {
                value = m;
                return true;
            }

            if (targetType == typeof(double)
                && double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
            {
                value = d;
                return true;
            }

            if (targetType == typeof(float)
                && float.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var f))
            {
                value = f;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Tạo biểu thức điều kiện OR (LIKE không phân biệt hoa thường) trên nhiều thuộc tính cùng lúc
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="propNames"></param>
        /// <param name="targetValue"></param>
        /// <returns></returns>
        private static Expression<Func<T, bool>> CombineOr<T>(IEnumerable<string> propNames, string targetValue)
        {
            Expression<Func<T, bool>> predicate = s => false;
            var parameter = predicate.Parameters[0];

            foreach (var name in propNames)
            {
                Expression<Func<T, bool>> itemExpr = s => EF.Functions.Like(EF.Property<string>(s!, name).ToLower(), targetValue);

                var body = Expression.OrElse(predicate.Body, Expression.Invoke(itemExpr, parameter));

                predicate = Expression.Lambda<Func<T, bool>>(body, parameter);
            }

            return predicate;
        }

        /// <summary>
        /// Giới hạn số lượng bản ghi trả về từ Database dựa trên vị trí trang và kích thước trang yêu cầu.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <param name="filter"></param>
        /// <returns></returns>
        public static IQueryable<T> ApplyPaging<T>(this IQueryable<T> query, FilterModel filter)
        {
            if (filter.AllowPaging)
            {
                int skipCount = Math.Max(0, (filter.PageIndex - 1) * filter.PageSize);

                query = query.Skip(skipCount).Take(filter.PageSize);
            }

            return query;
        }

        /// <summary>
        /// Tự động kiểm tra và thêm điều kiện lọc các bản ghi "đã xóa tạm"
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <returns></returns>
        public static IQueryable<T> ApplySoftDelete<T>(this IQueryable<T> query, FilterModel filter)
        {
            var prop = typeof(T).GetProperty(AppConstants.IsDelete);

            if (prop != null)
            {
                bool isDeleted = DataHelpers.GetBool(filter.Filters.FirstOrDefault(s =>
                    s.FilterName == AppConstants.IsDelete)?.FilterValue);

                if (isDeleted)
                {
                    return query.Where(s => EF.Property<bool?>(s!, AppConstants.IsDelete) == true);
                }
                else
                {
                    return query.Where(s => EF.Property<bool?>(s!, AppConstants.IsDelete) != true);
                }
            }

            return query;
        }

        /// <summary>
        /// Tự động kiểm tra và sắp xếp lại các bản ghi 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <returns></returns>
        public static IQueryable<T> ApplySort<T>(this IQueryable<T> query)
        {
            var propUAt = typeof(T).GetProperty(AppConstants.UpdatedAt);
            var propCAt = typeof(T).GetProperty(AppConstants.CreatedAt);

            if (propUAt != null && propCAt != null)
                return query.OrderByDescending(s =>
                     EF.Property<DateTime?>(s!, AppConstants.UpdatedAt) ?? EF.Property<DateTime>(s!, AppConstants.CreatedAt));

            if (propUAt != null)
                return query.OrderByDescending(s => EF.Property<DateTime?>(s!, AppConstants.UpdatedAt));

            if (propCAt != null)
                return query.OrderByDescending(s => EF.Property<DateTime?>(s!, AppConstants.CreatedAt));

            return query;
        }
    }
}
