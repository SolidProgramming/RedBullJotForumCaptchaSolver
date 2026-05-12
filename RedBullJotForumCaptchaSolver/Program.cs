using HtmlAgilityPack;
using Newtonsoft.Json;
using Pastel;
using PuppeteerSharp;
using PuppeteerSharp.BrowserData;
using RedBullJotForumCaptchaSolver;
using System.Drawing;
using System.Runtime.InteropServices;

class Programm
{
    // P/Invoke declarations
    private const int STD_OUTPUT_HANDLE = -11;
    private const uint ENABLE_VIRTUAL_TERMINAL_PROCESSING = 4;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll")]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

    const string KeysFolder = "__keys__";
    const SupportedBrowser TargetBrowser = SupportedBrowser.Chrome;
    static IBrowser? Browser = default;
    static System.Timers.Timer tmTimerCheck = new(TimeSpan.FromSeconds(2));

    static List<User> Users = [];
    static List<System.Timers.Timer> timers = [];

    static async Task Main(string[] args)
    {
        // Get the handle to the standard output stream
        nint handle = GetStdHandle(STD_OUTPUT_HANDLE);

        // Get the current console mode
        uint mode;
        if(!GetConsoleMode(handle, out mode))
        {
            Console.Error.WriteLine("Failed to get console mode");
            return;
        }

        // Enable the virtual terminal processing mode
        mode |= ENABLE_VIRTUAL_TERMINAL_PROCESSING;
        if(!SetConsoleMode(handle, mode))
        {
            Console.Error.WriteLine("Failed to set console mode");
            return;
        }

        if(!Directory.Exists(KeysFolder))
            Directory.CreateDirectory(KeysFolder);

        tmTimerCheck.Elapsed += TmTimerCheck_Elapsed;

        int count = GetCount();

        Console.WriteLine($"\nCreating >> {count.ToString().Pastel("#d66111")} << account{(count > 1 ? "s" : "")} now!\n".Pastel("#b326d3"));

        for(int i = 1; i <= count; i++)
        {
            User userWithMail = await EmailService.CreateEmailAsync();

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Creating Account: ".Pastel("#ffd000") + $"{i.ToString().Pastel("#07b651")}/{count.ToString().Pastel("#07b651")} | {userWithMail.Email.Pastel("#065af5")}");

            Users.Add(userWithMail);

            await SpinupBrowser();

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Navigating to giveaway page...".Pastel("#ffd000"));

            using IPage page = await Browser.NewPageAsync();

            await page.GoToAsync("https://redbull.jotform.com/250441594793060");
            await page.WaitForSelectorAsync("#customFieldFrame_27");

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Searching for iframes...".Pastel("#ffd000"));

            IElementHandle iframeHandle = await page.QuerySelectorAsync("#customFieldFrame_27");

            IFrame iframeMain = await iframeHandle.ContentFrameAsync();

            IFrame? iframeCaptcha = iframeMain.Page.Frames.FirstOrDefault(_ => _.Url.Contains("https://widgets.jotform.io/mathCaptcha"));
            IFrame? iframeCheckbox = iframeMain.Page.Frames.FirstOrDefault(_ => _.Url.Contains("https://jotform-widgets.eu-central-1.compl-production.redbullaws.com/widgets/consent"));

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Filling '".Pastel("#ffd000") + "Firstname".Pastel("#065af5") + "' input...".Pastel("#ffd000"));
            await page.TypeAsync("#first_4", userWithMail.FirstName, new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Filling '".Pastel("#ffd000") + "Lastname".Pastel("#065af5") + "' input...".Pastel("#ffd000"));
            await page.TypeAsync("#last_4", userWithMail.LastName, new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Filling '".Pastel("#ffd000") + "Email".Pastel("#065af5") + "' input...".Pastel("#ffd000"));
            await page.TypeAsync("#input_5", userWithMail.Email, new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });

            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + "Finding and solving ".Pastel("#ffd000") + "captcha".Pastel("#065af5") + "...".Pastel("#ffd000"));
            string html = await iframeCaptcha.GetContentAsync();

            HtmlDocument doc = new();
            doc.LoadHtml(html);

            HtmlNode? numberNode = doc.GetElementbyId("number");
            HtmlNode? functionNode = doc.GetElementbyId("function");
            HtmlNode? number2Node = doc.GetElementbyId("number2");
            HtmlNode? resultNode = doc.GetElementbyId("result");

            string? result = CalculateResult(int.Parse(numberNode.InnerText.Trim()), int.Parse(number2Node.InnerText.Trim()), functionNode.InnerText.Trim());

            await iframeCaptcha.TypeAsync("#result", result.ToString(), new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });
            Print($"{GetConsoleProgressbarText(i - 1, count)} | " + $"Captcha solved: {numberNode.InnerText.Pastel("#c22206")} {functionNode.InnerText} {number2Node.InnerText.Pastel("#c22206")} = {result.Pastel("#03bc1d")}".Pastel("#ffd000"));

            await iframeCheckbox.WaitForSelectorAsync("input");
            await iframeCheckbox.ClickAsync("input", new PuppeteerSharp.Input.ClickOptions() { Button = PuppeteerSharp.Input.MouseButton.Left, Delay = GetRandomDelay() });

            await page.QuerySelectorAsync("form[name='form_250441594793060']").EvaluateFunctionAsync("form => form.submit()");

            await page.WaitForNavigationAsync(new NavigationOptions() { Timeout = 5000 });
            await page.CloseAsync();

            int delay = new Random().Next(1000, 2500);
            Print($"{GetConsoleProgressbarText(i, count)} | " + $"Email for {userWithMail.Email.Pastel("#065af5")} should arrive soon!".Pastel("#ffd000"));
            await Task.Delay(delay);
        }

        foreach(IPage page in await Browser.PagesAsync())
        {
            await page.CloseAsync();
        }

        await Browser.CloseAsync();

        Console.WriteLine();

        foreach(User user in Users)
        {
            System.Timers.Timer tmCheckmails = new(TimeSpan.FromSeconds(10));
            tmCheckmails.Elapsed += (sender, e) => Checkmail(sender, e, user);

            timers.Add(tmCheckmails);
            tmCheckmails.Start();

            Print($"{GetConsoleProgressbarText(timers.Count, Users.Count)} | " + "Creating Email Listener Tasks...".Pastel("#ffd000"));
            await Task.Delay(new Random().Next(1000, 3000));
        }

        Console.WriteLine("");
        tmTimerCheck.Start();

        Console.ReadKey();
        Console.ReadKey();
    }

    static void TmTimerCheck_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        int runningTimers = timers.Count(_ => _.Enabled);

        if(runningTimers == 0)
        {
            tmTimerCheck.Stop();
            Print($"{GetConsoleProgressbarText(timers.Count - runningTimers, timers.Count)} | " + "All Emails arrived!".Pastel("#07b651"));
            Console.WriteLine($"\n\n{DateTime.Now} Press any key to close...".Pastel("#e91e63"));
            return;
        }

        Print($"{GetConsoleProgressbarText(timers.Count - runningTimers, timers.Count)} | " + $"Waiting for {runningTimers.ToString().Pastel("#065af5")} Email{(runningTimers > 1 ? "s" : "")} to arrive....".Pastel("#ffd000"));
    }

    static async void Checkmail(object? sender, System.Timers.ElapsedEventArgs e, User user)
    {
        if(sender is null)
            return;

        System.Timers.Timer timer = (System.Timers.Timer)sender;

        if(user is null || string.IsNullOrEmpty(user.Email))
            timer.Stop();

        using HttpClient client = new();
        string? inbox = await client.GetStringAsync($"https://inboxkitten.com/api/v1/mail/list?recipient=" + user.Email);

        List<KittenmailInboxResponseModel>? kittenmailInbox = JsonConvert.DeserializeObject<List<KittenmailInboxResponseModel>>(inbox);

        KittenmailInboxResponseModel? redbullMail = kittenmailInbox.FirstOrDefault(_ => _.Message.Headers.Subject.Equals("Assasin's Creed Shadows x Red Bull Items"));

        if(redbullMail is not null)
        {
            string? html = await client.GetStringAsync($"https://inboxkitten.com/api/v1/mail/getHtml?region={redbullMail.Storage.Region}&key={redbullMail.Storage.Key}");
            await File.WriteAllTextAsync(Path.Combine(KeysFolder, user.Email) + ".html", html);
            timer.Stop();
        }
    }

    static int GetCount()
    {
        Console.WriteLine("How many accounts/keys?".Pastel("#b326d3"));
        if(!int.TryParse(Console.ReadLine(), out int count) || count <= 0)
        {
            GetCount();
        }
        return count;
    }

    static async Task SpinupBrowser()
    {
        if(Browser != null)
            return;

        BrowserFetcherOptions browserFetcherOptions = new() { Browser = TargetBrowser };
        BrowserFetcher? browserFetcher = new(browserFetcherOptions);

        InstalledBrowser? installedBrowser = browserFetcher.GetInstalledBrowsers()
                              .Where(_ => _.Browser == TargetBrowser).MaxBy(_ => _.BuildId);


        if(installedBrowser == null)
        {
            Print($"{TargetBrowser} is not installed! Trying to download latest version...");

            installedBrowser = await browserFetcher.DownloadAsync(BrowserTag.Latest);

            Print($"{TargetBrowser} finished downloading...");
        }

        try
        {
            Browser = await Puppeteer.LaunchAsync(
                new LaunchOptions()
                {
                    //Headless = false,
                    ExecutablePath = installedBrowser.GetExecutablePath(),
                    //Args = new[] { "--start-maximized", "--window-size=1920,1080" }
                });
        }
        catch(Exception ex)
        {
            Console.WriteLine($"{DateTime.Now} {TargetBrowser} startup failed with error: {ex}.".Pastel("#e91e63"));
            throw;
        }
    }

    static string? CalculateResult(int x, int y, string function)
    {
        return function switch
        {
            "+" => (x + y).ToString(),
            "-" => (x - y).ToString(),
            "x" => (x * y).ToString(),
            _ => null,
        };
    }

    static int GetRandomDelay() => new Random().Next(25, 50);

    static string GetConsoleProgressbarText(int current, int max)
    {
        int maxSteps = 20;
        decimal percent = (decimal)current / max * 100;
        int steps = (int)percent / 5;

        int blankSteps = maxSteps - steps;

        string whitespace = "-".Pastel("#a6a6a6");

        string x = $"{current:D2}".Pastel("#ffad14");
        string y = $"{max:D2}".Pastel("#ffad14");

        return $"({x} / {y}) [{"#".Pastel("#07b651").Repeat(steps)}{whitespace.Repeat(blankSteps)}]";
    }

    static void Print(string text)
    {
        Console.Out.Write($"\x1B[{text.Length}D");
        Console.Out.Write($"\x1B[{text.Length}P");

        while(Console.GetCursorPosition().Left > 0)
        {
            Console.Out.Write($"\x1B[1D");
            Console.Out.Write($"\x1B[1P");
        }

        Console.Out.Write(text);
    }
}

