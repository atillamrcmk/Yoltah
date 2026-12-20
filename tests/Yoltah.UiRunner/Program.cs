using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Automation;
using System.Windows.Forms;

var exe = args[0];
var data = args[1];
var shots = args.Length > 2 ? args[2] : Path.GetTempPath();
var lines = new List<string>();
var targetPid = 0;
if (args.Contains("--sevki"))
{
    Directory.CreateDirectory(data);
    var app = Process.Start(new ProcessStartInfo(exe, "--veri \"" + data + "\"") { UseShellExecute = true })!;
    targetPid = app.Id;
    if (!WaitWindow(60000))
    {
        Console.WriteLine("Pencere açılmadı.");
        return;
    }
    app.Refresh();
    if (app.MainWindowHandle != IntPtr.Zero)
        WindowPlacement.Move(app.MainWindowHandle, 80, 40, 1440, 860);
    Thread.Sleep(500);
    if (FindName("Devam") is not null)
    {
        if (Find("Kurum") is not null)
            SetValue("Kurum", "Örnek Kurum");
        if (Find("AdSoyad") is not null)
            SetValue("AdSoyad", "Ayşe Yönetici");
        SetValue("Kullanici", "mutemet");
        var password = Find("Parola") ?? throw new InvalidOperationException("Parola alanı yok");
        password.SetFocus();
        SendKeys.SendWait("Sifre12345");
        Thread.Sleep(200);
        Invoke(FindName("Devam")!);
        Thread.Sleep(1500);
    }
    Invoke(FindName("Sevk ve nakil") ?? throw new InvalidOperationException("Sevk ve nakil yok"));
    Thread.Sleep(800);
    Invoke(FindName("Örnek sevki doldur ve aktar") ?? throw new InvalidOperationException("Örnek sevk düğmesi yok"));
    Thread.Sleep(4000);
    SelectTab("Sonuçlar");
    app.Refresh();
    if (app.MainWindowHandle != IntPtr.Zero)
        WindowPlacement.Move(app.MainWindowHandle, 80, 40, 1440, 860);
    Console.WriteLine("Sevk örneği dolduruldu. Pencere açık.");
    return;
}

if (args.Contains("--v15") || args.Contains("--goster"))
{
    Directory.CreateDirectory(data);
    Directory.CreateDirectory(shots);
    var app = Process.Start(new ProcessStartInfo(exe, "--veri \"" + data + "\"") { UseShellExecute = true })!;
    targetPid = app.Id;
    if (!WaitWindow(60000))
    {
        Console.WriteLine("Pencere açılmadı.");
        return;
    }
    app.Refresh();
    if (app.MainWindowHandle != IntPtr.Zero)
        WindowPlacement.Move(app.MainWindowHandle, 80, 40, 1440, 860);
    Thread.Sleep(500);
    if (FindName("Devam") is not null)
    {
        SetValue("Kurum", "Örnek Kurum");
        SetValue("AdSoyad", "Ayşe Yönetici");
        SetValue("Kullanici", "mutemet");
        var password = Find("Parola") ?? throw new InvalidOperationException("Parola alanı yok");
        password.SetFocus();
        SendKeys.SendWait("Sifre12345");
        Thread.Sleep(200);
        Invoke(FindName("Devam")!);
        Thread.Sleep(1500);
    }
    Invoke(FindName("Sevk ve nakil") ?? throw new InvalidOperationException("Sevk ve nakil yok"));
    Thread.Sleep(600);
    SelectTab("Sevk gideri");
    Invoke(FindName("REF-002") ?? throw new InvalidOperationException("REF-002 yok"));
    Thread.Sleep(700);
    var show = args.Contains("--goster");
    if (!show)
    {
        SelectTab("Mali mutabakat");
        Shot("v15-mutabakat");
    }
    SelectTab("Hesaplama dökümü");
    if (!show)
        Shot("v15-dokum");
    SelectTab("Toplu bildirim");
    Thread.Sleep(400);
    Invoke(FindName("Dört personeli hesapla") ?? throw new InvalidOperationException("Toplu hesap yok"));
    Thread.Sleep(500);
    if (!show)
    {
        Shot("v15-toplu");
        Invoke(FindName("Taslak PDF ve Excel yaz") ?? throw new InvalidOperationException("Taslak yaz yok"));
        Thread.Sleep(800);
        Console.WriteLine("V1.5 kabul adımları tamam.");
        try { app.Kill(true); } catch { }
    }
    else
    {
        app.Refresh();
        if (app.MainWindowHandle != IntPtr.Zero)
            WindowPlacement.Move(app.MainWindowHandle, 80, 40, 1440, 860);
        Console.WriteLine("Örnek veriler yüklendi. Pencere açık.");
    }
    return;
}

