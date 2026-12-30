using System.Globalization;
using Attributes;
using DbModels;
using DbProviders;
using Entities;
using Enums;
using Extensions;
using Microsoft.Extensions.Localization;
using Resources;

namespace Charts;

public sealed class RequestChartDataService(
    IDbProvider<ServiceRequest> requestProvider,
    IDbProvider<ServiceUnit> unitProvider,
    IStringLocalizer<ResourceX> localizer)
{
    private const int PageSize = 1000;

    public async Task<RequestChartData> GetAsync(CultureInfo culture)
    {
        var requestsModel = new DbModel<ServiceRequest>
        {
            GetProcedure = "Municipality.Sp_Get_Requests"
        };
        requestsModel.Pagination.PageSize = PageSize;

        var unitsModel = new DbModel<ServiceUnit>
        {
            GetProcedure = "Municipality.Sp_Get_ServiceUnits"
        };
        unitsModel.Pagination.PageSize = PageSize;

        var requests = await ReadAllAsync(requestProvider, requestsModel);
        var units = await ReadAllAsync(unitProvider, unitsModel);

        return new RequestChartData(
            ByUnit(requests, units),
            ByStatus(requests),
            ByMonth(requests, culture));
    }

    private static async Task<List<T>> ReadAllAsync<T>(IDbProvider<T> provider, DbModel<T> model)
    {
        var items = new List<T>();
        do
        {
            await provider.GetItemsAsync(model);
            if (model.IsError)
                throw new InvalidOperationException(model.Message ?? "Grafik verileri yüklenemedi.");

            items.AddRange(model.Items.Select(row => row.Item));
            if (model.Pagination.PageNumber >= model.Pagination.TotalPageCount)
                break;

            model.Pagination.PageNumber++;
        }
        while (true);

        return items;
    }

    private IReadOnlyList<ChartSeries> ByUnit(
        IReadOnlyList<ServiceRequest> requests,
        IReadOnlyList<ServiceUnit> units)
    {
        var counts = requests.Where(request => request.ServiceUnitId.HasValue)
            .GroupBy(request => request.ServiceUnitId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());
        var duplicateNames = units.Where(unit => !string.IsNullOrWhiteSpace(unit.Name))
            .GroupBy(unit => unit.Name!, StringComparer.CurrentCultureIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase);

        return
        [
            new ChartSeries
            {
                Name = "RequestCount",
                LocalizeName = true,
                Points = units
                    .OrderByDescending(unit => counts.GetValueOrDefault(unit.Id))
                    .ThenBy(unit => unit.Name, StringComparer.CurrentCulture)
                    .Select(unit => new ChartPoint(
                        duplicateNames.Contains(unit.Name ?? "") ? $"{unit.Name} ({unit.Id})" : unit.Name ?? localizer["UnitNumber", unit.Id].Value,
                        counts.GetValueOrDefault(unit.Id)))
                    .ToArray()
            }
        ];
    }

    private static IReadOnlyList<ChartSeries> ByStatus(IReadOnlyList<ServiceRequest> requests)
    {
        var points = Enum.GetValues<RequestStatus>()
            .Select(status => new ChartPoint(
                status.GetAttribute<LocalizationAttribute>()!.Key,
                requests.Count(request => request.Status == status.ToInt())))
            .Select(point => point with { LocalizeCategory = true })
            .ToArray();

        return [new ChartSeries { Name = "RequestCount", LocalizeName = true, Points = points }];
    }

    private static IReadOnlyList<ChartSeries> ByMonth(IReadOnlyList<ServiceRequest> requests, CultureInfo culture)
    {
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var firstMonth = currentMonth.AddMonths(-11);
        var counts = requests
            .Where(request => request.CreatedDateTime >= firstMonth && request.CreatedDateTime < currentMonth.AddMonths(1))
            .GroupBy(request => new DateTime(request.CreatedDateTime.Year, request.CreatedDateTime.Month, 1))
            .ToDictionary(group => group.Key, group => group.Count());
        return
        [
            new ChartSeries
            {
                Name = "RequestCount",
                LocalizeName = true,
                Points = Enumerable.Range(0, 12)
                    .Select(offset => firstMonth.AddMonths(offset))
                    .Select(month => new ChartPoint(month.ToString("MMMM yyyy", culture), counts.GetValueOrDefault(month)))
                    .ToArray()
            }
        ];
    }
}

public sealed record RequestChartData(
    IReadOnlyList<ChartSeries> ByUnit,
    IReadOnlyList<ChartSeries> ByStatus,
    IReadOnlyList<ChartSeries> ByMonth);
