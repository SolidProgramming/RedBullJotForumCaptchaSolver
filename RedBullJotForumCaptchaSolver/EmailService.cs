using PuppeteerSharp.Cdp;
using System.Net;
using System.Text;

internal static class EmailService
{
    private const string InboxUrl = "https://inboxkitten.com/inbox/";
    private const string HosterPrefix = "@inboxkitten.com";

    internal static async Task<User> CreateEmailAsync()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        Random rnd = new();
        string firstName = new(Enumerable.Repeat(chars, rnd.Next(5, 8)).Select(s => s[rnd.Next(s.Length)]).ToArray());
        string lastName = new(Enumerable.Repeat(chars, rnd.Next(5, 12)).Select(s => s[rnd.Next(s.Length)]).ToArray());
        int age = new Random().Next(1, 99);

        string mail = $"{firstName}_{lastName}{age}";
        string email = $"{mail}{HosterPrefix}";
        string inbox = $"{InboxUrl}{mail}/list";

        await GetAsync(inbox, allowRedirection: true);

        return new() { FirstName = firstName, LastName = lastName, Age = age, Email = email, Inbox = inbox };
    }

    private static CookieCollection Cookies = new();

    internal static async Task<string?> PostAsync(string URL, string Post, bool allowRedirection = false)
    {
        return await Task.Run(() =>
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(URL);
                request.Method = "POST";
                request.Headers.Add("X-Requested-With", "XMLHttpRequest");
                request.ContentType = "application/x-www-form-urlencoded";
                request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/92.0.4515.159 Safari/537.36";
                //"Mozilla/5.0 (Windows NT 6.1; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/63.0.3239.132 Safari/537.36";//"Mozilla/5.0 (Windows; U; WIndows NT 6.1; ru; rv:1.9.2.3) Gecko/20100401 Firefox/4.0 (.NET CLR 3.5.30729)";
                request.CookieContainer = new CookieContainer();
                foreach(Cookie entry in Cookies)
                {
                    request.CookieContainer.Add(entry);
                }
                request.AllowAutoRedirect = allowRedirection;
                // Wenn wir request sagen, das wir KEINEN proxy haben, sucht er keinen und die Anfrage geht um einiges schneller
                request.Proxy = null;

                // Post-Daten definieren und abschicken
                string PostData = Post;
                byte[] byteArray = Encoding.Default.GetBytes(PostData);
                request.ContentLength = byteArray.Length;
                Stream DataStream = request.GetRequestStream();
                DataStream.Write(byteArray, 0, byteArray.Length);
                DataStream.Close();

                // Rückgabe holen
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                DataStream = response.GetResponseStream();
                StreamReader reader = new(DataStream);
                string ServerResponse = reader.ReadToEnd();
                reader.Close();
                DataStream.Close();

                foreach(Cookie cook in response.Cookies)
                {
                    //MessageBox.Show(Convert.ToString(cook));
                    Cookies.Add(cook);
                }

                response.Close();

                return ServerResponse;
            }
            catch(Exception ex)
            {
                return null;
            }

        });

    }
    internal static async Task<string?> GetAsync(string URL, bool allowRedirection = false)
    {
        return await Task.Run(() =>
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(URL);
                request.Method = "GET";
                request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/92.0.4515.159 Safari/537.36";
                request.Headers.Add("X-Requested-With", "XMLHttpRequest");
                //"Mozilla/5.0 (Windows NT 6.1; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/63.0.3239.132 Safari/537.36";//"Mozilla/5.0 (Windows; U; WIndows NT 6.1; ru; rv:1.9.2.3) Gecko/20100401 Firefox/4.0 (.NET CLR 3.5.30729)";
                request.CookieContainer = new CookieContainer();
                foreach(Cookie entry in Cookies)
                {
                    request.CookieContainer.Add(entry);
                }
                request.AllowAutoRedirect = allowRedirection;
                request.Proxy = null;
                Stream DataStream = default;
                // Rückgabe holen
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                DataStream = response.GetResponseStream();
                StreamReader reader = new(DataStream);
                string ServerResponse = reader.ReadToEnd();

                foreach(Cookie cook in response.Cookies)
                {
                    Cookies.Add(cook);
                }

                reader.Close();
                DataStream.Close();
                response.Close();

                return ServerResponse;
            }
            catch(Exception ex)
            {
                return null;
            }

        });
    }
}

