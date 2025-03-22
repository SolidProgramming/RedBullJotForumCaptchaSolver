using HtmlAgilityPack;
using Newtonsoft.Json;
using PuppeteerSharp;
using PuppeteerSharp.BrowserData;

const string MailFilePath = "emails.txt";
const SupportedBrowser TargetBrowser = SupportedBrowser.Chrome;
IBrowser? Browser = default;

UserModel? fakeUsers = await GetFakeUsers();

Console.WriteLine($"{DateTime.Now} Loaded {fakeUsers.Total} Fake Users...");

string[] alreadyCreated = await File.ReadAllLinesAsync(MailFilePath);

List<User> usersLeft = fakeUsers.Users.Where(u => !alreadyCreated.Any(_ => _.StartsWith($"{u.FirstName}_{u.LastName}{u.Age}"))).ToList();

Console.WriteLine($"{DateTime.Now} {alreadyCreated.Length} of {fakeUsers.Total} already created. {usersLeft.Count} left to create!");

await SpinupBrowser();

foreach (User user in usersLeft)
{
    User? userWithMail = await EmailService.CreateEmailAsync(user);

    Console.WriteLine($"{DateTime.Now} Loading Redbull Form...");

    using IPage page = await Browser.NewPageAsync();
    await page.SetViewportAsync(new ViewPortOptions() { Height = 0, Width = 0 });
    await page.GoToAsync("https://redbull.jotform.com/250441594793060");
    await page.WaitForSelectorAsync("#customFieldFrame_27");
    IElementHandle iframeHandle = await page.QuerySelectorAsync("#customFieldFrame_27");

    IFrame iframeMain = await iframeHandle.ContentFrameAsync();

    IFrame? iframeCaptcha = iframeMain.Page.Frames.FirstOrDefault(_ => _.Url.Contains("https://widgets.jotform.io/mathCaptcha"));
    IFrame? iframeCheckbox = iframeMain.Page.Frames.FirstOrDefault(_ => _.Url.Contains("https://jotform-widgets.eu-central-1.compl-production.redbullaws.com/widgets/consent"));

    await page.TypeAsync("#first_4", user.FirstName, new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });
    await page.TypeAsync("#last_4", user.LastName, new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });
    await page.TypeAsync("#input_5", userWithMail.Email, new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });

    string html = await iframeCaptcha.GetContentAsync();

    HtmlDocument doc = new();
    doc.LoadHtml(html);

    HtmlNode? numberNode = doc.GetElementbyId("number");
    HtmlNode? functionNode = doc.GetElementbyId("function");
    HtmlNode? number2Node = doc.GetElementbyId("number2");
    HtmlNode? resultNode = doc.GetElementbyId("result");

    string? result = CalculateResult(int.Parse(numberNode.InnerText.Trim()), int.Parse(number2Node.InnerText.Trim()), functionNode.InnerText.Trim());

    Console.WriteLine($"{DateTime.Now} Captcha solved: {numberNode.InnerText} {functionNode.InnerText} {number2Node.InnerText} = {result}");

    await iframeCaptcha.TypeAsync("#result", result.ToString(), new PuppeteerSharp.Input.TypeOptions() { Delay = GetRandomDelay() });

    await iframeCheckbox.WaitForSelectorAsync("input");
    await iframeCheckbox.ClickAsync("input", new PuppeteerSharp.Input.ClickOptions() { Button = PuppeteerSharp.Input.MouseButton.Left, Delay = GetRandomDelay() });

    await page.QuerySelectorAsync("form[name='form_250441594793060']").EvaluateFunctionAsync("form => form.submit()");

    await page.WaitForNavigationAsync(new NavigationOptions() { Timeout = 5000 });
    await page.CloseAsync();

    await File.AppendAllLinesAsync(MailFilePath, [$"{userWithMail.Email}:{userWithMail.Inbox} ({DateTime.Now})"]);

    Console.WriteLine($"{DateTime.Now} Form for Email {userWithMail.Email} sent!");

    await Task.Delay(5000);
}

foreach (IPage page in await Browser.PagesAsync())
{
    await page.CloseAsync();
}

await Browser.CloseAsync();

Console.WriteLine($"\n{DateTime.Now} Finished!!! Press any key to close...");
Console.ReadKey();

async Task<UserModel?> GetFakeUsers()
{
    using HttpClient client = new();
    string? usersJson = await client.GetStringAsync("https://dummyjson.com/users?limit=0");
    return JsonConvert.DeserializeObject<UserModel>(usersJson);
}

async Task SpinupBrowser()
{
    BrowserFetcherOptions browserFetcherOptions = new() { Browser = TargetBrowser };
    BrowserFetcher? browserFetcher = new(browserFetcherOptions);

    InstalledBrowser? installedBrowser = browserFetcher.GetInstalledBrowsers()
                          .Where(_ => _.Browser == TargetBrowser).MaxBy(_ => _.BuildId);


    if (installedBrowser == null)
    {
        Console.WriteLine($"{DateTime.Now} {TargetBrowser} is not installed! Trying to download latest version...");

        installedBrowser = await browserFetcher.DownloadAsync(BrowserTag.Latest);

        Console.WriteLine($"{DateTime.Now} {TargetBrowser} finished downloading...");
    }

    try
    {
        Console.WriteLine($"{DateTime.Now} Trying to startup {TargetBrowser}...");

        Browser = await Puppeteer.LaunchAsync(
            new LaunchOptions()
            {
                //Headless = false,
                ExecutablePath = installedBrowser.GetExecutablePath(),
                //Args = new[] { "--start-maximized", "--window-size=1920,1080" }
            });

        Console.WriteLine($"{DateTime.Now} {TargetBrowser} startup finished.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{DateTime.Now} {TargetBrowser} startup failed with error: {ex}.");
        throw;
    }
}

string? CalculateResult(int x, int y, string function)
{
    return function switch
    {
        "+" => ( x + y ).ToString(),
        "-" => ( x - y ).ToString(),
        "x" => ( x * y ).ToString(),
        _ => null,
    };
}

int GetRandomDelay() => new Random().Next(10, 50);