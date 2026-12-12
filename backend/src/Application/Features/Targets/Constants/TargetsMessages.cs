namespace Application.Features.Targets.Constants;

/// <summary>User-facing messages of the targets feature (Turkish, docs/conventions.md).</summary>
public static class TargetsMessages
{
    public const string ChangedByAnotherUser =
        "Hedefler siz düzenlerken başka biri tarafından değiştirildi. Değişikliklerinizi kaydetmek için sayfayı yenileyin.";

    public const string FiscalYearNotSelectable = "Yalnız önceki, içinde bulunulan ve sonraki mali yılın hedefleri görülebilir.";

    public const string AmountRule = "Hedef 0 ile 999.999.999.999 arasında, kuruşsuz bir tutar olmalı.";

    public const string MonthNotInFiscalYear = "Bu ay seçili mali yılda değil.";

    public const string QuarterRange = "Çeyrek 1 ile 4 arasında olmalı.";

    public const string DuplicatePeriod = "Aynı dönem birden fazla kez gönderildi.";

    public const string VersionRequired = "Hedeflerin yüklendiği sürüm gönderilmeli.";
}
