// Root myDeserializedClass = JsonConvert.DeserializeObject<List<Root>>(myJsonResponse);
using Newtonsoft.Json;

public class Envelope
{
    [JsonProperty("transport")]
    public string Transport { get; set; }

    [JsonProperty("targets")]
    public string Targets { get; set; }

    [JsonProperty("sender")]
    public string Sender { get; set; }
}

public class Flags
{
    [JsonProperty("is-test-mode")]
    public bool IsTestMode { get; set; }

    [JsonProperty("is-authenticated")]
    public bool IsAuthenticated { get; set; }
}

public class Headers
{
    [JsonProperty("message-id")]
    public string MessageId { get; set; }

    [JsonProperty("to")]
    public string To { get; set; }

    [JsonProperty("subject")]
    public string Subject { get; set; }

    [JsonProperty("from")]
    public string From { get; set; }
}

public class Message
{
    [JsonProperty("size")]
    public int Size { get; set; }

    [JsonProperty("headers")]
    public Headers Headers { get; set; }
}

public class KittenmailInboxResponseModel
{
    [JsonProperty("originating-ip")]
    public string OriginatingIp { get; set; }

    [JsonProperty("timestamp")]
    public double Timestamp { get; set; }

    [JsonProperty("recipient-domain")]
    public string RecipientDomain { get; set; }

    [JsonProperty("envelope")]
    public Envelope Envelope { get; set; }

    [JsonProperty("flags")]
    public Flags Flags { get; set; }

    [JsonProperty("event")]
    public string Event { get; set; }

    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("log-level")]
    public string LogLevel { get; set; }

    [JsonProperty("tags")]
    public List<object> Tags { get; set; }

    [JsonProperty("storage")]
    public Storage Storage { get; set; }

    [JsonProperty("message")]
    public Message Message { get; set; }

    [JsonProperty("recipient")]
    public string Recipient { get; set; }

    [JsonProperty("user-variables")]
    public UserVariables UserVariables { get; set; }

    [JsonProperty("method")]
    public string Method { get; set; }
}

public class Storage
{
    [JsonProperty("region")]
    public string Region { get; set; }

    [JsonProperty("env")]
    public string Env { get; set; }

    [JsonProperty("key")]
    public string Key { get; set; }

    [JsonProperty("url")]
    public string Url { get; set; }
}

public class UserVariables
{
}

