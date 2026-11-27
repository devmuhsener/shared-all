using Shared.Emails;

namespace Shared.TestKit.Emails;

public sealed class EmailMessageBuilder
{
    private string _to = "recipient@stageup.test";
    private string _subject = "Test email";
    private string _body = "<p>Test email body</p>";
    private EmailPriority _priority = EmailPriority.Standard;

    public static EmailMessageBuilder AnEmail() => new();

    public EmailMessageBuilder To(string to)
    {
        _to = to;
        return this;
    }

    public EmailMessageBuilder WithSubject(string subject)
    {
        _subject = subject;
        return this;
    }

    public EmailMessageBuilder WithBody(string body)
    {
        _body = body;
        return this;
    }

    public EmailMessageBuilder WithPriority(EmailPriority priority)
    {
        _priority = priority;
        return this;
    }

    public EmailMessage Build() => new(_to, _subject, _body, _priority);
}