if (args.Contains("--sevk"))
{
    Directory.CreateDirectory(data);
    Directory.CreateDirectory(shots);
    var sevkProcess = Process.Start(new ProcessStartInfo(exe, "--veri \"" + data + "\"") { UseShellExecute = true })!;
    targetPid = sevkProcess.Id;
    if (!WaitWindow(60000))
    {
        Console.WriteLine("Pencere açılmadı.");
        return;
    }
    sevkProcess.Refresh();
    if (sevkProcess.MainWindowHandle != IntPtr.Zero)
        WindowPlacement.Move(sevkProcess.MainWindowHandle, 80, 40, 1280, 760);
    Thread.Sleep(500);
    if (FindName("Devam") is not null)
    {
        SetValue("Kurum", "Örnek Kurum");
        SetValue("AdSoyad", "Ayşe Yönetici");
        SetValue("Kullanici", "mutemet");
        var password = Find("Parola") ?? throw new InvalidOperationException("Parola alanı yok");
        password.SetFocus();
        SendKeys.SendWait("Sifre12345");
        Thread.Sleep(200);
        Invoke(FindName("Devam")!);
        Thread.Sleep(1500);
    }
    var nav = FindName("Sevk ve nakil") ?? throw new InvalidOperationException("Sevk ve nakil yok");
    Invoke(nav);
    Thread.Sleep(600);
    var tab = FindName("Sevk gideri") ?? throw new InvalidOperationException("Sevk gideri yok");
    if (tab.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var select))
        ((SelectionItemPattern)select).Select();
    Thread.Sleep(400);
    Shot("v14-sevk-genel");
    var reference = FindName("Referans dökümü") ?? throw new InvalidOperationException("Referans dökümü yok");
    Invoke(reference);
    Thread.Sleep(500);
    Shot("v14-sevk-referans");
    var breakdown = FindName("Hesaplama dökümü") ?? throw new InvalidOperationException("Hesaplama dökümü yok");
    if (breakdown.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var breakdownSelect))
        ((SelectionItemPattern)breakdownSelect).Select();
    Thread.Sleep(400);
    Shot("v14-sevk-dokum");
    Console.WriteLine("Sevk gideri ekranı açıldı.");
    try { sevkProcess.Kill(true); } catch { }
    return;
}

if (args.Contains("--sure"))
{
    long Once()
    {
        var watch = Stopwatch.StartNew();
        var started = Process.Start(new ProcessStartInfo(exe, "--veri \"" + data + "\"") { UseShellExecute = true })!;
        var opened = false;
        while (watch.ElapsedMilliseconds < 30000)
        {
            if (Window() is not null)
            {
                opened = true;
                break;
            }
            Thread.Sleep(20);
        }
        started.Refresh();
        Console.WriteLine($"pencere {watch.ElapsedMilliseconds} ms küme {started.WorkingSet64 / 1024 / 1024} MB açıldı {opened}");
        try { started.Kill(true); } catch { }
        Thread.Sleep(400);
        return watch.ElapsedMilliseconds;
    }
    var cold = Once();
    var warm = Once();
    Console.WriteLine($"soğuk {cold} sıcak {warm}");
    return;
}
Directory.CreateDirectory(data);
Directory.CreateDirectory(shots);
using (var graphics = Graphics.FromHwnd(IntPtr.Zero))
    Console.WriteLine($"DPI {graphics.DpiX}x{graphics.DpiY}");
