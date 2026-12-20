using Yoltah.Domain;

namespace Yoltah.RuleEngine;

public static class VerifiedTariffs
{
    public static TariffSchedule Year2026() => new()
    {
        Year = 2026,
        Version = "H-2026.1",
        ValidFrom = new DateOnly(2026, 1, 1),
        ValidTo = new DateOnly(2026, 12, 31),
        Verification = VerificationStatus.Verified,
        Source = "7567 sayılı 2026 Yılı Merkezi Yönetim Bütçe Kanunu H Cetveli. Tutarlar, cetvelin kamu kurumunca yayımlanan nüshasından okundu.",
        Bands =
        [
            Band("EG-8000", "Ek göstergesi 8000 ve daha yüksek", 8000, null, null, null, 890_00, 1, true),
            Band("EG-6400", "Ek göstergesi 6400 (dâhil) – 8000 (hariç)", 6400, 8000, null, null, 880_00, 2, false),
            Band("EG-3600", "Ek göstergesi 3600 (dâhil) – 6400 (hariç)", 3600, 6400, null, null, 870_00, 3, false),
            Band("DR-1-4", "Aylık/kadro derecesi 1-4", null, null, 1, 4, 860_00, 4, false),
            Band("DR-5-15", "Aylık/kadro derecesi 5-15", null, null, 5, 15, 850_00, 5, false)
        ]
    };

    private static TariffBand Band(string code, string name, int? minEk, int? maxEk, int? minD, int? maxD, long daily, int priority, bool inspectorBase) =>
        new()
        {
            Code = code,
            Name = name,
            MinEkInclusive = minEk,
            MaxEkExclusive = maxEk,
            MinDerece = minD,
            MaxDerece = maxD,
            DailyKurus = daily,
            Priority = priority,
            IsInspectorBase = inspectorBase
        };
}

public static class TariffSelector
{
    public static int EffectiveDegree(int kadroDerecesi, int aylikDerecesi)
    {
        if (kadroDerecesi is >= 1 and <= 4 && aylikDerecesi > kadroDerecesi)
            return kadroDerecesi;
        return aylikDerecesi;
    }

    public static TariffMatch? Select(TariffSchedule schedule, int kadroDerecesi, int aylikDerecesi, int ekGosterge, InspectionScope inspection)
    {
        if (schedule.Verification != VerificationStatus.Verified)
            return null;

        if (inspection != InspectionScope.Yok)
        {
            var basis = schedule.Bands.FirstOrDefault(b => b.IsInspectorBase);
            if (basis is null)
                return null;
            var ratio = inspection switch
            {
                InspectionScope.Turkiye => new Ratio(13, 10),
                InspectionScope.Bolge => new Ratio(11, 10),
                InspectionScope.Il => new Ratio(9, 10),
                _ => Ratio.One
            };
            return new TariffMatch(basis, MoneyPolicy.MulDivRound(basis.DailyKurus, ratio.Numerator, ratio.Denominator), ratio, true);
        }

        var degree = EffectiveDegree(kadroDerecesi, aylikDerecesi);
        foreach (var band in schedule.Bands.OrderBy(b => b.Priority))
        {
            if (Matches(band, degree, ekGosterge))
                return new TariffMatch(band, band.DailyKurus, Ratio.One, false);
        }
        return null;
    }

    public static TariffSchedule? ForDate(IReadOnlyList<TariffSchedule> schedules, DateOnly day) =>
        schedules.Where(s => s.Covers(day) && s.Verification == VerificationStatus.Verified)
            .OrderByDescending(s => s.ValidFrom)
            .FirstOrDefault();

    private static bool Matches(TariffBand band, int degree, int ek)
    {
        if (band.MinEkInclusive is not null || band.MaxEkExclusive is not null)
        {
            if (ek < (band.MinEkInclusive ?? int.MinValue))
                return false;
            if (band.MaxEkExclusive is not null && ek >= band.MaxEkExclusive)
                return false;
            return true;
        }
        if (band.MinDerece is null && band.MaxDerece is null)
            return false;
        if (band.MinDerece is not null && degree < band.MinDerece)
            return false;
        if (band.MaxDerece is not null && degree > band.MaxDerece)
            return false;
        return true;
    }
}

public sealed record TariffMatch(TariffBand Band, long DailyKurus, Ratio InspectorFactor, bool IsInspector);

public static class Article39
{
    public static IReadOnlyList<DaySlice> Slice(DateTime departure, DateTime returnAt)
    {
        if (returnAt < departure)
            throw new ArgumentException("Dönüş, hareketten önce olamaz.");

        var slices = new List<DaySlice>();
        for (var date = DateOnly.FromDateTime(departure); date <= DateOnly.FromDateTime(returnAt); date = date.AddDays(1))
        {
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var nextMidnight = dayStart.AddDays(1);
            var sliceStart = departure > dayStart ? departure : dayStart;
            var sliceEnd = returnAt < nextMidnight ? returnAt : nextMidnight;
            if (sliceEnd <= sliceStart)
                continue;

            var lunch = dayStart.AddHours(13);
            var dinner = dayStart.AddHours(19);
            var passedLunch = sliceStart <= lunch && sliceEnd >= lunch;
            var passedDinner = sliceStart <= dinner && sliceEnd >= dinner;
            var passedNight = returnAt >= nextMidnight;
            Ratio fraction;
            string reason;
            if (passedNight)
            {
                fraction = Ratio.One;
                reason = "Gece geçirildi; tam gündelik.";
            }
            else if (passedLunch && passedDinner)
            {
                fraction = Ratio.TwoThirds;
                reason = "Öğle (13.00) ve akşam (19.00) vakitleri geçirildi.";
            }
            else if (passedLunch)
            {
                fraction = Ratio.OneThird;
                reason = "Yalnız öğle (13.00) vakti geçirildi.";
            }
            else if (passedDinner)
            {
                fraction = Ratio.OneThird;
                reason = "Yalnız akşam (19.00) vakti geçirildi.";
            }
            else
            {
                fraction = Ratio.Zero;
                reason = "13.00 ve 19.00 vakitleri geçirilmedi, gece de geçirilmedi.";
            }

            slices.Add(new DaySlice(date, fraction, passedLunch, passedDinner, passedNight, reason));
        }
        return slices;
    }
}

