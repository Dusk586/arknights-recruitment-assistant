using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace RecruitmentAssistant.Core;

public sealed record OperatorCatalog(
    IReadOnlyList<Operator> Operators,
    string SourceName,
    DateTimeOffset LoadedAt);

public static class OperatorCatalogLoader
{
    private const string ResourceName =
        "RecruitmentAssistant.Core.Data.operators.source.json";

    public static OperatorCatalog LoadEmbedded()
    {
        using var stream = Assembly.GetExecutingAssembly()
                               .GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException(
                               $"埋め込み求人データが見つかりません: {ResourceName}");

        var sourceOperators = JsonSerializer.Deserialize<SourceOperator[]>(
                                  stream,
                                  new JsonSerializerOptions
                                  {
                                      PropertyNameCaseInsensitive = true
                                  })
                              ?? throw new InvalidDataException(
                                  "求人データを読み取れませんでした。");

        Validate(sourceOperators);

        var operators = sourceOperators
            .Select(source =>
            {
                var tags = new HashSet<string>(source.Tags, StringComparer.Ordinal)
                {
                    source.Type
                };

                if (source.Rarity == 6)
                {
                    tags.Add("上級エリート");
                }
                else if (source.Rarity == 5)
                {
                    tags.Add("エリート");
                }

                return new Operator(
                    source.Name,
                    source.Rarity,
                    tags,
                    AvailableFrom: ParseAvailableFrom(source));
            })
            .ToArray();

        return new OperatorCatalog(
            operators,
            "recruit-arknights.vercel.app / arknights.wikiru.jp 照合済み",
            DateTimeOffset.Now);
    }

    private static void Validate(IReadOnlyList<SourceOperator> operators)
    {
        if (operators.Count < 156)
        {
            throw new InvalidDataException(
                $"求人データ件数が確認済みの最低数を下回っています。minimum=156, actual={operators.Count}");
        }

        var expectedCounts = new Dictionary<int, int>
        {
            [1] = 7,
            [2] = 5,
            [3] = 16,
            [4] = 41,
            [5] = 54,
            [6] = 33
        };

        foreach (var (rarity, expectedCount) in expectedCounts)
        {
            var actualCount = operators.Count(op => op.Rarity == rarity);
            if (actualCount < expectedCount)
            {
                throw new InvalidDataException(
                    $"★{rarity}の人数が確認済みの最低数を下回っています。minimum={expectedCount}, actual={actualCount}");
            }
        }

        var duplicateIds = operators.GroupBy(op => op.Id).FirstOrDefault(group => group.Count() > 1);
        if (duplicateIds is not null)
        {
            throw new InvalidDataException($"重複IDがあります: {duplicateIds.Key}");
        }

        var duplicateNames = operators
            .GroupBy(op => op.Name, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateNames is not null)
        {
            throw new InvalidDataException($"重複名があります: {duplicateNames.Key}");
        }

        if (operators.Any(op =>
                string.IsNullOrWhiteSpace(op.Name) ||
                string.IsNullOrWhiteSpace(op.Type) ||
                string.IsNullOrWhiteSpace(op.AddDay) ||
                op.Tags.Count == 0))
        {
            throw new InvalidDataException("必須項目が空のオペレーターが存在します。");
        }
    }

    private static DateTimeOffset ParseAvailableFrom(
        SourceOperator source)
    {
        if (!DateOnly.TryParseExact(
                source.AddDay,
                "yyyy/MM/dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            throw new InvalidDataException(
                $"公開求人追加日を読み取れません: {source.Name} / {source.AddDay}");
        }

        return new DateTimeOffset(
            date.Year,
            date.Month,
            date.Day,
            16,
            0,
            0,
            TimeSpan.FromHours(9));
    }

    private sealed record SourceOperator(
        int Id,
        string Name,
        int Rarity,
        string Type,
        IReadOnlyList<string> Tags,
        string AddDay);
}