var log = Path.Combine(shots, "ui-log.txt");

void Note(string text)
{
    lines.Add(DateTime.Now.ToString("HH:mm:ss") + " " + text);
    Console.WriteLine(text);
}

AutomationElement? Window()
{
    var windows = AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.NameProperty, "YOLTAH – Yolluk ve Harcırah Hesaplama"));
    foreach (AutomationElement window in windows)
    {
        if (targetPid == 0 || window.Current.ProcessId == targetPid)
            return window;
    }
    return null;
}

void SelectTab(string name)
{
    var tab = FindName(name) ?? throw new InvalidOperationException(name + " yok");
    if (tab.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var pattern))
        ((SelectionItemPattern)pattern).Select();
    else
        Invoke(tab);
    Thread.Sleep(350);
}

void Shot(string name)
{
    var window = Window();
    if (window is null)
    {
        Note("Pencere yok: " + name);
        return;
    }
    var rect = window.Current.BoundingRectangle;
    if (rect.Width < 50 || rect.Height < 50)
    {
        Note("Pencere boyutu okunamadı: " + name);
        return;
    }
    using var bitmap = new Bitmap((int)rect.Width, (int)rect.Height);
    using var graphics = Graphics.FromImage(bitmap);
    graphics.CopyFromScreen((int)rect.X, (int)rect.Y, 0, 0, bitmap.Size);
    var path = Path.Combine(shots, name + ".png");
    bitmap.Save(path);
    Note("Görüntü " + path + " " + bitmap.Width + "x" + bitmap.Height);
}

bool WaitWindow(int ms)
{
    var until = Environment.TickCount64 + ms;
    while (Environment.TickCount64 < until)
    {
        if (Window() is not null)
            return true;
        Thread.Sleep(200);
    }
    return false;
}

AutomationElement? Find(string id) => Window()?.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));

AutomationElement? FindName(string name) => Window()?.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name));

void SetValue(string id, string value)
{
    var element = Find(id) ?? throw new InvalidOperationException(id + " bulunamadı");
    if (element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern))
        ((ValuePattern)pattern).SetValue(value);
    else
    {
        element.SetFocus();
        SendKeys.SendWait(value);
    }
}

void Invoke(AutomationElement element)
{
    if (element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var selected))
    {
        ((SelectionItemPattern)selected).Select();
        return;
    }
    if (element.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern))
        ((InvokePattern)pattern).Invoke();
    else
    {
        element.SetFocus();
        SendKeys.SendWait("{ENTER}");
    }
}

var started = Stopwatch.StartNew();
var process = Process.Start(new ProcessStartInfo(exe, "--veri \"" + data + "\" --olcum --bag") { UseShellExecute = true })!;
targetPid = process.Id;
if (!WaitWindow(60000))
{
    Note("İlk pencere 20 saniyede açılmadı.");
    File.WriteAllLines(log, lines);
    return;
}
Note("İlk pencere " + started.ElapsedMilliseconds + " ms");
process.Refresh();
if (process.MainWindowHandle != IntPtr.Zero)
    WindowPlacement.Move(process.MainWindowHandle, 80, 40, 1280, 760);
