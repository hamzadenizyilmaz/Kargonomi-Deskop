using System.Globalization;
using System.Text.RegularExpressions;
using KargonomiDesktop.Helpers;

namespace KargonomiDesktop.Models;

public enum VatBasis
{
    Excluded,
    Included,
    Unspecified,
}

public enum OfferState
{
    Priced,

    OutOfService,

    Automatic,

    Unavailable,
}

public sealed record PriceOffer
{
    public const long AutomaticId = -1;

    public required long CarrierId { get; init; }
    public required string Name { get; init; }
    public string? RawPrice { get; init; }
    public required OfferState State { get; init; }
    public decimal? Amount { get; init; }
    public VatBasis Vat { get; init; } = VatBasis.Unspecified;
    public bool IsCheapest { get; init; }
}

public static partial class PriceParser
{
    public static PriceOffer Parse(long id, string name, string? rawPrice)
    {
        var raw = string.IsNullOrWhiteSpace(rawPrice) ? null : rawPrice.Trim();
        var offer = new PriceOffer { CarrierId = id, Name = name, RawPrice = raw, State = OfferState.Unavailable };
        if (id == PriceOffer.AutomaticId)
            return offer with { State = OfferState.Automatic };
        if (raw is null)
            return offer;
        if (TurkishText.Fold(raw).Contains("hizmet disi", StringComparison.Ordinal))
            return offer with { State = OfferState.OutOfService };

        var match = PriceRegex().Match(raw);
        if (!match.Success || !TryAmount(match.Groups["amount"].Value, out var amount) || amount <= 0)
            return offer;

        var vat = match.Groups["excluded"].Success ? VatBasis.Excluded
            : match.Groups["included"].Success ? VatBasis.Included
            : VatBasis.Unspecified;
        return offer with { State = OfferState.Priced, Amount = amount, Vat = vat };
    }

    public static IReadOnlyList<PriceOffer> Rank(IEnumerable<PriceOffer> offers)
    {
        var list = offers.ToList();
        var priced = list.Where(offer => offer.State == OfferState.Priced).ToList();
        var comparable = priced.Count > 0 && priced.Select(offer => offer.Vat).Distinct().Count() == 1;
        var lowest = comparable ? priced.Min(offer => offer.Amount) : null;
        return
        [
            .. list
                .Select(offer => offer with { IsCheapest = lowest is not null && offer.State == OfferState.Priced && offer.Amount == lowest })
                .OrderBy(offer => offer.State switch
                {
                    OfferState.Automatic => 0,
                    OfferState.Priced => 1,
                    OfferState.Unavailable => 2,
                    _ => 3,
                })
                .ThenBy(offer => offer.Vat)
                .ThenBy(offer => offer.Amount)
                .ThenBy(offer => offer.Name, TurkishText.Comparer),
        ];
    }

    private static bool TryAmount(string text, out decimal amount)
    {
        amount = 0;
        if (text.Contains(',', StringComparison.Ordinal))
            text = text.Replace(".", string.Empty, StringComparison.Ordinal).Replace(',', '.');
        else if (AmbiguousThousandsRegex().IsMatch(text))
            return false; // "1.234": bin mi, ondalık mı belli değil
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    [GeneratedRegex(@"^(?:₺\s*)?(?<amount>\d{1,3}(?:\.\d{3})+,\d{1,4}|\d+(?:[.,]\d{1,4})?)\s*(?:TL|TRY|₺)?\s*(?:(?<excluded>\+\s*KDV|KDV\s+hariç)|(?<included>KDV\s+dahil))?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PriceRegex();

    [GeneratedRegex(@"^[1-9]\d{0,2}\.\d{3}\z", RegexOptions.CultureInvariant)]
    private static partial Regex AmbiguousThousandsRegex();
}