public sealed record DaySlice(DateOnly Date, Ratio Fraction, bool PassedLunch, bool PassedDinner, bool PassedNight, string Reason);

public static class Article43
{
    public static int TravelDays(DateTime start, DateTime end)
    {
        if (end < start)
            throw new ArgumentException("Varış, hareketten önce olamaz.");
        var ticks = end.Ticks - start.Ticks;
        if (ticks <= 0)
            return 0;
        var day = TimeSpan.TicksPerDay;
        return (int)((ticks + day - 1) / day);
    }
}

public static class TemporaryDutyCalculator
{
    public static CalculationOutcome Calculate(TemporaryDutyInput input)
    {
        var findings = new List<Finding>();
        var citations = new List<LegalCitation>();
        var lines = new List<LineItem>();
        Cite(citations, "HK-39", "6245 sayılı Kanun m. 39: memuriyet mahalli dışı geçici görevde 13.00 ve 19.00 vakitleri ile geceye göre 1/3, 2/3 veya tam gündelik.");
        Cite(citations, "HK-33-A", "6245 sayılı Kanun m. 33/a: yurt içi gündelik miktarı yıllık bütçe kanunuyla tespit olunur.");
        Cite(citations, "HK-42", "6245 sayılı Kanun m. 42: aynı yer ve aynı iş için ilk 90 gün tam, sonraki 90 gün 2/3, 180 günü aşan süre için gündelik yok. 33/b kapsamında olanlara bu süre sınırı uygulanmaz.");
        Cite(citations, "HK-33-D", "6245 sayılı Kanun m. 33/d ve 2026 H Cetveli dipnotu: belgelenen konaklama, cetveldeki tavanla sınırlıdır. On günlük sınır Anayasa Mahkemesince iptal edilmiştir.");

        var blocked = new List<string>();
        if (input.Return < input.Departure)
            blocked.Add("Dönüş tarihi hareketten önce.");
        if (input.PriorCalendarDays < 0)
            blocked.Add("Önceki görev günü negatif olamaz.");
        if (input.AdvanceKurus < 0 || input.EkGosterge < 0)
            blocked.Add("Negatif parasal tutar veya ek gösterge.");
        if (input.KadroDerecesi is < 1 or > 15 || input.AylikDerecesi is < 1 or > 15)
            blocked.Add("Kadro veya aylık derecesi 1 ile 15 arasında olmalıdır.");
        foreach (var expense in input.TransportExpenses.Concat(input.OtherExpenses))
        {
            if (expense.AmountKurus < 0)
                blocked.Add("Negatif gider tutarı.");
        }
        foreach (var stay in input.Accommodations)
        {
            if (stay.InvoiceKurus < 0)
                blocked.Add("Negatif fatura tutarı.");
        }

        foreach (var block in input.ExtraBlocks)
            findings.Add(F("ORTAK-GIDER", FindingLevel.Engel, block, "HK-33-D"));

        if (input.UnverifiedSharedSplit)
        {
            findings.Add(F("ORTAK-PAY", FindingLevel.Engel,
                "Ortak gider eşit bölündü. Belgede kişi tutarı yoksa bu bölüşüm kesin ödeme kuralı sayılmadı.",
                "HK-33-D"));
        }

        var uzmanErbas = input.Statute == EmploymentStatute.UzmanErbas && !input.IsExternalSecurity;
        var statuteBlocked = input.IsExternalSecurity || (input.Statute != EmploymentStatute.Memur4A && !uzmanErbas);
        if (input.IsExternalSecurity)
        {
            findings.Add(F("HK-JANDARMA", FindingLevel.Engel,
                "Jandarma ve diğer harici güvenlik personelinin gündeliği üretilmedi. 26.01.2017 protokolü m. 21-22 ödeme sorumluluğunu Adalet Bakanlığına bırakır; tutar formülü protokolde yoktur. 6245 m. 36 yalnızca erbaş ve er içindir. Uzman erbaş bu kutuya yazılmaz.",
                "HK-36"));
        }
        else if (uzmanErbas)
        {
            findings.Add(F("HK-3269", FindingLevel.Bilgi,
                "3269 sayılı Kanun m. 18, geçici görevlendirilen uzman erbaşa 6245 ve bütçe kanunu esaslarına göre harcırah bağlar. Tutar, H Cetvelinden derece ve ek gösterge ile seçilir. Jandarma personelinin tamamı uzman erbaş sayılmaz.",
                "HK-3269"));
        }
        else if (input.Statute != EmploymentStatute.Memur4A)
        {
            findings.Add(F("HK-STATU", FindingLevel.Engel,
                "Sözleşmeli personel için geçici görev yolluğuna ilişkin sözleşme hükmü doğrulanmalıdır. Tutar sıfırlanmadı. 2025/1 Hakem Kurulu Kararı m. 47 yalnız sürekli görev yolluğunu düzenler.",
                "HK-08"));
        }

        if (input.InsideMemuriyetMahalli is null || !input.MemuriyetMahalliVerified)
        {
            findings.Add(F("HK-MAHALLI", FindingLevel.Engel,
                "Memuriyet mahalli sınıflandırması yetkili birimce doğrulanmadan kesin mali sonuç üretilmez. 6245 m. 3/g ve Seri No: 41 tebliğ il veya ilçe sınırını tek başına yeterli saymaz.",
                "HK-03"));
        }

        if (!input.PriorDaysConfirmed && input.Inspection == InspectionScope.Yok)
        {
            findings.Add(F("HK-42-BILGI", FindingLevel.Uyari,
                "Aynı yerde ve aynı iş için önceki görev süreleri teyit edilmedi. 42. madde gün sayacı eksik bilgiyle kesinleştirilemez. Ara verme süreyi sıfırlamaz.",
                "HK-42"));
        }

        if (blocked.Count > 0)
        {
            foreach (var message in blocked.Distinct())
                findings.Add(F("GIRDI", FindingLevel.Engel, message, null));
            return Finish(input, "Geçici görev", "", findings, citations, lines, [], [], false);
        }

        if (input.InsideMemuriyetMahalli == true && input.MemuriyetMahalliVerified)
        {
            findings.Add(F("HK-39-IC", FindingLevel.Bilgi,
                "Memuriyet mahalli içindeki resmî görevde gündelik verilmez.",
                "HK-39"));
            var transportInside = input.TransportExpenses.Sum(x => x.AmountKurus);
            if (transportInside > 0)
            {
                findings.Add(F("HK-39-YOL", FindingLevel.Engel,
                    "Memuriyet mahalli içindeki taşıt gideri bu kural setinde otomatik ödenebilir tutara alınmadı. Tutar ödeme toplamına katılmadı.",
                    "HK-39"));
            }
            var insideDefinitive = !statuteBlocked && findings.All(f => f.Level != FindingLevel.Engel);
            return Finish(input, "Geçici görev – memuriyet mahalli içi", TariffLabel(input), findings, citations, lines, [], [], insideDefinitive && !statuteBlocked);
        }

        if (input.Departure == input.Return)
        {
            findings.Add(F("SURE", FindingLevel.Bilgi, "Hareket ve dönüş aynı anda. Gündelik aralığı oluşmadı.", "HK-39"));
        }

        var slices = input.Departure == input.Return ? [] : Article39.Slice(input.Departure, input.Return);
        var days = new List<DayBreakdown>();
        var ratiosByTariff = new Dictionary<(string Version, long Daily), Ratio>();
        string? tariffVersion = null;
        var missingTariff = false;

        foreach (var slice in slices)
        {
            var schedule = TariffSelector.ForDate(input.Tariffs, slice.Date);
            if (schedule is null)
            {
                missingTariff = true;
                findings.Add(F("TARIFE", FindingLevel.Engel, $"{slice.Date:dd.MM.yyyy} günü için doğrulanmış tarife yok. Tutar uydurulmadı.", "HK-33-A"));
                continue;
            }
            var match = TariffSelector.Select(schedule, input.KadroDerecesi, input.AylikDerecesi, input.EkGosterge, input.Inspection);
            if (match is null)
            {
                missingTariff = true;
                findings.Add(F("TARIFE-BAND", FindingLevel.Engel, $"{slice.Date:dd.MM.yyyy} günü için derece ve ek göstergeye uyan tarife dilimi yok.", "H-2026"));
                continue;
            }

            tariffVersion ??= schedule.Version;
            var dayNumber = input.PriorCalendarDays + (slice.Date.DayNumber - DateOnly.FromDateTime(input.Departure).DayNumber) + 1;
            Ratio duration = Ratio.One;
            var reason = slice.Reason;
            if (match.IsInspector)
            {
                reason += " 33/b kapsamında 42. madde süre indirimi uygulanmadı.";
            }
            else if (dayNumber <= 90)
            {
                duration = Ratio.One;
                reason += $" Atama günü {dayNumber}: 42. madde tam oran.";
            }
            else if (dayNumber <= 180)
            {
                duration = Ratio.TwoThirds;
                reason += $" Atama günü {dayNumber}: 42. madde 2/3 oran.";
            }
            else
            {
                duration = Ratio.Zero;
                reason += $" Atama günü {dayNumber}: 180 gün aşıldı, gündelik yok.";
                findings.Add(F("HK-42-AZAMI", FindingLevel.Uyari, $"{slice.Date:dd.MM.yyyy} günü 180 günlük azami sürenin dışında.", "HK-42"));
            }

            var combined = slice.Fraction.Multiply(duration);
            days.Add(new DayBreakdown
            {
                Date = slice.Date,
                TariffVersion = schedule.Version,
                TariffDailyKurus = match.DailyKurus,
                MealFraction = slice.Fraction,
                DurationFactor = duration,
                Reason = reason,
                AssignmentDayNumber = dayNumber,
                PassedLunch = slice.PassedLunch,
                PassedDinner = slice.PassedDinner,
                PassedNight = slice.PassedNight
            });
            var key = (schedule.Version, match.DailyKurus);
            ratiosByTariff[key] = ratiosByTariff.TryGetValue(key, out var existing) ? existing.Add(combined) : combined;
        }

        long daily = 0;
        foreach (var pair in ratiosByTariff)
        {
            var part = MoneyPolicy.MulDivRound(pair.Key.Daily, pair.Value.Numerator, pair.Value.Denominator);
            daily += part;
            lines.Add(new LineItem
            {
                Code = "GUNDELIK-" + pair.Key.Version,
                Category = LineCategory.Gundelik,
                Title = "Gündelik",
                Formula = $"{MoneyPolicy.Format(pair.Key.Daily)} × {pair.Value.Numerator}/{pair.Value.Denominator} = {MoneyPolicy.Format(part)}",
                RoundedKurus = part,
                Citation = "6245 m. 39 ve m. 42; ilgili yıl H Cetveli",
                RuleCode = input.Inspection == InspectionScope.Yok ? "HK-39" : "HK-33-B",
                CountsTowardPayable = true
            });
        }

        if (input.Inspection != InspectionScope.Yok)
        {
            findings.Add(F("HK-33-B-BEYAN", FindingLevel.Bilgi,
                "33/b katsayısı unvandan çıkarılmadı. Türkiye 1,3, bölge 1,1 ve il 0,9 katı, 2026 H Cetveli dipnot (2) uyarınca 8.000 ve üzeri ek gösterge tutarı esas alınarak kullanıcının işaretlediği yetki düzeyine uygulandı.",
                "HK-33-B"));
            Cite(citations, "HK-33-B", "6245 m. 33/b ve 2026 H Cetveli dipnot (2): teftiş gündeliğinin hesabında 8.000 ve daha yüksek ek göstergeli tutar esas alınır.");
        }

        var stays = new List<StayBreakdown>();
        long accommodation = 0;
        foreach (var stay in input.Accommodations.OrderBy(s => s.Date))
        {
            var day = days.FirstOrDefault(d => d.Date == stay.Date);
            var schedule = TariffSelector.ForDate(input.Tariffs, stay.Date);
            var match = schedule is null ? null : TariffSelector.Select(schedule, input.KadroDerecesi, input.AylikDerecesi, input.EkGosterge, input.Inspection);
            var dayNumber = input.PriorCalendarDays + (stay.Date.DayNumber - DateOnly.FromDateTime(input.Departure).DayNumber) + 1;
            if (stay.Date < DateOnly.FromDateTime(input.Departure) || stay.Date > DateOnly.FromDateTime(input.Return))
            {
                findings.Add(F("KONAK-TARIH", FindingLevel.Engel, $"{stay.Date:dd.MM.yyyy} konaklaması görev aralığının dışında.", "HK-33-D"));
                continue;
            }
            if (match is null || schedule is null)
            {
                findings.Add(F("KONAK-TARIFE", FindingLevel.Engel, $"{stay.Date:dd.MM.yyyy} konaklaması için tarife yok.", "HK-33-D"));
                continue;
            }
            if (stay.FreeOrInstitutionPaid)
            {
                if (stay.InvoiceKurus > 0)
                    findings.Add(F("KONAK-UCRETSIZ", FindingLevel.Engel, $"{stay.Date:dd.MM.yyyy} ücretsiz veya kurumca karşılanan konaklamada fatura tutarı ödenmez.", "HK-33-D"));
                stays.Add(new StayBreakdown
                {
                    Date = stay.Date,
                    AssignmentDayNumber = dayNumber,
                    InvoiceKurus = stay.InvoiceKurus,
                    CapKurus = 0,
                    PayableKurus = 0,
                    InvoiceNumber = stay.InvoiceNumber ?? "",
                    Reason = "Konaklama kurumca karşılandığı veya ücretsiz olduğu için ödenecek tutar sıfır.",
                    FreeOrInstitutionPaid = true
                });
                continue;
            }
            if (string.IsNullOrWhiteSpace(stay.InvoiceNumber))
            {
                findings.Add(F("KONAK-FATURA", FindingLevel.Engel, $"{stay.Date:dd.MM.yyyy} konaklamasında fatura numarası yok. Belgesiz tutar ödenmedi.", "HK-33-D"));
                stays.Add(new StayBreakdown
                {
                    Date = stay.Date,
                    AssignmentDayNumber = dayNumber,
                    InvoiceKurus = stay.InvoiceKurus,
                    CapKurus = 0,
                    PayableKurus = 0,
                    InvoiceNumber = "",
                    Reason = "Fatura numarası olmadığı için ödenecek tutar sıfır.",
                    FreeOrInstitutionPaid = false
                });
                continue;
            }

            long cap;
            string capReason;
            var entitledFactor = day?.DurationFactor ?? (dayNumber <= 90 ? Ratio.One : dayNumber <= 180 ? Ratio.TwoThirds : Ratio.Zero);
            var earnedFraction = (day?.MealFraction ?? Ratio.Zero).Multiply(entitledFactor);
            if (earnedFraction.Numerator == 0)
            {
                cap = 0;
                capReason = "O gün gündelik doğmadığı için konaklama ödenmedi.";
            }
            else if (match.IsInspector)
            {
                cap = MoneyPolicy.MulDivRound(match.DailyKurus, 19, 10);
                capReason = "33/b konaklama tavanı: gündeliğin %90 artırımlı tutarı.";
            }
            else if (entitledFactor.Numerator == 0 || dayNumber > 180)
            {
                cap = 0;
                capReason = "Gündelik ödenmeyen gün için konaklama ödenmez.";
            }
            else if (dayNumber <= 10)
            {
                cap = MoneyPolicy.MulDivRound(match.DailyKurus, 8, 5);
                capReason = "İlk 10 gün: gündeliğin %60 artırımlı tutarı (%160).";
            }
            else if (dayNumber <= 90)
            {
                cap = MoneyPolicy.MulDivRound(match.DailyKurus, 1, 2);
                capReason = "Takip eden 80 gün: gündeliğin %50’si.";
            }
            else
            {
                var entitled = MoneyPolicy.MulDivRound(match.DailyKurus, entitledFactor.Numerator, entitledFactor.Denominator);
                cap = MoneyPolicy.MulDivRound(entitled, 2, 5);
                capReason = "Müteakip günler: müstahak gündeliğin %40’ı.";
            }

            var payable = Math.Min(stay.InvoiceKurus, cap);
            accommodation += payable;
            if (stay.InvoiceKurus > cap)
                findings.Add(F("KONAK-TAVAN", FindingLevel.Bilgi, $"{stay.Date:dd.MM.yyyy} faturası {MoneyPolicy.Format(stay.InvoiceKurus)}, yasal tavan {MoneyPolicy.Format(cap)}.", "HK-33-D"));
            stays.Add(new StayBreakdown
            {
                Date = stay.Date,
                AssignmentDayNumber = dayNumber,
                InvoiceKurus = stay.InvoiceKurus,
                CapKurus = cap,
                PayableKurus = payable,
                InvoiceNumber = stay.InvoiceNumber ?? "",
                Reason = capReason,
                FreeOrInstitutionPaid = false
            });
        }
        if (accommodation > 0 || input.Accommodations.Count > 0)
        {
            lines.Add(new LineItem
            {
                Code = "KONAKLAMA",
                Category = LineCategory.Konaklama,
                Title = "Konaklama",
                Formula = $"Belge ve tavan karşılaştırması = {MoneyPolicy.Format(accommodation)}",
                RoundedKurus = accommodation,
                Citation = "6245 m. 33/d ve 2026 H Cetveli dipnot (1)",
                RuleCode = "HK-33-D",
                CountsTowardPayable = true
            });
        }

        long travel = 0;
        var personalWithoutExplanation = false;
        foreach (var expense in input.TransportExpenses)
        {
            var personal = expense.PersonalVehicle || expense.Kind == TransportKind.KisiselArac;
            if (input.OfficialVehicle && personal && string.IsNullOrWhiteSpace(expense.Explanation))
            {
                personalWithoutExplanation = true;
                findings.Add(F("TASIT", FindingLevel.Engel, "Resmî araç varken açıklamasız kişisel taşıt gideri ödenmedi.", "HK-06"));
                continue;
            }
            travel += expense.AmountKurus;
        }
        if (input.TransportExpenses.Count > 0)
        {
            lines.Add(new LineItem
            {
                Code = "YOL",
                Category = LineCategory.Yol,
                Title = "Yol gideri",
                Formula = $"Beyan edilen ve engellenmeyen taşıt tutarları = {MoneyPolicy.Format(travel)}",
                RoundedKurus = travel,
                Citation = "6245 m. 6 ve m. 14; tutar kullanıcı beyanıdır, kilometre tahmini üretilmez.",
                RuleCode = "HK-14",
                CountsTowardPayable = true
            });
        }

        long other = input.OtherExpenses.Sum(x => x.AmountKurus);
        if (input.OtherExpenses.Count > 0)
        {
            lines.Add(new LineItem
            {
                Code = "DIGER",
                Category = LineCategory.Diger,
                Title = "Diğer beyan edilen gider",
                Formula = $"Beyan toplamı = {MoneyPolicy.Format(other)}",
                RoundedKurus = other,
                Citation = "Otomatik tarife değildir. Belgeye bağlı beyan olarak kaydedilir.",
                RuleCode = "BEYAN",
                CountsTowardPayable = true
            });
            findings.Add(F("DIGER-BEYAN", FindingLevel.Bilgi, "Diğer giderler tarife formülünden değil, girilen belgeden alındı.", "BEYAN"));
        }

        findings.Add(F(MoneyPolicy.Code, FindingLevel.Bilgi,
            "Kanunda kuruş yuvarlama kuralı yoktur. Aynı tarife dilimindeki kesirler toplanıp tutar bir kez, yarım kuruşta sıfırdan uzağa yuvarlandı. Ara yuvarlama yapılmadı.",
            MoneyPolicy.Code));
        findings.Add(F("HK-43-KAPSAM", FindingLevel.Bilgi,
            "Madde 43 metni seyahat günü hesabını yalnız sürekli göreve sınırlamaz. Bu geçici görev gündeliği madde 39 ile üretildi. Madde 43 ikinci bir gündelik olarak eklenmedi.",
            "HK-43"));

        var legalBlock = statuteBlocked || !input.MemuriyetMahalliVerified || input.InsideMemuriyetMahalli is null
            || (!input.PriorDaysConfirmed && input.Inspection == InspectionScope.Yok)
            || missingTariff || personalWithoutExplanation
            || findings.Any(f => f.Level == FindingLevel.Engel);
        var definitive = !legalBlock;
        if (!definitive)
        {
            foreach (var line in lines)
                line.GetType();
            lines = lines.Select(line => new LineItem
            {
                Code = line.Code,
                Category = line.Category,
                Title = line.Title,
                Formula = line.Formula + " (kesin tutar değildir)",
                RoundedKurus = line.RoundedKurus,
                Citation = line.Citation,
                RuleCode = line.RuleCode,
                CountsTowardPayable = false
            }).ToList();
        }

        return Finish(input, TurkishLabels.Mission(TemporaryMissionKind.GenelGecici), tariffVersion ?? "", findings, citations, lines, days, stays, definitive);
    }

