using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Shared.Emails.Tests.Unit;

public sealed class EmailTemplateServiceTests : IDisposable
{
    private readonly string _tempRootPath;
    private readonly string _templatesDirectory;
    private readonly IWebHostEnvironment _envStub;
    private readonly EmailTemplateService _sut;

    public EmailTemplateServiceTests()
    {
        _tempRootPath = Path.Combine(Path.GetTempPath(), $"stageup-email-tests-{Guid.NewGuid():N}");
        _templatesDirectory = Path.Combine(_tempRootPath, "Templates");
        Directory.CreateDirectory(_templatesDirectory);

        _envStub = Substitute.For<IWebHostEnvironment>();
        _envStub.ContentRootPath.Returns(_tempRootPath);

        var logger = NullLogger<EmailTemplateService>.Instance;
        _sut = new EmailTemplateService(logger, _envStub);
    }

    [Fact]
    public async Task LoadTemplateAsync_WhenTemplateFileExists_LoadsContentFromFile()
    {
        // Arrange
        const string templateKey = "Welcome";
        const string fileName = "Welcome.html";
        const string fileContent = "<h1>Merhaba {{ first_name }}</h1>";
        const string defaultTemplate = "<h1>Default Template</h1>";

        var filePath = Path.Combine(_templatesDirectory, fileName);
        await File.WriteAllTextAsync(filePath, fileContent);

        // Act
        await _sut.LoadTemplateAsync(templateKey, fileName, defaultTemplate);
        var rendered = await _sut.RenderTemplateAsync(templateKey, new Dictionary<string, string>
        {
            ["first_name"] = "Emre"
        });

        // Assert
        rendered.Should().Be("<h1>Merhaba Emre</h1>");
    }

    [Fact]
    public async Task LoadTemplateAsync_WhenTemplateFileExistsButBlank_ThrowsInvalidOperationException()
    {
        // Arrange
        const string templateKey = "Welcome";
        const string fileName = "Welcome.html";
        const string defaultTemplate = "<h1>Default Template</h1>";

        var filePath = Path.Combine(_templatesDirectory, fileName);
        await File.WriteAllTextAsync(filePath, "   \n\t  ");

        // Act
        var act = () => _sut.LoadTemplateAsync(templateKey, fileName, defaultTemplate);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task LoadTemplateAsync_WhenTemplateFileDoesNotExist_LoadsDefaultTemplate()
    {
        // Arrange
        const string templateKey = "PasswordReset";
        const string fileName = "NonExistent.html";
        const string defaultTemplate = "<p>Kodunuz: {{ reset_code }}</p>";

        // Act
        await _sut.LoadTemplateAsync(templateKey, fileName, defaultTemplate);
        var rendered = await _sut.RenderTemplateAsync(templateKey, new Dictionary<string, string>
        {
            ["reset_code"] = "123456"
        });

        // Assert
        rendered.Should().Be("<p>Kodunuz: 123456</p>");
    }

    [Fact]
    public async Task LoadTemplateAsync_WhenTemplateFileDoesNotExistAndDefaultTemplateIsBlank_ThrowsInvalidOperationException()
    {
        // Arrange
        const string templateKey = "PasswordReset";
        const string fileName = "NonExistent.html";

        // Act
        var act = () => _sut.LoadTemplateAsync(templateKey, fileName, "   ");

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RenderTemplateAsync_WhenTemplateKeyIsNotLoaded_ThrowsInvalidOperationException()
    {
        // Act
        var act = () => _sut.RenderTemplateAsync("UnknownTemplate", new Dictionary<string, string>());

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task RenderTemplateAsync_UsesCaseInsensitiveTemplateKey()
    {
        await _sut.LoadTemplateAsync("Welcome", "missing.html", "Hello {{ first_name }}");

        var rendered = await _sut.RenderTemplateAsync("wELCOME", new Dictionary<string, string>
        {
            ["first_name"] = "Ali"
        });

        rendered.Should().Be("Hello Ali");
    }

    [Fact]
    public async Task RenderTemplateAsync_WithEmptyModel_ReturnsOriginalTemplate()
    {
        const string template = "Hello {{ first_name }}";
        await _sut.LoadTemplateAsync("Welcome", "missing.html", template);

        var rendered = await _sut.RenderTemplateAsync("Welcome", []);

        rendered.Should().Be(template);
    }

    [Fact]
    public async Task LoadTemplateAsync_WhenCalledAgain_ReplacesCachedTemplate()
    {
        await _sut.LoadTemplateAsync("Welcome", "missing.html", "first");
        await _sut.LoadTemplateAsync("Welcome", "missing.html", "second");

        var rendered = await _sut.RenderTemplateAsync("Welcome", []);

        rendered.Should().Be("second");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRootPath))
        {
            Directory.Delete(_tempRootPath, recursive: true);
        }
    }
}
