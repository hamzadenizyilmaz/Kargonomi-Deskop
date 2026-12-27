using System.Text.Json;
using FluentValidation;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Helpers;
using KargonomiDesktop.Models;

namespace KargonomiDesktop.Validation;

public sealed class ShipmentInputValidator : AbstractValidator<ShipmentInput>
{
    public ShipmentInputValidator()
    {
        RuleFor(x => x.WarehouseId).GreaterThan(0).WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Choose)
            .When(x => x.WarehouseId is not null);
        RuleFor(x => x.Sender).Null().WithErrorCode(ErrorCodes.InvalidInput).WithMessage("Depo ve gönderici bilgisi birlikte gönderilemez.")
            .When(x => x.WarehouseId is not null);
        RuleFor(x => x.Sender).NotNull().WithErrorCode(ErrorCodes.RequiredFields).WithMessage("Depo seçin veya gönderici girin.")
            .When(x => x.WarehouseId is null);
        RuleFor(x => x.Sender!).SetValidator(new PartyValidator(twoWords: false)).When(x => x.WarehouseId is null && x.Sender is not null);
        RuleFor(x => x.Buyer).NotNull().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required);
        RuleFor(x => x.Buyer!).SetValidator(new PartyValidator(twoWords: true)).When(x => x.Buyer is not null);
        RuleFor(x => x.Packages).NotEmpty().WithErrorCode(ErrorCodes.InvalidPackages).WithMessage("En az bir paket ekleyin.");
        RuleForEach(x => x.Packages).SetValidator(new PackageValidator());
    }
}

public sealed class PartyValidator : AbstractValidator<PartyInput>
{
    public PartyValidator(bool twoWords)
    {
        RuleFor(x => x.Name).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required)
            .Length(5, 255).WithErrorCode(ErrorCodes.InvalidName).WithMessage("5-255 karakter olmalı.")
            .Must(name => !twoWords || name!.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2)
            .WithErrorCode(ErrorCodes.InvalidName).WithMessage("Ad ve soyad girin.")
            .NoControlCharacters();
        RuleFor(x => x.Phone).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required)
            .TenDigitPhone();
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .MaximumLength(255).WithErrorCode(ErrorCodes.InvalidEmail).WithMessage("En fazla 255 karakter.")
            .Must(Rules.IsEmail).WithErrorCode(ErrorCodes.InvalidEmail).WithMessage("E-posta geçersiz.")
            .When(x => x.Email is not null);
        RuleFor(x => x.TaxNumber).TaxNumber().When(x => x.TaxNumber is not null);
        RuleFor(x => x.TaxPlace).MaximumLength(20).WithErrorCode(ErrorCodes.InvalidInput).WithMessage("En fazla 20 karakter.")
            .NoControlCharacters().When(x => x.TaxPlace is not null);
        RuleFor(x => x.Address).AddressText();
        RuleFor(x => x.StateId).Must(id => id > 0).WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Choose);
        RuleFor(x => x.CityId).Must(id => id > 0).WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Choose);
    }
}

public sealed class PackageValidator : AbstractValidator<PackageInput>
{
    public PackageValidator()
    {
        RuleFor(x => x.Desi).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.InvalidPackages).WithMessage(Messages.Required)
            .Must(value => InputNormalizer.TryDecimal(value, out var desi) && desi > 0)
            .WithErrorCode(ErrorCodes.InvalidPackages).WithMessage("Sıfırdan büyük bir sayı girin.");
        RuleFor(x => x.Content).NoControlCharacters().When(x => x.Content is not null);
        RuleFor(x => x.Barcode).NoControlCharacters().When(x => x.Barcode is not null);
    }
}

public sealed class WarehouseInputValidator : AbstractValidator<WarehouseInput>
{
    public WarehouseInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required)
            .MaximumLength(255).WithErrorCode(ErrorCodes.InvalidName).WithMessage("En fazla 255 karakter.").NoControlCharacters();
        RuleFor(x => x.ContactName).NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required)
            .MaximumLength(255).WithErrorCode(ErrorCodes.InvalidName).WithMessage("En fazla 255 karakter.").NoControlCharacters();
        RuleFor(x => x.ContactPhone).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required).TenDigitPhone();
        RuleFor(x => x.Address).AddressText();
        RuleFor(x => x.StateId).Must(id => id > 0).WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Choose);
        RuleFor(x => x.CityId).Must(id => id > 0).WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Choose);
        RuleFor(x => x.TaxNumber).TaxNumber().When(x => x.TaxNumber is not null);
    }
}

public sealed class WebhookInputValidator : AbstractValidator<WebhookInput>
{
    public WebhookInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required)
            .MaximumLength(255).WithErrorCode(ErrorCodes.InvalidName).WithMessage("En fazla 255 karakter.").NoControlCharacters();
        RuleFor(x => x.Url).Must(WebhookRules.IsPublicHttpsUrl).WithErrorCode(ErrorCodes.InvalidWebhookUrl)
            .WithMessage("Herkese açık bir https adresi girin.");
        RuleFor(x => x.EventType).Must(type => WebhookRules.EventTypes.Contains(type)).WithErrorCode(ErrorCodes.InvalidInput)
            .WithMessage("Olay türü desteklenmiyor.");
    }
}