    private static CalculationOutcome Finish(
        TemporaryDutyInput input,
        string label,
        string tariff,
        List<Finding> findings,
        List<LegalCitation> citations,
        List<LineItem> lines,
        List<DayBreakdown> days,
        List<StayBreakdown> stays,
        bool isDefinitive)
    {
        long preview = lines.Sum(l => l.RoundedKurus);
        long? PayableOf(LineCategory category) =>
            isDefinitive ? lines.Where(l => l.CountsTowardPayable && l.Category == category).Sum(l => l.RoundedKurus) : null;
        var total = isDefinitive ? lines.Where(l => l.CountsTowardPayable).Sum(l => l.RoundedKurus) : (long?)null;
        long? payable = null;
        long? refund = null;
        if (total is not null)
        {
            if (total.Value >= input.AdvanceKurus)
            {
                payable = total.Value - input.AdvanceKurus;
                refund = 0;
            }
            else
            {
                payable = 0;
                refund = input.AdvanceKurus - total.Value;
            }
        }

        var verification = isDefinitive
            ? VerificationStatus.Verified
            : findings.Any(f => f.Code is "HK-JANDARMA" or "HK-STATU" or "HK-MAHALLI")
                ? VerificationStatus.PendingReview
                : findings.Any(f => f.Code == "HK-42-BILGI")
                    ? VerificationStatus.Incomplete
                    : VerificationStatus.PendingReview;

        return new CalculationOutcome
        {
            MissionLabel = label,
            TariffVersion = string.IsNullOrEmpty(tariff) ? "—" : tariff,
            RuleSetVersion = input.RuleSetVersion,
            Verification = verification,
            IsDefinitive = isDefinitive,
            CanFinalize = isDefinitive,
            Days = days,
            Stays = stays,
            Lines = lines,
            Findings = findings,
            Citations = citations,
            DailyKurus = PayableOf(LineCategory.Gundelik),
            TravelKurus = PayableOf(LineCategory.Yol),
            AccommodationKurus = PayableOf(LineCategory.Konaklama),
            FamilyKurus = PayableOf(LineCategory.Aile),
            RelocationKurus = PayableOf(LineCategory.YerDegistirme),
            OtherKurus = PayableOf(LineCategory.Diger),
            TotalKurus = total,
            AdvanceKurus = input.AdvanceKurus,
            PayableKurus = payable,
            RefundKurus = refund,
            PreviewTotalKurus = preview,
            InputSummary = $"{input.Departure:dd.MM.yyyy HH:mm} – {input.Return:dd.MM.yyyy HH:mm}; ek gösterge {input.EkGosterge}; derece {input.AylikDerecesi}/{input.KadroDerecesi}"
        };
    }