Thread.Sleep(400);
var working = Process.GetProcessById(process.Id);
working.Refresh();
Note("Açılış çalışma kümesi " + (working.WorkingSet64 / 1024 / 1024) + " MB");
try
{
    SetValue("Kurum", "Örnek Kurum");
    SetValue("AdSoyad", "Ayşe Yönetici");
    SetValue("Kullanici", "mutemet");
    var password = Find("Parola") ?? throw new InvalidOperationException("Parola alanı yok");
    password.SetFocus();
    SendKeys.SendWait("Sifre12345");
    Thread.Sleep(200);
    Shot("01-login");
    Invoke(FindName("Devam") ?? throw new InvalidOperationException("Devam yok"));
    Thread.Sleep(1500);
    Shot("02-dashboard");
    foreach (var (button, file) in new (string, string)[]
    {
        ("Personel", "03-personnel"),
        ("Geçici görev", "04-temporary-duty"),
        ("Sürekli görev", "05-permanent-duty"),
        ("Sevk ve nakil", "06-transfer"),
        ("Hesaplama geçmişi", "08-history"),
        ("Avans ve mahsup", "09-advance"),
        ("Raporlar", "10-reports"),
        ("Mevzuat ve tarifeler", "11-tariffs"),
        ("Ayarlar", "12-settings"),
        ("Belge merkezi", "08b-documents")
    })
    {
        var item = FindName(button);
        if (item is null)
        {
            Note("Düğme yok: " + button);
            continue;
        }
        var watch = Stopwatch.StartNew();
        Invoke(item);
        Thread.Sleep(700);
        Note(button + " " + watch.ElapsedMilliseconds + " ms");
        Shot(file);
    }
    var personnel = FindName("Personel");
    if (personnel is not null)
        Invoke(personnel);
    Thread.Sleep(400);
    var boxes = Window()?.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit));
    if (boxes is { Count: >= 4 })
    {
        ((ValuePattern)boxes[1].GetCurrentPattern(ValuePattern.Pattern)).SetValue("Kemal");
        ((ValuePattern)boxes[2].GetCurrentPattern(ValuePattern.Pattern)).SetValue("Öztürk");
        ((ValuePattern)boxes[3].GetCurrentPattern(ValuePattern.Pattern)).SetValue("SIC-UI");
        var save = FindName("Kaydet");
        if (save is not null)
        {
            Invoke(save);
            Thread.Sleep(800);
            Shot("11-personel-kayit");
            Note("Personel kaydı denendi.");
        }
    }
    else
        Note("Personel alanları bulunamadı. Kayıt adımı yapılmadı.");

    var escortNav = FindName("Sevk ve nakil");
    if (escortNav is not null)
        Invoke(escortNav);
    Thread.Sleep(500);
    var sharedTab = FindName("Ortak gider");
    if (sharedTab is not null)
    {
        if (sharedTab.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var tabSelect))
            ((SelectionItemPattern)tabSelect).Select();
        else
            Invoke(sharedTab);
        Thread.Sleep(400);
        Shot("07-shared-expense");
        Note("Ortak gider sekmesi açıldı.");
    }
    else
        Note("Ortak gider sekmesi bulunamadı.");

    var combo = FindName("Genel geçici görev") ?? Window()?.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox));
    if (combo is not null && combo.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var expand))
    {
        ((ExpandCollapsePattern)expand).Expand();
        Thread.Sleep(400);
        Shot("13-combobox-open");
        ((ExpandCollapsePattern)expand).Collapse();
        Note("Açılır liste açıldı.");
    }
    else
        Note("Açılır liste bulunamadı.");

    var grid = Window()?.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataGrid));
    if (grid is not null)
    {
        var row = grid.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem));
        if (row is not null && row.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var select))
        {
            ((SelectionItemPattern)select).Select();
            Thread.Sleep(300);
            Shot("14-datagrid-selected");
            Note("Tablo satırı seçildi.");
        }
        else
            Note("Seçilecek tablo satırı yok.");
    }

    process.Refresh();
    if (process.MainWindowHandle != IntPtr.Zero)
    {
        WindowPlacement.Move(process.MainWindowHandle, 40, 40, 1024, 768);
        Thread.Sleep(500);
        Shot("16-small-window");
        Note("1024x768 denendi.");
        WindowPlacement.Move(process.MainWindowHandle, 20, 20, 1366, 768);
        Thread.Sleep(400);
        Shot("16b-1366");
        WindowPlacement.Move(process.MainWindowHandle, 0, 0, 1920, 1080);
        Thread.Sleep(400);
        Shot("16c-1920");
        WindowPlacement.Move(process.MainWindowHandle, 40, 40, 1280, 720);
    }
    else
        Note("Pencere tutamacı yok. Çözünürlük denemesi yapılmadı.");

    var saveEmpty = FindName("Kaydet");
    if (saveEmpty is not null)
    {
        var clears = Window()?.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit));
        if (clears is not null)
        {
            foreach (AutomationElement box in clears)
            {
                if (box.TryGetCurrentPattern(ValuePattern.Pattern, out var valuePattern))
                    ((ValuePattern)valuePattern).SetValue("");
            }
        }
        Invoke(saveEmpty);
        Thread.Sleep(600);
        var warn = AutomationElement.RootElement.FindFirst(TreeScope.Children, new PropertyCondition(AutomationElement.NameProperty, "YOLTAH"));
        if (warn is not null)
        {
            ShotDialog(warn, Path.Combine(shots, "15-validation-error.png"));
            Note("Doğrulama penceresi göründü.");
            var ok = warn.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Tamam"));
            if (ok is not null && ok.TryGetCurrentPattern(InvokePattern.Pattern, out var okPattern))
                ((InvokePattern)okPattern).Invoke();
        }
        else
            Note("Doğrulama penceresi bulunamadı.");
    }

    var names = new[] { "Genel bakış", "Geçici görev", "Personel", "Raporlar" };
    long peak = 0;
    for (var i = 0; i < 100; i++)
    {
        var item = FindName(names[i % names.Length]);
        if (item is not null)
            Invoke(item);
        Thread.Sleep(40);
        if (i % 25 == 0)
        {
            working.Refresh();
            peak = Math.Max(peak, working.WorkingSet64);
            Note("Geçiş " + i + " küme " + (working.WorkingSet64 / 1024 / 1024) + " MB");
        }
    }
    working.Refresh();
    Note("100 geçiş sonrası küme " + (working.WorkingSet64 / 1024 / 1024) + " MB, tepe " + (peak / 1024 / 1024) + " MB");

    var second = Process.Start(new ProcessStartInfo(exe, "--veri \"" + data + "\"") { UseShellExecute = true });
    Thread.Sleep(2500);
    var dialog = AutomationElement.RootElement.FindFirst(TreeScope.Children, new PropertyCondition(AutomationElement.NameProperty, "YOLTAH"));
    if (dialog is not null)
    {
        ShotDialog(dialog, Path.Combine(shots, "12-ikinci-pencere.png"));
        Note("İkinci pencere uyarısı göründü.");
        var ok = dialog.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Tamam"));
        if (ok is not null && ok.TryGetCurrentPattern(InvokePattern.Pattern, out var okPattern))
            ((InvokePattern)okPattern).Invoke();
    }
    else
        Note("İkinci pencere uyarısı bulunamadı.");
    second?.Kill(true);
}
catch (Exception ex)
{
    Note("Durdu: " + ex.GetType().Name + " " + ex.Message);
    Shot("99-hata");
}
finally
{
    working.Refresh();
    Note("Kapanış öncesi çalışma kümesi " + (working.WorkingSet64 / 1024 / 1024) + " MB");
    try { process.Kill(true); } catch { }
    File.WriteAllLines(log, lines);
}

static void ShotDialog(AutomationElement element, string path)
{
    var rect = element.Current.BoundingRectangle;
    if (rect.Width < 20)
        return;
    using var bitmap = new Bitmap((int)rect.Width, (int)rect.Height);
    using var graphics = Graphics.FromImage(bitmap);
    graphics.CopyFromScreen((int)rect.X, (int)rect.Y, 0, 0, bitmap.Size);
    bitmap.Save(path);
}

static class WindowPlacement
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr handle, int x, int y, int width, int height, bool repaint);

    public static void Move(IntPtr handle, int x, int y, int width, int height) => MoveWindow(handle, x, y, width, height, true);
}