public sealed class AppSettingsValidator : AbstractValidator<AppSettings>
{
    public AppSettingsValidator()
    {
        RuleFor(x => x.Theme).IsInEnum().WithMessage("Tema geçersiz.");
        RuleFor(x => x.TimeoutSeconds).InclusiveBetween(5, 120).WithMessage("5-120 saniye arasında olmalı.");
        RuleFor(x => x.DefaultWarehouseId).GreaterThan(0).When(x => x.DefaultWarehouseId is not null).WithMessage(Messages.Choose);
        RuleFor(x => x.DefaultPrinter).MaximumLength(260).WithMessage("Yazıcı adı geçersiz.");
        RuleFor(x => x.PrintCopies).InclusiveBetween(1, 20).WithMessage("1-20 arasında olmalı.");
        RuleFor(x => x.LogRetentionDays).InclusiveBetween(1, 90).WithMessage("1-90 gün arasında olmalı.");
        RuleFor(x => x.Barcode).NotNull().WithMessage(Messages.Required);
    }
}

internal static class Messages
{
    public const string Required = "Bu alan zorunlu.";
    public const string Choose = "Seçim yapın.";
}

public static class Rules
{
    public static bool IsEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
            return false;
        var at = value.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0 || at != value.LastIndexOf('@'))
            return false;
        var domain = value[(at + 1)..];
        return domain.Contains('.', StringComparison.Ordinal) && domain.Split('.').All(part => part.Length > 0)
            && domain.All(c => char.IsLetterOrDigit(c) || c is '.' or '-');
    }

    internal static IRuleBuilderOptions<T, string?> NoControlCharacters<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is null || !value.Any(char.IsControl))
            .WithErrorCode(ErrorCodes.InvalidInput).WithMessage("Geçersiz karakter içeriyor.");

    internal static IRuleBuilderOptions<T, string?> TenDigitPhone<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is { Length: 10 } && InputNormalizer.IsAsciiDigits(value))
            .WithErrorCode(ErrorCodes.InvalidPhone).WithMessage("10 haneli numara girin.");

    internal static IRuleBuilderOptions<T, string?> TaxNumber<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is { Length: 10 or 11 } && InputNormalizer.IsAsciiDigits(value))
            .WithErrorCode(ErrorCodes.InvalidTaxNumber).WithMessage("10 veya 11 hane olmalı.");

    internal static IRuleBuilderOptions<T, string?> AddressText<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(Messages.Required)
            .Length(10, 512).WithErrorCode(ErrorCodes.InvalidAddress).WithMessage("10-512 karakter olmalı.")
            .NoControlCharacters();

    public static void Ensure<T>(IValidator<T> validator, T value, string? code = null)
    {
        var result = validator.Validate(value);
        if (result.IsValid)
            return;
        throw new AppException(code ?? result.Errors[0].ErrorCode)
        {
            FieldErrors = result.Errors
                .GroupBy(error => FieldPath(error.PropertyName), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray(), StringComparer.Ordinal),
        };
    }

    internal static string FieldPath(string propertyName) => string.Join('.', propertyName
        .Replace("[", ".", StringComparison.Ordinal)
        .Replace("]", string.Empty, StringComparison.Ordinal)
        .Split('.')
        .Select(JsonNamingPolicy.CamelCase.ConvertName));
}

public static class Normalize
{
    public static ShipmentInput Shipment(ShipmentInput input) => input with
    {
        Sender = input.WarehouseId is not null || input.Sender is null ? null : Party(input.Sender),
        Buyer = input.Buyer is null ? null : Party(input.Buyer),
        Packages = input.Packages?.Select(Package).ToArray(),
    };

    public static PartyInput Party(PartyInput party) => party with
    {
        Name = CollapseSpaces(party.Name),
        Email = InputNormalizer.Optional(party.Email),
        Phone = InputNormalizer.Phone(party.Phone),
        TaxNumber = InputNormalizer.Optional(party.TaxNumber),
        TaxPlace = InputNormalizer.Optional(party.TaxPlace),
        Address = CollapseSpaces(party.Address),
    };

    public static WarehouseInput Warehouse(WarehouseInput input) => input with
    {
        Name = CollapseSpaces(input.Name),
        ContactName = CollapseSpaces(input.ContactName),
        ContactPhone = InputNormalizer.Phone(input.ContactPhone),
        Address = CollapseSpaces(input.Address),
        TaxNumber = InputNormalizer.Optional(input.TaxNumber),
    };

    public static WebhookInput Webhook(WebhookInput input) => input with
    {
        Name = CollapseSpaces(input.Name),
        Url = InputNormalizer.Optional(input.Url),
    };

    private static PackageInput Package(PackageInput package) => new()
    {
        Desi = InputNormalizer.TryDecimal(package.Desi, out var desi)
            ? desi.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : package.Desi,
        Content = InputNormalizer.Optional(package.Content),
        Barcode = InputNormalizer.Optional(package.Barcode),
    };

    private static string? CollapseSpaces(string? value) =>
        value is null ? null : string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