    private static Finding F(string code, FindingLevel level, string message, string? rule) =>
        new() { Code = code, Level = level, Message = message, RuleCode = rule };

    private static void Cite(List<LegalCitation> citations, string code, string text)
    {
        if (citations.All(c => c.RuleCode != code))
            citations.Add(new LegalCitation { RuleCode = code, Text = text });
    }

    private static string TariffLabel(TemporaryDutyInput input)
    {
        var schedule = TariffSelector.ForDate(input.Tariffs, DateOnly.FromDateTime(input.Departure));
        return schedule?.Version ?? "—";
    }
}

public static class PermanentDutyCalculator
{
    public static CalculationOutcome Calculate(PermanentDutyInput input)
    {
        var findings = new List<Finding>();
        var citations = new List<LegalCitation>();
        var lines = new List<LineItem>();
        Cite(citations, "HK-10", "6245 m. 10: sürekli göreve naklen atamada yol masrafı, yevmiye, aile masrafı ve yer değiştirme masrafı birlikte verilir.");
        Cite(citations, "HK-43", "6245 m. 43: seyahat günü, hareketten varışa her 24 saat ve bu süreyi aşan kesir tam gün sayılır. 24 saatten kısa süren yolculuk bir gündür.");
        Cite(citations, "HK-44", "6245 m. 44: aile masrafı, her hak sahibi fert için memurun müstahak olduğu taşıt ücreti ve gündeliktir.");
        Cite(citations, "HK-45", "6245 m. 45: personel için gündeliğin 20 katı, her hak sahibi fert için 10 katı ve bu kalem en çok 40 kat; kilometre başına yalnız personel için gündeliğin %5’i.");
        Cite(citations, "HK-47", "6245 m. 47: yurt içi mesafe, iki mahal arasında mutat ve elverişli en kısa kara veya deniz yoludur. Mesafe uydurulmaz.");

        var inHakemPeriod = input.AssignmentDate >= new DateOnly(2026, 1, 1) && input.AssignmentDate <= new DateOnly(2027, 12, 31);
        var contractualReady = input.Statute == EmploymentStatute.Sozlesmeli4B
            && !input.IsExternalSecurity
            && input.AdministrationSubjectTo6245
            && !input.PartialTime
            && !input.AlreadyPaidContinuousDuty
            && inHakemPeriod;
        var statuteBlocked = input.IsExternalSecurity || (input.Statute != EmploymentStatute.Memur4A && !contractualReady);
        if (input.IsExternalSecurity)
            findings.Add(F("HK-JANDARMA", FindingLevel.Engel, "Harici güvenlik personeli için sürekli görev yolluğu kesin tutarı üretilmedi.", "HK-36"));
        else if (input.Statute == EmploymentStatute.Sozlesmeli4B && !contractualReady)
            findings.Add(F("HK-47-KARAR", FindingLevel.Engel, "Sürekli görev için Hakem Kurulu şartları eksik. Tutar sıfırlanmadı. Kısmi zaman, 6245'e tabi olmayan idare, sözleşmede zaten yolluk olması veya 1 Ocak 2026 – 31 Aralık 2027 dışı tarih kesin sonuca girmez.", "HK-47-KARAR"));
        else if (input.Statute != EmploymentStatute.Memur4A && input.Statute != EmploymentStatute.Sozlesmeli4B)
            findings.Add(F("HK-STATU", FindingLevel.Engel, "Bu statü için sürekli görev yolluğu kesin tutarı üretilmedi.", "HK-08"));

        if (input.TravelEnd < input.TravelStart)
            findings.Add(F("TARIH", FindingLevel.Engel, "Yolculuk bitişi başlangıçtan önce.", null));
        if (input.DistanceKilometers < 0)
            findings.Add(F("MESAFE", FindingLevel.Engel, "Negatif kilometre kabul edilmez. Tahmini mesafe üretilmedi.", "HK-47"));
        if (input.OfficerTransportKurus < 0 || input.AdvanceKurus < 0 || input.Family.Any(f => f.TransportKurus < 0))
            findings.Add(F("TUTAR", FindingLevel.Engel, "Negatif parasal tutar var.", null));
        if (input.KadroDerecesi is < 1 or > 15 || input.AylikDerecesi is < 1 or > 15 || input.EkGosterge < 0)
            findings.Add(F("DERECE", FindingLevel.Engel, "Derece veya ek gösterge geçersiz.", "HK-07"));
        if (string.IsNullOrWhiteSpace(input.DistanceSource) && input.DistanceKilometers > 0)
            findings.Add(F("MESAFE-KAYNAK", FindingLevel.Uyari, "Mesafe kaydedildi ancak kaynak belirtilmedi. Tutar, girilen kilometreye göredir.", "HK-47"));
        if (input.DistanceKilometers == 0)
            findings.Add(F("MESAFE-SIFIR", FindingLevel.Bilgi, "Mesafe sıfır. Yer değiştirme giderinin kilometre kısmı sıfırlandı.", "HK-45"));

        var schedule = TariffSelector.ForDate(input.Tariffs, input.AssignmentDate);
        TariffMatch? match = schedule is null ? null : contractualReady
            ? TariffSelector.Select(schedule, 5, 5, 0, InspectionScope.Yok)
            : TariffSelector.Select(schedule, input.KadroDerecesi, input.AylikDerecesi, input.EkGosterge, InspectionScope.Yok);
        if (contractualReady && match is not null)
            findings.Add(F("HK-47-KARAR", FindingLevel.Bilgi, "2025/1 Hakem Kurulu Kararı m. 47: sürekli görev yolluğu, 5. derece kadrolu memur gündeliği esas alınarak üretildi. Geçici göreve uygulanmaz.", "HK-47-KARAR"));
        if (match is null)
            findings.Add(F("TARIFE", FindingLevel.Engel, "Atama tarihinde doğrulanmış gündelik dilimi yok.", "HK-33-A"));

        var spouses = input.Family.Where(f => f.Eligible && f.CivilServantSpouse).ToList();
        var spouseBlocks = spouses.Any(f => f.SpouseRoute is SpouseRoute.NotApplicable or SpouseRoute.Unspecified or SpouseRoute.DifferentPlace);
        if (spouseBlocks)
        {
            findings.Add(F("HK-45-ES", FindingLevel.Engel,
                "Memur eşin atama güzergâhı belirtilmedi veya farklı görev yerine atandı. 6245 m. 45 son fıkra yalnız aynı eski ve yeni görev mahallini söyler. Bu durum kesin tutara kapalıdır.",
                "HK-45-ES"));
        }
        else if (spouses.Any(f => f.SpouseRoute == SpouseRoute.SamePlace))
        {
            findings.Add(F("HK-45-ES", FindingLevel.Bilgi,
                "Aynı eski ve yeni görev mahalline atanan memur eş bu kayıtta 10 kat, aile gündeliği ve aile taşıtı olarak yazılmadı. Kendi kaydında 20 kat ve mesafe giderinin yarısı hesaplanır. Farklı güzergâhlar kurum teyidi olmadan kesinleşmez.",
                "HK-45-ES"));
        }

        var inputBlocked = findings.Any(f => f.Level == FindingLevel.Engel && f.Code is "TARIH" or "MESAFE" or "TUTAR" or "DERECE" or "TARIFE" or "HK-45-ES");
        if (!inputBlocked && match is not null && schedule is not null)
        {
            var days = Article43.TravelDays(input.TravelStart, input.TravelEnd);
            var travelDaily = match.DailyKurus * days;
            lines.Add(new LineItem
            {
                Code = "YOLCULUK-GUNDELIK",
                Category = LineCategory.Gundelik,
                Title = "Yolculuk gündeliği",
                Formula = $"{days} gün × {MoneyPolicy.Format(match.DailyKurus)} = {MoneyPolicy.Format(travelDaily)}",
                RoundedKurus = travelDaily,
                Citation = "6245 m. 43",
                RuleCode = "HK-43",
                CountsTowardPayable = true
            });
            lines.Add(new LineItem
            {
                Code = "YOL-MASARAF",
                Category = LineCategory.Yol,
                Title = "Yol masrafı",
                Formula = $"Beyan edilen taşıt ücreti = {MoneyPolicy.Format(input.OfficerTransportKurus)}",
                RoundedKurus = input.OfficerTransportKurus,
                Citation = "6245 m. 10 ve m. 6",
                RuleCode = "HK-10",
                CountsTowardPayable = true
            });

            var selfRelocation = match.DailyKurus * 20;
            lines.Add(new LineItem
            {
                Code = "YER-KENDI",
                Category = LineCategory.YerDegistirme,
                Title = "Yer değiştirme – personel",
                Formula = $"20 × {MoneyPolicy.Format(match.DailyKurus)} = {MoneyPolicy.Format(selfRelocation)}",
                RoundedKurus = selfRelocation,
                Citation = "6245 m. 45/a",
                RuleCode = "HK-45",
                CountsTowardPayable = true
            });

            var distanceAmount = DistanceAllowance(match.DailyKurus, input.DistanceKilometers);
            if (input.HalfDistanceAsAppointedSpouse)
                distanceAmount = MoneyPolicy.MulDivRound(distanceAmount, 1, 2);
            lines.Add(new LineItem
            {
                Code = "YER-KM",
                Category = LineCategory.YerDegistirme,
                Title = input.HalfDistanceAsAppointedSpouse ? "Yer değiştirme – mesafe (eş, yarı)" : "Yer değiştirme – mesafe",
                Formula = input.HalfDistanceAsAppointedSpouse
                    ? $"{input.DistanceKilometers.ToString("0.###", MoneyPolicy.Tr)} km × gündeliğin %5’i × 1/2 = {MoneyPolicy.Format(distanceAmount)}"
                    : $"{input.DistanceKilometers.ToString("0.###", MoneyPolicy.Tr)} km × gündeliğin %5’i = {MoneyPolicy.Format(distanceAmount)}",
                RoundedKurus = distanceAmount,
                Citation = input.HalfDistanceAsAppointedSpouse ? "6245 m. 45 son fıkra" : "6245 m. 45/c ve m. 47",
                RuleCode = "HK-45",
                CountsTowardPayable = true
            });

            if (!spouseBlocks)
            {
                var eligible = input.Family.Where(f => f.Eligible && !f.PaidOnLinkedRecord && !(f.CivilServantSpouse && f.SpouseRoute == SpouseRoute.SamePlace)).ToList();
                var familyLumpExact = match.DailyKurus * 10L * eligible.Count;
                var cap = match.DailyKurus * 40L;
                var familyLump = Math.Min(familyLumpExact, cap);
                lines.Add(new LineItem
                {
                    Code = "YER-AILE",
                    Category = LineCategory.YerDegistirme,
                    Title = "Yer değiştirme – aile",
                    Formula = $"{eligible.Count} fert × 10 × {MoneyPolicy.Format(match.DailyKurus)}; tavan 40 kat = {MoneyPolicy.Format(familyLump)}",
                    RoundedKurus = familyLump,
                    Citation = "6245 m. 45/b",
                    RuleCode = "HK-45",
                    CountsTowardPayable = true
                });

                long familyTravelDaily = 0;
                long familyTransport = 0;
                foreach (var member in eligible.Where(f => f.TravelsWithOfficer))
                {
                    familyTravelDaily += travelDaily;
                    familyTransport += member.TransportKurus;
                }
                lines.Add(new LineItem
                {
                    Code = "AILE-GUNDELIK",
                    Category = LineCategory.Aile,
                    Title = "Aile yolculuk gündeliği",
                    Formula = $"Birlikte seyahat eden {eligible.Count(f => f.TravelsWithOfficer)} fert × {MoneyPolicy.Format(travelDaily)} = {MoneyPolicy.Format(familyTravelDaily)}",
                    RoundedKurus = familyTravelDaily,
                    Citation = "6245 m. 44",
                    RuleCode = "HK-44",
                    CountsTowardPayable = true
                });
                lines.Add(new LineItem
                {
                    Code = "AILE-TASIT",
                    Category = LineCategory.Aile,
                    Title = "Aile taşıt ücreti",
                    Formula = $"Beyan edilen fert taşıtları = {MoneyPolicy.Format(familyTransport)}",
                    RoundedKurus = familyTransport,
                    Citation = "6245 m. 44. Özel taşıt kirası ayrıca mükerrer ödenmez; tutar beyanıdır.",
                    RuleCode = "HK-44",
                    CountsTowardPayable = true
                });
            }
        }

        var definitive = !statuteBlocked && !spouseBlocks && !findings.Any(f => f.Level == FindingLevel.Engel);
        if (!definitive)
        {
            lines = lines.Select(line => new LineItem
            {
                Code = line.Code,
                Category = line.Category,
                Title = line.Title,
                Formula = line.Formula + " (kesin tutar değildir)",
                RoundedKurus = line.RoundedKurus,
                Citation = line.Citation,
                RuleCode = line.RuleCode,
                CountsTowardPayable = false
            }).ToList();
        }

        findings.Add(F(MoneyPolicy.Code, FindingLevel.Bilgi,
            "Yer değiştirme ve yolculuk gündeliği tam katlardan oluşur. Mesafe tutarı kilometrenin binde biri hassasiyetinde bir kez yuvarlanır.",
            MoneyPolicy.Code));

        long preview = lines.Sum(l => l.RoundedKurus);
        long? Sum(LineCategory category) => definitive ? lines.Where(l => l.Category == category).Sum(l => l.RoundedKurus) : null;
        var total = definitive ? preview : (long?)null;
        long? payable = null;
        long? refund = null;
        if (total is not null)
        {
            payable = total.Value >= input.AdvanceKurus ? total.Value - input.AdvanceKurus : 0;
            refund = total.Value >= input.AdvanceKurus ? 0 : input.AdvanceKurus - total.Value;
        }

        return new CalculationOutcome
        {
            MissionLabel = "Sürekli görev yolluğu",
            TariffVersion = schedule?.Version ?? "—",
            RuleSetVersion = input.RuleSetVersion,
            Verification = definitive ? VerificationStatus.Verified : VerificationStatus.PendingReview,
            IsDefinitive = definitive,
            CanFinalize = definitive,
            Lines = lines,
            Findings = findings,
            Citations = citations,
            DailyKurus = Sum(LineCategory.Gundelik),
            TravelKurus = Sum(LineCategory.Yol),
            FamilyKurus = Sum(LineCategory.Aile),
            RelocationKurus = Sum(LineCategory.YerDegistirme),
            OtherKurus = 0,
            AccommodationKurus = 0,
            TotalKurus = total,
            AdvanceKurus = input.AdvanceKurus,
            PayableKurus = payable,
            RefundKurus = refund,
            PreviewTotalKurus = preview,
            InputSummary = $"Atama {input.AssignmentDate:dd.MM.yyyy}; {input.DistanceKilometers.ToString("0.###", MoneyPolicy.Tr)} km"
        };
    }

