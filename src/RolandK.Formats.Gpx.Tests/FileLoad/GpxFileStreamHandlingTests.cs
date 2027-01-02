using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace RolandK.Formats.Gpx.Tests.FileLoad;

public class GpxFileStreamHandlingTests
{
    [Fact]
    public void Save_StreamStaysOpen()
    {
        // Arrange
        var gpxFile = LoadTestFile();
        using var stream = new MemoryStream();

        // Act
        GpxFile.Save(gpxFile, stream);

        // Assert
        Assert.True(stream.CanWrite);

        stream.Position = 0;
        AssertTestFileContent(GpxFile.Load(stream));
    }

    [Fact]
    public async Task SaveAsync_StreamStaysOpen()
    {
        // Arrange
        var gpxFile = LoadTestFile();
        using var stream = new MemoryStream();

        // Act
        await GpxFile.SaveAsync(gpxFile, stream);

        // Assert
        Assert.True(stream.CanWrite);

        stream.Position = 0;
        AssertTestFileContent(await GpxFile.LoadAsync(stream));
    }

    [Fact]
    public void Save_Fails_StreamStaysOpen()
    {
        // Arrange
        var gpxFile = CreateFileWhichFailsOnSave();
        using var stream = new MemoryStream();

        // Act
        Assert.Throws<InvalidOperationException>(() => GpxFile.Save(gpxFile, stream));

        // Assert
        Assert.True(stream.CanWrite);
    }

    [Fact]
    public async Task SaveAsync_Fails_StreamStaysOpen()
    {
        // Arrange
        var gpxFile = CreateFileWhichFailsOnSave();
        using var stream = new MemoryStream();

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => GpxFile.SaveAsync(gpxFile, stream));

        // Assert
        Assert.True(stream.CanWrite);
    }

    [Theory]
    [InlineData(GpxFileDeserializationMethod.Compatibility)]
    [InlineData(GpxFileDeserializationMethod.OnlyGpx1_1)]
    public void Load_StreamStaysOpen(GpxFileDeserializationMethod method)
    {
        // Arrange
        using var stream = OpenTestFile();

        // Act
        var gpxFile = GpxFile.Load(stream, method);

        // Assert
        AssertTestFileContent(gpxFile);
        Assert.True(stream.CanRead);
    }

    [Theory]
    [InlineData(GpxFileDeserializationMethod.Compatibility)]
    [InlineData(GpxFileDeserializationMethod.OnlyGpx1_1)]
    public async Task LoadAsync_StreamStaysOpen(GpxFileDeserializationMethod method)
    {
        // Arrange
        await using var stream = OpenTestFile();

        // Act
        var gpxFile = await GpxFile.LoadAsync(stream, method);

        // Assert
        AssertTestFileContent(gpxFile);
        Assert.True(stream.CanRead);
    }

    [Theory]
    [InlineData(GpxFileDeserializationMethod.Compatibility)]
    [InlineData(GpxFileDeserializationMethod.OnlyGpx1_1)]
    public void Load_InvalidContent_StreamStaysOpen(GpxFileDeserializationMethod method)
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("This is no gpx file"));

        // Act
        Assert.Throws<InvalidOperationException>(() => GpxFile.Load(stream, method));

        // Assert
        Assert.True(stream.CanRead);
    }

    [Theory]
    [InlineData(GpxFileDeserializationMethod.Compatibility)]
    [InlineData(GpxFileDeserializationMethod.OnlyGpx1_1)]
    public async Task LoadAsync_InvalidContent_StreamStaysOpen(GpxFileDeserializationMethod method)
    {
        // Arrange
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("This is no gpx file"));

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => GpxFile.LoadAsync(stream, method));

        // Assert
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void Save_ToFilePath_FileIsClosed()
    {
        // Arrange
        var gpxFile = LoadTestFile();
        var filePath = GetTempFilePath();
        try
        {
            // Act
            GpxFile.Save(gpxFile, filePath);

            // Assert
            AssertFileIsClosed(filePath);
            AssertTestFileContent(GpxFile.Load(filePath));
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public async Task SaveAsync_ToFilePath_FileIsClosed()
    {
        // Arrange
        var gpxFile = LoadTestFile();
        var filePath = GetTempFilePath();
        try
        {
            // Act
            await GpxFile.SaveAsync(gpxFile, filePath);

            // Assert
            AssertFileIsClosed(filePath);
            AssertTestFileContent(await GpxFile.LoadAsync(filePath));
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    private static Stream OpenTestFile()
    {
        return GpxTestUtilities.ReadFromEmbeddedResource(
            typeof(GpxFileStreamHandlingTests), "Test_Gpx1_1.gpx");
    }

    private static GpxFile LoadTestFile()
    {
        using var stream = OpenTestFile();
        return GpxFile.Load(stream);
    }

    private static GpxFile CreateFileWhichFailsOnSave()
    {
        // Unknown default namespaces are rejected when saving
        return new GpxFile
        {
            Xmlns = new XmlSerializerNamespaces(new[] { new XmlQualifiedName("", "http://testing.rolandk.net/unknown") })
        };
    }

    private static string GetTempFilePath()
    {
        return Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.gpx");
    }

    private static void AssertFileIsClosed(string filePath)
    {
        // Exclusive access fails when there is still an open handle
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }

    private static void AssertTestFileContent(GpxFile gpxFile)
    {
        Assert.NotNull(gpxFile.Metadata);
        Assert.Equal("Kösseine", gpxFile.Metadata.Name);
        Assert.Single(gpxFile.Tracks);
        Assert.Single(gpxFile.Tracks[0].Segments);
        Assert.Equal(228, gpxFile.Tracks[0].Segments[0].Points.Count);
    }
}
