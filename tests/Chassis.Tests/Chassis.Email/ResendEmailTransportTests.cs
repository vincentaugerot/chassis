using System.Net;
using System.Text.Json;
using Chassis.Email;
using Chassis.Email.Resend;

namespace Chassis.Email.Tests;

public sealed class ResendEmailTransportTests
{
    private static readonly EmailMessage Message = new(
        "Lefebvre <ne-pas-repondre@lefebvre.test>", "camille@example.com", "Invitation", "<p>Bonjour</p>", "Bonjour", "contact@lefebvre.test");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Posts_the_email_with_the_key_of_the_account_and_the_idempotency_key()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"id":"re_123"}""");
        var transport = new ResendEmailTransport(new HttpClient(handler), "re_key");

        var id = await transport.SendAsync(Message, "email-1", Token);

        id.ShouldBe("re_123");
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri.ShouldBe(ResendEmailTransport.DefaultEndpoint);
        request.Headers.Authorization!.ToString().ShouldBe("Bearer re_key");
        request.Headers.GetValues("Idempotency-Key").ShouldBe(["email-1"]);
        using var body = JsonDocument.Parse(handler.Bodies.Single());
        body.RootElement.GetProperty("from").GetString().ShouldBe("Lefebvre <ne-pas-repondre@lefebvre.test>");
        body.RootElement.GetProperty("to").EnumerateArray().Select(to => to.GetString()).ShouldBe(["camille@example.com"]);
        body.RootElement.GetProperty("subject").GetString().ShouldBe("Invitation");
        body.RootElement.GetProperty("html").GetString().ShouldBe("<p>Bonjour</p>");
        body.RootElement.GetProperty("text").GetString().ShouldBe("Bonjour");
        body.RootElement.GetProperty("reply_to").EnumerateArray().Select(to => to.GetString()).ShouldBe(["contact@lefebvre.test"]);
    }

    [Fact]
    public async Task Leaves_out_the_reply_address_when_there_is_none()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"id":"re_1"}""");

        await new ResendEmailTransport(new HttpClient(handler), "re_key").SendAsync(Message with { ReplyTo = null }, "key", Token);

        using var body = JsonDocument.Parse(handler.Bodies.Single());
        body.RootElement.TryGetProperty("reply_to", out _).ShouldBeFalse();
    }

    // The message says what failed, for the logs and the e-mail marked as failed, never the address.
    [Fact]
    public async Task Throws_the_error_of_Resend_without_the_address()
    {
        var handler = new RecordingHandler(HttpStatusCode.Forbidden,
            """{"statusCode":403,"name":"validation_error","message":"The lefebvre.test domain is not verified."}""");

        var exception = await Should.ThrowAsync<EmailTransportException>(
            new ResendEmailTransport(new HttpClient(handler), "re_key").SendAsync(Message, "key", Token));

        exception.Message.ShouldBe("Resend refused the e-mail with 403: validation_error, The lefebvre.test domain is not verified.");
        exception.Message.ShouldNotContain("camille");
    }

    [Fact]
    public async Task Throws_when_Resend_answers_something_else_than_JSON_or_is_out_of_reach()
    {
        var html = new RecordingHandler(HttpStatusCode.BadGateway, "<html>Bad gateway</html>");
        (await Should.ThrowAsync<EmailTransportException>(new ResendEmailTransport(new HttpClient(html), "k").SendAsync(Message, "key", Token)))
            .Message.ShouldBe("Resend refused the e-mail with 502: an answer that is not JSON");

        var down = new RecordingHandler(new HttpRequestException("Connection refused"));
        (await Should.ThrowAsync<EmailTransportException>(new ResendEmailTransport(new HttpClient(down), "k").SendAsync(Message, "key", Token)))
            .Message.ShouldBe("Resend is out of reach.");
    }

    [Fact]
    public async Task Refuses_an_idempotency_key_longer_than_Resend_takes()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, "{}");

        await Should.ThrowAsync<ArgumentException>(new ResendEmailTransport(new HttpClient(handler), "k")
            .SendAsync(Message, new string('k', ResendEmailTransport.MaxIdempotencyKeyLength + 1), Token));
        handler.Requests.ShouldBeEmpty();
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _answer = "";
        private readonly Exception? _failure;

        public RecordingHandler(HttpStatusCode status, string answer)
        {
            _status = status;
            _answer = answer;
        }

        public RecordingHandler(Exception failure) => _failure = failure;

        public List<HttpRequestMessage> Requests { get; } = [];

        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Bodies.Add(request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            if (_failure is not null)
                throw _failure;
            return new HttpResponseMessage(_status) { Content = new StringContent(_answer, System.Text.Encoding.UTF8, "application/json") };
        }
    }
}