    private static long DistanceAllowance(long dailyKurus, decimal kilometers)
    {
        if (kilometers <= 0)
            return 0;
        var thousandths = (long)decimal.Round(kilometers * 1000m, 0, MidpointRounding.AwayFromZero);
        return MoneyPolicy.MulDivRound(dailyKurus, thousandths * 5L, 100_000L);
    }

    private static Finding F(string code, FindingLevel level, string message, string? rule) =>
        new() { Code = code, Level = level, Message = message, RuleCode = rule };

    private static void Cite(List<LegalCitation> citations, string code, string text) =>
        citations.Add(new LegalCitation { RuleCode = code, Text = text });
}

public static class AdvanceSettlement
{
    public static (long Payable, long Refund) Split(long totalKurus, long advanceKurus)
    {
        if (totalKurus < 0 || advanceKurus < 0)
            throw new ArgumentOutOfRangeException(nameof(totalKurus));
        return totalKurus >= advanceKurus
            ? (totalKurus - advanceKurus, 0)
            : (0, advanceKurus - totalKurus);
    }

    public static DateOnly DeclarationDue(DateOnly returnOrArrival, bool permanentAssignment) =>
        returnOrArrival.AddMonths(1);

    public static bool IsOverdue(DateOnly due, DateOnly today, bool settled) => !settled && today > due;
}

