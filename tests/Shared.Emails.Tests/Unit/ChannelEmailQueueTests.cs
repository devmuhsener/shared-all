using AwesomeAssertions;

namespace Shared.Emails.Tests.Unit;

public sealed class ChannelEmailQueueTests
{
    [Fact]
    public async Task EnqueueAsync_ThenDequeueAsync_ReturnsSameMessage()
    {
        var sut = new ChannelEmailQueue();
        var message = new EmailMessage("a@test.local", "subject", "body", EmailPriority.Marketing);

        await sut.EnqueueAsync(message);

        var actual = await sut.DequeueAsync();
        actual.Should().BeSameAs(message);
    }

    [Fact]
    public async Task EnqueueAsync_WhenMessageIsNull_ThrowsArgumentNullException()
    {
        var sut = new ChannelEmailQueue();

        Func<Task> act = async () => { await sut.EnqueueAsync(null!); };

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DequeueAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        var sut = new ChannelEmailQueue();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        Func<Task> act = async () => { await sut.DequeueAsync(cts.Token); };

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
