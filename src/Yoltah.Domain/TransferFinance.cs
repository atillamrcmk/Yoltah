namespace Yoltah.Domain;

public enum TransferClass
{
    State,
    Special,
    Mixed,
    StatutoryException,
    PendingReview
}

public enum LodgingFunding
{
    Unspecified,
    PaidToPersonnel,
    ProvidedByInstitution,
    None
}

public enum FuelRateUnit
{
    LitersPer100Km,
    LitersPerKm
}

public enum TransferExpenseKind
{
    Fuel,
    Toll,
    DriverAllowance,
    OtherPersonnelAllowance,
    Lodging,
    StampDuty,
    Advance,
    Settlement,
    Refund,
    Other
}

[Flags]
public enum TransferVerification
{
    None = 0,
    ObservedInDocument = 1,
    ArithmeticVerified = 2,
    LegalBasisVerified = 4,
    PendingInstitution = 8,
    ClosedToFinalization = 16
}

public enum FinancialReconciliationStatus
{
    NotRun,
    Passed,
    Failed,
    PendingReview
}

public enum CalculationLevel
{
    DocumentReproduction,
    IndependentArithmetic,
    LegalApplication
}

public enum FuelValuation
{
    DocumentedActual,
    PerKilometerAmount,
    ConsumptionAndPrice
}

public enum ParticipationChoice
{
    Unspecified,
    Included,
    Excluded
}

public sealed record StampTariff(string Version, decimal Rate, string Source, TransferVerification Verification);

public static class StampTariffCatalog
{
    public static StampTariff ReferenceDocumentAugust2026 { get; } = new(
        "DV-REF-2026-08",
        0.00759m,
        "12.08.2026 kurum referans belgesindeki kesinti aritmetiği. 488 sayılı Kanun tablosundaki kâğıt satırı bu sürümde teyit edilmedi.",
        TransferVerification.ObservedInDocument | TransferVerification.ArithmeticVerified | TransferVerification.PendingInstitution | TransferVerification.ClosedToFinalization);

    public static IReadOnlyList<StampTariff> All { get; } = [ReferenceDocumentAugust2026];
}