public sealed class EscortPersonRequest
{
    public required string PersonKey { get; init; }
    public required TemporaryDutyInput Input { get; init; }
}

public sealed class EscortPersonResult
{
    public required string PersonKey { get; init; }
    public required CalculationOutcome Outcome { get; init; }
    public string? Error { get; init; }
}

public static class EscortBatchCalculator
{
    public static IReadOnlyList<EscortPersonResult> Calculate(IReadOnlyList<EscortPersonRequest> people, CancellationToken cancellationToken, IProgress<int>? progress)
    {
        var results = new List<EscortPersonResult>(people.Count);
        for (var i = 0; i < people.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var person = people[i];
            try
            {
                var outcome = TemporaryDutyCalculator.Calculate(person.Input);
                results.Add(new EscortPersonResult { PersonKey = person.PersonKey, Outcome = outcome });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                results.Add(new EscortPersonResult
                {
                    PersonKey = person.PersonKey,
                    Error = "Bu personelin hesabı tamamlanamadı.",
                    Outcome = new CalculationOutcome
                    {
                        MissionLabel = "Sevk",
                        TariffVersion = "—",
                        RuleSetVersion = person.Input.RuleSetVersion,
                        Verification = VerificationStatus.PendingReview,
                        IsDefinitive = false,
                        CanFinalize = false,
                        Findings = [new Finding { Code = "HESAP", Level = FindingLevel.Engel, Message = "Hesaplama tamamlanamadı." }]
                    }
                });
            }
            progress?.Report(i + 1);
        }
        return results;
    }
}

public static class SharedCost
{
    public static bool TryAllocate(long invoiceKurus, IReadOnlyList<long?> documented, bool equalRequested, out long[] shares, out string? error)
    {
        shares = new long[documented.Count];
        error = null;
        if (invoiceKurus < 0)
        {
            error = "Negatif fatura.";
            return false;
        }
        if (documented.All(x => x is not null))
        {
            long sum = 0;
            for (var i = 0; i < documented.Count; i++)
            {
                if (documented[i] < 0)
                {
                    error = "Negatif kişi tutarı.";
                    return false;
                }
                shares[i] = documented[i]!.Value;
                sum += shares[i];
            }
            if (sum != invoiceKurus)
            {
                error = "Kişi tutarlarının toplamı fatura tutarına eşit değil.";
                return false;
            }
            return true;
        }
        if (documented.Any(x => x is not null))
        {
            error = "Kimi kişide tutar var, kimisinde yok.";
            return false;
        }
        if (!equalRequested || documented.Count == 0)
        {
            error = "Kişi tutarı yok. Eşit bölüşüm istenmedi.";
            return false;
        }
        var each = invoiceKurus / documented.Count;
        var remainder = invoiceKurus % documented.Count;
        for (var i = 0; i < documented.Count; i++)
            shares[i] = each + (i < remainder ? 1 : 0);
        return true;
    }
}
